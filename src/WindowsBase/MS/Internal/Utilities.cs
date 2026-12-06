// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#if !WPF_XPLAT
using Windows.Win32;
using Windows.Win32.Foundation;
#endif

namespace MS.Internal;

internal static class Utilities
{
    private static readonly Version _osVersion = Environment.OSVersion.Version;

    internal static bool IsOSVistaOrNewer => _osVersion >= new Version(6, 0);

    internal static bool IsOSWindows7OrNewer => _osVersion >= new Version(6, 1);

    internal static bool IsOSWindows8OrNewer => _osVersion >= new Version(6, 2);

    internal static bool IsCompositionEnabled
    {
        get
        {
#if WPF_XPLAT
            return false;
#else
            if (!IsOSVistaOrNewer)
            {
                return false;
            }

            PInvoke.DwmIsCompositionEnabled(out BOOL isDesktopCompositionEnabled).ThrowOnFailure();
            return isDesktopCompositionEnabled;
#endif
        }
    }

    internal static void SafeDispose<T>(ref T disposable) where T : IDisposable
    {
        // Dispose can safely be called on an object multiple times.
        IDisposable t = disposable;
        disposable = default;
        t?.Dispose();
    }

    internal static void SafeRelease<T>(ref T comObject) where T : class
    {
        var t = comObject;
        comObject = default;
        if (null != t)
        {
#if !WPF_XPLAT
            Debug.Assert(Marshal.IsComObject(t));
            Marshal.ReleaseComObject(t);
#endif
        }
    }
}