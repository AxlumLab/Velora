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

public sealed partial class TranslateTransform : Transform
{
    internal const double c_X = 0.0;
    internal const double c_Y = 0.0;


    public static readonly DependencyProperty XProperty;
    public static readonly DependencyProperty YProperty;


    internal DUCE.MultiChannelResource _duceResource;


    static TranslateTransform()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(TranslateTransform);
        XProperty =
            RegisterProperty("X",
                typeof(double),
                typeofThis,
                0.0,
                XPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        YProperty =
            RegisterProperty("Y",
                typeof(double),
                typeofThis,
                0.0,
                YPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
    }


    public double X
    {
        get => (double)GetValue(XProperty);
        set => SetValueInternal(XProperty, value);
    }

    public double Y
    {
        get => (double)GetValue(YProperty);
        set => SetValueInternal(YProperty, value);
    }


    public new TranslateTransform Clone()
    {
        return (TranslateTransform)base.Clone();
    }

    public new TranslateTransform CloneCurrentValue()
    {
        return (TranslateTransform)base.CloneCurrentValue();
    }


    private static void XPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (TranslateTransform)d;


        target.PropertyChanged(XProperty);
    }

    private static void YPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (TranslateTransform)d;


        target.PropertyChanged(YProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new TranslateTransform();
    }


    internal override void UpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        // If we're told we can skip the channel check, then we must be on channel
        Debug.Assert(!skipOnChannelCheck || _duceResource.IsOnChannel(channel));

        if (skipOnChannelCheck || _duceResource.IsOnChannel(channel))
        {
            base.UpdateResource(channel, skipOnChannelCheck);

            // Obtain handles for animated properties
            var hXAnimations = GetAnimationResourceHandle(XProperty, channel);
            var hYAnimations = GetAnimationResourceHandle(YProperty, channel);

            // Pack & send command packet
            DUCE.MILCMD_TRANSLATETRANSFORM data;
            unsafe
            {
                data.Type = MILCMD.MilCmdTranslateTransform;
                data.Handle = _duceResource.GetHandle(channel);
                if (hXAnimations.IsNull) data.X = X;
                data.hXAnimations = hXAnimations;
                if (hYAnimations.IsNull) data.Y = Y;
                data.hYAnimations = hYAnimations;

                // Send packed command structure
                channel.SendCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_TRANSLATETRANSFORM));
            }
        }
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_TRANSLATETRANSFORM))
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