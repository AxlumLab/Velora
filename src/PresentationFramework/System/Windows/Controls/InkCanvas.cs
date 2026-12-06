// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//#define DEBUG_LASSO_FEEDBACK // DO NOT LEAVE ENABLED IN CHECKED IN CODE
//
// Description:
//      Defines an inkable canvas that represents the primary api for
//      editing ink
//

using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Automation.Peers;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Input.StylusPlugIns;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using MS.Internal.Commands;
using MS.Internal.Controls;
using MS.Internal.Ink;
using MS.Internal.KnownBoxes;
using MS.Internal.PresentationFramework;
// IAddChild, ContentPropertyAttribute

namespace System.Windows.Controls;

[ContentProperty("Children")]
public class InkCanvas : FrameworkElement, IAddChild
{
    static InkCanvas()
    {
        var ownerType = typeof(InkCanvas);

        //
        // We should add the following listener as the class handler which will be guarantied to receive the
        // notification before the handler on the instances. So we won't be trapped in the bad state due to the
        // event routing.
        // Listen to stylus events which will be redirected to the current StylusEditingBehavior

        //Down
        EventManager.RegisterClassHandler(ownerType, Stylus.StylusDownEvent,
            new StylusDownEventHandler(_OnDeviceDown));
        EventManager.RegisterClassHandler(ownerType, Mouse.MouseDownEvent,
            new MouseButtonEventHandler(_OnDeviceDown));

        //Up
        EventManager.RegisterClassHandler(ownerType, Stylus.StylusUpEvent,
            new StylusEventHandler(_OnDeviceUp));
        EventManager.RegisterClassHandler(ownerType, Mouse.MouseUpEvent,
            new MouseButtonEventHandler(_OnDeviceUp));


        EventManager.RegisterClassHandler(ownerType, Mouse.QueryCursorEvent,
            new QueryCursorEventHandler(_OnQueryCursor), true);

        // Set up the commanding handlers
        _RegisterClipboardHandlers();
        CommandHelpers.RegisterCommandHandler(ownerType, ApplicationCommands.Delete,
            _OnCommandExecuted, _OnQueryCommandEnabled);

        CommandHelpers.RegisterCommandHandler(ownerType, ApplicationCommands.SelectAll,
            Key.A, ModifierKeys.Control, _OnCommandExecuted, _OnQueryCommandEnabled);

        CommandHelpers.RegisterCommandHandler(ownerType, DeselectCommand,
            _OnCommandExecuted, _OnQueryCommandEnabled,
            KeyGesture.CreateFromResourceStrings(InkCanvasDeselectKey, nameof(SR.InkCanvasDeselectKeyDisplayString)));

        //
        //set our clipping
        //
        ClipToBoundsProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(BooleanBoxes.TrueBox));

