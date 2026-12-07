// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Runtime.InteropServices;
using MS.Utility;

namespace MS.Win32;

internal static partial class SafeNativeMethods
{
    public static int GetMessagePos()
    {
        return SafeNativeMethodsPrivate.GetMessagePos();
    }

    public static IntPtr GetKeyboardLayout(int dwLayout)
    {
        return SafeNativeMethodsPrivate.GetKeyboardLayout(dwLayout);
    }

    public static IntPtr ActivateKeyboardLayout(HandleRef hkl, int uFlags)
    {
        return SafeNativeMethodsPrivate.ActivateKeyboardLayout(hkl, uFlags);
    }

#if BASE_NATIVEMETHODS
    public static int GetKeyboardLayoutList(int size, [Out] [MarshalAs(UnmanagedType.LPArray)] IntPtr[] hkls)
    {
#if WPF_XPLAT
        VeloraWin32Trace.LogUnimplemented("user32!GetKeyboardLayoutList");
        return 0;
#else
        int result = NativeMethodsSetLastError.GetKeyboardLayoutList(size, hkls);
        if (result == 0)
        {
            int win32Err = Marshal.GetLastWin32Error();
            if (win32Err != 0)
            {
                throw new Win32Exception(win32Err);
            }
        }

        return result;
#endif
    }
#endif


    internal static void GetMonitorInfo(HandleRef hmonitor, [In] [Out] NativeMethods.MONITORINFOEX info)
    {
        if (!SafeNativeMethodsPrivate.IntGetMonitorInfo(hmonitor, info)) throw new Win32Exception();
    }


    public static IntPtr MonitorFromPoint(NativeMethods.POINT pt, int flags)
    {
        return SafeNativeMethodsPrivate.MonitorFromPoint(pt, flags);
    }


    public static IntPtr MonitorFromRect(ref NativeMethods.RECT rect, int flags)
    {
        return SafeNativeMethodsPrivate.MonitorFromRect(ref rect, flags);
    }


    public static IntPtr MonitorFromWindow(HandleRef handle, int flags)
    {
        return SafeNativeMethodsPrivate.MonitorFromWindow(handle, flags);
    }

#if BASE_NATIVEMETHODS

    public static NativeMethods.CursorHandle LoadCursor(HandleRef hInst, IntPtr iconId)
    {
#if WPF_XPLAT
        VeloraWin32Trace.LogUnimplemented("user32!LoadCursor");
        return NativeMethods.CursorHandle.GetInvalidCursor();
#else
        NativeMethods.CursorHandle cursorHandle = SafeNativeMethodsPrivate.LoadCursor(hInst, iconId);
        if (cursorHandle == null || cursorHandle.IsInvalid)
        {
            throw new Win32Exception();
        }

        return cursorHandle;
#endif
    }

#endif

    public static IntPtr GetCursor()
    {
        return SafeNativeMethodsPrivate.GetCursor();
    }

    public static int ShowCursor(bool show)
    {
        return SafeNativeMethodsPrivate.ShowCursor(show);
    }

    internal static bool AdjustWindowRectEx(ref NativeMethods.RECT lpRect, int dwStyle, bool bMenu, int dwExStyle)
    {
        var returnValue = SafeNativeMethodsPrivate.IntAdjustWindowRectEx(ref lpRect, dwStyle, bMenu, dwExStyle);
        if (!returnValue) throw new Win32Exception();
        return returnValue;
    }


    internal static void GetClientRect(HandleRef hWnd, [In] [Out] ref NativeMethods.RECT rect)
    {
        if (!SafeNativeMethodsPrivate.IntGetClientRect(hWnd, ref rect)) throw new Win32Exception();
    }

    internal static NativeMethods.RECT GetClientRect(HandleRef hWnd)
    {
        var clientRect = default(NativeMethods.RECT);
        GetClientRect(hWnd, ref clientRect);
        return clientRect;
    }

