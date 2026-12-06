// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

public class ProcessInputEventArgs : NotifyInputEventArgs
{
    private bool _allowAccessToStagingArea;

    // Only we can make these.  Note that we cache and resuse instances.
    internal ProcessInputEventArgs()
    {
    }

    internal override void Reset(StagingAreaInputItem input, InputManager inputManager)
    {
        _allowAccessToStagingArea = true;
        base.Reset(input, inputManager);
    }

    public StagingAreaInputItem PushInput(InputEventArgs input,
        StagingAreaInputItem promote) // Note: this should be a bool, and always use the InputItem available on these args.
    {
        if (!_allowAccessToStagingArea) throw new InvalidOperationException(SR.NotAllowedToAccessStagingArea);

        return UnsecureInputManager.PushInput(input, promote);
    }

    public StagingAreaInputItem PushInput(StagingAreaInputItem input)
    {
        if (!_allowAccessToStagingArea) throw new InvalidOperationException(SR.NotAllowedToAccessStagingArea);

        return UnsecureInputManager.PushInput(input);
    }

    public StagingAreaInputItem PopInput()
    {
        if (!_allowAccessToStagingArea) throw new InvalidOperationException(SR.NotAllowedToAccessStagingArea);

        return UnsecureInputManager.PopInput();
    }

    public StagingAreaInputItem PeekInput()
    {
        if (!_allowAccessToStagingArea) throw new InvalidOperationException(SR.NotAllowedToAccessStagingArea);

        return UnsecureInputManager.PeekInput();
    }
}

public delegate void ProcessInputEventHandler(object sender, ProcessInputEventArgs e);