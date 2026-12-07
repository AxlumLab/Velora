#![allow(non_snake_case)]

use crate::shim_debug;

const S_OK: i32 = 0;

#[unsafe(no_mangle)]
pub unsafe extern "C" fn GetDpiForMonitor(
    hmon: usize,
    dpi_type: u32,
    dpi_x: *mut u32,
    dpi_y: *mut u32,
) -> i32 {
    if !dpi_x.is_null() {
        unsafe { *dpi_x = 96 };
    }
    if !dpi_y.is_null() {
        unsafe { *dpi_y = 96 };
    }
    shim_debug!(
        "shcore!GetDpiForMonitor(hmon=0x{:x}, type={}) -> (96, 96)",
        hmon,
        dpi_type
    );
    S_OK
}
