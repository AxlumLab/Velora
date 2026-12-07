//! Impeller GLES rendering to EGL pbuffers and macOS ANGLE windows.

use std::ffi::{CStr, c_char, c_void};
use std::ptr::null_mut;
use std::sync::OnceLock;

use glow::HasContext;
use khronos_egl as egl;

use super::display_list::DisplayList;
use super::impeller::{
    ImpellerResourceCache, build_impeller_display_list, negotiate_impeller_version,
};
use super::impeller_ffi::{
    ImpellerApi, ImpellerContext, ImpellerISize, ImpellerPixelFormat, ImpellerWrapFbo,
};
use super::{RenderResources, RenderSurfaceBackend};
use crate::ffi::types::WpfResult;

type EglApi = egl::DynamicInstance<egl::EGL1_4>;
type GetPlatformDisplay =
    unsafe extern "system" fn(egl::Enum, *mut c_void, *const egl::Int) -> *mut c_void;
#[cfg(target_os = "linux")]
const EGL_PLATFORM_SURFACELESS_MESA: egl::Enum = 0x31DD;
#[cfg(target_os = "linux")]
const EGL_PLATFORM_DEVICE_EXT: egl::Enum = 0x313F;
#[cfg(target_os = "macos")]
const EGL_PLATFORM_ANGLE: egl::Enum = 0x3202;
#[cfg(target_os = "macos")]
const EGL_PLATFORM_ANGLE_TYPE: egl::Int = 0x3203;
#[cfg(target_os = "macos")]
const EGL_PLATFORM_ANGLE_TYPE_METAL: egl::Int = 0x3489;

struct EglDisplay {
    api: EglApi,
    display: egl::Display,
}

// EGL display handles and entry points can be used from multiple threads.
unsafe impl Send for EglDisplay {}
unsafe impl Sync for EglDisplay {}

impl EglDisplay {
    fn global() -> Result<&'static Self, WpfResult> {
        static DISPLAY: OnceLock<Result<EglDisplay, String>> = OnceLock::new();
        DISPLAY.get_or_init(Self::load).as_ref().map_err(|error| {
            tracing::warn!(%error, "Could not initialize EGL for Impeller");
            WpfResult::BackendError
        })
    }

    fn load() -> Result<Self, String> {
        #[cfg(target_os = "linux")]
        let libraries = ["libEGL.so.1", "libEGL.so"];
        #[cfg(target_os = "windows")]
        let libraries = ["libEGL.dll", "EGL.dll"];
        #[cfg(target_os = "macos")]
        let libraries = ["libEGL.dylib"];
        #[cfg(not(any(target_os = "linux", target_os = "windows", target_os = "macos")))]
        let libraries = ["libEGL.so.1", "libEGL.so"];

        let api = libraries
            .iter()
            .find_map(|name| unsafe { EglApi::load_required_from_filename(name) }.ok())
            .ok_or_else(|| format!("Could not load {}", libraries.join(" or ")))?;

        #[cfg(target_os = "macos")]
        let display = platform_display(
            &api,
            EGL_PLATFORM_ANGLE,
            egl::DEFAULT_DISPLAY,
            &[
                EGL_PLATFORM_ANGLE_TYPE,
                EGL_PLATFORM_ANGLE_TYPE_METAL,
                egl::NONE,
            ],
        )
        .ok_or("ANGLE EGL could not initialize its Metal platform")?;
        #[cfg(not(target_os = "macos"))]
        let display = {
            #[cfg(target_os = "linux")]
            let surfaceless = platform_display(
                &api,
                EGL_PLATFORM_SURFACELESS_MESA,
                egl::DEFAULT_DISPLAY,
                &[egl::NONE],
            );
            #[cfg(not(target_os = "linux"))]
            let surfaceless: Option<egl::Display> = None;
            surfaceless
                .or_else(|| {
                    let display = unsafe { api.get_display(egl::DEFAULT_DISPLAY) }?;
                    api.initialize(display).ok()?;
                    Some(display)
                })
                .ok_or("EGL could not initialize a display")?
        };

        #[cfg(target_os = "linux")]
        let display = if api
            .query_string(Some(display), egl::VENDOR)
            .is_ok_and(|vendor| vendor.to_bytes().starts_with(b"NVIDIA"))
        {
            // NVIDIA EGL can fault when destroying a pbuffer context after Impeller
            // renders glyph textures into a SaveLayer. Use Mesa's headless device
            // when available. Window surfaces use their own graphics context.
            glutin::api::egl::device::Device::query_devices()
                .ok()
                .and_then(|mut devices| {
                    devices.find_map(|device| {
                        if !device.extensions().contains("EGL_MESA_device_software") {
                            return None;
                        }
                        platform_display(
                            &api,
                            EGL_PLATFORM_DEVICE_EXT,
                            device.raw_device().cast_mut(),
                            &[egl::NONE],
                        )
                    })
                })
                .unwrap_or(display)
        } else {
            display
        };

        Ok(Self { api, display })
    }
}

