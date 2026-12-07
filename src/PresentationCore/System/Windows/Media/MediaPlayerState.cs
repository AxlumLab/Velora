// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.IO.Packaging;
using System.Windows.Media.Composition;
using System.Windows.Navigation;
using System.Windows.Threading;
using MS.Internal;
using MS.Internal.AppModel;
using MS.Internal.PresentationCore;
using MS.Win32;
using UnsafeNativeMethods = MS.Win32.PresentationCore.UnsafeNativeMethods;

namespace System.Windows.Media;

internal class MediaPlayerState
{
    private const double DEFAULT_VOLUME = 0.5;

    private const double DEFAULT_BALANCE = 0;

    private const float _defaultDevicePixelsPerInch = 96.0F;

    private readonly UniqueEventHelper _mediaOpenedHelper = new();

    private readonly UniqueEventHelper _newFrameHelper = new();

    private double _balance;

#if !WPF_XPLAT
    private Helper _helper;
#endif

    private MediaClock _mediaClock;

    private MediaEventsHelper _mediaEventsHelper;

    private bool _muted;

#if !WPF_XPLAT
    private SafeMediaHandle _nativeMedia;
#endif
    private bool _paused;
#if WPF_XPLAT
    private TimeSpan _position;
#endif

    private bool _scrubbingEnabled;

    private Uri _sourceUri;

    private double _speedRatio;


    private double _volume;

    internal
        MediaPlayerState(
            MediaPlayer mediaPlayer
        )
    {
        Dispatcher = mediaPlayer.Dispatcher;

        Init();

        CreateMedia(mediaPlayer);

        //
        // We need to know about new frames when they are sent so that we can
        // capture the image data in the synchronous case.
        //
        _mediaEventsHelper.NewFrame += OnNewFrame;

        //
        // Opened is actually fired when the media is prerolled.
        //
        _mediaEventsHelper.MediaPrerolled += OnMediaOpened;
    }


    internal bool IsBuffering
    {
        get
        {
            VerifyAPI();
#if WPF_XPLAT
            return false;
#else
            var isBuffering = false;
            HRESULT.Check(MILMedia.IsBuffering(_nativeMedia, ref isBuffering));
            return isBuffering;
#endif
        }
    }

    internal bool CanPause
    {
        get
        {
            VerifyAPI();
#if WPF_XPLAT
            return false;
#else
            var canPause = false;
            HRESULT.Check(MILMedia.CanPause(_nativeMedia, ref canPause));
            return canPause;
#endif
        }
    }

    internal double DownloadProgress
    {
        get
        {
            VerifyAPI();
#if WPF_XPLAT
            return 0;
#else
            double downloadProgress = 0;
            HRESULT.Check(MILMedia.GetDownloadProgress(_nativeMedia, ref downloadProgress));
            return downloadProgress;
#endif
        }
    }

    internal double BufferingProgress
    {
        get
        {
            VerifyAPI();
#if WPF_XPLAT
            return 0;
#else
            double bufferingProgress = 0;
            HRESULT.Check(MILMedia.GetBufferingProgress(_nativeMedia, ref bufferingProgress));
            return bufferingProgress;
#endif
        }
    }

    internal int NaturalVideoHeight
    {
        get
        {
            VerifyAPI();
#if WPF_XPLAT
            return 0;
#else
            uint height = 0;

            HRESULT.Check(MILMedia.GetNaturalHeight(_nativeMedia, ref height));
            return (int)height;
#endif
        }
    }

    internal int NaturalVideoWidth
    {
        get
        {
            VerifyAPI();
#if WPF_XPLAT
            return 0;
#else
            uint width = 0;

            HRESULT.Check(MILMedia.GetNaturalWidth(_nativeMedia, ref width));
            return (int)width;
#endif
        }
    }

    internal bool HasAudio
    {
        get
        {
            VerifyAPI();
#if WPF_XPLAT
            return false;
#else
            var hasAudio = true;

            HRESULT.Check(MILMedia.HasAudio(_nativeMedia, ref hasAudio));
            return hasAudio;
#endif
        }
    }

    internal bool HasVideo
    {
        get
        {
            VerifyAPI();
#if WPF_XPLAT
            return false;
#else
            var hasVideo = false;

            HRESULT.Check(MILMedia.HasVideo(_nativeMedia, ref hasVideo));
            return hasVideo;
#endif
        }
    }