        //
        //enable input focus
        //
        FocusableProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(BooleanBoxes.TrueBox));

        // The default InkCanvas style
        Style defaultStyle = new(ownerType);
        // The background - Window Color
        defaultStyle.Setters.Add(new Setter(BackgroundProperty,
            new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        // Default InkCanvas to having flicks disabled by default.
        defaultStyle.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        // Default InkCanvas to having tap feedback disabled by default.
        defaultStyle.Setters.Add(new Setter(Stylus.IsTapFeedbackEnabledProperty, false));
        // Default InkCanvas to having touch feedback disabled by default.
        defaultStyle.Setters.Add(new Setter(Stylus.IsTouchFeedbackEnabledProperty, false));

        // Set MinWidth to 350d if Width is set to Auto
        Trigger trigger = new()
        {
            Property = WidthProperty,
            Value = double.NaN
        };
        Setter setter = new()
        {
            Property = MinWidthProperty,
            Value = 350d
        };
        trigger.Setters.Add(setter);
        defaultStyle.Triggers.Add(trigger);

        // Set MinHeight to 250d if Height is set to Auto
        trigger = new Trigger
        {
            Property = HeightProperty,
            Value = double.NaN
        };
        setter = new Setter
        {
            Property = MinHeightProperty,
            Value = 250d
        };
        trigger.Setters.Add(setter);
        defaultStyle.Triggers.Add(trigger);

        // Seal the default style
        defaultStyle.Seal();

        StyleProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(defaultStyle));
        DefaultStyleKeyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(typeof(InkCanvas)));

        FocusVisualStyleProperty.OverrideMetadata(ownerType,
            new FrameworkPropertyMetadata((object)null /* default value */));
    }

    public InkCanvas()
    {
        Initialize();
    }

    private void Initialize()
    {
        //
        // instance the DynamicRenderer and add it to the StylusPlugIns
        //
        InternalDynamicRenderer = new DynamicRenderer
        {
            Enabled = false
        };
        StylusPlugIns.Add(InternalDynamicRenderer);

        //
        // create and initialize an editing coordinator
        //
        EditingCoordinator = new EditingCoordinator(this);
        EditingCoordinator.UpdateActiveEditingState();


        // connect the attributes event handler after setting the stylus shape to avoid unnecessary
        //      calls into the RTI service
        DefaultDrawingAttributes.AttributeChanged += DefaultDrawingAttributes_Changed;

        //
        //
        // We must initialize this here (after adding DynamicRenderer to Sytlus).
        //
        InitializeInkObject();

        _rtiHighContrastCallback = new RTIHighContrastCallback(this);

        // Register rti high contrast callback. Then check whether we are under the high contrast already.
        HighContrastHelper.RegisterHighContrastCallback(_rtiHighContrastCallback);
        if (SystemParameters.HighContrast) _rtiHighContrastCallback.TurnHighContrastOn(SystemColors.WindowTextColor);
    }

    private void InitializeInkObject()
    {
        // Update the RealTimeInking PlugIn for the Renderer changes.
        UpdateDynamicRenderer();

        // Initialize DefaultPacketDescription
        _defaultStylusPointDescription = new StylusPointDescription();
    }


    protected override Size MeasureOverride(Size availableSize)
    {
        // No need to invoke VerifyAccess since _localAdornerDecorator.Measure should check it.
        if (_localAdornerDecorator == null) ApplyTemplate();

        _localAdornerDecorator.Measure(availableSize);

        return _localAdornerDecorator.DesiredSize;
    }

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        // No need to invoke VerifyAccess since _localAdornerDecorator.Arrange should check it.

        if (_localAdornerDecorator == null) ApplyTemplate();

        _localAdornerDecorator.Arrange(new Rect(arrangeSize));

        return arrangeSize;
    }


    protected override HitTestResult HitTestCore(PointHitTestParameters hitTestParams)
    {
        VerifyAccess();

        Rect r = new(new Point(), RenderSize);
        if (r.Contains(hitTestParams.HitPoint)) return new PointHitTestResult(this, hitTestParams.HitPoint);

        return null;
    }

    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        if (e.IsAValueChange || e.IsASubPropertyChange)
        {
            if (e.Property == RenderTransformProperty ||
                e.Property == LayoutTransformProperty)
            {
                EditingCoordinator.InvalidateTransform();

                if (e.NewValue is Transform transform && !transform.HasAnimatedProperties)
                {
                    if (transform is TransformGroup transformGroup)
                    {
                        //walk down the tree looking for animated transforms
                        Stack<Transform> transforms = new();
                        transforms.Push(transform);
                        while (transforms.Count > 0)
                        {
                            transform = transforms.Pop();
                            if (transform.HasAnimatedProperties) return;
                            transformGroup = transform as TransformGroup;
                            if (transformGroup != null)
                                for (var i = 0; i < transformGroup.Children.Count; i++)
                                    transforms.Push(transformGroup.Children[i]);
                        }
                    }

                    //
                    // only invalidate when there is not an animation on the xf,
                    // or we could wind up creating thousands of new cursors.  That's bad.
                    //
                    EditingCoordinator.InvalidateBehaviorCursor(EditingCoordinator.InkCollectionBehavior);
                    EditingCoordinator.UpdatePointEraserCursor();
                }
            }

            if (e.Property == FlowDirectionProperty)
                //flow direction only affects the inking cursor.
                EditingCoordinator.InvalidateBehaviorCursor(EditingCoordinator.InkCollectionBehavior);
        }
    }

    internal override void OnPreApplyTemplate()
    {
        // No need for calling VerifyAccess since we call the method on the base here.

        base.OnPreApplyTemplate();

        // Build our visual tree here.
        // <InkCanvas>
        //     <AdornerDecorator>
        //         <InkPresenter>
        //             <InnerCanvas />
        //             <ContainerVisual />              <!-- Ink Renderer static visual -->
        //             <HostVisual />                   <!-- Ink Dynamic Renderer -->
        //         </InkPresenter>
        //         <AdornerLayer>                       <!-- Create by AdornerDecorator automatically -->
        //             <InkCanvasSelectionAdorner />
        //             <InkCanvasFeedbackAdorner />     <!-- Dynamically hooked up when moving/sizing the selection -->
        //         </AdornerLayer>
        //     </AdornerDecorator>
        //  </InkCanvas>

        if (_localAdornerDecorator == null)
        {
            //
            _localAdornerDecorator = new AdornerDecorator();
            var inkPresenter = InkPresenter;

            // Build the visual tree top-down
            AddVisualChild(_localAdornerDecorator);
            _localAdornerDecorator.Child = inkPresenter;
            inkPresenter.Child = InnerCanvas;

            // Add the SelectionAdorner after Canvas is added.
            _localAdornerDecorator.AdornerLayer.Add(SelectionAdorner);
        }
    }

    protected override int VisualChildrenCount => _localAdornerDecorator == null ? 0 : 1;

    protected override Visual GetVisualChild(int index)
    {
        if (_localAdornerDecorator == null
            || index != 0)
            throw new ArgumentOutOfRangeException(nameof(index), index, SR.Visual_ArgumentOutOfRange);

        return _localAdornerDecorator;
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new InkCanvasAutomationPeer(this);
    }


    public static readonly DependencyProperty BackgroundProperty =
        Panel.BackgroundProperty.AddOwner(
            typeof(InkCanvas),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.AffectsRender));

    [Bindable(true)]
    [Category("Appearance")]
    public Brush Background
    {
        get => (Brush)GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    public static readonly DependencyProperty TopProperty =
        DependencyProperty.RegisterAttached("Top", typeof(double), typeof(InkCanvas),
            new FrameworkPropertyMetadata(double.NaN, OnPositioningChanged),
            Shape.IsDoubleFiniteOrNaN);

    [TypeConverter(
        $"System.Windows.LengthConverter, PresentationFramework, Version={BuildInfo.WCP_VERSION}, Culture=neutral, PublicKeyToken={BuildInfo.WCP_PUBLIC_KEY_TOKEN}, Custom=null")]
    [AttachedPropertyBrowsableForChildren]
    public static double GetTop(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(TopProperty);
    }

    public static void SetTop(UIElement element, double length)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(TopProperty, length);
    }

    public static readonly DependencyProperty BottomProperty =
        DependencyProperty.RegisterAttached("Bottom", typeof(double), typeof(InkCanvas),
            new FrameworkPropertyMetadata(double.NaN, OnPositioningChanged),
            Shape.IsDoubleFiniteOrNaN);

    [TypeConverter(
        $"System.Windows.LengthConverter, PresentationFramework, Version={BuildInfo.WCP_VERSION}, Culture=neutral, PublicKeyToken={BuildInfo.WCP_PUBLIC_KEY_TOKEN}, Custom=null")]
    [AttachedPropertyBrowsableForChildren]
    public static double GetBottom(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(BottomProperty);
    }

    public static void SetBottom(UIElement element, double length)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(BottomProperty, length);
    }

    public static readonly DependencyProperty LeftProperty =
        DependencyProperty.RegisterAttached("Left", typeof(double), typeof(InkCanvas),
            new FrameworkPropertyMetadata(double.NaN, OnPositioningChanged),
            Shape.IsDoubleFiniteOrNaN);

    [TypeConverter(
        $"System.Windows.LengthConverter, PresentationFramework, Version={BuildInfo.WCP_VERSION}, Culture=neutral, PublicKeyToken={BuildInfo.WCP_PUBLIC_KEY_TOKEN}, Custom=null")]
    [AttachedPropertyBrowsableForChildren]
    public static double GetLeft(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(LeftProperty);
    }

    public static void SetLeft(UIElement element, double length)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(LeftProperty, length);
    }

    public static readonly DependencyProperty RightProperty =
        DependencyProperty.RegisterAttached("Right", typeof(double), typeof(InkCanvas),
            new FrameworkPropertyMetadata(double.NaN, OnPositioningChanged),
            Shape.IsDoubleFiniteOrNaN);

    [TypeConverter(
        $"System.Windows.LengthConverter, PresentationFramework, Version={BuildInfo.WCP_VERSION}, Culture=neutral, PublicKeyToken={BuildInfo.WCP_PUBLIC_KEY_TOKEN}, Custom=null")]
    [AttachedPropertyBrowsableForChildren]
    public static double GetRight(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(RightProperty);
    }

    public static void SetRight(UIElement element, double length)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(RightProperty, length);
    }

    private static void OnPositioningChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is UIElement uie)
            // Make sure the UIElement is a child of InkCanvasInnerCanvas.
            if (VisualTreeHelper.GetParent(uie) is InkCanvasInnerCanvas p)
            {
                if (e.Property == LeftProperty
                    || e.Property == TopProperty)
                {
                    // Invalidate measure for Left and/or Top.
                    p.InvalidateMeasure();
                }
                else
                {
                    Debug.Assert(e.Property == RightProperty || e.Property == BottomProperty,
                        string.Format(CultureInfo.InvariantCulture, "Unknown dependency property detected - {0}.",
                            e.Property));

                    // Invalidate arrange for Right and/or Bottom.
                    p.InvalidateArrange();
                }
            }
    }

    public static readonly DependencyProperty StrokesProperty =
        InkPresenter.StrokesProperty.AddOwner(
            typeof(InkCanvas),
            new FrameworkPropertyMetadata(
                new StrokeCollectionDefaultValueFactory(),
                OnStrokesChanged));

    public StrokeCollection Strokes
    {
        get => (StrokeCollection)GetValue(StrokesProperty);
        set => SetValue(StrokesProperty, value);
    }

    private static void OnStrokesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var inkCanvas = (InkCanvas)d;
        var oldValue = (StrokeCollection)e.OldValue;
        var newValue = (StrokeCollection)e.NewValue;

        //
        // only change the prop if it's a different object.  We don't
        // want to be doing this for no reason
        //
        if (!ReferenceEquals(oldValue, newValue))
        {
            // Clear the selected strokes without raising event.
            inkCanvas.CoreChangeSelection(new StrokeCollection(), inkCanvas.InkCanvasSelection.SelectedElements, false);

            inkCanvas.InitializeInkObject();

            InkCanvasStrokesReplacedEventArgs args =
                new(newValue, oldValue); //new, previous

            //raise the StrokesChanged event through our protected virtual
            inkCanvas.OnStrokesReplaced(args);
        }
    }

    internal InkCanvasSelectionAdorner SelectionAdorner
    {
        get
        {
            // We have to create our visual at this point.
            if (_selectionAdorner == null)
            {
                // Create the selection Adorner.
                _selectionAdorner = new InkCanvasSelectionAdorner(InnerCanvas);

                // Bind the InkCanvas.ActiveEditingModeProperty
                // to SelectionAdorner.VisibilityProperty.
                Binding activeEditingModeBinding = new()
                {
                    Path = new PropertyPath(ActiveEditingModeProperty),
                    Mode = BindingMode.OneWay,
                    Source = this,
                    Converter = new ActiveEditingMode2VisibilityConverter()
                };
                _selectionAdorner.SetBinding(VisibilityProperty, activeEditingModeBinding);
            }

            return _selectionAdorner;
        }
    }

    internal InkCanvasFeedbackAdorner FeedbackAdorner
    {
        get
        {
            VerifyAccess();

            _feedbackAdorner ??= new InkCanvasFeedbackAdorner(this);

            return _feedbackAdorner;
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsGestureRecognizerAvailable =>
        //this property will verify access
        GestureRecognizer.IsRecognizerAvailable;


    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public UIElementCollection Children =>
        // No need to invoke VerifyAccess since the call is forwarded.
        InnerCanvas.Children;

    public static readonly DependencyProperty DefaultDrawingAttributesProperty =
        DependencyProperty.Register(
            "DefaultDrawingAttributes",
            typeof(DrawingAttributes),
            typeof(InkCanvas),
            new FrameworkPropertyMetadata(
                new DrawingAttributesDefaultValueFactory(),
                OnDefaultDrawingAttributesChanged),
            delegate(object value) { return value != null; });

    public DrawingAttributes DefaultDrawingAttributes
    {
        get => (DrawingAttributes)GetValue(DefaultDrawingAttributesProperty);
        set => SetValue(DefaultDrawingAttributesProperty, value);
    }

    private static void OnDefaultDrawingAttributesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var inkCanvas = (InkCanvas)d;

        var oldValue = (DrawingAttributes)e.OldValue;
        var newValue = (DrawingAttributes)e.NewValue;

        // This can throw, so call it first
        inkCanvas.UpdateDynamicRenderer(newValue);

        // We only fire Changed event when there is an instance change.
        if (!ReferenceEquals(oldValue, newValue))
        {
            //we didn't throw, change our backing value
            oldValue.AttributeChanged -= inkCanvas.DefaultDrawingAttributes_Changed;
            DrawingAttributesReplacedEventArgs args =
                new(newValue, oldValue);

            newValue.AttributeChanged += inkCanvas.DefaultDrawingAttributes_Changed;
            inkCanvas.RaiseDefaultDrawingAttributeReplaced(args);
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public StylusShape EraserShape
    {
        get
        {
            VerifyAccess();
            _eraserShape ??= new RectangleStylusShape(8f, 8f);
            return _eraserShape;
        }
        set
        {
            VerifyAccess();
            ArgumentNullException.ThrowIfNull(value);

            // Invoke getter since this property is lazily created.
            var oldShape = EraserShape;

            _eraserShape = value;


            if (oldShape.Width != _eraserShape.Width || oldShape.Height != _eraserShape.Height
                                                     || oldShape.Rotation != _eraserShape.Rotation ||
                                                     oldShape.GetType() != _eraserShape.GetType())
                EditingCoordinator.UpdatePointEraserCursor();
        }
    }


    internal static readonly DependencyPropertyKey ActiveEditingModePropertyKey =
        DependencyProperty.RegisterReadOnly(
            "ActiveEditingMode",
            typeof(InkCanvasEditingMode),
            typeof(InkCanvas),
            new FrameworkPropertyMetadata(InkCanvasEditingMode.Ink));

    public static readonly DependencyProperty ActiveEditingModeProperty =
        ActiveEditingModePropertyKey.DependencyProperty;

    public InkCanvasEditingMode ActiveEditingMode => (InkCanvasEditingMode)GetValue(ActiveEditingModeProperty);

    public static readonly DependencyProperty EditingModeProperty =
        DependencyProperty.Register(
            "EditingMode",
            typeof(InkCanvasEditingMode),
            typeof(InkCanvas),
            new FrameworkPropertyMetadata(
                InkCanvasEditingMode.Ink,
                OnEditingModeChanged),
            ValidateEditingMode);


    public InkCanvasEditingMode EditingMode
    {
        get => (InkCanvasEditingMode)GetValue(EditingModeProperty);
        set => SetValue(EditingModeProperty, value);
    }


    private static void OnEditingModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((InkCanvas)d).RaiseEditingModeChanged(
            new RoutedEventArgs(EditingModeChangedEvent, d));
    }

    public static readonly DependencyProperty EditingModeInvertedProperty =
        DependencyProperty.Register(
            "EditingModeInverted",
            typeof(InkCanvasEditingMode),
            typeof(InkCanvas),
            new FrameworkPropertyMetadata(
                InkCanvasEditingMode.EraseByStroke,
                OnEditingModeInvertedChanged),
            ValidateEditingMode);

    public InkCanvasEditingMode EditingModeInverted
    {
        get => (InkCanvasEditingMode)GetValue(EditingModeInvertedProperty);
        set => SetValue(EditingModeInvertedProperty, value);
    }

    private static void OnEditingModeInvertedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((InkCanvas)d).RaiseEditingModeInvertedChanged(
            new RoutedEventArgs(EditingModeInvertedChangedEvent, d));
    }

    private static bool ValidateEditingMode(object value)
    {
        return EditingModeHelper.IsDefined((InkCanvasEditingMode)value);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool UseCustomCursor
    {
        get
        {
            VerifyAccess();
            return _useCustomCursor;
        }
        set
        {
            VerifyAccess();

            if (_useCustomCursor != value)
            {
                _useCustomCursor = value;
                UpdateCursor();
            }
        }
    }

    public bool MoveEnabled
    {
        get
        {
            VerifyAccess();
            return EditingCoordinator.MoveEnabled;
        }
        set
        {
            VerifyAccess();
            var oldValue = EditingCoordinator.MoveEnabled;

            if (oldValue != value) EditingCoordinator.MoveEnabled = value;
        }
    }

    public bool ResizeEnabled
    {
        get
        {
            VerifyAccess();
            return EditingCoordinator.ResizeEnabled;
        }
        set
        {
            VerifyAccess();
            var oldValue = EditingCoordinator.ResizeEnabled;

            if (oldValue != value) EditingCoordinator.ResizeEnabled = value;
        }
    }


    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public StylusPointDescription DefaultStylusPointDescription
    {
        get
        {
            VerifyAccess();

            return _defaultStylusPointDescription;
        }
        set
        {
            VerifyAccess();

            //
            // no nulls allowed
            //
            ArgumentNullException.ThrowIfNull(value);

            _defaultStylusPointDescription = value;
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IEnumerable<InkCanvasClipboardFormat> PreferredPasteFormats
    {
        get
        {
            VerifyAccess();

            return ClipboardProcessor.PreferredFormats;
        }
        set
        {
            VerifyAccess();

            // Cannot be null
            ArgumentNullException.ThrowIfNull(value);

            ClipboardProcessor.PreferredFormats = value;
        }
    }


    public static readonly RoutedEvent StrokeCollectedEvent =
        EventManager.RegisterRoutedEvent("StrokeCollected", RoutingStrategy.Bubble,
            typeof(InkCanvasStrokeCollectedEventHandler), typeof(InkCanvas));

    [Category("Behavior")]
    public event InkCanvasStrokeCollectedEventHandler StrokeCollected
    {
        add => AddHandler(StrokeCollectedEvent, value);

        remove => RemoveHandler(StrokeCollectedEvent, value);
    }

    protected virtual void OnStrokeCollected(InkCanvasStrokeCollectedEventArgs e)
    {
        // No need to invoke VerifyAccess since this method is thread free.

        ArgumentNullException.ThrowIfNull(e);

        RaiseEvent(e);
    }

    internal void RaiseGestureOrStrokeCollected(InkCanvasStrokeCollectedEventArgs e, bool userInitiated)
    {
        Debug.Assert(e != null, "EventArg can not be null");
        var addStrokeToInkCanvas = true; // Initialize our flag.

        // The follow code raises Gesture event
        // The out-side code could throw exception in the their handlers. We use try/finally block to protect our status.
        try
        {
            //
            // perform gesture reco before raising this event
            // if we're in the right mode
            //
            //IMPORTANT: only call gesture recognition if userInitiated.  See SecurityNote.
            if (userInitiated)
                if ((ActiveEditingMode == InkCanvasEditingMode.InkAndGesture ||
                     ActiveEditingMode == InkCanvasEditingMode.GestureOnly) &&
                    GestureRecognizer.IsRecognizerAvailable)
                {
                    StrokeCollection strokes = new();
                    strokes.Add(e.Stroke);

                    //
                    // GestureRecognizer.Recognize demands unmanaged code, we assert it here
                    // as this codepath is only called in response to user input
                    //
                    var results =
                        GestureRecognizer.CriticalRecognize(strokes);

                    if (results.Count > 0)
                    {
                        InkCanvasGestureEventArgs args =
                            new(strokes, results);

                        if (results[0].ApplicationGesture == ApplicationGesture.NoGesture)
                            //
                            // we set Cancel=true if we didn't detect a gesture
                            //
                            args.Cancel = true;
                        else
                            args.Cancel = false;

                        OnGesture(args);

                        //
                        // now that we've raised the Gesture event and the developer
                        // has had a chance to change args.Cancel, see what their intent is.
                        //
                        if (!args.Cancel)
                        {
                            //bail out and don't add
                            //the stroke to InkCanvas.Strokes
                            addStrokeToInkCanvas = false; // Reset the flag.
                            return;
                        }
                    }
                }

            // Reset the flag.
            addStrokeToInkCanvas = false;

            //
            // only raise StrokeCollected if we're in InkCanvasEditingMode.Ink or InkCanvasEditingMode.InkAndGesture
            //
            if (ActiveEditingMode is InkCanvasEditingMode.Ink or
                InkCanvasEditingMode.InkAndGesture)
            {
                //add the stroke to the StrokeCollection and raise this event
                Strokes.Add(e.Stroke);
                OnStrokeCollected(e);
            }
        }
        finally
        {
            // If the gesture events are failed, we should still add Stroke to the InkCanvas so that the data won't be lost.
            if (addStrokeToInkCanvas) Strokes.Add(e.Stroke);
        }
    }

    public static readonly RoutedEvent GestureEvent =
        EventManager.RegisterRoutedEvent("Gesture", RoutingStrategy.Bubble, typeof(InkCanvasGestureEventHandler),
            typeof(InkCanvas));

    [Category("Behavior")]
    public event InkCanvasGestureEventHandler Gesture
    {
        add => AddHandler(GestureEvent, value);

        remove => RemoveHandler(GestureEvent, value);
    }

    protected virtual void OnGesture(InkCanvasGestureEventArgs e)
    {
        // No need to invoke VerifyAccess since this method is thread free.

        ArgumentNullException.ThrowIfNull(e);

        RaiseEvent(e);
    }

    public event InkCanvasStrokesReplacedEventHandler StrokesReplaced;

    protected virtual void OnStrokesReplaced(InkCanvasStrokesReplacedEventArgs e)
    {
        // No need to invoke VerifyAccess since this method is thread free.

        ArgumentNullException.ThrowIfNull(e);
        if (null != StrokesReplaced) StrokesReplaced(this, e);
    }

    public event DrawingAttributesReplacedEventHandler DefaultDrawingAttributesReplaced;

    protected virtual void OnDefaultDrawingAttributesReplaced(DrawingAttributesReplacedEventArgs e)
    {
        // No need to invoke VerifyAccess since this method is thread free.

        ArgumentNullException.ThrowIfNull(e);
        if (null != DefaultDrawingAttributesReplaced) DefaultDrawingAttributesReplaced(this, e);
    }

    private void RaiseDefaultDrawingAttributeReplaced(DrawingAttributesReplacedEventArgs e)
    {
        OnDefaultDrawingAttributesReplaced(e);

        // Invalidate the inking cursor
        EditingCoordinator.InvalidateBehaviorCursor(EditingCoordinator.InkCollectionBehavior);
    }

    public static readonly RoutedEvent ActiveEditingModeChangedEvent =
        EventManager.RegisterRoutedEvent("ActiveEditingModeChanged", RoutingStrategy.Bubble, typeof(RoutedEventHandler),
            typeof(InkCanvas));

    [Category("Behavior")]
    public event RoutedEventHandler ActiveEditingModeChanged
    {
        add => AddHandler(ActiveEditingModeChangedEvent, value);
        remove => RemoveHandler(ActiveEditingModeChangedEvent, value);
    }

    protected virtual void OnActiveEditingModeChanged(RoutedEventArgs e)
    {
        // No need to invoke VerifyAccess since this method is thread free.

        ArgumentNullException.ThrowIfNull(e);

        RaiseEvent(e);
    }

    internal void RaiseActiveEditingModeChanged(RoutedEventArgs e)
    {
        Debug.Assert(e != null, "EventArg can not be null");

        var mode = ActiveEditingMode;
        if (mode != EditingCoordinator.ActiveEditingMode)
        {
            //change our DP, then raise the event via our protected override
            SetValue(ActiveEditingModePropertyKey, EditingCoordinator.ActiveEditingMode);

            OnActiveEditingModeChanged(e);
        }
    }


    public static readonly RoutedEvent EditingModeChangedEvent =
        EventManager.RegisterRoutedEvent("EditingModeChanged", RoutingStrategy.Bubble, typeof(RoutedEventHandler),
            typeof(InkCanvas));

    [Category("Behavior")]
    public event RoutedEventHandler EditingModeChanged
    {
        add => AddHandler(EditingModeChangedEvent, value);

        remove => RemoveHandler(EditingModeChangedEvent, value);
    }

    protected virtual void OnEditingModeChanged(RoutedEventArgs e)
    {
        // No need to invoke VerifyAccess since this method is thread free.

        ArgumentNullException.ThrowIfNull(e);

        RaiseEvent(e);
    }

    private void RaiseEditingModeChanged(RoutedEventArgs e)
    {
        Debug.Assert(e != null, "EventArg can not be null");

        EditingCoordinator.UpdateEditingState(false /* EditingMode */);

        OnEditingModeChanged(e);
    }

    //note: there is no need for an internal RaiseEditingModeInvertedChanging
    //since this isn't a dynamic property and therefore can not be set
    //outside of this class

    public static readonly RoutedEvent EditingModeInvertedChangedEvent =
        EventManager.RegisterRoutedEvent("EditingModeInvertedChanged", RoutingStrategy.Bubble,
            typeof(RoutedEventHandler), typeof(InkCanvas));

    [Category("Behavior")]
    public event RoutedEventHandler EditingModeInvertedChanged
    {
        add => AddHandler(EditingModeInvertedChangedEvent, value);

        remove => RemoveHandler(EditingModeInvertedChangedEvent, value);
    }

    protected virtual void OnEditingModeInvertedChanged(RoutedEventArgs e)
    {
        // No need to invoke VerifyAccess since this method is thread free.

        ArgumentNullException.ThrowIfNull(e);

        RaiseEvent(e);
    }

    private void RaiseEditingModeInvertedChanged(RoutedEventArgs e)
    {
        Debug.Assert(e != null, "EventArg can not be null");

        EditingCoordinator.UpdateEditingState(true /* EditingModeInverted */);

        OnEditingModeInvertedChanged(e);
    }

    public event InkCanvasSelectionEditingEventHandler SelectionMoving;

    protected virtual void OnSelectionMoving(InkCanvasSelectionEditingEventArgs e)
    {
        // No need to invoke VerifyAccess since this method is thread free.

        ArgumentNullException.ThrowIfNull(e);
        if (null != SelectionMoving) SelectionMoving(this, e);
    }

    internal void RaiseSelectionMoving(InkCanvasSelectionEditingEventArgs e)
    {
        Debug.Assert(e != null, "EventArg can not be null");
        OnSelectionMoving(e);
    }

    public event EventHandler SelectionMoved;

    protected virtual void OnSelectionMoved(EventArgs e)
    {
        // No need to invoke VerifyAccess since this method is thread free.

        ArgumentNullException.ThrowIfNull(e);
        if (null != SelectionMoved) SelectionMoved(this, e);
    }

    internal void RaiseSelectionMoved(EventArgs e)
    {
        Debug.Assert(e != null, "EventArg can not be null");

        OnSelectionMoved(e);
        // Update the cursor of SelectionEditor behavior.
        EditingCoordinator.SelectionEditor.OnInkCanvasSelectionChanged();
    }

    public event InkCanvasStrokeErasingEventHandler StrokeErasing;

    protected virtual void OnStrokeErasing(InkCanvasStrokeErasingEventArgs e)
    {
        // No need to invoke VerifyAccess since this method is thread free.

        ArgumentNullException.ThrowIfNull(e);
        if (null != StrokeErasing) StrokeErasing(this, e);
    }

    internal void RaiseStrokeErasing(InkCanvasStrokeErasingEventArgs e)
    {
        Debug.Assert(e != null, "EventArg can not be null");
        OnStrokeErasing(e);
    }

    public static readonly RoutedEvent StrokeErasedEvent =
        EventManager.RegisterRoutedEvent("StrokeErased", RoutingStrategy.Bubble, typeof(RoutedEventHandler),
            typeof(InkCanvas));

    [Category("Behavior")]
    public event RoutedEventHandler StrokeErased
    {
        add => AddHandler(StrokeErasedEvent, value);

        remove => RemoveHandler(StrokeErasedEvent, value);
    }

    protected virtual void OnStrokeErased(RoutedEventArgs e)
    {
        // No need to invoke VerifyAccess since this method is thread free.

        ArgumentNullException.ThrowIfNull(e);
        RaiseEvent(e);
    }

    internal void RaiseInkErased()
    {
        OnStrokeErased(
            new RoutedEventArgs(StrokeErasedEvent, this));
    }

    public event InkCanvasSelectionEditingEventHandler SelectionResizing;

    protected virtual void OnSelectionResizing(InkCanvasSelectionEditingEventArgs e)
    {
        // No need to invoke VerifyAccess since this method is thread free.

        ArgumentNullException.ThrowIfNull(e);
        if (null != SelectionResizing) SelectionResizing(this, e);
    }

    internal void RaiseSelectionResizing(InkCanvasSelectionEditingEventArgs e)
    {
        Debug.Assert(e != null, "EventArg can not be null");
        OnSelectionResizing(e);
    }

    public event EventHandler SelectionResized;

    protected virtual void OnSelectionResized(EventArgs e)
    {
        // No need to invoke VerifyAccess since this method is thread free.

        ArgumentNullException.ThrowIfNull(e);
        if (null != SelectionResized) SelectionResized(this, e);
    }

    internal void RaiseSelectionResized(EventArgs e)
    {
        Debug.Assert(e != null, "EventArg can not be null");

        OnSelectionResized(e);
        // Update the cursor of SelectionEditor behavior.
        EditingCoordinator.SelectionEditor.OnInkCanvasSelectionChanged();
    }

    public event InkCanvasSelectionChangingEventHandler SelectionChanging;

    protected virtual void OnSelectionChanging(InkCanvasSelectionChangingEventArgs e)
    {
        // No need to invoke VerifyAccess since this method is thread free.

        ArgumentNullException.ThrowIfNull(e);
        if (null != SelectionChanging) SelectionChanging(this, e);
    }

    private void RaiseSelectionChanging(InkCanvasSelectionChangingEventArgs e)
    {
        Debug.Assert(e != null, "EventArg can not be null");
        OnSelectionChanging(e);
    }

    public event EventHandler SelectionChanged;

    protected virtual void OnSelectionChanged(EventArgs e)
    {
        // No need to invoke VerifyAccess since this method is thread free.

        ArgumentNullException.ThrowIfNull(e);
        if (null != SelectionChanged) SelectionChanged(this, e);
    }

    internal void RaiseSelectionChanged(EventArgs e)
    {
        Debug.Assert(e != null, "EventArg can not be null");

        OnSelectionChanged(e);
        // Update the cursor of SelectionEditor behavior.
        EditingCoordinator.SelectionEditor.OnInkCanvasSelectionChanged();
    }

    internal void RaiseOnVisualChildrenChanged(DependencyObject visualAdded, DependencyObject visualRemoved)
    {
        OnVisualChildrenChanged(visualAdded, visualRemoved);
    }


    public ReadOnlyCollection<ApplicationGesture> GetEnabledGestures()
    {
        // No need to invoke VerifyAccess since it's checked in GestureRecognizer.GetEnabledGestures.

        //gestureRecognizer throws appropriately if there is no gesture recognizer available
        return new ReadOnlyCollection<ApplicationGesture>(GestureRecognizer.GetEnabledGestures());
    }

    public void SetEnabledGestures(IEnumerable<ApplicationGesture> applicationGestures)
    {
        // No need to invoke VerifyAccess since it's checked in GestureRecognizer.GetEnabledGestures.

        //gestureRecognizer throws appropriately if there is no gesture recognizer available
        GestureRecognizer.SetEnabledGestures(applicationGestures);
    }

    public Rect GetSelectionBounds()
    {
        VerifyAccess();

        return InkCanvasSelection.SelectionBounds;
    }

    public ReadOnlyCollection<UIElement> GetSelectedElements()
    {
        VerifyAccess();
        return InkCanvasSelection.SelectedElements;
    }

    public StrokeCollection GetSelectedStrokes()
    {
        VerifyAccess();

        StrokeCollection sc = new();
        sc.Add(InkCanvasSelection.SelectedStrokes);
        return sc;
    }

    public void Select(StrokeCollection selectedStrokes)
    {
        // No need to invoke VerifyAccess since this call is forwarded.
        Select(selectedStrokes, null);
    }

    public void Select(IEnumerable<UIElement> selectedElements)
    {
        // No need to invoke VerifyAccess since this call is forwarded.
        Select(null, selectedElements);
    }

    public void Select(StrokeCollection selectedStrokes, IEnumerable<UIElement> selectedElements)
    {
        VerifyAccess();

        //
        // Try to switch to Select mode first. If we fail to change the mode, then just simply no-op.
        if (EnsureActiveEditingMode(InkCanvasEditingMode.Select))
        {
            //
            // validate
            //
            var validElements = ValidateSelectedElements(selectedElements);
            var validStrokes = ValidateSelectedStrokes(selectedStrokes);

            //
            // this will raise the 'SelectionChanging' event ONLY if the selection
            // is actually different
            //
            ChangeInkCanvasSelection(validStrokes, validElements);
        }
    }

    public InkCanvasSelectionHitResult HitTestSelection(Point point)
    {
        VerifyAccess();

        // Ensure the visual tree.
        if (_localAdornerDecorator == null) ApplyTemplate();

        return InkCanvasSelection.HitTestSelection(point);
    }

    public void CopySelection()
    {
        VerifyAccess();
        PrivateCopySelection();
    }

    public void CutSelection()
    {
        VerifyAccess();

        // Copy first
        var copiedDataFormats = PrivateCopySelection();

        // Don't even bother if we don't have a selection.
        if (copiedDataFormats != InkCanvasClipboardDataFormats.None)
            // Then delete the current selection. Note the XAML format won't be avaliable under Partial
            // Trust. So, the selected element shouldn't be copied or removed.
            DeleteCurrentSelection(
                /* We want to delete the selected Strokes if there is ISF and/or XAML data being copied */
                (copiedDataFormats &
                 (InkCanvasClipboardDataFormats.ISF | InkCanvasClipboardDataFormats.XAML)) != 0,
                /* We only want to delete the selected elements if there is XAML data being copied */
                (copiedDataFormats & InkCanvasClipboardDataFormats.XAML) != 0);
    }

    public void Paste()
    {
        // No need to call VerifyAccess since this call is forwarded.

        // We always paste the data to the default location which is (0,0).
        Paste(new Point(c_pasteDefaultLocation, c_pasteDefaultLocation));
    }

    public void Paste(Point point)
    {
        VerifyAccess();

        if (double.IsNaN(point.X) ||
            double.IsNaN(point.Y) ||
            double.IsInfinity(point.X) ||
            double.IsInfinity(point.Y))
            throw new ArgumentException(SR.InvalidPoint, nameof(point));


        //
        // only do this if the user is not editing (input active)
        // or we will violate a dispatcher lock
        //
        if (!EditingCoordinator.UserIsEditing)
        {
            IDataObject dataObj = null;
            try
            {
                dataObj = Clipboard.GetDataObject();
            }
            catch (ExternalException)
            {
                //harden against ExternalException
                return;
            }

            if (dataObj != null) PasteFromDataObject(dataObj, point);
        }
    }

    public bool CanPaste()
    {
        VerifyAccess();

        var ret = false;
        //
        // can't paste if the user is editing (input active)
        // or we will violate a dispatcher lock
        //
        if (EditingCoordinator.UserIsEditing) return false;

        ret = PrivateCanPaste();

        return ret;
    }


    void IAddChild.AddChild(object value)
    {
        //             VerifyAccess();

        ArgumentNullException.ThrowIfNull(value);

        ((IAddChild)InnerCanvas).AddChild(value);
    }

    void IAddChild.AddText(string textData)
    {
        //             VerifyAccess();

        ((IAddChild)InnerCanvas).AddText(textData);
    }


    protected internal override IEnumerator LogicalChildren =>
        //        VerifyAccess( );
        // Return the private logical children of the InnerCanvas
        InnerCanvas.PrivateLogicalChildren;

    protected DynamicRenderer DynamicRenderer
    {
        get
        {
            VerifyAccess();
            return InternalDynamicRenderer;
        }
        set
        {
            VerifyAccess();
            if (!ReferenceEquals(value, InternalDynamicRenderer))
            {
                var previousIndex = -1;
                //remove the existing plugin
                if (InternalDynamicRenderer != null)
                {
                    //remove the plugin from the collection
                    previousIndex = StylusPlugIns.IndexOf(InternalDynamicRenderer);
                    if (-1 != previousIndex) StylusPlugIns.RemoveAt(previousIndex);

                    //remove the plugin's visual from the InkPresenter
                    if (InkPresenter.ContainsAttachedVisual(InternalDynamicRenderer.RootVisual))
                        InkPresenter.DetachVisuals(InternalDynamicRenderer.RootVisual);
                }

                InternalDynamicRenderer = value;

                if (InternalDynamicRenderer != null) //null is acceptable
                {
                    //remove the plugin from the collection
                    if (!StylusPlugIns.Contains(InternalDynamicRenderer))
                    {
                        if (-1 != previousIndex)
                            //insert the new DR in the same location as the old one
                            StylusPlugIns.Insert(previousIndex, InternalDynamicRenderer);
                        else
                            StylusPlugIns.Add(InternalDynamicRenderer);
                    }

                    //refer to the same DrawingAttributes as the InkCanvas
                    InternalDynamicRenderer.DrawingAttributes = DefaultDrawingAttributes;

                    //attach the DynamicRenderer if it is not already
                    if (!InkPresenter.ContainsAttachedVisual(InternalDynamicRenderer.RootVisual) &&
                        InternalDynamicRenderer.Enabled &&
                        InternalDynamicRenderer.RootVisual != null)
                        InkPresenter.AttachVisuals(InternalDynamicRenderer.RootVisual, DefaultDrawingAttributes);
                }
            }
        }
    }

    protected InkPresenter InkPresenter
    {
        get
        {
            VerifyAccess();
            if (_inkPresenter == null)
            {
                _inkPresenter = new InkPresenter();

                // Bind the InkPresenter.Strokes to InkCanvas.Strokes
                Binding strokes = new()
                {
                    Path = new PropertyPath(StrokesProperty),
                    Mode = BindingMode.OneWay,
                    Source = this
                };
                _inkPresenter.SetBinding(InkPresenter.StrokesProperty, strokes);
            }

            return _inkPresenter;
        }
    }


    internal static readonly RoutedCommand DeselectCommand = new("Deselect", typeof(InkCanvas));

    private bool UserInitiatedCanPaste()
    {
        return PrivateCanPaste();
    }

    private bool PrivateCanPaste()
    {
        var canPaste = false;
        IDataObject dataObj = null;
        try
        {
            dataObj = Clipboard.GetDataObject();
        }
        catch (ExternalException)
        {
            //harden against ExternalException
            return false;
        }

        if (dataObj != null) canPaste = ClipboardProcessor.CheckDataFormats(dataObj);

        return canPaste;
    }

    internal void PasteFromDataObject(IDataObject dataObj, Point point)
    {
        // Reset the current selection
        ClearSelection(false);

        // Assume that there is nothing to be selected.
        StrokeCollection newStrokes = new();
        List<UIElement> newElements = new();

        // Paste the data from the data object.
        if (!ClipboardProcessor.PasteData(dataObj, ref newStrokes, ref newElements))
            // Paste was failed.
            return;

        if (newStrokes.Count == 0 && newElements.Count == 0)
            // Nothing has been received from the clipboard.
            return;

        // We add elements here. Then we have to wait for the layout update.
        var children = Children;
        foreach (var element in newElements) children.Add(element);

        if (newStrokes != null) Strokes.Add(newStrokes);

        try
        {
            // We should fire SelectionChanged event if the current editing mode is Select.
            CoreChangeSelection(newStrokes, newElements.ToArray(), EditingMode == InkCanvasEditingMode.Select);
        }
        finally
        {
            // Now move the selection to the desired location.
            var bounds = GetSelectionBounds();
            InkCanvasSelection.CommitChanges(Rect.Offset(bounds, -bounds.Left + point.X, -bounds.Top + point.Y), false);

            if (EditingMode != InkCanvasEditingMode.Select)
                // Clear the selection without the event if the editing mode is not Select.
                ClearSelection(false);
        }
    }

    private InkCanvasClipboardDataFormats CopyToDataObject()
    {
        DataObject dataObj;
        dataObj = new DataObject();
        var copiedDataFormats = InkCanvasClipboardDataFormats.None;

        // Try to copy the data from the InkCanvas to the clipboard.
        copiedDataFormats = ClipboardProcessor.CopySelectedData(dataObj);

        if (copiedDataFormats != InkCanvasClipboardDataFormats.None)
            // Put our data object into the clipboard.
            Clipboard.SetDataObject(dataObj, true);

        return copiedDataFormats;
    }

    internal EditingCoordinator EditingCoordinator { get; private set; }

    internal DynamicRenderer InternalDynamicRenderer { get; private set; }

    internal InkCanvasInnerCanvas InnerCanvas
    {
        get
        {
            // We have to create our visual at this point.
            if (_innerCanvas == null)
            {
                // Create our InnerCanvas to change the logical parent of Canvas' children.
                _innerCanvas = new InkCanvasInnerCanvas(this);

                // Bind the inner Canvas' Background to InkCanvas' Background
                Binding background = new()
                {
                    Path = new PropertyPath(BackgroundProperty),
                    Mode = BindingMode.OneWay,
                    Source = this
                };
                _innerCanvas.SetBinding(Panel.BackgroundProperty, background);
            }

            return _innerCanvas;
        }
    }

    internal InkCanvasSelection InkCanvasSelection
    {
        get
        {
            _selection ??= new InkCanvasSelection(this);

            return _selection;
        }
    }


    internal void BeginDynamicSelection(Visual visual)
    {
        EditingCoordinator.DebugCheckActiveBehavior(EditingCoordinator.LassoSelectionBehavior);

        _dynamicallySelectedStrokes = new StrokeCollection();

        InkPresenter.AttachVisuals(visual, new DrawingAttributes());
    }

    internal void UpdateDynamicSelection(StrokeCollection strokesToDynamicallySelect,
        StrokeCollection strokesToDynamicallyUnselect)
    {
        EditingCoordinator.DebugCheckActiveBehavior(EditingCoordinator.LassoSelectionBehavior);

        //
        // update our internal stroke collections used by dynamic selection
        //
        if (strokesToDynamicallySelect != null)
            foreach (var s in strokesToDynamicallySelect)
            {
                _dynamicallySelectedStrokes.Add(s);
                s.IsSelected = true;
            }

        if (strokesToDynamicallyUnselect != null)
            foreach (var s in strokesToDynamicallyUnselect)
            {
                Debug.Assert(_dynamicallySelectedStrokes.Contains(s));
                _dynamicallySelectedStrokes.Remove(s);
                s.IsSelected = false;
            }
    }

    internal StrokeCollection EndDynamicSelection(Visual visual)
    {
        EditingCoordinator.DebugCheckActiveBehavior(EditingCoordinator.LassoSelectionBehavior);

        InkPresenter.DetachVisuals(visual);

        var selectedStrokes = _dynamicallySelectedStrokes;
        _dynamicallySelectedStrokes = null;

        return selectedStrokes;
    }

    internal bool ClearSelectionRaiseSelectionChanging()
    {
        if (!InkCanvasSelection.HasSelection) return true;

        //
        // attempt to clear selection
        //
        ChangeInkCanvasSelection(new StrokeCollection(), []);

        return !InkCanvasSelection.HasSelection;
    }

    internal void ClearSelection(bool raiseSelectionChangedEvent)
    {
        if (InkCanvasSelection.HasSelection)
            // Reset the current selection
            CoreChangeSelection(new StrokeCollection(), Array.Empty<UIElement>(), raiseSelectionChangedEvent);
    }


    internal void ChangeInkCanvasSelection(StrokeCollection strokes, UIElement[] elements)
    {
        //validate in debug only for this internal static
        Debug.Assert(strokes != null
                     && elements != null,
            "Invalid arguments in ChangeInkCanvasSelection");

        InkCanvasSelection.SelectionIsDifferentThanCurrent(strokes, out var strokesAreDifferent, elements,
            out var elementsAreDifferent);
        if (strokesAreDifferent || elementsAreDifferent)
        {
            InkCanvasSelectionChangingEventArgs args = new(strokes, elements);

            var validStrokes = strokes;
            var validElements = elements;

            RaiseSelectionChanging(args);

            //now that the event has been raised and all of the delegates
            //have had their way with it, process the result
            if (!args.Cancel)
            {
                //
                // rock and roll, time to validate our arguments
                // note: these event args are visible outside the apis,
                // so we need to validate them again
                //

                // PERF-2006/05/02-WAYNEZEN,
                // Check our internal flag. If the SelectedStrokes has been changed, we shouldn't do any extra work here.
                if (args.StrokesChanged)
                {
                    validStrokes = ValidateSelectedStrokes(args.GetSelectedStrokes());
                    var countOldSelectedStrokes = strokes.Count;
                    for (var i = 0; i < countOldSelectedStrokes; i++)
                        // PERF-2006/05/02-WAYNEZEN,
                        // We only have to reset IsSelected for the elements no longer exists in the new collection.
                        if (!validStrokes.Contains(strokes[i]))
                            //
                            // Make sure we reset the IsSelected property which could have been
                            // set to true in the dynamic selection.
                            strokes[i].IsSelected = false;
                }


                // PERF-2006/05/02-WAYNEZEN,
                // Check our internal flag. If the SelectedElements has been changed, we shouldn't do any extra work here.
                if (args.ElementsChanged) validElements = ValidateSelectedElements(args.GetSelectedElements());

                CoreChangeSelection(validStrokes, validElements, true);
            }
            else
            {
                var currentSelectedStrokes = InkCanvasSelection.SelectedStrokes;
                var countOldSelectedStrokes = strokes.Count;
                for (var i = 0; i < countOldSelectedStrokes; i++)
                    // Make sure we reset the IsSelected property which could have been
                    // set to true in the dynamic selection but not being selected previously.
                    if (!currentSelectedStrokes.Contains(strokes[i]))
                        strokes[i].IsSelected = false;
            }
        }
    }


    private void CoreChangeSelection(StrokeCollection validStrokes, IList<UIElement> validElements,
        bool raiseSelectionChanged)
    {
        InkCanvasSelection.Select(validStrokes, validElements, raiseSelectionChanged);
    }

#if DEBUG_LASSO_FEEDBACK
    internal ContainerVisual RendererRootContainer
    {
        get {return _inkContainerVisual;}
    }
#endif


    internal static StrokeCollection GetValidStrokes(StrokeCollection subset, StrokeCollection superset)
    {
        StrokeCollection validStrokes = new();

        var subsetCount = subset.Count;

        // special case an empty subset as a guaranteed subset
        if (subsetCount == 0) return validStrokes;

        for (var i = 0; i < subsetCount; i++)
        {
            var stroke = subset[i];
            if (superset.Contains(stroke)) validStrokes.Add(stroke);
        }

        return validStrokes;
    }

    private static void _RegisterClipboardHandlers()
    {
        var ownerType = typeof(InkCanvas);

        CommandHelpers.RegisterCommandHandler(ownerType, ApplicationCommands.Cut,
            _OnCommandExecuted, _OnQueryCommandEnabled,
            KeyGesture.CreateFromResourceStrings(KeyShiftDelete, nameof(SR.KeyShiftDeleteDisplayString)));
        CommandHelpers.RegisterCommandHandler(ownerType, ApplicationCommands.Copy,
            _OnCommandExecuted, _OnQueryCommandEnabled,
            KeyGesture.CreateFromResourceStrings(KeyCtrlInsert, nameof(SR.KeyCtrlInsertDisplayString)));

        // Use temp variables to reduce code under elevation
        ExecutedRoutedEventHandler pasteExecuteEventHandler = _OnCommandExecuted;
        CanExecuteRoutedEventHandler pasteQueryEnabledEventHandler = _OnQueryCommandEnabled;
        InputGesture pasteInputGesture =
            KeyGesture.CreateFromResourceStrings(KeyShiftInsert, SR.KeyShiftInsertDisplayString);

        CommandHelpers.RegisterCommandHandler(ownerType, ApplicationCommands.Paste,
            pasteExecuteEventHandler, pasteQueryEnabledEventHandler, pasteInputGesture);
    }

    private StrokeCollection ValidateSelectedStrokes(StrokeCollection strokes)
    {
        //
        //  null is a valid input
        //
        if (strokes == null) return new StrokeCollection();

        return GetValidStrokes(strokes, Strokes);
    }

    private UIElement[] ValidateSelectedElements(IEnumerable<UIElement> selectedElements)
    {
        if (selectedElements == null) return [];

        List<UIElement> elements = new();
        foreach (var element in selectedElements)
            //
            // Don't add the duplicated element.
            if (!elements.Contains(element))
                //
                // check the common case first, e
                //
                if (InkCanvasIsAncestorOf(element))
                    elements.Add(element);

        return [.. elements];
    }

    private bool InkCanvasIsAncestorOf(UIElement element)
    {
        if (this != element && IsAncestorOf(element)) return true;
        return false;
    }

    private void DefaultDrawingAttributes_Changed(object sender, PropertyDataChangedEventArgs args)
    {
        // note that sender should be the same as _defaultDrawingAttributes
        // If a developer writes code to change the DefaultDrawingAttributes inside of the event
        //      handler before the InkCanvas receives the notification (multi-cast delegate scenario) -
        //      The DefaultDrawingAttributes should still be updated, and in that case we would
        //      update the RTI DAC twice. Typically, however, this will just refresh the
        //      attributes in the RTI thread.
        Debug.Assert(ReferenceEquals(sender, DefaultDrawingAttributes));

        InvalidateSubProperty(DefaultDrawingAttributesProperty);

        // Be sure to update the RealTimeInking PlugIn with the drawing attribute changes.
        UpdateDynamicRenderer();

        // Invalidate the inking cursor
        EditingCoordinator.InvalidateBehaviorCursor(EditingCoordinator.InkCollectionBehavior);
    }

    internal void UpdateDynamicRenderer()
    {
        UpdateDynamicRenderer(DefaultDrawingAttributes);
    }

    private void UpdateDynamicRenderer(DrawingAttributes newDrawingAttributes)
    {
        ApplyTemplate();

        if (DynamicRenderer != null)
        {
            DynamicRenderer.DrawingAttributes = newDrawingAttributes;

            if (!InkPresenter.AttachedVisualIsPositionedCorrectly(DynamicRenderer.RootVisual, newDrawingAttributes))
            {
                if (InkPresenter.ContainsAttachedVisual(DynamicRenderer.RootVisual))
                    InkPresenter.DetachVisuals(DynamicRenderer.RootVisual);

                // Only hook up if we are enabled.  As we change editing modes this routine will be called
                // to clean up things.
                if (DynamicRenderer.Enabled && DynamicRenderer.RootVisual != null)
                    InkPresenter.AttachVisuals(DynamicRenderer.RootVisual, newDrawingAttributes);
            }
        }
    }

    private bool EnsureActiveEditingMode(InkCanvasEditingMode newEditingMode)
    {
        var ret = true;

        if (ActiveEditingMode != newEditingMode)
        {
            if (EditingCoordinator.IsStylusInverted)
                EditingModeInverted = newEditingMode;
            else
                EditingMode = newEditingMode;

            // Verify whether user has cancelled the change in EditingModeChanging event.
            ret = ActiveEditingMode == newEditingMode;
        }

        return ret;
    }

    // The ClipboardProcessor instance which deals with the operations relevant to the clipboard.
    private ClipboardProcessor ClipboardProcessor
    {
        get
        {
            _clipboardProcessor ??= new ClipboardProcessor(this);

            return _clipboardProcessor;
        }
    }

    //lazy instance the gesture recognizer
    private GestureRecognizer GestureRecognizer
    {
        get
        {
            _gestureRecognizer ??= new GestureRecognizer();
            return _gestureRecognizer;
        }
    }

    private void DeleteCurrentSelection(bool removeSelectedStrokes, bool removeSelectedElements)
    {
        Debug.Assert(removeSelectedStrokes || removeSelectedElements,
            "At least either Strokes or Elements should be removed!");

        // Now delete the current selection.
        var strokes = GetSelectedStrokes();
        IList<UIElement> elements = GetSelectedElements();

        // Clear the selection first.
        CoreChangeSelection(
            removeSelectedStrokes ? new StrokeCollection() : strokes,
            removeSelectedElements ? new List<UIElement>() : elements,
            true);

        // Remove the ink.
        if (removeSelectedStrokes && strokes != null && strokes.Count != 0) Strokes.Remove(strokes);

        // Remove the elements.
        if (removeSelectedElements)
        {
            var children = Children;
            foreach (var element in elements) children.Remove(element);
        }
    }

    private static void _OnCommandExecuted(object sender, ExecutedRoutedEventArgs args)
    {
        var command = args.Command;
        var inkCanvas = sender as InkCanvas;

        Debug.Assert(inkCanvas != null);

        if (inkCanvas.IsEnabled && !inkCanvas.EditingCoordinator.UserIsEditing)
        {
            if (command == ApplicationCommands.Delete)
            {
                inkCanvas.DeleteCurrentSelection(true, true);
            }
            else if (command == ApplicationCommands.Cut)
            {
                inkCanvas.CutSelection();
            }
            else if (command == ApplicationCommands.Copy)
            {
                inkCanvas.CopySelection();
            }
            else if (command == ApplicationCommands.SelectAll)
            {
                if (inkCanvas.ActiveEditingMode == InkCanvasEditingMode.Select)
                {
                    IEnumerable<UIElement> children = null;
                    var uiElementCollection = inkCanvas.Children;
                    if (uiElementCollection.Count > 0)
                    {
                        //UIElementCollection doesn't implement IEnumerable<UIElement>
                        //for some reason
                        var uiElementArray = new UIElement[uiElementCollection.Count];
                        for (var i = 0; i < uiElementCollection.Count; i++) uiElementArray[i] = uiElementCollection[i];
                        children = uiElementArray;
                    }

                    inkCanvas.Select(inkCanvas.Strokes, children);
                }
            }
            else if (command == ApplicationCommands.Paste)
            {
                try
                {
                    inkCanvas.Paste();
                }
                // Eat it and do nothing if one of the following exceptions is caught.
                catch (COMException)
                {
                    // The window may be destroyed which could cause the opening failed..
                }
                catch (XamlParseException)
                {
                    // The Xaml parser fails
                }
                catch (ArgumentException)
                {
                    // The ISF decoder fails
                }
            }
            else if (command == DeselectCommand)
            {
                inkCanvas.ClearSelectionRaiseSelectionChanging();
            }
        }
    }

    private static void _OnQueryCommandEnabled(object sender, CanExecuteRoutedEventArgs args)
    {
        var command = (RoutedCommand)args.Command;
        var inkCanvas = sender as InkCanvas;

        Debug.Assert(inkCanvas != null);

        if (inkCanvas.IsEnabled
            //
            // If user is editing, we should disable all commands.
            && !inkCanvas.EditingCoordinator.UserIsEditing)
        {
            if (command == ApplicationCommands.Delete
                || command == ApplicationCommands.Cut
                || command == ApplicationCommands.Copy
                || command == DeselectCommand)
                args.CanExecute = inkCanvas.InkCanvasSelection.HasSelection;
            else if (command == ApplicationCommands.Paste)
                try
                {
                    args.CanExecute = args.UserInitiated
                        ? inkCanvas
                            .UserInitiatedCanPaste() /* Call UserInitiatedCanPaste when the query is initiated by user */
                        : inkCanvas.CanPaste() /* Call the public CanPaste if not */;
                }
                catch (COMException)
                {
                    // The window may be destroyed which could cause the opening failed..
                    // Eat the exception and do nothing.
                    args.CanExecute = false;
                }
            else if (command == ApplicationCommands.SelectAll)
                //anything to select?
                args.CanExecute = inkCanvas.ActiveEditingMode == InkCanvasEditingMode.Select
                                  && (inkCanvas.Strokes.Count > 0 || inkCanvas.Children.Count > 0);
        }
        else
        {
            //
            // Return false for CanExecute if InkCanvas is disabled.
            args.CanExecute = false;
        }

        //
        // Mark Handled as true so that the clipboard commands stops routing to InkCanvas' ancestors.
        if (command == ApplicationCommands.Cut || command == ApplicationCommands.Copy
                                               || command == ApplicationCommands.Paste)
            args.Handled = true;
    }

    private InkCanvasClipboardDataFormats PrivateCopySelection()
    {
        var copiedDataFormats = InkCanvasClipboardDataFormats.None;

        // Don't even bother if we don't have a selection or UserIsEditing has been set.
        if (InkCanvasSelection.HasSelection && !EditingCoordinator.UserIsEditing)
            copiedDataFormats = CopyToDataObject();

        return copiedDataFormats;
    }


    private static void _OnDeviceDown<TEventArgs>(object sender, TEventArgs e)
        where TEventArgs : InputEventArgs
    {
        ((InkCanvas)sender).EditingCoordinator.OnInkCanvasDeviceDown(sender, e);
    }

    private static void _OnDeviceUp<TEventArgs>(object sender, TEventArgs e)
        where TEventArgs : InputEventArgs
    {
        ((InkCanvas)sender).EditingCoordinator.OnInkCanvasDeviceUp(sender, e);
    }

    private static void _OnQueryCursor(object sender, QueryCursorEventArgs e)
    {
        var inkCanvas = (InkCanvas)sender;

        if (inkCanvas.UseCustomCursor)
            // If UseCustomCursor is set, we bail out. Let the base class (FrameworkElement) to do the rest.
            return;

        // We should behave like our base - honor ForceCursor property.
        if (!e.Handled || inkCanvas.ForceCursor)
        {
            var cursor = inkCanvas.EditingCoordinator.GetActiveBehaviorCursor();

            // If cursor is null, we don't handle the event and leave it as whatever the default is.
            if (cursor != null)
            {
                e.Cursor = cursor;
                e.Handled = true;
            }
        }
    }

    internal void UpdateCursor()
    {
        if (IsMouseOver) Mouse.UpdateCursor();
    }


    private class RTIHighContrastCallback : HighContrastCallback
    {
        private readonly InkCanvas _thisInkCanvas;


        internal RTIHighContrastCallback(InkCanvas inkCanvas)
        {
            _thisInkCanvas = inkCanvas;
        }

        private RTIHighContrastCallback()
        {
        }


        internal override Dispatcher Dispatcher => _thisInkCanvas.Dispatcher;


        internal override void TurnHighContrastOn(Color highContrastColor)
        {
            // The static strokes already have been taken care of by InkPresenter.
            // We only update the RTI renderer here.
            var highContrastDa = _thisInkCanvas.DefaultDrawingAttributes.Clone();
            highContrastDa.Color = highContrastColor;
            _thisInkCanvas.UpdateDynamicRenderer(highContrastDa);
        }

        internal override void TurnHighContrastOff()
        {
            // The static strokes already have been taken care of by InkPresenter.
            // We only update the RTI renderer here.
            _thisInkCanvas.UpdateDynamicRenderer(_thisInkCanvas.DefaultDrawingAttributes);
        }
    }

    private class ActiveEditingMode2VisibilityConverter : IValueConverter
    {
        public object Convert(object o, Type type, object parameter, CultureInfo culture)
        {
            var activeMode = (InkCanvasEditingMode)o;

            // If the current EditingMode is the mode which menuitem is expecting, return true for IsChecked.
            if (activeMode != InkCanvasEditingMode.None) return Visibility.Visible;

            return Visibility.Collapsed;
        }

        public object ConvertBack(object o, Type type, object parameter, CultureInfo culture)
        {
            // Non-reversed convertion
            return null;
        }
    }


    private InkCanvasSelection _selection;
    private InkCanvasSelectionAdorner _selectionAdorner;
    private InkCanvasFeedbackAdorner _feedbackAdorner;

    private InkCanvasInnerCanvas _innerCanvas;

    private AdornerDecorator _localAdornerDecorator;

    private StrokeCollection _dynamicallySelectedStrokes;

    private StylusPointDescription _defaultStylusPointDescription;


    private StylusShape _eraserShape;

    private bool _useCustomCursor;


    //
    // Rendering support.
    //
    private InkPresenter _inkPresenter;

    //
    // The RealTimeInking PlugIn that handles our off UIContext rendering.
    //

    //
    // Clipboard Helper
    //
    private ClipboardProcessor _clipboardProcessor;

    //
    // Gesture support
    //
    private GestureRecognizer _gestureRecognizer;

    //
    // HighContrast support
    //
    private RTIHighContrastCallback _rtiHighContrastCallback;

    private const double c_pasteDefaultLocation = 0.0;

    private const string InkCanvasDeselectKey = "Esc";
    private const string KeyCtrlInsert = "Ctrl+Insert";
    private const string KeyShiftInsert = "Shift+Insert";
    private const string KeyShiftDelete = "Shift+Delete";
}