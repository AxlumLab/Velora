// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Runtime.InteropServices;
using System.Text;
using MS.Win32;

// Description: P/Invokes for methods that need to call SetLastError(0)

// The NativeMethodsSetLastError class differs between assemblies and could not actually be
//  shared, so it is duplicated across namespaces to prevent name collision.
#if WINDOWS_BASE
namespace MS.Internal.WindowsBase
#elif UIAUTOMATIONTYPES
namespace MS.Internal.UIAutomationTypes
#elif UIAUTOMATIONCLIENT
namespace MS.Internal.UIAutomationClient
#elif DRT
namespace MS.Internal.Drt
#else
#error Class is being used from an unknown assembly.
#endif
{


internal static class NativeMethodsSetLastError
{
    private const string PresentationNativeDll = "PresentationNative_cor3.dll";

#if WPF_XPLAT
#if WINDOWSFORMSINTEGRATION // WinFormsIntegration
        public static bool EnableWindow(IntPtr hWnd, bool enable)
        {
            VeloraWin32Trace.LogUnimplemented("PresentationNative!EnableWindowWrapper");
            return false;
        }

#elif UIAUTOMATIONCLIENT || UIAUTOMATIONCLIENTSIDEPROVIDERS // UIAutomation
        public static Int32 GetWindowLong(IntPtr hWnd, int nIndex)
        {
            VeloraWin32Trace.LogUnimplemented("PresentationNative!GetWindowLongWrapper");
            return 0;
        }

        public static IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex)
        {
            VeloraWin32Trace.LogUnimplemented("PresentationNative!GetWindowLongPtrWrapper");
            return IntPtr.Zero;
        }

        public static short GlobalDeleteAtom(short atom)
        {
            VeloraWin32Trace.LogUnimplemented("PresentationNative!GlobalDeleteAtomWrapper");
            return 0;
        }

#if UIAUTOMATIONCLIENT  // UIAutomationClient

        public static bool GetMenuBarInfo(IntPtr hwnd, int idObject, uint idItem, ref UnsafeNativeMethods.MENUBARINFO mbi)
        {
            VeloraWin32Trace.LogUnimplemented("PresentationNative!GetMenuBarInfoWrapper");
            return false;
        }

        public static NativeMethods.HWND GetWindow(NativeMethods.HWND hWnd, int uCmd)
        {
            VeloraWin32Trace.LogUnimplemented("PresentationNative!GetWindowWrapper");
            return NativeMethods.HWND.NULL;
        }

        public static int MapWindowPoints(NativeMethods.HWND hWndFrom, NativeMethods.HWND hWndTo, ref NativeMethods.RECT rect, int cPoints)
        {
            VeloraWin32Trace.LogUnimplemented("PresentationNative!MapWindowPointsWrapper");
            return 0;
        }

        public static int MapWindowPoints(NativeMethods.HWND hWndFrom, NativeMethods.HWND hWndTo, ref NativeMethods.POINT pt, int cPoints)
        {
            VeloraWin32Trace.LogUnimplemented("PresentationNative!MapWindowPointsWrapper");
            return 0;
        }

#elif UIAUTOMATIONCLIENTSIDEPROVIDERS   // UIAutomationClientSideProviders

        public static IntPtr GetAncestor(IntPtr hwnd, int gaFlags)
        {
            VeloraWin32Trace.LogUnimplemented("PresentationNative!GetAncestorWrapper");
            return IntPtr.Zero;
        }

        public static IntPtr FindWindowEx(IntPtr hwndParent, IntPtr hwndChildAfter, string className, string wndName)
        {
            VeloraWin32Trace.LogUnimplemented("PresentationNative!FindWindowExWrapper");
            return IntPtr.Zero;
        }

        public static bool GetMenuBarInfo(IntPtr hwnd, int idObject, uint idItem, ref NativeMethods.MENUBARINFO mbi)
        {
            VeloraWin32Trace.LogUnimplemented("PresentationNative!GetMenuBarInfoWrapper");
            return false;
        }

        public static int GetTextExtentPoint32(IntPtr hdc, string lpString, int cbString, out NativeMethods.SIZE lpSize)
        {
            VeloraWin32Trace.LogUnimplemented("PresentationNative!GetTextExtentPoint32Wrapper");
            lpSize = default;
            return 0;
        }

        public static IntPtr GetWindow(IntPtr hWnd, int uCmd)
        {
            VeloraWin32Trace.LogUnimplemented("PresentationNative!GetWindowWrapper");
            return IntPtr.Zero;
        }

        public static int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount)
        {
            VeloraWin32Trace.LogUnimplemented("PresentationNative!GetWindowTextWrapper");
            return 0;
        }

        public static int MapWindowPoints(IntPtr hWndFrom, IntPtr hWndTo, ref NativeMethods.Win32Rect rect, int cPoints)
        {
            VeloraWin32Trace.LogUnimplemented("PresentationNative!MapWindowPointsWrapper");
            return 0;
        }

        public static int MapWindowPoints(IntPtr hWndFrom, IntPtr hWndTo, ref NativeMethods.Win32Point pt, int cPoints)
        {
            VeloraWin32Trace.LogUnimplemented("PresentationNative!MapWindowPointsWrapper");
            return 0;
        }

        public static int SetScrollPos(IntPtr hWnd, int nBar, int nPos, bool bRedraw)
        {
            VeloraWin32Trace.LogUnimplemented("PresentationNative!SetScrollPosWrapper");
            return 0;
        }

