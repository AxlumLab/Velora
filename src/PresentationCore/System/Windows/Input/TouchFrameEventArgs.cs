// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

namespace System.Windows.Input;

public sealed class TouchFrameEventArgs : EventArgs
{
    internal TouchFrameEventArgs(int timestamp)
    {
        Timestamp = timestamp;
    }

    public int Timestamp { get; private set; }

    public TouchPointCollection GetTouchPoints(IInputElement relativeTo)
    {
        return TouchDevice.GetTouchPoints(relativeTo);
    }

    public TouchPoint GetPrimaryTouchPoint(IInputElement relativeTo)
    {
        return TouchDevice.GetPrimaryTouchPoint(relativeTo);
    }

    public void SuspendMousePromotionUntilTouchUp()
    {
        // Needs implementation
    }
}