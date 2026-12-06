// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

public class NotifyInputEventArgs : EventArgs
{
    // Only we can make these.  Note that we cache and reuse instances.
    internal NotifyInputEventArgs()
    {
    }

    public StagingAreaInputItem StagingItem { get; private set; }

    public InputManager InputManager { get; private set; }

    internal InputManager UnsecureInputManager => InputManager;

    internal virtual void Reset(StagingAreaInputItem input, InputManager inputManager)
    {
        StagingItem = input;
        InputManager = inputManager;
    }
}

public delegate void NotifyInputEventHandler(object sender, NotifyInputEventArgs e);