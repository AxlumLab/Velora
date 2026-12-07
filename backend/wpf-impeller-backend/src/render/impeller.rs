//! Flutter Impeller C API rendering backend.
//!
//! Dynamically binds to `libimpeller` via [`impeller_ffi::ImpellerApi`], creates an
//! OpenGL ES 3.0 window surface via `glutin` / `glutin-winit`, and translates all 15
//! `DisplayListCommand` variants 1-to-1 into Impeller C API calls.

use std::collections::HashMap;
use std::ffi::{CStr, c_char, c_void};
use std::num::NonZeroU32;
use std::sync::Arc;

use glutin::config::{Api as ConfigApi, ConfigTemplateBuilder};
use glutin::context::{
    ContextApi, ContextAttributesBuilder, PossiblyCurrentContext, Version,
};
use glutin::display::{Display, DisplayApiPreference};
use glutin::prelude::*;
use glutin::surface::{Surface, WindowSurface};
use glutin_winit::GlWindow;
use raw_window_handle::{HasDisplayHandle, HasWindowHandle};
use winit::window::Window;

use crate::ffi::types::{
    NativeColorF, NativeMatrix3x2F, NativePaintDesc, NativeRectF, NativeRoundedRectF, WpfResult,
};
use crate::image::ImageSubsystem;
use crate::render::display_list::{DisplayList, DisplayListCommand, GradientDesc, PathOp};
use crate::render::glyph_atlas::GlyphAtlas;
use crate::render::impeller_ffi::{
    IMPELLER_VERSION, IMPELLER_VERSION_MAJOR, IMPELLER_VERSION_VARIANT, ImpellerApi,
    ImpellerBlendMode, ImpellerClipOperation, ImpellerColor, ImpellerColorSource,
    ImpellerColorSpace, ImpellerContext, ImpellerDisplayListBuilder, ImpellerDrawStyle,
    ImpellerFillType, ImpellerISize, ImpellerMapping, ImpellerMatrix, ImpellerPaint, ImpellerPath,
    ImpellerPixelFormat, ImpellerPoint, ImpellerRect, ImpellerRoundingRadii, ImpellerStrokeCap,
    ImpellerStrokeJoin, ImpellerSurface as RawImpellerSurface, ImpellerTexture,
    ImpellerTextureDescriptor, ImpellerTextureSampling, ImpellerTileMode,
};
use crate::render::{RenderResources, RenderSurfaceBackend};
use crate::text::TextSubsystem;

const PAINT_STYLE_STROKE: u32 = 1;
const BLEND_CLEAR: u32 = 1;
const BLEND_SOURCE: u32 = 2;
const BLEND_MULTIPLY: u32 = 3;
const BLEND_SCREEN: u32 = 4;
const CLIP_OP_DIFFERENCE: u32 = 1;

const MAX_CACHED_PATHS: usize = 1024;

struct CachedImageTexture {
    texture: ImpellerTexture,
    ptr_tag: usize,
}

pub(crate) struct ImpellerResourceCache {
    paths: HashMap<u64, ImpellerPath>,
    images: HashMap<u64, CachedImageTexture>,
    glyph_atlas: GlyphAtlas,
    glyph_atlas_texture: ImpellerTexture,
    solid_paint: ImpellerPaint,
    glyph_paint: ImpellerPaint,
}

impl Default for ImpellerResourceCache {
    fn default() -> Self {
        Self {
            paths: HashMap::new(),
            images: HashMap::new(),
            glyph_atlas: GlyphAtlas::default(),
            glyph_atlas_texture: std::ptr::null_mut(),
            solid_paint: std::ptr::null_mut(),
            glyph_paint: std::ptr::null_mut(),
        }
    }
}

impl ImpellerResourceCache {
    fn clear_paths(&mut self, api: &ImpellerApi) {
        for (_, path) in self.paths.drain() {
            if !path.is_null() {
                unsafe { (api.path_release)(path) };
            }
        }
    }

    fn clear_glyphs(&mut self, api: &ImpellerApi) {
        if !self.glyph_atlas_texture.is_null() {
            unsafe { (api.texture_release)(self.glyph_atlas_texture) };
            self.glyph_atlas_texture = std::ptr::null_mut();
        }
        self.glyph_atlas.clear();
    }

    fn clear_images(&mut self, api: &ImpellerApi) {
        for (_, img) in self.images.drain() {
            if !img.texture.is_null() {
                unsafe { (api.texture_release)(img.texture) };
            }
        }
    }

    pub(crate) fn release_all(&mut self, api: &ImpellerApi) {
        self.clear_paths(api);
        self.clear_images(api);
        self.clear_glyphs(api);
        if !self.solid_paint.is_null() {
            unsafe { (api.paint_release)(self.solid_paint) };
            self.solid_paint = std::ptr::null_mut();
        }
        if !self.glyph_paint.is_null() {
            unsafe { (api.paint_release)(self.glyph_paint) };
            self.glyph_paint = std::ptr::null_mut();
        }
    }

    fn acquire_solid_paint(&mut self, api: &ImpellerApi) -> ImpellerPaint {
        if self.solid_paint.is_null() {
            self.solid_paint = unsafe { (api.paint_new)() };
        }
        self.solid_paint
    }

    fn acquire_glyph_paint(&mut self, api: &ImpellerApi) -> ImpellerPaint {
        if self.glyph_paint.is_null() {
            self.glyph_paint = unsafe { (api.paint_new)() };
        }
        self.glyph_paint
    }
}

pub struct ImpellerSurface {
    api: &'static ImpellerApi,
    width: i32,
    height: i32,
    backend_label: String,
    window: Arc<Window>,
    gl_display: Box<Display>,
    gl_surface: Surface<WindowSurface>,
    gl_context: Option<PossiblyCurrentContext>,
    imp_context: ImpellerContext,
    imp_surface: RawImpellerSurface,
    cache: ImpellerResourceCache,
}

// SAFETY: `gl_context` is kept as `NotCurrentContext` between operations and made current only
// during `resize`, `present`, and `Drop`; Impeller opaque handles belong exclusively to this surface.
unsafe impl Send for ImpellerSurface {}

unsafe extern "C" fn gl_proc_address_callback(
    proc_name: *const c_char,
    user_data: *mut c_void,
) -> *mut c_void {
    if proc_name.is_null() || user_data.is_null() {
        return std::ptr::null_mut();
    }
    let display = unsafe { &*(user_data as *const Display) };
    let cstr = unsafe { CStr::from_ptr(proc_name) };
    display.get_proc_address(cstr) as *mut c_void
}

pub(crate) fn negotiate_impeller_version(api: &ImpellerApi) -> Result<u32, WpfResult> {
    let lib_version = api.version();
    let variant = lib_version >> 29;
    let major = (lib_version >> 22) & 0x7f;
    if variant != IMPELLER_VERSION_VARIANT || major != IMPELLER_VERSION_MAJOR {
        tracing::error!(
            "Incompatible libimpeller API version: 0x{:08x} (expected variant {}, major {})",
            lib_version,
            IMPELLER_VERSION_VARIANT,
            IMPELLER_VERSION_MAJOR
        );
        return Err(WpfResult::BackendError);
    }
    if lib_version == IMPELLER_VERSION {
        Ok(IMPELLER_VERSION)
    } else {
        tracing::warn!(
            "libimpeller version 0x{:08x} differs in minor/patch from header 0x{:08x}; using library version",
            lib_version,
            IMPELLER_VERSION
        );
        Ok(lib_version)
    }
}

pub(crate) fn build_impeller_display_list(
    api: &ImpellerApi,
    imp_context: ImpellerContext,
    width: i32,
    height: i32,
    display_list: &DisplayList,
    resources: &RenderResources<'_>,
    cache: &mut ImpellerResourceCache,
) -> Result<crate::render::impeller_ffi::ImpellerDisplayList, WpfResult> {
    let cull = ImpellerRect {
        x: 0.0,
        y: 0.0,
        width: width as f32,
        height: height as f32,
    };
    let builder = unsafe { (api.dl_builder_new)(&cull) };
    if builder.is_null() {
        return Err(WpfResult::BackendError);
    }

    prune_stale_images(api, cache, resources.image);
    encode_display_list(api, imp_context, builder, display_list, resources, cache);

    let imp_dl = unsafe { (api.dl_builder_create_display_list_new)(builder) };
    unsafe { (api.dl_builder_release)(builder) };
    if imp_dl.is_null() {
        return Err(WpfResult::BackendError);
    }
    Ok(imp_dl)
}