#[cfg(any(target_os = "linux", target_os = "macos"))]
fn platform_display(
    api: &EglApi,
    platform: egl::Enum,
    native_display: egl::NativeDisplayType,
    attributes: &[egl::Int],
) -> Option<egl::Display> {
    let proc = api.get_proc_address("eglGetPlatformDisplayEXT")?;
    let get_platform_display: GetPlatformDisplay = unsafe { std::mem::transmute(proc) };
    let raw = unsafe { get_platform_display(platform, native_display, attributes.as_ptr()) };
    if raw.is_null() {
        return None;
    }
    let display = unsafe { egl::Display::from_ptr(raw) };
    api.initialize(display).ok()?;
    Some(display)
}

unsafe extern "C" fn resolve_gl(name: *const c_char, data: *mut c_void) -> *mut c_void {
    let egl = unsafe { &*data.cast::<EglDisplay>() };
    let Ok(name) = unsafe { CStr::from_ptr(name) }.to_str() else {
        return null_mut();
    };
    egl.api
        .get_proc_address(name)
        .map_or(null_mut(), |proc| proc as *mut c_void)
}

fn egl_error(error: egl::Error) -> WpfResult {
    tracing::warn!(%error, "Impeller EGL operation failed");
    WpfResult::BackendError
}

struct OffscreenFramebuffer {
    framebuffer: glow::NativeFramebuffer,
    color: glow::NativeRenderbuffer,
    depth_stencil: glow::NativeRenderbuffer,
    width: i32,
    height: i32,
}

impl OffscreenFramebuffer {
    fn new(gl: &glow::Context, width: i32, height: i32) -> Result<Self, WpfResult> {
        unsafe {
            let framebuffer = gl
                .create_framebuffer()
                .map_err(|_| WpfResult::BackendError)?;
            let Ok(color) = gl.create_renderbuffer() else {
                gl.delete_framebuffer(framebuffer);
                return Err(WpfResult::BackendError);
            };
            let Ok(depth_stencil) = gl.create_renderbuffer() else {
                gl.delete_renderbuffer(color);
                gl.delete_framebuffer(framebuffer);
                return Err(WpfResult::BackendError);
            };
            let target = Self {
                framebuffer,
                color,
                depth_stencil,
                width,
                height,
            };
            gl.bind_framebuffer(glow::FRAMEBUFFER, Some(framebuffer));
            gl.bind_renderbuffer(glow::RENDERBUFFER, Some(color));
            gl.renderbuffer_storage(glow::RENDERBUFFER, glow::RGBA8, width, height);
            gl.framebuffer_renderbuffer(
                glow::FRAMEBUFFER,
                glow::COLOR_ATTACHMENT0,
                glow::RENDERBUFFER,
                Some(color),
            );
            gl.bind_renderbuffer(glow::RENDERBUFFER, Some(depth_stencil));
            gl.renderbuffer_storage(glow::RENDERBUFFER, glow::DEPTH24_STENCIL8, width, height);
            gl.framebuffer_renderbuffer(
                glow::FRAMEBUFFER,
                glow::DEPTH_STENCIL_ATTACHMENT,
                glow::RENDERBUFFER,
                Some(depth_stencil),
            );
            let complete =
                gl.check_framebuffer_status(glow::FRAMEBUFFER) == glow::FRAMEBUFFER_COMPLETE;
            gl.bind_renderbuffer(glow::RENDERBUFFER, None);
            gl.bind_framebuffer(glow::FRAMEBUFFER, None);
            if !complete {
                target.delete(gl);
                return Err(WpfResult::BackendError);
            }
            Ok(target)
        }
    }

    fn delete(self, gl: &glow::Context) {
        unsafe {
            gl.delete_framebuffer(self.framebuffer);
            gl.delete_renderbuffer(self.color);
            gl.delete_renderbuffer(self.depth_stencil);
        }
    }
}

pub(crate) struct EglSurface {
    egl: &'static EglDisplay,
    context: egl::Context,
    surface: egl::Surface,
    impeller: &'static ImpellerApi,
    impeller_context: ImpellerContext,
    wrap_fbo: ImpellerWrapFbo,
    width: i32,
    height: i32,
    cache: ImpellerResourceCache,
    pixels: Vec<u8>,
    gl: Option<glow::Context>,
    framebuffer: Option<OffscreenFramebuffer>,
    offscreen: bool,
    #[cfg(target_os = "macos")]
    _window_layer: Option<super::metal::AppKitLayer>,
}

