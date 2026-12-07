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
    let raw = info as *mut u32;
    unsafe {
        let reported_size = *raw;
        *raw.add(1) = 10; // dwMajorVersion
        *raw.add(2) = 0; // dwMinorVersion
        *raw.add(3) = 22621; // dwBuildNumber
        *raw.add(4) = 2; // dwPlatformId = VER_PLATFORM_WIN32_NT
        // Respect caller's dwOSVersionInfoSize: on Linux CharSet.Auto uses 1-byte chars (148/156 bytes),
        // whereas CharSet.Unicode uses 2-byte chars (276/284 bytes). Never write past reported_size.
        let bytes = info as *mut u8;
        if reported_size >= 276 {
            std::ptr::write_bytes(bytes.add(20), 0, 256);
        } else if reported_size >= 148 {
            std::ptr::write_bytes(bytes.add(20), 0, 128);
        } else if reported_size > 20 {
            std::ptr::write_bytes(bytes.add(20), 0, (reported_size - 20) as usize);
        }
    }
    shim_debug!("ntdll!RtlGetVersion -> 10.0.22621");
    STATUS_SUCCESS
}
