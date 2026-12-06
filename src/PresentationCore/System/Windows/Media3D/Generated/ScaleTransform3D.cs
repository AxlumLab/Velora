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

public sealed partial class ScaleTransform3D : AffineTransform3D
{
    internal const double c_ScaleX = 1.0;
    internal const double c_ScaleY = 1.0;
    internal const double c_ScaleZ = 1.0;
    internal const double c_CenterX = 0.0;
    internal const double c_CenterY = 0.0;
    internal const double c_CenterZ = 0.0;


    public static readonly DependencyProperty ScaleXProperty;
    public static readonly DependencyProperty ScaleYProperty;
    public static readonly DependencyProperty ScaleZProperty;
    public static readonly DependencyProperty CenterXProperty;
    public static readonly DependencyProperty CenterYProperty;
    public static readonly DependencyProperty CenterZProperty;
    private double _cachedCenterXValue;
    private double _cachedCenterYValue;
    private double _cachedCenterZValue;


    private double _cachedScaleXValue = 1.0;
    private double _cachedScaleYValue = 1.0;
    private double _cachedScaleZValue = 1.0;

    internal DUCE.MultiChannelResource _duceResource;


    static ScaleTransform3D()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(ScaleTransform3D);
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
        ScaleZProperty =
            RegisterProperty("ScaleZ",
                typeof(double),
                typeofThis,
                1.0,
                ScaleZPropertyChanged,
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
        CenterZProperty =
            RegisterProperty("CenterZ",
                typeof(double),
                typeofThis,
                0.0,
                CenterZPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
    }


    public double ScaleX
    {
        get
        {
            ReadPreamble();
            return _cachedScaleXValue;
        }
        set => SetValueInternal(ScaleXProperty, value);
    }

    public double ScaleY
    {
        get
        {
            ReadPreamble();
            return _cachedScaleYValue;
        }
        set => SetValueInternal(ScaleYProperty, value);
    }

    public double ScaleZ
    {
        get
        {
            ReadPreamble();
            return _cachedScaleZValue;
        }
        set => SetValueInternal(ScaleZProperty, value);
    }

    public double CenterX
    {
        get
        {
            ReadPreamble();
            return _cachedCenterXValue;
        }
        set => SetValueInternal(CenterXProperty, value);
    }

    public double CenterY
    {
        get
        {
            ReadPreamble();
            return _cachedCenterYValue;
        }
        set => SetValueInternal(CenterYProperty, value);
    }

    public double CenterZ
    {
        get
        {
            ReadPreamble();
            return _cachedCenterZValue;
        }
        set => SetValueInternal(CenterZProperty, value);
    }


    public new ScaleTransform3D Clone()
    {
        return (ScaleTransform3D)base.Clone();
    }

    public new ScaleTransform3D CloneCurrentValue()
    {
        return (ScaleTransform3D)base.CloneCurrentValue();
    }


    private static void ScaleXPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (ScaleTransform3D)d;

        target._cachedScaleXValue = (double)e.NewValue;


        target.PropertyChanged(ScaleXProperty);
    }

    private static void ScaleYPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (ScaleTransform3D)d;

        target._cachedScaleYValue = (double)e.NewValue;


        target.PropertyChanged(ScaleYProperty);
    }

    private static void ScaleZPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (ScaleTransform3D)d;

        target._cachedScaleZValue = (double)e.NewValue;


        target.PropertyChanged(ScaleZProperty);
    }

    private static void CenterXPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (ScaleTransform3D)d;

        target._cachedCenterXValue = (double)e.NewValue;


        target.PropertyChanged(CenterXProperty);
    }

    private static void CenterYPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (ScaleTransform3D)d;

        target._cachedCenterYValue = (double)e.NewValue;


        target.PropertyChanged(CenterYProperty);
    }

    private static void CenterZPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (ScaleTransform3D)d;

        target._cachedCenterZValue = (double)e.NewValue;


        target.PropertyChanged(CenterZProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new ScaleTransform3D();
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
            var hScaleZAnimations = GetAnimationResourceHandle(ScaleZProperty, channel);
            var hCenterXAnimations = GetAnimationResourceHandle(CenterXProperty, channel);
            var hCenterYAnimations = GetAnimationResourceHandle(CenterYProperty, channel);
            var hCenterZAnimations = GetAnimationResourceHandle(CenterZProperty, channel);

            // Pack & send command packet
            DUCE.MILCMD_SCALETRANSFORM3D data;
            unsafe
            {
                data.Type = MILCMD.MilCmdScaleTransform3D;
                data.Handle = _duceResource.GetHandle(channel);
                if (hScaleXAnimations.IsNull) data.scaleX = ScaleX;
                data.hScaleXAnimations = hScaleXAnimations;
                if (hScaleYAnimations.IsNull) data.scaleY = ScaleY;
                data.hScaleYAnimations = hScaleYAnimations;
                if (hScaleZAnimations.IsNull) data.scaleZ = ScaleZ;
                data.hScaleZAnimations = hScaleZAnimations;
                if (hCenterXAnimations.IsNull) data.centerX = CenterX;
                data.hCenterXAnimations = hCenterXAnimations;
                if (hCenterYAnimations.IsNull) data.centerY = CenterY;
                data.hCenterYAnimations = hCenterYAnimations;
                if (hCenterZAnimations.IsNull) data.centerZ = CenterZ;
                data.hCenterZAnimations = hCenterZAnimations;

                // Send packed command structure
                channel.SendCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_SCALETRANSFORM3D));
            }
        }
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_SCALETRANSFORM3D))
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