#endif
#else // Base/Core/FW + DRT

    public static bool EnableWindow(HandleRef hWnd, bool enable)
    {
        VeloraWin32Trace.LogUnimplemented("PresentationNative!EnableWindowWrapper");
        return false;
    }

    public static IntPtr GetAncestor(IntPtr hwnd, int gaFlags)
    {
        VeloraWin32Trace.LogUnimplemented("PresentationNative!GetAncestorWrapper");
        return IntPtr.Zero;
    }

    public static int GetKeyboardLayoutList(int size, IntPtr[] hkls)
    {
        VeloraWin32Trace.LogUnimplemented("PresentationNative!GetKeyboardLayoutListWrapper");
        return 0;
    }

    public static IntPtr GetParent(HandleRef hWnd)
    {
        VeloraWin32Trace.LogUnimplemented("PresentationNative!GetParentWrapper");
        return IntPtr.Zero;
    }

    public static IntPtr GetWindow(IntPtr hWnd, int uCmd)
    {
        VeloraWin32Trace.LogUnimplemented("PresentationNative!GetWindowWrapper");
        return IntPtr.Zero;
    }

    public static int GetWindowLong(HandleRef hWnd, int nIndex)
    {
        VeloraWin32Trace.LogUnimplemented("PresentationNative!GetWindowLongWrapper");
        return 0;
    }

    public static int GetWindowLong(IntPtr hWnd, int nIndex)
    {
        VeloraWin32Trace.LogUnimplemented("PresentationNative!GetWindowLongWrapper");
        return 0;
    }

    public static NativeMethods.WndProc GetWindowLongWndProc(HandleRef hWnd, int nIndex)
    {
        VeloraWin32Trace.LogUnimplemented("PresentationNative!GetWindowLongWrapper");
        return null;
    }

    public static IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex)
    {
        VeloraWin32Trace.LogUnimplemented("PresentationNative!GetWindowLongPtrWrapper");
        return IntPtr.Zero;
    }

    public static IntPtr GetWindowLongPtr(HandleRef hWnd, int nIndex)
    {
        VeloraWin32Trace.LogUnimplemented("PresentationNative!GetWindowLongPtrWrapper");
        return IntPtr.Zero;
    }

    public static NativeMethods.WndProc GetWindowLongPtrWndProc(HandleRef hWnd, int nIndex)
    {
        VeloraWin32Trace.LogUnimplemented("PresentationNative!GetWindowLongPtrWrapper");
        return null;
    }

    public static int GetWindowText(HandleRef hWnd, StringBuilder lpString, int nMaxCount)
    {
        VeloraWin32Trace.LogUnimplemented("PresentationNative!GetWindowTextWrapper");
        return 0;
    }

    public static int GetWindowTextLength(HandleRef hWnd)
    {
        VeloraWin32Trace.LogUnimplemented("PresentationNative!GetWindowTextLengthWrapper");
        return 0;
    }

    public static int MapWindowPoints(HandleRef hWndFrom, HandleRef hWndTo, ref NativeMethods.RECT rect,
        int cPoints)
    {
        VeloraWin32Trace.LogUnimplemented("PresentationNative!MapWindowPointsWrapper");
        return 0;
    }

    public static IntPtr SetFocus(HandleRef hWnd)
    {
        VeloraWin32Trace.LogUnimplemented("PresentationNative!SetFocusWrapper");
        return IntPtr.Zero;
    }

    public static int SetWindowLong(HandleRef hWnd, int nIndex, int dwNewLong)
    {
        VeloraWin32Trace.LogUnimplemented("PresentationNative!SetWindowLongWrapper");
        return 0;
    }

    public static int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong)
    {
        VeloraWin32Trace.LogUnimplemented("PresentationNative!SetWindowLongWrapper");
        return 0;
    }

    public static int SetWindowLongWndProc(HandleRef hWnd, int nIndex, NativeMethods.WndProc dwNewLong)
    {
        VeloraWin32Trace.LogUnimplemented("PresentationNative!SetWindowLongWrapper");
        return 0;
    }

    public static IntPtr SetWindowLongPtr(HandleRef hWnd, int nIndex, IntPtr dwNewLong)
    {
        VeloraWin32Trace.LogUnimplemented("PresentationNative!SetWindowLongPtrWrapper");
        return IntPtr.Zero;
    }

    public static IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong)
    {
        VeloraWin32Trace.LogUnimplemented("PresentationNative!SetWindowLongPtrWrapper");
        return IntPtr.Zero;
    }

    public static IntPtr SetWindowLongPtrWndProc(HandleRef hWnd, int nIndex, NativeMethods.WndProc dwNewLong)
    {
        VeloraWin32Trace.LogUnimplemented("PresentationNative!SetWindowLongPtrWrapper");
        return IntPtr.Zero;
    }

