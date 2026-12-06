// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Media.Composition;

namespace System.Windows.Media;

public sealed partial class LinearGradientBrush : GradientBrush
{
    public static readonly DependencyProperty StartPointProperty;
    public static readonly DependencyProperty EndPointProperty;

    internal static Point s_StartPoint = new(0, 0);
    internal static Point s_EndPoint = new(1, 1);


    internal DUCE.MultiChannelResource _duceResource;


    static LinearGradientBrush()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(LinearGradientBrush);
        StartPointProperty =
            RegisterProperty("StartPoint",
                typeof(Point),
                typeofThis,
                new Point(0, 0),
                StartPointPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        EndPointProperty =
            RegisterProperty("EndPoint",
                typeof(Point),
                typeofThis,
                new Point(1, 1),
                EndPointPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
    }


    public Point StartPoint
    {
        get => (Point)GetValue(StartPointProperty);
        set => SetValueInternal(StartPointProperty, value);
    }

    public Point EndPoint
    {
        get => (Point)GetValue(EndPointProperty);
        set => SetValueInternal(EndPointProperty, value);
    }


    //
    //  This property finds the correct initial size for the _effectiveValues store on the
    //  current DependencyObject as a performance optimization
    //
    //  This includes:
    //    GradientStops
    //    StartPoint
    //    EndPoint
    //
    internal override int EffectiveValuesInitialSize => 3;


    public new LinearGradientBrush Clone()
    {
        return (LinearGradientBrush)base.Clone();
    }

    public new LinearGradientBrush CloneCurrentValue()
    {
        return (LinearGradientBrush)base.CloneCurrentValue();
    }


    private static void StartPointPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (LinearGradientBrush)d;


        target.PropertyChanged(StartPointProperty);
    }

    private static void EndPointPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (LinearGradientBrush)d;


        target.PropertyChanged(EndPointProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new LinearGradientBrush();
    }


    internal override void UpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        ManualUpdateResource(channel, skipOnChannelCheck);
        base.UpdateResource(channel, skipOnChannelCheck);
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_LINEARGRADIENTBRUSH))
        {
            var vTransform = Transform;
            if (vTransform != null) ((DUCE.IResource)vTransform).AddRefOnChannel(channel);
            var vRelativeTransform = RelativeTransform;
            if (vRelativeTransform != null) ((DUCE.IResource)vRelativeTransform).AddRefOnChannel(channel);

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
            var vRelativeTransform = RelativeTransform;
            if (vRelativeTransform != null) ((DUCE.IResource)vRelativeTransform).ReleaseOnChannel(channel);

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