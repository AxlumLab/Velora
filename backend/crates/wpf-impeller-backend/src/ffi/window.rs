use std::ffi::c_char;

use super::cstr_to_string;
use super::types::{NativeWindowCallbacks, NativeWindowMetrics, WpfResult};
use crate::BackendHost;

#[unsafe(no_mangle)]
pub extern "C" fn wpf_window_create(
    host: *mut BackendHost,
    title_utf8: *const c_char,
    width: i32,
    height: i32,
    resizable: u8,
    out_window_id: *mut u64,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        if out_window_id.is_null() {
            return WpfResult::InvalidArgument;
        }
        let title = match unsafe { cstr_to_string(title_utf8) } {
            Ok(t) => t,
            Err(err) => return err,
        };
        match host
            .window
            .create_window(title, width, height, resizable != 0)
        {
            Ok(id) => {
                unsafe {
                    *out_window_id = id;
                }
                WpfResult::Ok
            }
            Err(err) => err,
        }
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_window_destroy(host: *mut BackendHost, window_id: u64) -> WpfResult {
    crate::ffi_guard!(host, |host| { host.window.destroy_window(window_id) })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_window_set_callbacks(
    host: *mut BackendHost,
    window_id: u64,
    callbacks: *const NativeWindowCallbacks,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        if callbacks.is_null() {
            return WpfResult::InvalidArgument;
        }
        let cb = unsafe { *callbacks };
        host.window.set_callbacks(window_id, cb)
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_window_set_title(
    host: *mut BackendHost,
    window_id: u64,
    title_utf8: *const c_char,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        let title = match unsafe { cstr_to_string(title_utf8) } {
            Ok(t) => t,
            Err(err) => return err,
        };
        host.window.set_title(window_id, title)
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_window_set_size(
    host: *mut BackendHost,
    window_id: u64,
    logical_width: i32,
    logical_height: i32,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        host.window
            .set_size(window_id, logical_width, logical_height)
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_window_show(host: *mut BackendHost, window_id: u64) -> WpfResult {
    crate::ffi_guard!(host, |host| { host.window.set_visible(window_id, true) })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_window_hide(host: *mut BackendHost, window_id: u64) -> WpfResult {
    crate::ffi_guard!(host, |host| { host.window.set_visible(window_id, false) })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_window_request_redraw(host: *mut BackendHost, window_id: u64) -> WpfResult {
    crate::ffi_guard!(host, |host| { host.window.request_redraw(window_id) })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_window_set_cursor(
    host: *mut BackendHost,
    window_id: u64,
    cursor_kind: u32,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        host.window.set_cursor(window_id, cursor_kind)
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_window_get_metrics(
    host: *mut BackendHost,
    window_id: u64,
    out_metrics: *mut NativeWindowMetrics,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        if out_metrics.is_null() {
            return WpfResult::InvalidArgument;
        }
        match host.window.get_metrics(window_id) {
            Ok(metrics) => {
                unsafe {
                    *out_metrics = metrics;
                }
                WpfResult::Ok
            }
            Err(err) => err,
        }
    })
}