#endif

    public static void LsDisableSpecialCharacterLigature(bool fDisable)
    {
        VeloraWin32Trace.LogUnimplemented("PresentationNative!LsDisableSpecialCharacterLigature");
    }
#else
#if WINDOWSFORMSINTEGRATION     // WinFormsIntegration

        [DllImport(PresentationNativeDll, EntryPoint = "EnableWindowWrapper", SetLastError = true, ExactSpelling =
 true, CharSet = System.Runtime.InteropServices.CharSet.Auto)]
        public static extern bool EnableWindow(IntPtr hWnd, bool enable);

#elif UIAUTOMATIONCLIENT || UIAUTOMATIONCLIENTSIDEPROVIDERS   // UIAutomation

        [DllImport(PresentationNativeDll, EntryPoint = "GetWindowLongWrapper", CharSet = CharSet.Auto, SetLastError =
true)]
        public static extern Int32 GetWindowLong(IntPtr hWnd, int nIndex );

        [DllImport(PresentationNativeDll, EntryPoint = "GetWindowLongPtrWrapper", CharSet = CharSet.Auto, SetLastError =
true)]
        public static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex );

        [DllImport(PresentationNativeDll, EntryPoint = "GlobalDeleteAtomWrapper", ExactSpelling = true, SetLastError =
 true)]
        public static extern short GlobalDeleteAtom(short atom);

#if UIAUTOMATIONCLIENT  // UIAutomationClient

        [DllImport(PresentationNativeDll, EntryPoint = "GetMenuBarInfoWrapper", SetLastError = true)]
        public static extern bool GetMenuBarInfo (IntPtr hwnd, int idObject, uint idItem, ref UnsafeNativeMethods.MENUBARINFO mbi);

        [DllImport(PresentationNativeDll, EntryPoint = "GetWindowWrapper", ExactSpelling = true, SetLastError = true)]
        public static extern NativeMethods.HWND GetWindow(NativeMethods.HWND hWnd, int uCmd);

        [DllImport(PresentationNativeDll, EntryPoint = "MapWindowPointsWrapper", SetLastError = true, ExactSpelling =
true, CharSet = CharSet.Auto)]
        public static extern int MapWindowPoints(NativeMethods.HWND hWndFrom, NativeMethods.HWND hWndTo, [In, Out] ref NativeMethods.RECT rect, int cPoints);

        [DllImport(PresentationNativeDll, EntryPoint = "MapWindowPointsWrapper", SetLastError = true, ExactSpelling =
true, CharSet = CharSet.Auto)]
        public static extern int MapWindowPoints(NativeMethods.HWND hWndFrom, NativeMethods.HWND hWndTo, ref NativeMethods.POINT pt, int cPoints);

