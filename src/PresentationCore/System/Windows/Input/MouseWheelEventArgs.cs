// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

public class MouseWheelEventArgs : MouseEventArgs
{
    private static int _delta;

    public MouseWheelEventArgs(MouseDevice mouse, int timestamp, int delta) : base(mouse, timestamp)
    {
        _delta = delta;
    }

    public int Delta => _delta;

    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (MouseWheelEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}