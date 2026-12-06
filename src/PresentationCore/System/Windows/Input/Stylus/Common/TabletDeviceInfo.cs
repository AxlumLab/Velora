// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.ObjectModel;
using MS.Win32.Penimc;

namespace System.Windows.Input;

internal struct TabletDeviceSizeInfo
{
    public Size TabletSize;
    public Size ScreenSize;

    // Constructor
    internal TabletDeviceSizeInfo(Size tabletSize, Size screenSize)
    {
        TabletSize = tabletSize;
        ScreenSize = screenSize;
    }
}

internal class TabletDeviceInfo
{
    public TabletDeviceType DeviceType;
    public TabletHardwareCapabilities HardwareCapabilities;
    public int Id;
    public string Name;
    public IPimcTablet3 PimcTablet;
    public string PlugAndPlayId;
    public int PressureIndex;
    public TabletDeviceSizeInfo SizeInfo;
    public StylusDeviceInfo[] StylusDevicesInfo;
    public ReadOnlyCollection<StylusPointProperty> StylusPointProperties;

    public uint WispTabletKey { get; set; }
}