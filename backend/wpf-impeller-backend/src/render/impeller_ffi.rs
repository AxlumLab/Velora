//! Dynamic FFI bindings for Flutter's standalone Impeller C API (`impeller.h`).
//!
//! Uses `libloading` at runtime so that builds and headless CI (`SoftwareSurface`)
//! succeed even when `libimpeller` is not pre-installed on the host machine.

#![allow(dead_code, non_camel_case_types)]

use std::ffi::{c_char, c_void};
use std::path::{Path, PathBuf};
use std::sync::OnceLock;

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

pub struct ImpellerApi {
    _library: Library,
    pub loaded_from: String,

    // Version
    pub get_version: unsafe extern "C" fn() -> u32,

    // Context / Surface
    pub context_create_opengles_new: unsafe extern "C" fn(
        version: u32,
        gl_proc_address_callback: ImpellerProcAddressCallback,
        gl_proc_address_callback_user_data: *mut c_void,
    ) -> ImpellerContext,
    pub context_create_vulkan_new: Option<
        unsafe extern "C" fn(
            version: u32,
            settings: *const ImpellerContextVulkanSettings,
        ) -> ImpellerContext,
    >,
    pub context_get_vulkan_info: Option<
        unsafe extern "C" fn(
            context: ImpellerContext,
            out_vulkan_info: *mut ImpellerContextVulkanInfo,
        ) -> bool,
    >,
    pub context_release: unsafe extern "C" fn(context: ImpellerContext),
    pub vulkan_swapchain_create_new: Option<
        unsafe extern "C" fn(
            context: ImpellerContext,
            vulkan_surface_khr: *mut c_void,
        ) -> ImpellerVulkanSwapchain,
    >,
    pub vulkan_swapchain_release:
        Option<unsafe extern "C" fn(swapchain: ImpellerVulkanSwapchain)>,
    pub vulkan_swapchain_acquire_next_surface_new:
        Option<unsafe extern "C" fn(swapchain: ImpellerVulkanSwapchain) -> ImpellerSurface>,
    pub surface_create_wrapped_fbo_new: unsafe extern "C" fn(
        context: ImpellerContext,
        fbo: u64,
        format: ImpellerPixelFormat,
        size: *const ImpellerISize,
    ) -> ImpellerSurface,
    pub surface_draw_display_list:
        unsafe extern "C" fn(surface: ImpellerSurface, display_list: ImpellerDisplayList) -> bool,
    pub surface_present: unsafe extern "C" fn(surface: ImpellerSurface) -> bool,
    pub surface_release: unsafe extern "C" fn(surface: ImpellerSurface),

