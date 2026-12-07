//! FFI bindings for Flutter's standalone Impeller C API (`impeller.h`).
//!
//! Links the Impeller SDK archive when available at build time. Development
//! builds without the archive can discover the shared library at runtime.

#![allow(dead_code, non_camel_case_types)]

use std::ffi::{c_char, c_void};
use std::path::{Path, PathBuf};
use std::sync::OnceLock;

#[cfg(not(velora_static_impeller))]
use libloading::Library;

pub const IMPELLER_VERSION_VARIANT: u32 = 1;
pub const IMPELLER_VERSION_MAJOR: u32 = 1;
pub const IMPELLER_VERSION_MINOR: u32 = 4;
pub const IMPELLER_VERSION_PATCH: u32 = 0;

pub const fn impeller_make_version(variant: u32, major: u32, minor: u32, patch: u32) -> u32 {
    (variant << 29) | (major << 22) | (minor << 12) | patch
}

pub const IMPELLER_VERSION: u32 = impeller_make_version(
    IMPELLER_VERSION_VARIANT,
    IMPELLER_VERSION_MAJOR,
    IMPELLER_VERSION_MINOR,
    IMPELLER_VERSION_PATCH,
);

// Opaque handle marker types matching impeller.h pointer typedefs.
#[repr(C)]
pub struct ImpellerContext_ {
    _unused: [u8; 0],
}
#[repr(C)]
pub struct ImpellerDisplayList_ {
    _unused: [u8; 0],
}
#[repr(C)]
pub struct ImpellerDisplayListBuilder_ {
    _unused: [u8; 0],
}
#[repr(C)]
pub struct ImpellerPaint_ {
    _unused: [u8; 0],
}
#[repr(C)]
pub struct ImpellerColorFilter_ {
    _unused: [u8; 0],
}
#[repr(C)]
pub struct ImpellerColorSource_ {
    _unused: [u8; 0],
}
#[repr(C)]
pub struct ImpellerImageFilter_ {
    _unused: [u8; 0],
}
#[repr(C)]
pub struct ImpellerPath_ {
    _unused: [u8; 0],
}
#[repr(C)]
pub struct ImpellerPathBuilder_ {
    _unused: [u8; 0],
}
#[repr(C)]
pub struct ImpellerSurface_ {
    _unused: [u8; 0],
}
#[repr(C)]
pub struct ImpellerTexture_ {
    _unused: [u8; 0],
}
#[repr(C)]
pub struct ImpellerVulkanSwapchain_ {
    _unused: [u8; 0],
}

pub type ImpellerContext = *mut ImpellerContext_;
pub type ImpellerDisplayList = *mut ImpellerDisplayList_;
pub type ImpellerDisplayListBuilder = *mut ImpellerDisplayListBuilder_;
pub type ImpellerPaint = *mut ImpellerPaint_;
pub type ImpellerColorFilter = *mut ImpellerColorFilter_;
pub type ImpellerColorSource = *mut ImpellerColorSource_;
pub type ImpellerImageFilter = *mut ImpellerImageFilter_;
pub type ImpellerPath = *mut ImpellerPath_;
pub type ImpellerPathBuilder = *mut ImpellerPathBuilder_;
pub type ImpellerSurface = *mut ImpellerSurface_;
pub type ImpellerTexture = *mut ImpellerTexture_;
pub type ImpellerVulkanSwapchain = *mut ImpellerVulkanSwapchain_;

pub type ImpellerCallback = Option<unsafe extern "C" fn(user_data: *mut c_void)>;
pub type ImpellerProcAddressCallback =
    unsafe extern "C" fn(proc_name: *const c_char, user_data: *mut c_void) -> *mut c_void;
pub type ImpellerVulkanProcAddressCallback = unsafe extern "C" fn(
    vulkan_instance: *mut c_void,
    vulkan_proc_name: *const c_char,
    user_data: *mut c_void,
) -> *mut c_void;

#[cfg_attr(windows, repr(i32))]
#[cfg_attr(not(windows), repr(u32))]
#[derive(Debug, Copy, Clone, Eq, PartialEq)]
pub enum ImpellerTileMode {
    Clamp = 0,
    Repeat = 1,
    Mirror = 2,
    Decal = 3,
}

#[cfg_attr(windows, repr(i32))]
#[cfg_attr(not(windows), repr(u32))]
#[derive(Debug, Copy, Clone, Eq, PartialEq)]
pub enum ImpellerFillType {
    NonZero = 0,
    Odd = 1,
}

