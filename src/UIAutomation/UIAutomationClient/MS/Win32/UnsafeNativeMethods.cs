// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Unsafe P/Invokes used by UIAutomation
//

using System;
using System.Runtime.InteropServices;
using System.Text;
using Accessibility;

namespace MS.Win32
{
    // This class *MUST* be internal for security purposes
    internal static class UnsafeNativeMethods
    {
        public static readonly IntPtr INVALID_HANDLE_VALUE = new IntPtr(-1);
        public static bool CloseHandle(IntPtr handle){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: UnsafeNativeMethods.cs::CloseHandle"); }

        //
        // OpenProcess
        //

        public const int PROCESS_VM_READ = 0x0010;
        public const int PROCESS_DUP_HANDLE = 0x0040;
        public const int PROCESS_QUERY_INFORMATION = 0x0400;
        public static IntPtr OpenProcess( int dwDesiredAccess, bool fInherit, int dwProcessId ){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: UnsafeNativeMethods.cs::OpenProcess"); }
        //
        // SendInput related
        //

        public const int VK_SHIFT    = 0x10;
        public const int VK_CONTROL  = 0x11;
        public const int VK_MENU     = 0x12;

        public const int KEYEVENTF_EXTENDEDKEY = 0x0001;
        public const int KEYEVENTF_KEYUP       = 0x0002;
        public const int KEYEVENTF_UNICODE     = 0x0004;
        public const int KEYEVENTF_SCANCODE    = 0x0008;

        public const int MOUSEEVENTF_VIRTUALDESK = 0x4000;

        [StructLayout(LayoutKind.Sequential)]
            public struct INPUT
        {
            public int    type;
            public INPUTUNION    union;
        };

        [StructLayout(LayoutKind.Explicit)]
            public struct INPUTUNION
        {
            [FieldOffset(0)] public MOUSEINPUT mouseInput;
            [FieldOffset(0)] public KEYBDINPUT keyboardInput;
        };

        [StructLayout(LayoutKind.Sequential)]
            public struct MOUSEINPUT
        {
            public int    dx;
            public int    dy;
            public int    mouseData;
            public int    dwFlags;
            public int    time;
            public IntPtr dwExtraInfo;
        };

        [StructLayout(LayoutKind.Sequential)]
            public struct KEYBDINPUT
        {
            public short  wVk;
            public short  wScan;
            public int    dwFlags;
            public int    time;
            public IntPtr dwExtraInfo;
        };

        public const int INPUT_MOUSE             = 0;
        public const int INPUT_KEYBOARD          = 1;
        public static int SendInput( int nInputs, ref INPUT mi, int cbSize ){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: UnsafeNativeMethods.cs::SendInput"); }        public static int MapVirtualKey(int nVirtKey, int nMapType){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: UnsafeNativeMethods.cs::MapVirtualKey"); }        public static short GetAsyncKeyState(int nVirtKey){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: UnsafeNativeMethods.cs::GetAsyncKeyState"); }        public static bool RegisterHotKey( NativeMethods.HWND hWnd, int id, int fsModifiers, int vk ){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: UnsafeNativeMethods.cs::RegisterHotKey"); }        public static bool UnregisterHotKey( NativeMethods.HWND hWnd, int id ){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: UnsafeNativeMethods.cs::UnregisterHotKey"); }        public static void SwitchToThisWindow(NativeMethods.HWND hwnd, bool fAltTab){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: UnsafeNativeMethods.cs::SwitchToThisWindow"); }
        //
        // IAccessible / OLEACC / WinEvents
        //

