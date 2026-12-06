// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

public class StylusEventArgs : InputEventArgs
{
    public StylusEventArgs(StylusDevice stylus, int timestamp) : base(stylus, timestamp)
    {
        ArgumentNullException.ThrowIfNull(stylus);
    }

    public StylusDevice StylusDevice => (StylusDevice)Device;

    internal StylusDeviceBase StylusDeviceImpl => ((StylusDevice)Device).StylusDeviceImpl;

    public bool InAir => StylusDevice.InAir;

    public bool Inverted => StylusDevice.Inverted;


    internal RawStylusInputReport InputReport { get; set; }

    public Point GetPosition(IInputElement relativeTo)
    {
        return StylusDevice.GetPosition(relativeTo);
    }

    public StylusPointCollection GetStylusPoints(IInputElement relativeTo)
    {
        return StylusDevice.GetStylusPoints(relativeTo);
    }

    public StylusPointCollection GetStylusPoints(IInputElement relativeTo, StylusPointDescription subsetToReformatTo)
    {
        return StylusDevice.GetStylusPoints(relativeTo, subsetToReformatTo);
    }

    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (StylusEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}