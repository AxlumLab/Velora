#![allow(non_snake_case)]

use std::collections::HashMap;
use std::sync::atomic::{AtomicU32, Ordering};
use std::sync::{Mutex, OnceLock};

use crate::shim_debug;
use crate::types::{MONITORINFO, POINT, RECT};

const FAKE_MONITOR_HANDLE: usize = 0x1001;
const FAKE_FOREGROUND_HWND: usize = 0x1000;
const SPI_GETWORKAREA: u32 = 0x0030;

static WINDOW_LONGS: OnceLock<Mutex<HashMap<(usize, i32), isize>>> = OnceLock::new();
static REGISTERED_MESSAGES: OnceLock<Mutex<HashMap<Vec<u16>, u32>>> = OnceLock::new();
static NEXT_REGISTERED_MSG: AtomicU32 = AtomicU32::new(0xC001);

fn window_longs() -> &'static Mutex<HashMap<(usize, i32), isize>> {
    WINDOW_LONGS.get_or_init(|| Mutex::new(HashMap::new()))
}

fn registered_messages() -> &'static Mutex<HashMap<Vec<u16>, u32>> {
    REGISTERED_MESSAGES.get_or_init(|| Mutex::new(HashMap::new()))
}

unsafe fn read_utf16_nul(ptr: *const u16) -> Vec<u16> {
    if ptr.is_null() {
        return Vec::new();
    }
    let mut out = Vec::new();
    let mut i = 0usize;
    loop {
        let ch = unsafe { *ptr.add(i) };
        if ch == 0 || i > 4096 {
            break;
        }
        out.push(ch);
        i += 1;
    }
    out
}

#[unsafe(no_mangle)]
pub extern "C" fn GetDpiForWindow(hwnd: usize) -> u32 {
    shim_debug!("user32!GetDpiForWindow(hwnd=0x{:x}) -> 96", hwnd);
    96
}

#[unsafe(no_mangle)]
pub extern "C" fn GetSystemMetrics(index: i32) -> i32 {
    let val = match index {
        0 => 1920,  // SM_CXSCREEN
        1 => 1080,  // SM_CYSCREEN
        2 => 16,    // SM_CXVSCROLL
        3 => 16,    // SM_CYHSCROLL
        4 => 32,    // SM_CYCAPTION
        16 => 1920, // SM_CXFULLSCREEN
        17 => 1040, // SM_CYFULLSCREEN
        32 => 4,    // SM_CXFRAME
        33 => 4,    // SM_CYFRAME
        _ => 0,
    };
    shim_debug!("user32!GetSystemMetrics({}) -> {}", index, val);
    val
}

#[unsafe(no_mangle)]
pub extern "C" fn GetSystemMetricsForDpi(index: i32, dpi: u32) -> i32 {
    let base = GetSystemMetrics(index);
    let val = if dpi == 0 || dpi == 96 {
        base
    } else {
        (base as i64 * dpi as i64 / 96) as i32
    };
    shim_debug!("user32!GetSystemMetricsForDpi({}, dpi={}) -> {}", index, dpi, val);
    val
}

#[unsafe(no_mangle)]
pub extern "C" fn GetWindowLongW(hwnd: usize, index: i32) -> i32 {
    GetWindowLongPtrW(hwnd, index) as i32
}

#[unsafe(no_mangle)]
pub extern "C" fn SetWindowLongW(hwnd: usize, index: i32, new_val: i32) -> i32 {
    SetWindowLongPtrW(hwnd, index, new_val as isize) as i32
}

#[unsafe(no_mangle)]
pub extern "C" fn GetWindowLongPtrW(hwnd: usize, index: i32) -> isize {
    let guard = window_longs().lock().unwrap_or_else(|e| e.into_inner());
    let val = guard.get(&(hwnd, index)).copied().unwrap_or(0);
    shim_debug!("user32!GetWindowLongPtrW(hwnd=0x{:x}, idx={}) -> 0x{:x}", hwnd, index, val);
    val
}

#[unsafe(no_mangle)]
pub extern "C" fn SetWindowLongPtrW(hwnd: usize, index: i32, new_val: isize) -> isize {
    let mut guard = window_longs().lock().unwrap_or_else(|e| e.into_inner());
    let prev = guard.insert((hwnd, index), new_val).unwrap_or(0);
    shim_debug!(
        "user32!SetWindowLongPtrW(hwnd=0x{:x}, idx={}, val=0x{:x}) -> prev=0x{:x}",
        hwnd,
        index,
        new_val,
        prev
    );
    prev
}

#[unsafe(no_mangle)]
pub extern "C" fn MonitorFromWindow(hwnd: usize, flags: u32) -> usize {
    shim_debug!(
        "user32!MonitorFromWindow(hwnd=0x{:x}, flags={}) -> 0x{:x}",
        hwnd,
        flags,
        FAKE_MONITOR_HANDLE
    );
    FAKE_MONITOR_HANDLE
}

#[unsafe(no_mangle)]
pub unsafe extern "C" fn MonitorFromRect(_rect: *const RECT, flags: u32) -> usize {
    shim_debug!(
        "user32!MonitorFromRect(flags={}) -> 0x{:x}",
        flags,
        FAKE_MONITOR_HANDLE
    );
    FAKE_MONITOR_HANDLE
}

