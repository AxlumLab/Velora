// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections.ObjectModel;

namespace System.Windows.Input;

public class StylusDeviceCollection : ReadOnlyCollection<StylusDevice>
{
    internal StylusDeviceCollection(IEnumerable<StylusDeviceBase> styluses)
        : base(new List<StylusDevice>())
    {
        foreach (var stylusDevice in styluses) Items.Add(stylusDevice.StylusDevice);
    }

    internal void Dispose()
    {
        foreach (var stylusDevice in Items) stylusDevice.StylusDeviceImpl.Dispose();
    }

    internal void AddStylusDevice(int index, StylusDeviceBase stylusDevice)
    {
        Items.Insert(index, stylusDevice.StylusDevice); // add it to our list.
    }
}