#elif UIAUTOMATIONCLIENTSIDEPROVIDERS   // UIAutomationClientSideProviders

        [DllImport(PresentationNativeDll, EntryPoint = "GetAncestorWrapper", CharSet = CharSet.Auto)]
        public static extern IntPtr GetAncestor(IntPtr hwnd, int gaFlags);

        [DllImport(PresentationNativeDll, EntryPoint = "FindWindowExWrapper", CharSet = CharSet.Unicode, SetLastError =
 true)]
        public static extern IntPtr FindWindowEx(IntPtr hwndParent, IntPtr hwndChildAfter, string className, string wndName);

        [DllImport(PresentationNativeDll, EntryPoint = "GetMenuBarInfoWrapper", SetLastError = true)]
        public static extern bool GetMenuBarInfo (IntPtr hwnd, int idObject, uint idItem, ref NativeMethods.MENUBARINFO mbi);

        [DllImport(PresentationNativeDll, EntryPoint = "GetTextExtentPoint32Wrapper", SetLastError = true)]
        public static extern int GetTextExtentPoint32(IntPtr hdc, [MarshalAs(UnmanagedType.LPWStr)]string lpString, int cbString, out NativeMethods.SIZE lpSize);

        [DllImport(PresentationNativeDll, EntryPoint = "GetWindowWrapper", ExactSpelling = true, SetLastError = true)]
        public static extern IntPtr GetWindow(IntPtr hWnd, int uCmd);

        [DllImport(PresentationNativeDll, EntryPoint = "GetWindowTextWrapper", CharSet = CharSet.Auto, BestFitMapping =
 false, SetLastError = true)]
        public static extern int GetWindowText(IntPtr hWnd, [Out] StringBuilder lpString, int nMaxCount);

        [DllImport(PresentationNativeDll, EntryPoint = "MapWindowPointsWrapper", ExactSpelling = true, SetLastError =
 true)]
        public static extern int MapWindowPoints(IntPtr hWndFrom, IntPtr hWndTo, [In, Out] ref NativeMethods.Win32Rect rect, int cPoints);

        [DllImport(PresentationNativeDll, EntryPoint = "MapWindowPointsWrapper", ExactSpelling = true, SetLastError =
 true)]
        public static extern int MapWindowPoints(IntPtr hWndFrom, IntPtr hWndTo, [In, Out] ref NativeMethods.Win32Point pt, int cPoints);

        [DllImport(PresentationNativeDll, EntryPoint = "SetScrollPosWrapper", SetLastError = true)]
        public static extern int SetScrollPos(IntPtr hWnd, int nBar, int nPos, bool bRedraw);

