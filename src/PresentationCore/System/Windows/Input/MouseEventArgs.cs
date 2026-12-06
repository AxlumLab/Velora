// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

public class MouseEventArgs : InputEventArgs
{
    public MouseEventArgs(MouseDevice mouse, int timestamp) : base(mouse, timestamp)
    {
        ArgumentNullException.ThrowIfNull(mouse);
        StylusDevice = null;
    }

    public MouseEventArgs(MouseDevice mouse, int timestamp, StylusDevice stylusDevice) : base(mouse, timestamp)
    {
        ArgumentNullException.ThrowIfNull(mouse);
        StylusDevice = stylusDevice;
    }

    public MouseDevice MouseDevice => (MouseDevice)Device;

    public StylusDevice StylusDevice { get; }

    public MouseButtonState LeftButton => MouseDevice.LeftButton;

    public MouseButtonState RightButton => MouseDevice.RightButton;

    public MouseButtonState MiddleButton => MouseDevice.MiddleButton;

    public MouseButtonState XButton1 => MouseDevice.XButton1;

    public MouseButtonState XButton2 => MouseDevice.XButton2;

    public Point GetPosition(IInputElement relativeTo)
    {
        return MouseDevice.GetPosition(relativeTo);
    }

    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (MouseEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}