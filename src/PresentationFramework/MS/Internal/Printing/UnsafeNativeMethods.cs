// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using MS.Win32;

namespace MS.Internal.Printing;

internal static class UnsafeNativeMethods
{
#if WPF_XPLAT
    internal static int PrintDlgEx(IntPtr pdex)
    {
        VeloraWin32Trace.LogUnimplemented("comdlg32!PrintDlgEx");
        return default;
    }
#else
    [DllImport("comdlg32.dll", CharSet = CharSet.Auto)]
    internal
    static
    extern
    Int32
    PrintDlgEx(
        IntPtr pdex
        );
#endif

#if WPF_XPLAT
    internal static IntPtr GlobalFree(IntPtr hMem)
    {
        VeloraWin32Trace.LogUnimplemented("kernel32!GlobalFree");
        return default;
    }
#else
    [DllImport("kernel32.dll")]
    internal
    static
    extern
    IntPtr
    GlobalFree(
        IntPtr hMem
        );
#endif

#if WPF_XPLAT
    internal static IntPtr GlobalLock(IntPtr hMem)
    {
        VeloraWin32Trace.LogUnimplemented("kernel32!GlobalLock");
        return default;
    }
#else
    [DllImport("kernel32.dll")]
    internal
    static
    extern
    IntPtr
    GlobalLock(
        IntPtr hMem
        );
#endif

#if WPF_XPLAT
    internal static bool GlobalUnlock(IntPtr hMem)
    {
        VeloraWin32Trace.LogUnimplemented("kernel32!GlobalUnlock");
        return default;
    }
#else
    [DllImport("kernel32.dll")]
    internal
    static
    extern
    bool
    GlobalUnlock(
        IntPtr hMem
        );
#endif
}