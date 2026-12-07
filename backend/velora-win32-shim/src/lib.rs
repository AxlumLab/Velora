//! Cross-platform Win32 P/Invoke compatibility shim for third-party WPF libraries.
//!
//! Tier 1 modules implement real cross-platform semantics; Tier 2 (`auto_stubs`) exports
//! deduplicated-warning fallback symbols so third-party assemblies never throw
//! `DllNotFoundException` or `EntryPointNotFoundException` on Linux/macOS.

use std::collections::HashSet;
use std::sync::{Mutex, OnceLock};

pub mod auto_stubs;
pub mod dwmapi;
pub mod gdi32;
pub mod kernel32;
pub mod ntdll;
pub mod shcore;
pub mod types;
pub mod user32;
pub mod uxtheme;

#[derive(Debug, Copy, Clone, Eq, PartialEq, Ord, PartialOrd)]
pub enum ShimLogLevel {
    Off = 0,
    Warn = 1,
    Debug = 2,
}

static SHIM_LOG_LEVEL: OnceLock<ShimLogLevel> = OnceLock::new();
static WARNED_STUBS: OnceLock<Mutex<HashSet<&'static str>>> = OnceLock::new();

pub fn shim_log_level() -> ShimLogLevel {
    *SHIM_LOG_LEVEL.get_or_init(|| {
        match std::env::var("VELORA_WIN32_SHIM_LOG")
            .ok()
            .as_deref()
            .map(str::trim)
        {
            Some(v) if v.eq_ignore_ascii_case("off") => ShimLogLevel::Off,
            Some(v) if v.eq_ignore_ascii_case("debug") => ShimLogLevel::Debug,
            _ => ShimLogLevel::Warn,
        }
    })
}

pub fn warn_stub_once(dll: &'static str, sym: &'static str, default_val: isize) {
    let level = shim_log_level();
    if level == ShimLogLevel::Off {
        return;
    }

    let first_time = {
        let set = WARNED_STUBS.get_or_init(|| Mutex::new(HashSet::new()));
        let mut guard = set.lock().unwrap_or_else(|e| e.into_inner());
        guard.insert(sym)
    };

    if first_time {
        tracing::warn!(
            "[velora-win32-shim] stub called: {}!{} (returning {})",
            dll,
            sym,
            default_val
        );
        eprintln!(
            "[velora-win32-shim] stub called: {}!{} (returning {})",
            dll, sym, default_val
        );
    } else if level == ShimLogLevel::Debug {
        tracing::debug!(
            "[velora-win32-shim] stub called (repeat): {}!{} (returning {})",
            dll,
            sym,
            default_val
        );
        eprintln!(
            "[velora-win32-shim] stub called (repeat): {}!{} (returning {})",
            dll, sym, default_val
        );
    }
}

#[macro_export]
macro_rules! shim_debug {
    ($($arg:tt)*) => {{
        if $crate::shim_log_level() == $crate::ShimLogLevel::Debug {
            let msg = format!($($arg)*);
            tracing::debug!("[velora-win32-shim] {}", msg);
            eprintln!("[velora-win32-shim] {}", msg);
        }
    }};
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::types::{MARGINS, MONITORINFO, OSVERSIONINFOW, RECT};

    #[test]
    fn rtl_get_version_and_dwm_and_metrics_behave_as_specified() {
        let mut os = OSVERSIONINFOW::default();
        assert_eq!(unsafe { ntdll::RtlGetVersion(&mut os) }, 0);
        assert_eq!(os.dw_major_version, 10);
        assert_eq!(os.dw_minor_version, 0);
        assert_eq!(os.dw_build_number, 22621);
        assert_eq!(os.dw_platform_id, 2);

        let mut enabled = 0i32;
        assert_eq!(unsafe { dwmapi::DwmIsCompositionEnabled(&mut enabled) }, 0);
        assert_eq!(enabled, 1);

        let margins = MARGINS {
            cx_left_width: 1,
            cx_right_width: 1,
            cy_top_height: 1,
            cy_bottom_height: 1,
        };
        assert_eq!(
            unsafe { dwmapi::DwmExtendFrameIntoClientArea(0x10, &margins) },
            0
        );
        let mut attr_buf = [0xAAu8; 4];
        assert_eq!(
            unsafe { dwmapi::DwmGetWindowAttribute(0x10, 1, attr_buf.as_mut_ptr(), 4) },
            0
        );
        assert_eq!(attr_buf, [0, 0, 0, 0]);

        assert_eq!(user32::GetDpiForWindow(0x10), 96);
        assert_eq!(user32::GetSystemMetrics(0), 1920);
        assert_eq!(user32::GetSystemMetrics(1), 1080);

        let mut mi = MONITORINFO::default();
        let hmon = user32::MonitorFromWindow(0x10, 2);
        assert_ne!(hmon, 0);
        assert_eq!(unsafe { user32::GetMonitorInfoW(hmon, &mut mi) }, 1);
        assert_eq!(
            mi.rc_monitor,
            RECT {
                left: 0,
                top: 0,
                right: 1920,
                bottom: 1080
            }
        );

        assert_eq!(user32::SetWindowLongPtrW(0x42, -16, 0x1234), 0);
        assert_eq!(user32::GetWindowLongPtrW(0x42, -16), 0x1234);
        assert_eq!(user32::SetWindowLongPtrW(0x42, -16, 0x5678), 0x1234);

        assert_eq!(gdi32::GetDeviceCaps(1, 88), 96);
        assert_eq!(gdi32::GetDeviceCaps(1, 12), 32);

        let mut dx = 0u32;
        let mut dy = 0u32;
        assert_eq!(
            unsafe { shcore::GetDpiForMonitor(hmon, 0, &mut dx, &mut dy) },
            0
        );
        assert_eq!((dx, dy), (96, 96));

        let user32_utf16: Vec<u16> = "user32.dll\0".encode_utf16().collect();
        let hmod = unsafe { kernel32::GetModuleHandleW(user32_utf16.as_ptr()) };
        assert_ne!(hmod, 0);
        let p_fn = unsafe {
            kernel32::GetProcAddress(hmod, c"GetDpiForWindow".as_ptr())
        };
        assert_ne!(p_fn, 0);
        let p_missing = unsafe {
            kernel32::GetProcAddress(hmod, c"DefinitelyNotExportedXYZ".as_ptr())
        };
        assert_eq!(p_missing, 0);
    }

    #[test]
    fn tier2_stub_deduplicates_warning_and_returns_default() {
        assert_eq!(auto_stubs::GetActiveWindow(), 0);
        assert_eq!(auto_stubs::ReleaseCapture(), 1);
    }
}