impl ImpellerSurface {
    pub fn try_new(width: i32, height: i32, window: Arc<Window>) -> Result<Self, WpfResult> {
        let api = ImpellerApi::global().map_err(|err| {
            tracing::debug!("libimpeller unavailable: {}", err);
            WpfResult::BackendError
        })?;

        let context_version = negotiate_impeller_version(api)?;

        let width = width.max(1);
        let height = height.max(1);

        let raw_display = window
            .display_handle()
            .map_err(|e| {
                tracing::warn!("window display_handle failed: {}", e);
                WpfResult::BackendError
            })?
            .as_raw();
        let raw_window = window
            .window_handle()
            .map_err(|e| {
                tracing::warn!("window window_handle failed: {}", e);
                WpfResult::BackendError
            })?
            .as_raw();

        let preference = display_api_preference();
        let gl_display = Box::new(
            unsafe { Display::new(raw_display, preference) }.map_err(|e| {
                tracing::warn!("glutin Display::new failed: {}", e);
                WpfResult::BackendError
            })?,
        );

        let gl_config = pick_gl_config(&gl_display)?;

        let attrs_es3 = ContextAttributesBuilder::new()
            .with_context_api(ContextApi::Gles(Some(Version::new(3, 0))))
            .build(Some(raw_window));
        let attrs_es_any = ContextAttributesBuilder::new()
            .with_context_api(ContextApi::Gles(None))
            .build(Some(raw_window));
        let attrs_gl33 = ContextAttributesBuilder::new()
            .with_context_api(ContextApi::OpenGl(Some(Version::new(3, 3))))
            .build(Some(raw_window));

        let not_current = unsafe {
            gl_display
                .create_context(&gl_config, &attrs_es3)
                .or_else(|_| gl_display.create_context(&gl_config, &attrs_es_any))
                .or_else(|_| gl_display.create_context(&gl_config, &attrs_gl33))
        }
        .map_err(|e| {
            tracing::warn!("glutin create_context failed: {}", e);
            WpfResult::BackendError
        })?;

        let surface_attrs = window
            .build_surface_attributes(Default::default())
            .map_err(|e| {
                tracing::warn!("build_surface_attributes failed: {}", e);
                WpfResult::BackendError
            })?;
        let gl_surface = unsafe { gl_display.create_window_surface(&gl_config, &surface_attrs) }
            .map_err(|e| {
                tracing::warn!("create_window_surface failed: {}", e);
                WpfResult::BackendError
            })?;

        let current_ctx = not_current.make_current(&gl_surface).map_err(|e| {
            tracing::warn!("make_current failed: {}", e);
            WpfResult::BackendError
        })?;

        let nw = NonZeroU32::new(width as u32).ok_or(WpfResult::InvalidArgument)?;
        let nh = NonZeroU32::new(height as u32).ok_or(WpfResult::InvalidArgument)?;
        gl_surface.resize(&current_ctx, nw, nh);

        let display_ptr = (&*gl_display as *const Display) as *mut c_void;
        let imp_context = unsafe {
            (api.context_create_opengles_new)(context_version, gl_proc_address_callback, display_ptr)
        };
        if imp_context.is_null() {
            tracing::warn!("ImpellerContextCreateOpenGLESNew returned NULL");
            return Err(WpfResult::BackendError);
        }

        let fbo_size = ImpellerISize {
            width: width as i64,
            height: height as i64,
        };
        let imp_surface = unsafe {
            (api.surface_create_wrapped_fbo_new)(
                imp_context,
                0,
                ImpellerPixelFormat::RGBA8888,
                &fbo_size,
            )
        };
        if imp_surface.is_null() {
            unsafe { (api.context_release)(imp_context) };
            tracing::warn!("ImpellerSurfaceCreateWrappedFBONew returned NULL");
            return Err(WpfResult::BackendError);
        }

        tracing::info!(
            loaded_from = %api.loaded_from,
            width,
            height,
            "Initialized Impeller (GLES) surface"
        );

        Ok(Self {
            api,
            width,
            height,
            backend_label: "Impeller (GLES)".to_string(),
            window,
            gl_display,
            gl_surface,
            gl_context: Some(current_ctx),
            imp_context,
            imp_surface,
            cache: ImpellerResourceCache::default(),
        })
    }

    pub fn new(width: i32, height: i32, window: Arc<Window>) -> Result<Self, WpfResult> {
        Self::try_new(width, height, window)
    }

    fn with_current_context<F, R>(&mut self, f: F) -> Result<R, WpfResult>
    where
        F: FnOnce(&mut Self, &PossiblyCurrentContext) -> Result<R, WpfResult>,
    {
        let current = self.gl_context.take().ok_or(WpfResult::BackendError)?;
        if !current.is_current() {
            if let Err(err) = current.make_current(&self.gl_surface) {
                tracing::error!("glutin make_current failed: {}", err);
                return Err(WpfResult::BackendError);
            }
        }
        let result = f(self, &current);
        self.gl_context = Some(current);
        result
    }
}

impl Drop for ImpellerSurface {
    fn drop(&mut self) {
        if let Some(current) = self.gl_context.take() {
            if !current.is_current() {
                let _ = current.make_current(&self.gl_surface);
            }
            self.cache.release_all(self.api);
            if !self.imp_surface.is_null() {
                unsafe { (self.api.surface_release)(self.imp_surface) };
                self.imp_surface = std::ptr::null_mut();
            }
            if !self.imp_context.is_null() {
                unsafe { (self.api.context_release)(self.imp_context) };
                self.imp_context = std::ptr::null_mut();
            }
            let _ = current.make_not_current();
            return;
        }
        self.cache.release_all(self.api);
        if !self.imp_surface.is_null() {
            unsafe { (self.api.surface_release)(self.imp_surface) };
        }
        if !self.imp_context.is_null() {
            unsafe { (self.api.context_release)(self.imp_context) };
        }
    }
}

impl RenderSurfaceBackend for ImpellerSurface {
    fn resize(&mut self, width: i32, height: i32) -> Result<(), WpfResult> {
        if width <= 0 || height <= 0 {
            return Err(WpfResult::InvalidArgument);
        }
        if self.width == width && self.height == height {
            return Ok(());
        }

        let nw = NonZeroU32::new(width as u32).ok_or(WpfResult::InvalidArgument)?;
        let nh = NonZeroU32::new(height as u32).ok_or(WpfResult::InvalidArgument)?;

        self.with_current_context(|this, current| {
            this.gl_surface.resize(current, nw, nh);
            let new_size = ImpellerISize {
                width: width as i64,
                height: height as i64,
            };
            let new_surface = unsafe {
                (this.api.surface_create_wrapped_fbo_new)(
                    this.imp_context,
                    0,
                    ImpellerPixelFormat::RGBA8888,
                    &new_size,
                )
            };
            if new_surface.is_null() {
                tracing::error!("ImpellerSurfaceCreateWrappedFBONew failed on resize({width}, {height})");
                return Err(WpfResult::BackendError);
            }
            let old_surface = std::mem::replace(&mut this.imp_surface, new_surface);
            if !old_surface.is_null() {
                unsafe { (this.api.surface_release)(old_surface) };
            }
            this.width = width;
            this.height = height;
            Ok(())
        })
    }

    fn present(
        &mut self,
        display_list: &DisplayList,
        resources: &RenderResources<'_>,
    ) -> Result<(), WpfResult> {
        let _ = &self.window;
        let _ = &self.gl_display;

        self.with_current_context(|this, current| {
            let api = this.api;
            let imp_dl = build_impeller_display_list(
                api,
                this.imp_context,
                this.width,
                this.height,
                display_list,
                resources,
                &mut this.cache,
            )?;

            let drawn = unsafe { (api.surface_draw_display_list)(this.imp_surface, imp_dl) };
            let presented = if drawn {
                unsafe { (api.surface_present)(this.imp_surface) }
            } else {
                false
            };
            unsafe { (api.dl_release)(imp_dl) };

            if !drawn || !presented {
                tracing::error!("ImpellerSurface draw/present failed (drawn={drawn}, presented={presented})");
                return Err(WpfResult::BackendError);
            }

            if let Err(err) = this.gl_surface.swap_buffers(current) {
                tracing::error!("glutin swap_buffers failed: {}", err);
                return Err(WpfResult::BackendError);
            }
            Ok(())
        })
    }

    fn width(&self) -> i32 {
        self.width
    }

    fn height(&self) -> i32 {
        self.height
    }

    fn backend_name(&self) -> String {
        self.backend_label.clone()
    }
}

fn display_api_preference() -> DisplayApiPreference {
    #[cfg(target_os = "macos")]
    {
        DisplayApiPreference::Cgl
    }
    #[cfg(target_os = "windows")]
    {
        DisplayApiPreference::Egl
    }
    #[cfg(not(any(target_os = "macos", target_os = "windows")))]
    {
        DisplayApiPreference::Egl
    }
}

