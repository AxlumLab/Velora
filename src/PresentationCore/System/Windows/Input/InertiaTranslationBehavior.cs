// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using System.Windows.Input.Manipulations;

namespace System.Windows.Input;

public class InertiaTranslationBehavior
{
    private double _desiredDeceleration = double.NaN;
    private double _desiredDisplacement = double.NaN;
    private Vector _initialVelocity = new(double.NaN, double.NaN);
    private bool _isDesiredDecelerationSet;
    private bool _isDesiredDisplacementSet;

    private bool _isInitialVelocitySet;

    public InertiaTranslationBehavior()
    {
    }

    internal InertiaTranslationBehavior(Vector initialVelocity)
    {
        _initialVelocity = initialVelocity;
    }

    public Vector InitialVelocity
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
            _isDesiredDisplacementSet = false;
            _desiredDisplacement = double.NaN;
        }
    }

    public double DesiredDisplacement
    {
        get => _desiredDisplacement;
        set
        {
            if (double.IsInfinity(value) || double.IsNaN(value)) throw new ArgumentOutOfRangeException(nameof(value));

            _isDesiredDisplacementSet = true;
            _desiredDisplacement = value;
            _isDesiredDecelerationSet = false;
            _desiredDeceleration = double.NaN;
        }
    }

    internal bool CanUseForInertia()
    {
        return _isInitialVelocitySet || _isDesiredDecelerationSet || _isDesiredDisplacementSet;
    }

    internal static void ApplyParameters(InertiaTranslationBehavior behavior, InertiaProcessor2D processor,
        Vector initialVelocity)
    {
        if (behavior != null && behavior.CanUseForInertia())
        {
            InertiaTranslationBehavior2D behavior2D = new();
            if (behavior._isInitialVelocitySet)
            {
                behavior2D.InitialVelocityX = (float)behavior._initialVelocity.X;
                behavior2D.InitialVelocityY = (float)behavior._initialVelocity.Y;
            }
            else
            {
                behavior2D.InitialVelocityX = (float)initialVelocity.X;
                behavior2D.InitialVelocityY = (float)initialVelocity.Y;
            }

            if (behavior._isDesiredDecelerationSet)
                behavior2D.DesiredDeceleration = (float)behavior._desiredDeceleration;
            if (behavior._isDesiredDisplacementSet)
                behavior2D.DesiredDisplacement = (float)behavior._desiredDisplacement;

            processor.TranslationBehavior = behavior2D;
        }
    }
}