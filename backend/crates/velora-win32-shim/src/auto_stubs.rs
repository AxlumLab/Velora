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
    ($dll:literal, $sym:ident, $ret:expr) => {
        #[unsafe(no_mangle)]
        pub extern "C" fn $sym() -> isize {
            $crate::warn_stub_once($dll, stringify!($sym), $ret as isize);
            $ret as isize
        }
    };
}

// Tier 2 fallback stubs covering ModernWPF 1.4.6, ModernWpfUI 0.9.6, and SampleMusic.
win32_stub!(kernel32, GetCurrentPackageFullName, 15700); // APPMODEL_ERROR_NO_PACKAGE
win32_stub!(kernel32, GetModuleFileName, 0);
win32_stub!(kernel32, GetModuleFileNameW, 0);
win32_stub!(kernel32, SetProcessWorkingSetSize, 1);
win32_stub!(kernel32, LoadLibraryExW, 0);
win32_stub!(kernel32, FreeLibrary, 1);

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

// CsWinRT / COM / WinRT activation probes inside ModernWpf 0.9.6 (net5.0-windows7.0)
// Returning E_NOTIMPL (-2147467263) on factory/interface probes lets CsWinRT fall back cleanly without dereferencing null out pointers.
win32_stub!("api-ms-win-core-com-l1-1-0", CoCreateFreeThreadedMarshaler, -2147467263_isize);
win32_stub!("api-ms-win-core-com-l1-1-0", CoCreateInstance, -2147467263_isize);
win32_stub!("api-ms-win-core-com-l1-1-0", CoDecrementMTAUsage, 0);
win32_stub!("api-ms-win-core-com-l1-1-0", CoGetContextToken, -2147467263_isize);
win32_stub!("api-ms-win-core-com-l1-1-0", CoGetObjectContext, -2147467263_isize);
win32_stub!("api-ms-win-core-com-l1-1-0", CoIncrementMTAUsage, 0);
win32_stub!("api-ms-win-core-com-l1-1-1", RoGetAgileReference, -2147467263_isize);
win32_stub!("api-ms-win-core-winrt-l1-1-0", RoGetActivationFactory, -2147467263_isize);
win32_stub!("api-ms-win-core-winrt-string-l1-1-0", WindowsCreateString, -2147467263_isize);
win32_stub!("api-ms-win-core-winrt-string-l1-1-0", WindowsCreateStringReference, -2147467263_isize);
win32_stub!("api-ms-win-core-winrt-string-l1-1-0", WindowsDeleteString, 0);
win32_stub!("api-ms-win-core-winrt-string-l1-1-0", WindowsDuplicateString, -2147467263_isize);
win32_stub!("api-ms-win-core-winrt-string-l1-1-0", WindowsGetStringRawBuffer, 0);
win32_stub!(oleaut32, SetErrorInfo, 0);

// Mono runtime probes embedded inside CsWinRT WinRT.Runtime
win32_stub!("mono-2.0-bdwgc", mono_domain_get, 0);
win32_stub!("mono-2.0-bdwgc", mono_thread_current, 0);
win32_stub!("mono-2.0-bdwgc", mono_thread_is_foreign, 0);
win32_stub!("mono-2.0-bdwgc", mono_thread_pop_appdomain_ref, 0);
win32_stub!("mono-2.0-bdwgc", mono_unity_thread_fast_attach, 0);
win32_stub!("mono-2.0-bdwgc", mono_unity_thread_fast_detach, 0);