    // DisplayListBuilder / DisplayList
    pub dl_builder_new:
        unsafe extern "C" fn(cull_rect: *const ImpellerRect) -> ImpellerDisplayListBuilder,
    pub dl_builder_create_display_list_new:
        unsafe extern "C" fn(builder: ImpellerDisplayListBuilder) -> ImpellerDisplayList,
    pub dl_builder_release: unsafe extern "C" fn(builder: ImpellerDisplayListBuilder),
    pub dl_release: unsafe extern "C" fn(display_list: ImpellerDisplayList),
    pub dl_builder_save: unsafe extern "C" fn(builder: ImpellerDisplayListBuilder),
    pub dl_builder_save_layer: unsafe extern "C" fn(
        builder: ImpellerDisplayListBuilder,
        bounds: *const ImpellerRect,
        paint: ImpellerPaint,
        backdrop: ImpellerImageFilter,
    ),
    pub dl_builder_restore: unsafe extern "C" fn(builder: ImpellerDisplayListBuilder),
    pub dl_builder_translate:
        unsafe extern "C" fn(builder: ImpellerDisplayListBuilder, x_translation: f32, y_translation: f32),
    pub dl_builder_scale:
        unsafe extern "C" fn(builder: ImpellerDisplayListBuilder, x_scale: f32, y_scale: f32),
    pub dl_builder_transform:
        unsafe extern "C" fn(builder: ImpellerDisplayListBuilder, transform: *const ImpellerMatrix),
    pub dl_builder_clip_rect: unsafe extern "C" fn(
        builder: ImpellerDisplayListBuilder,
        rect: *const ImpellerRect,
        op: ImpellerClipOperation,
    ),
    pub dl_builder_clip_rounded_rect: unsafe extern "C" fn(
        builder: ImpellerDisplayListBuilder,
        rect: *const ImpellerRect,
        radii: *const ImpellerRoundingRadii,
        op: ImpellerClipOperation,
    ),
    pub dl_builder_clip_path: unsafe extern "C" fn(
        builder: ImpellerDisplayListBuilder,
        path: ImpellerPath,
        op: ImpellerClipOperation,
    ),
    pub dl_builder_draw_paint:
        unsafe extern "C" fn(builder: ImpellerDisplayListBuilder, paint: ImpellerPaint),
    pub dl_builder_draw_rect: unsafe extern "C" fn(
        builder: ImpellerDisplayListBuilder,
        rect: *const ImpellerRect,
        paint: ImpellerPaint,
    ),
    pub dl_builder_draw_rounded_rect: unsafe extern "C" fn(
        builder: ImpellerDisplayListBuilder,
        rect: *const ImpellerRect,
        radii: *const ImpellerRoundingRadii,
        paint: ImpellerPaint,
    ),
    pub dl_builder_draw_line: unsafe extern "C" fn(
        builder: ImpellerDisplayListBuilder,
        from: *const ImpellerPoint,
        to: *const ImpellerPoint,
        paint: ImpellerPaint,
    ),
    pub dl_builder_draw_path: unsafe extern "C" fn(
        builder: ImpellerDisplayListBuilder,
        path: ImpellerPath,
        paint: ImpellerPaint,
    ),
    pub dl_builder_draw_texture_rect: unsafe extern "C" fn(
        builder: ImpellerDisplayListBuilder,
        texture: ImpellerTexture,
        src_rect: *const ImpellerRect,
        dst_rect: *const ImpellerRect,
        sampling: ImpellerTextureSampling,
        paint: ImpellerPaint,
    ),

