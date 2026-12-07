//! Unified native shared library (`libvelora`) combining:
//! - `wpf-impeller-backend`: cross-platform windowing, Impeller/Software rendering, text, image & clipboard PAL
//! - `velora-win32-shim`: Win32 P/Invoke compatibility layer for third-party WPF libraries

pub use velora_win32_shim as win32_shim;
pub use wpf_impeller_backend as renderer;

pub use velora_win32_shim::auto_stubs::*;
pub use velora_win32_shim::dwmapi::*;
pub use velora_win32_shim::gdi32::*;
pub use velora_win32_shim::kernel32::*;
pub use velora_win32_shim::ntdll::*;
pub use velora_win32_shim::shcore::*;
pub use velora_win32_shim::user32::*;
pub use velora_win32_shim::uxtheme::*;

pub use wpf_impeller_backend::ffi::clipboard::*;
pub use wpf_impeller_backend::ffi::image::*;
pub use wpf_impeller_backend::ffi::render::*;
pub use wpf_impeller_backend::ffi::text::*;
pub use wpf_impeller_backend::ffi::window::*;
pub use wpf_impeller_backend::ffi::*;

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn unified_velora_exports_renderer_and_win32_shim() {
        assert_eq!(wpf_backend_abi_version(), wpf_impeller_backend::ABI_VERSION);

        let mut os = velora_win32_shim::types::OSVERSIONINFOW::default();
        assert_eq!(unsafe { RtlGetVersion(&mut os) }, 0);
        assert_eq!(os.dw_major_version, 10);
        assert_eq!(GetSystemMetrics(0), 1920);
        assert_eq!(GetActiveWindow(), 0);
    }
}
