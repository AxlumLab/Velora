// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows;
using MS.Utility;
using PROCESS_DPI_AWARENESS = MS.Win32.NativeMethods.PROCESS_DPI_AWARENESS;

namespace MS.Internal;

internal static partial class DpiUtil
{
    internal const double DefaultPixelsPerInch = 96.0d;

    internal static DpiAwarenessContextHandle GetDpiAwarenessContext(IntPtr hWnd)
    {
        return DpiAwarenessContextHelper.GetDpiAwarenessContext(hWnd);
    }

    internal static PROCESS_DPI_AWARENESS GetProcessDpiAwareness(IntPtr hWnd)
    {
        return ProcessDpiAwarenessHelper.GetProcessDpiAwareness(hWnd);
    }

    internal static DpiAwarenessContextValue GetProcessDpiAwarenessContextValue(IntPtr hWnd)
    {
        var dpiAwarenessContext = ProcessDpiAwarenessHelper.GetProcessDpiAwareness(hWnd);
        return (DpiAwarenessContextValue)DpiAwarenessContextHelper.GetProcessDpiAwarenessContext(dpiAwarenessContext);
    }


    internal static PROCESS_DPI_AWARENESS GetLegacyProcessDpiAwareness()
    {
        return ProcessDpiAwarenessHelper.GetLegacyProcessDpiAwareness();
    }

    internal static DpiScale2 GetSystemDpi()
    {
        return SystemDpiHelper.GetSystemDpi();
    }

    internal static DpiScale2 GetSystemDpiFromUIElementCache()
    {
        return SystemDpiHelper.GetSystemDpiFromUIElementCache();
    }

    internal static void UpdateUIElementCacheForSystemDpi(DpiScale2 systemDpiScale)
    {
        SystemDpiHelper.UpdateUIElementCacheForSystemDpi(systemDpiScale);
    }

    internal static DpiScale2 GetWindowDpi(IntPtr hWnd, bool fallbackToNearestMonitorHeuristic)
    {
        return WindowDpiScaleHelper.GetWindowDpi(hWnd, fallbackToNearestMonitorHeuristic);
    }

    internal static HwndDpiInfo GetExtendedDpiInfoForWindow(IntPtr hWnd, bool fallbackToNearestMonitorHeuristic)
    {
        return new HwndDpiInfo(hWnd, fallbackToNearestMonitorHeuristic);
    }

    internal static HwndDpiInfo GetExtendedDpiInfoForWindow(IntPtr hWnd)
    {
        return GetExtendedDpiInfoForWindow(hWnd, true);
    }

    internal static IDisposable WithDpiAwarenessContext(DpiAwarenessContextValue dpiAwarenessContext)
    {
        return new DpiAwarenessScope(dpiAwarenessContext);
    }

    internal static DpiFlags UpdateDpiScalesAndGetIndex(double pixelsPerInchX, double pixelsPerInchY)
    {
        lock (UIElement.DpiLock)
        {
            bool dpiScaleFlag1, dpiScaleFlag2;
            var index = 0;
            var sizeOfList = UIElement.DpiScaleXValues.Count;
            for (index = 0; index < sizeOfList; index++)
                // We have found a match.
                if (UIElement.DpiScaleXValues[index] == pixelsPerInchX / DefaultPixelsPerInch &&
                    UIElement.DpiScaleYValues[index] == pixelsPerInchY / DefaultPixelsPerInch)
                    break;

            // Didn't find a match, add to the end of the list
            if (index == sizeOfList)
            {
                UIElement.DpiScaleXValues.Add(pixelsPerInchX / DefaultPixelsPerInch);
                UIElement.DpiScaleYValues.Add(pixelsPerInchY / DefaultPixelsPerInch);
            }

            // Since we only have 2 bits to spare in VisualFlags, we use the first 3 possible
            // values to directly map the index to the array. If the index is >= 3, we set both flags
            // to true, and store the actual index in an UncommonField on the Visual

            if (index < 3)
            {
                dpiScaleFlag1 = (index & 0x1) != 0;
                dpiScaleFlag2 = (index & 0x2) != 0;
            }
            else
            {
                dpiScaleFlag1 = dpiScaleFlag2 = true;
            }

            return new DpiFlags(dpiScaleFlag1, dpiScaleFlag2, index);
        }
    }
}