    internal Uri Source
    {
        get
        {
            VerifyAPI();

            return _sourceUri;
        }
    }

    internal double Volume
    {
        get
        {
            VerifyAPI();

            return _volume;
        }
        set
        {
            VerifyAPI();

            ArgumentOutOfRangeException.ThrowIfEqual(value, double.NaN);

            if (DoubleUtil.GreaterThanOrClose(value, 1))
                value = 1;
            else if (DoubleUtil.LessThanOrClose(value, 0)) value = 0;

            // We only want to set the volume if the current cached volume is not the same
            // No need to do extra work.
            if (!DoubleUtil.AreClose(_volume, value))
            {
                if (!_muted)
                {
#if !WPF_XPLAT
                    var hr = MILMedia.SetVolume(_nativeMedia, value);

                    HRESULT.Check(hr);
#endif
                    // value is changing
                    _volume = value;
                }
                else
                {
                    // If we are muted, cache the volume
                    _volume = value;
                }
            }
        }
    }

    internal double Balance
    {
        get
        {
            VerifyAPI();

            return _balance;
        }
        set
        {
            VerifyAPI();

            ArgumentOutOfRangeException.ThrowIfEqual(value, double.NaN);

            if (DoubleUtil.GreaterThanOrClose(value, 1))
                value = 1;
            else if (DoubleUtil.LessThanOrClose(value, -1)) value = -1;

            // We only want to set the balance if the current cached balance
            // is not the same. No need to do extra work.
            if (!DoubleUtil.AreClose(_balance, value))
            {
#if !WPF_XPLAT
                var hr = MILMedia.SetBalance(_nativeMedia, value);

                HRESULT.Check(hr);
#endif
                // value is changing
                _balance = value;
            }
        }
    }

    internal bool ScrubbingEnabled
    {
        get
        {
            VerifyAPI();
            return _scrubbingEnabled;
        }
        set
        {
            VerifyAPI();
            if (value != _scrubbingEnabled)
            {
#if !WPF_XPLAT
                HRESULT.Check(MILMedia.SetIsScrubbingEnabled(_nativeMedia, value));
#endif
                _scrubbingEnabled = value;
            }
        }
    }

    internal bool IsMuted
    {
        get
        {
            VerifyAPI();
            return _muted;
        }
        set
        {
            VerifyAPI();

            // we need to store the volume since this.Volume will change the cached value
            var volume = _volume;

            if (value && !_muted)
            {
                // Going from Unmuted -> Muted

                // Set the volume to 0
                Volume = 0;
                _muted = true;

                // make sure cached volume is previous value
                _volume = volume;
            }
            else if (!value && _muted)
            {
                // Going from Muted -> Unmuted

                _muted = false;

                // set cached volume to 0 since this. Volume will only change volume
                // if cached volume and new volume differ
                _volume = 0;

                // set volume to old cached value, which will also update our current cached value
                Volume = volume;
            }
        }
    }

    internal Duration NaturalDuration
    {
        get
        {
            VerifyAPI();
#if WPF_XPLAT
            return Duration.Automatic;
#else
            long mediaLength = 0;
            HRESULT.Check(MILMedia.GetMediaLength(_nativeMedia, ref mediaLength));
            if (mediaLength == 0) return Duration.Automatic;

            return new Duration(TimeSpan.FromTicks(mediaLength));
#endif
        }
    }

    internal TimeSpan Position
    {
        get
        {
            VerifyAPI();

            return GetPosition();
        }
        set
        {
            VerifyAPI();

            VerifyNotControlledByClock();

            SetPosition(value);
        }
    }

    internal double SpeedRatio
    {
        get
        {
            VerifyAPI();

            return _speedRatio;
        }
        set
        {
            VerifyAPI();
            VerifyNotControlledByClock();

            if (value < 0) value = 0; // we clamp negative values to 0

            SetSpeedRatio(value);
        }
    }

    internal Dispatcher Dispatcher { get; }


    internal MediaClock Clock
    {
        get
        {
            VerifyAPI();
            return _mediaClock;
        }
    }

    private double PrivateSpeedRatio
    {
        set
        {
            VerifyAPI();

            ArgumentOutOfRangeException.ThrowIfEqual(value, double.NaN);
#if !WPF_XPLAT
            HRESULT.Check(MILMedia.SetRate(_nativeMedia, value));
#endif
        }
    }

