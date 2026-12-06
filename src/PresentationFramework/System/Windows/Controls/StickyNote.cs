// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Globalization;
using System.Windows.Annotations;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using MS.Internal;
using MS.Internal.Annotations.Component;
using MS.Internal.Commands;
using MS.Internal.Controls.StickyNote;
using MS.Internal.KnownBoxes;
using MS.Utility;

namespace System.Windows.Controls;

public enum StickyNoteType
{
    Text,
    Ink
}

[TemplatePart(Name = SNBConstants.c_CloseButtonId, Type = typeof(Button))]
[TemplatePart(Name = SNBConstants.c_TitleThumbId, Type = typeof(Thumb))]
[TemplatePart(Name = SNBConstants.c_BottomRightResizeThumbId, Type = typeof(Thumb))]
[TemplatePart(Name = SNBConstants.c_ContentControlId, Type = typeof(ContentControl))]
[TemplatePart(Name = SNBConstants.c_IconButtonId, Type = typeof(Button))]
[TemplatePart(Name = SNBConstants.c_CopyMenuId, Type = typeof(MenuItem))]
[TemplatePart(Name = SNBConstants.c_PasteMenuId, Type = typeof(MenuItem))]
[TemplatePart(Name = SNBConstants.c_InkMenuId, Type = typeof(MenuItem))]
[TemplatePart(Name = SNBConstants.c_SelectMenuId, Type = typeof(MenuItem))]
[TemplatePart(Name = SNBConstants.c_EraseMenuId, Type = typeof(MenuItem))]
public sealed partial class StickyNoteControl : Control,
    IAnnotationComponent
{
    internal static readonly DependencyPropertyKey AuthorPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "Author",
            typeof(string),
            typeof(StickyNoteControl),
            new FrameworkPropertyMetadata(string.Empty));

    public static readonly DependencyProperty AuthorProperty = AuthorPropertyKey.DependencyProperty;

    public static readonly DependencyProperty IsExpandedProperty =
        DependencyProperty.Register(
            "IsExpanded",
            typeof(bool),
            typeof(StickyNoteControl),
            new FrameworkPropertyMetadata(
                BooleanBoxes.TrueBox,
                _OnIsExpandedChanged));

    public static readonly DependencyProperty IsActiveProperty =
        DependencyProperty.RegisterAttached("IsActive",
            typeof(bool),
            typeof(StickyNoteControl),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox,
                FrameworkPropertyMetadataOptions.Inherits));

    internal static readonly DependencyPropertyKey IsMouseOverAnchorPropertyKey =
        DependencyProperty.RegisterReadOnly("IsMouseOverAnchor",
            typeof(bool),
            typeof(StickyNoteControl),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

    public static readonly DependencyProperty IsMouseOverAnchorProperty =
        IsMouseOverAnchorPropertyKey.DependencyProperty;

    public static readonly DependencyProperty CaptionFontFamilyProperty =
        DependencyProperty.Register(
            "CaptionFontFamily",
            typeof(FontFamily),
            typeof(StickyNoteControl),
            new FrameworkPropertyMetadata(
                SystemFonts.MessageFontFamily,
                FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty CaptionFontSizeProperty =
        DependencyProperty.Register(
            "CaptionFontSize",
            typeof(double),
            typeof(StickyNoteControl),
            new FrameworkPropertyMetadata(
                SystemFonts.MessageFontSize,
                FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty CaptionFontStretchProperty =
        DependencyProperty.Register(
            "CaptionFontStretch",
            typeof(FontStretch),
            typeof(StickyNoteControl),
            new FrameworkPropertyMetadata(
                FontStretches.Normal,
                FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty CaptionFontStyleProperty =
        DependencyProperty.Register(
            "CaptionFontStyle",
            typeof(FontStyle), typeof(StickyNoteControl),
            new FrameworkPropertyMetadata(
                SystemFonts.MessageFontStyle,
                FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty CaptionFontWeightProperty =
        DependencyProperty.Register(
            "CaptionFontWeight",
            typeof(FontWeight),
            typeof(StickyNoteControl),
            new FrameworkPropertyMetadata(
                SystemFonts.MessageFontWeight,
                FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty PenWidthProperty =
        DependencyProperty.Register(
            "PenWidth",
            typeof(double),
            typeof(StickyNoteControl),
            new FrameworkPropertyMetadata(
                new DrawingAttributes().Width,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                _UpdateInkDrawingAttributes));

    private static readonly DependencyPropertyKey StickyNoteTypePropertyKey =
        DependencyProperty.RegisterReadOnly(
            "StickyNoteType",
            typeof(StickyNoteType),
            typeof(StickyNoteControl),
            new FrameworkPropertyMetadata(StickyNoteType.Text));

    public static readonly DependencyProperty StickyNoteTypeProperty = StickyNoteTypePropertyKey.DependencyProperty;


    public static readonly RoutedCommand DeleteNoteCommand = new("DeleteNote", typeof(StickyNoteControl));

    public static readonly RoutedCommand InkCommand = new("Ink", typeof(StickyNoteControl));


    private static readonly DependencyProperty InkEditingModeProperty =
        DependencyProperty.Register(
            "InkEditingMode",
            typeof(InkCanvasEditingMode),
            typeof(StickyNoteControl),
            new FrameworkPropertyMetadata(
                InkCanvasEditingMode.None));

    private MarkedHighlightComponent _anchor; //holds inactive, active, focused state


    private LockHelper _lockHelper;

    private StrokeChangedHandler<PropertyDataChangedEventArgs> _propertyDataChangedHandler;

    // Cache for the dependency properties
    private StickyNoteType _stickyNoteType = StickyNoteType.Text;
    private StrokeChangedHandler<DrawingAttributesReplacedEventArgs> _strokeDrawingAttributesReplacedHandler;
    private StrokeChangedHandler<EventArgs> _strokePacketDataChangedHandler;


    static StickyNoteControl()
    {
        var owner = typeof(StickyNoteControl);

        // Register event handlers
        // 
        // We want to bring a note to front when the input device is pressed down on it at the first time.
        // StickyNote invokes PresentationContext.BringToFront method to achieve it.
        // Eventually the Annotation AdornerLayer will re-arrange index of its children to change their "Z-Order".
        // So, the BringToFront could temporarily remove StickyNote from the visual tree.
        // But the hosted InkCanvas might capture Stylus for collecting packets. If the host note is removed from the tree, the capture
        // will be released automatically which will mess up the InkCanvas' states.
        // So we have to do BringToFront before InkCanvas does capture. Adding a handler of PreviewStylusDownEvent fixes the problem.
        // Unfortunately we still need the existing handler of PreviewMouseDownEvent since there is no stylus event for text StickyNote.

        // FUTURE-2005/05/27-WAYNEZEN,
        // Regardsing to Flick, We should remove the listener for PreviewStylusDownEvent if we turn InkCanvas EditingMode to None
        // when StickyNote losts the focus. The line needs to be revisited.
        EventManager.RegisterClassHandler(owner, Stylus.PreviewStylusDownEvent,
            new StylusDownEventHandler(_OnPreviewDeviceDown));
        EventManager.RegisterClassHandler(owner, Mouse.PreviewMouseDownEvent,
            new MouseButtonEventHandler(_OnPreviewDeviceDown));
        EventManager.RegisterClassHandler(owner, Mouse.MouseDownEvent, new MouseButtonEventHandler(_OnDeviceDown));
        EventManager.RegisterClassHandler(owner, ContextMenuService.ContextMenuOpeningEvent,
            new ContextMenuEventHandler(_OnContextMenuOpening));

        CommandHelpers.RegisterCommandHandler(typeof(StickyNoteControl), DeleteNoteCommand,
            _OnCommandExecuted, _OnQueryCommandEnabled);
        CommandHelpers.RegisterCommandHandler(typeof(StickyNoteControl), InkCommand,
            _OnCommandExecuted, _OnQueryCommandEnabled);

        //
        // set the main style CRK to the default theme style key
        //
        DefaultStyleKeyProperty.OverrideMetadata(owner, new FrameworkPropertyMetadata(
            new ComponentResourceKey(typeof(PresentationUIStyleResources), "StickyNoteControlStyleKey")));

        KeyboardNavigation.TabNavigationProperty.OverrideMetadata(owner,
            new FrameworkPropertyMetadata(KeyboardNavigationMode.Local));
        IsTabStopProperty.OverrideMetadata(owner, new FrameworkPropertyMetadata(false));

        // Override the changed callback of the Foreground Property.
        ForegroundProperty.OverrideMetadata(
            owner,
            new FrameworkPropertyMetadata(_UpdateInkDrawingAttributes));

        FontFamilyProperty.OverrideMetadata(owner, new FrameworkPropertyMetadata(OnFontPropertyChanged));
        FontSizeProperty.OverrideMetadata(owner, new FrameworkPropertyMetadata(OnFontPropertyChanged));
        FontStretchProperty.OverrideMetadata(owner, new FrameworkPropertyMetadata(OnFontPropertyChanged));
        FontStyleProperty.OverrideMetadata(owner, new FrameworkPropertyMetadata(OnFontPropertyChanged));
        FontWeightProperty.OverrideMetadata(owner, new FrameworkPropertyMetadata(OnFontPropertyChanged));
    }

    private StickyNoteControl() : this(StickyNoteType.Text)
    {
    }

    internal StickyNoteControl(StickyNoteType type)
    {
        _stickyNoteType = type;
        SetValue(StickyNoteTypePropertyKey, type);
        InitStickyNoteControl();
    }

    public string Author => (string)GetValue(AuthorProperty);

    public bool IsExpanded
    {
        get => (bool)GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }

    public bool IsActive => (bool)GetValue(IsActiveProperty);

    public bool IsMouseOverAnchor => (bool)GetValue(IsMouseOverAnchorProperty);

    public FontFamily CaptionFontFamily
    {
        get => (FontFamily)GetValue(CaptionFontFamilyProperty);
        set => SetValue(CaptionFontFamilyProperty, value);
    }

    public double CaptionFontSize
    {
        get => (double)GetValue(CaptionFontSizeProperty);
        set => SetValue(CaptionFontSizeProperty, value);
    }

    public FontStretch CaptionFontStretch
    {
        get => (FontStretch)GetValue(CaptionFontStretchProperty);
        set => SetValue(CaptionFontStretchProperty, value);
    }

    public FontStyle CaptionFontStyle
    {
        get => (FontStyle)GetValue(CaptionFontStyleProperty);
        set => SetValue(CaptionFontStyleProperty, value);
    }

    public FontWeight CaptionFontWeight
    {
        get => (FontWeight)GetValue(CaptionFontWeightProperty);
        set => SetValue(CaptionFontWeightProperty, value);
    }

    public double PenWidth
    {
        get => (double)GetValue(PenWidthProperty);
        set => SetValue(PenWidthProperty, value);
    }

    public StickyNoteType StickyNoteType => (StickyNoteType)GetValue(StickyNoteTypeProperty);

    public IAnchorInfo AnchorInfo
    {
        get
        {
            if (_attachedAnnotation != null)
                return _attachedAnnotation;
            return null;
        }
    }

    internal StickyNoteContentControl Content { get; private set; }

    private bool IsDirty { get; set; }

    // This is the getter of _lockHelper which is a helper object for locking/unlocking a specified flag automatically.
    private LockHelper InternalLocker
    {
        get
        {
            // Check if we have create a helper. If not, we go ahead create one.
            _lockHelper ??= new LockHelper();

            return _lockHelper;
        }
    }


    public override void OnApplyTemplate()
    {
        // No need for calling VerifyAccess since we call the method on the base here.
        base.OnApplyTemplate();

        // Ensure the type
        if (IsExpanded) EnsureStickyNoteType();

        // Setup the inner controls with the Annotation's data
        UpdateSNCWithAnnotation(SNCAnnotation.AllValues);

        // If the visual tree just gets populated from the new style, we have to add our event handles to the individual
        // elements.
        if (!IsExpanded)
        {
            var button = GetIconButton();
            button?.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnButtonClick));
        }
        else
        {
            var closeButton = GetCloseButton();
            closeButton?.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnButtonClick));

            var titleThumb = GetTitleThumb();
            if (titleThumb != null)
            {
                titleThumb.AddHandler(Thumb.DragDeltaEvent, new DragDeltaEventHandler(OnDragDelta));
                titleThumb.AddHandler(Thumb.DragCompletedEvent, new DragCompletedEventHandler(OnDragCompleted));
            }

            var resizeThumb = GetResizeThumb();
            if (resizeThumb != null)
            {
                resizeThumb.AddHandler(Thumb.DragDeltaEvent, new DragDeltaEventHandler(OnDragDelta));
                resizeThumb.AddHandler(Thumb.DragCompletedEvent, new DragCompletedEventHandler(OnDragCompleted));
            }

            // Set up the bindings to the menuitems.
            SetupMenu();
        }
    }


    protected override void OnTemplateChanged(ControlTemplate oldTemplate, ControlTemplate newTemplate)
    {
        // No need for calling VerifyAccess since we call the method on the base here.
        base.OnTemplateChanged(oldTemplate, newTemplate);

        // If StickyNote's control template has been changed, we should invalidate current cached controls.
        ClearCachedControls();
    }

    protected override void OnIsKeyboardFocusWithinChanged(DependencyPropertyChangedEventArgs args)
    {
        base.OnIsKeyboardFocusWithinChanged(args);

        // If we lost focus due to a context menu on some element within us,
        // we don't consider that a loss of focus.  We simply exit early.
        if (Keyboard.FocusedElement is ContextMenu menu)
            if (menu.PlacementTarget != null && menu.PlacementTarget.IsDescendantOf(this))
                return;

        // Must update our anchor that we are now focused or not focused.
        _anchor.Focused = IsKeyboardFocusWithin;
    }

    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs args)
    {
        // No need for calling VerifyAccess since we call the method on the base here.
        base.OnGotKeyboardFocus(args);

        // Dwayne's Input BC(#73066) changed the behavior of mouse button event.
        // So we could get GotKeyboardFocus event without the visual being set up.
        // Now, we verify the visual is ready by invoking ApplyTemplate.
        ApplyTemplate();

        // We are interested in the expanded note.
        if (IsExpanded)
        {
            Invariant.Assert(Content != null);

            BringToFront();
            // If focus was set on us, we should set the focus on our inner control
            if (args.NewFocus == this)
            {
                var innerControl = Content.InnerControl as UIElement;
                Invariant.Assert(innerControl != null, "InnerControl is null or not a UIElement.");

                // Don't mess with focus if its already on our inner control
                if (!innerControl.IsKeyboardFocused)
                    // We should set the focus to the inner control after it is added the visual tree.
                    innerControl.Focus();
            }
        }
    }


    private void EnsureStickyNoteType()
    {
        var contentContainer = GetContentContainer();

        // Check whether we need to recreate a content control based on the new type.
        if (Content != null)
        {
            // Check if the type has been changed
            if (Content.Type != _stickyNoteType)
            {
                // Recreate the content control when the type has been changed.
                DisconnectContent();
                Content = StickyNoteContentControlFactory.CreateContentControl(_stickyNoteType, contentContainer);
                ConnectContent();
            }
        }
        else
        {
            Content = StickyNoteContentControlFactory.CreateContentControl(_stickyNoteType, contentContainer);
            ConnectContent();
        }
    }

    private void DisconnectContent()
    {
        Invariant.Assert(Content != null, "Content is null.");

        // Unregister for all events and clear bindings
        StopListenToContentControlEvent();
        UnbindContentControlProperties();

        Content = null;
    }

    private void ConnectContent()
    {
        Invariant.Assert(Content != null);

        // Set the default inking mode and attributes
        if (Content.InnerControl is InkCanvas innerInkCanvas)
        {
            // Create the event handlers we'll use for ink notes
            InitializeEventHandlers();

            // We set the value on the StickyNoteControl which eventually gets
            // set on the InkCanvas.  The property on the InkCanvas isn't a DP
            // we can't create a one-way binding as would be preferred.
            SetValue(InkEditingModeProperty, InkCanvasEditingMode.Ink);

            UpdateInkDrawingAttributes();
        }

        // Register for events and setup bindings
        StartListenToContentControlEvent();
        BindContentControlProperties();
    }

    private Button GetCloseButton()
    {
        return GetTemplateChild(SNBConstants.c_CloseButtonId) as Button;
    }

    private Button GetIconButton()
    {
        return GetTemplateChild(SNBConstants.c_IconButtonId) as Button;
    }

    private Thumb GetTitleThumb()
    {
        return GetTemplateChild(SNBConstants.c_TitleThumbId) as Thumb;
    }

    private UIElement GetContentContainer()
    {
        return GetTemplateChild(SNBConstants.c_ContentControlId) as UIElement;
    }

    private Thumb GetResizeThumb()
    {
        return GetTemplateChild(SNBConstants.c_BottomRightResizeThumbId) as Thumb;
    }


    private static void _OnIsExpandedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var snc = (StickyNoteControl)d;

        snc.OnIsExpandedChanged();
    }

    private static void OnFontPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var stickyNoteControl = (StickyNoteControl)d;
        if (stickyNoteControl.Content != null && stickyNoteControl.Content.Type != StickyNoteType.Ink)
        {
            var innerControl = stickyNoteControl.Content.InnerControl;
            innerControl?.SetValue(e.Property, e.NewValue);
        }
    }

    private static void _UpdateInkDrawingAttributes(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // Update the DrawingAttributes
        var stickyNoteControl = (StickyNoteControl)d;
        stickyNoteControl.UpdateInkDrawingAttributes();

        if (e.Property == ForegroundProperty && stickyNoteControl.Content != null &&
            stickyNoteControl.Content.Type != StickyNoteType.Ink)
        {
            var innerControl = stickyNoteControl.Content.InnerControl;
            innerControl?.SetValue(ForegroundProperty, e.NewValue);
        }
    }


    // A class handler for TextBox.TextChanged events
    //      obj       -   the event sender
    //      args    -   Event argument
    private void OnTextChanged(object obj, TextChangedEventArgs args)
    {
        // We must update the annotation asynchronously because we can't Since Textbox doesn't allow any layout measurement during its content is changing, we have to do
        // the update asynchronously.  We also prevent updating the annotation when the content in the
        // textbox was changed due to a change in the annotation itself.
        if (!InternalLocker.IsLocked(LockHelper.LockFlag.DataChanged))
        {
            //fire trace event
            EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation,
                EventTrace.Event.AnnotationTextChangedBegin);
            try
            {
                AsyncUpdateAnnotation(XmlToken.Text);
                //Dispatcher.BeginInvoke(DispatcherPriority.Normal, new DispatcherOperationCallback(AsyncUpdateAnnotation), XmlToken.Text);
                IsDirty = true;
            }
            finally
            {
                //fire trace event
                EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation,
                    EventTrace.Event.AnnotationTextChangedEnd);
            }
        }
    }

    private static void _OnDeviceDown<TEventArgs>(object sender, TEventArgs args)
        where TEventArgs : InputEventArgs
    {
        // Block all mouse downs from leaving this control
        args.Handled = true;
    }

    private static void _OnContextMenuOpening(object sender, ContextMenuEventArgs args)
    {
        // Block all ContextMenuOpenings from leaving this control
        if (args.TargetElement is not ScrollBar) args.Handled = true;
    }

    // A generic class handler for both Stylus.PreviewStylusDown and Mouse.PreviewMouseDown events
    //      dc       -   the event sender
    //      args    -   Event argument
    private static void _OnPreviewDeviceDown<TEventArgs>(object sender, TEventArgs args)
        where TEventArgs : InputEventArgs
    {
        IInputElement captured = null;
        StylusDevice stylusDevice = null;
        MouseDevice mouseDevice = null;

        // Check whether Stylus or Mouse has been captured.
        stylusDevice = args.Device as StylusDevice;
        if (stylusDevice != null)
        {
            captured = stylusDevice.Captured;
        }
        else
        {
            mouseDevice = args.Device as MouseDevice;

            if (mouseDevice != null) captured = mouseDevice.Captured;
        }

        // ContextMenu may capture the inputdevice in front.
        // If the device is captured by an element other than StickyNote, we should not try to bring note to front.
        if (sender is StickyNoteControl snc && (captured == snc || captured == null))
            snc.OnPreviewDeviceDown(sender, args);
    }

    private void OnInkCanvasStrokesReplacedEventHandler(object sender, InkCanvasStrokesReplacedEventArgs e)
    {
        StopListenToStrokesEvent(e.PreviousStrokes);
        StartListenToStrokesEvent(e.NewStrokes);
    }

    private void OnInkCanvasSelectionMovingEventHandler(object sender, InkCanvasSelectionEditingEventArgs e)
    {
        var newRectangle = e.NewRectangle;
        if (newRectangle.X < 0 || newRectangle.Y < 0)
        {
            newRectangle.X = newRectangle.X < 0d ? 0d : newRectangle.X;
            newRectangle.Y = newRectangle.Y < 0d ? 0d : newRectangle.Y;
            e.NewRectangle = newRectangle;
        }
    }

    private void OnInkCanvasSelectionResizingEventHandler(object sender, InkCanvasSelectionEditingEventArgs e)
    {
        var newRectangle = e.NewRectangle;
        if (newRectangle.X < 0 || newRectangle.Y < 0)
        {
            if (newRectangle.X < 0)
            {
                //newRect.X is negative, simply add it to width to subtract it
                newRectangle.Width += newRectangle.X;
                newRectangle.X = 0d;
            }

            if (newRectangle.Y < 0)
            {
                //newRect.Y is negative, simply add it to height to subtract it
                newRectangle.Height += newRectangle.Y;
                newRectangle.Y = 0d;
            }

            e.NewRectangle = newRectangle;
        }
    }

    // A handler for the events of ink stroke being changed.
    private void OnInkStrokesChanged(object sender, StrokeCollectionChangedEventArgs args)
    {
        // We have two options for tracking ink's dirty flag.
        // 1) use the UndoStateChanged event to detect when any data changes in the Ink object model
        //      Advantages:
        //          Handles ALL data changes in Ink object model
        //          One event handler
        //      Disadvantages:
        //          Very perf intensive since undo serialization is triggered
        // 2) Handle the StrokesChanged or DrawingAttributesChanged events to detect when specific kinds of data change in the Ink object model.
        //      Advantages:
        //          Efficient since no serialization occurs.
        //          Very targeted handling of types of data changes (e.g. points/transforms, drawing attributes)
        //      Disadvantages:
        //          Does not include changes to ExtendedProperties/ExtendedProperties and potentially 3rd party events. - not a true 100% perfect dirty flag

        // Since we only care about transforms/points and drawing attributes for now, #2 is a better choice.

        StopListenToStrokeEvent(args.Removed);
        StartListenToStrokeEvent(args.Added);

        if (args.Removed.Count > 0 || args.Added.Count > 0)
        {
            Invariant.Assert(Content != null && Content.InnerControl is InkCanvas);
            var parent = VisualTreeHelper.GetParent(Content.InnerControl) as FrameworkElement;

            // Invalidate ContentArea's measure so that scrollbar could be updated correctly.
            parent?.InvalidateMeasure();
        }

        //fire trace event
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.AnnotationInkChangedBegin);
        try
        {
            // Update the Ink in the annotation.
            UpdateAnnotationWithSNC(XmlToken.Ink);
            IsDirty = true;
        }
        finally
        {
            //fire trace event
            EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.AnnotationInkChangedEnd);
        }
    }

    private void InitStickyNoteControl()
    {
        //set the anchor as DataContext
        var type = _stickyNoteType == StickyNoteType.Text ? TextSchemaName : InkSchemaName;
        _anchor = new MarkedHighlightComponent(type, this);

        IsDirty = false;

        //listen to Loaded event to set Focus if needed
        Loaded += OnLoadedEventHandler;
    }

    private void InitializeEventHandlers()
    {
        _propertyDataChangedHandler = new StrokeChangedHandler<PropertyDataChangedEventArgs>(this);
        _strokeDrawingAttributesReplacedHandler = new StrokeChangedHandler<DrawingAttributesReplacedEventArgs>(this);
        _strokePacketDataChangedHandler = new StrokeChangedHandler<EventArgs>(this);
    }


    private void OnButtonClick(object sender, RoutedEventArgs e)
    {
        var currentExpanded = IsExpanded;
        SetCurrentValueInternal(IsExpandedProperty, BooleanBoxes.Box(!currentExpanded));
    }

    private void DeleteStickyNote()
    {
        Invariant.Assert(_attachedAnnotation != null, "AttachedAnnotation is null.");
        Invariant.Assert(_attachedAnnotation.Store != null, "AttachedAnnotation's Store is null.");

        _attachedAnnotation.Store.DeleteAnnotation(_attachedAnnotation.Annotation.Id);
    }

    private void OnDragCompleted(object sender, DragCompletedEventArgs args)
    {
        var source = args.Source as Thumb;

        // Update the cached offsets of StickyNote
        if (source == GetTitleThumb())
            // Update the Top and Left in the annotation.
            UpdateAnnotationWithSNC(XmlToken.XOffset | XmlToken.YOffset | XmlToken.Left | XmlToken.Top);
        else if (source == GetResizeThumb())
            // Update the Width and Height and Top and Left in the annotation.
            UpdateAnnotationWithSNC(XmlToken.XOffset | XmlToken.YOffset | XmlToken.Width | XmlToken.Height |
                                    XmlToken.Left | XmlToken.Top);
    }

    private void OnDragDelta(object sender, DragDeltaEventArgs args)
    {
        Invariant.Assert(IsExpanded, "Dragging occurred when the StickyNoteControl was not expanded.");

        var source = args.Source as Thumb;
        var horizontalChange = args.HorizontalChange;

        // Because we are self-mirroring, we have flipped the layout within the note
        // but our environment isn't flipped.  The Thumb (within the note) is providing
        // mirrored values but we will use them to position ourselves within the unmirrored
        // environment, so we flip the values again before using them.
        if (_selfMirroring) horizontalChange = -horizontalChange;

        if (source == GetTitleThumb())
            OnTitleDragDelta(horizontalChange, args.VerticalChange);
        else if (source == GetResizeThumb()) OnResizeDragDelta(args.HorizontalChange, args.VerticalChange);

        // Update the cached offsets of StickyNote
        UpdateOffsets();
    }

    private void OnTitleDragDelta(double horizontalChange, double verticalChange)
    {
        Invariant.Assert(IsExpanded);

        var rectNote = StickyNoteBounds;
        var rectPage = PageBounds;

        // These are the minimum widths that must be visible when a note is partially off
        // the left or right side of a page.  The difference is due to the Close button
        // being on one side and wanting some of the title bar to be visible on that side.
        double leftBoundary = 45;
        double rightBoundary = 20;

        // Because we are self-mirroring, we need to flip the minimum widths
        if (_selfMirroring)
        {
            var temp = rightBoundary;
            rightBoundary = leftBoundary;
            leftBoundary = temp;
        }

        // Figure out the new position while enforcing a portion of the note being always on the page.
        Point minBoundary = new(-(rectNote.X + rectNote.Width - leftBoundary), -rectNote.Y);
        Point maxBoundary = new(rectPage.Width - rectNote.X - rightBoundary, rectPage.Height - rectNote.Y - 20);

        horizontalChange = Math.Min(Math.Max(minBoundary.X, horizontalChange), maxBoundary.X);
        verticalChange = Math.Min(Math.Max(minBoundary.Y, verticalChange), maxBoundary.Y);

        var currentTransform = PositionTransform;

        // Include any temporary delta we are currently using to avoid any visible jumping to the user
        PositionTransform = new TranslateTransform(currentTransform.X + horizontalChange + _deltaX,
            currentTransform.Y + verticalChange + _deltaY);
        _deltaX = _deltaY = 0;

        IsDirty = true;
    }


    private void OnResizeDragDelta(double horizontalChange, double verticalChange)
    {
        Invariant.Assert(IsExpanded);

        var rectNote = StickyNoteBounds;

        var wNew = rectNote.Width + horizontalChange;
        var hNew = rectNote.Height + verticalChange;

        // This method doesn't apply during self-mirroring because
        // we are actually moving the note during which time the note's
        // location is bounded by the page borders (plus a cushion).
        if (!_selfMirroring)
            // If the new size would put the right side of the SN off the page
            // we don't allow that resize anymore.
            if (rectNote.X + wNew < 45)
                wNew = rectNote.Width;

        var minWidth = MinWidth;
        var minHeight = MinHeight;

        if (wNew < minWidth)
        {
            wNew = minWidth;
            // This is only used in self-mirroring - if we clamp the size change,
            // we must also clamp the move (see below)
            horizontalChange = wNew - Width;
        }

        if (hNew < minHeight) hNew = minHeight;

        SetCurrentValueInternal(WidthProperty, wNew);
        SetCurrentValueInternal(HeightProperty, hNew);

        // Because we are self-mirroring, as the note changes size we have to
        // move it to make it appear its changing size from the left (where the
        // resize handle is located during mirroring) instead of the right which
        // is what is actually happening.
        if (_selfMirroring)
            OnTitleDragDelta(-horizontalChange, 0);
        else
            // This appears to be a no-op but OnTitleDragDelta also takes
            // care of applying permanently any temporary offsets
            OnTitleDragDelta(0, 0);

        IsDirty = true;
    }

    private void OnPreviewDeviceDown(object dc, InputEventArgs args)
    {
        if (IsExpanded)
        {
            var eatEvent = false;

            if (!IsKeyboardFocusWithin && StickyNoteType == StickyNoteType.Ink)
                // Only event we want to `swallow here is a click on the InkCanvas
                // when the StickyNote isn't focused because RTI isn't set up yet
                if (args.OriginalSource is Visual source)
                {
                    Invariant.Assert(Content.InnerControl != null, "InnerControl is null.");
                    eatEvent = source.IsDescendantOf(Content.InnerControl);
                }

            // Will have no effect if already in front
            BringToFront();

            if (!IsActive || !IsKeyboardFocusWithin) Focus();

            if (eatEvent) args.Handled = true;
        }
    }

    private void OnLoadedEventHandler(object sender, RoutedEventArgs e)
    {
        if (IsExpanded)
        {
            // Setup the inner controls with the Annotation's data - we must have correct
            // values for SN sizes before Focus->BringIntoView is invoked
            UpdateSNCWithAnnotation(SNCAnnotation.Sizes);

            if (_sncAnnotation.IsNewAnnotation)
                // 
                // After the annotations has been added, we should set focus on the element.
                Focus();
        }

        //unregister
        Loaded -= OnLoadedEventHandler;
    }


    private void ClearCachedControls()
    {
        if (Content != null)
            // Disconnect the content control which will be re-connected to the new ContentControl
            // in ApplyTemplate when the new visual tree is populated from the new control template.
            DisconnectContent();

        var closeButton = GetCloseButton();
        closeButton?.RemoveHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnButtonClick));

        var iconButton = GetIconButton();
        iconButton?.RemoveHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnButtonClick));

        var titleThumb = GetTitleThumb();
        if (titleThumb != null)
        {
            titleThumb.RemoveHandler(Thumb.DragDeltaEvent, new DragDeltaEventHandler(OnDragDelta));
            titleThumb.RemoveHandler(Thumb.DragCompletedEvent, new DragCompletedEventHandler(OnDragCompleted));
        }

        var resizeThumb = GetResizeThumb();
        if (resizeThumb != null)
        {
            resizeThumb.RemoveHandler(Thumb.DragDeltaEvent, new DragDeltaEventHandler(OnDragDelta));
            resizeThumb.RemoveHandler(Thumb.DragCompletedEvent, new DragCompletedEventHandler(OnDragCompleted));
        }
    }

    private void OnIsExpandedChanged()
    {
        InvalidateTransform();

        // Update the Iconized in the annotation.
        UpdateAnnotationWithSNC(XmlToken.IsExpanded);

        IsDirty = true;

        if (IsExpanded)
        {
            BringToFront();
            // We request the focus from a dispatcher callback because we may
            // have been called from a
            Dispatcher.BeginInvoke(DispatcherPriority.Background, new DispatcherOperationCallback(AsyncTakeFocus),
                null);
        }
        else
        {
            GiveUpFocus();
            SendToBack();
        }
    }

    private object AsyncTakeFocus(object notUsed)
    {
        Focus();

        return null;
    }

    private void GiveUpFocus()
    {
        // Only send focus away when we actually have it.
        if (IsKeyboardFocusWithin)
        {
            // Start with the attached annotation's parent,
            // walk up the tree looking for the first element
            // to take focus.
            var transferred = false;
            var parent = _attachedAnnotation.Parent;
            IInputElement newFocus = null;

            while (parent != null && !transferred)
            {
                newFocus = parent as IInputElement;
                if (newFocus != null) transferred = newFocus.Focus();

                // Go up the parent chain if focus wasn't taken
                if (!transferred) parent = GetFrameworkParent(parent);
            }

            // If no element was found, just give up focus
            if (!transferred) Keyboard.Focus(null);
        }
    }

    private void BringToFront()
    {
        var pc = ((IAnnotationComponent)this).PresentationContext;
        pc?.BringToFront(this);
    }

    private void SendToBack()
    {
        var pc = ((IAnnotationComponent)this).PresentationContext;
        pc?.SendToBack(this);
    }

    private void InvalidateTransform()
    {
        var pc = ((IAnnotationComponent)this).PresentationContext;
        pc?.InvalidateTransform(this);
    }

    private object AsyncUpdateAnnotation(object arg)
    {
        UpdateAnnotationWithSNC((XmlToken)arg);
        return null;
    }

    private void BindContentControlProperties()
    {
        Invariant.Assert(Content != null);

        // ISSUE-2005/03/23/WAYNEZEN,
        // Somehow, the bound font family can't be loaded again by Parser once the attribute persists in XAML.
        // Since InkCanvas doesn't care about FontFamily, we just walk the issue around by not binding the property.
        if (Content.Type != StickyNoteType.Ink)
        {
            var innerControl = Content.InnerControl;
            innerControl.SetValue(FontFamilyProperty, GetValue(FontFamilyProperty));
            innerControl.SetValue(FontSizeProperty, GetValue(FontSizeProperty));
            innerControl.SetValue(FontStretchProperty, GetValue(FontStretchProperty));
            innerControl.SetValue(FontStyleProperty, GetValue(FontStyleProperty));
            innerControl.SetValue(FontWeightProperty, GetValue(FontWeightProperty));
            innerControl.SetValue(ForegroundProperty, GetValue(ForegroundProperty));
        }
        else
        {
            // Create a TwoWay MultiBinding for InkCanvas.EditingMode.
            // The internal InkCanvas' EditingMode will be determined by
            // both StickyNoteControl.InkEditingMode and StickyNoteControl.IsKeyboardFocusWithin
            // If StickyNoteControl.IsKeyboardFocusWithin is false, the InkCanvas.EditingMode should be none.
            // Otherwise InkCanvas.EditingMode is same as the StickyNoteControl.InkEditingMode.
            MultiBinding inkCanvasEditingMode = new()
            {
                Mode = BindingMode.TwoWay,
                Converter = new InkEditingModeIsKeyboardFocusWithin2EditingMode()
            };

            Binding stickyNoteInkEditingMode = new()
            {
                Mode = BindingMode.TwoWay,
                Path = new PropertyPath(InkEditingModeProperty),
                Source = this
            };

            inkCanvasEditingMode.Bindings.Add(stickyNoteInkEditingMode);

            Binding stickyNoteIsKeyboardFocusWithin = new()
            {
                Path = new PropertyPath(IsKeyboardFocusWithinProperty),
                Source = this
            };

            inkCanvasEditingMode.Bindings.Add(stickyNoteIsKeyboardFocusWithin);

            Content.InnerControl.SetBinding(InkCanvas.EditingModeProperty, inkCanvasEditingMode);
        }
    }

    private void UnbindContentControlProperties()
    {
        Invariant.Assert(Content != null);

        var innerControl = Content.InnerControl;
        if (Content.Type != StickyNoteType.Ink)
        {
            innerControl.ClearValue(FontFamilyProperty);
            innerControl.ClearValue(FontSizeProperty);
            innerControl.ClearValue(FontStretchProperty);
            innerControl.ClearValue(FontStyleProperty);
            innerControl.ClearValue(FontWeightProperty);
            innerControl.ClearValue(ForegroundProperty);
        }
        else
        {
            BindingOperations.ClearBinding(innerControl, InkCanvas.EditingModeProperty);
        }
    }

    private void StartListenToContentControlEvent()
    {
        Invariant.Assert(Content != null);

        if (Content.Type == StickyNoteType.Ink)
        {
            var inkCanvas = Content.InnerControl as InkCanvas;
            Invariant.Assert(inkCanvas != null, "InnerControl is not an InkCanvas for note of type Ink.");
            inkCanvas.StrokesReplaced += OnInkCanvasStrokesReplacedEventHandler;
            inkCanvas.SelectionMoving += OnInkCanvasSelectionMovingEventHandler;
            inkCanvas.SelectionResizing += OnInkCanvasSelectionResizingEventHandler;
            StartListenToStrokesEvent(inkCanvas.Strokes);
        }
        else
        {
            var textBoxBase = Content.InnerControl as TextBoxBase;
            Invariant.Assert(textBoxBase != null, "InnerControl is not a TextBoxBase for note of type Text.");
            textBoxBase.TextChanged += OnTextChanged;
        }
    }

    private void StopListenToContentControlEvent()
    {
        Invariant.Assert(Content != null);

        if (Content.Type == StickyNoteType.Ink)
        {
            var inkCanvas = Content.InnerControl as InkCanvas;
            Invariant.Assert(inkCanvas != null, "InnerControl is not an InkCanvas for note of type Ink.");
            inkCanvas.StrokesReplaced -= OnInkCanvasStrokesReplacedEventHandler;
            inkCanvas.SelectionMoving -= OnInkCanvasSelectionMovingEventHandler;
            inkCanvas.SelectionResizing -= OnInkCanvasSelectionResizingEventHandler;
            StopListenToStrokesEvent(inkCanvas.Strokes);
        }
        else
        {
            var textBoxBase = Content.InnerControl as TextBoxBase;
            Invariant.Assert(textBoxBase != null, "InnerControl is not a TextBoxBase for note of type Text.");
            textBoxBase.TextChanged -= OnTextChanged;
        }
    }

    private void StartListenToStrokesEvent(StrokeCollection strokes)
    {
        strokes.StrokesChanged += OnInkStrokesChanged;
        strokes.PropertyDataChanged += _propertyDataChangedHandler.OnStrokeChanged;
        StartListenToStrokeEvent(strokes);
    }

    private void StopListenToStrokesEvent(StrokeCollection strokes)
    {
        strokes.StrokesChanged -= OnInkStrokesChanged;
        strokes.PropertyDataChanged -= _propertyDataChangedHandler.OnStrokeChanged;
        StopListenToStrokeEvent(strokes);
    }

    private void StartListenToStrokeEvent(IEnumerable<Stroke> strokes)
    {
        foreach (var s in strokes)
        {
            s.DrawingAttributes.AttributeChanged += _propertyDataChangedHandler.OnStrokeChanged;
            s.DrawingAttributesReplaced += _strokeDrawingAttributesReplacedHandler.OnStrokeChanged;
            s.StylusPointsReplaced += _strokePacketDataChangedHandler.OnStrokeChanged;
            s.StylusPoints.Changed += _strokePacketDataChangedHandler.OnStrokeChanged;
            s.PropertyDataChanged += _propertyDataChangedHandler.OnStrokeChanged;
        }
    }

    private void StopListenToStrokeEvent(IEnumerable<Stroke> strokes)
    {
        foreach (var s in strokes)
        {
            s.DrawingAttributes.AttributeChanged -= _propertyDataChangedHandler.OnStrokeChanged;
            s.DrawingAttributesReplaced -= _strokeDrawingAttributesReplacedHandler.OnStrokeChanged;
            s.StylusPointsReplaced -= _strokePacketDataChangedHandler.OnStrokeChanged;
            s.StylusPoints.Changed -= _strokePacketDataChangedHandler.OnStrokeChanged;
            s.PropertyDataChanged -= _propertyDataChangedHandler.OnStrokeChanged;
        }
    }

    private void SetupMenu()
    {
        var inkMenuItem = GetInkMenuItem();
        if (inkMenuItem != null)
        {
            // Bind the EditingMode to item's IsChecked DP.
            Binding checkedBind = new("InkEditingMode")
            {
                Mode = BindingMode.OneWay,
                RelativeSource = RelativeSource.TemplatedParent,
                Converter = new InkEditingModeConverter(),
                ConverterParameter = InkCanvasEditingMode.Ink
            };
            inkMenuItem.SetBinding(MenuItem.IsCheckedProperty, checkedBind);
        }

        var selectMenuItem = GetSelectMenuItem();
        if (selectMenuItem != null)
        {
            // Bind the EditingMode to item's IsChecked DP.
            Binding checkedBind = new("InkEditingMode")
            {
                Mode = BindingMode.OneWay,
                RelativeSource = RelativeSource.TemplatedParent,
                Converter = new InkEditingModeConverter(),
                ConverterParameter = InkCanvasEditingMode.Select
            };
            selectMenuItem.SetBinding(MenuItem.IsCheckedProperty, checkedBind);
        }

        var eraseMenuItem = GetEraseMenuItem();
        if (eraseMenuItem != null)
        {
            // Bind the EditingMode to item's IsChecked DP.
            Binding checkedBind = new("InkEditingMode")
            {
                Mode = BindingMode.OneWay,
                RelativeSource = RelativeSource.TemplatedParent,
                Converter = new InkEditingModeConverter(),
                ConverterParameter = InkCanvasEditingMode.EraseByStroke
            };
            eraseMenuItem.SetBinding(MenuItem.IsCheckedProperty, checkedBind);
        }

        // Set the target for the Copy/Paste commands to our inner control
        var copyMenuItem = GetCopyMenuItem();
        copyMenuItem?.CommandTarget = Content.InnerControl;

        var pasteMenuItem = GetPasteMenuItem();
        pasteMenuItem?.CommandTarget = Content.InnerControl;
    }


    private static void _OnCommandExecuted(object sender, ExecutedRoutedEventArgs args)
    {
        var command = (RoutedCommand)args.Command;
        var snc = sender as StickyNoteControl;

        Invariant.Assert(snc != null, "Unexpected Commands");
        Invariant.Assert(command == DeleteNoteCommand
                         || command == InkCommand, "Unknown Commands");

        if (command == DeleteNoteCommand)
        {
            // DeleteNote Command
            snc.DeleteStickyNote();
        }
        else if (command == InkCommand)
        {
            var content = snc.Content;

            if (content == null || content.Type != StickyNoteType.Ink)
                throw new InvalidOperationException(SR.CannotProcessInkCommand);

            // Set the StickyNoteControl's ink editing mode to the command's parameter
            var mode = (InkCanvasEditingMode)args.Parameter;
            snc.SetValue(InkEditingModeProperty, mode);
        }
    }

    private static void _OnQueryCommandEnabled(object sender, CanExecuteRoutedEventArgs args)
    {
        var command = (RoutedCommand)args.Command;
        var snc = sender as StickyNoteControl;

        Invariant.Assert(snc != null, "Unexpected Commands");
        Invariant.Assert(command == DeleteNoteCommand
                         || command == InkCommand, "Unknown Commands");

        if (command == DeleteNoteCommand)
        {
            // Enable/Disable DeleteNote Command based on the Attached Annotation.
            args.CanExecute = snc._attachedAnnotation != null;
        }
        else if (command == InkCommand)
        {
            var content = snc.Content;

            // Enabled/Disable InkCommand based on the StickyNote type
            args.CanExecute = content != null && content.Type == StickyNoteType.Ink;
        }
        else
        {
            Invariant.Assert(false, "Unknown command.");
        }
    }


    private void UpdateInkDrawingAttributes()
    {
        if (Content == null || Content.Type != StickyNoteType.Ink)
            // Return now if there is no InkCanvas.
            return;

        DrawingAttributes da = new();


        // Make sure the foreground is type of SolidColorBrush.
        if (Foreground is not SolidColorBrush foreground) throw new ArgumentException(SR.InvalidInkForeground);

        da.StylusTip = StylusTip.Ellipse;
        da.Width = PenWidth;
        da.Height = PenWidth;
        da.Color = foreground.Color;

        // Update the DA on InkCanvas.
        ((InkCanvas)Content.InnerControl).DefaultDrawingAttributes = da;
    }


    private MenuItem GetInkMenuItem()
    {
        return GetTemplateChild(SNBConstants.c_InkMenuId) as MenuItem;
    }

    private MenuItem GetSelectMenuItem()
    {
        return GetTemplateChild(SNBConstants.c_SelectMenuId) as MenuItem;
    }

    private MenuItem GetEraseMenuItem()
    {
        return GetTemplateChild(SNBConstants.c_EraseMenuId) as MenuItem;
    }

    private MenuItem GetCopyMenuItem()
    {
        return GetTemplateChild(SNBConstants.c_CopyMenuId) as MenuItem;
    }

    private MenuItem GetPasteMenuItem()
    {
        return GetTemplateChild(SNBConstants.c_PasteMenuId) as MenuItem;
    }

    private Separator GetClipboardSeparator()
    {
        return GetTemplateChild(SNBConstants.c_ClipboardSeparatorId) as Separator;
    }


    // This is a binding converter which alters the IsChecked DP based on ink StickyNote's EditingMode of its InkCanvas.
    private class InkEditingModeConverter : IValueConverter
    {
        public object Convert(object o, Type type, object parameter, CultureInfo culture)
        {
            var expectedMode = (InkCanvasEditingMode)parameter;
            var currentMode = (InkCanvasEditingMode)o;

            // If the current EditingMode is the mode which menuitem is expecting, return true for IsChecked.
            if (currentMode == expectedMode) return true;

            return DependencyProperty.UnsetValue;
        }

        public object ConvertBack(object o, Type type, object parameter, CultureInfo culture)
        {
            return null;
        }
    }

    // This is a binding converter which alters the InkCanvas.EditingMode DP
    // based on StickyNoteControl.InkEditingMode and StickyNoteControl.IsKeyboardFocusWithin.
    private class InkEditingModeIsKeyboardFocusWithin2EditingMode : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            var sncInkEditingMode = (InkCanvasEditingMode)values[0];

            var sncIsKeyboardFocusWithin = (bool)values[1];

            // If there is no focus on the StickyNote, we should return InkCanvasEditingMode.None to disable the RTI.
            // Otherwise return the  value of the StickyNoteControl.InkEditingMode property.
            if (sncIsKeyboardFocusWithin) return sncInkEditingMode;

            return InkCanvasEditingMode.None;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            return [value, Binding.DoNothing];
        }
    }

    // A helper class which suppresses severial handlers to a single methods by using generic
    private class StrokeChangedHandler<TEventArgs>
    {
        private readonly StickyNoteControl _snc;

        public StrokeChangedHandler(StickyNoteControl snc)
        {
            Invariant.Assert(snc != null);
            _snc = snc;
        }

        public void OnStrokeChanged(object sender, TEventArgs t)
        {
            // Dirty the ink data
            _snc.UpdateAnnotationWithSNC(XmlToken.Ink);
            _snc.IsDirty = true;
        }
    }
}