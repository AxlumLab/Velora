// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Media.Composition;
using MS.Internal.KnownBoxes;

namespace System.Windows.Media;

public sealed partial class BitmapCache : CacheMode
{
    internal const double c_RenderAtScale = 1.0;
    internal const bool c_SnapsToDevicePixels = false;
    internal const bool c_EnableClearType = false;


    public static readonly DependencyProperty RenderAtScaleProperty;
    public static readonly DependencyProperty SnapsToDevicePixelsProperty;
    public static readonly DependencyProperty EnableClearTypeProperty;


    internal DUCE.MultiChannelResource _duceResource;


    static BitmapCache()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(BitmapCache);
        RenderAtScaleProperty =
            RegisterProperty("RenderAtScale",
                typeof(double),
                typeofThis,
                1.0,
                RenderAtScalePropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        SnapsToDevicePixelsProperty =
            RegisterProperty("SnapsToDevicePixels",
                typeof(bool),
                typeofThis,
                false,
                SnapsToDevicePixelsPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        EnableClearTypeProperty =
            RegisterProperty("EnableClearType",
                typeof(bool),
                typeofThis,
                false,
                EnableClearTypePropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public double RenderAtScale
    {
        get => (double)GetValue(RenderAtScaleProperty);
        set => SetValueInternal(RenderAtScaleProperty, value);
    }

    public bool SnapsToDevicePixels
    {
        get => (bool)GetValue(SnapsToDevicePixelsProperty);
        set => SetValueInternal(SnapsToDevicePixelsProperty, BooleanBoxes.Box(value));
    }

    public bool EnableClearType
    {
        get => (bool)GetValue(EnableClearTypeProperty);
        set => SetValueInternal(EnableClearTypeProperty, BooleanBoxes.Box(value));
    }


    public new BitmapCache Clone()
    {
        return (BitmapCache)base.Clone();
    }

    public new BitmapCache CloneCurrentValue()
    {
        return (BitmapCache)base.CloneCurrentValue();
    }


    private static void RenderAtScalePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (BitmapCache)d;


        target.PropertyChanged(RenderAtScaleProperty);
    }

    private static void SnapsToDevicePixelsPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (BitmapCache)d;


        target.PropertyChanged(SnapsToDevicePixelsProperty);
    }

    private static void EnableClearTypePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (BitmapCache)d;


        target.PropertyChanged(EnableClearTypeProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new BitmapCache();
    }


    internal override void UpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        // If we're told we can skip the channel check, then we must be on channel
        Debug.Assert(!skipOnChannelCheck || _duceResource.IsOnChannel(channel));

        if (skipOnChannelCheck || _duceResource.IsOnChannel(channel))
        {
            base.UpdateResource(channel, skipOnChannelCheck);

            // Obtain handles for animated properties
            var hRenderAtScaleAnimations = GetAnimationResourceHandle(RenderAtScaleProperty, channel);

            // Pack & send command packet
            DUCE.MILCMD_BITMAPCACHE data;
            unsafe
            {
                data.Type = MILCMD.MilCmdBitmapCache;
                data.Handle = _duceResource.GetHandle(channel);
                if (hRenderAtScaleAnimations.IsNull) data.RenderAtScale = RenderAtScale;
                data.hRenderAtScaleAnimations = hRenderAtScaleAnimations;
                data.SnapsToDevicePixels = CompositionResourceManager.BooleanToUInt32(SnapsToDevicePixels);
                data.EnableClearType = CompositionResourceManager.BooleanToUInt32(EnableClearType);

                // Send packed command structure
                channel.SendCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_BITMAPCACHE));
            }
        }
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_BITMAPCACHE))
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