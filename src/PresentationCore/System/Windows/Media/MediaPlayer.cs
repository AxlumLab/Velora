// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Media.Animation;
using System.Windows.Media.Composition;

namespace System.Windows.Media;

public class MediaPlayer : Animatable, DUCE.IResource
{
    internal DUCE.ShareableDUCEMultiChannelResource _duceResource;


    private MediaPlayerState _mediaPlayerState;

    private bool _needsUpdate;

    private EventHandler _newFrameHandler;

    public bool IsBuffering
    {
        get
        {
            ReadPreamble();

            return _mediaPlayerState.IsBuffering;
        }
    }

    public bool CanPause
    {
        get
        {
            ReadPreamble();

            return _mediaPlayerState.CanPause;
        }
    }

    public double DownloadProgress
    {
        get
        {
            ReadPreamble();

            return _mediaPlayerState.DownloadProgress;
        }
    }

    public double BufferingProgress
    {
        get
        {
            ReadPreamble();

            return _mediaPlayerState.BufferingProgress;
        }
    }

    public int NaturalVideoHeight
    {
        get
        {
            ReadPreamble();

            return _mediaPlayerState.NaturalVideoHeight;
        }
    }

    public int NaturalVideoWidth
    {
        get
        {
            ReadPreamble();

            return _mediaPlayerState.NaturalVideoWidth;
        }
    }

    public bool HasAudio
    {
        get
        {
            ReadPreamble();

            return _mediaPlayerState.HasAudio;
        }
    }

    public bool HasVideo
    {
        get
        {
            ReadPreamble();

            return _mediaPlayerState.HasVideo;
        }
    }

    public Uri Source
    {
        get
        {
            ReadPreamble();

            return _mediaPlayerState.Source;
        }
    }

    public double Volume
    {
        get
        {
            ReadPreamble();

            return _mediaPlayerState.Volume;
        }

        set
        {
            WritePreamble();

            _mediaPlayerState.Volume = value;
        }
    }

    public double Balance
    {
        get
        {
            ReadPreamble();

            return _mediaPlayerState.Balance;
        }

        set
        {
            WritePreamble();

            _mediaPlayerState.Balance = value;
        }
    }

    public bool ScrubbingEnabled
    {
        get
        {
            ReadPreamble();

            return _mediaPlayerState.ScrubbingEnabled;
        }

        set
        {
            WritePreamble();

            _mediaPlayerState.ScrubbingEnabled = value;
        }
    }

    public bool IsMuted
    {
        get
        {
            ReadPreamble();

            return _mediaPlayerState.IsMuted;
        }

        set
        {
            WritePreamble();

            _mediaPlayerState.IsMuted = value;
        }
    }

    public Duration NaturalDuration
    {
        get
        {
            ReadPreamble();

            return _mediaPlayerState.NaturalDuration;
        }
    }

    public TimeSpan Position
    {
        get
        {
            ReadPreamble();

            return _mediaPlayerState.Position;
        }

        set
        {
            WritePreamble();

            _mediaPlayerState.Position = value;
        }
    }

    public double SpeedRatio
    {
        get
        {
            ReadPreamble();

            return _mediaPlayerState.SpeedRatio;
        }

        set
        {
            WritePreamble();

            _mediaPlayerState.SpeedRatio = value;
        }
    }


    public MediaClock Clock
    {
        get
        {
            ReadPreamble();

            return _mediaPlayerState.Clock;
        }

        set
        {
            WritePreamble();

            _mediaPlayerState.SetClock(value, this);
        }
    }


    DUCE.ResourceHandle DUCE.IResource.AddRefOnChannel(DUCE.Channel channel)
    {
        EnsureState();

        using (CompositionEngineLock.Acquire())
        {
            return AddRefOnChannelCore(channel);
        }
    }

    void DUCE.IResource.ReleaseOnChannel(DUCE.Channel channel)
    {
        EnsureState();

        using (CompositionEngineLock.Acquire())
        {
            ReleaseOnChannelCore(channel);
        }
    }

    DUCE.ResourceHandle DUCE.IResource.GetHandle(DUCE.Channel channel)
    {
        EnsureState();

        using (CompositionEngineLock.Acquire())
        {
            return GetHandleCore(channel);
        }
    }

    int DUCE.IResource.GetChannelCount()
    {
        return _duceResource._duceResource.GetChannelCount();
    }

    DUCE.Channel DUCE.IResource.GetChannel(int index)
    {
        return _duceResource._duceResource.GetChannel(index);
    }


    public event EventHandler<ExceptionEventArgs> MediaFailed
    {
        add
        {
            WritePreamble();

            _mediaPlayerState.MediaFailed += value;
        }

        remove
        {
            WritePreamble();

            _mediaPlayerState.MediaFailed -= value;
        }
    }

    public event EventHandler MediaOpened
    {
        add
        {
            WritePreamble();

            _mediaPlayerState.MediaOpened += value;
        }

        remove
        {
            WritePreamble();

            _mediaPlayerState.MediaOpened -= value;
        }
    }


    public event EventHandler MediaEnded
    {
        add
        {
            WritePreamble();

            _mediaPlayerState.MediaEnded += value;
        }

        remove
        {
            WritePreamble();

            _mediaPlayerState.MediaEnded -= value;
        }
    }


    public event EventHandler BufferingStarted
    {
        add
        {
            WritePreamble();

            _mediaPlayerState.BufferingStarted += value;
        }

        remove
        {
            WritePreamble();

            _mediaPlayerState.BufferingStarted -= value;
        }
    }

    public event EventHandler BufferingEnded
    {
        add
        {
            WritePreamble();

            _mediaPlayerState.BufferingEnded += value;
        }

        remove
        {
            WritePreamble();

            _mediaPlayerState.BufferingEnded -= value;
        }
    }

