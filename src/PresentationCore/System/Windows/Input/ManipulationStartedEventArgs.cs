// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

namespace System.Windows.Input;

public sealed class ManipulationStartedEventArgs : InputEventArgs
{
    private IEnumerable<IManipulator> _manipulators;

    internal ManipulationStartedEventArgs(
        ManipulationDevice manipulationDevice,
        int timestamp,
        IInputElement manipulationContainer,
        Point origin)
        : base(manipulationDevice, timestamp)
    {
        RoutedEvent = Manipulation.ManipulationStartedEvent;

        ManipulationContainer = manipulationContainer;
        ManipulationOrigin = origin;
    }

    public IInputElement ManipulationContainer { get; private set; }

    public Point ManipulationOrigin { get; private set; }

    internal bool RequestedComplete { get; private set; }

    internal bool RequestedCancel { get; private set; }

    public IEnumerable<IManipulator> Manipulators
    {
        get
        {
            _manipulators ??= ((ManipulationDevice)Device).GetManipulatorsReadOnly();
            return _manipulators;
        }
    }

    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        ArgumentNullException.ThrowIfNull(genericHandler);

        ArgumentNullException.ThrowIfNull(genericTarget);

        if (RoutedEvent == Manipulation.ManipulationStartedEvent)
            ((EventHandler<ManipulationStartedEventArgs>)genericHandler)(genericTarget, this);
        else
            base.InvokeEventHandler(genericHandler, genericTarget);
    }

    public void Complete()
    {
        RequestedComplete = true;
        RequestedCancel = false;
    }

    public bool Cancel()
    {
        RequestedCancel = true;
        RequestedComplete = false;
        return true;
    }
}