// Each operation binds this surface's EGL context and releases it on the same thread.
unsafe impl Send for EglSurface {}

impl EglSurface {
    pub(crate) fn try_new_offscreen(width: i32, height: i32) -> Result<Self, WpfResult> {
        Self::try_new(width, height, None)
    }

    #[cfg(target_os = "macos")]
    pub(super) fn try_new_window(
        width: i32,
        height: i32,
        window: std::sync::Arc<winit::window::Window>,
    ) -> Result<Self, WpfResult> {
        let layer = super::metal::AppKitLayer::new(window, objc2::class!(CALayer))?;
        let mut surface = Self::try_new(width, height, Some(layer.as_ptr()))?;
        surface._window_layer = Some(layer);
        Ok(surface)
    }

    fn try_new(
        width: i32,
        height: i32,
        native_window: Option<egl::NativeWindowType>,
    ) -> Result<Self, WpfResult> {
        let impeller = ImpellerApi::global().map_err(|error| {
            tracing::warn!(%error, "Impeller library unavailable");
            WpfResult::BackendError
        })?;
        let version = negotiate_impeller_version(impeller)?;
        let create_context = impeller
            .context_create_opengles_new
            .ok_or(WpfResult::BackendError)?;
        let wrap_fbo = impeller
            .surface_create_wrapped_fbo_new
            .ok_or(WpfResult::BackendError)?;
        let egl = EglDisplay::global()?;
        let api = &egl.api;
        api.bind_api(egl::OPENGL_ES_API).map_err(egl_error)?;
        let offscreen = native_window.is_none();
        let surface_type = if offscreen {
            egl::PBUFFER_BIT
        } else {
            egl::WINDOW_BIT
        };
        let config = api
            .choose_first_config(
                egl.display,
                &[
                    egl::SURFACE_TYPE,
                    surface_type,
                    egl::RENDERABLE_TYPE,
                    egl::OPENGL_ES3_BIT,
                    egl::RED_SIZE,
                    8,
                    egl::GREEN_SIZE,
                    8,
                    egl::BLUE_SIZE,
                    8,
                    egl::ALPHA_SIZE,
                    8,
                    egl::STENCIL_SIZE,
                    8,
                    egl::NONE,
                ],
            )
            .map_err(egl_error)?
            .ok_or(WpfResult::BackendError)?;

        let context = api
            .create_context(
                egl.display,
                config,
                None,
                &[egl::CONTEXT_CLIENT_VERSION, 3, egl::NONE],
            )
            .map_err(egl_error)?;
        let result = match native_window {
            Some(native) => unsafe { api.create_window_surface(egl.display, config, native, None) },
            None => api.create_pbuffer_surface(
                egl.display,
                config,
                &[egl::WIDTH, 1, egl::HEIGHT, 1, egl::NONE],
            ),
        };
        let surface = match result {
            Ok(surface) => surface,
            Err(error) => {
                let _ = api.destroy_context(egl.display, context);
                return Err(egl_error(error));
            }
        };
        let mut this = Self {
            egl,
            context,
            surface,
            impeller,
            impeller_context: null_mut(),
            wrap_fbo,
            width,
            height,
            cache: ImpellerResourceCache::default(),
            pixels: Vec::new(),
            gl: None,
            framebuffer: None,
            offscreen,
            #[cfg(target_os = "macos")]
            _window_layer: None,
        };
        this.with_current(|this| {
            this.impeller_context = unsafe {
                create_context(
                    version,
                    resolve_gl,
                    std::ptr::from_ref(egl).cast_mut().cast(),
                )
            };
            if this.impeller_context.is_null() {
                return Err(WpfResult::BackendError);
            }
            if this.offscreen {
                this.gl = Some(unsafe {
                    glow::Context::from_loader_function(|name| {
                        egl.api
                            .get_proc_address(name)
                            .map_or(std::ptr::null(), |proc| proc as *const c_void)
                    })
                });
            }
            Ok(())
        })?;
        Ok(this)
    }

    fn with_current<T>(
        &mut self,
        operation: impl FnOnce(&mut Self) -> Result<T, WpfResult>,
    ) -> Result<T, WpfResult> {
        let egl = self.egl;
        egl.api
            .make_current(
                egl.display,
                Some(self.surface),
                Some(self.surface),
                Some(self.context),
            )
            .map_err(egl_error)?;
        let result = operation(self);
        let unbind = egl
            .api
            .make_current(egl.display, None, None, None)
            .map_err(egl_error);
        result.and_then(|value| unbind.map(|()| value))
    }

