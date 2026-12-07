#![allow(non_snake_case)]

#[macro_export]
macro_rules! win32_stub {
    ($dll:ident, $sym:ident, $ret:expr) => {
        #[unsafe(no_mangle)]
        pub extern "C" fn $sym() -> isize {
            $crate::warn_stub_once(stringify!($dll), stringify!($sym), $ret as isize);
            $ret as isize
        }
    };
}

// Tier 2 fallback stubs covering ModernWPF 1.4.6, ModernWpfUI 0.9.6, and SampleMusic.
win32_stub!(kernel32, GetCurrentPackageFullName, 15700); // APPMODEL_ERROR_NO_PACKAGE
win32_stub!(kernel32, GetModuleFileName, 0);
win32_stub!(kernel32, GetModuleFileNameW, 0);
win32_stub!(kernel32, SetProcessWorkingSetSize, 1);

win32_stub!(shell32, ExtractIconEx, 0);
win32_stub!(shell32, ExtractIconExW, 0);
win32_stub!(shell32, SHAppBarMessage, 0);

win32_stub!(user32, ClientToScreen, 1);
win32_stub!(user32, DestroyIcon, 1);
win32_stub!(user32, FindWindow, 0);
win32_stub!(user32, FindWindowW, 0);
win32_stub!(user32, GetActiveWindow, 0);
win32_stub!(user32, GetWindowPlacement, 0);
win32_stub!(user32, ReleaseCapture, 1);
win32_stub!(user32, ScreenToClient, 1);
