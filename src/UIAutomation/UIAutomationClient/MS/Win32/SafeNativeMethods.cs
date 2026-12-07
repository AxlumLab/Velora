// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Safe P/Invokes used by UIAutomation
//


using System.Runtime.InteropServices;
using System;
using System.Text;

namespace MS.Win32
{
    // This class *MUST* be internal for security purposes
    internal static class SafeNativeMethods
    {
        public static int GetWindowThreadProcessId( NativeMethods.HWND hWnd, out int lpdwProcessId){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: SafeNativeMethods.cs::GetWindowThreadProcessId"); }
        //
        // GetSystemMetrics
        //

        public const int SM_CXMAXTRACK          = 59;
        public const int SM_CYMAXTRACK          = 60;
        public const int SM_XVIRTUALSCREEN      = 76;
        public const int SM_YVIRTUALSCREEN      = 77;
        public const int SM_CXVIRTUALSCREEN     = 78;
        public const int SM_CYVIRTUALSCREEN     = 79;
        public const int SM_SWAPBUTTON          = 23;

        public const int SM_CXHSCROLL           = 21;
        public const int SM_CYHSCROLL           = 3;
        public static int GetSystemMetrics(int metric){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: SafeNativeMethods.cs::GetSystemMetrics"); }


        //
        // GetGUIThreadInfo
        //

        public const int GUI_CARETBLINKING   = 0x00000001;
        public const int GUI_INMOVESIZE      = 0x00000002;
        public const int GUI_INMENUMODE      = 0x00000004;
        public const int GUI_SYSTEMMENUMODE  = 0x00000008;
        public const int GUI_POPUPMENUMODE   = 0x00000010;

        [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)]
        public struct GUITHREADINFO
        {
            public int      cbSize;
            public int      dwFlags;
            public NativeMethods.HWND     hwndActive;
            public NativeMethods.HWND     hwndFocus;
            public NativeMethods.HWND     hwndCapture;
            public NativeMethods.HWND     hwndMenuOwner;
            public NativeMethods.HWND     hwndMoveSize;
            public NativeMethods.HWND     hwndCaret;
            public NativeMethods.RECT     rc;
        }
        public static bool GetGUIThreadInfo(int idThread, ref GUITHREADINFO guiThreadInfo){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: SafeNativeMethods.cs::GetGUIThreadInfo"); }


        //
        // Window style information
        //

        public const int GWL_HINSTANCE  = -6;
        public const int GWL_ID         = -12;
        public const int GWL_STYLE      = -16;
        public const int GWL_EXSTYLE    = -20;

        public const int WS_MINIMIZE               = 0x20000000;
        public const int WS_MAXIMIZE               = 0x01000000;
        public const int WS_THICKFRAME             = 0x00040000;
        public const int WS_SYSMENU                = 0x00080000;
        public const int WS_BORDER                 = 0x00800000;
        public const int WS_DLGFRAME               = 0x00400000;
        public const int WS_CAPTION                = 0x00C00000;
        public const int WS_MINIMIZEBOX            = 0x00020000;
        public const int WS_MAXIMIZEBOX            = 0x00010000;
        public const int WS_DISABLED               = 0x08000000;
        public const int WS_CHILD                  = 0x40000000;
        public const int WS_POPUP                  = unchecked((int)0x80000000);

        public const int WS_EX_DLGMODALFRAME       = 0x00000001;
        public const int WS_EX_TOPMOST             = 0x00000008;
        public const int WS_EX_TRANSPARENT         = 0x00000020;
        public const int WS_EX_MDICHILD            = 0x00000040;
        public const int WS_EX_TOOLWINDOW          = 0x00000080;
        public const int WS_EX_APPWINDOW           = 0x00040000;
        public const int WS_EX_LAYERED             = 0x00080000;


        //
        // Window navigation
        //

        public const int GA_PARENT = 1;
        public const int GA_ROOT = 2;
        public static NativeMethods.HWND GetAncestor( NativeMethods.HWND hwnd, int gaFlags ){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: SafeNativeMethods.cs::GetAncestor"); }
        public const int GW_HWNDFIRST    = 0;
        public const int GW_HWNDLAST     = 1;
        public const int GW_HWNDNEXT     = 2;
        public const int GW_HWNDPREV     = 3;
        public const int GW_OWNER        = 4;
        public const int GW_CHILD        = 5;
        public static NativeMethods.HWND GetDesktopWindow(){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: SafeNativeMethods.cs::GetDesktopWindow"); }        public static bool EnumThreadWindows(int dwThreadId, EnumThreadWndProc enumThreadWndProc, IntPtr lParam){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: SafeNativeMethods.cs::EnumThreadWindows"); }
        // the delegate passed to USER for receiving an EnumThreadWndProc
        public delegate bool EnumThreadWndProc( NativeMethods.HWND hwnd, NativeMethods.HWND lParam);
        public static bool GetClientRect( NativeMethods.HWND hwnd, out NativeMethods.RECT rc ){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: SafeNativeMethods.cs::GetClientRect"); }        public static bool GetWindowRect( NativeMethods.HWND hwnd, out NativeMethods.RECT rc ){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: SafeNativeMethods.cs::GetWindowRect"); }        public static bool IsWindow( NativeMethods.HWND hwnd ){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: SafeNativeMethods.cs::IsWindow"); }        public static bool IsWindowEnabled( NativeMethods.HWND hwnd ){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: SafeNativeMethods.cs::IsWindowEnabled"); }        public static bool IsWindowVisible( NativeMethods.HWND hwnd ){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: SafeNativeMethods.cs::IsWindowVisible"); }        public static bool IsIconic(NativeMethods.HWND hwnd){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: SafeNativeMethods.cs::IsIconic"); }        public static int GetClassName( NativeMethods.HWND hWnd, StringBuilder classname, int nMax ){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: SafeNativeMethods.cs::GetClassName"); }        public static int RealGetWindowClass( NativeMethods.HWND hWnd, StringBuilder classname, int nMax ){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: SafeNativeMethods.cs::RealGetWindowClass"); }        internal static bool IsChild( NativeMethods.HWND parent, NativeMethods.HWND child ){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: SafeNativeMethods.cs::IsChild"); }
        public const int DWMWA_CLOAKED = 14;
        internal static int DwmGetWindowAttribute(
            NativeMethods.HWND hwnd,
            int dwAttributeToGet, //DWMWA_* values
            ref int pvAttributeValue,
            int cbAttribute){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: SafeNativeMethods.cs::DwmGetWindowAttribute"); }        internal static IntPtr CreateRectRgn(int left, int top, int right, int bottom){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: SafeNativeMethods.cs::CreateRectRgn"); }        internal static int GetWindowRgn(IntPtr hwnd, IntPtr hrgn){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: SafeNativeMethods.cs::GetWindowRgn"); }        internal static bool PtInRegion(IntPtr hrgn, int x, int y){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: SafeNativeMethods.cs::PtInRegion"); }
        internal const int COMPLEXREGION = 3;
        public static short GlobalAddAtom( string lpString ){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: SafeNativeMethods.cs::GlobalAddAtom"); }        public static int GetModuleFileNameEx(MS.Internal.Automation.SafeProcessHandle hProcess, IntPtr hModule, StringBuilder buffer, int length){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: SafeNativeMethods.cs::GetModuleFileNameEx"); }
        //
        // Multi monitor function
        //
        public const int MONITOR_DEFAULTTONULL    = 0x00000000;
        public static IntPtr MonitorFromRect( ref NativeMethods.RECT rect, int dwFlags ){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: SafeNativeMethods.cs::MonitorFromRect"); }        public static bool PhysicalToLogicalPoint(NativeMethods.HWND hwnd, ref NativeMethods.POINT pt){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: SafeNativeMethods.cs::PhysicalToLogicalPoint"); }        public static uint GetTickCount(){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: SafeNativeMethods.cs::GetTickCount"); }
    }
}
