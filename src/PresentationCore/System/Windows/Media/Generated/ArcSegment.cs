// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using MS.Internal.KnownBoxes;

namespace System.Windows.Media;

public sealed partial class ArcSegment : PathSegment
{
    internal const double c_RotationAngle = 0.0;
    internal const bool c_IsLargeArc = false;
    internal const SweepDirection c_SweepDirection = SweepDirection.Counterclockwise;


    public static readonly DependencyProperty PointProperty;
    public static readonly DependencyProperty SizeProperty;
    public static readonly DependencyProperty RotationAngleProperty;
    public static readonly DependencyProperty IsLargeArcProperty;
    public static readonly DependencyProperty SweepDirectionProperty;


    internal static Point s_Point = new();
    internal static Size s_Size = new();


    static ArcSegment()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(ArcSegment);
        PointProperty =
            RegisterProperty("Point",
                typeof(Point),
                typeofThis,
                new Point(),
                null,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        SizeProperty =
            RegisterProperty("Size",
                typeof(Size),
                typeofThis,
                new Size(),
                null,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ CoerceSize);
        RotationAngleProperty =
            RegisterProperty("RotationAngle",
                typeof(double),
                typeofThis,
                0.0,
                null,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        IsLargeArcProperty =
            RegisterProperty("IsLargeArc",
                typeof(bool),
                typeofThis,
                false,
                null,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        SweepDirectionProperty =
            RegisterProperty("SweepDirection",
                typeof(SweepDirection),
                typeofThis,
                SweepDirection.Counterclockwise,
                null,
                ValidateEnums.IsSweepDirectionValid,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public Point Point
    {
        get => (Point)GetValue(PointProperty);
        set => SetValueInternal(PointProperty, value);
    }

    public Size Size
    {
        get => (Size)GetValue(SizeProperty);
        set => SetValueInternal(SizeProperty, value);
    }

    public double RotationAngle
    {
        get => (double)GetValue(RotationAngleProperty);
        set => SetValueInternal(RotationAngleProperty, value);
    }

    public bool IsLargeArc
    {
        get => (bool)GetValue(IsLargeArcProperty);
        set => SetValueInternal(IsLargeArcProperty, BooleanBoxes.Box(value));
    }

    public SweepDirection SweepDirection
    {
        get => (SweepDirection)GetValue(SweepDirectionProperty);
        set => SetValueInternal(SweepDirectionProperty, value);
    }


    public new ArcSegment Clone()
    {
        return (ArcSegment)base.Clone();
    }

    public new ArcSegment CloneCurrentValue()
    {
        return (ArcSegment)base.CloneCurrentValue();
    }


    protected override Freezable CreateInstanceCore()
    {
        return new ArcSegment();
    }
}