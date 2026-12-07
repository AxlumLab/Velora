// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;
using MS.Internal;
using MS.Internal.Interop;

namespace MS.Win32;

internal partial class UnsafeNativeMethods
{
#if WPF_XPLAT
    internal static uint _GetTempFileName(string tmpPath, string prefix, uint uniqueIdOrZero, StringBuilder tmpFileName)
    {
        VeloraWin32Trace.LogUnimplemented("kernel32!_GetTempFileName");
        return default;
    }
#else
    [DllImport(ExternDll.Kernel32, CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "GetTempFileName")]
    internal static extern uint _GetTempFileName(string tmpPath, string prefix, uint uniqueIdOrZero, StringBuilder tmpFileName);
#endif

    internal static uint GetTempFileName(string tmpPath, string prefix, uint uniqueIdOrZero, StringBuilder tmpFileName)
    {
        var result = _GetTempFileName(tmpPath, prefix, uniqueIdOrZero, tmpFileName);
        if (result == 0) throw new Win32Exception();

        return result;
    }

#if WPF_XPLAT
    internal static int ExtractIconEx(string szExeFileName, int nIconIndex, out NativeMethods.IconHandle phiconLarge,
        out NativeMethods.IconHandle phiconSmall, int nIcons)
    {
        VeloraWin32Trace.LogUnimplemented("shell32!ExtractIconEx");
        phiconLarge = default;
        phiconSmall = default;
        return default;
    }
#else
    [DllImport(ExternDll.Shell32, CharSet = CharSet.Auto, BestFitMapping = false, ThrowOnUnmappableChar = true)]
    internal static extern int ExtractIconEx(
                                    string szExeFileName,
                                    int nIconIndex,
                                    out NativeMethods.IconHandle phiconLarge,
                                    out NativeMethods.IconHandle phiconSmall,
                                    int nIcons);
#endif

#if WPF_XPLAT
    public static bool CreateCaret(HandleRef hwnd, NativeMethods.BitmapHandle hbitmap, int width, int height)
    {
        VeloraWin32Trace.LogUnimplemented("user32!CreateCaret");
        return default;
    }
#else
    [DllImport(ExternDll.User32, SetLastError = true)]
    public static extern bool CreateCaret(HandleRef hwnd, NativeMethods.BitmapHandle hbitmap, int width, int height);
#endif

#if WPF_XPLAT
    public static bool ShowCaret(HandleRef hwnd)
    {
        VeloraWin32Trace.LogUnimplemented("user32!ShowCaret");
        return default;
    }
#else
    [DllImport(ExternDll.User32, SetLastError = true)]
    public static extern bool ShowCaret(HandleRef hwnd);
#endif

#if WPF_XPLAT
    public static bool HideCaret(HandleRef hwnd)
    {
        VeloraWin32Trace.LogUnimplemented("user32!HideCaret");
        return default;
    }
#else
    [DllImport(ExternDll.User32, SetLastError = true)]
    public static extern bool HideCaret(HandleRef hwnd);
#endif

#if WPF_XPLAT
    public static bool ShowWindowAsync(HandleRef hWnd, int nCmdShow)
    {
        VeloraWin32Trace.LogUnimplemented("user32!ShowWindowAsync");
        return default;
    }
#else
    [DllImport(ExternDll.User32, ExactSpelling = true, CharSet = CharSet.Auto)]
    public static extern bool ShowWindowAsync(HandleRef hWnd, int nCmdShow);
#endif

#if WPF_XPLAT
    internal static NativeMethods.CursorHandle LoadImageCursor(IntPtr hinst, string stName, int nType, int cxDesired,
        int cyDesired, int nFlags)
    {
        VeloraWin32Trace.LogUnimplemented("user32!LoadImageCursor");
        return default;
    }
#else
    [DllImport(ExternDll.User32, EntryPoint = "LoadImage", CharSet = CharSet.Auto, SetLastError = true, BestFitMapping =
 false, ThrowOnUnmappableChar = true)]
    internal static extern NativeMethods.CursorHandle LoadImageCursor(IntPtr hinst, string stName, int nType, int cxDesired, int cyDesired, int nFlags);
#endif

#if WPF_XPLAT
    internal static int CoInternetSetFeatureEnabled(int featureEntry, int dwFlags, bool fEnable)
    {
        VeloraWin32Trace.LogUnimplemented("urlmon!CoInternetSetFeatureEnabled");
        return default;
    }
#else
    [DllImport(ExternDll.Urlmon, ExactSpelling = true)]
    internal static extern int CoInternetSetFeatureEnabled(int featureEntry, int dwFlags, bool fEnable);
#endif

#if WPF_XPLAT
    internal static int CoInternetCreateSecurityManager(object pIServiceProvider, out object ppISecurityManager,
        int dwReserved)
    {
        VeloraWin32Trace.LogUnimplemented("urlmon!CoInternetCreateSecurityManager");
        ppISecurityManager = default;
        return default;
    }
#else
    [DllImport(ExternDll.Urlmon, ExactSpelling = true)]
    internal static extern int CoInternetCreateSecurityManager(
                                                                [MarshalAs(UnmanagedType.Interface)] object pIServiceProvider,
                                                                [MarshalAs(UnmanagedType.Interface)] out object ppISecurityManager,
                                                                int dwReserved);
#endif