#[unsafe(no_mangle)]
pub unsafe extern "C" fn GetMonitorInfoW(hmon: usize, info: *mut MONITORINFO) -> i32 {
    if info.is_null() {
        return 0;
    }
    let out = unsafe { &mut *info };
    if out.cb_size == 0 {
        out.cb_size = std::mem::size_of::<MONITORINFO>() as u32;
    }
    out.rc_monitor = RECT {
        left: 0,
        top: 0,
        right: 1920,
        bottom: 1080,
    };
    out.rc_work = RECT {
        left: 0,
        top: 0,
        right: 1920,
        bottom: 1040,
    };
    out.dw_flags = 1; // MONITORINFOF_PRIMARY
    shim_debug!("user32!GetMonitorInfoW(hmon=0x{:x}) -> 1", hmon);
    1
}

#[unsafe(no_mangle)]
pub unsafe extern "C" fn GetMonitorInfo(hmon: usize, info: *mut MONITORINFO) -> i32 {
    unsafe { GetMonitorInfoW(hmon, info) }
}

#[unsafe(no_mangle)]
pub unsafe extern "C" fn SystemParametersInfoW(
    ui_action: u32,
    ui_param: u32,
    pv_param: *mut u8,
    _f_win_ini: u32,
) -> i32 {
    if ui_action == SPI_GETWORKAREA && !pv_param.is_null() {
        let rect = unsafe { &mut *(pv_param as *mut RECT) };
        *rect = RECT {
            left: 0,
            top: 0,
            right: 1920,
            bottom: 1040,
        };
    }
    shim_debug!(
        "user32!SystemParametersInfoW(action=0x{:x}, param={}) -> 1",
        ui_action,
        ui_param
    );
    1
}

#[unsafe(no_mangle)]
pub extern "C" fn SetWindowPos(
    hwnd: usize,
    _hwnd_insert_after: usize,
    x: i32,
    y: i32,
    cx: i32,
    cy: i32,
    flags: u32,
) -> i32 {
    shim_debug!(
        "user32!SetWindowPos(hwnd=0x{:x}, x={}, y={}, cx={}, cy={}, flags=0x{:x}) -> 1",
        hwnd,
        x,
        y,
        cx,
        cy,
        flags
    );
    1
}

#[unsafe(no_mangle)]
pub extern "C" fn SendMessageW(hwnd: usize, msg: u32, wparam: usize, lparam: isize) -> isize {
    shim_debug!(
        "user32!SendMessageW(hwnd=0x{:x}, msg=0x{:x}, w={}, l={}) -> 0",
        hwnd,
        msg,
        wparam,
        lparam
    );
    0
}

#[unsafe(no_mangle)]
pub extern "C" fn PostMessageW(hwnd: usize, msg: u32, wparam: usize, lparam: isize) -> i32 {
    shim_debug!(
        "user32!PostMessageW(hwnd=0x{:x}, msg=0x{:x}, w={}, l={}) -> 1",
        hwnd,
        msg,
        wparam,
        lparam
    );
    1
}

#[unsafe(no_mangle)]
pub unsafe extern "C" fn RegisterWindowMessageW(lp_string: *const u16) -> u32 {
    let key = unsafe { read_utf16_nul(lp_string) };
    if key.is_empty() {
        return 0;
    }
    let mut guard = registered_messages().lock().unwrap_or_else(|e| e.into_inner());
    let id = *guard
        .entry(key)
        .or_insert_with(|| NEXT_REGISTERED_MSG.fetch_add(1, Ordering::Relaxed));
    shim_debug!("user32!RegisterWindowMessageW -> 0x{:x}", id);
    id
}

#[unsafe(no_mangle)]
pub unsafe extern "C" fn GetCursorPos(lp_point: *mut POINT) -> i32 {
    if lp_point.is_null() {
        return 0;
    }
    unsafe {
        *lp_point = POINT { x: 0, y: 0 };
    }
    shim_debug!("user32!GetCursorPos -> (0, 0)");
    1
}

#[unsafe(no_mangle)]
pub extern "C" fn GetForegroundWindow() -> usize {
    shim_debug!("user32!GetForegroundWindow -> 0x{:x}", FAKE_FOREGROUND_HWND);
    FAKE_FOREGROUND_HWND
}

#[unsafe(no_mangle)]
pub extern "C" fn IsWindow(hwnd: usize) -> i32 {
    let res = if hwnd != 0 { 1 } else { 0 };
    shim_debug!("user32!IsWindow(hwnd=0x{:x}) -> {}", hwnd, res);
    res
}

#[unsafe(no_mangle)]
pub unsafe extern "C" fn GetClientRect(hwnd: usize, lp_rect: *mut RECT) -> i32 {
    if lp_rect.is_null() {
        return 0;
    }
    unsafe {
        *lp_rect = RECT {
            left: 0,
            top: 0,
            right: 1280,
            bottom: 720,
        };
    }
    shim_debug!("user32!GetClientRect(hwnd=0x{:x}) -> 1280x720", hwnd);
    1
}

#[unsafe(no_mangle)]
pub unsafe extern "C" fn GetWindowRect(hwnd: usize, lp_rect: *mut RECT) -> i32 {
    if lp_rect.is_null() {
        return 0;
    }
    unsafe {
        *lp_rect = RECT {
            left: 0,
            top: 0,
            right: 1280,
            bottom: 720,
        };
    }
    shim_debug!("user32!GetWindowRect(hwnd=0x{:x}) -> 1280x720", hwnd);
    1
}
