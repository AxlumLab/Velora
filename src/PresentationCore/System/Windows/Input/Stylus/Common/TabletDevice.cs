// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.ObjectModel;

namespace System.Windows.Input;

public sealed class TabletDevice : InputDevice
{
    internal TabletDevice(TabletDeviceBase impl)
    {
        ArgumentNullException.ThrowIfNull(impl);

        TabletDeviceImpl = impl;
    }

    internal TabletDeviceBase TabletDeviceImpl { get; set; }


    public override IInputElement Target
    {
        get
        {
            VerifyAccess();
            return TabletDeviceImpl.Target;
        }
    }

    public override PresentationSource ActiveSource
    {
        get
        {
            VerifyAccess();
            return TabletDeviceImpl.ActiveSource;
        }
    }

    public int Id
    {
        get
        {
            VerifyAccess();
            return TabletDeviceImpl.Id;
        }
    }

    public string Name
    {
        get
        {
            VerifyAccess();
            return TabletDeviceImpl.Name;
        }
    }

    public string ProductId
    {
        get
        {
            VerifyAccess();
            return TabletDeviceImpl.ProductId;
        }
    }

    public TabletHardwareCapabilities TabletHardwareCapabilities
    {
        get
        {
            VerifyAccess();
            return TabletDeviceImpl.TabletHardwareCapabilities;
        }
    }

    public ReadOnlyCollection<StylusPointProperty> SupportedStylusPointProperties
    {
        get
        {
            VerifyAccess();
            return TabletDeviceImpl.SupportedStylusPointProperties;
        }
    }

    public TabletDeviceType Type
    {
        get
        {
            VerifyAccess();
            return TabletDeviceImpl.Type;
        }
    }

    public StylusDeviceCollection StylusDevices
    {
        get
        {
            VerifyAccess();
            return TabletDeviceImpl.StylusDevices;
        }
    }

    public override string ToString()
    {
        return TabletDeviceImpl.ToString();
    }


    internal T As<T>()
        where T : TabletDeviceBase
    {
        return TabletDeviceImpl as T;
    }
}