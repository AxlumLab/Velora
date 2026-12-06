// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Media.Animation;
using MS.Internal;
using MS.Internal.KnownBoxes;

namespace System.Windows.Media;

public sealed partial class PathFigure : Animatable
{
    internal const bool c_IsFilled = true;
    internal const bool c_IsClosed = false;


    public static readonly DependencyProperty StartPointProperty;
    public static readonly DependencyProperty IsFilledProperty;
    public static readonly DependencyProperty SegmentsProperty;
    public static readonly DependencyProperty IsClosedProperty;


    internal static Point s_StartPoint = new();
    internal static PathSegmentCollection s_Segments = PathSegmentCollection.Empty;


    static PathFigure()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.
        Debug.Assert(s_Segments == null || s_Segments.IsFrozen,
            "Detected context bound default value PathFigure.s_Segments (See OS Bug #947272).");


        // Initializations
        var typeofThis = typeof(PathFigure);
        StartPointProperty =
            RegisterProperty("StartPoint",
                typeof(Point),
                typeofThis,
                new Point(),
                null,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        IsFilledProperty =
            RegisterProperty("IsFilled",
                typeof(bool),
                typeofThis,
                true,
                null,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        SegmentsProperty =
            RegisterProperty("Segments",
                typeof(PathSegmentCollection),
                typeofThis,
                new FreezableDefaultValueFactory(PathSegmentCollection.Empty),
                null,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        IsClosedProperty =
            RegisterProperty("IsClosed",
                typeof(bool),
                typeofThis,
                false,
                null,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public Point StartPoint
    {
        get => (Point)GetValue(StartPointProperty);
        set => SetValueInternal(StartPointProperty, value);
    }

    public bool IsFilled
    {
        get => (bool)GetValue(IsFilledProperty);
        set => SetValueInternal(IsFilledProperty, BooleanBoxes.Box(value));
    }

    public PathSegmentCollection Segments
    {
        get => (PathSegmentCollection)GetValue(SegmentsProperty);
        set => SetValueInternal(SegmentsProperty, value);
    }

    public bool IsClosed
    {
        get => (bool)GetValue(IsClosedProperty);
        set => SetValueInternal(IsClosedProperty, BooleanBoxes.Box(value));
    }


    //
    //  This property finds the correct initial size for the _effectiveValues store on the
    //  current DependencyObject as a performance optimization
    //
    //  This includes:
    //    StartPoint
    //    Segments
    //    IsClosed
    //
    internal override int EffectiveValuesInitialSize => 3;


    public new PathFigure Clone()
    {
        return (PathFigure)base.Clone();
    }

    public new PathFigure CloneCurrentValue()
    {
        return (PathFigure)base.CloneCurrentValue();
    }


    protected override Freezable CreateInstanceCore()
    {
        return new PathFigure();
    }
}