    internal static void GetWindowRect(HandleRef hWnd, [In] [Out] ref NativeMethods.RECT rect)
    {
        if (!SafeNativeMethodsPrivate.IntGetWindowRect(hWnd, ref rect)) throw new Win32Exception();
    }

    public static int GetDoubleClickTime()
    {
        return SafeNativeMethodsPrivate.GetDoubleClickTime();
    }

    public static bool IsWindowEnabled(HandleRef hWnd)
    {
        return SafeNativeMethodsPrivate.IsWindowEnabled(hWnd);
    }

    public static bool IsWindowVisible(HandleRef hWnd)
    {
        return SafeNativeMethodsPrivate.IsWindowVisible(hWnd);
    }

    internal static bool ReleaseCapture()
    {
        var returnValue = SafeNativeMethodsPrivate.IntReleaseCapture();

        if (!returnValue) throw new Win32Exception();
        return returnValue;
    }

    public static bool KillTimer(HandleRef hwnd, int idEvent)
    {
        return SafeNativeMethodsPrivate.KillTimer(hwnd, idEvent);
    }


#if FRAMEWORK_NATIVEMETHODS || CORE_NATIVEMETHODS || BASE_NATIVEMETHODS
    public static int GetTickCount()
    {
        return SafeNativeMethodsPrivate.GetTickCount();
    }
#endif

#if BASE_NATIVEMETHODS
    public static int MessageBeep(int uType)
    {
        return SafeNativeMethodsPrivate.MessageBeep(uType);
    }
#endif

    public static bool IsWindowUnicode(HandleRef hWnd)
    {
        return SafeNativeMethodsPrivate.IsWindowUnicode(hWnd);
    }


#if BASE_NATIVEMETHODS
    public static IntPtr SetCursor(SafeHandle hcursor)
    {
        return SafeNativeMethodsPrivate.SetCursor(hcursor);
    }
#endif

    // not used by compiler - don't include.

    public static void ScreenToClient(HandleRef hWnd, ref NativeMethods.POINT pt)
    {
        if (SafeNativeMethodsPrivate.IntScreenToClient(hWnd, ref pt) == 0) throw new Win32Exception();
    }

    public static int GetCurrentThreadId()
    {
        return SafeNativeMethodsPrivate.GetCurrentThreadId();
    }

    public static int? GetCurrentSessionId()
    {
        int? result = null;

        if (SafeNativeMethodsPrivate.ProcessIdToSessionId(
                Environment.ProcessId, out var sessionId))
            result = sessionId;

        return result;
    }

    public static IntPtr GetCapture()
    {
        return SafeNativeMethodsPrivate.GetCapture();
    }

    public static bool IsCurrentSessionConnectStateWTSActive(int? SessionId = null, bool defaultResult = true)
    {
        var buffer = IntPtr.Zero;

        var sessionId = SessionId ?? NativeMethods.WTS_CURRENT_SESSION;
        var currentSessionConnectState = defaultResult;

        try
        {
            if (SafeNativeMethodsPrivate.WTSQuerySessionInformation(
                    NativeMethods.WTS_CURRENT_SERVER_HANDLE,
                    sessionId,
                    NativeMethods.WTS_INFO_CLASS.WTSConnectState,
                    out buffer, out var bytesReturned) && bytesReturned >= sizeof(int))
            {
                var data = Marshal.ReadInt32(buffer);
                var connectState = (NativeMethods.WTS_CONNECTSTATE_CLASS)data;
                if (Enum.IsDefined(connectState))
                    currentSessionConnectState = connectState == NativeMethods.WTS_CONNECTSTATE_CLASS.WTSActive;
            }
        }
        finally
        {
            try
            {
                if (buffer != IntPtr.Zero) SafeNativeMethodsPrivate.WTSFreeMemory(buffer);
            }
            catch (Exception e) when (e is Win32Exception or SEHException)
            {
                // We will do nothing and return defaultResult
                //
                // Note that we don't want to catch and ignore SystemException types
                // like AV, OOM etc. 
            }
        }

        return currentSessionConnectState;
    }

