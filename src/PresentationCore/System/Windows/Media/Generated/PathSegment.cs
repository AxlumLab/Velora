// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Media.Animation;
using MS.Internal.KnownBoxes;

namespace System.Windows.Media;

public abstract partial class PathSegment : Animatable
{
    internal const bool c_IsStroked = true;
    internal const bool c_IsSmoothJoin = false;


    public static readonly DependencyProperty IsStrokedProperty;
    public static readonly DependencyProperty IsSmoothJoinProperty;


    static PathSegment()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(PathSegment);
        IsStrokedProperty =
            RegisterProperty("IsStroked",
                typeof(bool),
                typeofThis,
                true,
                null,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        IsSmoothJoinProperty =
            RegisterProperty("IsSmoothJoin",
                typeof(bool),
                typeofThis,
                false,
                null,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public bool IsStroked
    {
        get => (bool)GetValue(IsStrokedProperty);
        set => SetValueInternal(IsStrokedProperty, BooleanBoxes.Box(value));
    }

    public bool IsSmoothJoin
    {
        get => (bool)GetValue(IsSmoothJoinProperty);
        set => SetValueInternal(IsSmoothJoinProperty, BooleanBoxes.Box(value));
    }


    public new PathSegment Clone()
    {
        return (PathSegment)base.Clone();
    }

    public new PathSegment CloneCurrentValue()
    {
        return (PathSegment)base.CloneCurrentValue();
    }
}