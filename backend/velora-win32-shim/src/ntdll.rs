#![allow(non_snake_case)]

use crate::shim_debug;
use crate::types::OSVERSIONINFOW;

const STATUS_SUCCESS: i32 = 0;
const STATUS_INVALID_PARAMETER: i32 = -1073741811; // 0xC000000D

#[unsafe(no_mangle)]
pub unsafe extern "C" fn RtlGetVersion(info: *mut OSVERSIONINFOW) -> i32 {
    if info.is_null() {
        return STATUS_INVALID_PARAMETER;
    }
    let r = unsafe { &mut *info };
    r.dw_major_version = 10;
    r.dw_minor_version = 0;
    r.dw_build_number = 22621;
    r.dw_platform_id = 2; // VER_PLATFORM_WIN32_NT
    r.sz_csd_version = [0; 128];
    shim_debug!("ntdll!RtlGetVersion -> 10.0.22621");
    STATUS_SUCCESS
}
