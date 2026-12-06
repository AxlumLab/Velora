// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

public static class Tablet
{
    public static TabletDevice CurrentTabletDevice
    {
        get
        {
            var stylus = Stylus.CurrentStylusDevice;
            if (stylus == null)
                return null;
            return stylus.TabletDevice;
        }
    }

    public static TabletDeviceCollection TabletDevices =>
        // If there is no stylus logic (the stacks are disabled) return an empty collection.
        StylusLogic.CurrentStylusLogic?.TabletDevices ?? TabletDeviceCollection.EmptyTabletDeviceCollection;
}