    internal static NativeMethods.PROCESS_DPI_AWARENESS GetProcessDpiAwareness(HandleRef hProcess)
    {
        var ptrProcessDpiAwareness = IntPtr.Zero;
        var hr = (int)SafeNativeMethodsPrivate.GetProcessDpiAwareness(hProcess, out ptrProcessDpiAwareness);

        if (hr != NativeMethods.S_OK) Marshal.ThrowExceptionForHR(hr);

        return (NativeMethods.PROCESS_DPI_AWARENESS)NativeMethods.IntPtrToInt32(ptrProcessDpiAwareness);
    }

#if !DRT && !UIAUTOMATIONTYPES

    internal static DpiAwarenessContextHandle GetWindowDpiAwarenessContext(IntPtr hwnd)
    {
        return SafeNativeMethodsPrivate.GetWindowDpiAwarenessContext(hwnd);
    }

#endif

    internal static bool AreDpiAwarenessContextsEqual(IntPtr dpiContextA, IntPtr dpiContextB)
    {
        return SafeNativeMethodsPrivate.AreDpiAwarenessContextsEqual(dpiContextA, dpiContextB);
    }

    internal static uint GetDpiForWindow(HandleRef hwnd)
    {
        return SafeNativeMethodsPrivate.GetDpiForWindow(hwnd);
    }


    internal static uint GetDpiForSystem()
    {
        return SafeNativeMethodsPrivate.GetDpiForSystem();
    }

    internal static NativeMethods.DPI_HOSTING_BEHAVIOR GetThreadDpiHostingBehavior()
    {
        return SafeNativeMethodsPrivate.GetThreadDpiHostingBehavior();
    }

    private partial class SafeNativeMethodsPrivate
    {
#if WPF_XPLAT
        public static bool ProcessIdToSessionId(int dwProcessId, out int pSessionId)
        {
            pSessionId = 0;
            return false;
        }

        public static int GetCurrentThreadId()
        {
            return Environment.CurrentManagedThreadId;
        }

        public static IntPtr GetCapture()
        {
            VeloraWin32Trace.LogUnimplemented("user32!GetCapture");
            return IntPtr.Zero;
        }

        public static bool IsWindowVisible(HandleRef hWnd)
        {
            VeloraWin32Trace.LogUnimplemented("user32!IsWindowVisible");
            return false;
        }

        public static int GetMessagePos()
        {
            VeloraWin32Trace.LogUnimplemented("user32!GetMessagePos");
            return 0;
        }

        public static bool IntReleaseCapture()
        {
            VeloraWin32Trace.LogUnimplemented("user32!ReleaseCapture");
            return true;
        }

        public static bool IntGetWindowRect(HandleRef hWnd, ref NativeMethods.RECT rect)
        {
            VeloraWin32Trace.LogUnimplemented("user32!GetWindowRect");
            return true;
        }

        public static bool IntGetClientRect(HandleRef hWnd, ref NativeMethods.RECT rect)
        {
            VeloraWin32Trace.LogUnimplemented("user32!GetClientRect");
            return true;
        }

        public static bool IntAdjustWindowRectEx(ref NativeMethods.RECT lpRect, int dwStyle, bool bMenu, int dwExStyle)
        {
            VeloraWin32Trace.LogUnimplemented("user32!AdjustWindowRectEx");
            return true;
        }

        public static IntPtr MonitorFromRect(ref NativeMethods.RECT rect, int flags)
        {
            VeloraWin32Trace.LogUnimplemented("user32!MonitorFromRect");
            return IntPtr.Zero;
        }

        public static IntPtr MonitorFromPoint(NativeMethods.POINT pt, int flags)
        {
            VeloraWin32Trace.LogUnimplemented("user32!MonitorFromPoint");
            return IntPtr.Zero;
        }

