// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

namespace System.Windows.Input;

public class TouchEventArgs : InputEventArgs
{
    public TouchEventArgs(TouchDevice touchDevice, int timestamp)
        : base(touchDevice, timestamp)
    {
    }

    public TouchDevice TouchDevice => (TouchDevice)Device;

    public TouchPoint GetTouchPoint(IInputElement relativeTo)
    {
        return TouchDevice.GetTouchPoint(relativeTo);
    }

    public TouchPointCollection GetIntermediateTouchPoints(IInputElement relativeTo)
    {
        return TouchDevice.GetIntermediateTouchPoints(relativeTo);
    }

    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (EventHandler<TouchEventArgs>)genericHandler;
        handler(genericTarget, this);
    }
}