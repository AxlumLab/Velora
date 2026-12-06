// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using MS.Internal;

namespace System.Windows.Media.Animation;

public abstract partial class TimelineGroup : Timeline
{
    public static readonly DependencyProperty ChildrenProperty;


    internal static TimelineCollection s_Children = TimelineCollection.Empty;


    static TimelineGroup()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.
        Debug.Assert(s_Children == null || s_Children.IsFrozen,
            "Detected context bound default value TimelineGroup.s_Children (See OS Bug #947272).");


        // Initializations
        var typeofThis = typeof(TimelineGroup);
        ChildrenProperty =
            RegisterProperty("Children",
                typeof(TimelineCollection),
                typeofThis,
                new FreezableDefaultValueFactory(TimelineCollection.Empty),
                null,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public TimelineCollection Children
    {
        get => (TimelineCollection)GetValue(ChildrenProperty);
        set => SetValueInternal(ChildrenProperty, value);
    }


    public new TimelineGroup Clone()
    {
        return (TimelineGroup)base.Clone();
    }

    public new TimelineGroup CloneCurrentValue()
    {
        return (TimelineGroup)base.CloneCurrentValue();
    }
}