    // Need to add support for base uri.

    private
        void
        Init()
    {
        _volume = DEFAULT_VOLUME;
        _balance = DEFAULT_BALANCE;
        _speedRatio = 1.0;
        _paused = false;
        _muted = false;
        _sourceUri = null;
        _scrubbingEnabled = false;
#if WPF_XPLAT
        _position = TimeSpan.Zero;
#endif
    }

#if !WPF_XPLAT
    ~MediaPlayerState()
    {
        if (_helper != null) AppDomain.CurrentDomain.ProcessExit -= _helper.ProcessExitHandler;
    }
#endif


    internal event EventHandler<ExceptionEventArgs> MediaFailed
    {
        add
        {
            VerifyAPI();
            _mediaEventsHelper.MediaFailed += value;
        }
        remove
        {
            VerifyAPI();
            _mediaEventsHelper.MediaFailed -= value;
        }
    }

    internal event EventHandler MediaOpened
    {
        add
        {
            VerifyAPI();

            _mediaOpenedHelper.AddEvent(value);
        }
        remove
        {
            VerifyAPI();

            _mediaOpenedHelper.RemoveEvent(value);
        }
    }


    internal event EventHandler MediaEnded
    {
        add
        {
            VerifyAPI();
            _mediaEventsHelper.MediaEnded += value;
        }
        remove
        {
            VerifyAPI();
            _mediaEventsHelper.MediaEnded -= value;
        }
    }


    internal event EventHandler BufferingStarted
    {
        add
        {
            VerifyAPI();
            _mediaEventsHelper.BufferingStarted += value;
        }
        remove
        {
            VerifyAPI();
            _mediaEventsHelper.BufferingStarted -= value;
        }
    }


    internal event EventHandler BufferingEnded
    {
        add
        {
            VerifyAPI();

            _mediaEventsHelper.BufferingEnded += value;
        }
        remove
        {
            VerifyAPI();

            _mediaEventsHelper.BufferingEnded -= value;
        }
    }

    internal event EventHandler<MediaScriptCommandEventArgs> ScriptCommand
    {
        add
        {
            VerifyAPI();
            _mediaEventsHelper.ScriptCommand += value;
        }
        remove
        {
            VerifyAPI();
            _mediaEventsHelper.ScriptCommand -= value;
        }
    }

    internal event EventHandler NewFrame
    {
        add
        {
            VerifyAPI();

            _newFrameHelper.AddEvent(value);
        }

        remove
        {
            VerifyAPI();

            _newFrameHelper.RemoveEvent(value);
        }
    }

    internal
        void
        SetClock(
            MediaClock clock,
            MediaPlayer player
        )
    {
        VerifyAPI();
        var oldClock = _mediaClock;
        var newClock = clock;

        // Avoid infinite loops
        if (oldClock != newClock)
        {
            _mediaClock = newClock;

            // Disassociate the old clock
            oldClock?.Player = null;

            // Associate the new clock;
            newClock?.Player = player;

            // According to the spec, setting the Clock to null
            // should set the Source to null
            if (newClock == null) Open(null);
        }
    }

    internal
        void
        Open(
            Uri source
        )
    {
        VerifyAPI();
        VerifyNotControlledByClock();

        SetSource(source);

        // Media fails to resume playback after setting source property to the same value.
        // We workaround this by resuing one instance of MediaElement and
        // calling play() wont result in seek to zero, Media Freezes.  Ensure
        // we set Media to play from the beginning.
        SetPosition(TimeSpan.Zero);
    }

    internal void Play()
    {
        VerifyAPI();
        VerifyNotControlledByClock();

        _paused = false;
        PrivateSpeedRatio = SpeedRatio;
    }

    internal void Pause()
    {
        VerifyAPI();
        VerifyNotControlledByClock();

        _paused = true;
        PrivateSpeedRatio = 0;
    }

    internal void Stop()
    {
        VerifyAPI();
        VerifyNotControlledByClock();

        Pause();
        Position = TimeSpan.FromTicks(0);
    }

