use std::ffi::{CString, c_char};

use super::cstr_to_string;
use super::types::WpfResult;
use crate::BackendHost;

#[unsafe(no_mangle)]
pub extern "C" fn wpf_clipboard_get_text(
    host: *mut BackendHost,
    out_utf8: *mut *mut c_char,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        if out_utf8.is_null() {
            return WpfResult::InvalidArgument;
        }
        unsafe {
            *out_utf8 = std::ptr::null_mut();
        }
        match host.clipboard.get_text() {
            Ok(None) => WpfResult::Ok,
            Ok(Some(text)) => {
                let sanitized = if text.contains('\0') {
                    text.replace('\0', "")
                } else {
                    text
                };
                match CString::new(sanitized) {
                    Ok(cstr) => {
                        unsafe {
                            *out_utf8 = cstr.into_raw();
                        }
                        WpfResult::Ok
                    }
                    Err(_) => WpfResult::BackendError,
                }
            }
            Err(err) => err,
        }
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_clipboard_set_text(
    host: *mut BackendHost,
    text_utf8: *const c_char,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        let text = match unsafe { cstr_to_string(text_utf8) } {
            Ok(t) => t,
            Err(err) => return err,
        };
        host.clipboard.set_text(&text)
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_clipboard_clear(host: *mut BackendHost) -> WpfResult {
    crate::ffi_guard!(host, |host| { host.clipboard.clear() })
}