#[cfg_attr(windows, repr(i32))]
#[cfg_attr(not(windows), repr(u32))]
#[derive(Debug, Copy, Clone, Eq, PartialEq)]
pub enum ImpellerClipOperation {
    Difference = 0,
    Intersect = 1,
}

#[cfg_attr(windows, repr(i32))]
#[cfg_attr(not(windows), repr(u32))]
#[derive(Debug, Copy, Clone, Eq, PartialEq)]
pub enum ImpellerBlendMode {
    Clear = 0,
    Source = 1,
    Destination = 2,
    SourceOver = 3,
    DestinationOver = 4,
    SourceIn = 5,
    DestinationIn = 6,
    SourceOut = 7,
    DestinationOut = 8,
    SourceATop = 9,
    DestinationATop = 10,
    Xor = 11,
    Plus = 12,
    Modulate = 13,
    Screen = 14,
    Overlay = 15,
    Darken = 16,
    Lighten = 17,
    ColorDodge = 18,
    ColorBurn = 19,
    HardLight = 20,
    SoftLight = 21,
    Difference = 22,
    Exclusion = 23,
    Multiply = 24,
    Hue = 25,
    Saturation = 26,
    Color = 27,
    Luminosity = 28,
}

#[cfg_attr(windows, repr(i32))]
#[cfg_attr(not(windows), repr(u32))]
#[derive(Debug, Copy, Clone, Eq, PartialEq)]
pub enum ImpellerDrawStyle {
    Fill = 0,
    Stroke = 1,
    StrokeAndFill = 2,
}

#[cfg_attr(windows, repr(i32))]
#[cfg_attr(not(windows), repr(u32))]
#[derive(Debug, Copy, Clone, Eq, PartialEq)]
pub enum ImpellerStrokeCap {
    Butt = 0,
    Round = 1,
    Square = 2,
}

#[cfg_attr(windows, repr(i32))]
#[cfg_attr(not(windows), repr(u32))]
#[derive(Debug, Copy, Clone, Eq, PartialEq)]
pub enum ImpellerStrokeJoin {
    Miter = 0,
    Round = 1,
    Bevel = 2,
}

#[cfg_attr(windows, repr(i32))]
#[cfg_attr(not(windows), repr(u32))]
#[derive(Debug, Copy, Clone, Eq, PartialEq)]
pub enum ImpellerPixelFormat {
    RGBA8888 = 0,
}

#[cfg_attr(windows, repr(i32))]
#[cfg_attr(not(windows), repr(u32))]
#[derive(Debug, Copy, Clone, Eq, PartialEq)]
pub enum ImpellerTextureSampling {
    NearestNeighbor = 0,
    Linear = 1,
}

#[cfg_attr(windows, repr(i32))]
#[cfg_attr(not(windows), repr(u32))]
#[derive(Debug, Copy, Clone, Eq, PartialEq)]
pub enum ImpellerColorSpace {
    SRGB = 0,
    ExtendedSRGB = 1,
    DisplayP3 = 2,
}

#[repr(C)]
#[derive(Debug, Copy, Clone, Default)]
pub struct ImpellerRect {
    pub x: f32,
    pub y: f32,
    pub width: f32,
    pub height: f32,
}

#[repr(C)]
#[derive(Debug, Copy, Clone, Default)]
pub struct ImpellerPoint {
    pub x: f32,
    pub y: f32,
}

#[repr(C)]
#[derive(Debug, Copy, Clone, Default)]
pub struct ImpellerSize {
    pub width: f32,
    pub height: f32,
}

#[repr(C)]
#[derive(Debug, Copy, Clone, Default)]
pub struct ImpellerISize {
    pub width: i64,
    pub height: i64,
}

#[repr(C)]
#[derive(Debug, Copy, Clone, Default)]
pub struct ImpellerMatrix {
    pub m: [f32; 16],
}

#[repr(C)]
#[derive(Debug, Copy, Clone, Default)]
pub struct ImpellerRoundingRadii {
    pub top_left: ImpellerPoint,
    pub bottom_left: ImpellerPoint,
    pub top_right: ImpellerPoint,
    pub bottom_right: ImpellerPoint,
}

#[repr(C)]
#[derive(Debug, Copy, Clone)]
pub struct ImpellerColor {
    pub red: f32,
    pub green: f32,
    pub blue: f32,
    pub alpha: f32,
    pub color_space: ImpellerColorSpace,
}