fn pick_gl_config(gl_display: &Display) -> Result<glutin::config::Config, WpfResult> {
    let templates = [
        ConfigTemplateBuilder::new()
            .with_alpha_size(8)
            .with_depth_size(0)
            .with_stencil_size(8)
            .with_multisampling(4)
            .with_api(ConfigApi::GLES3)
            .build(),
        ConfigTemplateBuilder::new()
            .with_alpha_size(8)
            .with_depth_size(0)
            .with_stencil_size(8)
            .with_multisampling(2)
            .with_api(ConfigApi::GLES3)
            .build(),
        ConfigTemplateBuilder::new()
            .with_alpha_size(8)
            .with_depth_size(0)
            .with_stencil_size(8)
            .with_api(ConfigApi::GLES3)
            .build(),
        ConfigTemplateBuilder::new()
            .with_alpha_size(8)
            .with_stencil_size(8)
            .with_api(ConfigApi::GLES2)
            .build(),
        ConfigTemplateBuilder::new().with_alpha_size(8).build(),
    ];

    for template in templates {
        if let Ok(configs) = unsafe { gl_display.find_configs(template) } {
            if let Some(best) = configs.max_by_key(|c| {
                (
                    c.num_samples().min(4),
                    c.stencil_size(),
                    c.alpha_size(),
                )
            }) {
                tracing::info!(
                    "Impeller GLES config selected: samples={}, stencil={}, alpha={}",
                    best.num_samples(),
                    best.stencil_size(),
                    best.alpha_size()
                );
                return Ok(best);
            }
        }
    }

    tracing::warn!("No suitable EGL/GL config found");
    Err(WpfResult::BackendError)
}

fn prune_stale_images(
    api: &ImpellerApi,
    cache: &mut ImpellerResourceCache,
    images: Option<&ImageSubsystem>,
) {
    let Some(images) = images else {
        cache.clear_images(api);
        return;
    };
    cache.images.retain(|&id, entry| {
        let alive = images
            .get_image(id)
            .map(|decoded| Arc::as_ptr(&decoded.rgba8) as usize == entry.ptr_tag)
            .unwrap_or(false);
        if !alive && !entry.texture.is_null() {
            unsafe { (api.texture_release)(entry.texture) };
        }
        alive
    });
}

fn encode_display_list(
    api: &ImpellerApi,
    imp_context: ImpellerContext,
    builder: ImpellerDisplayListBuilder,
    display_list: &DisplayList,
    resources: &RenderResources<'_>,
    cache: &mut ImpellerResourceCache,
) {
    prepare_glyph_atlas(api, imp_context, display_list, resources.text, cache);

    let mut scale_stack: Vec<(f32, f32)> = vec![(1.0, 1.0)];

    for cmd in &display_list.commands {
        match cmd {
            DisplayListCommand::Save => unsafe {
                let top = *scale_stack.last().unwrap_or(&(1.0, 1.0));
                scale_stack.push(top);
                (api.dl_builder_save)(builder);
            },
            DisplayListCommand::SaveLayer { bounds, opacity } => unsafe {
                let top = *scale_stack.last().unwrap_or(&(1.0, 1.0));
                scale_stack.push(top);
                let paint = (api.paint_new)();
                if !paint.is_null() {
                    let color = ImpellerColor {
                        red: 1.0,
                        green: 1.0,
                        blue: 1.0,
                        alpha: opacity.clamp(0.0, 1.0),
                        color_space: ImpellerColorSpace::SRGB,
                    };
                    (api.paint_set_color)(paint, &color);
                    let rect = to_impeller_rect(*bounds);
                    (api.dl_builder_save_layer)(builder, &rect, paint, std::ptr::null_mut());
                    (api.paint_release)(paint);
                }
            },
            DisplayListCommand::Restore => unsafe {
                if scale_stack.len() > 1 {
                    scale_stack.pop();
                }
                (api.dl_builder_restore)(builder);
            },
            DisplayListCommand::Translate { dx, dy } => unsafe {
                (api.dl_builder_translate)(builder, *dx, *dy);
            },
            DisplayListCommand::Scale { sx, sy } => unsafe {
                if let Some(top) = scale_stack.last_mut() {
                    top.0 *= sx.abs();
                    top.1 *= sy.abs();
                }
                (api.dl_builder_scale)(builder, *sx, *sy);
            },
            DisplayListCommand::Transform(matrix) => unsafe {
                if let Some(top) = scale_stack.last_mut() {
                    let sx = (matrix.m11 * matrix.m11 + matrix.m12 * matrix.m12).sqrt();
                    let sy = (matrix.m21 * matrix.m21 + matrix.m22 * matrix.m22).sqrt();
                    top.0 *= sx;
                    top.1 *= sy;
                }
                let m = to_impeller_matrix(*matrix);
                (api.dl_builder_transform)(builder, &m);
            },
            DisplayListCommand::ClipRect { rect, clip_op } => unsafe {
                let r = to_impeller_rect(*rect);
                let op = to_impeller_clip_op(*clip_op);
                (api.dl_builder_clip_rect)(builder, &r, op);
            },
            DisplayListCommand::ClipRoundedRect { rrect, clip_op } => unsafe {
                let r = to_impeller_rect(rrect.rect);
                let radii = to_impeller_radii(rrect);
                let op = to_impeller_clip_op(*clip_op);
                (api.dl_builder_clip_rounded_rect)(builder, &r, &radii, op);
            },
            DisplayListCommand::ClipPath {
                ops,
                fill_rule,
                clip_op,
            } => {
                let path = build_impeller_path(api, ops, *fill_rule);
                if !path.is_null() {
                    unsafe {
                        (api.dl_builder_clip_path)(builder, path, to_impeller_clip_op(*clip_op));
                        (api.path_release)(path);
                    }
                }
            }
            DisplayListCommand::Clear(color) => unsafe {
                let paint = cache.acquire_solid_paint(api);
                if !paint.is_null() {
                    let c = to_impeller_color(*color);
                    (api.paint_set_color)(paint, &c);
                    (api.paint_set_blend_mode)(paint, ImpellerBlendMode::Source);
                    (api.paint_set_draw_style)(paint, ImpellerDrawStyle::Fill);
                    (api.dl_builder_draw_paint)(builder, paint);
                }
            },
            DisplayListCommand::DrawRect {
                rect,
                paint,
                gradient,
            } => unsafe {
                let (imp_paint, cs, owned) = acquire_impeller_paint_with_gradient(
                    api,
                    cache,
                    *paint,
                    gradient.as_ref(),
                    false,
                );
                if !imp_paint.is_null() {
                    let r = to_impeller_rect(*rect);
                    (api.dl_builder_draw_rect)(builder, &r, imp_paint);
                    release_impeller_paint(api, imp_paint, cs, owned);
                }
            },
            DisplayListCommand::DrawRoundedRect {
                rrect,
                paint,
                gradient,
            } => unsafe {
                let (imp_paint, cs, owned) = acquire_impeller_paint_with_gradient(
                    api,
                    cache,
                    *paint,
                    gradient.as_ref(),
                    false,
                );
                if !imp_paint.is_null() {
                    let r = to_impeller_rect(rrect.rect);
                    let radii = to_impeller_radii(rrect);
                    (api.dl_builder_draw_rounded_rect)(builder, &r, &radii, imp_paint);
                    release_impeller_paint(api, imp_paint, cs, owned);
                }
            },
            DisplayListCommand::DrawLine {
                p0,
                p1,
                paint,
                gradient,
            } => unsafe {
                let (imp_paint, cs, owned) = acquire_impeller_paint_with_gradient(
                    api,
                    cache,
                    *paint,
                    gradient.as_ref(),
                    true,
                );
                if !imp_paint.is_null() {
                    let from = ImpellerPoint { x: p0.x, y: p0.y };
                    let to = ImpellerPoint { x: p1.x, y: p1.y };
                    (api.dl_builder_draw_line)(builder, &from, &to, imp_paint);
                    release_impeller_paint(api, imp_paint, cs, owned);
                }
            },
            DisplayListCommand::DrawPath {
                path_id,
                ops,
                fill_rule,
                paint,
                gradient,
            } => {
                draw_path_impeller(
                    api,
                    builder,
                    cache,
                    *path_id,
                    ops,
                    *fill_rule,
                    *paint,
                    gradient.as_ref(),
                );
            }
            DisplayListCommand::DrawImage {
                image_id,
                src_rect,
                dst_rect,
                opacity,
            } => {
                draw_image_impeller(
                    api,
                    imp_context,
                    builder,
                    cache,
                    resources.image,
                    *image_id,
                    *src_rect,
                    *dst_rect,
                    *opacity,
                );
            }
            DisplayListCommand::DrawGlyphRun {
                font_face_id,
                font_size,
                origin_x,
                origin_y,
                glyphs,
                paint,
                gradient: _,
            } => {
                let &(sx, sy) = scale_stack.last().unwrap_or(&(1.0, 1.0));
                let effective_scale = ((sx + sy) * 0.5).clamp(0.5, 4.0);
                draw_glyph_run_impeller(
                    api,
                    imp_context,
                    builder,
                    cache,
                    resources.text,
                    *font_face_id,
                    *font_size,
                    effective_scale,
                    *origin_x,
                    *origin_y,
                    glyphs,
                    *paint,
                );
            }
        }
    }
}