    public event EventHandler<MediaScriptCommandEventArgs> ScriptCommand
    {
        add
        {
            WritePreamble();

            _mediaPlayerState.ScriptCommand += value;
        }

        remove
        {
            WritePreamble();

            _mediaPlayerState.ScriptCommand -= value;
        }
    }

    public
        void
        Open(
            Uri source
        )
    {
        WritePreamble();

        _mediaPlayerState.Open(source);
    }

    public void Play()
    {
        WritePreamble();

        _mediaPlayerState.Play();
    }

    public void Pause()
    {
        WritePreamble();

        _mediaPlayerState.Pause();
    }

    public void Stop()
    {
        WritePreamble();

        _mediaPlayerState.Stop();
    }

    public
        void
        Close()
    {
        WritePreamble();

        _mediaPlayerState.Close();
    }

    internal DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        //
        // Create a media resource
        //
        if (_duceResource._duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_MEDIAPLAYER))
        {
            //
            // By definition we need an update whenever our channel changes.
            //
            _needsUpdate = true;

            UpdateResource(
                channel,
                true); // Don't need a channel since we just created the resource.
        }

        return _duceResource._duceResource.GetHandle(channel);
    }

    internal void ReleaseOnChannelCore(DUCE.Channel channel)
    {
        Debug.Assert(_duceResource._duceResource.IsOnChannel(channel));

        _duceResource._duceResource.ReleaseOnChannel(channel);
    }

    internal DUCE.ResourceHandle GetHandleCore(DUCE.Channel channel)
    {
        return _duceResource._duceResource.GetHandle(channel);
    }


    internal override
        void
        UpdateResource(
            DUCE.Channel channel,
            bool skipOnChannelCheck
        )
    {
        if (skipOnChannelCheck || _duceResource._duceResource.IsOnChannel(channel))
        {
            //
            // Chain this up through the base always otherwise our next
            // registration won't work.
            //
            base.UpdateResource(channel, true);

            //
            // Only actually send this if we are dirty.
            //
            if (_needsUpdate)
                //
                // Send a new resource update
                //
                UpdateResourceInternal(channel);
        }
    }


    protected override
        Freezable
        CreateInstanceCore()
    {
        return new MediaPlayer();
    }

    protected override
        void
        CloneCore(
            Freezable sourceFreezable
        )
    {
        base.CloneCore(sourceFreezable);

        CloneCommon(sourceFreezable);
    }

    protected override
        void
        CloneCurrentValueCore(
            Freezable sourceFreezable
        )
    {
        base.CloneCurrentValueCore(sourceFreezable);

        CloneCommon(sourceFreezable);
    }

    protected override
        void
        GetAsFrozenCore(
            Freezable sourceFreezable
        )
    {
        base.GetAsFrozenCore(sourceFreezable);

        CloneCommon(sourceFreezable);
    }

    //
    // We don't need to implement FreezeCore and SetFreezableContextCore
    // because we don't really freeze our data.
    //
    private
        void
        CloneCommon(
            Freezable sourceFreezable
        )
    {
        var player = (MediaPlayer)sourceFreezable;

        _mediaPlayerState = player._mediaPlayerState;
        _duceResource = player._duceResource;
    }


    private
        void
        EnsureState()
    {
        if (null == _mediaPlayerState) _mediaPlayerState = new MediaPlayerState(this);
    }


    protected new
        void
        ReadPreamble()
    {
        base.ReadPreamble();

        EnsureState();
    }

    protected new
        void
        WritePreamble()
    {
        base.WritePreamble();

        EnsureState();
    }

    private
        void
        OnNewFrame(
            object sender,
            EventArgs args
        )
    {
        _needsUpdate = true;

        //
        // This means "call us back on the channel when the render pass happens"
        //
        RegisterForAsyncUpdateResource();

        //
        // Tell the freezable that we have changed.
        //
        FireChanged();
    }

    private
        void
        UpdateResourceInternal(
            DUCE.Channel channel
        )
    {
        var notifyUceDirectly = false;

        //
        // Check what sort of channel type we have, we do quite different
        // things depending on what the channel type is.
        //
        switch (channel.MarshalType)
        {
            case ChannelMarshalType.ChannelMarshalTypeSameThread:
                break;

            case ChannelMarshalType.ChannelMarshalTypeCrossThread:
                notifyUceDirectly = true;
                break;

            default:
                throw new NotSupportedException(SR.Media_UnknownChannelType);
        }

        //
        // If we aren't going to notify the Uce directly, then we need to register for a
        // frame update.
        //
        if (!notifyUceDirectly)
        {
            if (null == _newFrameHandler)
            {
                _newFrameHandler = OnNewFrame;

                _mediaPlayerState.NewFrame += _newFrameHandler;
            }
        }
        else
        {
            if (null != _newFrameHandler)
            {
                _mediaPlayerState.NewFrame -= _newFrameHandler;

                _newFrameHandler = null;
            }
        }

        _mediaPlayerState.SendCommandMedia(
            channel,
            _duceResource._duceResource.GetHandle(channel),
            notifyUceDirectly
        );

        //
        // We don't need to update anymore until we get a new frame or
        // a new channel.
        //
        _needsUpdate = false;
    }


    // Set the current speed.
    //
    internal
        void
        SetSpeedRatio(
            double value
        )
    {
        _mediaPlayerState.SetSpeedRatio(value);
    }

    internal
        void
        SetSource(
            Uri source
        )
    {
        _mediaPlayerState.SetSource(source);
    }

    internal
        void
        SetPosition(
            TimeSpan value
        )
    {
        _mediaPlayerState.SetPosition(value);
    }
}