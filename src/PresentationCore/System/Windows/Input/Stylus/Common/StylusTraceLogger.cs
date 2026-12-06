// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using System.Diagnostics.Tracing;
using System.Runtime.CompilerServices;
using MS.Internal.Telemetry.PresentationCore;

namespace System.Windows.Input.Tracing;

internal static class StylusTraceLogger
{
    private const string StartupEventTag = "StylusStartup";

    private const string ShutdownEventTag = "StylusShutdown";

    private const string StatisticsTag = "StylusStatistics";

    private const string ErrorTag = "StylusError";

    private const string DeviceConnectTag = "StylusConnect";

    private const string DeviceDisconnectTag = "StylusDisconnect";

    private const string ReentrancyTag = "StylusReentrancy";

    private const string ReentrancyRetryLimitTag = "StylusReentrancyRetryLimitReached";


    internal static void LogStartup()
    {
        Log(StartupEventTag);
    }

    internal static void LogStatistics(StylusStatistics stylusData)
    {
        Requires<ArgumentNullException>(stylusData != null);

        Log(StatisticsTag, stylusData);
    }

    internal static void LogReentrancyRetryLimitReached()
    {
        Log(ReentrancyRetryLimitTag);
    }

    internal static void LogError(string error)
    {
        Requires<ArgumentNullException>(error != null);

        Log(ErrorTag, new StylusErrorEventData { Error = error });
    }

    internal static void LogDeviceConnect(StylusDeviceInfo deviceInfo)
    {
        Requires<ArgumentNullException>(deviceInfo != null);

        Log(DeviceConnectTag, deviceInfo);
    }

    internal static void LogDeviceDisconnect(int deviceId)
    {
        Log(DeviceDisconnectTag, new StylusDisconnectInfo { Id = deviceId });
    }

    internal static void LogReentrancy([CallerMemberName] string functionName = "")
    {
        Log(ReentrancyTag, new ReentrancyEvent { FunctionName = functionName });
    }

    internal static void LogShutdown()
    {
        Log(ShutdownEventTag);
    }


    private static void Requires<T>(bool condition)
        where T : Exception, new()
    {
        if (!condition) throw new T();
    }

    private static void Log(string tag)
    {
        var logger = TraceLoggingProvider.GetProvider();
        logger?.Write(tag, TelemetryEventSource.MeasuresOptions());
    }

    private static void Log<T>(string tag, T data = null)
        where T : class
    {
        var logger = TraceLoggingProvider.GetProvider();
        logger?.Write(tag, TelemetryEventSource.MeasuresOptions(), data);
    }

    [Flags]
    internal enum FeatureFlags
    {
        None = 0x00000000,

        CustomTouchDeviceUsed = 0x00000001,

        StylusPluginsUsed = 0x00000002,

        FlickScrollingUsed = 0x00000004,

        PointerStackEnabled = 0x10000000,

        WispStackEnabled = 0x20000000
    }


    [EventData]
    internal class StylusStatistics
    {
        public FeatureFlags FeaturesUsed { get; set; } = FeatureFlags.None;
    }

    [EventData]
    internal class ReentrancyEvent
    {
        public string FunctionName { get; set; } = string.Empty;
    }

    [EventData]
    internal class StylusSize
    {
        public StylusSize(Size size)
        {
            Width = size.Width;
            Height = size.Height;
        }

        public double Width { get; set; } = double.NaN;
        public double Height { get; set; } = double.NaN;
    }

    [EventData]
    internal class StylusDeviceInfo
    {
        public StylusDeviceInfo(int id, string name, string pnpId, TabletHardwareCapabilities capabilities,
            Size tabletSize, Size screenSize, TabletDeviceType deviceType, int maxContacts)
        {
            Id = id;
            Name = name;
            PlugAndPlayId = pnpId;
            Capabilities = capabilities.ToString("F");
            TabletSize = new StylusSize(tabletSize);
            ScreenSize = new StylusSize(screenSize);
            DeviceType = deviceType.ToString("F");
            MaxContacts = maxContacts;
        }

        public int Id { get; set; }
        public string Name { get; set; }
        public string PlugAndPlayId { get; set; }
        public string Capabilities { get; set; }
        public StylusSize TabletSize { get; set; }
        public StylusSize ScreenSize { get; set; }
        public string DeviceType { get; set; }
        public int MaxContacts { get; set; }
    }

    [EventData]
    internal class StylusDisconnectInfo
    {
        public int Id { get; set; } = -1;
    }

    [EventData]
    internal class StylusErrorEventData
    {
        public string Error { get; set; }
    }
}