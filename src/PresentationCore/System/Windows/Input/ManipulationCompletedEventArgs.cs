// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

namespace System.Windows.Input;

public sealed class ManipulationCompletedEventArgs : InputEventArgs
{
    private IEnumerable<IManipulator> _manipulators;

    internal ManipulationCompletedEventArgs(
        ManipulationDevice manipulationDevice,
        int timestamp,
        IInputElement manipulationContainer,
        Point origin,
        ManipulationDelta total,
        ManipulationVelocities velocities,
        bool isInertial)
        : base(manipulationDevice, timestamp)
    {
        ArgumentNullException.ThrowIfNull(total);

        ArgumentNullException.ThrowIfNull(velocities);

        RoutedEvent = Manipulation.ManipulationCompletedEvent;

        ManipulationContainer = manipulationContainer;
        ManipulationOrigin = origin;
        TotalManipulation = total;
        FinalVelocities = velocities;
        IsInertial = isInertial;
    }

    public bool IsInertial { get; }

    public IInputElement ManipulationContainer { get; private set; }

    public Point ManipulationOrigin { get; private set; }

    public ManipulationDelta TotalManipulation { get; private set; }

    public ManipulationVelocities FinalVelocities { get; private set; }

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

        if (RoutedEvent == Manipulation.ManipulationCompletedEvent)
            ((EventHandler<ManipulationCompletedEventArgs>)genericHandler)(genericTarget, this);
        else
            base.InvokeEventHandler(genericHandler, genericTarget);
    }

    public bool Cancel()
    {
        if (!IsInertial)
        {
            RequestedCancel = true;
            return true;
        }

        return false;
    }
}