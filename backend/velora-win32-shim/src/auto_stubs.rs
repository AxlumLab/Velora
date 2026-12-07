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

// Tier 2 fallback stubs populated and verified via PEReader audit in Task 2.3.
win32_stub!(user32, GetActiveWindow, 0);
win32_stub!(user32, ReleaseCapture, 1);
