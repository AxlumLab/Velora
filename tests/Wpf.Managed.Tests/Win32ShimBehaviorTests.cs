using System.Runtime.InteropServices;
using Velora.Compat.Win32;
using Xunit;

namespace Wpf.Managed.Tests;

public sealed class Win32ShimBehaviorTests
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct OsVersionInfoW
    {
        public uint dwOSVersionInfoSize;
        public uint dwMajorVersion;
        public uint dwMinorVersion;
        public uint dwBuildNumber;
        public uint dwPlatformId;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szCSDVersion;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Margins
    {
        public int cxLeftWidth;
        public int cxRightWidth;
        public int cyTopHeight;
        public int cyBottomHeight;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int left;
        public int top;
        public int right;
        public int bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public uint cbSize;
        public NativeRect rcMonitor;
        public NativeRect rcWork;
        public uint dwFlags;
    }

    [DllImport("ntdll.dll", ExactSpelling = true)]
    private static extern int RtlGetVersion(ref OsVersionInfoW versionInfo);

    [DllImport("dwmapi.dll", ExactSpelling = true)]
    private static extern int DwmIsCompositionEnabled(out int enabled);

    [DllImport("dwmapi.dll", ExactSpelling = true)]
    private static extern int DwmExtendFrameIntoClientArea(nint hwnd, ref Margins margins);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern uint GetDpiForWindow(nint hwnd);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern int GetSystemMetrics(int nIndex);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern nint MonitorFromWindow(nint hwnd, uint dwFlags);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern int GetMonitorInfoW(nint hMonitor, ref MonitorInfo lpmi);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern nint SetWindowLongPtrW(nint hwnd, int nIndex, nint dwNewLong);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern nint GetWindowLongPtrW(nint hwnd, int nIndex);

    [DllImport("gdi32.dll", ExactSpelling = true)]
    private static extern int GetDeviceCaps(nint hdc, int index);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern int GetMonitorInfo(nint hMonitor, ref MonitorInfo lpmi);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern nint GetActiveWindow();

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern int GetCurrentPackageFullName(ref int packageFullNameLength, nint packageFullName);

    [Fact]
    public void Win32PInvokes_ResolveThroughShimOnNonWindows_AndReturnExpectedValues()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        Win32DllImportInterceptor.Install();

        var osInfo = new OsVersionInfoW { dwOSVersionInfoSize = (uint)Marshal.SizeOf<OsVersionInfoW>() };
        Assert.Equal(0, RtlGetVersion(ref osInfo));
        Assert.Equal(10u, osInfo.dwMajorVersion);
        Assert.Equal(0u, osInfo.dwMinorVersion);
        Assert.Equal(22621u, osInfo.dwBuildNumber);
        Assert.Equal(2u, osInfo.dwPlatformId);

        Assert.Equal(0, DwmIsCompositionEnabled(out var enabled));
        Assert.Equal(1, enabled);

        var margins = new Margins { cxLeftWidth = 0, cxRightWidth = 0, cyTopHeight = 1, cyBottomHeight = 0 };
        Assert.Equal(0, DwmExtendFrameIntoClientArea(new nint(0x1234), ref margins));

        Assert.Equal(96u, GetDpiForWindow(new nint(0x1234)));
        Assert.Equal(1920, GetSystemMetrics(0));
        Assert.Equal(1080, GetSystemMetrics(1));

        var hMon = MonitorFromWindow(new nint(0x1234), 2);
        Assert.NotEqual(nint.Zero, hMon);
        var mi = new MonitorInfo { cbSize = (uint)Marshal.SizeOf<MonitorInfo>() };
        Assert.Equal(1, GetMonitorInfoW(hMon, ref mi));
        Assert.Equal(1920, mi.rcMonitor.right);
        Assert.Equal(1080, mi.rcMonitor.bottom);

        var hwnd = new nint(0x7788);
        Assert.Equal(nint.Zero, SetWindowLongPtrW(hwnd, -16, new nint(0x00CF0000)));
        Assert.Equal(new nint(0x00CF0000), GetWindowLongPtrW(hwnd, -16));

        Assert.Equal(96, GetDeviceCaps(new nint(1), 88));
        Assert.Equal(32, GetDeviceCaps(new nint(1), 12));

        var miAlias = new MonitorInfo { cbSize = (uint)Marshal.SizeOf<MonitorInfo>() };
        Assert.Equal(1, GetMonitorInfo(hMon, ref miAlias));
        Assert.Equal(1920, miAlias.rcMonitor.right);

        Assert.Equal(nint.Zero, GetActiveWindow());
        var pkgLen = 0;
        Assert.Equal(15700, GetCurrentPackageFullName(ref pkgLen, nint.Zero));
    }
}
