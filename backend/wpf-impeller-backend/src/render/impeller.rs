//! Flutter Impeller C API rendering backend.
//!
//! Translates `DisplayListCommand` 1-to-1 into Impeller C API calls (`libimpeller`)
//! and binds `ImpellerSurface` to the `winit` window's OpenGL ES context.

use std::sync::Arc;
use winit::window::Window;

use crate::ffi::types::WpfResult;
use crate::render::display_list::DisplayList;
use crate::render::{RenderResources, RenderSurfaceBackend};

pub struct ImpellerSurface {
    width: i32,
    height: i32,
    backend_label: String,
    _window: Arc<Window>,
}

impl ImpellerSurface {
    pub fn try_new(width: i32, height: i32, window: Arc<Window>) -> Result<Self, WpfResult> {
        let _ = (width, height, window);
        // Impeller C API dynamic loader and GLES context initialization are wired in Task 1.2 / 1.3.
        Err(WpfResult::BackendError)
    }

    pub fn new(width: i32, height: i32, window: Arc<Window>) -> Result<Self, WpfResult> {
        Self::try_new(width, height, window)
    }
}

impl RenderSurfaceBackend for ImpellerSurface {
    fn resize(&mut self, width: i32, height: i32) -> Result<(), WpfResult> {
        if width <= 0 || height <= 0 {
            return Err(WpfResult::InvalidArgument);
        }
        self.width = width;
        self.height = height;
        Ok(())
    }

    fn present(
        &mut self,
        _display_list: &DisplayList,
        _resources: &RenderResources<'_>,
    ) -> Result<(), WpfResult> {
        Err(WpfResult::NotImplemented)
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
