// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using MS.Internal;

namespace System.Windows.Media;

public sealed partial class PolyQuadraticBezierSegment : PathSegment
{
    public static readonly DependencyProperty PointsProperty;


    internal static PointCollection s_Points = PointCollection.Empty;


    static PolyQuadraticBezierSegment()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.
        Debug.Assert(s_Points == null || s_Points.IsFrozen,
            "Detected context bound default value PolyQuadraticBezierSegment.s_Points (See OS Bug #947272).");


        // Initializations
        var typeofThis = typeof(PolyQuadraticBezierSegment);
        PointsProperty =
            RegisterProperty("Points",
                typeof(PointCollection),
                typeofThis,
                new FreezableDefaultValueFactory(PointCollection.Empty),
                null,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public PointCollection Points
    {
        get => (PointCollection)GetValue(PointsProperty);
        set => SetValueInternal(PointsProperty, value);
    }


    //
    //  This property finds the correct initial size for the _effectiveValues store on the
    //  current DependencyObject as a performance optimization
    //
    //  This includes:
    //    Points
    //
    internal override int EffectiveValuesInitialSize => 1;


    public new PolyQuadraticBezierSegment Clone()
    {
        return (PolyQuadraticBezierSegment)base.Clone();
    }

    public new PolyQuadraticBezierSegment CloneCurrentValue()
    {
        return (PolyQuadraticBezierSegment)base.CloneCurrentValue();
    }


    protected override Freezable CreateInstanceCore()
    {
        return new PolyQuadraticBezierSegment();
    }
}