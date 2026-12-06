// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

public class StylusDownEventArgs : StylusEventArgs
{
    public StylusDownEventArgs(
        StylusDevice stylusDevice, int timestamp)
        :
        base(stylusDevice, timestamp)
    {
    }

    public int TapCount => StylusDeviceImpl.TapCount;

    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (StylusDownEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}