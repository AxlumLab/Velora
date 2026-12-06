// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

public class KeyboardInputProviderAcquireFocusEventArgs : KeyboardEventArgs
{
    public KeyboardInputProviderAcquireFocusEventArgs(KeyboardDevice keyboard, int timestamp, bool focusAcquired) :
        base(keyboard, timestamp)
    {
        FocusAcquired = focusAcquired;
    }

    public bool FocusAcquired { get; }

    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (KeyboardInputProviderAcquireFocusEventHandler)genericHandler;

        handler(genericTarget, this);
    }
}