    internal
        void
        Close()
    {
        VerifyAPI();

        VerifyNotControlledByClock();

#if !WPF_XPLAT
        HRESULT.Check(MILMedia.Close(_nativeMedia));
#endif

        //
        // Once we successfully close, we don't have a clock anymore.
        // Assign the property so that the clock is disconnected from the
        // player as well as the player from the clock.
        //
        SetClock(null, null);

        Init();
    }

    internal
        void
        SendCommandMedia(
            DUCE.Channel channel,
            DUCE.ResourceHandle handle,
            bool notifyUceDirectly
        )
    {
        SendMediaPlayerCommand(
            channel,
            handle,
            notifyUceDirectly
        );

        //
        // Independently, tell the native media that we need to update the UI, the
        // reason we do this directly through the player is that effects can immediately
        // remove the channel on us and hence media might not get a chance to see
        // the media player resource.
        //
        if (!notifyUceDirectly) NeedUIFrameUpdate();
    }

    private
        void
        NeedUIFrameUpdate()
    {
        VerifyAPI();
#if !WPF_XPLAT
        HRESULT.Check(MILMedia.NeedUIFrameUpdate(_nativeMedia));
#endif
    }


    private void CreateMedia(MediaPlayer mediaPlayer)
    {
        MediaEventsHelper.CreateMediaEventsHelper(mediaPlayer, out _mediaEventsHelper, out var unmanagedProxy);
#if !WPF_XPLAT
        try
        {
            using FactoryMaker myFactory = new();
            HRESULT.Check(UnsafeNativeMethods.MILFactory2.CreateMediaPlayer(
                myFactory.FactoryPtr,
                unmanagedProxy,
                true,
                out _nativeMedia
            ));
        }
        catch
        {
            if (_nativeMedia != null && !_nativeMedia.IsInvalid) _nativeMedia.Close();

            throw;
        }

        _helper = new Helper(_nativeMedia);
        AppDomain.CurrentDomain.ProcessExit += _helper.ProcessExitHandler;
#endif
    }

    private void OpenMedia(Uri source)
    {
        string toOpen = null;

        if (source != null && source.IsAbsoluteUri && source.Scheme == PackUriHelper.UriSchemePack)
            try
            {
                source = BaseUriHelper.ConvertPackUriToAbsoluteExternallyVisibleUri(source);
            }
            catch (InvalidOperationException)
            {
                source = null;
                _mediaEventsHelper.RaiseMediaFailed(
                    new NotSupportedException(SR.Format(SR.Media_PackURIsAreNotSupported, null)));
            }

        // Setting a null source effectively disconects the MediaElement.
        if (source != null)
        {
            // get the base directory of the application; never expose this
            Uri appBase = SecurityHelper.GetBaseDirectory(AppDomain.CurrentDomain);
            // this extracts the URI to open
            var uriToOpen = ResolveUri(source, appBase);

            // Default-credentials zone policy gate for the native media
            // pipeline. Unlike the managed WpfWebRequestHelper path, the
            // native media layer fetches the URI with system credentials
            // by default and we cannot selectively suppress credentials
            // from the managed side. To ensure default credentials are not
            // sent to Internet/Untrusted-zone hosts, block those HTTP(S)
            // URIs from reaching the native pipeline. Local/Intranet/Trusted
            // media continues to work. The AppContext switch restores the
            // legacy (allow-all) behavior as a compatibility escape hatch.
            if (!CoreAppContextSwitches.DoNotApplyZoneCheckForDefaultCredentials
                && (uriToOpen.Scheme == Uri.UriSchemeHttp || uriToOpen.Scheme == Uri.UriSchemeHttps)
                && !DefaultCredentialsZonePolicy.ShouldSendDefaultCredentials(uriToOpen))
            {
                _mediaEventsHelper.RaiseMediaFailed(
                    new InvalidOperationException(SR.Format(SR.Media_PackURIsAreNotSupported, null)));
                return;
            }

            toOpen = DemandPermissions(uriToOpen);
        }
        else
        {
            toOpen = null;
        }

        // We pass in exact same URI for which we demanded permissions so that we can be sure
        // there is no discrepancy between the two.
#if !WPF_XPLAT
        HRESULT.Check(MILMedia.Open(_nativeMedia, toOpen));
#endif
    }

    private Uri ResolveUri(Uri uri, Uri appBase)
    {
        if (uri.IsAbsoluteUri) return uri;

        return new Uri(appBase, uri);
    }

