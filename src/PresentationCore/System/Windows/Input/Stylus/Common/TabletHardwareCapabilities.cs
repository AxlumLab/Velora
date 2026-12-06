// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

[Flags]
[Serializable]
public enum TabletHardwareCapabilities
{
    None = 0x0,

    Integrated = 0x1,

    StylusMustTouch = 0x2,

    HardProximity = 0x4,

    StylusHasPhysicalIds = 0x8,

    SupportsPressure = 0x40000000 //bit 31
}