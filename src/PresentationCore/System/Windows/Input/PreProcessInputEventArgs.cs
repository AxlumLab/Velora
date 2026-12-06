// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

public sealed class PreProcessInputEventArgs : ProcessInputEventArgs
{
    // Only we can make these.  Note that we cache and reuse instances.
    internal PreProcessInputEventArgs()
    {
    }

    public bool Canceled { get; private set; }

    internal override void Reset(StagingAreaInputItem input, InputManager inputManager)
    {
        Canceled = false;
        base.Reset(input, inputManager);
    }

    public void Cancel()
    {
        Canceled = true;
    }
}

public delegate void PreProcessInputEventHandler(object sender, PreProcessInputEventArgs e);