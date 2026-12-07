#![allow(non_snake_case)]

use std::ffi::CStr;
use std::sync::atomic::{AtomicU32, Ordering};

use crate::{dwmapi, gdi32, ntdll, shcore, shim_debug, user32, uxtheme};

const FAKE_MODULE_HANDLE: usize = 0x2000;
static NEXT_THREAD_ID: AtomicU32 = AtomicU32::new(1001);

thread_local! {
    static THREAD_ID: u32 = NEXT_THREAD_ID.fetch_add(1, Ordering::Relaxed);
}

#[unsafe(no_mangle)]
pub extern "C" fn GetCurrentThreadId() -> u32 {
    let id = THREAD_ID.with(|&id| id);
    shim_debug!("kernel32!GetCurrentThreadId -> {}", id);
    id
}

#[unsafe(no_mangle)]
pub unsafe extern "C" fn GetModuleHandleW(lp_module_name: *const u16) -> usize {
    if lp_module_name.is_null() {
        shim_debug!("kernel32!GetModuleHandleW(NULL) -> 0x{:x}", FAKE_MODULE_HANDLE);
        return FAKE_MODULE_HANDLE;
    }
    let mut units = Vec::new();
    let mut i = 0usize;
    loop {
        let c = unsafe { *lp_module_name.add(i) };
        if c == 0 || i > 512 {
            break;
        }
        units.push(c);
        i += 1;
    }
    let name = String::from_utf16_lossy(&units);
    let stem = name
        .rsplit(['\\', '/'])
        .next()
        .unwrap_or(&name)
        .to_ascii_lowercase();
    let normalized = stem.strip_suffix(".dll").unwrap_or(&stem);
    let known = matches!(
        normalized,
        "user32"
            | "dwmapi"
            | "uxtheme"
            | "gdi32"
            | "kernel32"
            | "ntdll"
            | "shcore"
            | "shell32"
            | "ole32"
            | "advapi32"
            | "imm32"
            | "comctl32"
            | "winmm"
            | "propsys"
            | "version"
            | "oleaut32"
    );
    let handle = if known { FAKE_MODULE_HANDLE } else { 0 };
    shim_debug!("kernel32!GetModuleHandleW('{}') -> 0x{:x}", name, handle);
    handle
}

#[unsafe(no_mangle)]
pub unsafe extern "C" fn GetProcAddress(h_module: usize, lp_proc_name: *const i8) -> usize {
    if h_module == 0 || lp_proc_name.is_null() {
        return 0;
    }
    let Ok(name) = unsafe { CStr::from_ptr(lp_proc_name as *const std::ffi::c_char) }.to_str() else {
        return 0;
    };
    let addr = lookup_tier1_symbol(name);
    shim_debug!(
        "kernel32!GetProcAddress(0x{:x}, '{}') -> 0x{:x}",
        h_module,
        name,
        addr
    );
    addr
}

#[unsafe(no_mangle)]
pub extern "C" fn AllocConsole() -> i32 {
    shim_debug!("kernel32!AllocConsole -> 1");
    1
}

#[unsafe(no_mangle)]
pub extern "C" fn FreeConsole() -> i32 {
    shim_debug!("kernel32!FreeConsole -> 1");
    1
}

pub fn lookup_tier1_symbol(name: &str) -> usize {
    match name {
        "RtlGetVersion" => ntdll::RtlGetVersion as *const () as usize,
        "DwmIsCompositionEnabled" => dwmapi::DwmIsCompositionEnabled as *const () as usize,
        "DwmSetWindowAttribute" => dwmapi::DwmSetWindowAttribute as *const () as usize,
        "DwmExtendFrameIntoClientArea" => dwmapi::DwmExtendFrameIntoClientArea as *const () as usize,
        "DwmGetWindowAttribute" => dwmapi::DwmGetWindowAttribute as *const () as usize,
        "ShouldAppsUseDarkMode" => uxtheme::ShouldAppsUseDarkMode as *const () as usize,
        "AllowDarkModeForWindow" => uxtheme::AllowDarkModeForWindow as *const () as usize,
        "SetWindowTheme" => uxtheme::SetWindowTheme as *const () as usize,
        "RefreshImmersiveColorPolicyState" => {
            uxtheme::RefreshImmersiveColorPolicyState as *const () as usize
        }
        "GetDpiForMonitor" => shcore::GetDpiForMonitor as *const () as usize,
        "GetDpiForWindow" => user32::GetDpiForWindow as *const () as usize,
        "GetSystemMetrics" => user32::GetSystemMetrics as *const () as usize,
        "GetSystemMetricsForDpi" => user32::GetSystemMetricsForDpi as *const () as usize,
        "GetWindowLongW" => user32::GetWindowLongW as *const () as usize,
        "SetWindowLongW" => user32::SetWindowLongW as *const () as usize,
        "GetWindowLongPtrW" => user32::GetWindowLongPtrW as *const () as usize,
        "SetWindowLongPtrW" => user32::SetWindowLongPtrW as *const () as usize,
        "MonitorFromWindow" => user32::MonitorFromWindow as *const () as usize,
        "MonitorFromRect" => user32::MonitorFromRect as *const () as usize,
        "GetMonitorInfo" => user32::GetMonitorInfo as *const () as usize,
        "GetMonitorInfoW" => user32::GetMonitorInfoW as *const () as usize,
        "SystemParametersInfoW" => user32::SystemParametersInfoW as *const () as usize,
        "SetWindowPos" => user32::SetWindowPos as *const () as usize,
        "SendMessageW" => user32::SendMessageW as *const () as usize,
        "PostMessageW" => user32::PostMessageW as *const () as usize,
        "RegisterWindowMessageW" => user32::RegisterWindowMessageW as *const () as usize,
        "GetCursorPos" => user32::GetCursorPos as *const () as usize,
        "GetForegroundWindow" => user32::GetForegroundWindow as *const () as usize,
        "IsWindow" => user32::IsWindow as *const () as usize,
        "GetClientRect" => user32::GetClientRect as *const () as usize,
        "GetWindowRect" => user32::GetWindowRect as *const () as usize,
        "GetDeviceCaps" => gdi32::GetDeviceCaps as *const () as usize,
        "DeleteObject" => gdi32::DeleteObject as *const () as usize,
        "CreateRectRgn" => gdi32::CreateRectRgn as *const () as usize,
        "GetCurrentThreadId" => GetCurrentThreadId as *const () as usize,
        "GetModuleHandleW" => GetModuleHandleW as *const () as usize,
        "GetProcAddress" => GetProcAddress as *const () as usize,
        "AllocConsole" => AllocConsole as *const () as usize,
        "FreeConsole" => FreeConsole as *const () as usize,
        _ => 0,
    }
}
