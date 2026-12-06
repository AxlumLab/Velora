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

public sealed partial class SkewTransform : Transform
{
    internal const double c_AngleX = 0.0;
    internal const double c_AngleY = 0.0;
    internal const double c_CenterX = 0.0;
    internal const double c_CenterY = 0.0;


    public static readonly DependencyProperty AngleXProperty;
    public static readonly DependencyProperty AngleYProperty;
    public static readonly DependencyProperty CenterXProperty;
    public static readonly DependencyProperty CenterYProperty;


    internal DUCE.MultiChannelResource _duceResource;


    static SkewTransform()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(SkewTransform);
        AngleXProperty =
            RegisterProperty("AngleX",
                typeof(double),
                typeofThis,
                0.0,
                AngleXPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        AngleYProperty =
            RegisterProperty("AngleY",
                typeof(double),
                typeofThis,
                0.0,
                AngleYPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        CenterXProperty =
            RegisterProperty("CenterX",
                typeof(double),
                typeofThis,
                0.0,
                CenterXPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        CenterYProperty =
            RegisterProperty("CenterY",
                typeof(double),
                typeofThis,
                0.0,
                CenterYPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
    }


    public double AngleX
    {
        get => (double)GetValue(AngleXProperty);
        set => SetValueInternal(AngleXProperty, value);
    }

    public double AngleY
    {
        get => (double)GetValue(AngleYProperty);
        set => SetValueInternal(AngleYProperty, value);
    }

    public double CenterX
    {
        get => (double)GetValue(CenterXProperty);
        set => SetValueInternal(CenterXProperty, value);
    }

    public double CenterY
    {
        get => (double)GetValue(CenterYProperty);
        set => SetValueInternal(CenterYProperty, value);
    }


    public new SkewTransform Clone()
    {
        return (SkewTransform)base.Clone();
    }

    public new SkewTransform CloneCurrentValue()
    {
        return (SkewTransform)base.CloneCurrentValue();
    }


    private static void AngleXPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (SkewTransform)d;


        target.PropertyChanged(AngleXProperty);
    }

    private static void AngleYPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (SkewTransform)d;


        target.PropertyChanged(AngleYProperty);
    }

    private static void CenterXPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (SkewTransform)d;


        target.PropertyChanged(CenterXProperty);
    }

    private static void CenterYPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (SkewTransform)d;


        target.PropertyChanged(CenterYProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new SkewTransform();
    }


    internal override void UpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        // If we're told we can skip the channel check, then we must be on channel
        Debug.Assert(!skipOnChannelCheck || _duceResource.IsOnChannel(channel));

        if (skipOnChannelCheck || _duceResource.IsOnChannel(channel))
        {
            base.UpdateResource(channel, skipOnChannelCheck);

            // Obtain handles for animated properties
            var hAngleXAnimations = GetAnimationResourceHandle(AngleXProperty, channel);
            var hAngleYAnimations = GetAnimationResourceHandle(AngleYProperty, channel);
            var hCenterXAnimations = GetAnimationResourceHandle(CenterXProperty, channel);
            var hCenterYAnimations = GetAnimationResourceHandle(CenterYProperty, channel);

            // Pack & send command packet
            DUCE.MILCMD_SKEWTRANSFORM data;
            unsafe
            {
                data.Type = MILCMD.MilCmdSkewTransform;
                data.Handle = _duceResource.GetHandle(channel);
                if (hAngleXAnimations.IsNull) data.AngleX = AngleX;
                data.hAngleXAnimations = hAngleXAnimations;
                if (hAngleYAnimations.IsNull) data.AngleY = AngleY;
                data.hAngleYAnimations = hAngleYAnimations;
                if (hCenterXAnimations.IsNull) data.CenterX = CenterX;
                data.hCenterXAnimations = hCenterXAnimations;
                if (hCenterYAnimations.IsNull) data.CenterY = CenterY;
                data.hCenterYAnimations = hCenterYAnimations;

                // Send packed command structure
                channel.SendCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_SKEWTRANSFORM));
            }
        }
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_SKEWTRANSFORM))
        {
            AddRefOnChannelAnimations(channel);


            UpdateResource(channel, true /* skip "on channel" check - we already know that we're on channel */);
        }

        return _duceResource.GetHandle(channel);
    }

    internal override void ReleaseOnChannelCore(DUCE.Channel channel)
    {
        Debug.Assert(_duceResource.IsOnChannel(channel));

        if (_duceResource.ReleaseOnChannel(channel)) ReleaseOnChannelAnimations(channel);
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