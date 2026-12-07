//! Native Impeller Metal presentation through an AppKit-backed CAMetalLayer.

use std::ffi::c_void;
use std::sync::Arc;

use objc2::rc::{Retained, autoreleasepool};
use objc2::runtime::{AnyClass, AnyObject, Bool};
use objc2::{MainThreadMarker, class, msg_send};
use objc2_core_foundation::CGSize;
use raw_window_handle::{HasWindowHandle, RawWindowHandle};
use winit::window::Window;

use super::display_list::DisplayList;
use super::impeller::{
    ImpellerResourceCache, build_impeller_display_list, negotiate_impeller_version,
};
use super::impeller_ffi::{ImpellerApi, ImpellerContext, ImpellerSurface};
use super::{RenderResources, RenderSurfaceBackend};
use crate::ffi::types::WpfResult;

#[link(name = "QuartzCore", kind = "framework")]
unsafe extern "C" {}

#[link(name = "Metal", kind = "framework")]
unsafe extern "C" {
    fn MTLCreateSystemDefaultDevice() -> *mut AnyObject;
}

pub(super) struct AppKitLayer {
    view: Retained<AnyObject>,
    layer: Retained<AnyObject>,
    previous_layer: Option<Retained<AnyObject>>,
    previous_wants_layer: Bool,
    _window: Arc<Window>,
}

impl AppKitLayer {
    pub(super) fn new(window: Arc<Window>, layer_class: &AnyClass) -> Result<Self, WpfResult> {
        MainThreadMarker::new().ok_or(WpfResult::BackendError)?;
        let handle = window
            .window_handle()
            .map_err(|_| WpfResult::BackendError)?
            .as_raw();
        let RawWindowHandle::AppKit(handle) = handle else {
            return Err(WpfResult::BackendError);
        };
        unsafe {
            let view = Retained::retain(handle.ns_view.as_ptr().cast::<AnyObject>())
                .ok_or(WpfResult::BackendError)?;
            let previous_layer: Option<Retained<AnyObject>> = msg_send![&*view, layer];
            let previous_wants_layer: Bool = msg_send![&*view, wantsLayer];
            let layer: Retained<AnyObject> = msg_send![layer_class, new];
            let _: () = msg_send![&*layer, setContentsScale: window.scale_factor()];
            let _: () = msg_send![&*view, setLayer: &*layer];
            let _: () = msg_send![&*view, setWantsLayer: Bool::YES];
            Ok(Self {
                view,
                layer,
                previous_layer,
                previous_wants_layer,
                _window: window,
            })
        }
    }

    pub(super) fn as_ptr(&self) -> *mut c_void {
        Retained::as_ptr(&self.layer).cast_mut().cast()
    }
}

impl Drop for AppKitLayer {
    fn drop(&mut self) {
        if MainThreadMarker::new().is_some() {
            unsafe {
                let _: () = msg_send![&*self.view, setLayer: self.previous_layer.as_deref()];
                let _: () = msg_send![&*self.view, setWantsLayer: self.previous_wants_layer];
            }
        }
    }
}

pub(super) struct MetalSurface {
    api: &'static ImpellerApi,
    layer: AppKitLayer,
    context: ImpellerContext,
    wrap_drawable: unsafe extern "C" fn(ImpellerContext, *mut c_void) -> ImpellerSurface,
    cache: ImpellerResourceCache,
    width: i32,
    height: i32,
}

// The render subsystem serializes access. AppKit operations require the main thread.
unsafe impl Send for MetalSurface {}

impl MetalSurface {
    pub(super) fn try_new(width: i32, height: i32, window: Arc<Window>) -> Result<Self, WpfResult> {
        MainThreadMarker::new().ok_or(WpfResult::BackendError)?;
        let api = ImpellerApi::global().map_err(|error| {
            tracing::warn!(%error, "Impeller library unavailable");
            WpfResult::BackendError
        })?;
        let create_context = api
            .context_create_metal_new
            .ok_or(WpfResult::BackendError)?;
        let wrap_drawable = api
            .surface_create_wrapped_metal_drawable_new
            .ok_or(WpfResult::BackendError)?;
        let version = negotiate_impeller_version(api)?;

        autoreleasepool(|_| unsafe {
            let device = Retained::from_raw(MTLCreateSystemDefaultDevice())
                .ok_or(WpfResult::BackendError)?;
            let layer = AppKitLayer::new(window, class!(CAMetalLayer))?;
            let _: () = msg_send![&*layer.layer, setDevice: &*device];
            let _: () =
                msg_send![&*layer.layer, setDrawableSize: CGSize::new(width.into(), height.into())];

            let context = create_context(version);
            if context.is_null() {
                return Err(WpfResult::BackendError);
            }
            Ok(Self {
                api,
                layer,
                context,
                wrap_drawable,
                cache: ImpellerResourceCache::default(),
                width,
                height,
            })
        })
    }
}

impl Drop for MetalSurface {
    fn drop(&mut self) {
        self.cache.release_all(self.api);
        unsafe { (self.api.context_release)(self.context) };
    }
}

impl RenderSurfaceBackend for MetalSurface {
    fn resize(&mut self, width: i32, height: i32) -> Result<(), WpfResult> {
        MainThreadMarker::new().ok_or(WpfResult::BackendError)?;
        unsafe {
            let _: () = msg_send![&*self.layer.layer, setDrawableSize: CGSize::new(width.into(), height.into())];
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
        MainThreadMarker::new().ok_or(WpfResult::BackendError)?;
        autoreleasepool(|_| {
            let drawable: Option<Retained<AnyObject>> =
                unsafe { msg_send![&*self.layer.layer, nextDrawable] };
            let Some(drawable) = drawable else {
                // Hidden or occluded windows can temporarily have no drawable.
                return Ok(());
            };
            let api = self.api;
            let dl = build_impeller_display_list(
                api,
                self.context,
                self.width,
                self.height,
                list,
                resources,
                &mut self.cache,
            )?;
            let presented = unsafe {
                let surface = (self.wrap_drawable)(
                    self.context,
                    Retained::as_ptr(&drawable).cast_mut().cast(),
                );
                let presented = !surface.is_null()
                    && (api.surface_draw_display_list)(surface, dl)
                    && (api.surface_present)(surface);
                if !surface.is_null() {
                    (api.surface_release)(surface);
                }
                (api.dl_release)(dl);
                presented
            };
            if presented {
                Ok(())
            } else {
                Err(WpfResult::BackendError)
            }
        })
    }

    fn backend_name(&self) -> String {
        "Impeller (Metal)".into()
    }
}