        public static IntPtr ActivateKeyboardLayout(HandleRef hkl, int uFlags)
        {
            VeloraWin32Trace.LogUnimplemented("user32!ActivateKeyboardLayout");
            return IntPtr.Zero;
        }

        public static IntPtr GetKeyboardLayout(int dwLayout)
        {
            VeloraWin32Trace.LogUnimplemented("user32!GetKeyboardLayout");
            return IntPtr.Zero;
        }

        public static IntPtr SetTimer(HandleRef hWnd, int nIDEvent, int uElapse, NativeMethods.TimerProc lpTimerFunc)
        {
            VeloraWin32Trace.LogUnimplemented("user32!SetTimer");
            return new IntPtr(1);
        }

        public static IntPtr TrySetTimer(HandleRef hWnd, int nIDEvent, int uElapse, NativeMethods.TimerProc lpTimerFunc)
        {
            VeloraWin32Trace.LogUnimplemented("user32!TrySetTimer");
            return IntPtr.Zero;
        }

        public static bool KillTimer(HandleRef hwnd, int idEvent)
        {
            VeloraWin32Trace.LogUnimplemented("user32!KillTimer");
            return true;
        }

        public static bool IsWindowUnicode(HandleRef hWnd)
        {
            return true;
        }

        public static int GetDoubleClickTime()
        {
            return 500;
        }

        public static bool IsWindowEnabled(HandleRef hWnd)
        {
            VeloraWin32Trace.LogUnimplemented("user32!IsWindowEnabled");
            return true;
        }

        public static IntPtr GetCursor()
        {
            VeloraWin32Trace.LogUnimplemented("user32!GetCursor");
            return IntPtr.Zero;
        }

        public static int ShowCursor(bool show)
        {
            VeloraWin32Trace.LogUnimplemented("user32!ShowCursor");
            return show ? 0 : -1;
        }

        public static bool IntGetMonitorInfo(HandleRef hmonitor, NativeMethods.MONITORINFOEX info)
        {
            VeloraWin32Trace.LogUnimplemented("user32!GetMonitorInfo");
            return true;
        }

        public static IntPtr MonitorFromWindow(HandleRef handle, int flags)
        {
            VeloraWin32Trace.LogUnimplemented("user32!MonitorFromWindow");
            return IntPtr.Zero;
        }

#if BASE_NATIVEMETHODS
        internal static int MapVirtualKey(int nVirtKey, int nMapType)
        {
            VeloraWin32Trace.LogUnimplemented("user32!MapVirtualKey");
            return 0;
        }

        public static IntPtr SetCapture(HandleRef hwnd)
        {
            VeloraWin32Trace.LogUnimplemented("user32!SetCapture");
            return IntPtr.Zero;
        }

        public static IntPtr SetCursor(SafeHandle hcursor)
        {
            VeloraWin32Trace.LogUnimplemented("user32!SetCursor");
            return IntPtr.Zero;
        }

        public static bool TrackMouseEvent(NativeMethods.TRACKMOUSEEVENT tme)
        {
            VeloraWin32Trace.LogUnimplemented("user32!TrackMouseEvent");
            return true;
        }

        public static NativeMethods.CursorHandle LoadCursor(HandleRef hInst, IntPtr iconId)
        {
            VeloraWin32Trace.LogUnimplemented("user32!LoadCursor");
            return NativeMethods.CursorHandle.GetInvalidCursor();
        }
#endif

#if BASE_NATIVEMETHODS || CORE_NATIVEMETHODS || FRAMEWORK_NATIVEMETHODS
        public static int GetTickCount()
        {
            return Environment.TickCount;
        }
#endif

        public static int IntScreenToClient(HandleRef hWnd, ref NativeMethods.POINT pt)
        {
            VeloraWin32Trace.LogUnimplemented("user32!ScreenToClient");
            return 1;
        }

#if BASE_NATIVEMETHODS
        public static int MessageBeep(int uType)
        {
            VeloraWin32Trace.LogUnimplemented("user32!MessageBeep");
            return 0;
        }
#endif