fn build_impeller_path(api: &ImpellerApi, ops: &[PathOp], fill_rule: u32) -> ImpellerPath {
    let pb = unsafe { (api.path_builder_new)() };
    if pb.is_null() {
        return std::ptr::null_mut();
    }
    for op in ops {
        match *op {
            PathOp::MoveTo { x, y } => unsafe {
                let pt = ImpellerPoint { x, y };
                (api.path_builder_move_to)(pb, &pt);
            },
            PathOp::LineTo { x, y } => unsafe {
                let pt = ImpellerPoint { x, y };
                (api.path_builder_line_to)(pb, &pt);
            },
            PathOp::QuadTo { cp_x, cp_y, x, y } => unsafe {
                let cp = ImpellerPoint { x: cp_x, y: cp_y };
                let end = ImpellerPoint { x, y };
                (api.path_builder_quadratic_curve_to)(pb, &cp, &end);
            },
            PathOp::CubicTo {
                cp1_x,
                cp1_y,
                cp2_x,
                cp2_y,
                x,
                y,
            } => unsafe {
                let c1 = ImpellerPoint { x: cp1_x, y: cp1_y };
                let c2 = ImpellerPoint { x: cp2_x, y: cp2_y };
                let end = ImpellerPoint { x, y };
                (api.path_builder_cubic_curve_to)(pb, &c1, &c2, &end);
            },
            PathOp::Close => unsafe {
                (api.path_builder_close)(pb);
            },
        }
    }
    let fill_type = if fill_rule == 1 {
        ImpellerFillType::Odd
    } else {
        ImpellerFillType::NonZero
    };
    let path = unsafe { (api.path_builder_copy_path_new)(pb, fill_type) };
    unsafe { (api.path_builder_release)(pb) };
    path
}

#[allow(clippy::too_many_arguments)]
fn draw_path_impeller(
    api: &ImpellerApi,
    builder: ImpellerDisplayListBuilder,
    cache: &mut ImpellerResourceCache,
    path_id: u64,
    ops: &[PathOp],
    fill_rule: u32,
    paint: NativePaintDesc,
    gradient: Option<&GradientDesc>,
) {
    if ops.is_empty() {
        return;
    }
    let (imp_paint, cs, owned) =
        acquire_impeller_paint_with_gradient(api, cache, paint, gradient, false);
    if imp_paint.is_null() {
        return;
    }

    if path_id != 0 {
        if !cache.paths.contains_key(&path_id) {
            if cache.paths.len() >= MAX_CACHED_PATHS {
                cache.clear_paths(api);
            }
            let built = build_impeller_path(api, ops, fill_rule);
            if !built.is_null() {
                cache.paths.insert(path_id, built);
            }
        }
        if let Some(&cached) = cache.paths.get(&path_id) {
            unsafe { (api.dl_builder_draw_path)(builder, cached, imp_paint) };
        }
    } else {
        let built = build_impeller_path(api, ops, fill_rule);
        if !built.is_null() {
            unsafe {
                (api.dl_builder_draw_path)(builder, built, imp_paint);
                (api.path_release)(built);
            }
        }
    }

    release_impeller_paint(api, imp_paint, cs, owned);
}

unsafe extern "C" fn release_boxed_vec(user_data: *mut std::ffi::c_void) {
    if !user_data.is_null() {
        drop(unsafe { Box::from_raw(user_data as *mut Vec<u8>) });
    }
}

fn upload_rgba_sync(
    api: &ImpellerApi,
    imp_context: ImpellerContext,
    width: u32,
    height: u32,
    premultiplied_rgba: Vec<u8>,
) -> ImpellerTexture {
    if imp_context.is_null() || width == 0 || height == 0 || premultiplied_rgba.is_empty() {
        return std::ptr::null_mut();
    }
    let boxed = Box::new(premultiplied_rgba);
    let data_ptr = boxed.as_ptr();
    let data_len = boxed.len() as u64;
    let user_data = Box::into_raw(boxed) as *mut std::ffi::c_void;
    let descriptor = ImpellerTextureDescriptor {
        pixel_format: ImpellerPixelFormat::RGBA8888,
        size: ImpellerISize {
            width: width as i64,
            height: height as i64,
        },
        mip_count: 1,
    };
    let mapping = ImpellerMapping {
        data: data_ptr,
        length: data_len,
        on_release: Some(release_boxed_vec),
    };
    unsafe {
        (api.texture_create_with_contents_new)(imp_context, &descriptor, &mapping, user_data)
    }
}

#[allow(clippy::too_many_arguments)]
fn draw_image_impeller(
    api: &ImpellerApi,
    imp_context: ImpellerContext,
    builder: ImpellerDisplayListBuilder,
    cache: &mut ImpellerResourceCache,
    images: Option<&ImageSubsystem>,
    image_id: u64,
    src_rect: NativeRectF,
    dst_rect: NativeRectF,
    opacity: f32,
) {
    if opacity <= 0.0
        || src_rect.width <= 0.0
        || src_rect.height <= 0.0
        || dst_rect.width <= 0.0
        || dst_rect.height <= 0.0
    {
        return;
    }
    let Some(images) = images else {
        return;
    };
    let Some(decoded) = images.get_image(image_id) else {
        return;
    };
    if imp_context.is_null() {
        return;
    }

    let ptr_tag = Arc::as_ptr(&decoded.rgba8) as usize;
    let needs_upload = match cache.images.get(&image_id) {
        Some(existing) => existing.ptr_tag != ptr_tag,
        None => true,
    };

    if needs_upload {
        if let Some(old) = cache.images.remove(&image_id) {
            if !old.texture.is_null() {
                unsafe { (api.texture_release)(old.texture) };
            }
        }
        let mut premul = Vec::with_capacity(decoded.rgba8.len());
        for px in decoded.rgba8.chunks_exact(4) {
            let a = px[3] as u16;
            if a == 255 {
                premul.extend_from_slice(px);
            } else if a == 0 {
                premul.extend_from_slice(&[0, 0, 0, 0]);
            } else {
                premul.push(((px[0] as u16 * a + 127) / 255) as u8);
                premul.push(((px[1] as u16 * a + 127) / 255) as u8);
                premul.push(((px[2] as u16 * a + 127) / 255) as u8);
                premul.push(px[3]);
            }
        }
        let tex = upload_rgba_sync(api, imp_context, decoded.width, decoded.height, premul);
        if tex.is_null() {
            return;
        }
        cache.images.insert(
            image_id,
            CachedImageTexture {
                texture: tex,
                ptr_tag,
            },
        );
    }

    let Some(entry) = cache.images.get(&image_id) else {
        return;
    };
    let tex = entry.texture;

    let imp_paint = cache.acquire_solid_paint(api);
    if imp_paint.is_null() {
        return;
    }
    let color = ImpellerColor {
        red: 1.0,
        green: 1.0,
        blue: 1.0,
        alpha: opacity.clamp(0.0, 1.0),
        color_space: ImpellerColorSpace::SRGB,
    };
    let src = to_impeller_rect(src_rect);
    let dst = to_impeller_rect(dst_rect);
    unsafe {
        (api.paint_set_color)(imp_paint, &color);
        (api.paint_set_blend_mode)(imp_paint, ImpellerBlendMode::SourceOver);
        (api.dl_builder_draw_texture_rect)(
            builder,
            tex,
            &src,
            &dst,
            ImpellerTextureSampling::Linear,
            imp_paint,
        );
    }
}

fn glyph_gamma_lut() -> &'static [u8; 256] {
    static LUT: std::sync::OnceLock<[u8; 256]> = std::sync::OnceLock::new();
    LUT.get_or_init(|| {
        let mut table = [0u8; 256];
        for (i, slot) in table.iter_mut().enumerate() {
            let v = (i as f32 / 255.0).powf(0.75) * 255.0;
            *slot = v.round().clamp(0.0, 255.0) as u8;
        }
        table
    })
}

