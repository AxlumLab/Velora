// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

namespace System.Windows.Media;

public sealed partial class LineSegment : PathSegment
{
    public static readonly DependencyProperty PointProperty;


    internal static Point s_Point = new();


    static LineSegment()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(LineSegment);
        PointProperty =
            RegisterProperty("Point",
                typeof(Point),
                typeofThis,
                new Point(),
                null,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public Point Point
    {
        get => (Point)GetValue(PointProperty);
        set => SetValueInternal(PointProperty, value);
    }


    //
    //  This property finds the correct initial size for the _effectiveValues store on the
    //  current DependencyObject as a performance optimization
    //
    //  This includes:
    //    Point
    //
    internal override int EffectiveValuesInitialSize => 1;


    public new LineSegment Clone()
    {
        return (LineSegment)base.Clone();
    }

    public new LineSegment CloneCurrentValue()
    {
        return (LineSegment)base.CloneCurrentValue();
    }


    protected override Freezable CreateInstanceCore()
    {
        return new LineSegment();
    }
}