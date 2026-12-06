// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Contains the Image class.
//              Layout Spec at Image.xml
//

using System.Windows.Automation.Peers;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using MS.Internal.PresentationFramework;
using MS.Internal.Telemetry.PresentationFramework;
#if OLD_AUTOMATION
using System.Windows.Automation.Provider;
#endif

namespace System.Windows.Controls;

[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
#if OLD_AUTOMATION
[Automation(AccessibilityControlType = "Image")]
#endif
public class Image : FrameworkElement, IUriContext, IProvidePropertyFallback
{
    public ImageSource Source
    {
        get => (ImageSource)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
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

    [CommonDependencyProperty] public static readonly DependencyProperty SourceProperty =
        DependencyProperty.Register(
            "Source",
            typeof(ImageSource),
            typeof(Image),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                OnSourceChanged,
                null),
            null);

    public static readonly RoutedEvent DpiChangedEvent;


    [CommonDependencyProperty] public static readonly DependencyProperty StretchProperty =
        Viewbox.StretchProperty.AddOwner(typeof(Image));

    public static readonly DependencyProperty StretchDirectionProperty =
        Viewbox.StretchDirectionProperty.AddOwner(typeof(Image));


    public static readonly RoutedEvent ImageFailedEvent =
        EventManager.RegisterRoutedEvent(
            "ImageFailed",
            RoutingStrategy.Bubble,
            typeof(EventHandler<ExceptionRoutedEventArgs>),
            typeof(Image));

    public event EventHandler<ExceptionRoutedEventArgs> ImageFailed
    {
        add => AddHandler(ImageFailedEvent, value);
        remove => RemoveHandler(ImageFailedEvent, value);
    }

    public event DpiChangedEventHandler DpiChanged
    {
        add => AddHandler(DpiChangedEvent, value);
        remove => RemoveHandler(DpiChangedEvent, value);
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new ImageAutomationPeer(this);
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        _hasDpiChangedEverFired = true;
        RaiseEvent(new DpiChangedEventArgs(oldDpi, newDpi, DpiChangedEvent, this));
    }

    protected override Size MeasureOverride(Size constraint)
    {
        // A) Image element will fire the Image.DpiChanged event the first time a measure happens in order to support the app
        // loading the best image for that DPI.
        // B) When per-monitor DPI is enabled for an application and a DPI changes (due to moving to a new monitor, or changing the DPI of a monitor), the Image.DpiChanged event
        // will be raised by a tree walk performed by the root visual.
        // If the root visual has already raised this event on the image (B), then we don't want to raise it again in Measure (A).
        // Developers can most efficiently load images for initial display by using BitmapCreateOption = DelayCreation when create a BitmapSource.
        // This will enable only a single decode, instead of sometimes 2.
        if (!_hasDpiChangedEverFired)
        {
            // Marking it true here as well as inside OnDpiChanged in case someone overrides OnDpiChanged but doesn't call base.OnDpiChanged
            _hasDpiChangedEverFired = true;
            var dpiInfo = GetDpi();
            OnDpiChanged(dpiInfo, dpiInfo);
        }

        return MeasureArrangeHelper(constraint);
    }

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        return MeasureArrangeHelper(arrangeSize);
    }

    //
    // protected override void OnArrange(Size arrangeSize)
    // Because Image does not have children and it is inexpensive to compute it's alignment/size,
    // it does not need an OnArrange override.  It will simply use its own RenderSize (set when its
    // Arrange is called) in OnRender.
    //

    protected override void OnRender(DrawingContext dc)
    {
        var imageSource = Source;

        if (imageSource == null) return;

        //computed from the ArrangeOverride return size
        dc.DrawImage(imageSource, new Rect(new Point(), RenderSize));
    }


    Uri IUriContext.BaseUri
    {
        get => BaseUri;
        set => BaseUri = value;
    }

    protected virtual Uri BaseUri
    {
        get => (Uri)GetValue(BaseUriHelper.BaseUriProperty);
        set => SetValue(BaseUriHelper.BaseUriProperty, value);
    }


    private Size MeasureArrangeHelper(Size inputSize)
    {
        var imageSource = Source;
        Size naturalSize = new();

        if (imageSource == null) return naturalSize;

        try
        {
            UpdateBaseUri(this, imageSource);

            naturalSize = imageSource.Size;
        }
        catch (Exception e)
        {
            SetCurrentValue(SourceProperty, null);
            RaiseEvent(new ExceptionRoutedEventArgs(ImageFailedEvent, this, e));
        }

        //get computed scale factor
        var scaleFactor = Viewbox.ComputeScaleFactor(inputSize,
            naturalSize,
            Stretch,
            StretchDirection);

        // Returns our minimum size & sets DesiredSize.
        return new Size(naturalSize.Width * scaleFactor.Width, naturalSize.Height * scaleFactor.Height);
    }

    //
    //  This property
    //  1. Finds the correct initial size for the _effectiveValues store on the current DependencyObject
    //  2. This is a performance optimization
    //
    internal override int EffectiveValuesInitialSize => 19;


    private BitmapSource _bitmapSource;

    // The DpiChanged event is raised in two situations:  
    // (a) the first time the Image is measured, and (b) when the effective DPI changes.
    // This allows the app to choose a bitmap matching (a) the initial DPI, or (b) the new DPI after a change.
    // This boolean detects (a).
    private bool _hasDpiChangedEverFired;


    static Image()
    {
        var style = CreateDefaultStyles();
        StyleProperty.OverrideMetadata(typeof(Image), new FrameworkPropertyMetadata(style));

        //
        // The Stretch & StretchDirection properties are AddOwner'ed from a class which is not
        // base class for Image so the metadata with flags get lost. We need to override them
        // here to make it work again.
        //
        StretchProperty.OverrideMetadata(
            typeof(Image),
            new FrameworkPropertyMetadata(
                Stretch.Uniform,
                FrameworkPropertyMetadataOptions.AffectsMeasure
            )
        );

        StretchDirectionProperty.OverrideMetadata(
            typeof(Image),
            new FrameworkPropertyMetadata(
                StretchDirection.Both,
                FrameworkPropertyMetadataOptions.AffectsMeasure
            )
        );
        DpiChangedEvent = Window.DpiChangedEvent.AddOwner(typeof(Image));

        ControlsTraceLogger.AddControl(TelemetryControls.Image);
    }

    private static Style CreateDefaultStyles()
    {
        Style style = new(typeof(Image), null);
        style.Setters.Add(new Setter(FlowDirectionProperty, FlowDirection.LeftToRight));
        style.Seal();
        return style;
    }

    private void OnSourceDownloaded(object sender, EventArgs e)
    {
        DetachBitmapSourceEvents();
        InvalidateMeasure();
        InvalidateVisual(); //ensure re-rendering
    }

    private void OnSourceFailed(object sender, ExceptionEventArgs e)
    {
        DetachBitmapSourceEvents();
        SetCurrentValue(SourceProperty, null);
        RaiseEvent(new ExceptionRoutedEventArgs(ImageFailedEvent, this, e.ErrorException));
    }

    private void AttachBitmapSourceEvents(BitmapSource bitmapSource)
    {
        DownloadCompletedEventManager.AddHandler(bitmapSource, OnSourceDownloaded);
        DownloadFailedEventManager.AddHandler(bitmapSource, OnSourceFailed);
        DecodeFailedEventManager.AddHandler(bitmapSource, OnSourceFailed);

        _bitmapSource = bitmapSource;
    }

    private void DetachBitmapSourceEvents()
    {
        if (_bitmapSource != null)
        {
            DownloadCompletedEventManager.RemoveHandler(_bitmapSource, OnSourceDownloaded);
            DownloadFailedEventManager.RemoveHandler(_bitmapSource, OnSourceFailed);
            DecodeFailedEventManager.RemoveHandler(_bitmapSource, OnSourceFailed);
            _bitmapSource = null;
        }
    }

    private static void OnSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (!e.IsASubPropertyChange)
        {
            var image = (Image)d;
            var oldValue = (ImageSource)e.OldValue;
            var newValue = (ImageSource)e.NewValue;

            UpdateBaseUri(d, newValue);

            image.DetachBitmapSourceEvents();

            if (newValue is BitmapSource newBitmapSource && newBitmapSource.CheckAccess() && !newBitmapSource.IsFrozen)
                image.AttachBitmapSourceEvents(newBitmapSource);
        }
    }

    private static void UpdateBaseUri(DependencyObject d, ImageSource source)
    {
        if (source is IUriContext && !source.IsFrozen && ((IUriContext)source).BaseUri == null)
        {
            var baseUri = BaseUriHelper.GetBaseUriCore(d);
            if (baseUri != null) ((IUriContext)source).BaseUri = BaseUriHelper.GetBaseUriCore(d);
        }
    }


    bool IProvidePropertyFallback.CanProvidePropertyFallback(string property)
    {
        return string.Equals(property, "Source", StringComparison.Ordinal);
    }

    object IProvidePropertyFallback.ProvidePropertyFallback(string property, Exception cause)
    {
        if (string.Equals(property, "Source", StringComparison.Ordinal))
            RaiseEvent(new ExceptionRoutedEventArgs(ImageFailedEvent, this, cause));

        // For now we do not have a static that represents a bad-image, so just return a null.
        return null;
    }


    private class DownloadCompletedEventManager : WeakEventManager
    {
        //
        //  Constructors
        //

        private DownloadCompletedEventManager()
        {
        }


        //
        //  Private Properties
        //

        // get the event manager for the current thread
        private static DownloadCompletedEventManager CurrentManager
        {
            get
            {
                var managerType = typeof(DownloadCompletedEventManager);
                var manager = (DownloadCompletedEventManager)GetCurrentManager(managerType);

                // at first use, create and register a new manager
                if (manager == null)
                {
                    manager = new DownloadCompletedEventManager();
                    SetCurrentManager(managerType, manager);
                }

                return manager;
            }
        }


        //
        //  Public Methods
        //

        public static void AddHandler(BitmapSource source, EventHandler<EventArgs> handler)
        {
            ArgumentNullException.ThrowIfNull(handler);

            CurrentManager.ProtectedAddHandler(source, handler);
        }

        public static void RemoveHandler(BitmapSource source, EventHandler<EventArgs> handler)
        {
            ArgumentNullException.ThrowIfNull(handler);

            CurrentManager.ProtectedRemoveHandler(source, handler);
        }


        //
        //  Protected Methods
        //

        protected override ListenerList NewListenerList()
        {
            return new ListenerList<EventArgs>();
        }

        protected override void StartListening(object source)
        {
            var typedSource = (BitmapSource)source;
            typedSource.DownloadCompleted += OnDownloadCompleted;
        }

        protected override void StopListening(object source)
        {
            var typedSource = (BitmapSource)source;
            if (typedSource.CheckAccess() && !typedSource.IsFrozen)
                typedSource.DownloadCompleted -= OnDownloadCompleted;
        }


        //
        //  Private Methods
        //

        // event handler for DownloadCompleted event
        private void OnDownloadCompleted(object sender, EventArgs args)
        {
            DeliverEvent(sender, args);
        }
    }

    private class DownloadFailedEventManager : WeakEventManager
    {
        //
        //  Constructors
        //

        private DownloadFailedEventManager()
        {
        }


        //
        //  Private Properties
        //

        // get the event manager for the current thread
        private static DownloadFailedEventManager CurrentManager
        {
            get
            {
                var managerType = typeof(DownloadFailedEventManager);
                var manager = (DownloadFailedEventManager)GetCurrentManager(managerType);

                // at first use, create and register a new manager
                if (manager == null)
                {
                    manager = new DownloadFailedEventManager();
                    SetCurrentManager(managerType, manager);
                }

                return manager;
            }
        }


        //
        //  Public Methods
        //

        public static void AddHandler(BitmapSource source, EventHandler<ExceptionEventArgs> handler)
        {
            ArgumentNullException.ThrowIfNull(handler);

            CurrentManager.ProtectedAddHandler(source, handler);
        }

        public static void RemoveHandler(BitmapSource source, EventHandler<ExceptionEventArgs> handler)
        {
            ArgumentNullException.ThrowIfNull(handler);

            CurrentManager.ProtectedRemoveHandler(source, handler);
        }


        //
        //  Protected Methods
        //

        protected override ListenerList NewListenerList()
        {
            return new ListenerList<ExceptionEventArgs>();
        }

        protected override void StartListening(object source)
        {
            var typedSource = (BitmapSource)source;
            typedSource.DownloadFailed += OnDownloadFailed;
        }

        protected override void StopListening(object source)
        {
            var typedSource = (BitmapSource)source;
            if (typedSource.CheckAccess() && !typedSource.IsFrozen) typedSource.DownloadFailed -= OnDownloadFailed;
        }


        //
        //  Private Methods
        //

        // event handler for DownloadFailed event
        private void OnDownloadFailed(object sender, ExceptionEventArgs args)
        {
            DeliverEvent(sender, args);
        }
    }

    private class DecodeFailedEventManager : WeakEventManager
    {
        //
        //  Constructors
        //

        private DecodeFailedEventManager()
        {
        }


        //
        //  Private Properties
        //

        // get the event manager for the current thread
        private static DecodeFailedEventManager CurrentManager
        {
            get
            {
                var managerType = typeof(DecodeFailedEventManager);
                var manager = (DecodeFailedEventManager)GetCurrentManager(managerType);

                // at first use, create and register a new manager
                if (manager == null)
                {
                    manager = new DecodeFailedEventManager();
                    SetCurrentManager(managerType, manager);
                }

                return manager;
            }
        }


        //
        //  Public Methods
        //

        public static void AddHandler(BitmapSource source, EventHandler<ExceptionEventArgs> handler)
        {
            ArgumentNullException.ThrowIfNull(handler);

            CurrentManager.ProtectedAddHandler(source, handler);
        }

        public static void RemoveHandler(BitmapSource source, EventHandler<ExceptionEventArgs> handler)
        {
            ArgumentNullException.ThrowIfNull(handler);

            CurrentManager.ProtectedRemoveHandler(source, handler);
        }


        //
        //  Protected Methods
        //

        protected override ListenerList NewListenerList()
        {
            return new ListenerList<ExceptionEventArgs>();
        }

        protected override void StartListening(object source)
        {
            var typedSource = (BitmapSource)source;
            typedSource.DecodeFailed += OnDecodeFailed;
        }

        protected override void StopListening(object source)
        {
            var typedSource = (BitmapSource)source;
            if (typedSource.CheckAccess() && !typedSource.IsFrozen) typedSource.DecodeFailed -= OnDecodeFailed;
        }


        //
        //  Private Methods
        //

        // event handler for DecodeFailed event
        private void OnDecodeFailed(object sender, ExceptionEventArgs args)
        {
            DeliverEvent(sender, args);
        }
    }
}