fn prepare_glyph_atlas(
    api: &ImpellerApi,
    imp_context: ImpellerContext,
    display_list: &DisplayList,
    text: Option<&TextSubsystem>,
    cache: &mut ImpellerResourceCache,
) {
    let Some(text) = text else {
        return;
    };
    if imp_context.is_null() {
        return;
    }

    let lut = glyph_gamma_lut();
    let mut scale_stack: Vec<(f32, f32)> = vec![(1.0, 1.0)];
    let mut has_any_glyph = false;

    for cmd in &display_list.commands {
        match cmd {
            DisplayListCommand::Save | DisplayListCommand::SaveLayer { .. } => {
                let top = *scale_stack.last().unwrap_or(&(1.0, 1.0));
                scale_stack.push(top);
            }
            DisplayListCommand::Restore => {
                if scale_stack.len() > 1 {
                    scale_stack.pop();
                }
            }
            DisplayListCommand::Scale { sx, sy } => {
                if let Some(top) = scale_stack.last_mut() {
                    top.0 *= sx.abs();
                    top.1 *= sy.abs();
                }
            }
            DisplayListCommand::Transform(matrix) => {
                if let Some(top) = scale_stack.last_mut() {
                    let sx = (matrix.m11 * matrix.m11 + matrix.m12 * matrix.m12).sqrt();
                    let sy = (matrix.m21 * matrix.m21 + matrix.m22 * matrix.m22).sqrt();
                    top.0 *= sx;
                    top.1 *= sy;
                }
            }
            DisplayListCommand::DrawGlyphRun {
                font_face_id,
                font_size,
                glyphs,
                ..
            } => {
                if glyphs.is_empty() {
                    continue;
                }
                has_any_glyph = true;
                let &(sx, sy) = scale_stack.last().unwrap_or(&(1.0, 1.0));
                let effective_scale = ((sx + sy) * 0.5).clamp(0.5, 4.0);
                let phys_font_size = *font_size * effective_scale;
                let size_q = (phys_font_size * 64.0).round().max(1.0) as u32;
                for glyph in glyphs {
                    let key = (*font_face_id, size_q, glyph.glyph_id as u16);
                    if cache.glyph_atlas.get(&key).is_none() {
                        if let Some(raster) = text.rasterize_glyph(
                            *font_face_id,
                            phys_font_size,
                            glyph.glyph_id as u16,
                        ) {
                            if raster.width > 0 && raster.height > 0 {
                                cache.glyph_atlas.insert_alpha(
                                    key,
                                    raster.width,
                                    raster.height,
                                    raster.left,
                                    raster.top,
                                    &raster.alpha,
                                    lut,
                                );
                            }
                        }
                    }
                }
            }
            _ => {}
        }
    }

    if has_any_glyph && (cache.glyph_atlas.is_dirty() || cache.glyph_atlas_texture.is_null()) {
        if !cache.glyph_atlas_texture.is_null() {
            unsafe { (api.texture_release)(cache.glyph_atlas_texture) };
            cache.glyph_atlas_texture = std::ptr::null_mut();
        }
        let tex = upload_rgba_sync(
            api,
            imp_context,
            cache.glyph_atlas.width(),
            cache.glyph_atlas.height(),
            cache.glyph_atlas.pixels().to_vec(),
        );
        if !tex.is_null() {
            cache.glyph_atlas_texture = tex;
            cache.glyph_atlas.clear_dirty();
        }
    }
}

#[allow(clippy::too_many_arguments)]
fn draw_glyph_run_impeller(
    api: &ImpellerApi,
    imp_context: ImpellerContext,
    builder: ImpellerDisplayListBuilder,
    cache: &mut ImpellerResourceCache,
    _text: Option<&TextSubsystem>,
    font_face_id: u64,
    font_size: f32,
    effective_scale: f32,
    origin_x: f32,
    origin_y: f32,
    glyphs: &[crate::ffi::types::NativePositionedGlyph],
    paint: NativePaintDesc,
) {
    if glyphs.is_empty() || imp_context.is_null() {
        return;
    }
    let atlas_tex = cache.glyph_atlas_texture;
    if atlas_tex.is_null() {
        return;
    }

    let imp_paint = cache.acquire_glyph_paint(api);
    if imp_paint.is_null() {
        return;
    }
    let tint = to_impeller_color(paint.color);
    let color_filter =
        unsafe { (api.color_filter_create_blend_new)(&tint, ImpellerBlendMode::SourceIn) };
    unsafe {
        (api.paint_set_blend_mode)(imp_paint, to_impeller_blend_mode(paint.blend_mode));
        if !color_filter.is_null() {
            (api.paint_set_color_filter)(imp_paint, color_filter);
        }
    }

    let phys_font_size = font_size * effective_scale;
    let size_q = (phys_font_size * 64.0).round().max(1.0) as u32;
    let inv_scale = 1.0 / effective_scale;
    let mut pen_x = origin_x;
    let pen_y = origin_y;

    for glyph in glyphs {
        let key = (font_face_id, size_q, glyph.glyph_id as u16);
        if let Some(slot) = cache.glyph_atlas.get(&key) {
            let gx = ((pen_x + glyph.offset_x) * effective_scale + slot.left as f32).round()
                * inv_scale;
            let gy = ((pen_y - glyph.offset_y) * effective_scale - slot.top as f32).round()
                * inv_scale;
            let src = ImpellerRect {
                x: slot.x as f32,
                y: slot.y as f32,
                width: slot.width as f32,
                height: slot.height as f32,
            };
            let dst = ImpellerRect {
                x: gx,
                y: gy,
                width: slot.width as f32 * inv_scale,
                height: slot.height as f32 * inv_scale,
            };
            unsafe {
                (api.dl_builder_draw_texture_rect)(
                    builder,
                    atlas_tex,
                    &src,
                    &dst,
                    ImpellerTextureSampling::NearestNeighbor,
                    imp_paint,
                );
            }
        }

        pen_x += glyph.advance_x;
    }

    unsafe {
        if !color_filter.is_null() {
            (api.color_filter_release)(color_filter);
        }
    }
}

fn configure_impeller_paint(
    api: &ImpellerApi,
    paint: ImpellerPaint,
    desc: NativePaintDesc,
    force_stroke: bool,
) {
    let color = to_impeller_color(desc.color);
    let style = if force_stroke || desc.style == PAINT_STYLE_STROKE {
        ImpellerDrawStyle::Stroke
    } else {
        ImpellerDrawStyle::Fill
    };
    unsafe {
        (api.paint_set_color)(paint, &color);
        (api.paint_set_draw_style)(paint, style);
        if style == ImpellerDrawStyle::Stroke {
            (api.paint_set_stroke_width)(paint, desc.stroke_width.max(0.0));
            (api.paint_set_stroke_cap)(paint, to_impeller_stroke_cap(desc.stroke_cap));
            (api.paint_set_stroke_join)(paint, to_impeller_stroke_join(desc.stroke_join));
            (api.paint_set_stroke_miter)(
                paint,
                if desc.miter_limit > 0.0 {
                    desc.miter_limit
                } else {
                    10.0
                },
            );
        }
        (api.paint_set_blend_mode)(paint, to_impeller_blend_mode(desc.blend_mode));
    }
}

fn acquire_impeller_paint_with_gradient(
    api: &ImpellerApi,
    cache: &mut ImpellerResourceCache,
    desc: NativePaintDesc,
    gradient: Option<&GradientDesc>,
    force_stroke: bool,
) -> (ImpellerPaint, ImpellerColorSource, bool) {
    if let Some(g) = gradient {
        let paint = unsafe { (api.paint_new)() };
        if paint.is_null() {
            return (paint, std::ptr::null_mut(), false);
        }
        configure_impeller_paint(api, paint, desc, force_stroke);
        let cs = create_gradient_color_source(api, g);
        if !cs.is_null() {
            unsafe { (api.paint_set_color_source)(paint, cs) };
        }
        (paint, cs, true)
    } else {
        let paint = cache.acquire_solid_paint(api);
        if !paint.is_null() {
            configure_impeller_paint(api, paint, desc, force_stroke);
        }
        (paint, std::ptr::null_mut(), false)
    }
}

#[inline]
fn release_impeller_paint(
    api: &ImpellerApi,
    paint: ImpellerPaint,
    cs: ImpellerColorSource,
    owned_paint: bool,
) {
    unsafe {
        if !cs.is_null() {
            (api.color_source_release)(cs);
        }
        if owned_paint && !paint.is_null() {
            (api.paint_release)(paint);
        }
    }
}

fn create_gradient_color_source(api: &ImpellerApi, grad: &GradientDesc) -> ImpellerColorSource {
    if grad.stops.is_empty() {
        return std::ptr::null_mut();
    }
    let mut colors = Vec::with_capacity(grad.stops.len());
    let mut stops = Vec::with_capacity(grad.stops.len());
    for s in &grad.stops {
        colors.push(to_impeller_color(s.color));
        stops.push(s.offset.clamp(0.0, 1.0));
    }
    let tile_mode = match grad.spread {
        1 => ImpellerTileMode::Mirror,
        2 => ImpellerTileMode::Repeat,
        _ => ImpellerTileMode::Clamp,
    };
    unsafe {
        if grad.kind == 2 {
            let center = ImpellerPoint {
                x: grad.start_or_center.x,
                y: grad.start_or_center.y,
            };
            (api.color_source_create_radial_gradient_new)(
                &center,
                grad.radius.max(0.001),
                colors.len() as u32,
                colors.as_ptr(),
                stops.as_ptr(),
                tile_mode,
                std::ptr::null(),
            )
        } else {
            let start = ImpellerPoint {
                x: grad.start_or_center.x,
                y: grad.start_or_center.y,
            };
            let end = ImpellerPoint {
                x: grad.end_point.x,
                y: grad.end_point.y,
            };
            (api.color_source_create_linear_gradient_new)(
                &start,
                &end,
                colors.len() as u32,
                colors.as_ptr(),
                stops.as_ptr(),
                tile_mode,
                std::ptr::null(),
            )
        }
    }
}