        public static bool WTSQuerySessionInformation(
            IntPtr hServer,
            int SessionId,
            NativeMethods.WTS_INFO_CLASS WTSInfoClass,
            out IntPtr ppBuffer,
            out int BytesReturned)
        {
            VeloraWin32Trace.LogUnimplemented("wtsapi32!WTSQuerySessionInformation");
            ppBuffer = IntPtr.Zero;
            BytesReturned = 0;
            return false;
        }

        public static bool WTSFreeMemory(IntPtr pMemory)
        {
            return true;
        }

        internal static uint GetProcessDpiAwareness(HandleRef hProcess, out IntPtr awareness)
        {
            VeloraWin32Trace.LogUnimplemented("shcore!GetProcessDpiAwareness");
            awareness = new IntPtr(2);
            return 0;
        }

#if !DRT && !UIAUTOMATIONTYPES
        internal static DpiAwarenessContextHandle GetWindowDpiAwarenessContext(IntPtr hwnd)
        {
            VeloraWin32Trace.LogUnimplemented("user32!GetWindowDpiAwarenessContext");
            return new DpiAwarenessContextHandle();
        }
#endif

        internal static bool AreDpiAwarenessContextsEqual(IntPtr dpiContextA, IntPtr dpiContextB)
        {
            return dpiContextA == dpiContextB;
        }

        internal static uint GetDpiForWindow(HandleRef hwnd)
        {
            VeloraWin32Trace.LogUnimplemented("user32!GetDpiForWindow");
            return 96;
        }

        internal static uint GetDpiForSystem()
        {
            VeloraWin32Trace.LogUnimplemented("user32!GetDpiForSystem");
            return 96;
        }

