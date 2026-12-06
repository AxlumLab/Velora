// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;

namespace System.Windows.Input;

public class StylusSystemGestureEventArgs : StylusEventArgs
{
    public StylusSystemGestureEventArgs(
        StylusDevice stylusDevice, int timestamp,
        SystemGesture systemGesture) :
        base(stylusDevice, timestamp)
    {
        if (!RawStylusSystemGestureInputReport.IsValidSystemGesture(systemGesture, false, false))
            throw new InvalidEnumArgumentException(SR.Format(SR.Enum_Invalid, "systemGesture"));

        SystemGesture = systemGesture;
    }

    internal StylusSystemGestureEventArgs(
        StylusDevice stylusDevice,
        int timestamp,
        SystemGesture systemGesture,
        int gestureX,
        int gestureY,
        int buttonState) :
        base(stylusDevice, timestamp)
    {
        if (!RawStylusSystemGestureInputReport.IsValidSystemGesture(systemGesture, true, false))
            throw new InvalidEnumArgumentException(SR.Format(SR.Enum_Invalid, "systemGesture"));

        SystemGesture = systemGesture;
        ButtonState = buttonState;
        GestureX = gestureX;
        GestureY = gestureY;
    }

    public SystemGesture SystemGesture { get; }

    internal int ButtonState { get; }

    internal int GestureX { get; }

    internal int GestureY { get; }

    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (StylusSystemGestureEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}