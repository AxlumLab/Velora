// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Contains the MediaElement class.
//

using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Markup;
using System.Windows.Media;
using MS.Internal.Telemetry.PresentationFramework;

namespace System.Windows.Controls;

public enum MediaState
{
    Manual = 0,

    Play = 1,

    Close = 2,

    Pause = 3,

    Stop = 4
}

[Localizability(LocalizationCategory.NeverLocalize)]
public class MediaElement : FrameworkElement, IUriContext
{
    public static readonly DependencyProperty SourceProperty =
        DependencyProperty.Register(
            "Source",
            typeof(Uri),
            typeof(MediaElement),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                AVElementHelper.OnSourceChanged));

    public static readonly DependencyProperty VolumeProperty
        = DependencyProperty.Register(
            "Volume",
            typeof(double),
            typeof(MediaElement),
            new FrameworkPropertyMetadata(
                0.5,
                FrameworkPropertyMetadataOptions.None,
                VolumePropertyChanged));

    public static readonly DependencyProperty BalanceProperty
        = DependencyProperty.Register(
            "Balance",
            typeof(double),
            typeof(MediaElement),
            new FrameworkPropertyMetadata(
                0.0,
                FrameworkPropertyMetadataOptions.None,
                BalancePropertyChanged));

    public static readonly DependencyProperty IsMutedProperty
        = DependencyProperty.Register(
            "IsMuted",
            typeof(bool),
            typeof(MediaElement),
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.None,
                IsMutedPropertyChanged));

    public static readonly DependencyProperty ScrubbingEnabledProperty
        = DependencyProperty.Register(
            "ScrubbingEnabled",
            typeof(bool),
            typeof(MediaElement),
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.None,
                ScrubbingEnabledPropertyChanged));

    public static readonly DependencyProperty UnloadedBehaviorProperty
        = DependencyProperty.Register(
            "UnloadedBehavior",
            typeof(MediaState),
            typeof(MediaElement),
            new FrameworkPropertyMetadata(
                MediaState.Close,
                FrameworkPropertyMetadataOptions.None,
                UnloadedBehaviorPropertyChanged));

    public static readonly DependencyProperty LoadedBehaviorProperty
        = DependencyProperty.Register(
            "LoadedBehavior",
            typeof(MediaState),
            typeof(MediaElement),
            new FrameworkPropertyMetadata(
                MediaState.Play,
                FrameworkPropertyMetadataOptions.None,
                LoadedBehaviorPropertyChanged));

    public static readonly DependencyProperty StretchProperty =
        Viewbox.StretchProperty.AddOwner(typeof(MediaElement));

    public static readonly DependencyProperty StretchDirectionProperty =
        Viewbox.StretchDirectionProperty.AddOwner(typeof(MediaElement));

    public static readonly RoutedEvent MediaFailedEvent =
        EventManager.RegisterRoutedEvent(
            "MediaFailed",
            RoutingStrategy.Bubble,
            typeof(EventHandler<ExceptionRoutedEventArgs>),
            typeof(MediaElement));


    public static readonly RoutedEvent MediaOpenedEvent =
        EventManager.RegisterRoutedEvent(
            "MediaOpened",
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(MediaElement));

    public static readonly RoutedEvent BufferingStartedEvent =
        EventManager.RegisterRoutedEvent(
            "BufferingStarted",
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(MediaElement));

    public static readonly RoutedEvent BufferingEndedEvent =
        EventManager.RegisterRoutedEvent(
            "BufferingEnded",
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(MediaElement));

    public static readonly RoutedEvent ScriptCommandEvent =
        EventManager.RegisterRoutedEvent(
            "ScriptCommand",
            RoutingStrategy.Bubble,
            typeof(EventHandler<MediaScriptCommandRoutedEventArgs>),
            typeof(MediaElement));

    public static readonly RoutedEvent MediaEndedEvent =
        EventManager.RegisterRoutedEvent(
            "MediaEnded",
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(MediaElement));


    static MediaElement()
    {
        var style = CreateDefaultStyles();
        StyleProperty.OverrideMetadata(typeof(MediaElement), new FrameworkPropertyMetadata(style));

        //
        // The Stretch & StretchDirection properties are AddOwner'ed from a class which is not
        // base class for MediaElement so the metadata with flags get lost. We need to override them
        // here to make it work again.
        //
        StretchProperty.OverrideMetadata(
            typeof(MediaElement),
            new FrameworkPropertyMetadata(
                Stretch.Uniform,
                FrameworkPropertyMetadataOptions.AffectsMeasure
            )
        );

        StretchDirectionProperty.OverrideMetadata(
            typeof(MediaElement),
            new FrameworkPropertyMetadata(
                StretchDirection.Both,
                FrameworkPropertyMetadataOptions.AffectsMeasure
            )
        );

        ControlsTraceLogger.AddControl(TelemetryControls.MediaElement);
    }

    public MediaElement()
    {
        Initialize();
    }

    public Uri Source
    {
        get => (Uri)GetValue(SourceProperty);

        set => SetValue(SourceProperty, value);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public MediaClock Clock
    {
        get => Helper.Clock;
        set => Helper.SetClock(value);
    }

    public Stretch Stretch
    {
        get => (Stretch)GetValue(StretchProperty);
        set => SetValue(StretchProperty, value);
    }

    public StretchDirection StretchDirection
    {
        get => (StretchDirection)GetValue(StretchDirectionProperty);
        set => SetValue(StretchDirectionProperty, value);
    }

    public double Volume
    {
        get => (double)GetValue(VolumeProperty);
        set => SetValue(VolumeProperty, value);
    }

    public double Balance
    {
        get => (double)GetValue(BalanceProperty);
        set => SetValue(BalanceProperty, value);
    }

    public bool IsMuted
    {
        get => (bool)GetValue(IsMutedProperty);
        set => SetValue(IsMutedProperty, value);
    }

    public bool ScrubbingEnabled
    {
        get => (bool)GetValue(ScrubbingEnabledProperty);
        set => SetValue(ScrubbingEnabledProperty, value);
    }

    public MediaState UnloadedBehavior
    {
        get => (MediaState)GetValue(UnloadedBehaviorProperty);

        set => SetValue(UnloadedBehaviorProperty, value);
    }

    public MediaState LoadedBehavior
    {
        get => (MediaState)GetValue(LoadedBehaviorProperty);

        set => SetValue(LoadedBehaviorProperty, value);
    }

    public bool CanPause => Helper.Player.CanPause;

    public bool IsBuffering => Helper.Player.IsBuffering;

    public double DownloadProgress => Helper.Player.DownloadProgress;

    public double BufferingProgress => Helper.Player.BufferingProgress;

    public int NaturalVideoHeight => Helper.Player.NaturalVideoHeight;

    public int NaturalVideoWidth => Helper.Player.NaturalVideoWidth;

    public bool HasAudio => Helper.Player.HasAudio;

    public bool HasVideo => Helper.Player.HasVideo;

    public Duration NaturalDuration => Helper.Player.NaturalDuration;

    public TimeSpan Position
    {
        get => Helper.Position;

        set => Helper.SetPosition(value);
    }

    public double SpeedRatio
    {
        get => Helper.SpeedRatio;

        set => Helper.SetSpeedRatio(value);
    }


    internal AVElementHelper Helper { get; private set; }


    Uri IUriContext.BaseUri
    {
        get => Helper.BaseUri;
        set => Helper.BaseUri = value;
    }

    private static Style CreateDefaultStyles()
    {
        Style style = new(typeof(MediaElement), null);
        style.Setters.Add(new Setter(FlowDirectionProperty, FlowDirection.LeftToRight));
        style.Seal();
        return style;
    }

    public
        void
        Play()
    {
        Helper.SetState(MediaState.Play);
    }

    public
        void
        Pause()
    {
        Helper.SetState(MediaState.Pause);
    }

    public
        void
        Stop()
    {
        Helper.SetState(MediaState.Stop);
    }

    public
        void
        Close()
    {
        Helper.SetState(MediaState.Close);
    }

    public event EventHandler<ExceptionRoutedEventArgs> MediaFailed
    {
        add => AddHandler(MediaFailedEvent, value);
        remove => RemoveHandler(MediaFailedEvent, value);
    }

    public event RoutedEventHandler MediaOpened
    {
        add => AddHandler(MediaOpenedEvent, value);
        remove => RemoveHandler(MediaOpenedEvent, value);
    }

    public event RoutedEventHandler BufferingStarted
    {
        add => AddHandler(BufferingStartedEvent, value);
        remove => RemoveHandler(BufferingStartedEvent, value);
    }

    public event RoutedEventHandler BufferingEnded
    {
        add => AddHandler(BufferingEndedEvent, value);
        remove => RemoveHandler(BufferingEndedEvent, value);
    }

    public event EventHandler<MediaScriptCommandRoutedEventArgs> ScriptCommand
    {
        add => AddHandler(ScriptCommandEvent, value);
        remove => RemoveHandler(ScriptCommandEvent, value);
    }

    public event RoutedEventHandler MediaEnded
    {
        add => AddHandler(MediaEndedEvent, value);
        remove => RemoveHandler(MediaEndedEvent, value);
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new MediaElementAutomationPeer(this);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        return MeasureArrangeHelper(availableSize);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        return MeasureArrangeHelper(finalSize);
    }

    //
    // protected override void OnArrange(Size arrangeSize)
    // Because MediaElement does not have children and it is inexpensive to compute it's alignment/size,
    // it does not need an OnArrange override.  It will simply use its own RenderSize (set when its
    // Arrange is called) in OnRender.
    //

    protected override void OnRender(DrawingContext drawingContext)
    {
        // if nobody set a source on us, then the clock will be null, so we don't render
        // anything
        if (Helper.Player == null) return;

        drawingContext.DrawVideo(Helper.Player, new Rect(new Point(), RenderSize));
    }


    private void Initialize()
    {
        Helper = new AVElementHelper(this);
    }

    private Size MeasureArrangeHelper(Size inputSize)
    {
        var mediaPlayer = Helper.Player;

        if (mediaPlayer == null) return new Size();

        Size naturalSize = new(mediaPlayer.NaturalVideoWidth, mediaPlayer.NaturalVideoHeight);

        //get computed scale factor
        var scaleFactor = Viewbox.ComputeScaleFactor(inputSize,
            naturalSize,
            Stretch,
            StretchDirection);

        // Returns our minimum size & sets DesiredSize.
        return new Size(naturalSize.Width * scaleFactor.Width, naturalSize.Height * scaleFactor.Height);
    }

    private static void VolumePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (e.IsASubPropertyChange) return;

        var target = (MediaElement)d;

        target?.Helper.SetVolume((double)e.NewValue);
    }

    private static void BalancePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (e.IsASubPropertyChange) return;

        var target = (MediaElement)d;

        target?.Helper.SetBalance((double)e.NewValue);
    }

    private static void IsMutedPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (e.IsASubPropertyChange) return;

        var target = (MediaElement)d;

        target?.Helper.SetIsMuted((bool)e.NewValue);
    }

    private static void ScrubbingEnabledPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (e.IsASubPropertyChange) return;

        var target = (MediaElement)d;

        target?.Helper.SetScrubbingEnabled((bool)e.NewValue);
    }

    private static
        void
        UnloadedBehaviorPropertyChanged(
            DependencyObject d,
            DependencyPropertyChangedEventArgs e
        )
    {
        if (e.IsASubPropertyChange) return;

        var target = (MediaElement)d;

        target?.Helper.SetUnloadedBehavior((MediaState)e.NewValue);
    }

    private static
        void
        LoadedBehaviorPropertyChanged(
            DependencyObject d,
            DependencyPropertyChangedEventArgs e
        )
    {
        if (e.IsASubPropertyChange) return;

        var target = (MediaElement)d;

        target?.Helper.SetLoadedBehavior((MediaState)e.NewValue);
    }

    internal
        void
        OnMediaFailed(
            object sender,
            ExceptionEventArgs args
        )
    {
        RaiseEvent(
            new ExceptionRoutedEventArgs(
                MediaFailedEvent,
                this,
                args.ErrorException));
    }

    internal
        void
        OnMediaOpened(
            object sender,
            EventArgs args
        )
    {
        RaiseEvent(new RoutedEventArgs(MediaOpenedEvent, this));
    }

    internal
        void
        OnBufferingStarted(
            object sender,
            EventArgs args
        )
    {
        RaiseEvent(new RoutedEventArgs(BufferingStartedEvent, this));
    }

    internal
        void
        OnBufferingEnded(
            object sender,
            EventArgs args
        )
    {
        RaiseEvent(new RoutedEventArgs(BufferingEndedEvent, this));
    }

    internal
        void
        OnMediaEnded(
            object sender,
            EventArgs args
        )
    {
        RaiseEvent(new RoutedEventArgs(MediaEndedEvent, this));
    }

    internal
        void
        OnScriptCommand(
            object sender,
            MediaScriptCommandEventArgs args
        )
    {
        RaiseEvent(
            new MediaScriptCommandRoutedEventArgs(
                ScriptCommandEvent,
                this,
                args.ParameterType,
                args.ParameterValue));
    }
}