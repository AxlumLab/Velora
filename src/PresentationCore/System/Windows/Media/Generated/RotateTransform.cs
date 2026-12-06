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

public sealed partial class RotateTransform : Transform
{
    internal const double c_Angle = 0.0;
    internal const double c_CenterX = 0.0;
    internal const double c_CenterY = 0.0;


    public static readonly DependencyProperty AngleProperty;
    public static readonly DependencyProperty CenterXProperty;
    public static readonly DependencyProperty CenterYProperty;


    internal DUCE.MultiChannelResource _duceResource;


    static RotateTransform()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(RotateTransform);
        AngleProperty =
            RegisterProperty("Angle",
                typeof(double),
                typeofThis,
                0.0,
                AnglePropertyChanged,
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


    public double Angle
    {
        get => (double)GetValue(AngleProperty);
        set => SetValueInternal(AngleProperty, value);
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


    public new RotateTransform Clone()
    {
        return (RotateTransform)base.Clone();
    }

    public new RotateTransform CloneCurrentValue()
    {
        return (RotateTransform)base.CloneCurrentValue();
    }


    private static void AnglePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (RotateTransform)d;


        target.PropertyChanged(AngleProperty);
    }

    private static void CenterXPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (RotateTransform)d;


        target.PropertyChanged(CenterXProperty);
    }

    private static void CenterYPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (RotateTransform)d;


        target.PropertyChanged(CenterYProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new RotateTransform();
    }


    internal override void UpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        // If we're told we can skip the channel check, then we must be on channel
        Debug.Assert(!skipOnChannelCheck || _duceResource.IsOnChannel(channel));

        if (skipOnChannelCheck || _duceResource.IsOnChannel(channel))
        {
            base.UpdateResource(channel, skipOnChannelCheck);

            // Obtain handles for animated properties
            var hAngleAnimations = GetAnimationResourceHandle(AngleProperty, channel);
            var hCenterXAnimations = GetAnimationResourceHandle(CenterXProperty, channel);
            var hCenterYAnimations = GetAnimationResourceHandle(CenterYProperty, channel);

            // Pack & send command packet
            DUCE.MILCMD_ROTATETRANSFORM data;
            unsafe
            {
                data.Type = MILCMD.MilCmdRotateTransform;
                data.Handle = _duceResource.GetHandle(channel);
                if (hAngleAnimations.IsNull) data.Angle = Angle;
                data.hAngleAnimations = hAngleAnimations;
                if (hCenterXAnimations.IsNull) data.CenterX = CenterX;
                data.hCenterXAnimations = hCenterXAnimations;
                if (hCenterYAnimations.IsNull) data.CenterY = CenterY;
                data.hCenterYAnimations = hCenterYAnimations;

                // Send packed command structure
                channel.SendCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_ROTATETRANSFORM));
            }
        }
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_ROTATETRANSFORM))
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