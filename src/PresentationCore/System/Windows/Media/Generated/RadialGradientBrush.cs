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

public sealed partial class RadialGradientBrush : GradientBrush
{
    internal const double c_RadiusX = 0.5;
    internal const double c_RadiusY = 0.5;


    public static readonly DependencyProperty CenterProperty;
    public static readonly DependencyProperty RadiusXProperty;
    public static readonly DependencyProperty RadiusYProperty;
    public static readonly DependencyProperty GradientOriginProperty;

    internal static Point s_Center = new(0.5, 0.5);
    internal static Point s_GradientOrigin = new(0.5, 0.5);


    internal DUCE.MultiChannelResource _duceResource;


    static RadialGradientBrush()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(RadialGradientBrush);
        CenterProperty =
            RegisterProperty("Center",
                typeof(Point),
                typeofThis,
                new Point(0.5, 0.5),
                CenterPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        RadiusXProperty =
            RegisterProperty("RadiusX",
                typeof(double),
                typeofThis,
                0.5,
                RadiusXPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        RadiusYProperty =
            RegisterProperty("RadiusY",
                typeof(double),
                typeofThis,
                0.5,
                RadiusYPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        GradientOriginProperty =
            RegisterProperty("GradientOrigin",
                typeof(Point),
                typeofThis,
                new Point(0.5, 0.5),
                GradientOriginPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
    }


    public Point Center
    {
        get => (Point)GetValue(CenterProperty);
        set => SetValueInternal(CenterProperty, value);
    }

    public double RadiusX
    {
        get => (double)GetValue(RadiusXProperty);
        set => SetValueInternal(RadiusXProperty, value);
    }

    public double RadiusY
    {
        get => (double)GetValue(RadiusYProperty);
        set => SetValueInternal(RadiusYProperty, value);
    }

    public Point GradientOrigin
    {
        get => (Point)GetValue(GradientOriginProperty);
        set => SetValueInternal(GradientOriginProperty, value);
    }


    //
    //  This property finds the correct initial size for the _effectiveValues store on the
    //  current DependencyObject as a performance optimization
    //
    //  This includes:
    //    GradientStops
    //
    internal override int EffectiveValuesInitialSize => 1;


    public new RadialGradientBrush Clone()
    {
        return (RadialGradientBrush)base.Clone();
    }

    public new RadialGradientBrush CloneCurrentValue()
    {
        return (RadialGradientBrush)base.CloneCurrentValue();
    }


    private static void CenterPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (RadialGradientBrush)d;


        target.PropertyChanged(CenterProperty);
    }

    private static void RadiusXPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (RadialGradientBrush)d;


        target.PropertyChanged(RadiusXProperty);
    }

    private static void RadiusYPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (RadialGradientBrush)d;


        target.PropertyChanged(RadiusYProperty);
    }

    private static void GradientOriginPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (RadialGradientBrush)d;


        target.PropertyChanged(GradientOriginProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new RadialGradientBrush();
    }


    internal override void UpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        ManualUpdateResource(channel, skipOnChannelCheck);
        base.UpdateResource(channel, skipOnChannelCheck);
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_RADIALGRADIENTBRUSH))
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