//! Vulkan WSI swapchain backend for Flutter Impeller (`ImpellerContextCreateVulkanNew`).
//!
//! Dynamically loads the system Vulkan loader (`libvulkan.so.1` / `vulkan-1.dll` / `libvulkan.1.dylib`),
//! lets Impeller create and own the `VkInstance` / `VkDevice`, wraps the platform `VkSurfaceKHR`
//! via `raw-window-handle`, and presents frames through `ImpellerVulkanSwapchain`.

use std::cell::Cell;
use std::ffi::{CStr, c_char, c_ulong, c_void};
use std::sync::Arc;

use libloading::Library;
use raw_window_handle::{HasDisplayHandle, HasWindowHandle, RawDisplayHandle, RawWindowHandle};
use winit::window::Window;

use crate::ffi::types::WpfResult;
use crate::render::display_list::DisplayList;
use crate::render::impeller::{
    ImpellerResourceCache, build_impeller_display_list, negotiate_impeller_version,
};
use crate::render::impeller_ffi::{
    ImpellerApi, ImpellerContext, ImpellerContextVulkanInfo, ImpellerContextVulkanSettings,
    ImpellerVulkanSwapchain,
};
use crate::render::{RenderResources, RenderSurfaceBackend};

const VK_SUCCESS: i32 = 0;
const VK_ERROR_INITIALIZATION_FAILED: i32 = -3;
const VK_STRUCTURE_TYPE_XLIB_SURFACE_CREATE_INFO_KHR: i32 = 1000004000;
const VK_STRUCTURE_TYPE_XCB_SURFACE_CREATE_INFO_KHR: i32 = 1000005000;
const VK_STRUCTURE_TYPE_WAYLAND_SURFACE_CREATE_INFO_KHR: i32 = 1000006000;
const VK_STRUCTURE_TYPE_WIN32_SURFACE_CREATE_INFO_KHR: i32 = 1000009000;

type VkGetInstanceProcAddrFn =
    unsafe extern "C" fn(instance: *mut c_void, p_name: *const c_char) -> *mut c_void;
type VkCreateWaylandSurfaceKhrFn = unsafe extern "C" fn(
    instance: *mut c_void,
    create_info: *const VkWaylandSurfaceCreateInfoKHR,
    allocator: *const c_void,
    surface: *mut *mut c_void,
) -> i32;
type VkCreateXlibSurfaceKhrFn = unsafe extern "C" fn(
    instance: *mut c_void,
    create_info: *const VkXlibSurfaceCreateInfoKHR,
    allocator: *const c_void,
    surface: *mut *mut c_void,
) -> i32;
type VkCreateXcbSurfaceKhrFn = unsafe extern "C" fn(
    instance: *mut c_void,
    create_info: *const VkXcbSurfaceCreateInfoKHR,
    allocator: *const c_void,
    surface: *mut *mut c_void,
) -> i32;
type VkCreateWin32SurfaceKhrFn = unsafe extern "C" fn(
    instance: *mut c_void,
    create_info: *const VkWin32SurfaceCreateInfoKHR,
    allocator: *const c_void,
    surface: *mut *mut c_void,
) -> i32;

type VkGetSurfaceCapabilitiesKhrFn = unsafe extern "C" fn(
    physical_device: *mut c_void,
    surface: *mut c_void,
    capabilities: *mut VkSurfaceCapabilitiesKhr,
) -> i32;

#[repr(C)]
#[derive(Clone, Copy)]
struct VkExtent2D {
    width: u32,
    height: u32,
}

#[repr(C)]
struct VkSurfaceCapabilitiesKhr {
    min_image_count: u32,
    max_image_count: u32,
    current_extent: VkExtent2D,
    min_image_extent: VkExtent2D,
    max_image_extent: VkExtent2D,
    max_image_array_layers: u32,
    supported_transforms: u32,
    current_transform: u32,
    supported_composite_alpha: u32,
    supported_usage_flags: u32,
}

struct VulkanProcResolver {
    get_instance_proc_addr: VkGetInstanceProcAddrFn,
    wayland: bool,
}

#[derive(Clone, Copy)]
struct WaylandExtent {
    get_surface_capabilities: VkGetSurfaceCapabilitiesKhrFn,
    extent: VkExtent2D,
}