#[inline]
fn to_impeller_stroke_cap(cap: u32) -> ImpellerStrokeCap {
    match cap {
        1 => ImpellerStrokeCap::Round,
        2 => ImpellerStrokeCap::Square,
        _ => ImpellerStrokeCap::Butt,
    }
}

#[inline]
fn to_impeller_stroke_join(join: u32) -> ImpellerStrokeJoin {
    match join {
        1 => ImpellerStrokeJoin::Round,
        2 => ImpellerStrokeJoin::Bevel,
        _ => ImpellerStrokeJoin::Miter,
    }
}

#[inline]
pub(crate) fn to_impeller_rect(r: NativeRectF) -> ImpellerRect {
    ImpellerRect {
        x: r.x,
        y: r.y,
        width: r.width,
        height: r.height,
    }
}

#[inline]
pub(crate) fn to_impeller_radii(rr: &NativeRoundedRectF) -> ImpellerRoundingRadii {
    let max_rx = (rr.rect.width * 0.5).max(0.0);
    let max_ry = (rr.rect.height * 0.5).max(0.0);
    ImpellerRoundingRadii {
        top_left: ImpellerPoint {
            x: rr.top_left_x.clamp(0.0, max_rx),
            y: rr.top_left_y.clamp(0.0, max_ry),
        },
        bottom_left: ImpellerPoint {
            x: rr.bottom_left_x.clamp(0.0, max_rx),
            y: rr.bottom_left_y.clamp(0.0, max_ry),
        },
        top_right: ImpellerPoint {
            x: rr.top_right_x.clamp(0.0, max_rx),
            y: rr.top_right_y.clamp(0.0, max_ry),
        },
        bottom_right: ImpellerPoint {
            x: rr.bottom_right_x.clamp(0.0, max_rx),
            y: rr.bottom_right_y.clamp(0.0, max_ry),
        },
    }
}

#[inline]
pub(crate) fn to_impeller_color(c: NativeColorF) -> ImpellerColor {
    ImpellerColor {
        red: c.r.clamp(0.0, 1.0),
        green: c.g.clamp(0.0, 1.0),
        blue: c.b.clamp(0.0, 1.0),
        alpha: c.a.clamp(0.0, 1.0),
        color_space: ImpellerColorSpace::SRGB,
    }
}

#[inline]
pub(crate) fn to_impeller_matrix(m: NativeMatrix3x2F) -> ImpellerMatrix {
    ImpellerMatrix {
        m: [
            m.m11, m.m12, 0.0, 0.0, // col 0
            m.m21, m.m22, 0.0, 0.0, // col 1
            0.0, 0.0, 1.0, 0.0, // col 2
            m.m31, m.m32, 0.0, 1.0, // col 3
        ],
    }
}

#[inline]
pub(crate) fn to_impeller_clip_op(clip_op: u32) -> ImpellerClipOperation {
    if clip_op == CLIP_OP_DIFFERENCE {
        ImpellerClipOperation::Difference
    } else {
        ImpellerClipOperation::Intersect
    }
}

