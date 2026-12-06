// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using System.Windows.Input.Manipulations;

namespace System.Windows.Input;

public class InertiaExpansionBehavior
{
    private double _desiredDeceleration = double.NaN;
    private Vector _desiredExpansion = new(double.NaN, double.NaN);
    private double _initialRadius = 1.0;
    private Vector _initialVelocity = new(double.NaN, double.NaN);
    private bool _isDesiredDecelerationSet;
    private bool _isDesiredExpansionSet;
    private bool _isInitialRadiusSet;

    private bool _isInitialVelocitySet;

    public InertiaExpansionBehavior()
    {
    }

    internal InertiaExpansionBehavior(Vector initialVelocity)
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
            _isDesiredExpansionSet = false;
            _desiredExpansion = new Vector(double.NaN, double.NaN);
        }
    }

    public Vector DesiredExpansion
    {
        get => _desiredExpansion;
        set
        {
            _isDesiredExpansionSet = true;
            _desiredExpansion = value;
            _isDesiredDecelerationSet = false;
            _desiredDeceleration = double.NaN;
        }
    }

    public double InitialRadius
    {
        get => _initialRadius;
        set
        {
            _isInitialRadiusSet = true;
            _initialRadius = value;
        }
    }

    internal bool CanUseForInertia()
    {
        return _isInitialVelocitySet || _isInitialRadiusSet || _isDesiredDecelerationSet || _isDesiredExpansionSet;
    }

    internal static void ApplyParameters(InertiaExpansionBehavior behavior, InertiaProcessor2D processor,
        Vector initialVelocity)
    {
        if (behavior != null && behavior.CanUseForInertia())
        {
            InertiaExpansionBehavior2D behavior2D = new();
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
            if (behavior._isDesiredExpansionSet)
            {
                behavior2D.DesiredExpansionX = (float)behavior._desiredExpansion.X;
                behavior2D.DesiredExpansionY = (float)behavior._desiredExpansion.Y;
            }

            if (behavior._isInitialRadiusSet) behavior2D.InitialRadius = (float)behavior._initialRadius;

            processor.ExpansionBehavior = behavior2D;
        }
    }
}