thread_local! {
    static WAYLAND_EXTENT: Cell<Option<WaylandExtent>> = const { Cell::new(None) };
}

impl WaylandExtent {
    fn with<R>(self, operation: impl FnOnce() -> R) -> R {
        struct Restore(Option<WaylandExtent>);
        impl Drop for Restore {
            fn drop(&mut self) {
                WAYLAND_EXTENT.set(self.0);
            }
        }

        let _restore = Restore(WAYLAND_EXTENT.replace(Some(self)));
        operation()
    }
}

unsafe extern "C" fn get_wayland_surface_capabilities(
    physical_device: *mut c_void,
    surface: *mut c_void,
    capabilities: *mut VkSurfaceCapabilitiesKhr,
) -> i32 {
    let Some(query) = WAYLAND_EXTENT.get() else {
        return VK_ERROR_INITIALIZATION_FAILED;
    };
    let result =
        unsafe { (query.get_surface_capabilities)(physical_device, surface, capabilities) };
    if result == VK_SUCCESS {
        let caps = unsafe { &mut *capabilities };
        if caps.current_extent.width == u32::MAX || caps.current_extent.height == u32::MAX {
            // Impeller's standalone swapchain starts at 1×1 and clamps that size to
            // the reported range. Wayland delegates the extent to the application.
            let extent = VkExtent2D {
                width: query
                    .extent
                    .width
                    .clamp(caps.min_image_extent.width, caps.max_image_extent.width),
                height: query
                    .extent
                    .height
                    .clamp(caps.min_image_extent.height, caps.max_image_extent.height),
            };
            caps.current_extent = extent;
            caps.min_image_extent = extent;
            caps.max_image_extent = extent;
        }
    }
    result
}

#[repr(C)]
struct VkWaylandSurfaceCreateInfoKHR {
    s_type: i32,
    p_next: *const c_void,
    flags: u32,
    display: *mut c_void,
    surface: *mut c_void,
}

#[repr(C)]
struct VkXlibSurfaceCreateInfoKHR {
    s_type: i32,
    p_next: *const c_void,
    flags: u32,
    dpy: *mut c_void,
    window: c_ulong,
}

#[repr(C)]
struct VkXcbSurfaceCreateInfoKHR {
    s_type: i32,
    p_next: *const c_void,
    flags: u32,
    connection: *mut c_void,
    window: u32,
}

#[repr(C)]
struct VkWin32SurfaceCreateInfoKHR {
    s_type: i32,
    p_next: *const c_void,
    flags: u32,
    hinstance: *mut c_void,
    hwnd: *mut c_void,
}

unsafe extern "C" fn vulkan_proc_address_callback(
    vulkan_instance: *mut c_void,
    vulkan_proc_name: *const c_char,
    user_data: *mut c_void,
) -> *mut c_void {
    if vulkan_proc_name.is_null() || user_data.is_null() {
        return std::ptr::null_mut();
    }
    let resolver = unsafe { &*user_data.cast::<VulkanProcResolver>() };
    let address = unsafe { (resolver.get_instance_proc_addr)(vulkan_instance, vulkan_proc_name) };
    if resolver.wayland
        && !address.is_null()
        && unsafe { CStr::from_ptr(vulkan_proc_name) }
            == c"vkGetPhysicalDeviceSurfaceCapabilitiesKHR"
    {
        return get_wayland_surface_capabilities as *mut c_void;
    }
    address
}

fn load_vulkan_library() -> Result<(Library, VkGetInstanceProcAddrFn), String> {
    #[cfg(target_os = "linux")]
    let candidates = ["libvulkan.so.1", "libvulkan.so"];
    #[cfg(target_os = "windows")]
    let candidates = ["vulkan-1.dll"];
    #[cfg(target_os = "macos")]
    let candidates = ["libvulkan.1.dylib", "libvulkan.dylib", "libMoltenVK.dylib"];
    #[cfg(not(any(target_os = "linux", target_os = "windows", target_os = "macos")))]
    let candidates = ["libvulkan.so.1", "libvulkan.so"];

    let mut last_err = String::new();
    for name in candidates {
        match unsafe { Library::new(name) } {
            Ok(lib) => {
                let get_proc =
                    unsafe { lib.get::<VkGetInstanceProcAddrFn>(b"vkGetInstanceProcAddr\0") }
                        .map_err(|e| format!("vkGetInstanceProcAddr missing in {name}: {e}"))?;
                let fn_ptr = *get_proc;
                return Ok((lib, fn_ptr));
            }
            Err(err) => {
                last_err = format!("{name}: {err}");
            }
        }
    }
    Err(last_err)
}