    // Paint / Path / Texture
    pub paint_new: unsafe extern "C" fn() -> ImpellerPaint,
    pub paint_release: unsafe extern "C" fn(paint: ImpellerPaint),
    pub paint_set_color:
        unsafe extern "C" fn(paint: ImpellerPaint, color: *const ImpellerColor),
    pub paint_set_draw_style:
        unsafe extern "C" fn(paint: ImpellerPaint, style: ImpellerDrawStyle),
    pub paint_set_stroke_width: unsafe extern "C" fn(paint: ImpellerPaint, width: f32),
    pub paint_set_blend_mode:
        unsafe extern "C" fn(paint: ImpellerPaint, mode: ImpellerBlendMode),
    pub paint_set_stroke_cap:
        unsafe extern "C" fn(paint: ImpellerPaint, cap: ImpellerStrokeCap),
    pub paint_set_stroke_join:
        unsafe extern "C" fn(paint: ImpellerPaint, join: ImpellerStrokeJoin),
    pub paint_set_stroke_miter: unsafe extern "C" fn(paint: ImpellerPaint, miter: f32),
    pub paint_set_color_filter:
        unsafe extern "C" fn(paint: ImpellerPaint, color_filter: ImpellerColorFilter),
    pub paint_set_color_source:
        unsafe extern "C" fn(paint: ImpellerPaint, color_source: ImpellerColorSource),
    pub color_source_create_linear_gradient_new: unsafe extern "C" fn(
        start_point: *const ImpellerPoint,
        end_point: *const ImpellerPoint,
        stop_count: u32,
        colors: *const ImpellerColor,
        stops: *const f32,
        tile_mode: ImpellerTileMode,
        transformation: *const ImpellerMatrix,
    ) -> ImpellerColorSource,
    pub color_source_create_radial_gradient_new: unsafe extern "C" fn(
        center: *const ImpellerPoint,
        radius: f32,
        stop_count: u32,
        colors: *const ImpellerColor,
        stops: *const f32,
        tile_mode: ImpellerTileMode,
        transformation: *const ImpellerMatrix,
    ) -> ImpellerColorSource,
    pub color_source_release: unsafe extern "C" fn(color_source: ImpellerColorSource),
    pub color_filter_create_blend_new: unsafe extern "C" fn(
        color: *const ImpellerColor,
        blend_mode: ImpellerBlendMode,
    ) -> ImpellerColorFilter,
    pub color_filter_release: unsafe extern "C" fn(color_filter: ImpellerColorFilter),
    pub path_builder_new: unsafe extern "C" fn() -> ImpellerPathBuilder,
    pub path_builder_release: unsafe extern "C" fn(builder: ImpellerPathBuilder),
    pub path_builder_move_to:
        unsafe extern "C" fn(builder: ImpellerPathBuilder, location: *const ImpellerPoint),
    pub path_builder_line_to:
        unsafe extern "C" fn(builder: ImpellerPathBuilder, location: *const ImpellerPoint),
    pub path_builder_quadratic_curve_to: unsafe extern "C" fn(
        builder: ImpellerPathBuilder,
        control_point: *const ImpellerPoint,
        end_point: *const ImpellerPoint,
    ),
    pub path_builder_cubic_curve_to: unsafe extern "C" fn(
        builder: ImpellerPathBuilder,
        control_point_1: *const ImpellerPoint,
        control_point_2: *const ImpellerPoint,
        end_point: *const ImpellerPoint,
    ),
    pub path_builder_close: unsafe extern "C" fn(builder: ImpellerPathBuilder),
    pub path_builder_copy_path_new: unsafe extern "C" fn(
        builder: ImpellerPathBuilder,
        fill: ImpellerFillType,
    ) -> ImpellerPath,
    pub path_release: unsafe extern "C" fn(path: ImpellerPath),
    pub texture_create_with_contents_new: unsafe extern "C" fn(
        context: ImpellerContext,
        descriptor: *const ImpellerTextureDescriptor,
        contents: *const ImpellerMapping,
        contents_on_release_user_data: *mut c_void,
    ) -> ImpellerTexture,
    pub texture_release: unsafe extern "C" fn(texture: ImpellerTexture),
}

// SAFETY: Resolved function pointers are process-wide symbols backed by the owned `Library` handle.
unsafe impl Send for ImpellerApi {}
unsafe impl Sync for ImpellerApi {}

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
    let mut roots = Vec::new();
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

unsafe fn load_sym<T: Copy>(lib: &Library, name: &[u8]) -> Result<T, String> {
    let sym = unsafe { lib.get::<T>(name) }
        .map_err(|e| format!("missing symbol {}: {e}", String::from_utf8_lossy(name)))?;
    Ok(*sym)
}

