// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

namespace System.Windows.Input;

public sealed class ManipulationBoundaryFeedbackEventArgs : InputEventArgs
{
    private IEnumerable<IManipulator> _manipulators;

    internal ManipulationBoundaryFeedbackEventArgs(
        ManipulationDevice manipulationDevice,
        int timestamp,
        IInputElement manipulationContainer,
        ManipulationDelta boundaryFeedback)
        : base(manipulationDevice, timestamp)
    {
        RoutedEvent = Manipulation.ManipulationBoundaryFeedbackEvent;

        ManipulationContainer = manipulationContainer;
        BoundaryFeedback = boundaryFeedback;
    }

    public IInputElement ManipulationContainer { get; private set; }

    public ManipulationDelta BoundaryFeedback { get; private set; }

    internal Func<Point, Point> CompensateForBoundaryFeedback { get; set; }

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

        if (RoutedEvent == Manipulation.ManipulationBoundaryFeedbackEvent)
            ((EventHandler<ManipulationBoundaryFeedbackEventArgs>)genericHandler)(genericTarget, this);
        else
            base.InvokeEventHandler(genericHandler, genericTarget);
    }
}