#endif
#else       // Base/Core/FW + DRT

    [DllImport(PresentationNativeDll, EntryPoint = "EnableWindowWrapper", SetLastError = true, ExactSpelling =
 true, CharSet = System.Runtime.InteropServices.CharSet.Auto)]
        public static extern bool EnableWindow(HandleRef hWnd, bool enable);

        [DllImport(PresentationNativeDll, EntryPoint = "GetAncestorWrapper", CharSet = CharSet.Auto)]
        public static extern IntPtr GetAncestor(IntPtr hwnd, int gaFlags);

        [DllImport(PresentationNativeDll, EntryPoint = "GetKeyboardLayoutListWrapper", SetLastError =
 true, ExactSpelling = true, CharSet = CharSet.Auto)]
        public static extern int GetKeyboardLayoutList(int size, [Out, MarshalAs(UnmanagedType.LPArray)] IntPtr[] hkls);

        [DllImport(PresentationNativeDll, EntryPoint = "GetParentWrapper", SetLastError = true)]
        public static extern IntPtr GetParent(HandleRef hWnd);

        [DllImport(PresentationNativeDll, EntryPoint = "GetWindowWrapper", ExactSpelling = true, SetLastError = true)]
        public static extern IntPtr GetWindow(IntPtr hWnd, int uCmd);

        [DllImport(PresentationNativeDll, EntryPoint = "GetWindowLongWrapper", CharSet = CharSet.Auto, SetLastError =
true)]
        public static extern Int32 GetWindowLong(HandleRef hWnd, int nIndex );

        [DllImport(PresentationNativeDll, EntryPoint = "GetWindowLongWrapper", CharSet = CharSet.Auto, SetLastError =
true)]
        public static extern Int32 GetWindowLong(IntPtr hWnd, int nIndex );

        [DllImport(PresentationNativeDll, EntryPoint = "GetWindowLongWrapper", CharSet = CharSet.Auto, SetLastError =
true)]
        public static extern NativeMethods.WndProc GetWindowLongWndProc(HandleRef hWnd, int nIndex);

        [DllImport(PresentationNativeDll, EntryPoint = "GetWindowLongPtrWrapper", CharSet = CharSet.Auto, SetLastError =
true)]
        public static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

        [DllImport(PresentationNativeDll, EntryPoint = "GetWindowLongPtrWrapper", CharSet = CharSet.Auto, SetLastError =
true)]
        public static extern IntPtr GetWindowLongPtr(HandleRef hWnd, int nIndex);

        [DllImport(PresentationNativeDll, EntryPoint = "GetWindowLongPtrWrapper", CharSet = CharSet.Auto, SetLastError =
true)]
        public static extern NativeMethods.WndProc GetWindowLongPtrWndProc(HandleRef hWnd, int nIndex);

        [DllImport(PresentationNativeDll, EntryPoint = "GetWindowTextWrapper", CharSet = CharSet.Auto, BestFitMapping =
 false, SetLastError = true)]
        public static extern int GetWindowText(HandleRef hWnd, [Out] StringBuilder lpString, int nMaxCount);

        [DllImport(PresentationNativeDll, EntryPoint = "GetWindowTextLengthWrapper", CharSet =
 System.Runtime.InteropServices.CharSet.Auto, SetLastError = true)]
        public static extern int GetWindowTextLength(HandleRef hWnd);

        [DllImport(PresentationNativeDll, EntryPoint = "MapWindowPointsWrapper", SetLastError = true, ExactSpelling =
true, CharSet = CharSet.Auto)]
        public static extern int MapWindowPoints(HandleRef hWndFrom, HandleRef hWndTo, [In, Out] ref NativeMethods.RECT rect, int cPoints);

        [DllImport(PresentationNativeDll, EntryPoint = "SetFocusWrapper", SetLastError = true)]
        public static extern IntPtr SetFocus(HandleRef hWnd);

        [DllImport(PresentationNativeDll, EntryPoint = "SetWindowLongWrapper", CharSet = CharSet.Auto)]
        public static extern Int32 SetWindowLong(HandleRef hWnd, int nIndex, Int32 dwNewLong);

        [DllImport(PresentationNativeDll, EntryPoint = "SetWindowLongWrapper", CharSet = CharSet.Auto)]
        public static extern Int32 SetWindowLong(IntPtr hWnd, int nIndex, Int32 dwNewLong);

        [DllImport(PresentationNativeDll, EntryPoint = "SetWindowLongWrapper", CharSet = CharSet.Auto, SetLastError =
true)]
        public static extern Int32 SetWindowLongWndProc(HandleRef hWnd, int nIndex, NativeMethods.WndProc dwNewLong);

        [DllImport(PresentationNativeDll, EntryPoint = "SetWindowLongPtrWrapper", CharSet = CharSet.Auto)]
        public static extern IntPtr SetWindowLongPtr(HandleRef hWnd, int nIndex, IntPtr dwNewLong);

        [DllImport(PresentationNativeDll, EntryPoint = "SetWindowLongPtrWrapper", CharSet = CharSet.Auto)]
        public static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [DllImport(PresentationNativeDll, EntryPoint = "SetWindowLongPtrWrapper", CharSet = CharSet.Auto, SetLastError =
true)]
        public static extern IntPtr SetWindowLongPtrWndProc(HandleRef hWnd, int nIndex, NativeMethods.WndProc dwNewLong);

#endif

        [DllImport(PresentationNativeDll, EntryPoint = "LsDisableSpecialCharacterLigature")]
        public static extern void LsDisableSpecialCharacterLigature(bool fDisable);
#endif
}
}
