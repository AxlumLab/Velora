//! C ABI exports consumed by `Wpf.Backend.Impeller`.

use std::ffi::{CStr, CString, c_char, c_void};

use crate::{ABI_VERSION, BackendHost};
use types::WpfResult;

/// Validates `host` and catches any Rust panic before crossing the `extern "C"` FFI boundary.
pub(crate) fn guard_host<F>(host: *mut BackendHost, f: F) -> WpfResult
where
    F: FnOnce(&BackendHost) -> WpfResult,
{
    if host.is_null() {
        return WpfResult::InvalidHandle;
    }

    match std::panic::catch_unwind(std::panic::AssertUnwindSafe(|| {
        // SAFETY: Caller guarantees `host` is a valid pointer returned by `wpf_backend_init`.
        // Subsystems use interior mutability (`Mutex` / atomics), so shared `&BackendHost`
        // prevents `&mut` aliasing UB across reentrant callbacks and background wakes.
        let host_ref = unsafe { &*host };
        f(host_ref)
    })) {
        Ok(result) => result,
        Err(_) => {
            tracing::error!("Rust panic caught at FFI boundary");
            WpfResult::BackendError
        }
    }
}

#[macro_export]
macro_rules! ffi_guard {
    ($host:expr, |$h:ident| $body:block) => {
        $crate::ffi::guard_host($host, |$h| $body)
    };
    ($body:block) => {
        match std::panic::catch_unwind(std::panic::AssertUnwindSafe(|| $body)) {
            Ok(result) => result,
            Err(_) => {
                tracing::error!("Rust panic caught at FFI boundary");
                $crate::ffi::types::WpfResult::BackendError
            }
        }
    };
}

pub(crate) unsafe fn cstr_to_string(ptr: *const c_char) -> Result<String, WpfResult> {
    if ptr.is_null() {
        return Err(WpfResult::InvalidArgument);
    }
    let cstr = unsafe { CStr::from_ptr(ptr) };
    cstr.to_str()
        .map(str::to_owned)
        .map_err(|_| WpfResult::InvalidArgument)
}
pub mod clipboard;
pub mod image;
pub mod render;
pub mod text;
pub mod types;
pub mod window;

#[unsafe(no_mangle)]
pub extern "C" fn wpf_backend_abi_version() -> u32 {
    ABI_VERSION
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_backend_init(out_host: *mut *mut BackendHost) -> WpfResult {
    ffi_guard!({
        if out_host.is_null() {
            return WpfResult::InvalidArgument;
        }
        let host = Box::new(BackendHost::new());
        unsafe {
            *out_host = Box::into_raw(host);
        }
        WpfResult::Ok
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_backend_shutdown(host: *mut BackendHost) -> WpfResult {
    ffi_guard!({
        if host.is_null() {
            return WpfResult::InvalidHandle;
        }
        unsafe {
            drop(Box::from_raw(host));
        }
        WpfResult::Ok
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_dispatcher_run(
    host: *mut BackendHost,
    on_tick: Option<extern "C" fn(*mut c_void)>,
    user_data: *mut c_void,
) -> WpfResult {
    ffi_guard!(host, |host| {
        host.window.run_event_loop(on_tick, user_data)
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_dispatcher_wake(host: *mut BackendHost) -> WpfResult {
    ffi_guard!(host, |host| { host.window.wake() })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_dispatcher_request_exit(host: *mut BackendHost) -> WpfResult {
    ffi_guard!(host, |host| { host.window.request_exit() })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_dispatcher_schedule_timer(
    host: *mut BackendHost,
    delay_ms: u64,
    on_timer: Option<extern "C" fn(*mut c_void, u64)>,
    user_data: *mut c_void,
    out_timer_id: *mut u64,
) -> WpfResult {
    ffi_guard!(host, |host| {
        if out_timer_id.is_null() {
            return WpfResult::InvalidArgument;
        }
        let timer_id = host.window.schedule_timer(delay_ms, on_timer, user_data);
        unsafe {
            *out_timer_id = timer_id;
        }
        WpfResult::Ok
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_dispatcher_cancel_timer(host: *mut BackendHost, timer_id: u64) -> WpfResult {
    ffi_guard!(host, |host| { host.window.cancel_timer(timer_id) })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_string_free(ptr: *mut c_char) {
    if ptr.is_null() {
        return;
    }
    let _ = std::panic::catch_unwind(std::panic::AssertUnwindSafe(|| unsafe {
        drop(CString::from_raw(ptr));
    }));
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn guard_rejects_null_host() {
        let res = ffi_guard!(std::ptr::null_mut(), |_host| { WpfResult::Ok });
        assert_eq!(res, WpfResult::InvalidHandle);
    }

    #[test]
    fn guard_catches_panic_and_returns_backend_error() {
        let mut host = BackendHost::new();
        let res = ffi_guard!(&mut host as *mut BackendHost, |_host| {
            panic!("simulated panic inside FFI");
        });
        assert_eq!(res, WpfResult::BackendError);
    }

    #[test]
    fn init_and_shutdown_roundtrip_and_string_free_null() {
        let mut host: *mut BackendHost = std::ptr::null_mut();
        assert_eq!(
            wpf_backend_init(std::ptr::null_mut()),
            WpfResult::InvalidArgument
        );
        assert_eq!(wpf_backend_init(&mut host), WpfResult::Ok);
        assert!(!host.is_null());
        assert_eq!(wpf_backend_shutdown(host), WpfResult::Ok);
        assert_eq!(
            wpf_backend_shutdown(std::ptr::null_mut()),
            WpfResult::InvalidHandle
        );
        wpf_string_free(std::ptr::null_mut());
    }
}