        public const int CHILDID_SELF             = 0;
        public const int STATE_SYSTEM_UNAVAILABLE = 0x00000001;
        public const int STATE_SYSTEM_FOCUSED     = 0x00000004;
        public const int OBJID_CARET              = -8;
        public const int OBJID_CLIENT             = -4;
        public const int OBJID_MENU               = -3;
        public const int OBJID_SYSMENU            = -1;
        public const int OBJID_WINDOW             =  0;
        public static int AccessibleObjectFromEvent (
            IntPtr hwnd,
            int idObject,
            int idChild,
            ref IAccessible ppvObject,
            ref Object varChild ){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: UnsafeNativeMethods.cs::AccessibleObjectFromEvent"); }        public static int WindowFromAccessibleObject ( IAccessible acc, ref IntPtr hwnd ){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: UnsafeNativeMethods.cs::WindowFromAccessibleObject"); }        internal static IntPtr GetProcessHandleFromHwnd(IntPtr hwnd){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: UnsafeNativeMethods.cs::GetProcessHandleFromHwnd"); }        internal static IntPtr SetWinEventHook(int eventMin, int eventMax, IntPtr hmodWinEventProc, NativeMethods.WinEventProcDef WinEventReentrancyFilter, uint idProcess, uint idThread, int dwFlags){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: UnsafeNativeMethods.cs::SetWinEventHook"); }        internal static bool UnhookWinEvent(IntPtr winEventHook){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: UnsafeNativeMethods.cs::UnhookWinEvent"); }
        private struct POINT
        {
            public int x;
            public int y;

            public POINT(int x, int y)
            {
                this.x = x;
                this.y = y;
            }
        }
        private static IntPtr IntWindowFromPoint(POINT pt){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: UnsafeNativeMethods.cs::IntWindowFromPoint"); }        private static IntPtr IntWindowFromPhysicalPoint(POINT pt){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: UnsafeNativeMethods.cs::IntWindowFromPhysicalPoint"); }
        public static IntPtr WindowFromPhysicalPoint(int x, int y)
        {
            POINT ps = new POINT(x, y);
            if (System.Environment.OSVersion.Version.Major >= 6)
                return IntWindowFromPhysicalPoint(ps);
            else
                return IntWindowFromPoint(ps);
        }

        //
        // SendMessage and related
        //

        public const int SMTO_ABORTIFHUNG = 2;
        public static IntPtr SendMessageTimeout(
            NativeMethods.HWND hwnd, int Msg, IntPtr wParam, IntPtr lParam, int flags, int uTimeout, out IntPtr pResult ){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: UnsafeNativeMethods.cs::SendMessageTimeout"); }        public static IntPtr SendMessageTimeout(
            NativeMethods.HWND hwnd, int Msg, IntPtr wParam, ref MINMAXINFO lParam, int flags, int uTimeout, out IntPtr pResult ){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: UnsafeNativeMethods.cs::SendMessageTimeout"); }        public static IntPtr SendMessageTimeout(
            NativeMethods.HWND hwnd, int Msg, IntPtr wParam, StringBuilder lParam, int flags, int uTimeout, out IntPtr pResult){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: UnsafeNativeMethods.cs::SendMessageTimeout"); }

        public const int PM_REMOVE             = 0x0001;

        [StructLayout(LayoutKind.Sequential)]
        public struct MSG
        {
            public NativeMethods.HWND     hwnd;
            public int      message;
            public IntPtr   wParam;
            public IntPtr   lParam;
            public int      time;
            public int      pt_x;
            public int      pt_y;
        }
        public static int GetMessage(
            ref MSG msg, NativeMethods.HWND hwnd, int nMsgFilterMin, int nMsgFilterMax){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: UnsafeNativeMethods.cs::GetMessage"); }        public static bool PeekMessage(
            ref MSG msg, NativeMethods.HWND hwnd, int nMsgFilterMin, int nMsgFilterMax, int wRemoveMsg){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: UnsafeNativeMethods.cs::PeekMessage"); }        public static bool TranslateMessage(
            ref MSG msg){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: UnsafeNativeMethods.cs::TranslateMessage"); }        public static IntPtr DispatchMessage(
            ref MSG msg){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: UnsafeNativeMethods.cs::DispatchMessage"); }        public static bool PostMessage(
            NativeMethods.HWND hWnd, int nMsg, IntPtr wParam, IntPtr lParam){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: UnsafeNativeMethods.cs::PostMessage"); }

        //
        //  Messages and related structs / constants
        //

        public const int WM_NULL                = 0x0000;
        public const int WM_GETTEXT             = 0x000D;
        public const int WM_GETTEXTLENGTH       = 0x000E;
        public const int WM_QUIT                = 0x0012;
        public const int WM_GETMINMAXINFO       = 0x0024;

            [StructLayout(LayoutKind.Sequential)]
            public struct MINMAXINFO
            {
                public NativeMethods.POINT ptReserved;
                public NativeMethods.POINT ptMaxSize;
                public NativeMethods.POINT ptMaxPosition;
                public NativeMethods.POINT ptMinTrackSize;
                public NativeMethods.POINT ptMaxTrackSize;
            };

        public const int WM_GETOBJECT           = 0x003D;

        public const int WM_NCHITTEST           = 0x0084;

        public static readonly IntPtr HTTRANSPARENT = new IntPtr(-1);
        public static readonly IntPtr HTCLIENT = new IntPtr(1);

        public const int WM_SYSCOMMAND          = 0x0112;
        public const int WM_MDIACTIVATE         = 0x0222;

        public const int SC_SIZE                = 0xF000;
        public const int SC_MOVE                = 0xF010;
        public const int SC_MINIMIZE            = 0xF020;
        public const int SC_MAXIMIZE            = 0xF030;
        public const int SC_CLOSE               = 0xF060;
        public const int SC_RESTORE             = 0xF120;

        public const int WM_HOTKEY              = 0x0312;

        public const int LB_GETCURSEL = 0x0188;


        //
        // MsgWaitForMultipleObjects...
        //

        public const int QS_KEY = 0x0001,
            QS_MOUSEMOVE = 0x0002,
            QS_MOUSEBUTTON = 0x0004,
            QS_POSTMESSAGE = 0x0008,
            QS_TIMER = 0x0010,
            QS_PAINT = 0x0020,
            QS_SENDMESSAGE = 0x0040,
            QS_HOTKEY = 0x0080,
            QS_ALLPOSTMESSAGE = 0x0100,
            QS_MOUSE = QS_MOUSEMOVE | QS_MOUSEBUTTON,
            QS_INPUT = QS_MOUSE | QS_KEY,
            QS_ALLEVENTS = QS_INPUT | QS_POSTMESSAGE | QS_TIMER | QS_PAINT | QS_HOTKEY,
            QS_ALLINPUT = QS_INPUT | QS_POSTMESSAGE | QS_TIMER | QS_PAINT | QS_HOTKEY | QS_SENDMESSAGE;

        public const int INFINITE = unchecked((int)0xFFFFFFFF);
        public static int MsgWaitForMultipleObjects(int nCount, IntPtr[] handles, bool fWaitAll, int dwMilliseconds, int dwWakeMask){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: UnsafeNativeMethods.cs::MsgWaitForMultipleObjects"); }
        public const int WAIT_FAILED = unchecked((int)0xFFFFFFFF);
        public const int WAIT_TIMEOUT = 0x00000102;

        //
        // Window Placement
        //

        public const int WPF_SETMINPOSITION = 0x0001;
        public const int SW_RESTORE = 0x0009;
        public const int SWP_NOACTIVATE = 0x0010;

        [StructLayout(LayoutKind.Sequential)]
        public struct WINDOWPLACEMENT
        {
            public int  length;
            public int  flags;
            public int  showCmd;
            public NativeMethods.POINT ptMinPosition;
            public NativeMethods.POINT ptMaxPosition;
            public NativeMethods.RECT  rcNormalPosition;
        };
        public static bool SetWindowPlacement( NativeMethods.HWND hwnd, ref WINDOWPLACEMENT wp ){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: UnsafeNativeMethods.cs::SetWindowPlacement"); }        public static bool GetWindowPlacement( NativeMethods.HWND hwnd, ref WINDOWPLACEMENT wp ){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: UnsafeNativeMethods.cs::GetWindowPlacement"); }

        public const int SWP_NOSIZE = 0x0001;
        public const int SWP_NOZORDER = 0x0004;
        internal static bool SetWindowPos(NativeMethods.HWND hWnd, NativeMethods.HWND hWndInsertAfter, int x, int y, int cx, int cy, int flags){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: UnsafeNativeMethods.cs::SetWindowPos"); }        internal static int GetMenuState(IntPtr hMenu, int uId, int uFlags){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: UnsafeNativeMethods.cs::GetMenuState"); }
        internal const int MF_BYCOMMAND = 0x00000000;
        internal const int MF_BYPOSITION = 0x00000400;

        internal const int MF_GRAYED = 0x00000001;
        internal const int MF_DISABLED = 0x00000002;

        [StructLayout(LayoutKind.Sequential)]
        internal struct MENUBARINFO
        {
            internal int cbSize;
            internal NativeMethods.RECT rcBar;
            internal IntPtr hMenu;
            internal NativeMethods.HWND hwndMenu;
            internal int focusFlags;
        }
        internal static bool DeleteObject(IntPtr hrgn){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: UnsafeNativeMethods.cs::DeleteObject"); }        internal static IntPtr GetProp(IntPtr hwnd, string name){ throw new global::System.PlatformNotSupportedException("Velora native implementation pending: UnsafeNativeMethods.cs::GetProp"); }
    }
}
