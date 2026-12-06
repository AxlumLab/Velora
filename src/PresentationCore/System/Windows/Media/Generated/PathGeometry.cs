// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Media.Composition;
using MS.Internal;
using MS.Internal.KnownBoxes;

namespace System.Windows.Media;

public sealed partial class PathGeometry : Geometry
{
    internal const FillRule c_FillRule = FillRule.EvenOdd;


    public static readonly DependencyProperty FillRuleProperty;
    public static readonly DependencyProperty FiguresProperty;
    internal static PathFigureCollection s_Figures = PathFigureCollection.Empty;


    internal DUCE.MultiChannelResource _duceResource;


    static PathGeometry()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.
        Debug.Assert(s_Figures == null || s_Figures.IsFrozen,
            "Detected context bound default value PathGeometry.s_Figures (See OS Bug #947272).");


        // Initializations
        var typeofThis = typeof(PathGeometry);
        FillRuleProperty =
            RegisterProperty("FillRule",
                typeof(FillRule),
                typeofThis,
                FillRule.EvenOdd,
                FillRulePropertyChanged,
                ValidateEnums.IsFillRuleValid,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        FiguresProperty =
            RegisterProperty("Figures",
                typeof(PathFigureCollection),
                typeofThis,
                new FreezableDefaultValueFactory(PathFigureCollection.Empty),
                FiguresPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public FillRule FillRule
    {
        get => (FillRule)GetValue(FillRuleProperty);
        set => SetValueInternal(FillRuleProperty, FillRuleBoxes.Box(value));
    }

    public PathFigureCollection Figures
    {
        get => (PathFigureCollection)GetValue(FiguresProperty);
        set => SetValueInternal(FiguresProperty, value);
    }


    //
    //  This property finds the correct initial size for the _effectiveValues store on the
    //  current DependencyObject as a performance optimization
    //
    //  This includes:
    //    Figures
    //
    internal override int EffectiveValuesInitialSize => 1;


    public new PathGeometry Clone()
    {
        return (PathGeometry)base.Clone();
    }

    public new PathGeometry CloneCurrentValue()
    {
        return (PathGeometry)base.CloneCurrentValue();
    }


    private static void FillRulePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (PathGeometry)d;


        target.PropertyChanged(FillRuleProperty);
    }

    private static void FiguresPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (PathGeometry)d;


        target.FiguresPropertyChangedHook(e);


        target.PropertyChanged(FiguresProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new PathGeometry();
    }


    internal override void UpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        ManualUpdateResource(channel, skipOnChannelCheck);
        base.UpdateResource(channel, skipOnChannelCheck);
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_PATHGEOMETRY))
        {
            var vTransform = Transform;
            if (vTransform != null) ((DUCE.IResource)vTransform).AddRefOnChannel(channel);

            AddRefOnChannelAnimations(channel);


            UpdateResource(channel, true /* skip "on channel" check - we already know that we're on channel */);
        }

        return _duceResource.GetHandle(channel);
    }

    internal override void ReleaseOnChannelCore(DUCE.Channel channel)
    {
        Debug.Assert(_duceResource.IsOnChannel(channel));

        if (_duceResource.ReleaseOnChannel(channel))
        {
            var vTransform = Transform;
            if (vTransform != null) ((DUCE.IResource)vTransform).ReleaseOnChannel(channel);

            ReleaseOnChannelAnimations(channel);
        }
    }

    internal override DUCE.ResourceHandle GetHandleCore(DUCE.Channel channel)
    {
        // Note that we are in a lock here already.
        return _duceResource.GetHandle(channel);
    }

    internal override int GetChannelCountCore()
    {
        // must already be in composition lock here
        return _duceResource.GetChannelCount();
    }

    internal override DUCE.Channel GetChannelCore(int index)
    {
        // Note that we are in a lock here already.
        return _duceResource.GetChannel(index);
    }
}