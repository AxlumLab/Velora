//! Cross-platform Rust + Impeller native backend skeleton for WPF.
//!
//! All `#[no_mangle] pub extern "C"` entry points are exported in the `ffi` module
//! and match `src/Wpf.Backend.Impeller/Interop/NativeMethods.cs` 1-to-1.

pub mod clipboard;
pub mod ffi;
pub mod handle_table;
pub mod image;
pub mod render;
pub mod text;
pub mod window;

pub const ABI_VERSION: u32 = 1;

/// Opaque backend host state owned by Rust and referenced from C# via `nint`.
pub struct BackendHost {
    pub window: window::WindowSubsystem,
    pub render: render::RenderSubsystem,
    pub text: text::TextSubsystem,
    pub image: image::ImageSubsystem,
    pub clipboard: clipboard::ClipboardSubsystem,
}

impl BackendHost {
    pub fn new() -> Self {
        Self {
            window: window::WindowSubsystem::default(),
            render: render::RenderSubsystem::default(),
            text: text::TextSubsystem::default(),
            image: image::ImageSubsystem::default(),
            clipboard: clipboard::ClipboardSubsystem::default(),
        }
    }
}

impl Default for BackendHost {
    fn default() -> Self {
        Self::new()
    }
}
