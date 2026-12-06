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

public sealed partial class ScaleTransform : Transform
{
    internal const double c_ScaleX = 1.0;
    internal const double c_ScaleY = 1.0;
    internal const double c_CenterX = 0.0;
    internal const double c_CenterY = 0.0;


    public static readonly DependencyProperty ScaleXProperty;
    public static readonly DependencyProperty ScaleYProperty;
    public static readonly DependencyProperty CenterXProperty;
    public static readonly DependencyProperty CenterYProperty;


    internal DUCE.MultiChannelResource _duceResource;


    static ScaleTransform()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(ScaleTransform);
        ScaleXProperty =
            RegisterProperty("ScaleX",
                typeof(double),
                typeofThis,
                1.0,
                ScaleXPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        ScaleYProperty =
            RegisterProperty("ScaleY",
                typeof(double),
                typeofThis,
                1.0,
                ScaleYPropertyChanged,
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


    public double ScaleX
    {
        get => (double)GetValue(ScaleXProperty);
        set => SetValueInternal(ScaleXProperty, value);
    }

    public double ScaleY
    {
        get => (double)GetValue(ScaleYProperty);
        set => SetValueInternal(ScaleYProperty, value);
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


    public new ScaleTransform Clone()
    {
        return (ScaleTransform)base.Clone();
    }

    public new ScaleTransform CloneCurrentValue()
    {
        return (ScaleTransform)base.CloneCurrentValue();
    }


    private static void ScaleXPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (ScaleTransform)d;


        target.PropertyChanged(ScaleXProperty);
    }

    private static void ScaleYPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (ScaleTransform)d;


        target.PropertyChanged(ScaleYProperty);
    }

    private static void CenterXPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (ScaleTransform)d;


        target.PropertyChanged(CenterXProperty);
    }

    private static void CenterYPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (ScaleTransform)d;


        target.PropertyChanged(CenterYProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new ScaleTransform();
    }


    internal override void UpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        // If we're told we can skip the channel check, then we must be on channel
        Debug.Assert(!skipOnChannelCheck || _duceResource.IsOnChannel(channel));

        if (skipOnChannelCheck || _duceResource.IsOnChannel(channel))
        {
            base.UpdateResource(channel, skipOnChannelCheck);

            // Obtain handles for animated properties
            var hScaleXAnimations = GetAnimationResourceHandle(ScaleXProperty, channel);
            var hScaleYAnimations = GetAnimationResourceHandle(ScaleYProperty, channel);
            var hCenterXAnimations = GetAnimationResourceHandle(CenterXProperty, channel);
            var hCenterYAnimations = GetAnimationResourceHandle(CenterYProperty, channel);

            // Pack & send command packet
            DUCE.MILCMD_SCALETRANSFORM data;
            unsafe
            {
                data.Type = MILCMD.MilCmdScaleTransform;
                data.Handle = _duceResource.GetHandle(channel);
                if (hScaleXAnimations.IsNull) data.ScaleX = ScaleX;
                data.hScaleXAnimations = hScaleXAnimations;
                if (hScaleYAnimations.IsNull) data.ScaleY = ScaleY;
                data.hScaleYAnimations = hScaleYAnimations;
                if (hCenterXAnimations.IsNull) data.CenterX = CenterX;
                data.hCenterXAnimations = hCenterXAnimations;
                if (hCenterYAnimations.IsNull) data.CenterY = CenterY;
                data.hCenterYAnimations = hCenterYAnimations;

                // Send packed command structure
                channel.SendCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_SCALETRANSFORM));
            }
        }
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_SCALETRANSFORM))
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