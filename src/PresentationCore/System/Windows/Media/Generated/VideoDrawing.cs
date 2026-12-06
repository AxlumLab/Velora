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

public sealed partial class VideoDrawing : Drawing
{
    public static readonly DependencyProperty PlayerProperty;
    public static readonly DependencyProperty RectProperty;

    internal static Rect s_Rect = Rect.Empty;


    internal DUCE.MultiChannelResource _duceResource;


    static VideoDrawing()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(VideoDrawing);
        PlayerProperty =
            RegisterProperty("Player",
                typeof(MediaPlayer),
                typeofThis,
                null,
                PlayerPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        RectProperty =
            RegisterProperty("Rect",
                typeof(Rect),
                typeofThis,
                Rect.Empty,
                RectPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
    }


    public MediaPlayer Player
    {
        get => (MediaPlayer)GetValue(PlayerProperty);
        set => SetValueInternal(PlayerProperty, value);
    }

    public Rect Rect
    {
        get => (Rect)GetValue(RectProperty);
        set => SetValueInternal(RectProperty, value);
    }


    public new VideoDrawing Clone()
    {
        return (VideoDrawing)base.Clone();
    }

    public new VideoDrawing CloneCurrentValue()
    {
        return (VideoDrawing)base.CloneCurrentValue();
    }


    private static void PlayerPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (VideoDrawing)d;


        var oldV = (MediaPlayer)e.OldValue;
        var newV = (MediaPlayer)e.NewValue;
        var dispatcher = target.Dispatcher;

        if (dispatcher != null)
        {
            var targetResource = (DUCE.IResource)target;
            using (CompositionEngineLock.Acquire())
            {
                var channelCount = targetResource.GetChannelCount();

                for (var channelIndex = 0; channelIndex < channelCount; channelIndex++)
                {
                    var channel = targetResource.GetChannel(channelIndex);
                    Debug.Assert(!channel.IsOutOfBandChannel);
                    Debug.Assert(!targetResource.GetHandle(channel).IsNull);
                    target.ReleaseResource(oldV, channel);
                    target.AddRefResource(newV, channel);
                }
            }
        }

        target.PropertyChanged(PlayerProperty);
    }

    private static void RectPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (VideoDrawing)d;


        target.PropertyChanged(RectProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new VideoDrawing();
    }


    internal override void UpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        // If we're told we can skip the channel check, then we must be on channel
        Debug.Assert(!skipOnChannelCheck || _duceResource.IsOnChannel(channel));

        if (skipOnChannelCheck || _duceResource.IsOnChannel(channel))
        {
            base.UpdateResource(channel, skipOnChannelCheck);

            // Read values of properties into local variables
            var vPlayer = Player;

            // Obtain handles for properties that implement DUCE.IResource
            var hPlayer = vPlayer != null ? ((DUCE.IResource)vPlayer).GetHandle(channel) : DUCE.ResourceHandle.Null;

            // Obtain handles for animated properties
            var hRectAnimations = GetAnimationResourceHandle(RectProperty, channel);

            // Pack & send command packet
            DUCE.MILCMD_VIDEODRAWING data;
            unsafe
            {
                data.Type = MILCMD.MilCmdVideoDrawing;
                data.Handle = _duceResource.GetHandle(channel);
                data.hPlayer = hPlayer;
                if (hRectAnimations.IsNull) data.Rect = Rect;
                data.hRectAnimations = hRectAnimations;

                // Send packed command structure
                channel.SendCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_VIDEODRAWING));
            }
        }
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_VIDEODRAWING))
        {
            var vPlayer = Player;
            if (vPlayer != null) ((DUCE.IResource)vPlayer).AddRefOnChannel(channel);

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
            var vPlayer = Player;
            if (vPlayer != null) ((DUCE.IResource)vPlayer).ReleaseOnChannel(channel);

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