// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

public class KeyboardEventArgs : InputEventArgs
{
    public KeyboardEventArgs(KeyboardDevice keyboard, int timestamp) : base(keyboard, timestamp)
    {
    }

    public KeyboardDevice KeyboardDevice => (KeyboardDevice)Device;

    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (KeyboardEventHandler)genericHandler;

        handler(genericTarget, this);
    }
}