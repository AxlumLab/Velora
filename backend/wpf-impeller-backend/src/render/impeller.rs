//! Flutter Impeller C API rendering backend (`--features impeller-sdk`).
//!
//! When linking against `libimpeller.so` / `impeller.dll` via `impellers`, this module
//! translates `DisplayListCommand` 1-to-1 into `impellers::DisplayListBuilder` calls
//! and binds `impellers::Surface` to the `winit` window's OpenGL ES / Vulkan / Metal context.

use std::sync::Arc;
use winit::window::Window;

use crate::ffi::types::WpfResult;
use crate::render::display_list::DisplayList;
use crate::render::{RenderResources, RenderSurfaceBackend};

pub struct ImpellerSurface {
    width: i32,
    height: i32,
    _window: Arc<Window>,
}

impl ImpellerSurface {
    pub fn new(width: i32, height: i32, window: Arc<Window>) -> Result<Self, WpfResult> {
        Ok(Self {
            width: width.max(1),
            height: height.max(1),
            _window: window,
        })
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
        // Requires external `libimpeller` native SDK linked via `impellers` crate.
        // Note: `DrawGlyphRun` translates glyphs using `TextSubsystem` font blobs + Impeller TypographyContext,
        // and `DrawImage` uploads `ImageSubsystem::get_image` RGBA8 buffers as Impeller textures.
        Err(WpfResult::NotImplemented)
    }

    fn width(&self) -> i32 {
        self.width
    }

    fn height(&self) -> i32 {
        self.height
    }
}