#[repr(C)]
#[derive(Debug, Copy, Clone)]
pub struct ImpellerTextureDescriptor {
    pub pixel_format: ImpellerPixelFormat,
    pub size: ImpellerISize,
    pub mip_count: u32,
}

#[repr(C)]
#[derive(Debug, Copy, Clone)]
pub struct ImpellerMapping {
    pub data: *const u8,
    pub length: u64,
    pub on_release: ImpellerCallback,
}

#[repr(C)]
#[derive(Debug, Copy, Clone)]
pub struct ImpellerContextVulkanSettings {
    pub user_data: *mut c_void,
    pub proc_address_callback: ImpellerVulkanProcAddressCallback,
    pub enable_vulkan_validation: bool,
}

#[repr(C)]
#[derive(Debug, Copy, Clone, Default)]
pub struct ImpellerContextVulkanInfo {
    pub vk_instance: *mut c_void,
    pub vk_physical_device: *mut c_void,
    pub vk_logical_device: *mut c_void,
    pub graphics_queue_family_index: u32,
    pub graphics_queue_index: u32,
}

pub type ImpellerCreateGlesContext =
    unsafe extern "C" fn(u32, ImpellerProcAddressCallback, *mut c_void) -> ImpellerContext;
pub type ImpellerWrapFbo = unsafe extern "C" fn(
    ImpellerContext,
    u64,
    ImpellerPixelFormat,
    *const ImpellerISize,
) -> ImpellerSurface;