        internal static NativeMethods.DPI_HOSTING_BEHAVIOR GetThreadDpiHostingBehavior()
        {
            return NativeMethods.DPI_HOSTING_BEHAVIOR.DPI_HOSTING_BEHAVIOR_DEFAULT;
        }
#else
        [DllImport(ExternDll.Kernel32, ExactSpelling = true, CharSet = CharSet.Auto)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool ProcessIdToSessionId([In] int dwProcessId, [Out] out int pSessionId);

        [DllImport(ExternDll.Kernel32, ExactSpelling = true, CharSet = CharSet.Auto)]
        public static extern int GetCurrentThreadId();

        [DllImport(ExternDll.User32, ExactSpelling = true, CharSet = CharSet.Auto)]
        public static extern IntPtr GetCapture();

        [DllImport(ExternDll.User32, ExactSpelling = true, CharSet = CharSet.Auto)]
        public static extern bool IsWindowVisible(HandleRef hWnd);

        [DllImport(ExternDll.User32, ExactSpelling = true, CharSet = CharSet.Auto)]
        public static extern int GetMessagePos();

        [DllImport(ExternDll.User32, EntryPoint = "ReleaseCapture", ExactSpelling = true, CharSet =
 CharSet.Auto, SetLastError = true)]
        public static extern bool IntReleaseCapture();

        [DllImport(ExternDll.User32, EntryPoint = "GetWindowRect", ExactSpelling = true, CharSet =
 CharSet.Auto, SetLastError = true)]
        public static extern bool IntGetWindowRect(HandleRef hWnd, [In, Out] ref NativeMethods.RECT rect);

        [DllImport(ExternDll.User32, EntryPoint = "GetClientRect", ExactSpelling = true, CharSet =
 CharSet.Auto, SetLastError = true)]
        public static extern bool IntGetClientRect(HandleRef hWnd, [In, Out] ref NativeMethods.RECT rect);

        [DllImport(ExternDll.User32, EntryPoint = "AdjustWindowRectEx", ExactSpelling = true, CharSet =
 CharSet.Auto, SetLastError = true)]
        public static extern bool IntAdjustWindowRectEx(ref NativeMethods.RECT lpRect, int dwStyle, bool bMenu, int dwExStyle);

        [DllImport(ExternDll.User32, ExactSpelling = true)]
        public static extern IntPtr MonitorFromRect(ref NativeMethods.RECT rect, int flags);

        [DllImport(ExternDll.User32, ExactSpelling = true)]
        public static extern IntPtr MonitorFromPoint(NativeMethods.POINT pt, int flags);

        [DllImport(ExternDll.User32, ExactSpelling = true, CharSet = CharSet.Auto)]
        public static extern IntPtr ActivateKeyboardLayout(HandleRef hkl, int uFlags);

        [DllImport(ExternDll.User32, ExactSpelling = true, CharSet = CharSet.Auto)]
        public static extern IntPtr GetKeyboardLayout(int dwLayout);

        [DllImport(ExternDll.User32, SetLastError = true, ExactSpelling = true, CharSet = CharSet.Auto)]
        public static extern IntPtr SetTimer(HandleRef hWnd, int nIDEvent, int uElapse, NativeMethods.TimerProc lpTimerFunc);

        [DllImport(ExternDll.User32, EntryPoint = "SetTimer", CharSet = CharSet.Auto)]
        public static extern IntPtr TrySetTimer(HandleRef hWnd, int nIDEvent, int uElapse, NativeMethods.TimerProc lpTimerFunc);

        [DllImport(ExternDll.User32, ExactSpelling = true, CharSet = CharSet.Auto)]
        public static extern bool KillTimer(HandleRef hwnd, int idEvent);

        [DllImport(ExternDll.User32, ExactSpelling = true, CharSet = CharSet.Auto)]
        public static extern bool IsWindowUnicode(HandleRef hWnd);

        [DllImport(ExternDll.User32, ExactSpelling = true, CharSet = CharSet.Auto)]
        public static extern int GetDoubleClickTime();

        [DllImport(ExternDll.User32, ExactSpelling = true, CharSet = CharSet.Auto)]
        public static extern bool IsWindowEnabled(HandleRef hWnd);

        [DllImport(ExternDll.User32, ExactSpelling = true, CharSet = CharSet.Auto)]
        public static extern IntPtr GetCursor();

        [DllImport(ExternDll.User32, ExactSpelling = true, CharSet = CharSet.Auto)]
        public static extern int ShowCursor(bool show);

        [DllImport(ExternDll.User32, EntryPoint = "GetMonitorInfo", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern bool IntGetMonitorInfo(HandleRef hmonitor, [In, Out] NativeMethods.MONITORINFOEX info);

        [DllImport(ExternDll.User32, SetLastError = true, ExactSpelling = true)]
        public static extern IntPtr MonitorFromWindow(HandleRef handle, int flags);

#if BASE_NATIVEMETHODS
        [DllImport(ExternDll.User32, CharSet = CharSet.Auto)]
        internal static extern int MapVirtualKey(int nVirtKey, int nMapType);

        [DllImport(ExternDll.User32, ExactSpelling = true, CharSet = CharSet.Auto)]
        public static extern IntPtr SetCapture(HandleRef hwnd);

        [DllImport(ExternDll.User32, ExactSpelling = true, CharSet = CharSet.Auto)]
        public static extern IntPtr SetCursor(SafeHandle hcursor);

        [DllImport(ExternDll.User32, ExactSpelling = true, SetLastError = true)]
        public static extern bool TrackMouseEvent(NativeMethods.TRACKMOUSEEVENT tme);

        [DllImport(ExternDll.User32, CharSet = CharSet.Auto, SetLastError = true)]
        public static extern NativeMethods.CursorHandle LoadCursor(HandleRef hInst, IntPtr iconId);
#endif

#if BASE_NATIVEMETHODS || CORE_NATIVEMETHODS || FRAMEWORK_NATIVEMETHODS
        [DllImport(ExternDll.Kernel32, ExactSpelling = true, CharSet = CharSet.Auto)]
        public static extern int GetTickCount();
#endif

        [DllImport(ExternDll.User32, EntryPoint = "ScreenToClient", SetLastError = true, ExactSpelling = true, CharSet =
 CharSet.Auto)]
        public static extern int IntScreenToClient(HandleRef hWnd, ref NativeMethods.POINT pt);

#if BASE_NATIVEMETHODS
        [DllImport(ExternDll.User32)]
        public static extern int MessageBeep(int uType);
#endif
        [DllImport(ExternDll.WtsApi32, SetLastError = true, EntryPoint = "WTSQuerySessionInformation", CharSet =
 CharSet.Auto)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool WTSQuerySessionInformation(
            [In] IntPtr hServer,
            [In] int SessionId,
            [In] NativeMethods.WTS_INFO_CLASS WTSInfoClass,
            [Out] out IntPtr ppBuffer, [Out] out int BytesReturned);

        [DllImport(ExternDll.WtsApi32, EntryPoint = "WTSFreeMemory", CharSet = CharSet.Auto)]
        public static extern bool WTSFreeMemory([In] IntPtr pMemory);

        [DllImport(ExternDll.Shcore, CallingConvention = CallingConvention.Winapi)]
        internal static extern uint GetProcessDpiAwareness([In] HandleRef hProcess, out IntPtr awareness);

#if !DRT && !UIAUTOMATIONTYPES

        [DllImport(ExternDll.User32, CallingConvention = CallingConvention.Winapi)]
        internal static extern DpiAwarenessContextHandle GetWindowDpiAwarenessContext([In] IntPtr hwnd);

#endif
        [DllImport(ExternDll.User32, CallingConvention = CallingConvention.Winapi, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool AreDpiAwarenessContextsEqual([In] IntPtr dpiContextA, [In] IntPtr dpiContextB);

        [DllImport(ExternDll.User32, CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Winapi)]
        internal static extern uint GetDpiForWindow([In] HandleRef hwnd);

        [DllImport(ExternDll.User32, CallingConvention = CallingConvention.Winapi)]
        internal static extern uint GetDpiForSystem();

        [DllImport(ExternDll.User32, CallingConvention = CallingConvention.Winapi)]
        internal static extern NativeMethods.DPI_HOSTING_BEHAVIOR GetThreadDpiHostingBehavior();
#endif
    }


#if BASE_NATIVEMETHODS
    public static bool TrackMouseEvent(NativeMethods.TRACKMOUSEEVENT tme)
    {
        var retVal = SafeNativeMethodsPrivate.TrackMouseEvent(tme);
        var win32Err = Marshal.GetLastWin32Error(); // Dance around FxCop
        if (!retVal && win32Err != 0) throw new Win32Exception(win32Err);
        return retVal;
    }


    // Note: this overload has no return value.  If we need an overload that
    // returns the timer ID, then we'll need to add one.
    public static void SetTimer(HandleRef hWnd, int nIDEvent, int uElapse)
    {
        if (SafeNativeMethodsPrivate.SetTimer(hWnd, nIDEvent, uElapse, null) == IntPtr.Zero) throw new Win32Exception();
    }

    // Note: this returns true or false for success.  We still don't have an overload
    // that returns the timer ID.
    public static bool TrySetTimer(HandleRef hWnd, int nIDEvent, int uElapse)
    {
        if (SafeNativeMethodsPrivate.TrySetTimer(hWnd, nIDEvent, uElapse, null) == IntPtr.Zero) return false;

        return true;
    }
#endif
#if BASE_NATIVEMETHODS
    public static IntPtr SetCapture(HandleRef hwnd)
    {
        return SafeNativeMethodsPrivate.SetCapture(hwnd);
    }

    internal static int MapVirtualKey(int nVirtKey, int nMapType)
    {
        return SafeNativeMethodsPrivate.MapVirtualKey(nVirtKey, nMapType);
    }
#endif
}