    [ComImport]
    [ComVisible(false)]
    [Guid("79eac9ee-baf9-11ce-8c82-00aa004ba90b")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal unsafe interface IInternetSecurityManager
    {
        void SetSecuritySite(NativeMethods.IInternetSecurityMgrSite pSite);

        void GetSecuritySite( /* [out] */ void** ppSite);

        void MapUrlToZone(
            [In] [MarshalAs(UnmanagedType.BStr)] string pwszUrl,
            [Out] out int pdwZone,
            [In] int dwFlags);

        void GetSecurityId( /* [in] */ string pwszUrl,
            /* [size_is][out] */ byte* pbSecurityId,
            /* [out][in] */ int* pcbSecurityId,
            /* [in] */ int dwReserved);

        void ProcessUrlAction(
            /* [in] */ string pwszUrl,
            /* [in] */ int dwAction,
            /* [size_is][out] */ byte* pPolicy,
            /* [in] */ int cbPolicy,
            /* [in] */ byte* pContext,
            /* [in] */ int cbContext,
            /* [in] */ int dwFlags,
            /* [in] */ int dwReserved);

        void QueryCustomPolicy(
            /* [in] */ string pwszUrl,
            /* [in] */ /*REFGUID*/ void* guidKey,
            /* [size_is][size_is][out] */ byte** ppPolicy,
            /* [out] */ int* pcbPolicy,
            /* [in] */ byte* pContext,
            /* [in] */ int cbContext,
            /* [in] */ int dwReserved);

        void SetZoneMapping( /* [in] */ int dwZone, /* [in] */ string lpszPattern, /* [in] */ int dwFlags);

        void GetZoneMappings( /* [in] */ int dwZone, /* [out] */ /*IEnumString*/ void** ppenumString, /* [in] */
            int dwFlags);
    }

#if BASE_NATIVEMETHODS
#if WPF_XPLAT
    internal static SafeFileHandle CreateFile(string lpFileName, uint dwDesiredAccess, uint dwShareMode,
        NativeMethods.SECURITY_ATTRIBUTES lpSecurityAttributes, int dwCreationDisposition, int dwFlagsAndAttributes,
        IntPtr hTemplateFile)
    {
        VeloraWin32Trace.LogUnimplemented("kernel32!CreateFile");
        return default;
    }
#else
    [DllImport(ExternDll.Kernel32, SetLastError = true, CharSet = CharSet.Auto, BestFitMapping =
 false, ThrowOnUnmappableChar = true)]
    internal static extern unsafe SafeFileHandle CreateFile(
      string lpFileName,
      uint dwDesiredAccess,
      uint dwShareMode,
      [In] NativeMethods.SECURITY_ATTRIBUTES lpSecurityAttributes,
      int dwCreationDisposition,
      int dwFlagsAndAttributes,
      IntPtr hTemplateFile);
#endif
#endif


#if BASE_NATIVEMETHODS
#if WPF_XPLAT
    internal static IntPtr GetMessageExtraInfo()
    {
        VeloraWin32Trace.LogUnimplemented("user32!GetMessageExtraInfo");
        return default;
    }
#else
    [DllImport(ExternDll.User32, CharSet = CharSet.Auto)]
    internal static extern IntPtr GetMessageExtraInfo();
#endif

#if WPF_XPLAT
    internal static IntPtr SetMessageExtraInfo(IntPtr lParam)
    {
        VeloraWin32Trace.LogUnimplemented("user32!SetMessageExtraInfo");
        return default;
    }
#else
    [DllImport(ExternDll.User32, CharSet = CharSet.Auto)]
    internal static extern IntPtr SetMessageExtraInfo(IntPtr lParam);
#endif
#endif

#if BASE_NATIVEMETHODS
#if WPF_XPLAT
    private static int IntWaitForMultipleObjectsEx(int nCount, IntPtr[] pHandles, bool bWaitAll, int dwMilliseconds,
        bool bAlertable)
    {
        VeloraWin32Trace.LogUnimplemented("kernel32!IntWaitForMultipleObjectsEx");
        return default;
    }
#else
    [DllImport(ExternDll.Kernel32, EntryPoint = "WaitForMultipleObjectsEx", SetLastError = true, CharSet =
 CharSet.Auto)]
    private static extern int IntWaitForMultipleObjectsEx(int nCount, IntPtr[] pHandles, bool bWaitAll, int dwMilliseconds, bool bAlertable);
#endif

    public const int WAIT_FAILED = unchecked((int)0xFFFFFFFF);

    internal static int WaitForMultipleObjectsEx(int nCount, IntPtr[] pHandles, bool bWaitAll, int dwMilliseconds,
        bool bAlertable)
    {
        var result = IntWaitForMultipleObjectsEx(nCount, pHandles, bWaitAll, dwMilliseconds, bAlertable);
        if (result == WAIT_FAILED) throw new Win32Exception();

        return result;
    }

#if WPF_XPLAT
    private static int IntMsgWaitForMultipleObjectsEx(int nCount, IntPtr[] pHandles, int dwMilliseconds, int dwWakeMask,
        int dwFlags)
    {
        VeloraWin32Trace.LogUnimplemented("user32!IntMsgWaitForMultipleObjectsEx");
        return default;
    }
#else
    [DllImport(ExternDll.User32, EntryPoint = "MsgWaitForMultipleObjectsEx", SetLastError = true, ExactSpelling =
 true, CharSet = CharSet.Auto)]
    private static extern int IntMsgWaitForMultipleObjectsEx(int nCount, IntPtr[] pHandles, int dwMilliseconds, int dwWakeMask, int dwFlags);
#endif

    internal static int MsgWaitForMultipleObjectsEx(int nCount, IntPtr[] pHandles, int dwMilliseconds, int dwWakeMask,
        int dwFlags)
    {
        var result = IntMsgWaitForMultipleObjectsEx(nCount, pHandles, dwMilliseconds, dwWakeMask, dwFlags);
        if (result == -1) throw new Win32Exception();

        return result;
    }
#endif

#if WPF_XPLAT
    internal static ushort IntRegisterClassEx(NativeMethods.WNDCLASSEX_D wc_d)
    {
        VeloraWin32Trace.LogUnimplemented("user32!IntRegisterClassEx");
        return default;
    }
#else
    [DllImport(ExternDll.User32, EntryPoint = "RegisterClassEx", CharSet = CharSet.Unicode, SetLastError =
 true, BestFitMapping = false)]
    internal static extern ushort IntRegisterClassEx(NativeMethods.WNDCLASSEX_D wc_d);
#endif

    internal static ushort RegisterClassEx(NativeMethods.WNDCLASSEX_D wc_d)
    {
        var result = IntRegisterClassEx(wc_d);
        if (result == 0) throw new Win32Exception();

        return result;
    }

#if WPF_XPLAT
    internal static int IntUnregisterClass(IntPtr atomString, IntPtr hInstance)
    {
        VeloraWin32Trace.LogUnimplemented("user32!IntUnregisterClass");
        return default;
    }
#else
    [DllImport(ExternDll.User32, EntryPoint = "UnregisterClass", CharSet = CharSet.Auto, SetLastError =
 true, BestFitMapping = false)]
    internal static extern int IntUnregisterClass(IntPtr atomString /*lpClassName*/ , IntPtr hInstance);
#endif

    internal static void UnregisterClass(IntPtr atomString /*lpClassName*/, IntPtr hInstance)
    {
        var result = IntUnregisterClass(atomString, hInstance);
        if (result == 0) throw new Win32Exception();
    }

#if !DRT

#if WPF_XPLAT
    private static bool IntChangeWindowMessageFilter(WindowMessage message, MSGFLT dwFlag)
    {
        VeloraWin32Trace.LogUnimplemented("user32!IntChangeWindowMessageFilter");
        return default;
    }
#else
    [DllImport("user32.dll", EntryPoint = "ChangeWindowMessageFilter", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IntChangeWindowMessageFilter(WindowMessage message, MSGFLT dwFlag);
#endif

#if WPF_XPLAT
    private static bool IntChangeWindowMessageFilterEx(IntPtr hwnd, WindowMessage message, MSGFLT action,
        ref CHANGEFILTERSTRUCT pChangeFilterStruct)
    {
        VeloraWin32Trace.LogUnimplemented("user32!IntChangeWindowMessageFilterEx");
        return default;
    }
#else
    [DllImport("user32.dll", EntryPoint = "ChangeWindowMessageFilterEx", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IntChangeWindowMessageFilterEx(IntPtr hwnd, WindowMessage message, MSGFLT action, [In, Out, Optional] ref CHANGEFILTERSTRUCT pChangeFilterStruct);
#endif

    // Note that processes at or below SECURITY_MANDATORY_LOW_RID are not allowed to change the message filter.
    // If those processes call this function, it will fail and generate the extended error code, ERROR_ACCESS_DENIED.
    internal static HRESULT ChangeWindowMessageFilterEx(IntPtr hwnd, WindowMessage message, MSGFLT action,
        out MSGFLTINFO extStatus)
    {
        extStatus = MSGFLTINFO.NONE;

        // This API were added for Vista.  The Ex version was added for Windows 7.
        // If we're not on either, then this message filter isolation doesn't exist.
        if (!Utilities.IsOSVistaOrNewer) return HRESULT.S_FALSE;

        // If we're on Vista rather than Win7 then we can't use the Ex version of this function.
        // The Ex version is preferred if possible because this results in process-wide modifications of the filter
        // and is deprecated as of Win7.
        if (!Utilities.IsOSWindows7OrNewer)
        {
            // Note that the Win7 MSGFLT_ALLOW/DISALLOW enum values map to the Vista MSGFLT_ADD/REMOVE
            if (!IntChangeWindowMessageFilter(message, action)) return (HRESULT)Win32Error.GetLastError();
            return HRESULT.S_OK;
        }

        var filterstruct = new CHANGEFILTERSTRUCT { cbSize = (uint)Marshal.SizeOf(typeof(CHANGEFILTERSTRUCT)) };
        if (!IntChangeWindowMessageFilterEx(hwnd, message, action, ref filterstruct))
            return (HRESULT)Win32Error.GetLastError();

        extStatus = filterstruct.ExtStatus;
        return HRESULT.S_OK;
    }

#if WPF_XPLAT
    private static HRESULT ObtainUserAgentString(int dwOption, StringBuilder userAgent, ref int length)
    {
        VeloraWin32Trace.LogUnimplemented("urlmon!ObtainUserAgentString");
        return default;
    }
#else
    [DllImport(ExternDll.Urlmon, ExactSpelling = true, CharSet = CharSet.Ansi, BestFitMapping =
 false, ThrowOnUnmappableChar = true)]
    private static extern HRESULT ObtainUserAgentString(int dwOption, StringBuilder userAgent, ref int length);
#endif

    internal static string ObtainUserAgentString()
    {
        var length = NativeMethods.MAX_PATH;
        StringBuilder userAgentBuffer = new(length);
        var hr = ObtainUserAgentString(0 /*reserved. must be 0*/, userAgentBuffer, ref length);

        // Installing .NET 4.0 adds two parts to the user agent string, i.e.
        // .NET4.0C and .NET4.0E, potentially causing the user agent string to overflow its
        // documented maximum length of MAX_PATH. Turns out ObtainUserAgentString can return
        // a longer string if asked to do so. Therefore we grow the string dynamically when
        // needed, accommodating for this failure condition.
        if (hr == HRESULT.E_OUTOFMEMORY)
        {
            userAgentBuffer = new StringBuilder(length);
            hr = ObtainUserAgentString(0 /*reserved. must be 0*/, userAgentBuffer, ref length);
        }

        hr.ThrowIfFailed();

        return userAgentBuffer.ToString();
    }

    // note that this method exists in UnsafeNativeMethodsCLR.cs but with a different signature
    // using a HandleRef for the hWnd instead of an IntPtr, and not using an IntPtr for lParam
#if WPF_XPLAT
    internal static IntPtr SendMessage(IntPtr hWnd, WindowMessage msg, IntPtr wParam, IntPtr lParam)
    {
        VeloraWin32Trace.LogUnimplemented("user32!SendMessage");
        return default;
    }
#else
    [DllImport(ExternDll.User32, CharSet = CharSet.Auto)]
    internal static extern IntPtr SendMessage(IntPtr hWnd, WindowMessage msg, IntPtr wParam, IntPtr lParam);
#endif

    // note that this method exists in UnsafeNativeMethodsCLR.cs but with a different signature
    // using a HandleRef for the hWnd instead of an IntPtr, and not using an IntPtr for lParam
#if WPF_XPLAT
    internal static IntPtr UnsafeSendMessage(IntPtr hWnd, WindowMessage msg, IntPtr wParam, IntPtr lParam)
    {
        VeloraWin32Trace.LogUnimplemented("user32!UnsafeSendMessage");
        return default;
    }
#else
    [DllImport(ExternDll.User32, EntryPoint = "SendMessage", CharSet = CharSet.Auto)]
    internal static extern IntPtr UnsafeSendMessage(IntPtr hWnd, WindowMessage msg, IntPtr wParam, IntPtr lParam);
#endif

#if WPF_XPLAT
    internal static unsafe IntPtr RegisterPowerSettingNotification(IntPtr hRecipient, Guid* pGuid, int Flags)
    {
        VeloraWin32Trace.LogUnimplemented("user32!RegisterPowerSettingNotification");
        return default;
    }
#else
    [DllImport(ExternDll.User32, EntryPoint = "RegisterPowerSettingNotification")]
    internal static extern unsafe IntPtr RegisterPowerSettingNotification(IntPtr hRecipient, Guid* pGuid, int Flags);
#endif

#if WPF_XPLAT
    internal static IntPtr UnregisterPowerSettingNotification(IntPtr hPowerNotify)
    {
        VeloraWin32Trace.LogUnimplemented("user32!UnregisterPowerSettingNotification");
        return default;
    }
#else
    [DllImport(ExternDll.User32, EntryPoint = "UnregisterPowerSettingNotification")]
    internal static extern unsafe IntPtr UnregisterPowerSettingNotification(IntPtr hPowerNotify);
#endif

    // private  DllImport - that takes an IconHandle.
#if WPF_XPLAT
    internal static IntPtr SendMessage(HandleRef hWnd, WindowMessage msg, IntPtr wParam,
        NativeMethods.IconHandle iconHandle)
    {
        VeloraWin32Trace.LogUnimplemented("user32!SendMessage");
        return default;
    }
#else
    [DllImport(ExternDll.User32, CharSet = CharSet.Auto, SetLastError = true)]
    internal static extern IntPtr SendMessage(HandleRef hWnd, WindowMessage msg, IntPtr wParam, NativeMethods.IconHandle iconHandle);
#endif
#endif

#if BASE_NATIVEMETHODS || CORE_NATIVEMETHODS || FRAMEWORK_NATIVEMETHODS
#if WPF_XPLAT
    public static bool GetLayeredWindowAttributes(HandleRef hwnd, IntPtr pcrKey, IntPtr pbAlpha, IntPtr pdwFlags)
    {
        VeloraWin32Trace.LogUnimplemented("user32!GetLayeredWindowAttributes");
        return default;
    }
#else
    [DllImport("user32.dll")]
    public static extern bool GetLayeredWindowAttributes(
            HandleRef hwnd, IntPtr pcrKey, IntPtr pbAlpha, IntPtr pdwFlags);
#endif

    internal sealed class SafeFileMappingHandle : SafeHandleZeroOrMinusOneIsInvalid
    {
        internal SafeFileMappingHandle(IntPtr handle) : base(false)
        {
            SetHandle(handle);
        }

        internal SafeFileMappingHandle() : base(true)
        {
        }

        public override bool IsInvalid => handle == IntPtr.Zero;

        protected override bool ReleaseHandle()
        {
            return CloseHandleNoThrow(new HandleRef(null, handle));
        }
    }

    internal sealed class SafeViewOfFileHandle : SafeHandleZeroOrMinusOneIsInvalid
    {
        internal SafeViewOfFileHandle() : base(true)
        {
        }

        internal unsafe void* Memory
        {
            get
            {
                Debug.Assert(handle != IntPtr.Zero);
                return (void*)handle;
            }
        }

        protected override bool ReleaseHandle()
        {
            return UnmapViewOfFileNoThrow(new HandleRef(null, handle));
        }
    }

#if WPF_XPLAT
    internal static SafeFileMappingHandle CreateFileMapping(SafeFileHandle hFile,
        NativeMethods.SECURITY_ATTRIBUTES lpFileMappingAttributes, int flProtect, uint dwMaximumSizeHigh,
        uint dwMaximumSizeLow, string lpName)
    {
        VeloraWin32Trace.LogUnimplemented("kernel32!CreateFileMapping");
        return default;
    }
#else
    [DllImport(ExternDll.Kernel32, SetLastError = true, CharSet = CharSet.Auto, BestFitMapping =
 false, ThrowOnUnmappableChar = true)]
    internal static extern unsafe SafeFileMappingHandle CreateFileMapping(SafeFileHandle hFile, NativeMethods.SECURITY_ATTRIBUTES lpFileMappingAttributes, int flProtect, uint dwMaximumSizeHigh, uint dwMaximumSizeLow, string lpName);
#endif

#if WPF_XPLAT
    internal static SafeViewOfFileHandle MapViewOfFileEx(SafeFileMappingHandle hFileMappingObject, int dwDesiredAccess,
        int dwFileOffsetHigh, int dwFileOffsetLow, IntPtr dwNumberOfBytesToMap, IntPtr lpBaseAddress)
    {
        VeloraWin32Trace.LogUnimplemented("kernel32!MapViewOfFileEx");
        return default;
    }
#else
    [DllImport(ExternDll.Kernel32, SetLastError = true)]
    internal static extern SafeViewOfFileHandle MapViewOfFileEx(SafeFileMappingHandle hFileMappingObject, int dwDesiredAccess, int dwFileOffsetHigh, int dwFileOffsetLow, IntPtr dwNumberOfBytesToMap, IntPtr lpBaseAddress);
#endif
#endif // BASE_NATIVEMETHODS


    internal static IntPtr SetWindowLong(HandleRef hWnd, int nIndex, IntPtr dwNewLong)
    {
        var result = IntPtr.Zero;

        if (IntPtr.Size == 4)
        {
            // use SetWindowLong
            var tempResult =
                NativeMethodsSetLastError.SetWindowLong(hWnd, nIndex, NativeMethods.IntPtrToInt32(dwNewLong));
            result = new IntPtr(tempResult);
        }
        else
        {
            // use SetWindowLongPtr
            result = NativeMethodsSetLastError.SetWindowLongPtr(hWnd, nIndex, dwNewLong);
        }

        return result;
    }

    internal static IntPtr CriticalSetWindowLong(HandleRef hWnd, int nIndex, IntPtr dwNewLong)
    {
        var result = IntPtr.Zero;

        if (IntPtr.Size == 4)
        {
            // use SetWindowLong
            var tempResult =
                NativeMethodsSetLastError.SetWindowLong(hWnd, nIndex, NativeMethods.IntPtrToInt32(dwNewLong));
            result = new IntPtr(tempResult);
        }
        else
        {
            // use SetWindowLongPtr
            result = NativeMethodsSetLastError.SetWindowLongPtr(hWnd, nIndex, dwNewLong);
        }

        return result;
    }

    internal static IntPtr CriticalSetWindowLong(HandleRef hWnd, int nIndex, NativeMethods.WndProc dwNewLong)
    {
        int errorCode;
        IntPtr retVal;

        if (IntPtr.Size == 4)
        {
            var tempRetVal = NativeMethodsSetLastError.SetWindowLongWndProc(hWnd, nIndex, dwNewLong);
            errorCode = Marshal.GetLastWin32Error();
            retVal = new IntPtr(tempRetVal);
        }
        else
        {
            retVal = NativeMethodsSetLastError.SetWindowLongPtrWndProc(hWnd, nIndex, dwNewLong);
            errorCode = Marshal.GetLastWin32Error();
        }

        if (retVal == IntPtr.Zero)
            if (errorCode != 0)
                throw new Win32Exception(errorCode);

        return retVal;
    }

    internal static IntPtr GetWindowLongPtr(HandleRef hWnd, int nIndex)
    {
        var result = IntPtr.Zero;
        var error = 0;

        if (IntPtr.Size == 4)
        {
            // use getWindowLong
            var tempResult = NativeMethodsSetLastError.GetWindowLong(hWnd, nIndex);
            error = Marshal.GetLastWin32Error();
            result = new IntPtr(tempResult);
        }
        else
        {
            // use GetWindowLongPtr
            result = NativeMethodsSetLastError.GetWindowLongPtr(hWnd, nIndex);
            error = Marshal.GetLastWin32Error();
        }

        if (result == IntPtr.Zero && error != 0)
            // To be consistent with out other PInvoke wrappers
            // we should "throw" here.  But we don't want to
            // introduce new "throws" w/o time to follow up on any
            // new problems that causes.
            Debug.WriteLine("GetWindowLongPtr failed.  Error = " + error);
        // throw new System.ComponentModel.Win32Exception(error);
        return result;
    }

    internal static int GetWindowLong(HandleRef hWnd, int nIndex)
    {
        var iResult = 0;
        var result = IntPtr.Zero;
        var error = 0;

        if (IntPtr.Size == 4)
        {
            // use GetWindowLong
            iResult = NativeMethodsSetLastError.GetWindowLong(hWnd, nIndex);
            error = Marshal.GetLastWin32Error();
            result = new IntPtr(iResult);
        }
        else
        {
            // use GetWindowLongPtr
            result = NativeMethodsSetLastError.GetWindowLongPtr(hWnd, nIndex);
            error = Marshal.GetLastWin32Error();
            iResult = NativeMethods.IntPtrToInt32(result);
        }

        if (result == IntPtr.Zero && error != 0)
            // To be consistent with out other PInvoke wrappers
            // we should "throw" here.  But we don't want to
            // introduce new "throws" w/o time to follow up on any
            // new problems that causes.
            Debug.WriteLine("GetWindowLong failed.  Error = " + error);
        // throw new System.ComponentModel.Win32Exception(error);
        return iResult;
    }

    internal static NativeMethods.WndProc GetWindowLongWndProc(HandleRef hWnd)
    {
        NativeMethods.WndProc returnValue = null;
        var error = 0;

        if (IntPtr.Size == 4)
        {
            // use getWindowLong
            returnValue = NativeMethodsSetLastError.GetWindowLongWndProc(hWnd, NativeMethods.GWL_WNDPROC);
            error = Marshal.GetLastWin32Error();
        }
        else
        {
            // use GetWindowLongPtr
            returnValue = NativeMethodsSetLastError.GetWindowLongPtrWndProc(hWnd, NativeMethods.GWL_WNDPROC);
            error = Marshal.GetLastWin32Error();
        }

        if (null == returnValue) throw new Win32Exception(error);

        return returnValue;
    }

#if WPF_XPLAT
    internal static bool PlaySound(string soundName, IntPtr hmod, SafeNativeMethods.PlaySoundFlags soundFlags)
    {
        VeloraWin32Trace.LogUnimplemented("winmm!PlaySound");
        return default;
    }
#else
    [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
    internal static extern bool PlaySound([In] string soundName, IntPtr hmod, SafeNativeMethods.PlaySoundFlags soundFlags);
#endif

    internal const uint
        INTERNET_COOKIE_THIRD_PARTY = 0x10,
        INTERNET_COOKIE_EVALUATE_P3P = 0x40,
        INTERNET_COOKIE_IS_RESTRICTED = 0x200,
        COOKIE_STATE_REJECT = 5;

    //!!! CAUTION
    // PresentationHost intercepts calls to InternetGetCookieEx & InternetSetCookieEx and delegates them
    // to the browser. It doesn't do this for InternetGetCookie & InternetSetCookie.
    // See also Application.Get/SetCookie().
    //!!!

#if WPF_XPLAT
    internal static bool InternetGetCookieEx(string Url, string cookieName, StringBuilder cookieData,
        ref uint pchCookieData, uint flags, IntPtr reserved)
    {
        VeloraWin32Trace.LogUnimplemented("wininet!InternetGetCookieEx");
        return default;
    }
#else
    [DllImport(ExternDll.Wininet, SetLastError = true, ExactSpelling = true, EntryPoint =
 "InternetGetCookieExW", CharSet = CharSet.Unicode)]
    internal static extern bool InternetGetCookieEx([In] string Url, [In] string cookieName,
        [Out] StringBuilder cookieData, [In, Out] ref uint pchCookieData, uint flags, IntPtr reserved);
#endif

#if WPF_XPLAT
    internal static uint InternetSetCookieEx(string Url, string CookieName, string cookieData, uint flags,
        string p3pHeader)
    {
        VeloraWin32Trace.LogUnimplemented("wininet!InternetSetCookieEx");
        return default;
    }
#else
    [DllImport(ExternDll.Wininet, SetLastError = true, ExactSpelling = true, EntryPoint =
 "InternetSetCookieExW", CharSet = CharSet.Unicode)]
    internal static extern uint InternetSetCookieEx([In] string Url, [In] string CookieName, [In] string cookieData, uint flags, [In] string p3pHeader);
#endif

#if DRT_NATIVEMETHODS
#if WPF_XPLAT
    internal static void Mouse_event(int flags, int dx, int dy, int dwData, IntPtr extrainfo)
    {
        MS.Win32.VeloraWin32Trace.LogUnimplemented("user32!Mouse_event");
    }
#else
    [DllImport(ExternDll.User32, ExactSpelling = true, EntryPoint = "mouse_event", CharSet = CharSet.Auto)]
    internal static extern void Mouse_event(int flags, int dx, int dy, int dwData, IntPtr extrainfo);
#endif

#endif
    // needed by Framework

#if WPF_XPLAT
    internal static int GetLocaleInfoW(int locale, int type, string data, int dataSize)
    {
        VeloraWin32Trace.LogUnimplemented("kernel32!GetLocaleInfoW");
        return default;
    }
#else
    [DllImport(ExternDll.Kernel32, ExactSpelling = true, CharSet = CharSet.Unicode)]
    internal static extern int GetLocaleInfoW(int locale, int type, string data, int dataSize);
#endif

#if WPF_XPLAT
    internal static int FindNLSString(int locale, uint flags, string sourceString, int sourceCount, string findString,
        int findCount, out int found)
    {
        VeloraWin32Trace.LogUnimplemented("kernel32!FindNLSString");
        found = default;
        return default;
    }
#else
    [DllImport(ExternDll.Kernel32, ExactSpelling = true, SetLastError = true)]
    internal static extern int FindNLSString(int locale, uint flags, [MarshalAs(UnmanagedType.LPWStr)] string sourceString, int sourceCount, [MarshalAs(UnmanagedType.LPWStr)] string findString, int findCount, out int found);
#endif


    //[DllImport(ExternDll.Psapi, SetLastError = true, CharSet = CharSet.Auto, BestFitMapping = false)]
    //public static extern int GetModuleFileNameEx(IntPtr hProcess, IntPtr hModule, StringBuilder buffer, int length);

    //
    // OpenProcess
    //
    public const int PROCESS_VM_READ = 0x0010;
    public const int PROCESS_QUERY_INFORMATION = 0x0400;

    //[DllImport(ExternDll.Kernel32, SetLastError = true, CharSet = CharSet.Auto)]
    //public static extern IntPtr OpenProcess(int dwDesiredAccess, bool fInherit, int dwProcessId);

#if WPF_XPLAT
    private static bool IntSetWindowText(HandleRef hWnd, string text)
    {
        VeloraWin32Trace.LogUnimplemented("user32!IntSetWindowText");
        return default;
    }
#else
    [DllImport(ExternDll.User32, EntryPoint = "SetWindowText", CharSet = CharSet.Auto, SetLastError =
 true, BestFitMapping = false)]
    private static extern bool IntSetWindowText(HandleRef hWnd, string text);
#endif

    internal static void SetWindowText(HandleRef hWnd, string text)
    {
        if (!IntSetWindowText(hWnd, text)) throw new Win32Exception();
    }

#if WPF_XPLAT
    private static bool GetIconInfoImpl(HandleRef hIcon, ICONINFO_IMPL piconinfo)
    {
        VeloraWin32Trace.LogUnimplemented("user32!GetIconInfoImpl");
        return default;
    }
#else
    [DllImport(ExternDll.User32, EntryPoint = "GetIconInfo", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern bool GetIconInfoImpl(HandleRef hIcon, [Out] ICONINFO_IMPL piconinfo);
#endif

    [StructLayout(LayoutKind.Sequential)]
    internal class ICONINFO_IMPL
    {
        public bool fIcon = false;
        public int xHotspot = 0;
        public int yHotspot = 0;
        public IntPtr hbmMask = IntPtr.Zero;
        public IntPtr hbmColor = IntPtr.Zero;
    }

    // FOR REVIEW
    // note that a different-signature version of this method is defined in SafeNativeMethodsCLR.cs, but
    // this appears to be an intentional override of the functionality.  Seems odd if the real method
    // is really safe to reimplement it in an unsafe manner.  Need to review this.
    internal static void GetIconInfo(HandleRef hIcon, out NativeMethods.ICONINFO piconinfo)
    {
        var success = false;
        var error = 0;
        piconinfo = new NativeMethods.ICONINFO();
        ICONINFO_IMPL iconInfoImpl = new();

        try
        {
            // Intentionally empty
        }
        finally
        {
            // This block won't be interrupted by certain runtime induced failures or thread abort
            success = GetIconInfoImpl(hIcon, iconInfoImpl);
            error = Marshal.GetLastWin32Error();

            if (success)
            {
                piconinfo.hbmMask = NativeMethods.BitmapHandle.CreateFromHandle(iconInfoImpl.hbmMask);
                piconinfo.hbmColor = NativeMethods.BitmapHandle.CreateFromHandle(iconInfoImpl.hbmColor);
                piconinfo.fIcon = iconInfoImpl.fIcon;
                piconinfo.xHotspot = iconInfoImpl.xHotspot;
                piconinfo.yHotspot = iconInfoImpl.yHotspot;
            }
        }

        if (!success)
        {
            Debug.WriteLine("GetIconInfo failed.  Error = " + error);

            throw new Win32Exception();
        }
    }

#if WPF_XPLAT
    private static bool IntGetWindowPlacement(HandleRef hWnd, ref NativeMethods.WINDOWPLACEMENT placement)
    {
        VeloraWin32Trace.LogUnimplemented("user32!IntGetWindowPlacement");
        return default;
    }
#else
    [DllImport(ExternDll.User32, EntryPoint = "GetWindowPlacement", ExactSpelling = true, CharSet =
 CharSet.Auto, SetLastError = true)]
    private static extern bool IntGetWindowPlacement(HandleRef hWnd, ref NativeMethods.WINDOWPLACEMENT placement);
#endif

    // note:  this method exists in UnsafeNativeMethodsCLR.cs, but that method does not have the if/throw implemntation
    internal static void GetWindowPlacement(HandleRef hWnd, ref NativeMethods.WINDOWPLACEMENT placement)
    {
        if (!IntGetWindowPlacement(hWnd, ref placement)) throw new Win32Exception();
    }

#if WPF_XPLAT
    private static bool IntSetWindowPlacement(HandleRef hWnd, ref NativeMethods.WINDOWPLACEMENT placement)
    {
        VeloraWin32Trace.LogUnimplemented("user32!IntSetWindowPlacement");
        return default;
    }
#else
    [DllImport(ExternDll.User32, EntryPoint = "SetWindowPlacement", ExactSpelling = true, CharSet =
 CharSet.Auto, SetLastError = true)]
    private static extern bool IntSetWindowPlacement(HandleRef hWnd, [In] ref NativeMethods.WINDOWPLACEMENT placement);
#endif

    // note: this method appears in UnsafeNativeMethodsCLR.cs but does not have the if/throw block
    internal static void SetWindowPlacement(HandleRef hWnd, [In] ref NativeMethods.WINDOWPLACEMENT placement)
    {
        if (!IntSetWindowPlacement(hWnd, ref placement)) throw new Win32Exception();
    }

#if WPF_XPLAT
    internal static bool SystemParametersInfo(int nAction, int nParam, NativeMethods.ANIMATIONINFO anim, int nUpdate)
    {
        VeloraWin32Trace.LogUnimplemented("user32!SystemParametersInfo");
        return default;
    }
#else
    [DllImport(ExternDll.User32, CharSet = CharSet.Auto, BestFitMapping = false)]
    internal static extern bool SystemParametersInfo(int nAction, int nParam, [In, Out] NativeMethods.ANIMATIONINFO anim, int nUpdate);
#endif

#if WPF_XPLAT
    internal static bool SystemParametersInfo(int nAction, int nParam, NativeMethods.ICONMETRICS metrics, int nUpdate)
    {
        VeloraWin32Trace.LogUnimplemented("user32!SystemParametersInfo");
        return default;
    }
#else
    [DllImport(ExternDll.User32, CharSet = CharSet.Auto, BestFitMapping = false, ThrowOnUnmappableChar = true)]
    internal static extern bool SystemParametersInfo(int nAction, int nParam, [In, Out] NativeMethods.ICONMETRICS metrics, int nUpdate);
#endif


    //  SetWindowThemeAttribute()
    //                      - set attributes to control how themes are applied to
    //                        windows.
    //
    //  hwnd                - the handle of the window (cannot be NULL)
    //
    //  eAttribute           - one of the following:
    //
    //              WTA_NONCLIENT:
    //                      pvAttribute must be a WINDOWTHEMEATTRIBUTE pointer with a valid WTNCA flag
    //                      the default is all flags set to 0
    //
    //  pvAttribute             - pointer to data relevant to property being set size
    //                          is cbAttribute see each property for details.
    //
    //  cbAttribute             - size in bytes of the data pointed to by pvAttribute
    //
#if WCP_SYSTEM_THEMES_ENABLED
#if WPF_XPLAT
    public static uint SetWindowThemeAttribute(HandleRef hwnd, NativeMethods.WINDOWTHEMEATTRIBUTETYPE eAttribute, NativeMethods.WTA_OPTIONS pvAttribute, int cbAttribute)
    {
        MS.Win32.VeloraWin32Trace.LogUnimplemented("uxtheme!SetWindowThemeAttribute");
        return default;
    }
#else
    [DllImport(ExternDll.Uxtheme, CharSet = CharSet.Unicode)]
    public static extern uint SetWindowThemeAttribute(HandleRef hwnd, NativeMethods.WINDOWTHEMEATTRIBUTETYPE eAttribute, [In, MarshalAs(UnmanagedType.LPStruct)] NativeMethods.WTA_OPTIONS pvAttribute, int cbAttribute);
#endif
    public static uint SetWindowThemeAttribute(HandleRef hwnd, NativeMethods.WINDOWTHEMEATTRIBUTETYPE eAttribute, NativeMethods.WTA_OPTIONS pvAttribute)
    {
        return SetWindowThemeAttribute(hwnd, eAttribute, pvAttribute, Marshal.SizeOf(typeof(NativeMethods.WTA_OPTIONS)));
    }
#endif

#if WPF_XPLAT
    public static bool BeginPanningFeedback(HandleRef hwnd)
    {
        VeloraWin32Trace.LogUnimplemented("uxtheme!BeginPanningFeedback");
        return default;
    }
#else
    [DllImport(ExternDll.Uxtheme, CharSet = CharSet.Unicode)]
    public static extern bool BeginPanningFeedback(HandleRef hwnd);
#endif

    // UpdatePanningFeedback : Visual feedback function related to pan gesture
    // Can Be called only after a BeginPanningFeedback call
    //
    // HWND hwnd                 - The handle to the Target window that will receive feedback
    //                             For the method to succeed this must be the same hwnd as provided in
    //                             BeginPanningFeedback
    //
    // LONG lTotalOverpanOffsetX - The Total displacement that the window has moved in the horizontal direction
    //                             since the end of scrollable region was reached. The API would move the window by the distance specified
    //                             A maximum displacement of 30 pixels is allowed
    //
    // LONG lTotalOverpanOffsetY - The Total displacement that the window has moved in the horizontal direction
    //                             since the end of scrollable
    //                             region was reached. The API would move the window by the distance specified
    //                             A maximum displacement of 30 pixels is allowed
    //
    // BOOL fInInertia           - Flag dictating whether the Application is handling a WM_GESTURE message with the
    //                             GF_INERTIA FLAG set
    //
    //   Incremental calls to UpdatePanningFeedback should make sure they always pass
    //   the sum of the increments and not just the increment themselves
    //   Eg : If the initial displacement is 10 pixels and the next displacement 10 pixels
    //        the second call would be with the parameter as 20 pixels as opposed to 10
    //   Eg : UpdatePanningFeedback(hwnd, 10, 10, TRUE)
    //
#if WPF_XPLAT
    public static bool UpdatePanningFeedback(HandleRef hwnd, int lTotalOverpanOffsetX, int lTotalOverpanOffsetY,
        bool fInInertia)
    {
        VeloraWin32Trace.LogUnimplemented("uxtheme!UpdatePanningFeedback");
        return default;
    }
#else
    [DllImport(ExternDll.Uxtheme, CharSet = CharSet.Unicode)]
    public static extern bool UpdatePanningFeedback(
        HandleRef hwnd,
        int lTotalOverpanOffsetX,
        int lTotalOverpanOffsetY,
        bool fInInertia);
#endif

    //
    // EndPanningFeedback :Visual feedback reset function related to pan gesture
    //   Terminates any existing animation that was in process or set up by BeginPanningFeedback and UpdatePanningFeedback
    //   The EndPanningFeedBack needs to be called Prior to calling any BeginPanningFeedBack if we have already
    //   called a BeginPanningFeedBack followed by one/ more UpdatePanningFeedback calls
    //
    //  HWND hwnd         - The handle to the Target window that will receive feedback
    //
    //  BOOL fAnimateBack - Flag to indicate whether you wish the displaced window to move back
    //                      to the original position via animation or a direct jump.
    //                      Either way, the method will try to restore the moved window.
    //                      The latter case exists for compatibility with legacy apps.
    //
#if WPF_XPLAT
    public static bool EndPanningFeedback(HandleRef hwnd, bool fAnimateBack)
    {
        VeloraWin32Trace.LogUnimplemented("uxtheme!EndPanningFeedback");
        return default;
    }
#else
    [DllImport(ExternDll.Uxtheme, CharSet = CharSet.Unicode)]
    public static extern bool EndPanningFeedback(
        HandleRef hwnd,
        bool fAnimateBack);
#endif

#if WPF_XPLAT
    public static int SetEvent(SafeWaitHandle hHandle)
    {
        VeloraWin32Trace.LogUnimplemented("kernel32!SetEvent");
        return default;
    }
#else
    [DllImport(ExternDll.Kernel32, SetLastError = true, ExactSpelling = true, CharSet = CharSet.Auto)]
    public static extern int SetEvent([In] SafeWaitHandle hHandle);
#endif

    // Needed by BASE
#if BASE_NATIVEMETHODS
#if WPF_XPLAT
    internal static int GetMouseMovePointsEx(uint cbSize, ref NativeMethods.MOUSEMOVEPOINT pointsIn,
        NativeMethods.MOUSEMOVEPOINT[] pointsBufferOut, int nBufPoints, uint resolution)
    {
        VeloraWin32Trace.LogUnimplemented("user32!GetMouseMovePointsEx");
        return default;
    }
#else
    [DllImport(ExternDll.User32, ExactSpelling = true, CharSet = CharSet.Auto, SetLastError = true)]
    internal static extern int GetMouseMovePointsEx(
                                    uint cbSize,
                                    [In] ref NativeMethods.MOUSEMOVEPOINT pointsIn,
                                    [Out] NativeMethods.MOUSEMOVEPOINT[] pointsBufferOut,
                                    int nBufPoints,
                                    uint resolution
                               );
#endif

    [StructLayout(LayoutKind.Explicit)]
    internal struct LARGE_INTEGER
    {
        [FieldOffset(0)] internal int LowPart;

        [FieldOffset(4)] internal int HighPart;

        [FieldOffset(0)] internal long QuadPart;
    }

#if WPF_XPLAT
    internal static bool GetFileSizeEx(SafeFileHandle hFile, ref LARGE_INTEGER lpFileSize)
    {
        VeloraWin32Trace.LogUnimplemented("kernel32!GetFileSizeEx");
        return default;
    }
#else
    [DllImport(ExternDll.Kernel32, SetLastError = true)]
    internal static extern bool GetFileSizeEx(
        SafeFileHandle hFile,
        ref LARGE_INTEGER lpFileSize
        );
#endif

    internal const int PAGE_READONLY = 0x02;
    internal const int SECTION_MAP_READ = 0x0004;
    internal const int FILE_MAP_READ = SECTION_MAP_READ;

    // RIT WM_MOUSEQUERY structure for DWM WM_MOUSEQUERY (see HwndMouseInputSource.cs)
    [StructLayout(LayoutKind.Sequential, Pack = 1)] // For DWM WM_MOUSEQUERY
    internal struct MOUSEQUERY
    {
        internal uint uMsg;
        internal IntPtr wParam;
        internal IntPtr lParam;
        internal int ptX;
        internal int ptY;
        internal IntPtr hwnd;
    }

#if WPF_XPLAT
    internal static int GetOEMCP()
    {
        VeloraWin32Trace.LogUnimplemented("kernel32!GetOEMCP");
        return default;
    }
#else
    [DllImport(ExternDll.Kernel32, ExactSpelling = true, CharSet = CharSet.Auto)]
    internal static extern int GetOEMCP();
#endif

    // WinEvent fired when new Avalon UI is created
    public const int EventObjectUIFragmentCreate = 0x6FFFFFFF;
#endif // BASE_NATIVEMETHODS

    //
    // COM Helper Methods
    //

    internal static int SafeReleaseComObject(object o)
    {
        var refCount = 0;

        // Validate
        if (o != null)
        {
#if !WPF_XPLAT
            if (Marshal.IsComObject(o))
            {
                refCount = Marshal.ReleaseComObject(o);
            }
#endif
        }

        return refCount;
    }

#if WINDOWS_BASE
#if WPF_XPLAT
    internal static bool GetUrlCacheConfigInfo(ref NativeMethods.InternetCacheConfigInfo pInternetCacheConfigInfo,
        ref uint cbCacheConfigInfo, uint fieldControl)
    {
        VeloraWin32Trace.LogUnimplemented("wininet!GetUrlCacheConfigInfo");
        return default;
    }
#else
    [DllImport(DllImport.Wininet, EntryPoint = "GetUrlCacheConfigInfoW", SetLastError = true)]
    internal static extern bool GetUrlCacheConfigInfo(
        ref NativeMethods.InternetCacheConfigInfo pInternetCacheConfigInfo,
        ref uint cbCacheConfigInfo,
        uint /* DWORD */ fieldControl
        );
#endif
#endif

#if WPF_XPLAT
    public static bool WTSRegisterSessionNotification(IntPtr hwnd, uint dwFlags)
    {
        VeloraWin32Trace.LogUnimplemented("WtsApi32!WTSRegisterSessionNotification");
        return default;
    }
#else
    [DllImport("WtsApi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool WTSRegisterSessionNotification(IntPtr hwnd, uint dwFlags);
#endif

#if WPF_XPLAT
    public static bool WTSUnRegisterSessionNotification(IntPtr hwnd)
    {
        VeloraWin32Trace.LogUnimplemented("WtsApi32!WTSUnRegisterSessionNotification");
        return default;
    }
#else
    [DllImport("WtsApi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool WTSUnRegisterSessionNotification(IntPtr hwnd);
#endif

#if WPF_XPLAT
    public static IntPtr GetCurrentProcess()
    {
        VeloraWin32Trace.LogUnimplemented("kernel32!GetCurrentProcess");
        return default;
    }
#else
    [DllImport(ExternDll.Kernel32, SetLastError = true)]
    public static extern IntPtr GetCurrentProcess();
#endif

    public const int DUPLICATE_CLOSE_SOURCE = 1;
    public const int DUPLICATE_SAME_ACCESS = 2;

#if WPF_XPLAT
    public static bool DuplicateHandle(IntPtr hSourceProcess, SafeWaitHandle hSourceHandle, IntPtr hTargetProcessHandle,
        out IntPtr hTargetHandle, uint dwDesiredAccess, bool fInheritHandle, uint dwOptions)
    {
        VeloraWin32Trace.LogUnimplemented("kernel32!DuplicateHandle");
        hTargetHandle = default;
        return default;
    }
#else
    [DllImport(ExternDll.Kernel32, SetLastError = true)]
    public static extern bool DuplicateHandle(
        IntPtr hSourceProcess,
        SafeWaitHandle hSourceHandle,
        IntPtr hTargetProcessHandle,
        out IntPtr hTargetHandle,
        uint dwDesiredAccess,
        bool fInheritHandle,
        uint dwOptions
        );
#endif

    //
    // <Windows Color System (WCS) types>
    //

    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct PROFILEHEADER
    {
        public uint phSize; // profile size in bytes
        public uint phCMMType; // CMM for this profile
        public uint phVersion; // profile format version number
        public uint phClass; // type of profile
        public NativeMethods.ColorSpace phDataColorSpace; // color space of data
        public uint phConnectionSpace; // PCS
        public uint phDateTime_0; // date profile was created
        public uint phDateTime_1; // date profile was created
        public uint phDateTime_2; // date profile was created
        public uint phSignature; // magic number ("Reserved for internal use.")
        public uint phPlatform; // primary platform
        public uint phProfileFlags; // various bit settings
        public uint phManufacturer; // device manufacturer
        public uint phModel; // device model number
        public uint phAttributes_0; // device attributes
        public uint phAttributes_1; // device attributes
        public uint phRenderingIntent; // rendering intent
        public uint phIlluminant_0; // profile illuminant
        public uint phIlluminant_1; // profile illuminant
        public uint phIlluminant_2; // profile illuminant
        public uint phCreator; // profile creator
        public fixed byte phReserved[44];
    }

    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct PROFILE
    {
        public NativeMethods.ProfileType dwType; // profile type

        public void*
            pProfileData; // either the filename of the profile or buffer containing profile depending upon dwtype

        public uint cbDataSize; // size in bytes of pProfileData
    }

#if WPF_XPLAT
    public static bool IsIconic(IntPtr hWnd)
    {
        VeloraWin32Trace.LogUnimplemented("user32!IsIconic");
        return default;
    }
#else
    [DllImport(ExternDll.User32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool IsIconic(IntPtr hWnd);
#endif
}