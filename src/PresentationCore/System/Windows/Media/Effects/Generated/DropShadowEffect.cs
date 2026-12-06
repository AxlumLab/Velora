// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Media.Composition;

namespace System.Windows.Media.Effects;

public sealed partial class DropShadowEffect : Effect
{
    internal const double c_ShadowDepth = 5.0;
    internal const double c_Direction = 315.0;
    internal const double c_Opacity = 1.0;
    internal const double c_BlurRadius = 5.0;
    internal const RenderingBias c_RenderingBias = RenderingBias.Performance;


    public static readonly DependencyProperty ShadowDepthProperty;
    public static readonly DependencyProperty ColorProperty;
    public static readonly DependencyProperty DirectionProperty;
    public static readonly DependencyProperty OpacityProperty;
    public static readonly DependencyProperty BlurRadiusProperty;
    public static readonly DependencyProperty RenderingBiasProperty;
    internal static Color s_Color = Colors.Black;


    internal DUCE.MultiChannelResource _duceResource;


    static DropShadowEffect()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(DropShadowEffect);
        ShadowDepthProperty =
            RegisterProperty("ShadowDepth",
                typeof(double),
                typeofThis,
                5.0,
                ShadowDepthPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        ColorProperty =
            RegisterProperty("Color",
                typeof(Color),
                typeofThis,
                Colors.Black,
                ColorPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        DirectionProperty =
            RegisterProperty("Direction",
                typeof(double),
                typeofThis,
                315.0,
                DirectionPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        OpacityProperty =
            RegisterProperty("Opacity",
                typeof(double),
                typeofThis,
                1.0,
                OpacityPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        BlurRadiusProperty =
            RegisterProperty("BlurRadius",
                typeof(double),
                typeofThis,
                5.0,
                BlurRadiusPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        RenderingBiasProperty =
            RegisterProperty("RenderingBias",
                typeof(RenderingBias),
                typeofThis,
                RenderingBias.Performance,
                RenderingBiasPropertyChanged,
                ValidateEnums.IsRenderingBiasValid,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public double ShadowDepth
    {
        get => (double)GetValue(ShadowDepthProperty);
        set => SetValueInternal(ShadowDepthProperty, value);
    }

    public Color Color
    {
        get => (Color)GetValue(ColorProperty);
        set => SetValueInternal(ColorProperty, value);
    }

    public double Direction
    {
        get => (double)GetValue(DirectionProperty);
        set => SetValueInternal(DirectionProperty, value);
    }

    public double Opacity
    {
        get => (double)GetValue(OpacityProperty);
        set => SetValueInternal(OpacityProperty, value);
    }

    public double BlurRadius
    {
        get => (double)GetValue(BlurRadiusProperty);
        set => SetValueInternal(BlurRadiusProperty, value);
    }

    public RenderingBias RenderingBias
    {
        get => (RenderingBias)GetValue(RenderingBiasProperty);
        set => SetValueInternal(RenderingBiasProperty, value);
    }


    public new DropShadowEffect Clone()
    {
        return (DropShadowEffect)base.Clone();
    }

    public new DropShadowEffect CloneCurrentValue()
    {
        return (DropShadowEffect)base.CloneCurrentValue();
    }


    private static void ShadowDepthPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (DropShadowEffect)d;


        target.PropertyChanged(ShadowDepthProperty);
    }

    private static void ColorPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (DropShadowEffect)d;


        target.PropertyChanged(ColorProperty);
    }

    private static void DirectionPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (DropShadowEffect)d;


        target.PropertyChanged(DirectionProperty);
    }

    private static void OpacityPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (DropShadowEffect)d;


        target.PropertyChanged(OpacityProperty);
    }

    private static void BlurRadiusPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (DropShadowEffect)d;


        target.PropertyChanged(BlurRadiusProperty);
    }

    private static void RenderingBiasPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (DropShadowEffect)d;


        target.PropertyChanged(RenderingBiasProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new DropShadowEffect();
    }


    internal override void UpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        // If we're told we can skip the channel check, then we must be on channel
        Debug.Assert(!skipOnChannelCheck || _duceResource.IsOnChannel(channel));

        if (skipOnChannelCheck || _duceResource.IsOnChannel(channel))
        {
            base.UpdateResource(channel, skipOnChannelCheck);

            // Obtain handles for animated properties
            var hShadowDepthAnimations = GetAnimationResourceHandle(ShadowDepthProperty, channel);
            var hColorAnimations = GetAnimationResourceHandle(ColorProperty, channel);
            var hDirectionAnimations = GetAnimationResourceHandle(DirectionProperty, channel);
            var hOpacityAnimations = GetAnimationResourceHandle(OpacityProperty, channel);
            var hBlurRadiusAnimations = GetAnimationResourceHandle(BlurRadiusProperty, channel);

            // Pack & send command packet
            DUCE.MILCMD_DROPSHADOWEFFECT data;
            unsafe
            {
                data.Type = MILCMD.MilCmdDropShadowEffect;
                data.Handle = _duceResource.GetHandle(channel);
                if (hShadowDepthAnimations.IsNull) data.ShadowDepth = ShadowDepth;
                data.hShadowDepthAnimations = hShadowDepthAnimations;
                if (hColorAnimations.IsNull) data.Color = CompositionResourceManager.ColorToMilColorF(Color);
                data.hColorAnimations = hColorAnimations;
                if (hDirectionAnimations.IsNull) data.Direction = Direction;
                data.hDirectionAnimations = hDirectionAnimations;
                if (hOpacityAnimations.IsNull) data.Opacity = Opacity;
                data.hOpacityAnimations = hOpacityAnimations;
                if (hBlurRadiusAnimations.IsNull) data.BlurRadius = BlurRadius;
                data.hBlurRadiusAnimations = hBlurRadiusAnimations;
                data.RenderingBias = RenderingBias;

                // Send packed command structure
                channel.SendCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_DROPSHADOWEFFECT));
            }
        }
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_DROPSHADOWEFFECT))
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