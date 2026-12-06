use super::types::{NativeImageInfo, WpfResult};
use crate::BackendHost;

#[unsafe(no_mangle)]
pub extern "C" fn wpf_image_decode_memory(
    host: *mut BackendHost,
    data: *const u8,
    len: usize,
    out_image_id: *mut u64,
    out_info: *mut NativeImageInfo,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        if data.is_null() || len == 0 || out_image_id.is_null() || out_info.is_null() {
            return WpfResult::InvalidArgument;
        }
        let slice = unsafe { std::slice::from_raw_parts(data, len) };
        match host.image.decode_from_memory(slice) {
            Ok((id, info)) => {
                unsafe {
                    *out_image_id = id;
                    *out_info = info;
                }
                WpfResult::Ok
            }
            Err(err) => err,
        }
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_image_create_rgba8(
    host: *mut BackendHost,
    rgba_ptr: *const u8,
    rgba_len: usize,
    width: i32,
    height: i32,
    out_image_id: *mut u64,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        if rgba_ptr.is_null() || width <= 0 || height <= 0 || out_image_id.is_null() {
            return WpfResult::InvalidArgument;
        }
        let slice = unsafe { std::slice::from_raw_parts(rgba_ptr, rgba_len) };
        match host.image.create_from_rgba8(slice, width, height) {
            Ok(id) => {
                unsafe {
                    *out_image_id = id;
                }
                WpfResult::Ok
            }
            Err(err) => err,
        }
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_image_destroy(host: *mut BackendHost, image_id: u64) -> WpfResult {
    crate::ffi_guard!(host, |host| { host.image.destroy_image(image_id) })
}
