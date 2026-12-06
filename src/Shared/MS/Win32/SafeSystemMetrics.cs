// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//  File: SafeSystemMetrics.cs
//  This class is copied from the system metrics class in frameworks. The
//  reason it exists is to consolidate all system metric calls through one layer
//  so that maintenance from a security stand point gets easier. We will add
//  mertrics on a need basis. The caching code is removed since the original calls 
//  that were moved here do not rely on caching. If there is a percieved perf. problem
//  we can work on enabling this.

namespace MS.Win32;

internal sealed class SafeSystemMetrics
{
    private SafeSystemMetrics()
    {
    }

#if !PRESENTATION_CORE
    internal static int VirtualScreenWidth
    {
        get
        {
#if WPF_XPLAT
            return 1920;
#else
            return UnsafeNativeMethods.GetSystemMetrics(SM.CXVIRTUALSCREEN);
#endif
        }
    }

    internal static int VirtualScreenHeight
    {
        get
        {
#if WPF_XPLAT
            return 1080;
#else
            return UnsafeNativeMethods.GetSystemMetrics(SM.CYVIRTUALSCREEN);
#endif
        }
    }
#endif //end !PRESENTATIONCORE

    internal static int DoubleClickDeltaX
    {
        get
        {
#if WPF_XPLAT
            return 4;
#else
            return UnsafeNativeMethods.GetSystemMetrics(SM.CXDOUBLECLK);
#endif
        }
    }

    internal static int DoubleClickDeltaY
    {
        get
        {
#if WPF_XPLAT
            return 4;
#else
            return UnsafeNativeMethods.GetSystemMetrics(SM.CYDOUBLECLK);
#endif
        }
    }


    internal static int DragDeltaX
    {
        get
        {
#if WPF_XPLAT
            return 4;
#else
            return UnsafeNativeMethods.GetSystemMetrics(SM.CXDRAG);
#endif
        }
    }

    internal static int DragDeltaY
    {
        get
        {
#if WPF_XPLAT
            return 4;
#else
            return UnsafeNativeMethods.GetSystemMetrics(SM.CYDRAG);
#endif
        }
    }

    internal static bool IsImmEnabled
    {
        get
        {
#if WPF_XPLAT
            return false;
#else
            return  (UnsafeNativeMethods.GetSystemMetrics(SM.IMMENABLED) != 0);
#endif
        }
    }
}