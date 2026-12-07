#![allow(non_snake_case)]

use crate::shim_debug;

const FAKE_RGN_HANDLE: usize = 0x3001;

#[unsafe(no_mangle)]
pub extern "C" fn GetDeviceCaps(hdc: usize, index: i32) -> i32 {
    let val = match index {
        12 => 32, // BITSPIXEL
        88 => 96, // LOGPIXELSX
        90 => 96, // LOGPIXELSY
        _ => 0,
    };
    shim_debug!("gdi32!GetDeviceCaps(hdc=0x{:x}, index={}) -> {}", hdc, index, val);
    val
}

#[unsafe(no_mangle)]
pub extern "C" fn DeleteObject(ho: usize) -> i32 {
    shim_debug!("gdi32!DeleteObject(0x{:x}) -> 1", ho);
    1
}

#[unsafe(no_mangle)]
pub extern "C" fn CreateRectRgn(x1: i32, y1: i32, x2: i32, y2: i32) -> usize {
    shim_debug!(
        "gdi32!CreateRectRgn({}, {}, {}, {}) -> 0x{:x}",
        x1,
        y1,
        x2,
        y2,
        FAKE_RGN_HANDLE
    );
    FAKE_RGN_HANDLE
}
