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

public sealed partial class BlurEffect : Effect
{
    internal const double c_Radius = 5.0;
    internal const KernelType c_KernelType = KernelType.Gaussian;
    internal const RenderingBias c_RenderingBias = RenderingBias.Performance;


    public static readonly DependencyProperty RadiusProperty;
    public static readonly DependencyProperty KernelTypeProperty;
    public static readonly DependencyProperty RenderingBiasProperty;


    internal DUCE.MultiChannelResource _duceResource;


    static BlurEffect()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(BlurEffect);
        RadiusProperty =
            RegisterProperty("Radius",
                typeof(double),
                typeofThis,
                5.0,
                RadiusPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        KernelTypeProperty =
            RegisterProperty("KernelType",
                typeof(KernelType),
                typeofThis,
                KernelType.Gaussian,
                KernelTypePropertyChanged,
                ValidateEnums.IsKernelTypeValid,
                /* isIndependentlyAnimated  = */ false,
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


    public double Radius
    {
        get => (double)GetValue(RadiusProperty);
        set => SetValueInternal(RadiusProperty, value);
    }

    public KernelType KernelType
    {
        get => (KernelType)GetValue(KernelTypeProperty);
        set => SetValueInternal(KernelTypeProperty, value);
    }

    public RenderingBias RenderingBias
    {
        get => (RenderingBias)GetValue(RenderingBiasProperty);
        set => SetValueInternal(RenderingBiasProperty, value);
    }


    public new BlurEffect Clone()
    {
        return (BlurEffect)base.Clone();
    }

    public new BlurEffect CloneCurrentValue()
    {
        return (BlurEffect)base.CloneCurrentValue();
    }


    private static void RadiusPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (BlurEffect)d;


        target.PropertyChanged(RadiusProperty);
    }

    private static void KernelTypePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (BlurEffect)d;


        target.PropertyChanged(KernelTypeProperty);
    }

    private static void RenderingBiasPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (BlurEffect)d;


        target.PropertyChanged(RenderingBiasProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new BlurEffect();
    }


    internal override void UpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        // If we're told we can skip the channel check, then we must be on channel
        Debug.Assert(!skipOnChannelCheck || _duceResource.IsOnChannel(channel));

        if (skipOnChannelCheck || _duceResource.IsOnChannel(channel))
        {
            base.UpdateResource(channel, skipOnChannelCheck);

            // Obtain handles for animated properties
            var hRadiusAnimations = GetAnimationResourceHandle(RadiusProperty, channel);

            // Pack & send command packet
            DUCE.MILCMD_BLUREFFECT data;
            unsafe
            {
                data.Type = MILCMD.MilCmdBlurEffect;
                data.Handle = _duceResource.GetHandle(channel);
                if (hRadiusAnimations.IsNull) data.Radius = Radius;
                data.hRadiusAnimations = hRadiusAnimations;
                data.KernelType = KernelType;
                data.RenderingBias = RenderingBias;

                // Send packed command structure
                channel.SendCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_BLUREFFECT));
            }
        }
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_BLUREFFECT))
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