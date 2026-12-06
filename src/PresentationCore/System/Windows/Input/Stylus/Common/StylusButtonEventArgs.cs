// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

public class StylusButtonEventArgs : StylusEventArgs
{
    public StylusButtonEventArgs(
        StylusDevice stylusDevice, int timestamp,
        StylusButton button)
        :
        base(stylusDevice, timestamp)
    {
        // Do we need any validation here?
        StylusButton = button;
    }

    public StylusButton StylusButton { get; }

    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (StylusButtonEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}