impl ImpellerApi {
    pub fn global() -> Result<&'static Self, String> {
        IMPELLER_API
            .get_or_init(Self::load_discovered)
            .as_ref()
            .map_err(Clone::clone)
    }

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

    pub fn load_from_path(path: &Path) -> Result<Self, String> {
        let library = unsafe { Library::new(path) }
            .map_err(|e| format!("dlopen failed: {e}"))?;

        unsafe {
            let get_version = load_sym(&library, b"ImpellerGetVersion\0")?;
            let context_create_opengles_new =
                load_sym(&library, b"ImpellerContextCreateOpenGLESNew\0")?;
            let context_create_vulkan_new =
                load_sym(&library, b"ImpellerContextCreateVulkanNew\0").ok();
            let context_get_vulkan_info =
                load_sym(&library, b"ImpellerContextGetVulkanInfo\0").ok();
            let context_release = load_sym(&library, b"ImpellerContextRelease\0")?;
            let vulkan_swapchain_create_new =
                load_sym(&library, b"ImpellerVulkanSwapchainCreateNew\0").ok();
            let vulkan_swapchain_release =
                load_sym(&library, b"ImpellerVulkanSwapchainRelease\0").ok();
            let vulkan_swapchain_acquire_next_surface_new =
                load_sym(&library, b"ImpellerVulkanSwapchainAcquireNextSurfaceNew\0").ok();
            let surface_create_wrapped_fbo_new =
                load_sym(&library, b"ImpellerSurfaceCreateWrappedFBONew\0")?;
            let surface_draw_display_list =
                load_sym(&library, b"ImpellerSurfaceDrawDisplayList\0")?;
            let surface_present = load_sym(&library, b"ImpellerSurfacePresent\0")?;
            let surface_release = load_sym(&library, b"ImpellerSurfaceRelease\0")?;

            let dl_builder_new = load_sym(&library, b"ImpellerDisplayListBuilderNew\0")?;
            let dl_builder_create_display_list_new =
                load_sym(&library, b"ImpellerDisplayListBuilderCreateDisplayListNew\0")?;
            let dl_builder_release =
                load_sym(&library, b"ImpellerDisplayListBuilderRelease\0")?;
            let dl_release = load_sym(&library, b"ImpellerDisplayListRelease\0")?;
            let dl_builder_save = load_sym(&library, b"ImpellerDisplayListBuilderSave\0")?;
            let dl_builder_save_layer =
                load_sym(&library, b"ImpellerDisplayListBuilderSaveLayer\0")?;
            let dl_builder_restore =
                load_sym(&library, b"ImpellerDisplayListBuilderRestore\0")?;
            let dl_builder_translate =
                load_sym(&library, b"ImpellerDisplayListBuilderTranslate\0")?;
            let dl_builder_scale = load_sym(&library, b"ImpellerDisplayListBuilderScale\0")?;
            let dl_builder_transform =
                load_sym(&library, b"ImpellerDisplayListBuilderTransform\0")?;
            let dl_builder_clip_rect =
                load_sym(&library, b"ImpellerDisplayListBuilderClipRect\0")?;
            let dl_builder_clip_rounded_rect =
                load_sym(&library, b"ImpellerDisplayListBuilderClipRoundedRect\0")?;
            let dl_builder_clip_path =
                load_sym(&library, b"ImpellerDisplayListBuilderClipPath\0")?;
            let dl_builder_draw_paint =
                load_sym(&library, b"ImpellerDisplayListBuilderDrawPaint\0")?;
            let dl_builder_draw_rect =
                load_sym(&library, b"ImpellerDisplayListBuilderDrawRect\0")?;
            let dl_builder_draw_rounded_rect =
                load_sym(&library, b"ImpellerDisplayListBuilderDrawRoundedRect\0")?;
            let dl_builder_draw_line =
                load_sym(&library, b"ImpellerDisplayListBuilderDrawLine\0")?;
            let dl_builder_draw_path =
                load_sym(&library, b"ImpellerDisplayListBuilderDrawPath\0")?;
            let dl_builder_draw_texture_rect =
                load_sym(&library, b"ImpellerDisplayListBuilderDrawTextureRect\0")?;

            let paint_new = load_sym(&library, b"ImpellerPaintNew\0")?;
            let paint_release = load_sym(&library, b"ImpellerPaintRelease\0")?;
            let paint_set_color = load_sym(&library, b"ImpellerPaintSetColor\0")?;
            let paint_set_draw_style = load_sym(&library, b"ImpellerPaintSetDrawStyle\0")?;
            let paint_set_stroke_width = load_sym(&library, b"ImpellerPaintSetStrokeWidth\0")?;
            let paint_set_blend_mode = load_sym(&library, b"ImpellerPaintSetBlendMode\0")?;
            let paint_set_stroke_cap = load_sym(&library, b"ImpellerPaintSetStrokeCap\0")?;
            let paint_set_stroke_join = load_sym(&library, b"ImpellerPaintSetStrokeJoin\0")?;
            let paint_set_stroke_miter = load_sym(&library, b"ImpellerPaintSetStrokeMiter\0")?;
            let paint_set_color_filter = load_sym(&library, b"ImpellerPaintSetColorFilter\0")?;
            let paint_set_color_source = load_sym(&library, b"ImpellerPaintSetColorSource\0")?;
            let color_source_create_linear_gradient_new =
                load_sym(&library, b"ImpellerColorSourceCreateLinearGradientNew\0")?;
            let color_source_create_radial_gradient_new =
                load_sym(&library, b"ImpellerColorSourceCreateRadialGradientNew\0")?;
            let color_source_release = load_sym(&library, b"ImpellerColorSourceRelease\0")?;
            let color_filter_create_blend_new =
                load_sym(&library, b"ImpellerColorFilterCreateBlendNew\0")?;
            let color_filter_release = load_sym(&library, b"ImpellerColorFilterRelease\0")?;
            let path_builder_new = load_sym(&library, b"ImpellerPathBuilderNew\0")?;
            let path_builder_release = load_sym(&library, b"ImpellerPathBuilderRelease\0")?;
            let path_builder_move_to = load_sym(&library, b"ImpellerPathBuilderMoveTo\0")?;
            let path_builder_line_to = load_sym(&library, b"ImpellerPathBuilderLineTo\0")?;
            let path_builder_quadratic_curve_to =
                load_sym(&library, b"ImpellerPathBuilderQuadraticCurveTo\0")?;
            let path_builder_cubic_curve_to =
                load_sym(&library, b"ImpellerPathBuilderCubicCurveTo\0")?;
            let path_builder_close = load_sym(&library, b"ImpellerPathBuilderClose\0")?;
            let path_builder_copy_path_new =
                load_sym(&library, b"ImpellerPathBuilderCopyPathNew\0")?;
            let path_release = load_sym(&library, b"ImpellerPathRelease\0")?;
            let texture_create_with_contents_new =
                load_sym(&library, b"ImpellerTextureCreateWithContentsNew\0")?;
            let texture_release = load_sym(&library, b"ImpellerTextureRelease\0")?;

            Ok(Self {
                _library: library,
                loaded_from: path.display().to_string(),
                get_version,
                context_create_opengles_new,
                context_create_vulkan_new,
                context_get_vulkan_info,
                context_release,
                vulkan_swapchain_create_new,
                vulkan_swapchain_release,
                vulkan_swapchain_acquire_next_surface_new,
                surface_create_wrapped_fbo_new,
                surface_draw_display_list,
                surface_present,
                surface_release,
                dl_builder_new,
                dl_builder_create_display_list_new,
                dl_builder_release,
                dl_release,
                dl_builder_save,
                dl_builder_save_layer,
                dl_builder_restore,
                dl_builder_translate,
                dl_builder_scale,
                dl_builder_transform,
                dl_builder_clip_rect,
                dl_builder_clip_rounded_rect,
                dl_builder_clip_path,
                dl_builder_draw_paint,
                dl_builder_draw_rect,
                dl_builder_draw_rounded_rect,
                dl_builder_draw_line,
                dl_builder_draw_path,
                dl_builder_draw_texture_rect,
                paint_new,
                paint_release,
                paint_set_color,
                paint_set_draw_style,
                paint_set_stroke_width,
                paint_set_blend_mode,
                paint_set_stroke_cap,
                paint_set_stroke_join,
                paint_set_stroke_miter,
                paint_set_color_filter,
                paint_set_color_source,
                color_source_create_linear_gradient_new,
                color_source_create_radial_gradient_new,
                color_source_release,
                color_filter_create_blend_new,
                color_filter_release,
                path_builder_new,
                path_builder_release,
                path_builder_move_to,
                path_builder_line_to,
                path_builder_quadratic_curve_to,
                path_builder_cubic_curve_to,
                path_builder_close,
                path_builder_copy_path_new,
                path_release,
                texture_create_with_contents_new,
                texture_release,
            })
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