unsafe fn lookup_vk_instance_proc(
    get_instance_proc_addr: VkGetInstanceProcAddrFn,
    instance: *mut c_void,
    name: &CStr,
) -> Option<*mut c_void> {
    let ptr = unsafe { get_instance_proc_addr(instance, name.as_ptr()) };
    if ptr.is_null() { None } else { Some(ptr) }
}

fn create_vk_surface_for_window(
    get_instance_proc_addr: VkGetInstanceProcAddrFn,
    vk_instance: *mut c_void,
    window: &Window,
) -> Result<*mut c_void, WpfResult> {
    let raw_display = window
        .display_handle()
        .map_err(|_| WpfResult::BackendError)?
        .as_raw();
    let raw_window = window
        .window_handle()
        .map_err(|_| WpfResult::BackendError)?
        .as_raw();

    match (raw_display, raw_window) {
        (RawDisplayHandle::Wayland(wd), RawWindowHandle::Wayland(wh)) => {
            let Some(proc_ptr) = (unsafe {
                lookup_vk_instance_proc(
                    get_instance_proc_addr,
                    vk_instance,
                    c"vkCreateWaylandSurfaceKHR",
                )
            }) else {
                tracing::warn!("vkCreateWaylandSurfaceKHR unavailable on Impeller VkInstance");
                return Err(WpfResult::BackendError);
            };
            let create_fn: VkCreateWaylandSurfaceKhrFn = unsafe { std::mem::transmute(proc_ptr) };
            let info = VkWaylandSurfaceCreateInfoKHR {
                s_type: VK_STRUCTURE_TYPE_WAYLAND_SURFACE_CREATE_INFO_KHR,
                p_next: std::ptr::null(),
                flags: 0,
                display: wd.display.as_ptr(),
                surface: wh.surface.as_ptr(),
            };
            let mut surface = std::ptr::null_mut();
            let res = unsafe { create_fn(vk_instance, &info, std::ptr::null(), &mut surface) };
            if res != VK_SUCCESS || surface.is_null() {
                tracing::warn!("vkCreateWaylandSurfaceKHR failed with VkResult={res}");
                return Err(WpfResult::BackendError);
            }
            Ok(surface)
        }
        (RawDisplayHandle::Xlib(xd), RawWindowHandle::Xlib(xh)) => {
            let Some(proc_ptr) = (unsafe {
                lookup_vk_instance_proc(
                    get_instance_proc_addr,
                    vk_instance,
                    c"vkCreateXlibSurfaceKHR",
                )
            }) else {
                tracing::warn!("vkCreateXlibSurfaceKHR unavailable on Impeller VkInstance");
                return Err(WpfResult::BackendError);
            };
            let Some(dpy) = xd.display else {
                return Err(WpfResult::BackendError);
            };
            let create_fn: VkCreateXlibSurfaceKhrFn = unsafe { std::mem::transmute(proc_ptr) };
            let info = VkXlibSurfaceCreateInfoKHR {
                s_type: VK_STRUCTURE_TYPE_XLIB_SURFACE_CREATE_INFO_KHR,
                p_next: std::ptr::null(),
                flags: 0,
                dpy: dpy.as_ptr(),
                window: xh.window as c_ulong,
            };
            let mut surface = std::ptr::null_mut();
            let res = unsafe { create_fn(vk_instance, &info, std::ptr::null(), &mut surface) };
            if res != VK_SUCCESS || surface.is_null() {
                tracing::warn!("vkCreateXlibSurfaceKHR failed with VkResult={res}");
                return Err(WpfResult::BackendError);
            }
            Ok(surface)
        }
        (RawDisplayHandle::Xcb(xd), RawWindowHandle::Xcb(xh)) => {
            let Some(proc_ptr) = (unsafe {
                lookup_vk_instance_proc(
                    get_instance_proc_addr,
                    vk_instance,
                    c"vkCreateXcbSurfaceKHR",
                )
            }) else {
                tracing::warn!("vkCreateXcbSurfaceKHR unavailable on Impeller VkInstance");
                return Err(WpfResult::BackendError);
            };
            let Some(conn) = xd.connection else {
                return Err(WpfResult::BackendError);
            };
            let create_fn: VkCreateXcbSurfaceKhrFn = unsafe { std::mem::transmute(proc_ptr) };
            let info = VkXcbSurfaceCreateInfoKHR {
                s_type: VK_STRUCTURE_TYPE_XCB_SURFACE_CREATE_INFO_KHR,
                p_next: std::ptr::null(),
                flags: 0,
                connection: conn.as_ptr(),
                window: xh.window.get(),
            };
            let mut surface = std::ptr::null_mut();
            let res = unsafe { create_fn(vk_instance, &info, std::ptr::null(), &mut surface) };
            if res != VK_SUCCESS || surface.is_null() {
                tracing::warn!("vkCreateXcbSurfaceKHR failed with VkResult={res}");
                return Err(WpfResult::BackendError);
            }
            Ok(surface)
        }
        (RawDisplayHandle::Windows(_), RawWindowHandle::Win32(wh)) => {
            let Some(proc_ptr) = (unsafe {
                lookup_vk_instance_proc(
                    get_instance_proc_addr,
                    vk_instance,
                    c"vkCreateWin32SurfaceKHR",
                )
            }) else {
                tracing::warn!("vkCreateWin32SurfaceKHR unavailable on Impeller VkInstance");
                return Err(WpfResult::BackendError);
            };
            let create_fn: VkCreateWin32SurfaceKhrFn = unsafe { std::mem::transmute(proc_ptr) };
            let info = VkWin32SurfaceCreateInfoKHR {
                s_type: VK_STRUCTURE_TYPE_WIN32_SURFACE_CREATE_INFO_KHR,
                p_next: std::ptr::null(),
                flags: 0,
                hinstance: wh
                    .hinstance
                    .map(|p| p.get() as *mut c_void)
                    .unwrap_or(std::ptr::null_mut()),
                hwnd: wh.hwnd.get() as *mut c_void,
            };
            let mut surface = std::ptr::null_mut();
            let res = unsafe { create_fn(vk_instance, &info, std::ptr::null(), &mut surface) };
            if res != VK_SUCCESS || surface.is_null() {
                tracing::warn!("vkCreateWin32SurfaceKHR failed with VkResult={res}");
                return Err(WpfResult::BackendError);
            }
            Ok(surface)
        }
        _ => {
            tracing::warn!("Unsupported raw window/display handle combination for Vulkan WSI");
            Err(WpfResult::BackendError)
        }
    }
}

