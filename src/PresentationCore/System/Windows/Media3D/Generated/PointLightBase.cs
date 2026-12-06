// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

namespace System.Windows.Media.Media3D;

public abstract partial class PointLightBase : Light
{
    internal const double c_Range = double.PositiveInfinity;
    internal const double c_ConstantAttenuation = 1.0;
    internal const double c_LinearAttenuation = 0.0;
    internal const double c_QuadraticAttenuation = 0.0;


    public static readonly DependencyProperty PositionProperty;
    public static readonly DependencyProperty RangeProperty;
    public static readonly DependencyProperty ConstantAttenuationProperty;
    public static readonly DependencyProperty LinearAttenuationProperty;
    public static readonly DependencyProperty QuadraticAttenuationProperty;


    internal static Point3D s_Position = new();


    static PointLightBase()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(PointLightBase);
        PositionProperty =
            RegisterProperty("Position",
                typeof(Point3D),
                typeofThis,
                new Point3D(),
                PositionPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        RangeProperty =
            RegisterProperty("Range",
                typeof(double),
                typeofThis,
                double.PositiveInfinity,
                RangePropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        ConstantAttenuationProperty =
            RegisterProperty("ConstantAttenuation",
                typeof(double),
                typeofThis,
                1.0,
                ConstantAttenuationPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        LinearAttenuationProperty =
            RegisterProperty("LinearAttenuation",
                typeof(double),
                typeofThis,
                0.0,
                LinearAttenuationPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        QuadraticAttenuationProperty =
            RegisterProperty("QuadraticAttenuation",
                typeof(double),
                typeofThis,
                0.0,
                QuadraticAttenuationPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
    }


    public Point3D Position
    {
        get => (Point3D)GetValue(PositionProperty);
        set => SetValueInternal(PositionProperty, value);
    }

    public double Range
    {
        get => (double)GetValue(RangeProperty);
        set => SetValueInternal(RangeProperty, value);
    }

    public double ConstantAttenuation
    {
        get => (double)GetValue(ConstantAttenuationProperty);
        set => SetValueInternal(ConstantAttenuationProperty, value);
    }

    public double LinearAttenuation
    {
        get => (double)GetValue(LinearAttenuationProperty);
        set => SetValueInternal(LinearAttenuationProperty, value);
    }

    public double QuadraticAttenuation
    {
        get => (double)GetValue(QuadraticAttenuationProperty);
        set => SetValueInternal(QuadraticAttenuationProperty, value);
    }


    public new PointLightBase Clone()
    {
        return (PointLightBase)base.Clone();
    }

    public new PointLightBase CloneCurrentValue()
    {
        return (PointLightBase)base.CloneCurrentValue();
    }


    private static void PositionPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (PointLightBase)d;


        target.PropertyChanged(PositionProperty);
    }

    private static void RangePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (PointLightBase)d;


        target.PropertyChanged(RangeProperty);
    }

    private static void ConstantAttenuationPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (PointLightBase)d;


        target.PropertyChanged(ConstantAttenuationProperty);
    }

    private static void LinearAttenuationPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (PointLightBase)d;


        target.PropertyChanged(LinearAttenuationProperty);
    }

    private static void QuadraticAttenuationPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (PointLightBase)d;


        target.PropertyChanged(QuadraticAttenuationProperty);
    }
}