// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using System.ComponentModel;
using System.Windows.Input.Manipulations;

namespace System.Windows.Input;

public sealed class ManipulationInertiaStartingEventArgs : InputEventArgs
{
    private readonly bool _isInInertia; // This is true when it is a second level inertia (inertia due to inertia).
    private Behaviors _behaviors = Behaviors.None;
    private InertiaExpansionBehavior _expansionBehavior;

    private List<InertiaParameters2D> _inertiaParameters;
    private IEnumerable<IManipulator> _manipulators;
    private InertiaRotationBehavior _rotationBehavior;
    private InertiaTranslationBehavior _translationBehavior;

    internal ManipulationInertiaStartingEventArgs(
        ManipulationDevice manipulationDevice,
        int timestamp,
        IInputElement manipulationContainer,
        Point origin,
        ManipulationVelocities initialVelocities,
        bool isInInertia)
        : base(manipulationDevice, timestamp)
    {
        ArgumentNullException.ThrowIfNull(initialVelocities);

        RoutedEvent = Manipulation.ManipulationInertiaStartingEvent;

        ManipulationContainer = manipulationContainer;
        ManipulationOrigin = origin;
        InitialVelocities = initialVelocities;
        _isInInertia = isInInertia;
    }

    public IInputElement ManipulationContainer { get; private set; }

    public Point ManipulationOrigin { get; set; }

    public ManipulationVelocities InitialVelocities { get; }

    public InertiaTranslationBehavior TranslationBehavior
    {
        get
        {
            if (!IsBehaviorSet(Behaviors.Translation))
            {
                _translationBehavior = new InertiaTranslationBehavior(InitialVelocities.LinearVelocity);
                SetBehavior(Behaviors.Translation);
            }

            return _translationBehavior;
        }
        set => _translationBehavior = value;
    }

    public InertiaRotationBehavior RotationBehavior
    {
        get
        {
            if (!IsBehaviorSet(Behaviors.Rotation))
            {
                _rotationBehavior = new InertiaRotationBehavior(InitialVelocities.AngularVelocity);
                SetBehavior(Behaviors.Rotation);
            }

            return _rotationBehavior;
        }
        set => _rotationBehavior = value;
    }

    public InertiaExpansionBehavior ExpansionBehavior
    {
        get
        {
            if (!IsBehaviorSet(Behaviors.Expansion))
            {
                _expansionBehavior = new InertiaExpansionBehavior(InitialVelocities.ExpansionVelocity);
                SetBehavior(Behaviors.Expansion);
            }

            return _expansionBehavior;
        }
        set => _expansionBehavior = value;
    }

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

        if (RoutedEvent == Manipulation.ManipulationInertiaStartingEvent)
            ((EventHandler<ManipulationInertiaStartingEventArgs>)genericHandler)(genericTarget, this);
        else
            base.InvokeEventHandler(genericHandler, genericTarget);
    }

    public bool Cancel()
    {
        if (!_isInInertia)
        {
            RequestedCancel = true;
            return true;
        }

        return false;
    }

    [Browsable(false)]
    public void SetInertiaParameter(InertiaParameters2D parameter)
    {
        ArgumentNullException.ThrowIfNull(parameter);

        _inertiaParameters ??= new List<InertiaParameters2D>();

        _inertiaParameters.Add(parameter);
    }

    internal bool CanBeginInertia()
    {
        if (_inertiaParameters != null && _inertiaParameters.Count > 0) return true;

        if (_translationBehavior != null && _translationBehavior.CanUseForInertia()) return true;

        if (_rotationBehavior != null && _rotationBehavior.CanUseForInertia()) return true;

        if (_expansionBehavior != null && _expansionBehavior.CanUseForInertia()) return true;

        return false;
    }

    internal void ApplyParameters(InertiaProcessor2D processor)
    {
        processor.InitialOriginX = (float)ManipulationOrigin.X;
        processor.InitialOriginY = (float)ManipulationOrigin.Y;

        var velocities = InitialVelocities;

        InertiaTranslationBehavior.ApplyParameters(_translationBehavior, processor, velocities.LinearVelocity);
        InertiaRotationBehavior.ApplyParameters(_rotationBehavior, processor, velocities.AngularVelocity);
        InertiaExpansionBehavior.ApplyParameters(_expansionBehavior, processor, velocities.ExpansionVelocity);

        if (_inertiaParameters != null)
            for (int i = 0, count = _inertiaParameters.Count; i < count; i++)
                processor.SetParameters(_inertiaParameters[i]);
    }

    private bool IsBehaviorSet(Behaviors behavior)
    {
        return (_behaviors & behavior) == behavior;
    }

    private void SetBehavior(Behaviors behavior)
    {
        _behaviors |= behavior;
    }

    [Flags]
    private enum Behaviors
    {
        None = 0,
        Translation = 0x00000001,
        Rotation = 0x00000002,
        Expansion = 0x00000004
    }
}