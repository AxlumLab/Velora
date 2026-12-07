#![allow(non_snake_case)]

use crate::shim_debug;

const S_OK: i32 = 0;

#[unsafe(no_mangle)]
pub extern "C" fn ShouldAppsUseDarkMode() -> u8 {
    shim_debug!("uxtheme!ShouldAppsUseDarkMode -> 0");
    0
}

#[unsafe(no_mangle)]
pub extern "C" fn AllowDarkModeForWindow(hwnd: usize, allow: u8) -> u8 {
    shim_debug!("uxtheme!AllowDarkModeForWindow(hwnd=0x{:x}, allow={})", hwnd, allow);
    1
}

#[unsafe(no_mangle)]
pub unsafe extern "C" fn SetWindowTheme(
    hwnd: usize,
    _sub_app_name: *const u16,
    _sub_id_list: *const u16,
) -> i32 {
    shim_debug!("uxtheme!SetWindowTheme(hwnd=0x{:x})", hwnd);
    S_OK
}

#[unsafe(no_mangle)]
pub extern "C" fn RefreshImmersiveColorPolicyState() {
    shim_debug!("uxtheme!RefreshImmersiveColorPolicyState");
}
