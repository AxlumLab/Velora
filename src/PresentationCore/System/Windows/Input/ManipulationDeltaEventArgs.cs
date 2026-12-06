// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

namespace System.Windows.Input;

public sealed class ManipulationDeltaEventArgs : InputEventArgs
{
    private IEnumerable<IManipulator> _manipulators;

    internal ManipulationDeltaEventArgs(
        ManipulationDevice manipulationDevice,
        int timestamp,
        IInputElement manipulationContainer,
        Point origin,
        ManipulationDelta delta,
        ManipulationDelta cumulative,
        ManipulationVelocities velocities,
        bool isInertial)
        : base(manipulationDevice, timestamp)
    {
        ArgumentNullException.ThrowIfNull(delta);

        ArgumentNullException.ThrowIfNull(cumulative);

        ArgumentNullException.ThrowIfNull(velocities);

        RoutedEvent = Manipulation.ManipulationDeltaEvent;

        ManipulationContainer = manipulationContainer;
        ManipulationOrigin = origin;
        DeltaManipulation = delta;
        CumulativeManipulation = cumulative;
        Velocities = velocities;
        IsInertial = isInertial;
    }

    public bool IsInertial { get; }

    public IInputElement ManipulationContainer { get; private set; }

    public Point ManipulationOrigin { get; private set; }

    public ManipulationDelta CumulativeManipulation { get; private set; }

    public ManipulationDelta DeltaManipulation { get; private set; }

    public ManipulationVelocities Velocities { get; private set; }

    internal ManipulationDelta UnusedManipulation { get; private set; }

    internal bool RequestedComplete { get; private set; }

    internal bool RequestedInertia { get; private set; }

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

        if (RoutedEvent == Manipulation.ManipulationDeltaEvent)
            ((EventHandler<ManipulationDeltaEventArgs>)genericHandler)(genericTarget, this);
        else
            base.InvokeEventHandler(genericHandler, genericTarget);
    }

    public void ReportBoundaryFeedback(ManipulationDelta unusedManipulation)
    {
        ArgumentNullException.ThrowIfNull(unusedManipulation);

        UnusedManipulation = unusedManipulation;
    }

    public void Complete()
    {
        RequestedComplete = true;
        RequestedInertia = false;
        RequestedCancel = false;
    }

    public void StartInertia()
    {
        RequestedComplete = true;
        RequestedInertia = true;
        RequestedCancel = false;
    }

    public bool Cancel()
    {
        if (!IsInertial)
        {
            RequestedCancel = true;
            RequestedComplete = false;
            RequestedInertia = false;
            return true;
        }

        return false;
    }
}