pub struct ImpellerVulkanSurface {
    api: &'static ImpellerApi,
    width: i32,
    height: i32,
    window: Arc<Window>,
    imp_context: ImpellerContext,
    swapchain: ImpellerVulkanSwapchain,
    cache: ImpellerResourceCache,
    // Keep resolver storage and Vulkan loader alive for the full lifetime of `imp_context`.
    proc_resolver: Box<VulkanProcResolver>,
    _vk_library: Library,
    vk_instance: *mut c_void,
    wayland_extent: Option<WaylandExtent>,
    swapchain_size: (i32, i32),
}

// SAFETY: Opaque Impeller Vulkan context and swapchain handles are owned exclusively by this surface
// and driven under `RenderSubsystem` mutex synchronization.
unsafe impl Send for ImpellerVulkanSurface {}

impl ImpellerVulkanSurface {
    pub fn try_new(width: i32, height: i32, window: Arc<Window>) -> Result<Self, WpfResult> {
        let api = ImpellerApi::global().map_err(|_| WpfResult::BackendError)?;
        let context_version = negotiate_impeller_version(api)?;

        let (
            Some(create_vulkan_new),
            Some(get_vulkan_info),
            Some(_swapchain_create_new),
            Some(_swapchain_release),
            Some(_swapchain_acquire_next),
        ) = (
            api.context_create_vulkan_new,
            api.context_get_vulkan_info,
            api.vulkan_swapchain_create_new,
            api.vulkan_swapchain_release,
            api.vulkan_swapchain_acquire_next_surface_new,
        )
        else {
            tracing::debug!("libimpeller does not export complete Vulkan WSI symbols");
            return Err(WpfResult::BackendError);
        };
        let (vk_library, get_instance_proc_addr) = load_vulkan_library().map_err(|err| {
            tracing::debug!("Vulkan loader unavailable: {}", err);
            WpfResult::BackendError
        })?;
        let wayland = window
            .window_handle()
            .is_ok_and(|handle| matches!(handle.as_raw(), RawWindowHandle::Wayland(_)));
        let mut proc_resolver = Box::new(VulkanProcResolver {
            get_instance_proc_addr,
            wayland,
        });

        let enable_validation = std::env::var("VELORA_VULKAN_VALIDATION")
            .map(|v| v == "1")
            .unwrap_or(false);
        let settings = ImpellerContextVulkanSettings {
            user_data: std::ptr::from_mut(&mut *proc_resolver).cast(),
            proc_address_callback: vulkan_proc_address_callback,
            enable_vulkan_validation: enable_validation,
        };

        let imp_context = unsafe { create_vulkan_new(context_version, &settings) };
        if imp_context.is_null() {
            tracing::warn!("ImpellerContextCreateVulkanNew returned NULL");
            return Err(WpfResult::BackendError);
        }

        let mut vk_info = ImpellerContextVulkanInfo::default();
        if !unsafe { get_vulkan_info(imp_context, &mut vk_info) } || vk_info.vk_instance.is_null() {
            unsafe { (api.context_release)(imp_context) };
            tracing::warn!("ImpellerContextGetVulkanInfo failed");
            return Err(WpfResult::BackendError);
        }

        let wayland_extent = if wayland {
            let Some(proc) = (unsafe {
                lookup_vk_instance_proc(
                    get_instance_proc_addr,
                    vk_info.vk_instance,
                    c"vkGetPhysicalDeviceSurfaceCapabilitiesKHR",
                )
            }) else {
                unsafe { (api.context_release)(imp_context) };
                return Err(WpfResult::BackendError);
            };
            Some(WaylandExtent {
                get_surface_capabilities: unsafe {
                    std::mem::transmute::<*mut c_void, VkGetSurfaceCapabilitiesKhrFn>(proc)
                },
                extent: VkExtent2D {
                    width: width.max(1) as u32,
                    height: height.max(1) as u32,
                },
            })
        } else {
            None
        };

        let mut result = Self {
            api,
            width: width.max(1),
            height: height.max(1),
            window,
            imp_context,
            swapchain: std::ptr::null_mut(),
            cache: ImpellerResourceCache::default(),
            proc_resolver,
            _vk_library: vk_library,
            vk_instance: vk_info.vk_instance,
            wayland_extent,
            swapchain_size: (0, 0),
        };
        result.create_swapchain()?;

        tracing::info!(
            loaded_from = %api.loaded_from,
            width = width.max(1),
            height = height.max(1),
            "Initialized Impeller (Vulkan) surface"
        );

        Ok(result)
    }