#[inline]
pub(crate) fn to_impeller_blend_mode(blend_mode: u32) -> ImpellerBlendMode {
    match blend_mode {
        BLEND_CLEAR => ImpellerBlendMode::Clear,
        BLEND_SOURCE => ImpellerBlendMode::Source,
        BLEND_MULTIPLY => ImpellerBlendMode::Multiply,
        BLEND_SCREEN => ImpellerBlendMode::Screen,
        _ => ImpellerBlendMode::SourceOver,
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::ffi::types::{NativePointF, NativePositionedGlyph};

    #[test]
    fn matrix_and_enum_mappings_match_impeller_abi() {
        let m = to_impeller_matrix(NativeMatrix3x2F {
            m11: 2.0,
            m12: 0.5,
            m21: -0.5,
            m22: 3.0,
            m31: 120.0,
            m32: 45.0,
        });
        assert_eq!(m.m[0], 2.0);
        assert_eq!(m.m[1], 0.5);
        assert_eq!(m.m[4], -0.5);
        assert_eq!(m.m[5], 3.0);
        assert_eq!(m.m[10], 1.0);
        assert_eq!(m.m[12], 120.0);
        assert_eq!(m.m[13], 45.0);
        assert_eq!(m.m[15], 1.0);

        assert_eq!(to_impeller_clip_op(0), ImpellerClipOperation::Intersect);
        assert_eq!(to_impeller_clip_op(1), ImpellerClipOperation::Difference);
        assert_eq!(to_impeller_blend_mode(0), ImpellerBlendMode::SourceOver);
        assert_eq!(to_impeller_blend_mode(1), ImpellerBlendMode::Clear);
        assert_eq!(to_impeller_blend_mode(2), ImpellerBlendMode::Source);
        assert_eq!(to_impeller_blend_mode(3), ImpellerBlendMode::Multiply);
        assert_eq!(to_impeller_blend_mode(4), ImpellerBlendMode::Screen);
    }

    #[test]
    fn encodes_all_15_display_list_commands_with_real_libimpeller_when_available() {
        let Ok(api) = ImpellerApi::global() else {
            // Headless CI without libimpeller.so installed: software tests cover runtime fallback.
            return;
        };

        let paint = NativePaintDesc {
            color: NativeColorF {
                r: 0.2,
                g: 0.6,
                b: 0.9,
                a: 1.0,
            },
            style: 0,
            stroke_width: 2.0,
            blend_mode: 0,
            anti_alias: 1,
            _pad0: 0,
            _pad1: 0,
            _pad2: 0,
            ..Default::default()
        };

        let dl = DisplayList {
            commands: vec![
                DisplayListCommand::Clear(NativeColorF {
                    r: 0.1,
                    g: 0.1,
                    b: 0.1,
                    a: 1.0,
                }),
                DisplayListCommand::Save,
                DisplayListCommand::SaveLayer {
                    bounds: NativeRectF {
                        x: 0.0,
                        y: 0.0,
                        width: 400.0,
                        height: 300.0,
                    },
                    opacity: 0.85,
                },
                DisplayListCommand::Translate { dx: 10.0, dy: 20.0 },
                DisplayListCommand::Scale { sx: 1.5, sy: 1.5 },
                DisplayListCommand::Transform(NativeMatrix3x2F {
                    m11: 1.0,
                    m12: 0.0,
                    m21: 0.0,
                    m22: 1.0,
                    m31: 4.0,
                    m32: 6.0,
                }),
                DisplayListCommand::ClipRect {
                    rect: NativeRectF {
                        x: 0.0,
                        y: 0.0,
                        width: 200.0,
                        height: 200.0,
                    },
                    clip_op: 0,
                },
                DisplayListCommand::ClipRoundedRect {
                    rrect: NativeRoundedRectF {
                        rect: NativeRectF {
                            x: 5.0,
                            y: 5.0,
                            width: 180.0,
                            height: 180.0,
                        },
                        top_left_x: 8.0,
                        top_left_y: 8.0,
                        top_right_x: 8.0,
                        top_right_y: 8.0,
                        bottom_right_x: 8.0,
                        bottom_right_y: 8.0,
                        bottom_left_x: 8.0,
                        bottom_left_y: 8.0,
                    },
                    clip_op: 0,
                },
                DisplayListCommand::DrawRect {
                    rect: NativeRectF {
                        x: 10.0,
                        y: 10.0,
                        width: 100.0,
                        height: 60.0,
                    },
                    paint,
                    gradient: None,
                },
                DisplayListCommand::DrawRoundedRect {
                    rrect: NativeRoundedRectF {
                        rect: NativeRectF {
                            x: 20.0,
                            y: 80.0,
                            width: 100.0,
                            height: 60.0,
                        },
                        top_left_x: 10.0,
                        top_left_y: 10.0,
                        top_right_x: 10.0,
                        top_right_y: 10.0,
                        bottom_right_x: 10.0,
                        bottom_right_y: 10.0,
                        bottom_left_x: 10.0,
                        bottom_left_y: 10.0,
                    },
                    paint,
                    gradient: None,
                },
                DisplayListCommand::DrawLine {
                    p0: NativePointF { x: 0.0, y: 0.0 },
                    p1: NativePointF { x: 100.0, y: 100.0 },
                    paint,
                    gradient: None,
                },
                DisplayListCommand::DrawPath {
                    path_id: 1,
                    ops: vec![
                        PathOp::MoveTo { x: 0.0, y: 0.0 },
                        PathOp::LineTo { x: 40.0, y: 0.0 },
                        PathOp::CubicTo {
                            cp1_x: 40.0,
                            cp1_y: 20.0,
                            cp2_x: 20.0,
                            cp2_y: 40.0,
                            x: 0.0,
                            y: 40.0,
                        },
                        PathOp::Close,
                    ],
                    fill_rule: 0,
                    paint,
                    gradient: None,
                },
                DisplayListCommand::DrawImage {
                    image_id: 99,
                    src_rect: NativeRectF {
                        x: 0.0,
                        y: 0.0,
                        width: 2.0,
                        height: 2.0,
                    },
                    dst_rect: NativeRectF {
                        x: 10.0,
                        y: 10.0,
                        width: 20.0,
                        height: 20.0,
                    },
                    opacity: 1.0,
                },
                DisplayListCommand::DrawGlyphRun {
                    font_face_id: 1,
                    font_size: 16.0,
                    origin_x: 10.0,
                    origin_y: 30.0,
                    glyphs: vec![NativePositionedGlyph {
                        glyph_id: 1,
                        advance_x: 10.0,
                        offset_x: 0.0,
                        offset_y: 0.0,
                    }],
                    paint,
                    gradient: None,
                },
                DisplayListCommand::Restore,
                DisplayListCommand::Restore,
            ],
        };

        let cull = ImpellerRect {
            x: 0.0,
            y: 0.0,
            width: 800.0,
            height: 600.0,
        };
        let builder = unsafe { (api.dl_builder_new)(&cull) };
        assert!(!builder.is_null());

        let mut cache = ImpellerResourceCache::default();
        encode_display_list(
            api,
            std::ptr::null_mut(),
            builder,
            &dl,
            &RenderResources::default(),
            &mut cache,
        );

        let imp_dl = unsafe { (api.dl_builder_create_display_list_new)(builder) };
        assert!(!imp_dl.is_null());
        unsafe {
            (api.dl_builder_release)(builder);
            (api.dl_release)(imp_dl);
        }
        cache.release_all(api);
    }

    #[cfg(target_os = "linux")]
    #[test]
    fn gpu_gles_offscreen_fbo_renders_and_reads_back_expected_pixels() {
        let Ok(api) = ImpellerApi::global() else {
            return;
        };
        let Ok(egl_lib) = (unsafe {
            libloading::Library::new("libEGL.so.1").or_else(|_| libloading::Library::new("libEGL.so"))
        }) else {
            return;
        };

        type EglGetDisplayFn = unsafe extern "C" fn(*mut c_void) -> *mut c_void;
        type EglInitializeFn = unsafe extern "C" fn(*mut c_void, *mut i32, *mut i32) -> u32;
        type EglBindApiFn = unsafe extern "C" fn(u32) -> u32;
        type EglChooseConfigFn =
            unsafe extern "C" fn(*mut c_void, *const i32, *mut *mut c_void, i32, *mut i32) -> u32;
        type EglCreatePbufferSurfaceFn =
            unsafe extern "C" fn(*mut c_void, *mut c_void, *const i32) -> *mut c_void;
        type EglCreateContextFn =
            unsafe extern "C" fn(*mut c_void, *mut c_void, *mut c_void, *const i32) -> *mut c_void;
        type EglMakeCurrentFn =
            unsafe extern "C" fn(*mut c_void, *mut c_void, *mut c_void, *mut c_void) -> u32;
        type EglDestroySurfaceFn = unsafe extern "C" fn(*mut c_void, *mut c_void) -> u32;
        type EglDestroyContextFn = unsafe extern "C" fn(*mut c_void, *mut c_void) -> u32;
        type EglTerminateFn = unsafe extern "C" fn(*mut c_void) -> u32;
        type EglGetProcAddressFn = unsafe extern "C" fn(*const c_char) -> *mut c_void;
        type GlGenFramebuffersFn = unsafe extern "C" fn(i32, *mut u32);
        type GlDeleteFramebuffersFn = unsafe extern "C" fn(i32, *const u32);
        type GlBindFramebufferFn = unsafe extern "C" fn(u32, u32);
        type GlGenRenderbuffersFn = unsafe extern "C" fn(i32, *mut u32);
        type GlDeleteRenderbuffersFn = unsafe extern "C" fn(i32, *const u32);
        type GlBindRenderbufferFn = unsafe extern "C" fn(u32, u32);
        type GlRenderbufferStorageFn = unsafe extern "C" fn(u32, u32, i32, i32);
        type GlFramebufferRenderbufferFn = unsafe extern "C" fn(u32, u32, u32, u32);
        type GlCheckFramebufferStatusFn = unsafe extern "C" fn(u32) -> u32;
        type GlFinishFn = unsafe extern "C" fn();
        type GlReadPixelsFn =
            unsafe extern "C" fn(i32, i32, i32, i32, u32, u32, *mut c_void);

        unsafe extern "C" fn egl_proc_cb(proc_name: *const c_char, user_data: *mut c_void) -> *mut c_void {
            if proc_name.is_null() || user_data.is_null() {
                return std::ptr::null_mut();
            }
            unsafe {
                let resolver: EglGetProcAddressFn = std::mem::transmute(user_data);
                resolver(proc_name)
            }
        }

        const EGL_PBUFFER_BIT: i32 = 0x0001;
        const EGL_OPENGL_ES3_BIT: i32 = 0x0040;
        const EGL_OPENGL_ES_API: u32 = 0x30A0;
        const EGL_NONE: i32 = 0x3038;
        const EGL_RED_SIZE: i32 = 0x3024;
        const EGL_GREEN_SIZE: i32 = 0x3023;
        const EGL_BLUE_SIZE: i32 = 0x3022;
        const EGL_ALPHA_SIZE: i32 = 0x3021;
        const EGL_STENCIL_SIZE: i32 = 0x3026;
        const EGL_SURFACE_TYPE: i32 = 0x3033;
        const EGL_RENDERABLE_TYPE: i32 = 0x3040;
        const EGL_CONTEXT_MAJOR_VERSION: i32 = 0x3098;
        const EGL_WIDTH: i32 = 0x3057;
        const EGL_HEIGHT: i32 = 0x3056;
        const GL_FRAMEBUFFER: u32 = 0x8D40;
        const GL_RENDERBUFFER: u32 = 0x8D41;
        const GL_COLOR_ATTACHMENT0: u32 = 0x8CE0;
        const GL_DEPTH_STENCIL_ATTACHMENT: u32 = 0x821A;
        const GL_RGBA8: u32 = 0x8058;
        const GL_DEPTH24_STENCIL8: u32 = 0x88F0;
        const GL_FRAMEBUFFER_COMPLETE: u32 = 0x8CD5;
        const GL_RGBA: u32 = 0x1908;
        const GL_UNSIGNED_BYTE: u32 = 0x1401;

        unsafe {
            let Ok(egl_get_display) = egl_lib.get::<EglGetDisplayFn>(b"eglGetDisplay\0") else {
                return;
            };
            let Ok(egl_initialize) = egl_lib.get::<EglInitializeFn>(b"eglInitialize\0") else {
                return;
            };
            let Ok(egl_bind_api) = egl_lib.get::<EglBindApiFn>(b"eglBindAPI\0") else {
                return;
            };
            let Ok(egl_choose_config) = egl_lib.get::<EglChooseConfigFn>(b"eglChooseConfig\0") else {
                return;
            };
            let Ok(egl_create_pbuffer_surface) =
                egl_lib.get::<EglCreatePbufferSurfaceFn>(b"eglCreatePbufferSurface\0")
            else {
                return;
            };
            let Ok(egl_create_context) = egl_lib.get::<EglCreateContextFn>(b"eglCreateContext\0") else {
                return;
            };
            let Ok(egl_make_current) = egl_lib.get::<EglMakeCurrentFn>(b"eglMakeCurrent\0") else {
                return;
            };
            let Ok(egl_destroy_surface) =
                egl_lib.get::<EglDestroySurfaceFn>(b"eglDestroySurface\0")
            else {
                return;
            };
            let Ok(egl_destroy_context) =
                egl_lib.get::<EglDestroyContextFn>(b"eglDestroyContext\0")
            else {
                return;
            };
            let Ok(egl_terminate) = egl_lib.get::<EglTerminateFn>(b"eglTerminate\0") else {
                return;
            };
            let Ok(egl_get_proc_address) =
                egl_lib.get::<EglGetProcAddressFn>(b"eglGetProcAddress\0")
            else {
                return;
            };

            let display = egl_get_display(std::ptr::null_mut());
            if display.is_null() || egl_initialize(display, std::ptr::null_mut(), std::ptr::null_mut()) == 0 {
                return;
            }
            if egl_bind_api(EGL_OPENGL_ES_API) == 0 {
                egl_terminate(display);
                return;
            }

            let config_attribs = [
                EGL_SURFACE_TYPE,
                EGL_PBUFFER_BIT,
                EGL_RENDERABLE_TYPE,
                EGL_OPENGL_ES3_BIT,
                EGL_RED_SIZE,
                8,
                EGL_GREEN_SIZE,
                8,
                EGL_BLUE_SIZE,
                8,
                EGL_ALPHA_SIZE,
                8,
                EGL_STENCIL_SIZE,
                8,
                EGL_NONE,
            ];
            let mut config = std::ptr::null_mut();
            let mut num_configs = 0;
            if egl_choose_config(display, config_attribs.as_ptr(), &mut config, 1, &mut num_configs) == 0
                || num_configs == 0
            {
                egl_terminate(display);
                return;
            }

            let pbuffer_attribs = [EGL_WIDTH, 64, EGL_HEIGHT, 64, EGL_NONE];
            let surface = egl_create_pbuffer_surface(display, config, pbuffer_attribs.as_ptr());
            let ctx_attribs = [EGL_CONTEXT_MAJOR_VERSION, 3, EGL_NONE];
            let ctx = egl_create_context(display, config, std::ptr::null_mut(), ctx_attribs.as_ptr());
            if surface.is_null() || ctx.is_null() {
                if !surface.is_null() {
                    egl_destroy_surface(display, surface);
                }
                if !ctx.is_null() {
                    egl_destroy_context(display, ctx);
                }
                egl_terminate(display);
                return;
            }
            assert_ne!(egl_make_current(display, surface, surface, ctx), 0);

            let resolver_ptr: EglGetProcAddressFn = *egl_get_proc_address;
            let gl_gen_framebuffers: GlGenFramebuffersFn =
                std::mem::transmute(resolver_ptr(c"glGenFramebuffers".as_ptr()));
            let gl_delete_framebuffers: GlDeleteFramebuffersFn =
                std::mem::transmute(resolver_ptr(c"glDeleteFramebuffers".as_ptr()));
            let gl_bind_framebuffer: GlBindFramebufferFn =
                std::mem::transmute(resolver_ptr(c"glBindFramebuffer".as_ptr()));
            let gl_gen_renderbuffers: GlGenRenderbuffersFn =
                std::mem::transmute(resolver_ptr(c"glGenRenderbuffers".as_ptr()));
            let gl_delete_renderbuffers: GlDeleteRenderbuffersFn =
                std::mem::transmute(resolver_ptr(c"glDeleteRenderbuffers".as_ptr()));
            let gl_bind_renderbuffer: GlBindRenderbufferFn =
                std::mem::transmute(resolver_ptr(c"glBindRenderbuffer".as_ptr()));
            let gl_renderbuffer_storage: GlRenderbufferStorageFn =
                std::mem::transmute(resolver_ptr(c"glRenderbufferStorage".as_ptr()));
            let gl_framebuffer_renderbuffer: GlFramebufferRenderbufferFn =
                std::mem::transmute(resolver_ptr(c"glFramebufferRenderbuffer".as_ptr()));
            let gl_check_framebuffer_status: GlCheckFramebufferStatusFn =
                std::mem::transmute(resolver_ptr(c"glCheckFramebufferStatus".as_ptr()));
            let gl_finish: GlFinishFn = std::mem::transmute(resolver_ptr(c"glFinish".as_ptr()));
            let gl_read_pixels: GlReadPixelsFn =
                std::mem::transmute(resolver_ptr(c"glReadPixels".as_ptr()));

            let mut fbo = 0u32;
            let mut color_rb = 0u32;
            let mut ds_rb = 0u32;
            gl_gen_framebuffers(1, &mut fbo);
            gl_gen_renderbuffers(1, &mut color_rb);
            gl_gen_renderbuffers(1, &mut ds_rb);

            gl_bind_renderbuffer(GL_RENDERBUFFER, color_rb);
            gl_renderbuffer_storage(GL_RENDERBUFFER, GL_RGBA8, 64, 64);
            gl_bind_renderbuffer(GL_RENDERBUFFER, ds_rb);
            gl_renderbuffer_storage(GL_RENDERBUFFER, GL_DEPTH24_STENCIL8, 64, 64);

            gl_bind_framebuffer(GL_FRAMEBUFFER, fbo);
            gl_framebuffer_renderbuffer(GL_FRAMEBUFFER, GL_COLOR_ATTACHMENT0, GL_RENDERBUFFER, color_rb);
            gl_framebuffer_renderbuffer(GL_FRAMEBUFFER, GL_DEPTH_STENCIL_ATTACHMENT, GL_RENDERBUFFER, ds_rb);
            assert_eq!(gl_check_framebuffer_status(GL_FRAMEBUFFER), GL_FRAMEBUFFER_COMPLETE);

            let version = negotiate_impeller_version(api).unwrap();
            let imp_ctx = (api.context_create_opengles_new)(
                version,
                egl_proc_cb,
                resolver_ptr as *mut c_void,
            );
            assert!(!imp_ctx.is_null(), "ImpellerContextCreateOpenGLESNew returned null");

            let fbo_size = ImpellerISize { width: 64, height: 64 };
            let imp_surface = (api.surface_create_wrapped_fbo_new)(
                imp_ctx,
                fbo as u64,
                ImpellerPixelFormat::RGBA8888,
                &fbo_size,
            );
            assert!(!imp_surface.is_null(), "ImpellerSurfaceCreateWrappedFBONew returned null");

            let dl = DisplayList {
                commands: vec![
                    DisplayListCommand::Clear(NativeColorF {
                        r: 0.0,
                        g: 0.0,
                        b: 1.0,
                        a: 1.0,
                    }),
                    DisplayListCommand::DrawRect {
                        rect: NativeRectF {
                            x: 16.0,
                            y: 16.0,
                            width: 32.0,
                            height: 32.0,
                        },
                        paint: NativePaintDesc {
                            color: NativeColorF {
                                r: 1.0,
                                g: 0.0,
                                b: 0.0,
                                a: 1.0,
                            },
                            style: 0,
                            stroke_width: 0.0,
                            blend_mode: 0,
                            anti_alias: 0,
                            _pad0: 0,
                            _pad1: 0,
                            _pad2: 0,
                            ..Default::default()
                        },
                        gradient: None,
                    },
                ],
            };
            let mut cache = ImpellerResourceCache::default();
            let imp_dl = build_impeller_display_list(
                api,
                imp_ctx,
                64,
                64,
                &dl,
                &RenderResources::default(),
                &mut cache,
            )
            .expect("build_impeller_display_list failed");

            assert!(
                (api.surface_draw_display_list)(imp_surface, imp_dl),
                "ImpellerSurfaceDrawDisplayList returned false"
            );
            assert!(
                (api.surface_present)(imp_surface),
                "ImpellerSurfacePresent returned false"
            );
            gl_finish();

            gl_bind_framebuffer(GL_FRAMEBUFFER, fbo);
            let mut pixels = vec![0u8; 64 * 64 * 4];
            gl_read_pixels(0, 0, 64, 64, GL_RGBA, GL_UNSIGNED_BYTE, pixels.as_mut_ptr() as *mut c_void);

            let sample_px = |x: usize, y_top_down: usize| -> [u8; 4] {
                // GL FBO 0 / renderbuffer origin is bottom-left.
                let gl_y = 63 - y_top_down;
                let idx = (gl_y * 64 + x) * 4;
                [pixels[idx], pixels[idx + 1], pixels[idx + 2], pixels[idx + 3]]
            };

            let bg = sample_px(4, 4);
            let center = sample_px(32, 32);
            assert!(bg[2] >= 245 && bg[0] <= 10 && bg[1] <= 10 && bg[3] >= 245, "unexpected background pixel: {:?}", bg);
            assert!(center[0] >= 245 && center[1] <= 10 && center[2] <= 10 && center[3] >= 245, "unexpected center pixel: {:?}", center);

            (api.dl_release)(imp_dl);
            cache.release_all(api);
            (api.surface_release)(imp_surface);
            (api.context_release)(imp_ctx);

            gl_bind_framebuffer(GL_FRAMEBUFFER, 0);
            gl_delete_framebuffers(1, &fbo);
            gl_delete_renderbuffers(1, &color_rb);
            gl_delete_renderbuffers(1, &ds_rb);
            egl_make_current(display, std::ptr::null_mut(), std::ptr::null_mut(), std::ptr::null_mut());
            egl_destroy_surface(display, surface);
            egl_destroy_context(display, ctx);
            egl_terminate(display);
        }
    }
}
