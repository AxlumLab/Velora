// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

namespace System.Windows.Media;

public sealed partial class BezierSegment : PathSegment
{
    public static readonly DependencyProperty Point1Property;
    public static readonly DependencyProperty Point2Property;
    public static readonly DependencyProperty Point3Property;


    internal static Point s_Point1 = new();
    internal static Point s_Point2 = new();
    internal static Point s_Point3 = new();


    static BezierSegment()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(BezierSegment);
        Point1Property =
            RegisterProperty("Point1",
                typeof(Point),
                typeofThis,
                new Point(),
                null,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        Point2Property =
            RegisterProperty("Point2",
                typeof(Point),
                typeofThis,
                new Point(),
                null,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        Point3Property =
            RegisterProperty("Point3",
                typeof(Point),
                typeofThis,
                new Point(),
                null,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public Point Point1
    {
        get => (Point)GetValue(Point1Property);
        set => SetValueInternal(Point1Property, value);
    }

    public Point Point2
    {
        get => (Point)GetValue(Point2Property);
        set => SetValueInternal(Point2Property, value);
    }

    public Point Point3
    {
        get => (Point)GetValue(Point3Property);
        set => SetValueInternal(Point3Property, value);
    }


    //
    //  This property finds the correct initial size for the _effectiveValues store on the
    //  current DependencyObject as a performance optimization
    //
    //  This includes:
    //    Point1
    //    Point2
    //    Point3
    //
    internal override int EffectiveValuesInitialSize => 3;


    public new BezierSegment Clone()
    {
        return (BezierSegment)base.Clone();
    }

    public new BezierSegment CloneCurrentValue()
    {
        return (BezierSegment)base.CloneCurrentValue();
    }


    protected override Freezable CreateInstanceCore()
    {
        return new BezierSegment();
    }
}