    fn create_swapchain(&mut self) -> Result<(), WpfResult> {
        let create = self
            .api
            .vulkan_swapchain_create_new
            .ok_or(WpfResult::BackendError)?;
        let vk_surface = create_vk_surface_for_window(
            self.proc_resolver.get_instance_proc_addr,
            self.vk_instance,
            &self.window,
        )?;
        let create = || unsafe { create(self.imp_context, vk_surface) };
        // After creation Impeller owns the Vulkan surface.
        let swapchain = if let Some(query) = self.wayland_extent {
            query.with(create)
        } else {
            create()
        };
        if swapchain.is_null() {
            tracing::warn!("ImpellerVulkanSwapchainCreateNew returned NULL");
            return Err(WpfResult::BackendError);
        }
        self.swapchain = swapchain;
        self.swapchain_size = (self.width, self.height);
        Ok(())
    }

    fn release_swapchain(&mut self) {
        if let Some(release) = self.api.vulkan_swapchain_release {
            if !self.swapchain.is_null() {
                unsafe { release(self.swapchain) };
                self.swapchain = std::ptr::null_mut();
            }
        }
    }
}

impl Drop for ImpellerVulkanSurface {
    fn drop(&mut self) {
        self.cache.release_all(self.api);
        self.release_swapchain();
        if !self.imp_context.is_null() {
            unsafe { (self.api.context_release)(self.imp_context) };
            self.imp_context = std::ptr::null_mut();
        }
    }
}