// Keep the names and ABI signatures in one table for both link modes.
macro_rules! impeller_api {
    ($($(#[$attr:meta])* $kind:ident $field:ident => $symbol:ident(
        $($arg:ident : $ty:ty),* $(,)?
    ) $(-> $ret:ty)?;)*) => {
        pub struct ImpellerApi {
            #[cfg(not(velora_static_impeller))]
            _library: Library,
            pub loaded_from: String,
            $($(#[$attr])* pub $field: impeller_api!(@type $kind
                unsafe extern "C" fn($($ty),*) $(-> $ret)?),)*
        }

        #[cfg(velora_static_impeller)]
        #[allow(non_snake_case)]
        unsafe extern "C" {
            $($(#[$attr])* fn $symbol($($arg: $ty),*) $(-> $ret)?;)*
        }

        impl ImpellerApi {
            #[cfg(velora_static_impeller)]
            fn linked() -> Self {
                Self {
                    loaded_from: "statically linked Impeller".into(),
                    $($(#[$attr])* $field: impeller_api!(@linked $kind $symbol),)*
                }
            }

            #[cfg(not(velora_static_impeller))]
            pub fn load_from_path(path: &Path) -> Result<Self, String> {
                let library = unsafe { Library::new(path) }
                    .map_err(|error| format!("dlopen failed: {error}"))?;
                Ok(Self {
                    loaded_from: path.display().to_string(),
                    $($(#[$attr])* $field: unsafe {
                        impeller_api!(@load $kind library $symbol)
                    },)*
                    _library: library,
                })
            }
        }
    };
    (@type required $ty:ty) => { $ty };
    (@type optional $ty:ty) => { Option<$ty> };
    (@linked required $symbol:ident) => { $symbol };
    (@linked optional $symbol:ident) => { Some($symbol) };
    (@load required $lib:ident $symbol:ident) => {
        load_sym(&$lib, concat!(stringify!($symbol), "\0").as_bytes())?
    };
    (@load optional $lib:ident $symbol:ident) => {
        load_sym(&$lib, concat!(stringify!($symbol), "\0").as_bytes()).ok()
    };
}

impeller_api! {
    required get_version => ImpellerGetVersion() -> u32;
    optional context_create_opengles_new => ImpellerContextCreateOpenGLESNew(
        version: u32,
        callback: ImpellerProcAddressCallback,
        user_data: *mut c_void,
    ) -> ImpellerContext;
    #[cfg(target_os = "macos")]
    optional context_create_metal_new => ImpellerContextCreateMetalNew(version: u32) -> ImpellerContext;
    #[cfg(target_os = "macos")]
    optional surface_create_wrapped_metal_drawable_new => ImpellerSurfaceCreateWrappedMetalDrawableNew(
        context: ImpellerContext,
        drawable: *mut c_void,
    ) -> ImpellerSurface;
    optional context_create_vulkan_new => ImpellerContextCreateVulkanNew(
        version: u32,
        settings: *const ImpellerContextVulkanSettings,
    ) -> ImpellerContext;
    optional context_get_vulkan_info => ImpellerContextGetVulkanInfo(
        context: ImpellerContext,
        out_vulkan_info: *mut ImpellerContextVulkanInfo,
    ) -> bool;
    required context_release => ImpellerContextRelease(context: ImpellerContext);
    optional vulkan_swapchain_create_new => ImpellerVulkanSwapchainCreateNew(
        context: ImpellerContext,
        vulkan_surface_khr: *mut c_void,
    ) -> ImpellerVulkanSwapchain;
    optional vulkan_swapchain_release => ImpellerVulkanSwapchainRelease(
        swapchain: ImpellerVulkanSwapchain,
    );
    optional vulkan_swapchain_acquire_next_surface_new => ImpellerVulkanSwapchainAcquireNextSurfaceNew(
        swapchain: ImpellerVulkanSwapchain,
    ) -> ImpellerSurface;
    optional surface_create_wrapped_fbo_new => ImpellerSurfaceCreateWrappedFBONew(
        context: ImpellerContext,
        fbo: u64,
        format: ImpellerPixelFormat,
        size: *const ImpellerISize,
    ) -> ImpellerSurface;
    required surface_draw_display_list => ImpellerSurfaceDrawDisplayList(
        surface: ImpellerSurface,
        display_list: ImpellerDisplayList,
    ) -> bool;
    required surface_present => ImpellerSurfacePresent(surface: ImpellerSurface) -> bool;
    required surface_release => ImpellerSurfaceRelease(surface: ImpellerSurface);
    required dl_builder_new => ImpellerDisplayListBuilderNew(
        cull_rect: *const ImpellerRect,
    ) -> ImpellerDisplayListBuilder;
    required dl_builder_create_display_list_new => ImpellerDisplayListBuilderCreateDisplayListNew(
        builder: ImpellerDisplayListBuilder,
    ) -> ImpellerDisplayList;
    required dl_builder_release => ImpellerDisplayListBuilderRelease(
        builder: ImpellerDisplayListBuilder,
    );
    required dl_release => ImpellerDisplayListRelease(display_list: ImpellerDisplayList);
    required dl_builder_save => ImpellerDisplayListBuilderSave(builder: ImpellerDisplayListBuilder);
    required dl_builder_save_layer => ImpellerDisplayListBuilderSaveLayer(
        builder: ImpellerDisplayListBuilder,
        bounds: *const ImpellerRect,
        paint: ImpellerPaint,
        backdrop: ImpellerImageFilter,
    );
    required dl_builder_restore => ImpellerDisplayListBuilderRestore(
        builder: ImpellerDisplayListBuilder,
    );
    required dl_builder_translate => ImpellerDisplayListBuilderTranslate(
        builder: ImpellerDisplayListBuilder,
        x_translation: f32,
        y_translation: f32,
    );
    required dl_builder_scale => ImpellerDisplayListBuilderScale(
        builder: ImpellerDisplayListBuilder,
        x_scale: f32,
        y_scale: f32,
    );
    required dl_builder_transform => ImpellerDisplayListBuilderTransform(
        builder: ImpellerDisplayListBuilder,
        transform: *const ImpellerMatrix,
    );
    required dl_builder_clip_rect => ImpellerDisplayListBuilderClipRect(
        builder: ImpellerDisplayListBuilder,
        rect: *const ImpellerRect,
        op: ImpellerClipOperation,
    );
    required dl_builder_clip_rounded_rect => ImpellerDisplayListBuilderClipRoundedRect(
        builder: ImpellerDisplayListBuilder,
        rect: *const ImpellerRect,
        radii: *const ImpellerRoundingRadii,
        op: ImpellerClipOperation,
    );
    required dl_builder_clip_path => ImpellerDisplayListBuilderClipPath(
        builder: ImpellerDisplayListBuilder,
        path: ImpellerPath,
        op: ImpellerClipOperation,
    );
    required dl_builder_draw_paint => ImpellerDisplayListBuilderDrawPaint(
        builder: ImpellerDisplayListBuilder,
        paint: ImpellerPaint,
    );
    required dl_builder_draw_rect => ImpellerDisplayListBuilderDrawRect(
        builder: ImpellerDisplayListBuilder,
        rect: *const ImpellerRect,
        paint: ImpellerPaint,
    );
    required dl_builder_draw_rounded_rect => ImpellerDisplayListBuilderDrawRoundedRect(
        builder: ImpellerDisplayListBuilder,
        rect: *const ImpellerRect,
        radii: *const ImpellerRoundingRadii,
        paint: ImpellerPaint,
    );
    required dl_builder_draw_line => ImpellerDisplayListBuilderDrawLine(
        builder: ImpellerDisplayListBuilder,
        from: *const ImpellerPoint,
        to: *const ImpellerPoint,
        paint: ImpellerPaint,
    );
    required dl_builder_draw_path => ImpellerDisplayListBuilderDrawPath(
        builder: ImpellerDisplayListBuilder,
        path: ImpellerPath,
        paint: ImpellerPaint,
    );
    required dl_builder_draw_texture_rect => ImpellerDisplayListBuilderDrawTextureRect(
        builder: ImpellerDisplayListBuilder,
        texture: ImpellerTexture,
        src_rect: *const ImpellerRect,
        dst_rect: *const ImpellerRect,
        sampling: ImpellerTextureSampling,
        paint: ImpellerPaint,
    );
    required paint_new => ImpellerPaintNew() -> ImpellerPaint;
    required paint_release => ImpellerPaintRelease(paint: ImpellerPaint);
    required paint_set_color => ImpellerPaintSetColor(paint: ImpellerPaint, color: *const ImpellerColor);
    required paint_set_draw_style => ImpellerPaintSetDrawStyle(
        paint: ImpellerPaint,
        style: ImpellerDrawStyle,
    );
    required paint_set_stroke_width => ImpellerPaintSetStrokeWidth(paint: ImpellerPaint, width: f32);
    required paint_set_blend_mode => ImpellerPaintSetBlendMode(
        paint: ImpellerPaint,
        mode: ImpellerBlendMode,
    );
    required paint_set_stroke_cap => ImpellerPaintSetStrokeCap(
        paint: ImpellerPaint,
        cap: ImpellerStrokeCap,
    );
    required paint_set_stroke_join => ImpellerPaintSetStrokeJoin(
        paint: ImpellerPaint,
        join: ImpellerStrokeJoin,
    );
    required paint_set_stroke_miter => ImpellerPaintSetStrokeMiter(paint: ImpellerPaint, miter: f32);
    required image_filter_create_blur_new => ImpellerImageFilterCreateBlurNew(
        x_sigma: f32, y_sigma: f32, tile_mode: ImpellerTileMode,
    ) -> ImpellerImageFilter;
    required image_filter_release => ImpellerImageFilterRelease(filter: ImpellerImageFilter);
    required paint_set_image_filter => ImpellerPaintSetImageFilter(paint: ImpellerPaint, filter: ImpellerImageFilter);
    required paint_set_color_filter => ImpellerPaintSetColorFilter(
        paint: ImpellerPaint,
        color_filter: ImpellerColorFilter,
    );
    required paint_set_color_source => ImpellerPaintSetColorSource(
        paint: ImpellerPaint,
        color_source: ImpellerColorSource,
    );
    required color_source_create_linear_gradient_new => ImpellerColorSourceCreateLinearGradientNew(
        start_point: *const ImpellerPoint,
        end_point: *const ImpellerPoint,
        stop_count: u32,
        colors: *const ImpellerColor,
        stops: *const f32,
        tile_mode: ImpellerTileMode,
        transformation: *const ImpellerMatrix,
    ) -> ImpellerColorSource;
    required color_source_create_radial_gradient_new => ImpellerColorSourceCreateRadialGradientNew(
        center: *const ImpellerPoint,
        radius: f32,
        stop_count: u32,
        colors: *const ImpellerColor,
        stops: *const f32,
        tile_mode: ImpellerTileMode,
        transformation: *const ImpellerMatrix,
    ) -> ImpellerColorSource;
    required color_source_release => ImpellerColorSourceRelease(color_source: ImpellerColorSource);
    required color_filter_create_blend_new => ImpellerColorFilterCreateBlendNew(
        color: *const ImpellerColor,
        blend_mode: ImpellerBlendMode,
    ) -> ImpellerColorFilter;
    required color_filter_release => ImpellerColorFilterRelease(color_filter: ImpellerColorFilter);
    required path_builder_new => ImpellerPathBuilderNew() -> ImpellerPathBuilder;
    required path_builder_release => ImpellerPathBuilderRelease(builder: ImpellerPathBuilder);
    required path_builder_move_to => ImpellerPathBuilderMoveTo(
        builder: ImpellerPathBuilder,
        location: *const ImpellerPoint,
    );
    required path_builder_line_to => ImpellerPathBuilderLineTo(
        builder: ImpellerPathBuilder,
        location: *const ImpellerPoint,
    );
    required path_builder_quadratic_curve_to => ImpellerPathBuilderQuadraticCurveTo(
        builder: ImpellerPathBuilder,
        control_point: *const ImpellerPoint,
        end_point: *const ImpellerPoint,
    );
    required path_builder_cubic_curve_to => ImpellerPathBuilderCubicCurveTo(
        builder: ImpellerPathBuilder,
        control_point_1: *const ImpellerPoint,
        control_point_2: *const ImpellerPoint,
        end_point: *const ImpellerPoint,
    );
    required path_builder_close => ImpellerPathBuilderClose(builder: ImpellerPathBuilder);
    required path_builder_copy_path_new => ImpellerPathBuilderCopyPathNew(
        builder: ImpellerPathBuilder,
        fill: ImpellerFillType,
    ) -> ImpellerPath;
    required path_release => ImpellerPathRelease(path: ImpellerPath);
    required texture_create_with_contents_new => ImpellerTextureCreateWithContentsNew(
        context: ImpellerContext,
        descriptor: *const ImpellerTextureDescriptor,
        contents: *const ImpellerMapping,
        contents_on_release_user_data: *mut c_void,
    ) -> ImpellerTexture;
    required texture_release => ImpellerTextureRelease(texture: ImpellerTexture);
}

static IMPELLER_API: OnceLock<Result<ImpellerApi, String>> = OnceLock::new();

pub fn platform_lib_name() -> &'static str {
    if cfg!(target_os = "windows") {
        "impeller.dll"
    } else if cfg!(target_os = "macos") {
        "libimpeller.dylib"
    } else {
        "libimpeller.so"
    }
}

fn target_os_arch_dirs() -> Vec<String> {
    let os = std::env::consts::OS;
    let arch = std::env::consts::ARCH;
    let mut dirs = vec![format!("{os}-{arch}")];
    if arch == "x86_64" {
        dirs.push(format!("{os}-x64"));
    } else if arch == "aarch64" {
        dirs.push(format!("{os}-arm64"));
    }
    dirs
}

/// Discovers candidate paths for `libimpeller` in strict priority order:
/// 1. `IMPELLER_LIB_DIR`
/// 2. Repo-relative `third_party/impeller/<target-os>-<target-arch>/`
/// 3. System default paths (`/usr/lib`, `/usr/local/lib`) + bare library name
pub fn discover_library_candidates() -> Vec<PathBuf> {
    let lib_name = platform_lib_name();
    let mut candidates = Vec::new();

    if let Ok(env_dir) = std::env::var("IMPELLER_LIB_DIR") {
        let trimmed = env_dir.trim();
        if !trimmed.is_empty() {
            let base = PathBuf::from(trimmed);
            if base.is_file() {
                candidates.push(base);
            } else {
                candidates.push(base.join(lib_name));
                candidates.push(base.join("lib").join(lib_name));
            }
        }
    }

    let os_arch_dirs = target_os_arch_dirs();
    let mut roots = vec![PathBuf::from(env!("CARGO_MANIFEST_DIR"))];
    if let Ok(exe) = std::env::current_exe() {
        if let Some(exe_dir) = exe.parent() {
            candidates.push(exe_dir.join(lib_name));
            let mut cur: Option<&Path> = Some(exe_dir);
            for _ in 0..8 {
                if let Some(dir) = cur {
                    roots.push(dir.to_path_buf());
                    cur = dir.parent();
                }
            }
        }
    }
    if let Ok(cwd) = std::env::current_dir() {
        let mut cur: Option<&Path> = Some(&cwd);
        for _ in 0..6 {
            if let Some(dir) = cur {
                roots.push(dir.to_path_buf());
                cur = dir.parent();
            }
        }
    }

    for root in roots {
        for sub in &os_arch_dirs {
            candidates.push(
                root.join("third_party")
                    .join("impeller")
                    .join(sub)
                    .join(lib_name),
            );
            candidates.push(
                root.join("backend")
                    .join("crates")
                    .join("wpf-impeller-backend")
                    .join("third_party")
                    .join("impeller")
                    .join(sub)
                    .join(lib_name),
            );
        }
    }

    if !cfg!(target_os = "windows") {
        candidates.push(PathBuf::from("/usr/lib").join(lib_name));
        candidates.push(PathBuf::from("/usr/local/lib").join(lib_name));
    }

    candidates.push(PathBuf::from(lib_name));
    candidates
}

#[cfg(not(velora_static_impeller))]
unsafe fn load_sym<T: Copy>(lib: &Library, name: &[u8]) -> Result<T, String> {
    let sym = unsafe { lib.get::<T>(name) }
        .map_err(|e| format!("missing symbol {}: {e}", String::from_utf8_lossy(name)))?;
    Ok(*sym)
}

impl ImpellerApi {
    pub fn global() -> Result<&'static Self, String> {
        #[cfg(velora_static_impeller)]
        let load = || Ok(Self::linked());
        #[cfg(not(velora_static_impeller))]
        let load = Self::load_discovered;

        IMPELLER_API
            .get_or_init(load)
            .as_ref()
            .map_err(Clone::clone)
    }

    #[cfg(not(velora_static_impeller))]
    pub fn load_discovered() -> Result<Self, String> {
        let mut errors = Vec::new();
        for candidate in discover_library_candidates() {
            // Skip explicit non-existent file paths to keep error messages focused,
            // while still trying bare library names via OS loader search paths.
            let is_bare = candidate.components().count() == 1;
            if !is_bare && !candidate.is_file() {
                continue;
            }
            match Self::load_from_path(&candidate) {
                Ok(api) => return Ok(api),
                Err(err) => errors.push(format!("{}: {err}", candidate.display())),
            }
        }

        if errors.is_empty() {
            Err(format!(
                "Could not locate '{}' in IMPELLER_LIB_DIR, third_party/impeller/<os>-<arch>/, or system library paths",
                platform_lib_name()
            ))
        } else {
            Err(format!(
                "Failed to load '{}': {}",
                platform_lib_name(),
                errors.join("; ")
            ))
        }
    }

    pub fn version(&self) -> u32 {
        unsafe { (self.get_version)() }
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use std::mem::size_of;

    #[test]
    fn impeller_c_abi_struct_layouts_match_header() {
        assert_eq!(size_of::<ImpellerRect>(), 16);
        assert_eq!(size_of::<ImpellerPoint>(), 8);
        assert_eq!(size_of::<ImpellerSize>(), 8);
        assert_eq!(size_of::<ImpellerISize>(), 16);
        assert_eq!(size_of::<ImpellerMatrix>(), 64);
        assert_eq!(size_of::<ImpellerRoundingRadii>(), 32);
        assert_eq!(size_of::<ImpellerColor>(), 20);
        assert_eq!(size_of::<ImpellerTextureDescriptor>(), 32);
        assert_eq!(std::mem::offset_of!(ImpellerTextureDescriptor, size), 8);
        assert_eq!(
            std::mem::offset_of!(ImpellerTextureDescriptor, mip_count),
            24
        );
        assert_eq!(size_of::<ImpellerMapping>(), 24);
        assert_eq!(
            size_of::<ImpellerContextVulkanInfo>(),
            3 * size_of::<*mut c_void>() + 8
        );
        assert_eq!(IMPELLER_VERSION, 0x20404000);
    }

    #[test]
    fn candidate_discovery_returns_non_empty_list() {
        let candidates = discover_library_candidates();
        assert!(!candidates.is_empty());
        assert_eq!(
            candidates.last().unwrap(),
            &PathBuf::from(platform_lib_name())
        );
    }

    #[cfg(velora_static_impeller)]
    #[test]
    fn linked_impeller_reports_compatible_version() {
        let api = ImpellerApi::global().unwrap();
        assert_eq!(api.loaded_from, "statically linked Impeller");
        super::super::impeller::negotiate_impeller_version(api).unwrap();
    }

    #[cfg(not(velora_static_impeller))]
    #[test]
    fn loads_real_libimpeller_when_present_in_env() {
        if let Ok(dir) = std::env::var("IMPELLER_LIB_DIR") {
            let api = ImpellerApi::load_discovered()
                .expect("expected libimpeller to load when IMPELLER_LIB_DIR is set");
            let v = api.version();
            assert_eq!(v >> 29, 1);
            assert_eq!((v >> 22) & 0x7f, 1);
            assert!(!dir.is_empty());
        }
    }
}
