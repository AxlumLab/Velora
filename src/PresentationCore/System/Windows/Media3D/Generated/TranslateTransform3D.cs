// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Media.Composition;

namespace System.Windows.Media.Media3D;

public sealed partial class TranslateTransform3D : AffineTransform3D
{
    internal const double c_OffsetX = 0.0;
    internal const double c_OffsetY = 0.0;
    internal const double c_OffsetZ = 0.0;


    public static readonly DependencyProperty OffsetXProperty;
    public static readonly DependencyProperty OffsetYProperty;
    public static readonly DependencyProperty OffsetZProperty;


    private double _cachedOffsetXValue;
    private double _cachedOffsetYValue;
    private double _cachedOffsetZValue;

    internal DUCE.MultiChannelResource _duceResource;


    static TranslateTransform3D()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(TranslateTransform3D);
        OffsetXProperty =
            RegisterProperty("OffsetX",
                typeof(double),
                typeofThis,
                0.0,
                OffsetXPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        OffsetYProperty =
            RegisterProperty("OffsetY",
                typeof(double),
                typeofThis,
                0.0,
                OffsetYPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        OffsetZProperty =
            RegisterProperty("OffsetZ",
                typeof(double),
                typeofThis,
                0.0,
                OffsetZPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
    }


    public double OffsetX
    {
        get
        {
            ReadPreamble();
            return _cachedOffsetXValue;
        }
        set => SetValueInternal(OffsetXProperty, value);
    }

    public double OffsetY
    {
        get
        {
            ReadPreamble();
            return _cachedOffsetYValue;
        }
        set => SetValueInternal(OffsetYProperty, value);
    }

    public double OffsetZ
    {
        get
        {
            ReadPreamble();
            return _cachedOffsetZValue;
        }
        set => SetValueInternal(OffsetZProperty, value);
    }


    public new TranslateTransform3D Clone()
    {
        return (TranslateTransform3D)base.Clone();
    }

    public new TranslateTransform3D CloneCurrentValue()
    {
        return (TranslateTransform3D)base.CloneCurrentValue();
    }


    private static void OffsetXPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (TranslateTransform3D)d;

        target._cachedOffsetXValue = (double)e.NewValue;


        target.PropertyChanged(OffsetXProperty);
    }

    private static void OffsetYPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (TranslateTransform3D)d;

        target._cachedOffsetYValue = (double)e.NewValue;


        target.PropertyChanged(OffsetYProperty);
    }

    private static void OffsetZPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (TranslateTransform3D)d;

        target._cachedOffsetZValue = (double)e.NewValue;


        target.PropertyChanged(OffsetZProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new TranslateTransform3D();
    }


    internal override void UpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        // If we're told we can skip the channel check, then we must be on channel
        Debug.Assert(!skipOnChannelCheck || _duceResource.IsOnChannel(channel));

        if (skipOnChannelCheck || _duceResource.IsOnChannel(channel))
        {
            base.UpdateResource(channel, skipOnChannelCheck);

            // Obtain handles for animated properties
            var hOffsetXAnimations = GetAnimationResourceHandle(OffsetXProperty, channel);
            var hOffsetYAnimations = GetAnimationResourceHandle(OffsetYProperty, channel);
            var hOffsetZAnimations = GetAnimationResourceHandle(OffsetZProperty, channel);

            // Pack & send command packet
            DUCE.MILCMD_TRANSLATETRANSFORM3D data;
            unsafe
            {
                data.Type = MILCMD.MilCmdTranslateTransform3D;
                data.Handle = _duceResource.GetHandle(channel);
                if (hOffsetXAnimations.IsNull) data.offsetX = OffsetX;
                data.hOffsetXAnimations = hOffsetXAnimations;
                if (hOffsetYAnimations.IsNull) data.offsetY = OffsetY;
                data.hOffsetYAnimations = hOffsetYAnimations;
                if (hOffsetZAnimations.IsNull) data.offsetZ = OffsetZ;
                data.hOffsetZAnimations = hOffsetZAnimations;

                // Send packed command structure
                channel.SendCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_TRANSLATETRANSFORM3D));
            }
        }
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_TRANSLATETRANSFORM3D))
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