impl RenderSurfaceBackend for ImpellerVulkanSurface {
    fn resize(&mut self, width: i32, height: i32) -> Result<(), WpfResult> {
        if width <= 0 || height <= 0 {
            return Err(WpfResult::InvalidArgument);
        }
        self.width = width;
        self.height = height;
        if let Some(query) = &mut self.wayland_extent {
            query.extent = VkExtent2D {
                width: width as u32,
                height: height as u32,
            };
        }
        Ok(())
    }

    fn present(
        &mut self,
        display_list: &DisplayList,
        resources: &RenderResources<'_>,
    ) -> Result<(), WpfResult> {
        if self.wayland_extent.is_some() && (self.width, self.height) != self.swapchain_size {
            self.release_swapchain();
            self.create_swapchain()?;
        }

        let acquire = self
            .api
            .vulkan_swapchain_acquire_next_surface_new
            .ok_or(WpfResult::BackendError)?;
        let acquire = || unsafe { acquire(self.swapchain) };
        let surface = if let Some(query) = self.wayland_extent {
            query.with(acquire)
        } else {
            acquire()
        };
        if surface.is_null() {
            tracing::error!("ImpellerVulkanSwapchainAcquireNextSurfaceNew returned NULL");
            return Err(WpfResult::BackendError);
        }

        let imp_dl = build_impeller_display_list(
            self.api,
            self.imp_context,
            self.width,
            self.height,
            display_list,
            resources,
            &mut self.cache,
        );
        let imp_dl = match imp_dl {
            Ok(dl) => dl,
            Err(err) => {
                unsafe { (self.api.surface_release)(surface) };
                return Err(err);
            }
        };

        let drawn = unsafe { (self.api.surface_draw_display_list)(surface, imp_dl) };
        let presented = if drawn {
            unsafe { (self.api.surface_present)(surface) }
        } else {
            false
        };
        unsafe {
            (self.api.dl_release)(imp_dl);
            (self.api.surface_release)(surface);
        }

        if !drawn || !presented {
            tracing::error!(
                "ImpellerVulkanSurface draw/present failed (drawn={drawn}, presented={presented})"
            );
            return Err(WpfResult::BackendError);
        }
        Ok(())
    }

    fn backend_name(&self) -> String {
        "Impeller (Vulkan)".to_string()
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use std::mem::size_of;

    #[test]
    fn vulkan_surface_create_info_sizes_match_spec() {
        assert_eq!(
            size_of::<VkWaylandSurfaceCreateInfoKHR>(),
            24 + 2 * size_of::<*mut c_void>()
        );
        assert_eq!(
            size_of::<VkXcbSurfaceCreateInfoKHR>(),
            24 + size_of::<*mut c_void>() + 8
        );
        assert_eq!(
            std::mem::offset_of!(VkXcbSurfaceCreateInfoKHR, connection),
            24
        );
    }

    #[test]
    fn vulkan_context_creates_and_reports_info_when_loader_and_impeller_exist() {
        let Ok(api) = ImpellerApi::global() else {
            return;
        };
        let (Some(create_vulkan_new), Some(get_vulkan_info)) =
            (api.context_create_vulkan_new, api.context_get_vulkan_info)
        else {
            return;
        };
        let Ok((_lib, get_instance_proc_addr)) = load_vulkan_library() else {
            return;
        };
        let Ok(version) = negotiate_impeller_version(api) else {
            return;
        };

        let mut resolver = VulkanProcResolver {
            get_instance_proc_addr,
            wayland: false,
        };
        let settings = ImpellerContextVulkanSettings {
            user_data: std::ptr::from_mut(&mut resolver).cast(),
            proc_address_callback: vulkan_proc_address_callback,
            enable_vulkan_validation: false,
        };
        let ctx = unsafe { create_vulkan_new(version, &settings) };
        if ctx.is_null() {
            // Headless ICD may not expose a physical Vulkan device.
            return;
        }
        let mut info = ImpellerContextVulkanInfo::default();
        assert!(unsafe { get_vulkan_info(ctx, &mut info) });
        assert!(!info.vk_instance.is_null());
        assert!(!info.vk_physical_device.is_null());
        assert!(!info.vk_logical_device.is_null());
        unsafe { (api.context_release)(ctx) };
    }
}
