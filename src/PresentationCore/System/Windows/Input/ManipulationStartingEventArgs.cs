// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using System.ComponentModel;
using System.Windows.Input.Manipulations;

namespace System.Windows.Input;

public sealed class ManipulationStartingEventArgs : InputEventArgs
{
    private IEnumerable<IManipulator> _manipulators;
    private ManipulationModes _mode;

    private List<ManipulationParameters2D> _parameters;

    internal ManipulationStartingEventArgs(
        ManipulationDevice manipulationDevice,
        int timestamp)
        : base(manipulationDevice, timestamp)
    {
        RoutedEvent = Manipulation.ManipulationStartingEvent;
        Mode = ManipulationModes.All;
        IsSingleTouchEnabled = true;
    }

    public ManipulationModes Mode
    {
        get => _mode;
        set
        {
            if ((value & ~ManipulationModes.All) != 0)
                throw new ArgumentException(SR.Manipulation_InvalidManipulationMode, nameof(value));

            _mode = value;
        }
    }

    public IInputElement ManipulationContainer { get; set; }

    public ManipulationPivot Pivot { get; set; }

    public bool IsSingleTouchEnabled { get; set; }

    internal bool RequestedCancel { get; private set; }

    public IEnumerable<IManipulator> Manipulators
    {
        get
        {
            _manipulators ??= ((ManipulationDevice)Device).GetManipulatorsReadOnly();
            return _manipulators;
        }
    }

    internal IList<ManipulationParameters2D> Parameters => _parameters;

    public bool Cancel()
    {
        RequestedCancel = true;
        return true;
    }

    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        ArgumentNullException.ThrowIfNull(genericHandler);

        ArgumentNullException.ThrowIfNull(genericTarget);

        if (RoutedEvent == Manipulation.ManipulationStartingEvent)
            ((EventHandler<ManipulationStartingEventArgs>)genericHandler)(genericTarget, this);
        else
            base.InvokeEventHandler(genericHandler, genericTarget);
    }

    [Browsable(false)]
    public void SetManipulationParameter(ManipulationParameters2D parameter)
    {
        _parameters ??= new List<ManipulationParameters2D>(1);

        _parameters.Add(parameter);
    }
}