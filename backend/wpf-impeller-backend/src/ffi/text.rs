use std::ffi::c_char;

use super::cstr_to_string;
use super::types::{NativeFontMetrics, NativePositionedGlyph, NativeShapedGlyph, WpfResult};
use crate::BackendHost;

#[unsafe(no_mangle)]
pub extern "C" fn wpf_text_resolve_font(
    host: *mut BackendHost,
    family_name_utf8: *const c_char,
    weight: u16,
    style: u32,
    out_font_face_id: *mut u64,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        if out_font_face_id.is_null() {
            return WpfResult::InvalidArgument;
        }
        let family = match unsafe { cstr_to_string(family_name_utf8) } {
            Ok(name) => name,
            Err(err) => return err,
        };
        match host.text.resolve_font(&family, weight, style) {
            Ok(id) => {
                unsafe {
                    *out_font_face_id = id;
                }
                WpfResult::Ok
            }
            Err(err) => err,
        }
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_text_release_font(host: *mut BackendHost, font_face_id: u64) -> WpfResult {
    crate::ffi_guard!(host, |host| { host.text.release_font(font_face_id) })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_text_get_metrics(
    host: *mut BackendHost,
    font_face_id: u64,
    out_metrics: *mut NativeFontMetrics,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        if out_metrics.is_null() {
            return WpfResult::InvalidArgument;
        }
        match host.text.get_metrics(font_face_id) {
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

#[unsafe(no_mangle)]
pub extern "C" fn wpf_text_shape(
    host: *mut BackendHost,
    font_face_id: u64,
    font_size: f32,
    utf8_ptr: *const u8,
    utf8_len: usize,
    out_glyphs: *mut NativePositionedGlyph,
    capacity: usize,
    out_count: *mut usize,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        if out_count.is_null() || !font_size.is_finite() || font_size <= 0.0 {
            return WpfResult::InvalidArgument;
        }
        if utf8_len == 0 {
            unsafe {
                *out_count = 0;
            }
            return match host.text.shape_text(font_face_id, font_size, "") {
                Ok(_) => WpfResult::Ok,
                Err(err) => err,
            };
        }
        if utf8_ptr.is_null() {
            return WpfResult::InvalidArgument;
        }
        let bytes = unsafe { std::slice::from_raw_parts(utf8_ptr, utf8_len) };
        let Ok(text) = std::str::from_utf8(bytes) else {
            return WpfResult::InvalidArgument;
        };

        let glyphs = match host.text.shape_text(font_face_id, font_size, text) {
            Ok(g) => g,
            Err(err) => return err,
        };

        unsafe {
            *out_count = glyphs.len();
        }
        if glyphs.is_empty() {
            return WpfResult::Ok;
        }
        if out_glyphs.is_null() || capacity < glyphs.len() {
            return WpfResult::BufferTooSmall;
        }
        unsafe {
            std::ptr::copy_nonoverlapping(glyphs.as_ptr(), out_glyphs, glyphs.len());
        }
        WpfResult::Ok
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_text_shape_runs(
    host: *mut BackendHost,
    font_face_id: u64,
    font_size: f32,
    utf8_ptr: *const u8,
    utf8_len: usize,
    out_glyphs: *mut NativeShapedGlyph,
    capacity: usize,
    out_count: *mut usize,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        if out_count.is_null() || !font_size.is_finite() || font_size <= 0.0 {
            return WpfResult::InvalidArgument;
        }
        if utf8_len == 0 {
            unsafe {
                *out_count = 0;
            }
            return match host.text.shape_text_runs(font_face_id, font_size, "") {
                Ok(_) => WpfResult::Ok,
                Err(err) => err,
            };
        }
        if utf8_ptr.is_null() {
            return WpfResult::InvalidArgument;
        }
        let bytes = unsafe { std::slice::from_raw_parts(utf8_ptr, utf8_len) };
        let Ok(text) = std::str::from_utf8(bytes) else {
            return WpfResult::InvalidArgument;
        };

        let glyphs = match host.text.shape_text_runs(font_face_id, font_size, text) {
            Ok(g) => g,
            Err(err) => return err,
        };

        unsafe {
            *out_count = glyphs.len();
        }
        if glyphs.is_empty() {
            return WpfResult::Ok;
        }
        if out_glyphs.is_null() || capacity < glyphs.len() {
            return WpfResult::BufferTooSmall;
        }
        unsafe {
            std::ptr::copy_nonoverlapping(glyphs.as_ptr(), out_glyphs, glyphs.len());
        }
        WpfResult::Ok
    })
}
