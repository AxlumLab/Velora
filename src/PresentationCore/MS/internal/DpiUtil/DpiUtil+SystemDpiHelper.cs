// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Runtime.InteropServices;
using System.Windows;
using MS.Win32;

namespace MS.Internal;

internal static partial class DpiUtil
{
    private static class SystemDpiHelper
    {
        private static bool IsGetDpiForSystemFunctionAvailable { get; set; } = true;

        internal static DpiScale2 GetSystemDpi()
        {
            if (IsGetDpiForSystemFunctionAvailable)
                try
                {
                    return GetDpiForSystem();
                }
                catch (Exception e) when (e is EntryPointNotFoundException or MissingMethodException
                                              or DllNotFoundException)
                {
                    IsGetDpiForSystemFunctionAvailable = false;
                }

            return GetSystemDpiFromDeviceCaps();
        }

        internal static DpiScale2 GetSystemDpiFromUIElementCache()
        {
            lock (UIElement.DpiLock)
            {
                return new DpiScale2(UIElement.DpiScaleXValues[0], UIElement.DpiScaleYValues[0]);
            }
        }

        internal static void UpdateUIElementCacheForSystemDpi(DpiScale2 systemDpiScale)
        {
            lock (UIElement.DpiLock)
            {
                UIElement.DpiScaleXValues.Insert(0, systemDpiScale.DpiScaleX);
                UIElement.DpiScaleYValues.Insert(0, systemDpiScale.DpiScaleY);
            }
        }

        private static DpiScale2 GetDpiForSystem()
        {
            var dpi = SafeNativeMethods.GetDpiForSystem();
            return DpiScale2.FromPixelsPerInch(dpi, dpi);
        }

        private static DpiScale2 GetSystemDpiFromDeviceCaps()
        {
            HandleRef hWndDesktop = new(IntPtr.Zero, IntPtr.Zero);
            HandleRef hDC = new(IntPtr.Zero, UnsafeNativeMethods.GetDC(hWndDesktop));
            if (hDC.Handle == IntPtr.Zero) return null;

            try
            {
                int ppiX = UnsafeNativeMethods.GetDeviceCaps(hDC, NativeMethods.LOGPIXELSX);
                int ppiY = UnsafeNativeMethods.GetDeviceCaps(hDC, NativeMethods.LOGPIXELSY);

                return DpiScale2.FromPixelsPerInch(ppiX, ppiY);
            }
            finally
            {
                UnsafeNativeMethods.ReleaseDC(hWndDesktop, hDC);
            }
        }
    }
}