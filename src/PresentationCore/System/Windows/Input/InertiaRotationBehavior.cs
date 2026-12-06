// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using System.Windows.Input.Manipulations;

namespace System.Windows.Input;

public class InertiaRotationBehavior
{
    private double _desiredDeceleration = double.NaN;
    private double _desiredRotation = double.NaN;
    private double _initialVelocity = double.NaN;
    private bool _isDesiredDecelerationSet;
    private bool _isDesiredRotationSet;

    private bool _isInitialVelocitySet;

    public InertiaRotationBehavior()
    {
    }

    internal InertiaRotationBehavior(double initialVelocity)
    {
        _initialVelocity = initialVelocity;
    }

    public double InitialVelocity
    {
        get => _initialVelocity;
        set
        {
            _isInitialVelocitySet = true;
            _initialVelocity = value;
        }
    }

    public double DesiredDeceleration
    {
        get => _desiredDeceleration;
        set
        {
            if (double.IsInfinity(value) || double.IsNaN(value)) throw new ArgumentOutOfRangeException(nameof(value));

            _isDesiredDecelerationSet = true;
            _desiredDeceleration = value;
            _isDesiredRotationSet = false;
            _desiredRotation = double.NaN;
        }
    }

    public double DesiredRotation
    {
        get => _desiredRotation;
        set
        {
            if (double.IsInfinity(value) || double.IsNaN(value)) throw new ArgumentOutOfRangeException(nameof(value));

            _isDesiredRotationSet = true;
            _desiredRotation = value;
            _isDesiredDecelerationSet = false;
            _desiredDeceleration = double.NaN;
        }
    }

    internal bool CanUseForInertia()
    {
        return _isInitialVelocitySet || _isDesiredDecelerationSet || _isDesiredRotationSet;
    }

    internal static void ApplyParameters(InertiaRotationBehavior behavior, InertiaProcessor2D processor,
        double initialVelocity)
    {
        if (behavior != null && behavior.CanUseForInertia())
        {
            InertiaRotationBehavior2D behavior2D = new();

            if (behavior._isInitialVelocitySet)
                behavior2D.InitialVelocity = (float)AngleUtil.DegreesToRadians(behavior._initialVelocity);
            else
                behavior2D.InitialVelocity = (float)AngleUtil.DegreesToRadians(initialVelocity);
            if (behavior._isDesiredDecelerationSet)
                behavior2D.DesiredDeceleration = (float)AngleUtil.DegreesToRadians(behavior._desiredDeceleration);
            if (behavior._isDesiredRotationSet)
                behavior2D.DesiredRotation = (float)AngleUtil.DegreesToRadians(behavior._desiredRotation);

            processor.RotationBehavior = behavior2D;
        }
    }
}