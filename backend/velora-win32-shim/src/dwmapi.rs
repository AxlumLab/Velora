#![allow(non_snake_case)]

use crate::shim_debug;
use crate::types::MARGINS;

const S_OK: i32 = 0;

#[unsafe(no_mangle)]
pub unsafe extern "C" fn DwmIsCompositionEnabled(enabled: *mut i32) -> i32 {
    if !enabled.is_null() {
        unsafe { *enabled = 1 };
    }
    shim_debug!("dwmapi!DwmIsCompositionEnabled -> 1");
    S_OK
}

#[unsafe(no_mangle)]
pub unsafe extern "C" fn DwmSetWindowAttribute(
    hwnd: usize,
    attr: u32,
    _pv: *const u8,
    cb: u32,
) -> i32 {
    shim_debug!(
        "dwmapi!DwmSetWindowAttribute(hwnd=0x{:x}, attr={}, cb={})",
        hwnd,
        attr,
        cb
    );
    S_OK
}

#[unsafe(no_mangle)]
pub unsafe extern "C" fn DwmExtendFrameIntoClientArea(
    hwnd: usize,
    margins: *const MARGINS,
) -> i32 {
    if !margins.is_null() {
        let m = unsafe { *margins };
        shim_debug!(
            "dwmapi!DwmExtendFrameIntoClientArea(hwnd=0x{:x}, l={}, r={}, t={}, b={})",
            hwnd,
            m.cx_left_width,
            m.cx_right_width,
            m.cy_top_height,
            m.cy_bottom_height
        );
    } else {
        shim_debug!("dwmapi!DwmExtendFrameIntoClientArea(hwnd=0x{:x}, null)", hwnd);
    }
    S_OK
}

#[unsafe(no_mangle)]
pub unsafe extern "C" fn DwmGetWindowAttribute(
    hwnd: usize,
    attr: u32,
    pv: *mut u8,
    cb: u32,
) -> i32 {
    if !pv.is_null() && cb > 0 {
        unsafe { std::ptr::write_bytes(pv, 0, cb as usize) };
    }
    shim_debug!(
        "dwmapi!DwmGetWindowAttribute(hwnd=0x{:x}, attr={}, cb={})",
        hwnd,
        attr,
        cb
    );
    S_OK
}