    // returns the exact string on which we demanded permissions

    private string DemandPermissions(Uri absoluteUri)
    {
        Debug.Assert(absoluteUri.IsAbsoluteUri);
        var toOpen = BindUriHelper.UriToString(absoluteUri);
        int targetZone = SecurityHelper.MapUrlToZoneWrapper(absoluteUri);

        if (targetZone == NativeMethods.URLZONE_LOCAL_MACHINE)
            // go here only for files and not for UNC
            if (absoluteUri.IsFile)
                toOpen = absoluteUri.LocalPath;

        return toOpen;
    }

    internal void SetPosition(TimeSpan value)
    {
        VerifyAPI();
#if WPF_XPLAT
        _position = value;
#else
        HRESULT.Check(MILMedia.SetPosition(_nativeMedia, value.Ticks));
#endif
    }

    private TimeSpan GetPosition()
    {
        VerifyAPI();
#if WPF_XPLAT
        return _position;
#else
        long position = 0;
        HRESULT.Check(MILMedia.GetPosition(_nativeMedia, ref position));
        return TimeSpan.FromTicks(position);
#endif
    }

    //
    // Set the current speed.
    //
    internal void SetSpeedRatio(double value)
    {
        _speedRatio = value;

        //
        // We don't change the speed if we are paused, unless we are in
        // clock mode, which overrides paused mode.
        //
        if (!_paused || _mediaClock != null) PrivateSpeedRatio = _speedRatio;
    }

    internal
        void
        SetSource(
            Uri source
        )
    {
        if (source != _sourceUri)
        {
            OpenMedia(source);

            //
            // Only assign the source uri if the OpenMedia succeeds.
            //
            _sourceUri = source;
        }
    }


    private void VerifyAPI()
    {
#if WPF_XPLAT
        Dispatcher.VerifyAccess();
#else
        //
        // We create _nativeMedia in the constructor, so it should always
        // be initialized.
        //
        Debug.Assert(_nativeMedia != null && !_nativeMedia.IsInvalid);

        //
        // We only allow calls to any media object on the UI thread.
        //
        Dispatcher.VerifyAccess();

        if (_nativeMedia == null || _nativeMedia.IsInvalid) throw new NotSupportedException(SR.Image_BadVersion);
#endif
    }

    private
        void
        VerifyNotControlledByClock()
    {
        if (Clock != null) throw new InvalidOperationException(SR.Media_NotAllowedWhileTimingEngineInControl);
    }

    private
        void
        SendMediaPlayerCommand(
            DUCE.Channel channel,
            DUCE.ResourceHandle handle,
            bool notifyUceDirectly
        )
    {
#if !WPF_XPLAT
        // This is an interrop call, but, it does not set a last error being a COM call. 

        //
        // AddRef to ensure the media player stays alive during transport, even if the
        // MediaPlayer goes away.  The slave video resource takes ownership of this AddRef.
        // Note there is still a gray danger zone here -- if the channel command is lost
        // this reference won't be cleaned up.
        //
        // MediaPlayer: AddRef on nativeMedia may be lost if the channel send command fails
        //
        // There is no point in addrefing the native media if we are going remote since
        // we will send null.
        //
        UnsafeNativeMethods.MILUnknown.AddRef(_nativeMedia);

        channel.SendCommandMedia(
            handle,
            _nativeMedia,
            notifyUceDirectly
        );
#endif
    }


    private
        void
        OnNewFrame(
            object sender,
            EventArgs args
        )
    {
        _newFrameHelper.InvokeEvents(sender, args);
    }

    private
        void
        OnMediaOpened(
            object sender,
            EventArgs args
        )
    {
        _mediaOpenedHelper.InvokeEvents(sender, args);
    }

#if !WPF_XPLAT
    private class Helper
    {
        private readonly WeakReference _nativeMedia;

        internal
            Helper(
                SafeMediaHandle nativeMedia
            )
        {
            _nativeMedia = new WeakReference(nativeMedia);
        }

        internal
            void
            ProcessExitHandler(
                object sender,
                EventArgs args
            )
        {
            var nativeMedia = (SafeMediaHandle)_nativeMedia.Target;
            if (nativeMedia != null) MILMedia.ProcessExitHandler(nativeMedia);
        }
    }
#endif
}