    fn read_framebuffer(&mut self) -> Result<(), WpfResult> {
        let gl = self.gl.as_ref().ok_or(WpfResult::BackendError)?;
        let target = self.framebuffer.as_ref().ok_or(WpfResult::BackendError)?;
        let stride = self.width as usize * 4;
        let size = stride
            .checked_mul(self.height as usize)
            .ok_or(WpfResult::InvalidArgument)?;
        self.pixels.resize(size, 0);
        unsafe {
            gl.bind_framebuffer(glow::FRAMEBUFFER, Some(target.framebuffer));
            gl.read_pixels(
                0,
                0,
                self.width,
                self.height,
                glow::RGBA,
                glow::UNSIGNED_BYTE,
                glow::PixelPackData::Slice(Some(&mut self.pixels)),
            );
            gl.bind_framebuffer(glow::FRAMEBUFFER, None);
            if gl.get_error() != glow::NO_ERROR {
                self.pixels.clear();
                return Err(WpfResult::BackendError);
            }
        }

        // GL reads from the bottom row. Velora pixel coordinates start at the top.
        for y in 0..self.height as usize / 2 {
            let opposite = (self.height as usize - 1 - y) * stride;
            let (top, bottom) = self.pixels.split_at_mut(opposite);
            top[y * stride..(y + 1) * stride].swap_with_slice(&mut bottom[..stride]);
        }
        Ok(())
    }
}

impl Drop for EglSurface {
    fn drop(&mut self) {
        let _ = self.with_current(|this| {
            if let Some(gl) = &this.gl {
                unsafe { gl.finish() };
            }
            this.cache.release_all(this.impeller);
            if let (Some(target), Some(gl)) = (this.framebuffer.take(), &this.gl) {
                target.delete(gl);
            }
            if !this.impeller_context.is_null() {
                unsafe { (this.impeller.context_release)(this.impeller_context) };
            }
            Ok(())
        });
        let _ = self.egl.api.destroy_surface(self.egl.display, self.surface);
        let _ = self.egl.api.destroy_context(self.egl.display, self.context);
    }
}

impl RenderSurfaceBackend for EglSurface {
    fn resize(&mut self, width: i32, height: i32) -> Result<(), WpfResult> {
        if (width, height) != (self.width, self.height) {
            self.pixels.clear();
        }
        self.width = width;
        self.height = height;
        Ok(())
    }

    fn present(
        &mut self,
        list: &DisplayList,
        resources: &RenderResources<'_>,
    ) -> Result<(), WpfResult> {
        self.with_current(|this| {
            if !this.offscreen {
                let api = &this.egl.api;
                this.width = api
                    .query_surface(this.egl.display, this.surface, egl::WIDTH)
                    .map_err(egl_error)?;
                this.height = api
                    .query_surface(this.egl.display, this.surface, egl::HEIGHT)
                    .map_err(egl_error)?;
                if this.width <= 0 || this.height <= 0 {
                    return Ok(());
                }
            }
            let framebuffer = if let Some(gl) = &this.gl {
                let size_matches = this.framebuffer.as_ref().is_some_and(|target| {
                    (target.width, target.height) == (this.width, this.height)
                });
                if !size_matches {
                    let target = OffscreenFramebuffer::new(gl, this.width, this.height)?;
                    if let Some(old) = this.framebuffer.replace(target) {
                        old.delete(gl);
                    }
                }
                u64::from(this.framebuffer.as_ref().unwrap().framebuffer.0.get())
            } else {
                0
            };
            let api = this.impeller;
            let dl = build_impeller_display_list(
                api,
                this.impeller_context,
                this.width,
                this.height,
                list,
                resources,
                &mut this.cache,
            )?;
            let size = ImpellerISize {
                width: this.width.into(),
                height: this.height.into(),
            };
            let surface = unsafe {
                (this.wrap_fbo)(
                    this.impeller_context,
                    framebuffer,
                    ImpellerPixelFormat::RGBA8888,
                    &size,
                )
            };
            let drawn = unsafe {
                let drawn = !surface.is_null()
                    && (api.surface_draw_display_list)(surface, dl)
                    && (api.surface_present)(surface);
                if !surface.is_null() {
                    (api.surface_release)(surface);
                }
                (api.dl_release)(dl);
                drawn
            };
            if !drawn {
                return Err(WpfResult::BackendError);
            }
            if this.offscreen {
                this.read_framebuffer()
            } else {
                this.egl
                    .api
                    .swap_buffers(this.egl.display, this.surface)
                    .map_err(egl_error)
            }
        })
    }

    fn read_rgba8(&self) -> Option<&[u8]> {
        (!self.pixels.is_empty()).then_some(&self.pixels)
    }

    fn backend_name(&self) -> String {
        if self.offscreen {
            "Impeller (GLES offscreen)"
        } else {
            "Impeller (GLES / ANGLE)"
        }
        .into()
    }
}
