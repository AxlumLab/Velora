// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using System.Collections;
using MS.Internal.PresentationCore;
using System.ComponentModel;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Input.StylusPlugIns;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Composition;
using System.Windows.Media.Effects;
using System.Windows.Media.Media3D;
using MS.Internal;
using MS.Internal.Interop;
using MS.Internal.KnownBoxes;
using MS.Internal.Media;
using MS.Utility;

namespace System.Windows;

public enum Visibility : byte
{
    Visible = 0,

    Hidden,

    Collapsed
}

[UidProperty("Uid")]
public partial class UIElement : Visual, IInputElement, IAnimatable
{
    internal const int MAX_ELEMENTS_IN_ROUTE = 4096;


    public static readonly DependencyProperty AllowDropProperty =
        DependencyProperty.Register(
            "AllowDrop",
            typeof(bool),
            typeof(UIElement),
            new PropertyMetadata(BooleanBoxes.FalseBox));

    [CommonDependencyProperty] public static readonly DependencyProperty RenderTransformProperty =
        DependencyProperty.Register(
            "RenderTransform",
            typeof(Transform),
            typeof(UIElement),
            new PropertyMetadata(
                Transform.Identity,
                RenderTransform_Changed));

    public static readonly DependencyProperty RenderTransformOriginProperty =
        DependencyProperty.Register(
            "RenderTransformOrigin",
            typeof(Point),
            typeof(UIElement),
            new PropertyMetadata(
                new Point(0d, 0d),
                RenderTransformOrigin_Changed),
            IsRenderTransformOriginValid);

    public static readonly DependencyProperty OpacityProperty =
        DependencyProperty.Register(
            "Opacity",
            typeof(double),
            typeof(UIElement),
            new UIPropertyMetadata(
                1.0d,
                Opacity_Changed));

    public static readonly DependencyProperty OpacityMaskProperty
        = DependencyProperty.Register("OpacityMask", typeof(Brush), typeof(UIElement),
            new UIPropertyMetadata(OpacityMask_Changed));

    public static readonly DependencyProperty BitmapEffectProperty =
        DependencyProperty.Register(
            "BitmapEffect",
            typeof(BitmapEffect),
            typeof(UIElement),
            new UIPropertyMetadata(OnBitmapEffectChanged));


    public static readonly DependencyProperty EffectProperty =
        DependencyProperty.Register(
            "Effect",
            typeof(Effect),
            typeof(UIElement),
            new UIPropertyMetadata(OnEffectChanged));

    public static readonly DependencyProperty BitmapEffectInputProperty =
        DependencyProperty.Register(
            "BitmapEffectInput",
            typeof(BitmapEffectInput),
            typeof(UIElement),
            new UIPropertyMetadata(OnBitmapEffectInputChanged));

    public static readonly DependencyProperty CacheModeProperty =
        DependencyProperty.Register(
            "CacheMode",
            typeof(CacheMode),
            typeof(UIElement),
            new UIPropertyMetadata(OnCacheModeChanged));

    public static readonly DependencyProperty UidProperty =
        DependencyProperty.Register(
            "Uid",
            typeof(string),
            typeof(UIElement),
            new UIPropertyMetadata(string.Empty));

    [CommonDependencyProperty] public static readonly DependencyProperty VisibilityProperty =
        DependencyProperty.Register(
            "Visibility",
            typeof(Visibility),
            typeof(UIElement),
            new PropertyMetadata(
                VisibilityBoxes.VisibleBox,
                OnVisibilityChanged),
            ValidateVisibility);

    [CommonDependencyProperty] public static readonly DependencyProperty ClipToBoundsProperty =
        DependencyProperty.Register(
            "ClipToBounds",
            typeof(bool),
            typeof(UIElement),
            new PropertyMetadata(
                BooleanBoxes.FalseBox, // default value
                ClipToBounds_Changed));


    public static readonly DependencyProperty ClipProperty =
        DependencyProperty.Register(
            "Clip",
            typeof(Geometry),
            typeof(UIElement),
            new PropertyMetadata(
                null,
                Clip_Changed));

    public static readonly DependencyProperty SnapsToDevicePixelsProperty =
        DependencyProperty.Register(
            "SnapsToDevicePixels",
            typeof(bool),
            typeof(UIElement),
            new PropertyMetadata(
                BooleanBoxes.FalseBox,
                SnapsToDevicePixels_Changed));

    public static readonly RoutedEvent GotFocusEvent = FocusManager.GotFocusEvent.AddOwner(typeof(UIElement));

    public static readonly RoutedEvent LostFocusEvent = FocusManager.LostFocusEvent.AddOwner(typeof(UIElement));

    internal static readonly DependencyPropertyKey IsFocusedPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "IsFocused",
            typeof(bool),
            typeof(UIElement),
            new PropertyMetadata(
                BooleanBoxes.FalseBox, // default value
                IsFocused_Changed));

    public static readonly DependencyProperty IsFocusedProperty
        = IsFocusedPropertyKey.DependencyProperty;


    [CommonDependencyProperty] public static readonly DependencyProperty IsEnabledProperty =
        DependencyProperty.Register(
            "IsEnabled",
            typeof(bool),
            typeof(UIElement),
            new UIPropertyMetadata(
                BooleanBoxes.TrueBox, // default value
                OnIsEnabledChanged,
                CoerceIsEnabled));

    internal static readonly EventPrivateKey IsEnabledChangedKey = new(); // Used by ContentElement


    public static readonly DependencyProperty IsHitTestVisibleProperty =
        DependencyProperty.Register(
            "IsHitTestVisible",
            typeof(bool),
            typeof(UIElement),
            new UIPropertyMetadata(
                BooleanBoxes.TrueBox, // default value
                OnIsHitTestVisibleChanged,
                CoerceIsHitTestVisible));

    internal static readonly EventPrivateKey IsHitTestVisibleChangedKey = new(); // Used by ContentElement


    // The IsVisible property is a read-only reflection of the Visibility
    // property.
    private static readonly PropertyMetadata _isVisibleMetadata = new ReadOnlyPropertyMetadata(BooleanBoxes.FalseBox,
        GetIsVisible,
        OnIsVisibleChanged);

    internal static readonly DependencyPropertyKey IsVisiblePropertyKey =
        DependencyProperty.RegisterReadOnly(
            "IsVisible",
            typeof(bool),
            typeof(UIElement),
            _isVisibleMetadata);

    public static readonly DependencyProperty IsVisibleProperty = IsVisiblePropertyKey.DependencyProperty;
    internal static readonly EventPrivateKey IsVisibleChangedKey = new(); // Used by ContentElement


    [CommonDependencyProperty] public static readonly DependencyProperty FocusableProperty =
        DependencyProperty.Register(
            "Focusable",
            typeof(bool),
            typeof(UIElement),
            new UIPropertyMetadata(
                BooleanBoxes.FalseBox, // default value
                OnFocusableChanged));

    internal static readonly EventPrivateKey FocusableChangedKey = new(); // Used by ContentElement


    public static readonly DependencyProperty IsManipulationEnabledProperty =
        DependencyProperty.Register(
            "IsManipulationEnabled",
            typeof(bool),
            typeof(UIElement),
            new PropertyMetadata(BooleanBoxes.FalseBox, OnIsManipulationEnabledChanged));

    public static readonly RoutedEvent ManipulationStartingEvent =
        Manipulation.ManipulationStartingEvent.AddOwner(typeof(UIElement));

    public static readonly RoutedEvent ManipulationStartedEvent =
        Manipulation.ManipulationStartedEvent.AddOwner(typeof(UIElement));

    public static readonly RoutedEvent ManipulationDeltaEvent =
        Manipulation.ManipulationDeltaEvent.AddOwner(typeof(UIElement));

    public static readonly RoutedEvent ManipulationInertiaStartingEvent =
        Manipulation.ManipulationInertiaStartingEvent.AddOwner(typeof(UIElement));

    public static readonly RoutedEvent ManipulationBoundaryFeedbackEvent =
        Manipulation.ManipulationBoundaryFeedbackEvent.AddOwner(typeof(UIElement));

    public static readonly RoutedEvent ManipulationCompletedEvent =
        Manipulation.ManipulationCompletedEvent.AddOwner(typeof(UIElement));

    internal static List<double> DpiScaleXValues = new(3);
    internal static List<double> DpiScaleYValues = new(3);
    internal static object DpiLock = new();
    private static double _dpiScaleX = 1.0;
    private static double _dpiScaleY = 1.0;
    private static bool _setDpi = true;


    // Perf analysis showed we were not using these fields enough to warrant
    // bloating each instance with the field, so storage is created on-demand
    // in the local store.
    internal static readonly UncommonField<EventHandlersStore> EventHandlersStoreField = new();
    internal static readonly UncommonField<InputBindingCollection> InputBindingCollectionField = new();
    internal static readonly UncommonField<CommandBindingCollection> CommandBindingCollectionField = new();
    private static readonly UncommonField<object> LayoutUpdatedListItemsField = new();
    private static readonly UncommonField<EventHandler> LayoutUpdatedHandlersField = new();
    private static readonly UncommonField<StylusPlugInCollection> StylusPlugInsField = new();

    private static readonly UncommonField<AutomationPeer> AutomationPeerField = new();

    // This field serves to link this UIElement with another UIElement better suited to provide PositionInSet and SizeOfSet Automation properties.
    private static readonly UncommonField<WeakReference<UIElement>> _positionAndSizeOfSetController = new();
    private static readonly UncommonField<bool> AutomationNotSupportedByDefaultField = new();

    internal static readonly FocusWithinProperty FocusWithinProperty = new();
    internal static readonly MouseOverProperty MouseOverProperty = new();
    internal static readonly MouseCaptureWithinProperty MouseCaptureWithinProperty = new();
    internal static readonly StylusOverProperty StylusOverProperty = new();
    internal static readonly StylusCaptureWithinProperty StylusCaptureWithinProperty = new();
    internal static readonly TouchesOverProperty TouchesOverProperty = new();
    internal static readonly TouchesCapturedWithinProperty TouchesCapturedWithinProperty = new();
    internal ContextLayoutManager.LayoutQueue.Request ArrangeRequest;

    //right after creation all elements are Clean so go Invalidate at least one

    internal ContextLayoutManager.LayoutQueue.Request MeasureRequest;
    private Size _desiredSize;
    private IDrawingContent _drawingContent;


    // See PersistId property
    private int _persistId;
    private Size _size;

    internal SizeChangedInfo sizeChangedInfo;

    static UIElement()
    {
        RegisterEvents(typeof(UIElement));

        RenderOptions.EdgeModeProperty.OverrideMetadata(
            typeof(UIElement),
            new UIPropertyMetadata(EdgeMode_Changed));

        RenderOptions.BitmapScalingModeProperty.OverrideMetadata(
            typeof(UIElement),
            new UIPropertyMetadata(BitmapScalingMode_Changed));

        RenderOptions.ClearTypeHintProperty.OverrideMetadata(
            typeof(UIElement),
            new UIPropertyMetadata(ClearTypeHint_Changed));

        TextOptionsInternal.TextHintingModeProperty.OverrideMetadata(
            typeof(UIElement),
            new UIPropertyMetadata(TextHintingMode_Changed));

        EventManager.RegisterClassHandler(typeof(UIElement), ManipulationStartingEvent,
            new EventHandler<ManipulationStartingEventArgs>(OnManipulationStartingThunk));
        EventManager.RegisterClassHandler(typeof(UIElement), ManipulationStartedEvent,
            new EventHandler<ManipulationStartedEventArgs>(OnManipulationStartedThunk));
        EventManager.RegisterClassHandler(typeof(UIElement), ManipulationDeltaEvent,
            new EventHandler<ManipulationDeltaEventArgs>(OnManipulationDeltaThunk));
        EventManager.RegisterClassHandler(typeof(UIElement), ManipulationInertiaStartingEvent,
            new EventHandler<ManipulationInertiaStartingEventArgs>(OnManipulationInertiaStartingThunk));
        EventManager.RegisterClassHandler(typeof(UIElement), ManipulationBoundaryFeedbackEvent,
            new EventHandler<ManipulationBoundaryFeedbackEventArgs>(OnManipulationBoundaryFeedbackThunk));
        EventManager.RegisterClassHandler(typeof(UIElement), ManipulationCompletedEvent,
            new EventHandler<ManipulationCompletedEventArgs>(OnManipulationCompletedThunk));
    }

    public UIElement()
    {
        Initialize();
    }

    public bool AllowDrop
    {
        get => (bool)GetValue(AllowDropProperty);
        set => SetValue(AllowDropProperty, BooleanBoxes.Box(value));
    }


    protected StylusPlugInCollection StylusPlugIns
    {
        get
        {
            var stylusCollection = StylusPlugInsField.GetValue(this);
            if (stylusCollection == null)
            {
                stylusCollection = new StylusPlugInCollection(this);
                StylusPlugInsField.SetValue(this, stylusCollection);
            }

            return stylusCollection;
        }
    }

    public Size DesiredSize
    {
        get
        {
            if (Visibility == Visibility.Collapsed)
                return new Size(0, 0);
            return _desiredSize;
        }
    }

    internal Size PreviousConstraint { get; private set; }

    public bool IsMeasureValid => !MeasureDirty;

    public bool IsArrangeValid => !ArrangeDirty;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Size RenderSize
    {
        get
        {
            if (Visibility == Visibility.Collapsed)
                return new Size();
            return _size;
        }
        set
        {
            _size = value;
            InvalidateHitTestBounds();
        }
    }


    public Transform RenderTransform
    {
        get => (Transform)GetValue(RenderTransformProperty);
        set => SetValue(RenderTransformProperty, value);
    }


    public Point RenderTransformOrigin
    {
        get => (Point)GetValue(RenderTransformOriginProperty);
        set => SetValue(RenderTransformOriginProperty, value);
    }

    public bool IsMouseCaptureWithin => ReadFlag(CoreFlags.IsMouseCaptureWithinCache);

    public bool IsStylusCaptureWithin => ReadFlag(CoreFlags.IsStylusCaptureWithinCache);


    public bool IsInputMethodEnabled => (bool)GetValue(InputMethod.IsInputMethodEnabledProperty);

    [Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
    public double Opacity
    {
        get => (double)GetValue(OpacityProperty);
        set => SetValue(OpacityProperty, value);
    }

    public Brush OpacityMask
    {
        get => (Brush)GetValue(OpacityMaskProperty);
        set => SetValue(OpacityMaskProperty, value);
    }

    [Obsolete(VisualTreeUtils.BitmapEffectObsoleteMessage)]
    public BitmapEffect BitmapEffect
    {
        get => (BitmapEffect)GetValue(BitmapEffectProperty);
        set => SetValue(BitmapEffectProperty, value);
    }

    public Effect Effect
    {
        get => (Effect)GetValue(EffectProperty);
        set => SetValue(EffectProperty, value);
    }

    [Obsolete(VisualTreeUtils.BitmapEffectObsoleteMessage)]
    public BitmapEffectInput BitmapEffectInput
    {
        get => (BitmapEffectInput)GetValue(BitmapEffectInputProperty);
        set => SetValue(BitmapEffectInputProperty, value);
    }

    public CacheMode CacheMode
    {
        get => (CacheMode)GetValue(CacheModeProperty);
        set => SetValue(CacheModeProperty, value);
    }

    public string Uid
    {
        get => (string)GetValue(UidProperty);
        set => SetValue(UidProperty, value);
    }

    [Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
    public Visibility Visibility
    {
        get => VisibilityCache;
        set => SetValue(VisibilityProperty, VisibilityBoxes.Box(value));
    }

    public bool ClipToBounds
    {
        get => ClipToBoundsCache;
        set => SetValue(ClipToBoundsProperty, BooleanBoxes.Box(value));
    }

    public Geometry Clip
    {
        get => (Geometry)GetValue(ClipProperty);
        set => SetValue(ClipProperty, value);
    }

    public bool SnapsToDevicePixels
    {
        get => SnapsToDevicePixelsCache;
        set => SetValue(SnapsToDevicePixelsProperty, value);
    }

    protected internal virtual bool HasEffectiveKeyboardFocus => IsKeyboardFocused;

    public bool IsFocused => (bool)GetValue(IsFocusedProperty);

    protected virtual bool IsEnabledCore =>
        // As of 1/25/2006, the following controls override this method:
        // ButtonBase.IsEnabledCore: CanExecute
        // MenuItem.IsEnabledCore:   CanExecute
        // ScrollBar.IsEnabledCore:  _canScroll
        true;

    public bool IsHitTestVisible
    {
        get => (bool)GetValue(IsHitTestVisibleProperty);
        set => SetValue(IsHitTestVisibleProperty, BooleanBoxes.Box(value));
    }

    public bool IsVisible => ReadFlag(CoreFlags.IsVisibleCache);


    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [Obsolete(
        "PersistId is an obsolete property and may be removed in a future release.  The value of this property is not defined.")]
    public int PersistId => _persistId;

    internal Rect PreviousArrangeRect { get; private set; }

    // Cache for the Visibility property.  Storage is in Visual._nodeProperties.
    private Visibility VisibilityCache
    {
        get
        {
            if (CheckFlagsAnd(VisualFlags.VisibilityCache_Visible)) return Visibility.Visible;

            if (CheckFlagsAnd(VisualFlags.VisibilityCache_TakesSpace)) return Visibility.Hidden;

            return Visibility.Collapsed;
        }
        set
        {
            Debug.Assert(value is Visibility.Visible or Visibility.Hidden or Visibility.Collapsed);

            switch (value)
            {
                case Visibility.Visible:
                    SetFlags(true, VisualFlags.VisibilityCache_Visible);
                    SetFlags(false, VisualFlags.VisibilityCache_TakesSpace);
                    break;

                case Visibility.Hidden:
                    SetFlags(false, VisualFlags.VisibilityCache_Visible);
                    SetFlags(true, VisualFlags.VisibilityCache_TakesSpace);
                    break;

                case Visibility.Collapsed:
                    SetFlags(false, VisualFlags.VisibilityCache_Visible);
                    SetFlags(false, VisualFlags.VisibilityCache_TakesSpace);
                    break;
            }
        }
    }

    [CustomCategory(nameof(SR.Touch_Category))]
    public bool IsManipulationEnabled
    {
        get => (bool)GetValue(IsManipulationEnabledProperty);
        set => SetValue(IsManipulationEnabledProperty, value);
    }


    public bool AreAnyTouchesOver => ReadFlag(CoreFlags.TouchesOverCache);

    public bool AreAnyTouchesDirectlyOver => (bool)GetValue(AreAnyTouchesDirectlyOverProperty);

    public bool AreAnyTouchesCapturedWithin => ReadFlag(CoreFlags.TouchesCapturedWithinCache);

    public bool AreAnyTouchesCaptured => (bool)GetValue(AreAnyTouchesCapturedProperty);

    public IEnumerable<TouchDevice> TouchesCaptured => TouchDevice.GetCapturedTouches(this, false);

    public IEnumerable<TouchDevice> TouchesCapturedWithin => TouchDevice.GetCapturedTouches(this, true);

    public IEnumerable<TouchDevice> TouchesOver => TouchDevice.GetTouchesOver(this, true);

    public IEnumerable<TouchDevice> TouchesDirectlyOver => TouchDevice.GetTouchesOver(this, false);

    internal UIElement PositionAndSizeOfSetController
    {
        get
        {
            UIElement element = null;
            var wRef = _positionAndSizeOfSetController.GetValue(this);

            wRef?.TryGetTarget(out element);

            return element;
        }
        set
        {
            if (value != null)
                _positionAndSizeOfSetController.SetValue(this, new WeakReference<UIElement>(value));
            else
                _positionAndSizeOfSetController.ClearValue(this);
        }
    }

    internal bool HasAutomationPeer
    {
        get => ReadFlag(CoreFlags.HasAutomationPeer);
        set => WriteFlag(CoreFlags.HasAutomationPeer, value);
    }

    private bool RenderingInvalidated
    {
        get => ReadFlag(CoreFlags.RenderingInvalidated);
        set => WriteFlag(CoreFlags.RenderingInvalidated, value);
    }

    internal bool SnapsToDevicePixelsCache
    {
        get => ReadFlag(CoreFlags.SnapsToDevicePixelsCache);
        set => WriteFlag(CoreFlags.SnapsToDevicePixelsCache, value);
    }

    internal bool ClipToBoundsCache
    {
        get => ReadFlag(CoreFlags.ClipToBoundsCache);
        set => WriteFlag(CoreFlags.ClipToBoundsCache, value);
    }

    internal bool MeasureDirty
    {
        get => ReadFlag(CoreFlags.MeasureDirty);
        set => WriteFlag(CoreFlags.MeasureDirty, value);
    }

    internal bool ArrangeDirty
    {
        get => ReadFlag(CoreFlags.ArrangeDirty);
        set => WriteFlag(CoreFlags.ArrangeDirty, value);
    }

    internal bool MeasureInProgress
    {
        get => ReadFlag(CoreFlags.MeasureInProgress);
        set => WriteFlag(CoreFlags.MeasureInProgress, value);
    }

    internal bool ArrangeInProgress
    {
        get => ReadFlag(CoreFlags.ArrangeInProgress);
        set => WriteFlag(CoreFlags.ArrangeInProgress, value);
    }

    internal bool NeverMeasured
    {
        get => ReadFlag(CoreFlags.NeverMeasured);
        set => WriteFlag(CoreFlags.NeverMeasured, value);
    }

    internal bool NeverArranged
    {
        get => ReadFlag(CoreFlags.NeverArranged);
        set => WriteFlag(CoreFlags.NeverArranged, value);
    }

    internal bool MeasureDuringArrange
    {
        get => ReadFlag(CoreFlags.MeasureDuringArrange);
        set => WriteFlag(CoreFlags.MeasureDuringArrange, value);
    }

    internal bool AreTransformsClean
    {
        get => ReadFlag(CoreFlags.AreTransformsClean);
        set => WriteFlag(CoreFlags.AreTransformsClean, value);
    }

    public bool IsMouseDirectlyOver =>
        // We do not return the cached value of reverse-inherited seed properties.
        //
        // The cached value is only used internally to detect a "change".
        //
        // More Info:
        // The act of invalidating the seed property of a reverse-inherited property
        // on the first side of the path causes the invalidation of the
        // reverse-inherited properties on both sides.  The input system has not yet
        // invalidated the seed property on the second side, so its cached value can
        // be incorrect.
        //
        IsMouseDirectlyOver_ComputeValue();

    public bool IsMouseOver => ReadFlag(CoreFlags.IsMouseOverCache);

    public bool IsStylusOver => ReadFlag(CoreFlags.IsStylusOverCache);

    public bool IsKeyboardFocusWithin => ReadFlag(CoreFlags.IsKeyboardFocusWithinCache);


    public bool IsMouseCaptured => (bool)GetValue(IsMouseCapturedProperty);

    public bool CaptureMouse()
    {
        return Mouse.Capture(this);
    }

    public void ReleaseMouseCapture()
    {
        if (Mouse.Captured == this) Mouse.Capture(null);
    }

    public bool IsStylusDirectlyOver =>
        // We do not return the cached value of reverse-inherited seed properties.
        //
        // The cached value is only used internally to detect a "change".
        //
        // More Info:
        // The act of invalidating the seed property of a reverse-inherited property
        // on the first side of the path causes the invalidation of the
        // reverse-inherited properties on both sides.  The input system has not yet
        // invalidated the seed property on the second side, so its cached value can
        // be incorrect.
        //
        IsStylusDirectlyOver_ComputeValue();

    public bool IsStylusCaptured => (bool)GetValue(IsStylusCapturedProperty);

    public bool CaptureStylus()
    {
        return Stylus.Capture(this);
    }

    public void ReleaseStylusCapture()
    {
        Stylus.Capture(null);
    }

    public bool IsKeyboardFocused =>
        // We do not return the cached value of reverse-inherited seed properties.
        //
        // The cached value is only used internally to detect a "change".
        //
        // More Info:
        // The act of invalidating the seed property of a reverse-inherited property
        // on the first side of the path causes the invalidation of the
        // reverse-inherited properties on both sides.  The input system has not yet
        // invalidated the seed property on the second side, so its cached value can
        // be incorrect.
        //
        IsKeyboardFocused_ComputeValue();

    public bool Focus()
    {
        if (Keyboard.Focus(this) == this)
        {
            // In order to show the touch keyboard we need to prompt the WinRT InputPane API.
            // We only do this when the keyboard focus has changed as the keyboard focus dictates
            // our current input targets for the touch and physical keyboards.
            TipTsfHelper.Show(this);

            // Successfully setting the keyboard focus updated the logical focus as well
            return true;
        }

        if (Focusable && IsEnabled)
        {
            // If we cannot set keyboard focus then set the logical focus only
            // Find element's FocusScope and set its FocusedElement if not already set
            // If FocusedElement is already set we don't want to steal focus for that scope
            var focusScope = FocusManager.GetFocusScope(this);
            if (FocusManager.GetFocusedElement(focusScope) == null) FocusManager.SetFocusedElement(focusScope, this);
        }

        // Return false because current KeyboardFocus is not set on the element - only the logical focus is set
        return false;
    }


    public bool IsEnabled
    {
        get => (bool)GetValue(IsEnabledProperty);
        set => SetValue(IsEnabledProperty, BooleanBoxes.Box(value));
    }

    public bool Focusable
    {
        get => (bool)GetValue(FocusableProperty);
        set => SetValue(FocusableProperty, BooleanBoxes.Box(value));
    }

    private void Initialize()
    {
        BeginPropertyInitialization();
        NeverMeasured = true;
        NeverArranged = true;

        SnapsToDevicePixelsCache = (bool)SnapsToDevicePixelsProperty.GetDefaultValue(DependencyObjectType);
        ClipToBoundsCache = (bool)ClipToBoundsProperty.GetDefaultValue(DependencyObjectType);
        VisibilityCache = (Visibility)VisibilityProperty.GetDefaultValue(DependencyObjectType);

        SetFlags(true, VisualFlags.IsUIElement);

        // Note: IsVisibleCache is false by default.

        if (EventTrace.IsEnabled(EventTrace.Keyword.KeywordGeneral, EventTrace.Level.Verbose))
            PerfService.GetPerfElementID(this);
    }

    // This is needed to prevent dirty elements from drawing and crashing while doing so.
    private bool IsRenderable()
    {
        //elements that were created but never invalidated/measured are clean
        //from layout perspective, but we still don't want to render them
        //because they don't have state build up enough for that.
        if (NeverMeasured || NeverArranged)
            return false;

        //if element is collapsed, no rendering is needed
        //it is not only perf optimization, but also protection from
        //UIElement to break itself since RenderSize is reported as (0,0)
        //when UIElement is Collapsed
        if (ReadFlag(CoreFlags.IsCollapsed))
            return false;

        return IsMeasureValid && IsArrangeValid;
    }

    internal void InvalidateMeasureInternal()
    {
        MeasureDirty = true;
    }

    internal void InvalidateArrangeInternal()
    {
        ArrangeDirty = true;
    }


    public void InvalidateMeasure()
    {
        if (!MeasureDirty
            && !MeasureInProgress)
        {
            Debug.Assert(MeasureRequest == null, "can't be clean and still have MeasureRequest");

            //                 VerifyAccess();

            if (!NeverMeasured) //only measured once elements are allowed in *update* queue
            {
                var contextLayoutManager = ContextLayoutManager.From(Dispatcher);
                if (EventTrace.IsEnabled(EventTrace.Keyword.KeywordLayout, EventTrace.Level.Verbose))
                    // Knowing when the layout queue goes from clean to dirty is interesting.
                    if (contextLayoutManager.MeasureQueue.IsEmpty)
                        EventTrace.EventProvider.TraceEvent(EventTrace.Event.WClientLayoutInvalidated,
                            EventTrace.Keyword.KeywordLayout, EventTrace.Level.Verbose,
                            PerfService.GetPerfElementID(this));

                contextLayoutManager.MeasureQueue.Add(this);
            }

            MeasureDirty = true;
        }
    }

    public void InvalidateArrange()
    {
        if (!ArrangeDirty
            && !ArrangeInProgress)
        {
            Debug.Assert(ArrangeRequest == null, "can't be clean and still have MeasureRequest");

            //                 VerifyAccess();

            if (!NeverArranged)
            {
                var contextLayoutManager = ContextLayoutManager.From(Dispatcher);
                contextLayoutManager.ArrangeQueue.Add(this);
            }


            ArrangeDirty = true;
        }
    }

    public void InvalidateVisual()
    {
        InvalidateArrange();
        RenderingInvalidated = true;
    }


    protected virtual void OnChildDesiredSizeChanged(UIElement child)
    {
        if (IsMeasureValid) InvalidateMeasure();
    }

    public event EventHandler LayoutUpdated
    {
        add
        {
            var item = getLayoutUpdatedHandler(value);

            if (item == null)
            {
                //set a weak ref in LM
                item = ContextLayoutManager.From(Dispatcher).LayoutEvents.Add(value);
                addLayoutUpdatedHandler(value, item);
            }
        }
        remove
        {
            var item = getLayoutUpdatedHandler(value);

            if (item != null)
            {
                removeLayoutUpdatedHandler(value);
                //remove a weak ref from LM
                ContextLayoutManager.From(Dispatcher).LayoutEvents.Remove(item);
            }
        }
    }


    private void addLayoutUpdatedHandler(EventHandler handler, LayoutEventList.ListItem item)
    {
        var cachedLayoutUpdatedItems = LayoutUpdatedListItemsField.GetValue(this);

        if (cachedLayoutUpdatedItems == null)
        {
            LayoutUpdatedListItemsField.SetValue(this, item);
            LayoutUpdatedHandlersField.SetValue(this, handler);
        }
        else
        {
            var cachedLayoutUpdatedHandler = LayoutUpdatedHandlersField.GetValue(this);
            if (cachedLayoutUpdatedHandler != null)
            {
                //second unique handler is coming in.
                //allocate a datastructure
                Hashtable list = new(2);

                //add previously cached handler
                list.Add(cachedLayoutUpdatedHandler, cachedLayoutUpdatedItems);

                //add new handler
                list.Add(handler, item);

                LayoutUpdatedHandlersField.ClearValue(this);
                LayoutUpdatedListItemsField.SetValue(this, list);
            }
            else //already have a list
            {
                var list = (Hashtable)cachedLayoutUpdatedItems;
                list.Add(handler, item);
            }
        }
    }

    private LayoutEventList.ListItem getLayoutUpdatedHandler(EventHandler d)
    {
        var cachedLayoutUpdatedItems = LayoutUpdatedListItemsField.GetValue(this);

        if (cachedLayoutUpdatedItems == null) return null;

        var cachedLayoutUpdatedHandler = LayoutUpdatedHandlersField.GetValue(this);
        if (cachedLayoutUpdatedHandler != null)
        {
            if (cachedLayoutUpdatedHandler == d) return (LayoutEventList.ListItem)cachedLayoutUpdatedItems;
        }
        else //already have a list
        {
            var list = (Hashtable)cachedLayoutUpdatedItems;
            var item = (LayoutEventList.ListItem)list[d];
            return item;
        }

        return null;
    }

    private void removeLayoutUpdatedHandler(EventHandler d)
    {
        var cachedLayoutUpdatedItems = LayoutUpdatedListItemsField.GetValue(this);
        var cachedLayoutUpdatedHandler = LayoutUpdatedHandlersField.GetValue(this);

        if (cachedLayoutUpdatedHandler != null) //single handler
        {
            if (cachedLayoutUpdatedHandler == d)
            {
                LayoutUpdatedListItemsField.ClearValue(this);
                LayoutUpdatedHandlersField.ClearValue(this);
            }
        }
        else //there is an ArrayList allocated
        {
            var list = (Hashtable)cachedLayoutUpdatedItems;
            list.Remove(d);
        }
    }

    internal static void PropagateSuspendLayout(Visual v)
    {
        if (v.CheckFlagsAnd(VisualFlags.IsLayoutIslandRoot)) return;

        //the subtree is already suspended - happens when already suspended tree is further disassembled
        //no need to walk down in this case
        if (v.CheckFlagsAnd(VisualFlags.IsLayoutSuspended)) return;

        //  Assert that a UIElement has not being
        //  removed from the visual tree while updating layout.
        if (Invariant.Strict
            && v.CheckFlagsAnd(VisualFlags.IsUIElement))
        {
            var e = (UIElement)v;
            Invariant.Assert(!e.MeasureInProgress && !e.ArrangeInProgress);
        }

        v.SetFlags(true, VisualFlags.IsLayoutSuspended);
        v.TreeLevel = 0;

        var count = v.InternalVisualChildrenCount;

        for (var i = 0; i < count; i++)
        {
            var cv = v.InternalGetVisualChild(i);
            if (cv != null) PropagateSuspendLayout(cv);
        }
    }

    internal static void PropagateResumeLayout(Visual parent, Visual v)
    {
        if (v.CheckFlagsAnd(VisualFlags.IsLayoutIslandRoot)) return;

        //the subtree is already active - happens when new elements are added to the active tree
        //elements are created layout-active so they don't need to be specifically unsuspended
        //no need to walk down in this case
        //if(!v.CheckFlagsAnd(VisualFlags.IsLayoutSuspended)) return;

        //that can be true only on top of recursion, if suspended v is being connected to suspended parent.
        var parentIsSuspended = parent == null ? false : parent.CheckFlagsAnd(VisualFlags.IsLayoutSuspended);
        var parentTreeLevel = parent == null ? 0 : parent.TreeLevel;

        if (parentIsSuspended) return;

        v.SetFlags(false, VisualFlags.IsLayoutSuspended);
        v.TreeLevel = parentTreeLevel + 1;

        if (v.CheckFlagsAnd(VisualFlags.IsUIElement))
        {
            //  re-insert UIElement into the update queues
            var e = (UIElement)v;

            Invariant.Assert(!e.MeasureInProgress && !e.ArrangeInProgress);

            var requireMeasureUpdate = e.MeasureDirty && !e.NeverMeasured && e.MeasureRequest == null;
            var requireArrangeUpdate = e.ArrangeDirty && !e.NeverArranged && e.ArrangeRequest == null;
            var contextLayoutManager = requireMeasureUpdate || requireArrangeUpdate
                ? ContextLayoutManager.From(e.Dispatcher)
                : null;

            if (requireMeasureUpdate) contextLayoutManager.MeasureQueue.Add(e);

            if (requireArrangeUpdate) contextLayoutManager.ArrangeQueue.Add(e);
        }

        var count = v.InternalVisualChildrenCount;

        for (var i = 0; i < count; i++)
        {
            var cv = v.InternalGetVisualChild(i);
            if (cv != null) PropagateResumeLayout(v, cv);
        }
    }

    public void Measure(Size availableSize)
    {
        var etwTracingEnabled = false;
        long perfElementID = 0;
        var contextLayoutManager = ContextLayoutManager.From(Dispatcher);
        if (contextLayoutManager.AutomationEvents.Count != 0)
            UIElementHelper.InvalidateAutomationAncestors(this);

        if (EventTrace.IsEnabled(EventTrace.Keyword.KeywordLayout, EventTrace.Level.Verbose))
        {
            perfElementID = PerfService.GetPerfElementID(this);

            etwTracingEnabled = true;
            EventTrace.EventProvider.TraceEvent(EventTrace.Event.WClientMeasureElementBegin,
                EventTrace.Keyword.KeywordLayout, EventTrace.Level.Verbose, perfElementID, availableSize.Width,
                availableSize.Height);
        }

        try
        {
            //             VerifyAccess();

            // Disable reentrancy during the measure pass.  This is because much work is done
            // during measure - such as inflating templates, formatting PTS stuff, creating
            // fonts, etc.  Generally speaking, we cannot survive reentrancy in these code
            // paths.
            using (Dispatcher.DisableProcessing())
            {
                //enforce that Measure can not receive NaN size .
                if (double.IsNaN(availableSize.Width) || double.IsNaN(availableSize.Height))
                    throw new InvalidOperationException(SR.UIElement_Layout_NaNMeasure);

                var neverMeasured = NeverMeasured;

                if (neverMeasured)
                {
                    switchVisibilityIfNeeded(Visibility);
                    //to make sure effects are set correctly - otherwise it's not used
                    //simply because it is never pulled by anybody
                    pushVisualEffects();
                }

                var isCloseToPreviousMeasure = DoubleUtil.AreClose(availableSize, PreviousConstraint);


                //if Collapsed, we should not Measure, keep dirty bit but remove request
                if (Visibility == Visibility.Collapsed
                    || this.CheckFlagsAnd(VisualFlags.IsLayoutSuspended))
                {
                    //reset measure request.
                    if (MeasureRequest != null)
                        ContextLayoutManager.From(Dispatcher).MeasureQueue.Remove(this);

                    //  remember though that parent tried to measure at this size
                    //  in case when later this element is called to measure incrementally
                    //  it has up-to-date information stored in _previousAvailableSize
                    if (!isCloseToPreviousMeasure)
                    {
                        //this will ensure that element will be actually re-measured at the new available size
                        //later when it becomes visible.
                        InvalidateMeasureInternal();

                        PreviousConstraint = availableSize;
                    }

                    return;
                }


                //your basic bypass. No reason to calc the same thing.
                if (IsMeasureValid //element is clean
                    && !neverMeasured //previously measured
                    && isCloseToPreviousMeasure) //and contraint matches
                    return;

                NeverMeasured = false;
                var prevSize = _desiredSize;

                //we always want to be arranged, ensure arrange request
                //doing it before OnMeasure prevents unneeded requests from children in the queue
                InvalidateArrange();
                //_measureInProgress prevents OnChildDesiredSizeChange to cause the elements be put
                //into the queue.

                MeasureInProgress = true;

                Size desiredSize = new(0, 0);

                ContextLayoutManager layoutManager = ContextLayoutManager.From(Dispatcher);

                var gotException = true;

                try
                {
                    layoutManager.EnterMeasure();
                    desiredSize = MeasureCore(availableSize);

                    gotException = false;
                }
                finally
                {
                    // reset measure in progress
                    MeasureInProgress = false;

                    PreviousConstraint = availableSize;

                    layoutManager.ExitMeasure();

                    if (gotException)
                        // we don't want to reset last exception element on layoutManager if it's been already set.
                        if (layoutManager.GetLastExceptionElement() == null)
                            layoutManager.SetLastExceptionElement(this);
                }

                //enforce that MeasureCore can not return PositiveInfinity size even if given Infinte availabel size.
                //Note: NegativeInfinity can not be returned by definition of Size structure.
                if (double.IsPositiveInfinity(desiredSize.Width) || double.IsPositiveInfinity(desiredSize.Height))
                    throw new InvalidOperationException(SR.Format(SR.UIElement_Layout_PositiveInfinityReturned,
                        GetType().FullName));

                //enforce that MeasureCore can not return NaN size .
                if (double.IsNaN(desiredSize.Width) || double.IsNaN(desiredSize.Height))
                    throw new InvalidOperationException(SR.Format(SR.UIElement_Layout_NaNReturned, GetType().FullName));

                //reset measure dirtiness

                MeasureDirty = false;
                //reset measure request.
                if (MeasureRequest != null)
                    ContextLayoutManager.From(Dispatcher).MeasureQueue.Remove(this);

                //cache desired size
                _desiredSize = desiredSize;

                //notify parent if our desired size changed (watefall effect)
                if (!MeasureDuringArrange
                    && !DoubleUtil.AreClose(prevSize, desiredSize))
                {
                    GetUIParentOrICH(out var p, out var ich); //only one will be returned
                    if (p != null &&
                        !p.MeasureInProgress) //this is what differs this code from signalDesiredSizeChange()
                        p.OnChildDesiredSizeChanged(this);
                    else
                        ich?.OnChildDesiredSizeChanged(this);
                }
            }
        }
        finally
        {
            if (etwTracingEnabled)
                EventTrace.EventProvider.TraceEvent(EventTrace.Event.WClientMeasureElementEnd,
                    EventTrace.Keyword.KeywordLayout, EventTrace.Level.Verbose, perfElementID, _desiredSize.Width,
                    _desiredSize.Height);
        }
    }

    //only one will be returned, whichever found first
    internal void GetUIParentOrICH(out UIElement uiParent, out IContentHost ich)
    {
        ich = null;
        uiParent = null;

        for (var v = VisualTreeHelper.GetParent(this) as Visual; v != null; v = VisualTreeHelper.GetParent(v) as Visual)
        {
            ich = v as IContentHost;
            if (ich != null) break;

            if (v.CheckFlagsAnd(VisualFlags.IsUIElement))
            {
                uiParent = (UIElement)v;
                break;
            }
        }
    }

    //walks visual tree up to find UIElement parent within Element Layout Island, so stops the walk if the island's root is found
    internal UIElement GetUIParentWithinLayoutIsland()
    {
        UIElement uiParent = null;

        for (var v = VisualTreeHelper.GetParent(this) as Visual; v != null; v = VisualTreeHelper.GetParent(v) as Visual)
        {
            if (v.CheckFlagsAnd(VisualFlags.IsLayoutIslandRoot)) break;

            if (v.CheckFlagsAnd(VisualFlags.IsUIElement))
            {
                uiParent = (UIElement)v;
                break;
            }
        }

        return uiParent;
    }


    public void Arrange(Rect finalRect)
    {
        var etwTracingEnabled = false;
        long perfElementID = 0;

        var contextLayoutManager = ContextLayoutManager.From(Dispatcher);
        if (contextLayoutManager.AutomationEvents.Count != 0)
            UIElementHelper.InvalidateAutomationAncestors(this);

        if (EventTrace.IsEnabled(EventTrace.Keyword.KeywordLayout, EventTrace.Level.Verbose))
        {
            perfElementID = PerfService.GetPerfElementID(this);

            etwTracingEnabled = true;
            EventTrace.EventProvider.TraceEvent(EventTrace.Event.WClientArrangeElementBegin,
                EventTrace.Keyword.KeywordLayout, EventTrace.Level.Verbose, perfElementID, finalRect.Top,
                finalRect.Left, finalRect.Width, finalRect.Height);
        }

        try
        {
            //             VerifyAccess();

            // Disable reentrancy during the arrange pass.  This is because much work is done
            // during arrange - such as formatting PTS stuff, creating
            // fonts, etc.  Generally speaking, we cannot survive reentrancy in these code
            // paths.
            using (Dispatcher.DisableProcessing())
            {
                //enforce that Arrange can not come with Infinity size or NaN
                if (double.IsPositiveInfinity(finalRect.Width)
                    || double.IsPositiveInfinity(finalRect.Height)
                    || double.IsNaN(finalRect.Width)
                    || double.IsNaN(finalRect.Height)
                   )
                {
                    DependencyObject parent = GetUIParent() as UIElement;
                    throw new InvalidOperationException(
                        SR.Format(
                            SR.UIElement_Layout_InfinityArrange,
                            parent == null ? "" : parent.GetType().FullName,
                            GetType().FullName));
                }


                //if Collapsed, we should not Arrange, keep dirty bit but remove request
                if (Visibility == Visibility.Collapsed
                    || this.CheckFlagsAnd(VisualFlags.IsLayoutSuspended))
                {
                    //reset arrange request.
                    if (ArrangeRequest != null)
                        ContextLayoutManager.From(Dispatcher).ArrangeQueue.Remove(this);

                    //  remember though that parent tried to arrange at this rect
                    //  in case when later this element is called to arrange incrementally
                    //  it has up-to-date information stored in _finalRect
                    PreviousArrangeRect = finalRect;

                    return;
                }

                //in case parent did not call Measure on a child, we call it now.
                //parent can skip calling Measure on a child if it does not care about child's size
                //passing finalSize practically means "set size" because that's what Measure(sz)/Arrange(same_sz) means
                //Note that in case of IsLayoutSuspended (temporarily out of the tree) the MeasureDirty can be true
                //while it does not indicate that we should re-measure - we just came of Measure that did nothing
                //because of suspension
                if (MeasureDirty
                    || NeverMeasured)
                    try
                    {
                        MeasureDuringArrange = true;
                        //If never measured - that means "set size", arrange-only scenario
                        //Otherwise - the parent previosuly measured the element at constriant
                        //and the fact that we are arranging the measure-dirty element now means
                        //we are not in the UpdateLayout loop but rather in manual sequence of Measure/Arrange
                        //(like in HwndSource when new RootVisual is attached) so there are no loops and there could be
                        //measure-dirty elements left after previosu single Measure pass) - so need to use cached constraint
                        if (NeverMeasured)
                            Measure(finalRect.Size);
                        else
                            Measure(PreviousConstraint);
                    }
                    finally
                    {
                        MeasureDuringArrange = false;
                    }

                //bypass - if clean and rect is the same, no need to re-arrange
                if (!IsArrangeValid
                    || NeverArranged
                    || !DoubleUtil.AreClose(finalRect, PreviousArrangeRect))
                {
                    var firstArrange = NeverArranged;
                    NeverArranged = false;
                    ArrangeInProgress = true;

                    ContextLayoutManager layoutManager = ContextLayoutManager.From(Dispatcher);

                    var oldSize = RenderSize;
                    var sizeChanged = false;
                    var gotException = true;

                    // If using layout rounding, round final size before calling ArrangeCore.
                    if (CheckFlagsAnd(VisualFlags.UseLayoutRounding))
                    {
                        var dpi = GetDpi();
                        finalRect = RoundLayoutRect(finalRect, dpi.DpiScaleX, dpi.DpiScaleY);
                    }

                    try
                    {
                        layoutManager.EnterArrange();

                        //This has to update RenderSize
                        ArrangeCore(finalRect);

                        //to make sure Clip is tranferred to Visual
                        ensureClip(finalRect.Size);

                        //  see if we need to call OnRenderSizeChanged on this element
                        sizeChanged = markForSizeChangedIfNeeded(oldSize, RenderSize);

                        gotException = false;
                    }
                    finally
                    {
                        ArrangeInProgress = false;
                        layoutManager.ExitArrange();

                        if (gotException)
                            // we don't want to reset last exception element on layoutManager if it's been already set.
                            if (layoutManager.GetLastExceptionElement() == null)
                                layoutManager.SetLastExceptionElement(this);
                    }

                    PreviousArrangeRect = finalRect;

                    ArrangeDirty = false;

                    //reset request.
                    if (ArrangeRequest != null)
                        ContextLayoutManager.From(Dispatcher).ArrangeQueue.Remove(this);

                    if ((sizeChanged || RenderingInvalidated || firstArrange) && IsRenderable())
                    {
                        var dc = RenderOpen();
                        try
                        {
                            var etwGeneralEnabled = EventTrace.IsEnabled(
                                EventTrace.Keyword.KeywordGraphics | EventTrace.Keyword.KeywordPerf,
                                EventTrace.Level.Verbose);
                            if (etwGeneralEnabled)
                                EventTrace.EventProvider.TraceEvent(EventTrace.Event.WClientOnRenderBegin,
                                    EventTrace.Keyword.KeywordGraphics | EventTrace.Keyword.KeywordPerf,
                                    EventTrace.Level.Verbose, perfElementID);

                            try
                            {
                                OnRender(dc);
                            }
                            finally
                            {
                                if (etwGeneralEnabled)
                                    EventTrace.EventProvider.TraceEvent(EventTrace.Event.WClientOnRenderEnd,
                                        EventTrace.Keyword.KeywordGraphics | EventTrace.Keyword.KeywordPerf,
                                        EventTrace.Level.Verbose, perfElementID);
                            }
                        }
                        finally
                        {
                            dc.Close();
                            RenderingInvalidated = false;
                        }

                        updatePixelSnappingGuidelines();
                    }

                    if (firstArrange) EndPropertyInitialization();
                }
            }
        }
        finally
        {
            if (etwTracingEnabled)
                EventTrace.EventProvider.TraceEvent(EventTrace.Event.WClientArrangeElementEnd,
                    EventTrace.Keyword.KeywordLayout, EventTrace.Level.Verbose, perfElementID, finalRect.Top,
                    finalRect.Left, finalRect.Width, finalRect.Height);
        }
    }

    protected virtual void OnRender(DrawingContext drawingContext)
    {
    }

#if WPF_XPLAT
    internal void VeloraWalkContent(DrawingContextWalker walker)
    {
        _drawingContent?.WalkContent(walker);
    }
#endif

    private void updatePixelSnappingGuidelines()
    {
        if (!SnapsToDevicePixels || _drawingContent == null)
        {
            VisualXSnappingGuidelines = VisualYSnappingGuidelines = null;
        }
        else
        {
            var xLines = VisualXSnappingGuidelines;

            if (xLines == null)
            {
                xLines = new DoubleCollection();
                xLines.Add(0d);
                xLines.Add(RenderSize.Width);
                VisualXSnappingGuidelines = xLines;
            }
            else
            {
                // xLines[0] = 0d;  - this already should be so
                // check to avoid potential dirtiness in renderer
                var lastGuideline = xLines.Count - 1;
                if (!DoubleUtil.AreClose(xLines[lastGuideline], RenderSize.Width))
                    xLines[lastGuideline] = RenderSize.Width;
            }

            var yLines = VisualYSnappingGuidelines;
            if (yLines == null)
            {
                yLines = new DoubleCollection();
                yLines.Add(0d);
                yLines.Add(RenderSize.Height);
                VisualYSnappingGuidelines = yLines;
            }
            else
            {
                // yLines[0] = 0d;  - this already should be so
                // check to avoid potential dirtiness in renderer
                var lastGuideline = yLines.Count - 1;
                if (!DoubleUtil.AreClose(yLines[lastGuideline], RenderSize.Height))
                    yLines[lastGuideline] = RenderSize.Height;
            }
        }
    }

    private bool markForSizeChangedIfNeeded(Size oldSize, Size newSize)
    {
        //already marked for SizeChanged, simply update the newSize
        var widthChanged = !DoubleUtil.AreClose(oldSize.Width, newSize.Width);
        var heightChanged = !DoubleUtil.AreClose(oldSize.Height, newSize.Height);

        var info = sizeChangedInfo;

        if (info != null)
        {
            info.Update(widthChanged, heightChanged);
            return true;
        }

        if (widthChanged || heightChanged)
        {
            info = new SizeChangedInfo(this, oldSize, widthChanged, heightChanged);
            sizeChangedInfo = info;
            ContextLayoutManager.From(Dispatcher).AddToSizeChangedChain(info);

            //
            // This notifies Visual layer that hittest boundary potentially changed
            //

            PropagateFlags(
                this,
                VisualFlags.IsSubtreeDirtyForPrecompute,
                VisualProxyFlags.IsSubtreeDirtyForRender);

            return true;
        }

        //this result is used to determine if we need to call OnRender after Arrange
        //OnRender is called for 2 reasons - someone called InvalidateVisual - then OnRender is called
        //on next Arrange, or the size changed.
        return false;
    }

    internal static Size RoundLayoutSize(Size size, double dpiScaleX, double dpiScaleY)
    {
        return new Size(RoundLayoutValue(size.Width, dpiScaleX), RoundLayoutValue(size.Height, dpiScaleY));
    }

    internal static double RoundLayoutValue(double value, double dpiScale)
    {
        double newValue;

        // If DPI == 1, don't use DPI-aware rounding.
        if (!DoubleUtil.AreClose(dpiScale, 1.0))
        {
            newValue = Math.Round(value * dpiScale) / dpiScale;
            // If rounding produces a value unacceptable to layout (NaN, Infinity or MaxValue), use the original value.
            if (double.IsNaN(newValue) ||
                double.IsInfinity(newValue) ||
                DoubleUtil.AreClose(newValue, double.MaxValue))
                newValue = value;
        }
        else
        {
            newValue = Math.Round(value);
        }

        return newValue;
    }

    internal static Rect RoundLayoutRect(Rect rect, double dpiScaleX, double dpiScaleY)
    {
        return new Rect(RoundLayoutValue(rect.X, dpiScaleX),
            RoundLayoutValue(rect.Y, dpiScaleY),
            RoundLayoutValue(rect.Width, dpiScaleX),
            RoundLayoutValue(rect.Height, dpiScaleY)
        );
    }

    internal static DpiScale EnsureDpiScale()
    {
#if WPF_XPLAT
        if (_setDpi)
        {
            _setDpi = false;
            _dpiScaleX = 1.0;
            _dpiScaleY = 1.0;
        }

        return new DpiScale(_dpiScaleX, _dpiScaleY);
#else
        if (_setDpi)
        {
            _setDpi = false;
            int dpiX, dpiY;
            HandleRef desktopWnd = new HandleRef(null, IntPtr.Zero);

            // Win32Exception will get the Win32 error code so we don't have to
            IntPtr dc = UnsafeNativeMethods.GetDC(desktopWnd);

            // Detecting error case from unmanaged call, required by PREsharp to throw a Win32Exception
            if (dc == IntPtr.Zero)
            {
                throw new Win32Exception();
            }

            try
            {
                dpiX = UnsafeNativeMethods.GetDeviceCaps(new HandleRef(null, dc), NativeMethods.LOGPIXELSX);
                dpiY = UnsafeNativeMethods.GetDeviceCaps(new HandleRef(null, dc), NativeMethods.LOGPIXELSY);
                _dpiScaleX = (double)dpiX / DpiUtil.DefaultPixelsPerInch;
                _dpiScaleY = (double)dpiY / DpiUtil.DefaultPixelsPerInch;
            }
            finally
            {
                UnsafeNativeMethods.ReleaseDC(desktopWnd, new HandleRef(null, dc));
            }
        }
        return new DpiScale(_dpiScaleX, _dpiScaleY);
#endif
    }

    protected internal virtual void OnRenderSizeChanged(SizeChangedInfo info)
    {
    }

    protected virtual Size MeasureCore(Size availableSize)
    {
        //can not return availableSize here - this is too "greedy" and can cause the Infinity to be
        //returned. So the next "reasonable" choice is (0,0).
        return new Size(0, 0);
    }

    protected virtual void ArrangeCore(Rect finalRect)
    {
        // Set the element size.
        RenderSize = finalRect.Size;

        //Set transform to reflect the offset of finalRect - parents that have multiple children
        //pass offset in the finalRect to communicate the location of this child withing the parent.
        var renderTransform = RenderTransform;
        if (renderTransform == Transform.Identity)
            renderTransform = null;

        var oldOffset = VisualOffset;
        if (!DoubleUtil.AreClose(oldOffset.X, finalRect.X) ||
            !DoubleUtil.AreClose(oldOffset.Y, finalRect.Y))
            VisualOffset = new Vector(finalRect.X, finalRect.Y);

        if (renderTransform != null)
        {
            //render transform + layout offset, create a collection
            TransformGroup t = new();

            var origin = RenderTransformOrigin;
            var hasOrigin = origin.X != 0d || origin.Y != 0d;
            if (hasOrigin)
                t.Children.Add(new TranslateTransform(-(finalRect.Width * origin.X), -(finalRect.Height * origin.Y)));

            t.Children.Add(renderTransform);

            if (hasOrigin)
                t.Children.Add(new TranslateTransform(finalRect.Width * origin.X,
                    finalRect.Height * origin.Y));

            VisualTransform = t;
        }
        else
        {
            VisualTransform = null;
        }
    }

    internal override Rect GetHitTestBounds()
    {
        Rect hitBounds = new(_size);

        if (_drawingContent != null)
        {
            var mediaContext = MediaContext.From(Dispatcher);
            var ctx = mediaContext.AcquireBoundsDrawingContextWalker();

            var resultRect = _drawingContent.GetContentBounds(ctx);
            mediaContext.ReleaseBoundsDrawingContextWalker(ctx);

            hitBounds.Union(resultRect);
        }

        return hitBounds;
    }

    private static void RenderTransform_Changed(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var uie = (UIElement)d;

        //if never measured, then nothing to do, it should be measured at some point
        if (!uie.NeverMeasured && !uie.NeverArranged)
            // If the change is simply a subproperty change, there is no
            //  need to Arrange. (which combines RenderTransform with all the
            //  other transforms.)
            if (!e.IsASubPropertyChange)
            {
                uie.InvalidateArrange();
                uie.AreTransformsClean = false;
            }
    }


    private static bool IsRenderTransformOriginValid(object value)
    {
        var v = (Point)value;
        return !double.IsNaN(v.X) && !double.IsPositiveInfinity(v.X) && !double.IsNegativeInfinity(v.X)
               && !double.IsNaN(v.Y) && !double.IsPositiveInfinity(v.Y) && !double.IsNegativeInfinity(v.Y);
    }

    private static void RenderTransformOrigin_Changed(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var uie = (UIElement)d;

        //if never measured, then nothing to do, it should be measured at some point
        if (!uie.NeverMeasured && !uie.NeverArranged)
        {
            uie.InvalidateArrange();
            uie.AreTransformsClean = false;
        }
    }

    protected internal override void OnVisualParentChanged(DependencyObject oldParent)
    {
        // Synchronize ForceInherit properties
        if (_parent != null)
        {
            var parent = _parent;

            if (parent is not UIElement and not UIElement3D)
            {
                if (parent is Visual parentAsVisual)
                {
                    // We are being plugged into a non-UIElement visual. This
                    // means that our parent doesn't play by the same rules we
                    // do, so we need to track changes to our ancestors in
                    // order to bridge the gap.
                    parentAsVisual.VisualAncestorChanged += OnVisualAncestorChanged_ForceInherit;

                    // Try to find a UIElement ancestor to use for coersion.
                    parent = InputElement.GetContainingUIElement(parentAsVisual);
                }
                else
                {
                    if (parent is Visual3D parentAsVisual3D)
                    {
                        // We are being plugged into a non-UIElement visual. This
                        // means that our parent doesn't play by the same rules we
                        // do, so we need to track changes to our ancestors in
                        // order to bridge the gap.
                        parentAsVisual3D.VisualAncestorChanged += OnVisualAncestorChanged_ForceInherit;

                        // Try to find a UIElement ancestor to use for coersion.
                        parent = InputElement.GetContainingUIElement(parentAsVisual3D);
                    }
                }
            }

            if (parent != null) SynchronizeForceInheritProperties(this, null, null, parent);
            // We don't have a UIElement parent or ancestor, so no
            // coersions are necessary at this time.
        }
        else
        {
            var parent = oldParent;

            if (parent is not UIElement and not UIElement3D)
            {
                // We are being unplugged from a non-UIElement visual. This
                // means that our parent didn't play by the same rules we
                // do, so we started track changes to our ancestors in
                // order to bridge the gap.  Now we can stop.
                if (oldParent is Visual)
                    ((Visual)oldParent).VisualAncestorChanged -= OnVisualAncestorChanged_ForceInherit;
                else if (oldParent is Visual3D)
                    ((Visual3D)oldParent).VisualAncestorChanged -= OnVisualAncestorChanged_ForceInherit;

                // Try to find a UIElement ancestor to use for coersion.
                parent = InputElement.GetContainingUIElement(oldParent);
            }

            if (parent != null) SynchronizeForceInheritProperties(this, null, null, parent);
            // We don't have a UIElement parent or ancestor, so no
            // coersions are necessary at this time.
        }

        // Synchronize ReverseInheritProperty Flags
        //
        // NOTE: do this AFTER synchronizing force-inherited flags, since
        // they often effect focusability and such.
        SynchronizeReverseInheritPropertyFlags(oldParent, true);
    }

    private void OnVisualAncestorChanged_ForceInherit(object sender, AncestorChangedEventArgs e)
    {
        // NOTE:
        //
        // We are forced to listen to AncestorChanged events because
        // a UIElement may have raw Visuals between it and its nearest
        // UIElement parent.  We only care about changes that happen
        // to the visual tree BETWEEN this UIElement and its nearest
        // UIElement parent.  This is because we can rely on our
        // nearest UIElement parent to notify us when its force-inherit
        // properties change.

        DependencyObject parent = null;
        if (e.OldParent == null)
        {
            // We were plugged into something.

            // Find our nearest UIElement parent.
            parent = InputElement.GetContainingUIElement(_parent);

            // See if this parent is a child of the ancestor who's parent changed.
            // If so, we don't care about changes that happen above us.
            if (parent != null && VisualTreeHelper.IsAncestorOf(e.Ancestor, parent)) parent = null;
        }
        else
        {
            // we were unplugged from something.

            // Find our nearest UIElement parent.
            parent = InputElement.GetContainingUIElement(_parent);

            if (parent != null)
                // If we found a UIElement parent in our subtree, the
                // break in the visual tree must have been above it,
                // so we don't need to respond.
                parent = null;
            else
                // There was no UIElement parent in our subtree, so we
                // may be detaching from some UIElement parent above
                // the break point in the tree.
                parent = InputElement.GetContainingUIElement(e.OldParent);
        }

        if (parent != null) SynchronizeForceInheritProperties(this, null, null, parent);
    }

    internal void OnVisualAncestorChanged(object sender, AncestorChangedEventArgs e)
    {
        if (sender is UIElement uie)
            PresentationSource.OnVisualAncestorChanged(uie, e);
    }

    internal DependencyObject GetUIParent()
    {
        return UIElementHelper.GetUIParent(this, false);
    }

    internal DependencyObject GetUIParent(bool continuePastVisualTree)
    {
        return UIElementHelper.GetUIParent(this, continuePastVisualTree);
    }

    internal DependencyObject GetUIParentNo3DTraversal()
    {
        DependencyObject parent = null;

        // Try to find a UIElement parent in the visual ancestry.
        var myParent = InternalVisualParent;
        parent = InputElement.GetContainingUIElement(myParent, true);

        return parent;
    }

    protected internal virtual DependencyObject GetUIParentCore()
    {
        return null;
    }

    public void UpdateLayout()
    {
        //             VerifyAccess();
        ContextLayoutManager.From(Dispatcher).UpdateLayout();
    }

    internal static void BuildRouteHelper(DependencyObject e, EventRoute route, RoutedEventArgs args)
    {
        ArgumentNullException.ThrowIfNull(route);

        ArgumentNullException.ThrowIfNull(args);

        if (args.Source == null) throw new ArgumentException(SR.SourceNotSet);

        if (args.RoutedEvent != route.RoutedEvent) throw new ArgumentException(SR.Mismatched_RoutedEvent);

        // Route via visual tree
        if (args.RoutedEvent.RoutingStrategy == RoutingStrategy.Direct)
        {
            var uiElement = e as UIElement;
            ContentElement contentElement = null;
            UIElement3D uiElement3D = null;

            if (uiElement == null)
            {
                contentElement = e as ContentElement;

                if (contentElement == null) uiElement3D = e as UIElement3D;
            }

            // Add this element to route
            if (uiElement != null)
                uiElement.AddToEventRoute(route, args);
            else if (contentElement != null)
                contentElement.AddToEventRoute(route, args);
            else
                uiElement3D?.AddToEventRoute(route, args);
        }
        else
        {
            var cElements = 0;

            while (e != null)
            {
                var uiElement = e as UIElement;
                ContentElement contentElement = null;
                UIElement3D uiElement3D = null;

                if (uiElement == null)
                {
                    contentElement = e as ContentElement;

                    if (contentElement == null) uiElement3D = e as UIElement3D;
                }

                // Protect against infinite loops by limiting the number of elements
                // that we will process.
                if (cElements++ > MAX_ELEMENTS_IN_ROUTE) throw new InvalidOperationException(SR.TreeLoop);

                // Allow the element to adjust source
                object newSource = null;
                if (uiElement != null)
                    newSource = uiElement.AdjustEventSource(args);
                else if (contentElement != null)
                    newSource = contentElement.AdjustEventSource(args);
                else if (uiElement3D != null) newSource = uiElement3D.AdjustEventSource(args);

                // Add changed source information to the route
                if (newSource != null) route.AddSource(newSource);

                // Invoke BuildRouteCore
                var continuePastVisualTree = false;
                if (uiElement != null)
                {
                    //Add a Synchronized input pre-opportunity handler just before the class and instance handlers
                    uiElement.AddSynchronizedInputPreOpportunityHandler(route, args);

                    continuePastVisualTree = uiElement.BuildRouteCore(route, args);

                    // Add this element to route
                    uiElement.AddToEventRoute(route, args);

                    //Add a Synchronized input post-opportunity handler just after class and instance handlers
                    uiElement.AddSynchronizedInputPostOpportunityHandler(route, args);

                    // Get element's visual parent
                    e = uiElement.GetUIParent(continuePastVisualTree);
                }
                else if (contentElement != null)
                {
                    //Add a Synchronized input pre-opportunity handler just before the class and instance handlers
                    contentElement.AddSynchronizedInputPreOpportunityHandler(route, args);

                    continuePastVisualTree = contentElement.BuildRouteCore(route, args);

                    // Add this element to route
                    contentElement.AddToEventRoute(route, args);

                    //Add a Synchronized input post-opportunity handler just after the class and instance handlers
                    contentElement.AddSynchronizedInputPostOpportunityHandler(route, args);

                    // Get element's visual parent
                    e = contentElement.GetUIParent(continuePastVisualTree);
                }
                else if (uiElement3D != null)
                {
                    //Add a Synchronized input pre-opportunity handler just before the class and instance handlers
                    uiElement3D.AddSynchronizedInputPreOpportunityHandler(route, args);

                    continuePastVisualTree = uiElement3D.BuildRouteCore(route, args);

                    // Add this element to route
                    uiElement3D.AddToEventRoute(route, args);

                    //Add a Synchronized input post-opportunity handler just after the class and instance handlers
                    uiElement3D.AddSynchronizedInputPostOpportunityHandler(route, args);

                    // Get element's visual parent
                    e = uiElement3D.GetUIParent(continuePastVisualTree);
                }

                // If the BuildRouteCore implementation changed the
                // args.Source to the route parent, respect it in
                // the actual route.
                if (e == args.Source) route.AddSource(e);
            }
        }
    }

    // If this element is currently listening to synchronized input, add a pre-opportunity handler to keep track of event routed through this element.
    internal void AddSynchronizedInputPreOpportunityHandler(EventRoute route, RoutedEventArgs args)
    {
        if (InputManager.IsSynchronizedInput)
        {
            if (SynchronizedInputHelper.IsListening(this, args))
            {
                RoutedEventHandler eventHandler = SynchronizedInputPreOpportunityHandler;
                SynchronizedInputHelper.AddHandlerToRoute(this, route, eventHandler, false);
            }
            else
            {
                AddSynchronizedInputPreOpportunityHandlerCore(route, args);
            }
        }
    }

    // Helper to add pre-opportunity handler for templated parent of this element in case parent is listening
    // for synchronized input.
    internal virtual void AddSynchronizedInputPreOpportunityHandlerCore(EventRoute route, RoutedEventArgs args)
    {
    }

    // If this element is currently listening to synchronized input, add a handler to post process the synchronized input otherwise
    // add a synchronized input pre-opportunity handler from parent if parent is listening.
    internal void AddSynchronizedInputPostOpportunityHandler(EventRoute route, RoutedEventArgs args)
    {
        if (InputManager.IsSynchronizedInput)
        {
            if (SynchronizedInputHelper.IsListening(this, args))
            {
                RoutedEventHandler eventHandler = SynchronizedInputPostOpportunityHandler;
                SynchronizedInputHelper.AddHandlerToRoute(this, route, eventHandler, true);
            }
            else
            {
                // Add a preview handler from the parent.
                SynchronizedInputHelper.AddParentPreOpportunityHandler(this, route, args);
            }
        }
    }

    // This event handler to be called before all the class & instance handlers for this element.
    internal void SynchronizedInputPreOpportunityHandler(object sender, RoutedEventArgs args)
    {
        SynchronizedInputHelper.PreOpportunityHandler(sender, args);
    }

    // This event handler to be called after class & instance handlers for this element.
    internal void SynchronizedInputPostOpportunityHandler(object sender, RoutedEventArgs args)
    {
        if (args.Handled && InputManager.SynchronizedInputState == SynchronizedInputStates.HadOpportunity)
            SynchronizedInputHelper.PostOpportunityHandler(sender, args);
    }

    // Called by automation peer, when called this element will be the listening element for synchronized input.
    internal bool StartListeningSynchronizedInput(SynchronizedInputType inputType)
    {
        if (InputManager.IsSynchronizedInput) return false;

        InputManager.StartListeningSynchronizedInput(this, inputType);
        return true;
    }

    // When called, input processing will return to normal mode.
    internal void CancelSynchronizedInput()
    {
        InputManager.CancelSynchronizedInput();
    }

    internal static void AddHandler(DependencyObject d, RoutedEvent routedEvent, Delegate handler)
    {
        ArgumentNullException.ThrowIfNull(d);

        Debug.Assert(routedEvent != null, "RoutedEvent must not be null");

        if (d is UIElement uiElement)
        {
            uiElement.AddHandler(routedEvent, handler);
        }
        else
        {
            if (d is ContentElement contentElement)
            {
                contentElement.AddHandler(routedEvent, handler);
            }
            else
            {
                if (d is UIElement3D uiElement3D)
                    uiElement3D.AddHandler(routedEvent, handler);
                else
                    throw new ArgumentException(SR.Format(SR.Invalid_IInputElement, d.GetType()));
            }
        }
    }

    internal static void RemoveHandler(DependencyObject d, RoutedEvent routedEvent, Delegate handler)
    {
        ArgumentNullException.ThrowIfNull(d);

        Debug.Assert(routedEvent != null, "RoutedEvent must not be null");

        if (d is UIElement uiElement)
        {
            uiElement.RemoveHandler(routedEvent, handler);
        }
        else
        {
            if (d is ContentElement contentElement)
            {
                contentElement.RemoveHandler(routedEvent, handler);
            }
            else
            {
                if (d is UIElement3D uiElement3D)
                    uiElement3D.RemoveHandler(routedEvent, handler);
                else
                    throw new ArgumentException(SR.Format(SR.Invalid_IInputElement, d.GetType()));
            }
        }
    }


    internal virtual void OnPresentationSourceChanged(bool attached)
    {
        // Reset the FocusedElementProperty in order to get LostFocus event
        if (!attached && FocusManager.GetFocusedElement(this) != null)
            FocusManager.SetFocusedElement(this, null);
    }


    public Point TranslatePoint(Point point, UIElement relativeTo)
    {
        return InputElement.TranslatePoint(point, this, relativeTo);
    }

    public IInputElement InputHitTest(Point point)
    {
        InputHitTest(point, out var enabledHit, out var rawHit);

        return enabledHit;
    }

    internal void InputHitTest(Point pt, out IInputElement enabledHit, out IInputElement rawHit)
    {
        InputHitTest(pt, out enabledHit, out rawHit, out var rawHitResult);
    }

    internal void InputHitTest(Point pt, out IInputElement enabledHit, out IInputElement rawHit,
        out HitTestResult rawHitResult)
    {
        PointHitTestParameters hitTestParameters = new(pt);

        // We store the result of the hit testing here.  Note that the
        // HitTestResultCallback is an instance method on this class
        // so that it can store the element we hit.
        InputHitTestResult result = new();
        VisualTreeHelper.HitTest(this,
            InputHitTestFilterCallback,
            result.InputHitTestResultCallback,
            hitTestParameters);

        var candidate = result.Result;
        rawHit = candidate as IInputElement;
        rawHitResult = result.HitTestResult;
        enabledHit = null;
        while (candidate != null)
        {
            if (candidate is IContentHost contentHost)
            {
                // Do not call IContentHost.InputHitTest if the containing UIElement
                // is not enabled.
                var containingElement = InputElement.GetContainingUIElement(candidate);

                if ((bool)containingElement.GetValue(IsEnabledProperty))
                {
                    pt = InputElement.TranslatePoint(pt, this, candidate);
                    enabledHit = rawHit = contentHost.InputHitTest(pt);
                    rawHitResult = null;
                    if (enabledHit != null) break;
                }
            }

            if (candidate is UIElement element)
            {
                if (rawHit == null)
                {
                    // Earlier we hit a non-IInputElement. This is the first one
                    // we've found, so use that as rawHit.
                    rawHit = element;
                    rawHitResult = null;
                }

                if (element.IsEnabled)
                {
                    enabledHit = element;
                    break;
                }
            }

            if (candidate is UIElement3D element3D)
            {
                if (rawHit == null)
                {
                    // Earlier we hit a non-IInputElement. This is the first one
                    // we've found, so use that as rawHit.
                    rawHit = element3D;
                    rawHitResult = null;
                }

                if (element3D.IsEnabled)
                {
                    enabledHit = element3D;
                    break;
                }
            }

            if (candidate == this)
                // We are at the element where the hit-test was initiated.
                // If we haven't found the hit element by now, we missed
                // everything.
                break;


            candidate = VisualTreeHelper.GetParentInternal(candidate);
        }
    }

    private HitTestFilterBehavior InputHitTestFilterCallback(DependencyObject currentNode)
    {
        var behavior = HitTestFilterBehavior.Continue;

        if (UIElementHelper.IsUIElementOrUIElement3D(currentNode))
        {
            if (!UIElementHelper.IsVisible(currentNode))
                // The element we are currently processing is not visible,
                // so we do not allow hit testing to continue down this
                // subtree.
                behavior = HitTestFilterBehavior.ContinueSkipSelfAndChildren;
            if (!UIElementHelper.IsHitTestVisible(currentNode))
                // The element we are currently processing is not visible for hit testing,
                // so we do not allow hit testing to continue down this
                // subtree.
                behavior = HitTestFilterBehavior.ContinueSkipSelfAndChildren;
        }
        else
        {
            // This is just a raw Visual, so it cannot receive input.
            // We allow the hit testing to continue through this visual.
            //
            // When we report the final input, we will return the containing
            // UIElement.
            behavior = HitTestFilterBehavior.Continue;
        }

        return behavior;
    }

    //
    // Left/Right Mouse Button Cracking Routines:
    //

    private static RoutedEvent CrackMouseButtonEvent(MouseButtonEventArgs e)
    {
        RoutedEvent newEvent = null;

        switch (e.ChangedButton)
        {
            case MouseButton.Left:
                if (e.RoutedEvent == Mouse.PreviewMouseDownEvent)
                    newEvent = PreviewMouseLeftButtonDownEvent;
                else if (e.RoutedEvent == Mouse.MouseDownEvent)
                    newEvent = MouseLeftButtonDownEvent;
                else if (e.RoutedEvent == Mouse.PreviewMouseUpEvent)
                    newEvent = PreviewMouseLeftButtonUpEvent;
                else
                    newEvent = MouseLeftButtonUpEvent;
                break;
            case MouseButton.Right:
                if (e.RoutedEvent == Mouse.PreviewMouseDownEvent)
                    newEvent = PreviewMouseRightButtonDownEvent;
                else if (e.RoutedEvent == Mouse.MouseDownEvent)
                    newEvent = MouseRightButtonDownEvent;
                else if (e.RoutedEvent == Mouse.PreviewMouseUpEvent)
                    newEvent = PreviewMouseRightButtonUpEvent;
                else
                    newEvent = MouseRightButtonUpEvent;
                break;
        }

        return newEvent;
    }

    private static void CrackMouseButtonEventAndReRaiseEvent(DependencyObject sender, MouseButtonEventArgs e)
    {
        var newEvent = CrackMouseButtonEvent(e);

        if (newEvent != null) ReRaiseEventAs(sender, e, newEvent);
    }

    private static void ReRaiseEventAs(DependencyObject sender, RoutedEventArgs args, RoutedEvent newEvent)
    {
        // Preseve and change the RoutedEvent
        var preservedRoutedEvent = args.RoutedEvent;
        args.OverrideRoutedEvent(newEvent);

        // Preserve Source
        var preservedSource = args.Source;

        var route = EventRouteFactory.FetchObject(args.RoutedEvent);

        if (TraceRoutedEvent.IsEnabled)
            TraceRoutedEvent.Trace(
                TraceEventType.Start,
                TraceRoutedEvent.ReRaiseEventAs,
                args.RoutedEvent,
                sender,
                args,
                args.Handled);

        try
        {
            // Build the route and invoke the handlers
            BuildRouteHelper(sender, route, args);

            route.ReInvokeHandlers(sender, args);

            // Restore Source
            args.OverrideSource(preservedSource);

            // Restore RoutedEvent
            args.OverrideRoutedEvent(preservedRoutedEvent);
        }

        finally
        {
            if (TraceRoutedEvent.IsEnabled)
                TraceRoutedEvent.Trace(
                    TraceEventType.Stop,
                    TraceRoutedEvent.ReRaiseEventAs,
                    args.RoutedEvent,
                    sender,
                    args,
                    args.Handled);
        }

        // Recycle the route object
        EventRouteFactory.RecycleObject(route);
    }

    internal static void RaiseEventImpl(DependencyObject sender, RoutedEventArgs args)
    {
        var route = EventRouteFactory.FetchObject(args.RoutedEvent);

        if (TraceRoutedEvent.IsEnabled)
            TraceRoutedEvent.Trace(
                TraceEventType.Start,
                TraceRoutedEvent.RaiseEvent,
                args.RoutedEvent,
                sender,
                args,
                args.Handled);

        try
        {
            // Set Source
            args.Source = sender;

            BuildRouteHelper(sender, route, args);

            route.InvokeHandlers(sender, args);

            // Reset Source to OriginalSource
            args.Source = args.OriginalSource;
        }

        finally
        {
            if (TraceRoutedEvent.IsEnabled)
                TraceRoutedEvent.Trace(
                    TraceEventType.Stop,
                    TraceRoutedEvent.RaiseEvent,
                    args.RoutedEvent,
                    sender,
                    args,
                    args.Handled);
        }

        EventRouteFactory.RecycleObject(route);
    }

    private bool IsMouseDirectlyOver_ComputeValue()
    {
        return Mouse.DirectlyOver == this;
    }

    internal void SynchronizeReverseInheritPropertyFlags(DependencyObject oldParent, bool isCoreParent)
    {
        if (IsKeyboardFocusWithin) Keyboard.PrimaryDevice.ReevaluateFocusAsync(this, oldParent, isCoreParent);

        // Reevelauate the stylus properties first to guarentee that our property change
        // notifications fire before mouse properties.
        if (IsStylusOver) StylusLogic.CurrentStylusLogicReevaluateStylusOver(this, oldParent, isCoreParent);

        if (IsStylusCaptureWithin) StylusLogic.CurrentStylusLogicReevaluateCapture(this, oldParent, isCoreParent);

        if (IsMouseOver) Mouse.PrimaryDevice.ReevaluateMouseOver(this, oldParent, isCoreParent);

        if (IsMouseCaptureWithin) Mouse.PrimaryDevice.ReevaluateCapture(this, oldParent, isCoreParent);

        if (AreAnyTouchesOver) TouchDevice.ReevaluateDirectlyOver(this, oldParent, isCoreParent);

        if (AreAnyTouchesCapturedWithin) TouchDevice.ReevaluateCapturedWithin(this, oldParent, isCoreParent);
    }

    internal virtual bool BlockReverseInheritance()
    {
        return false;
    }

    private bool IsStylusDirectlyOver_ComputeValue()
    {
        return Stylus.DirectlyOver == this;
    }

    private bool IsKeyboardFocused_ComputeValue()
    {
        return Keyboard.FocusedElement == this;
    }

    public virtual bool MoveFocus(TraversalRequest request)
    {
        return false;
    }

    public virtual DependencyObject PredictFocus(FocusNavigationDirection direction)
    {
        return null;
    }

    protected virtual void OnAccessKey(AccessKeyEventArgs e)
    {
        Focus();
    }


    private static void Opacity_Changed(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var uie = (UIElement)d;
        uie.pushOpacity();
    }

    private void pushOpacity()
    {
        if (Visibility == Visibility.Visible) VisualOpacity = Opacity;
    }

    private static void OpacityMask_Changed(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var uie = (UIElement)d;
        uie.pushOpacityMask();
    }

    private void pushOpacityMask()
    {
        VisualOpacityMask = OpacityMask;
    }

    private static void OnBitmapEffectChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var uie = (UIElement)d;
        uie.pushBitmapEffect();
    }

    private void pushBitmapEffect()
    {
#pragma warning disable 0618
        VisualBitmapEffect = BitmapEffect;
#pragma warning restore 0618
    }

    private static void OnEffectChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var uie = (UIElement)d;
        uie.pushEffect();
    }

    private void pushEffect()
    {
        VisualEffect = Effect;
    }

    private static void OnBitmapEffectInputChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((UIElement)d).pushBitmapEffectInput((BitmapEffectInput)e.NewValue);
    }


    private void pushBitmapEffectInput(BitmapEffectInput newValue)
    {
#pragma warning disable 0618
        VisualBitmapEffectInput = newValue;
#pragma warning restore 0618
    }

    private static void EdgeMode_Changed(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var uie = (UIElement)d;
        uie.pushEdgeMode();
    }

    private void pushEdgeMode()
    {
        VisualEdgeMode = RenderOptions.GetEdgeMode(this);
    }

    private static void BitmapScalingMode_Changed(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var uie = (UIElement)d;
        uie.pushBitmapScalingMode();
    }

    private void pushBitmapScalingMode()
    {
        VisualBitmapScalingMode = RenderOptions.GetBitmapScalingMode(this);
    }

    private static void ClearTypeHint_Changed(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var uie = (UIElement)d;
        uie.pushClearTypeHint();
    }

    private void pushClearTypeHint()
    {
        VisualClearTypeHint = RenderOptions.GetClearTypeHint(this);
    }

    private static void TextHintingMode_Changed(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var uie = (UIElement)d;
        uie.pushTextHintingMode();
    }

    private void pushTextHintingMode()
    {
        VisualTextHintingMode = TextOptionsInternal.GetTextHintingMode(this);
    }

    private static void OnCacheModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var uie = (UIElement)d;
        uie.pushCacheMode();
    }

    private void pushCacheMode()
    {
        VisualCacheMode = CacheMode;
    }

    private void pushVisualEffects()
    {
        pushCacheMode();
        pushOpacity();
        pushOpacityMask();
        pushBitmapEffect();
        pushEdgeMode();
        pushBitmapScalingMode();
        pushClearTypeHint();
        pushTextHintingMode();
    }

    private static void OnVisibilityChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var uie = (UIElement)d;

        var newVisibility = (Visibility)e.NewValue;
        uie.VisibilityCache = newVisibility;
        uie.switchVisibilityIfNeeded(newVisibility);

        // The IsVisible property depends on this property.
        uie.UpdateIsVisibleCache();
    }

    private static bool ValidateVisibility(object o)
    {
        var value = (Visibility)o;
        return value is Visibility.Visible or Visibility.Hidden or Visibility.Collapsed;
    }

    private void switchVisibilityIfNeeded(Visibility visibility)
    {
        switch (visibility)
        {
            case Visibility.Visible:
                ensureVisible();
                break;

            case Visibility.Hidden:
                ensureInvisible(false);
                break;

            case Visibility.Collapsed:
                ensureInvisible(true);
                break;
        }
    }

    private void ensureVisible()
    {
        if (ReadFlag(CoreFlags.IsOpacitySuppressed))
        {
            //restore Opacity
            VisualOpacity = Opacity;

            if (ReadFlag(CoreFlags.IsCollapsed))
            {
                WriteFlag(CoreFlags.IsCollapsed, false);

                //invalidate parent if needed
                signalDesiredSizeChange();

                //we are suppressing rendering (see IsRenderable) of collapsed children (to avoid
                //confusion when they see RenderSize=(0,0) reported for them)
                //so now we should invalidate to re-render if some rendering props
                //changed while UIElement was Collapsed (Arrange will cause re-rendering)
                InvalidateVisual();
            }

            WriteFlag(CoreFlags.IsOpacitySuppressed, false);
        }
    }

    private void ensureInvisible(bool collapsed)
    {
        if (!ReadFlag(CoreFlags.IsOpacitySuppressed))
        {
            VisualOpacity = 0;
            WriteFlag(CoreFlags.IsOpacitySuppressed, true);
        }

        if (!ReadFlag(CoreFlags.IsCollapsed) && collapsed) //Hidden or Visible->Collapsed
        {
            WriteFlag(CoreFlags.IsCollapsed, true);

            //invalidate parent
            signalDesiredSizeChange();
        }
        else if (ReadFlag(CoreFlags.IsCollapsed) && !collapsed) //Collapsed -> Hidden
        {
            WriteFlag(CoreFlags.IsCollapsed, false);

            //invalidate parent
            signalDesiredSizeChange();
        }
    }

    private void signalDesiredSizeChange()
    {
        GetUIParentOrICH(out var p, out var ich); //only one will be returned

        if (p != null)
            p.OnChildDesiredSizeChanged(this);
        else
            ich?.OnChildDesiredSizeChanged(this);
    }

    private void ensureClip(Size layoutSlotSize)
    {
        var clipGeometry = GetLayoutClip(layoutSlotSize);

        if (Clip != null)
        {
            if (clipGeometry == null)
            {
                clipGeometry = Clip;
            }
            else
            {
                CombinedGeometry cg = new(
                    GeometryCombineMode.Intersect,
                    clipGeometry,
                    Clip);

                clipGeometry = cg;
            }
        }

        ChangeVisualClip(clipGeometry, true);
    }

    protected override HitTestResult HitTestCore(PointHitTestParameters hitTestParameters)
    {
        if (_drawingContent != null)
            if (_drawingContent.HitTestPoint(hitTestParameters.HitPoint))
                return new PointHitTestResult(this, hitTestParameters.HitPoint);

        return null;
    }

    protected override GeometryHitTestResult HitTestCore(GeometryHitTestParameters hitTestParameters)
    {
        if (_drawingContent != null && GetHitTestBounds().IntersectsWith(hitTestParameters.Bounds))
        {
            IntersectionDetail intersectionDetail;

            intersectionDetail = _drawingContent.HitTestGeometry(hitTestParameters.InternalHitGeometry);
            Debug.Assert(intersectionDetail != IntersectionDetail.NotCalculated);

            if (intersectionDetail != IntersectionDetail.Empty)
                return new GeometryHitTestResult(this, intersectionDetail);
        }

        return null;
    }

    internal DrawingContext RenderOpen()
    {
        return new VisualDrawingContext(this);
    }

    internal override void RenderClose(IDrawingContent newContent)
    {
        var oldContent = _drawingContent;

        //this element does not render - return
        if (oldContent == null && newContent == null)
            return;

        //
        // First cleanup the old content and the state associate with this node
        // related to it's content.
        //

        _drawingContent = null;

        if (oldContent != null)
        {
            //
            // Remove the notification handlers.
            //

            oldContent.PropagateChangedHandler(ContentsChangedHandler, false);


            //
            // Disconnect the old content from this visual.
            //

            DisconnectAttachedResource(
                VisualProxyFlags.IsContentConnected,
                oldContent);
        }


        //
        // Prepare the new content.
        //

        // Propagate notification handlers.
        newContent?.PropagateChangedHandler(ContentsChangedHandler, true);

        _drawingContent = newContent;


        //
        // Mark the visual dirty on all channels and propagate
        // the flags up the parent chain.
        //

        SetFlagsOnAllChannels(true, VisualProxyFlags.IsContentDirty);

        PropagateFlags(
            this,
            VisualFlags.IsSubtreeDirtyForPrecompute,
            VisualProxyFlags.IsSubtreeDirtyForRender);
    }

    internal override void FreeContent(DUCE.Channel channel)
    {
        Debug.Assert(_proxy.IsOnChannel(channel));

        if (_drawingContent != null)
            if (CheckFlagsAnd(channel, VisualProxyFlags.IsContentConnected))
            {
                DUCE.CompositionNode.SetContent(
                    _proxy.GetHandle(channel),
                    DUCE.ResourceHandle.Null,
                    channel);

                _drawingContent.ReleaseOnChannel(channel);

                SetFlags(channel, false, VisualProxyFlags.IsContentConnected);
            }

        // Call the base method too
        base.FreeContent(channel);
    }

    internal override Rect GetContentBounds()
    {
        if (_drawingContent != null)
        {
            var resultRect = Rect.Empty;
            var mediaContext = MediaContext.From(Dispatcher);
            var ctx = mediaContext.AcquireBoundsDrawingContextWalker();

            resultRect = _drawingContent.GetContentBounds(ctx);
            mediaContext.ReleaseBoundsDrawingContextWalker(ctx);

            return resultRect;
        }

        return Rect.Empty;
    }

    internal void WalkContent(DrawingContextWalker walker)
    {
        VerifyAPIReadOnly();

        _drawingContent?.WalkContent(walker);
    }

    internal override void RenderContent(RenderContext ctx, bool isOnChannel)
    {
        var channel = ctx.Channel;

        Debug.Assert(!CheckFlagsAnd(channel, VisualProxyFlags.IsContentConnected));
        Debug.Assert(_proxy.IsOnChannel(channel));


        //
        // Create the content on the channel.
        //

        if (_drawingContent != null)
        {
            var drawingContent = (DUCE.IResource)_drawingContent;

            drawingContent.AddRefOnChannel(channel);

            // Hookup it up to the composition node.

            DUCE.CompositionNode.SetContent(
                _proxy.GetHandle(channel),
                drawingContent.GetHandle(channel),
                channel);

            SetFlags(
                channel,
                true,
                VisualProxyFlags.IsContentConnected);
        }
        else if (isOnChannel) /* _drawingContent == null */
        {
            DUCE.CompositionNode.SetContent(
                _proxy.GetHandle(channel),
                DUCE.ResourceHandle.Null,
                channel);
        }
    }

    internal override DrawingGroup GetDrawing()
    {
        // Determine if Visual.Drawing should return mutable content

        VerifyAPIReadOnly();

        DrawingGroup drawingGroupContent = null;

        // Convert our content to a DrawingGroup, if content exists
        if (_drawingContent != null)
            drawingGroupContent = DrawingServices.DrawingGroupFromRenderData((RenderData)_drawingContent);

        return drawingGroupContent;
    }


    protected virtual Geometry GetLayoutClip(Size layoutSlotSize)
    {
        if (ClipToBounds)
        {
            RectangleGeometry rect = new(new Rect(RenderSize));
            rect.Freeze();
            return rect;
        }

        return null;
    }

    private static void ClipToBounds_Changed(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var uie = (UIElement)d;
        uie.ClipToBoundsCache = (bool)e.NewValue;

        //if never measured, then nothing to do, it should be measured at some point
        if (!uie.NeverMeasured || !uie.NeverArranged) uie.InvalidateArrange();
    }

    private static void Clip_Changed(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var uie = (UIElement)d;

        // if never measured, then nothing to do, it should be measured at some point
        if (!uie.NeverMeasured || !uie.NeverArranged) uie.InvalidateArrange();
    }

    private static void SnapsToDevicePixels_Changed(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var uie = (UIElement)d;
        uie.SnapsToDevicePixelsCache = (bool)e.NewValue;

        // if never measured, then nothing to do, it should be measured at some point
        if (!uie.NeverMeasured || !uie.NeverArranged) uie.InvalidateArrange();
    }

    // Internal accessor for AccessKeyManager class
    internal void InvokeAccessKey(AccessKeyEventArgs e)
    {
        OnAccessKey(e);
    }

    public event RoutedEventHandler GotFocus
    {
        add => AddHandler(GotFocusEvent, value);
        remove => RemoveHandler(GotFocusEvent, value);
    }

    public event RoutedEventHandler LostFocus
    {
        add => AddHandler(LostFocusEvent, value);
        remove => RemoveHandler(LostFocusEvent, value);
    }

    private static void IsFocused_Changed(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var uiElement = (UIElement)d;

        if ((bool)e.NewValue)
            uiElement.OnGotFocus(new RoutedEventArgs(GotFocusEvent, uiElement));
        else
            uiElement.OnLostFocus(new RoutedEventArgs(LostFocusEvent, uiElement));
    }

    protected virtual void OnGotFocus(RoutedEventArgs e)
    {
        RaiseEvent(e);
    }

    protected virtual void OnLostFocus(RoutedEventArgs e)
    {
        RaiseEvent(e);
    }

    public event DependencyPropertyChangedEventHandler IsEnabledChanged
    {
        add => EventHandlersStoreAdd(IsEnabledChangedKey, value);
        remove => EventHandlersStoreRemove(IsEnabledChangedKey, value);
    }

    private static object CoerceIsEnabled(DependencyObject d, object value)
    {
        var uie = (UIElement)d;

        // We must be false if our parent is false, but we can be
        // either true or false if our parent is true.
        //
        // Another way of saying this is that we can only be true
        // if our parent is true, but we can always be false.
        if ((bool)value)
        {
            // Our parent can constrain us.  We can be plugged into either
            // a "visual" or "content" tree.  If we are plugged into a
            // "content" tree, the visual tree is just considered a
            // visual representation, and is normally composed of raw
            // visuals, not UIElements, so we prefer the content tree.
            //
            // The content tree uses the "logical" links.  But not all
            // "logical" links lead to a content tree.
            //
            DependencyObject parent = uie.GetUIParentCore() as ContentElement;
            parent ??= InputElement.GetContainingUIElement(uie._parent);

            if (parent == null || (bool)parent.GetValue(IsEnabledProperty)) return BooleanBoxes.Box(uie.IsEnabledCore);

            return BooleanBoxes.FalseBox;
        }

        return BooleanBoxes.FalseBox;
    }

    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var uie = (UIElement)d;

        // Raise the public changed event.
        uie.RaiseDependencyPropertyChanged(IsEnabledChangedKey, e);

        // Invalidate the children so that they will inherit the new value.
        uie.InvalidateForceInheritPropertyOnChildren(e.Property);

        // The input manager needs to re-hittest because something changed
        // that is involved in the hit-testing we do, so a different result
        // could be returned.
        InputManager.SafeCurrentNotifyHitTestInvalidated();

        //Notify Automation in case it is interested.
        var peer = uie.GetAutomationPeer();
        peer?.InvalidatePeer();
    }

    public event DependencyPropertyChangedEventHandler IsHitTestVisibleChanged
    {
        add => EventHandlersStoreAdd(IsHitTestVisibleChangedKey, value);
        remove => EventHandlersStoreRemove(IsHitTestVisibleChangedKey, value);
    }

    private static object CoerceIsHitTestVisible(DependencyObject d, object value)
    {
        var uie = (UIElement)d;

        // We must be false if our parent is false, but we can be
        // either true or false if our parent is true.
        //
        // Another way of saying this is that we can only be true
        // if our parent is true, but we can always be false.
        if ((bool)value)
        {
            // Our parent can constrain us.  We can be plugged into either
            // a "visual" or "content" tree.  If we are plugged into a
            // "content" tree, the visual tree is just considered a
            // visual representation, and is normally composed of raw
            // visuals, not UIElements, so we prefer the content tree.
            //
            // The content tree uses the "logical" links.  But not all
            // "logical" links lead to a content tree.
            //
            // However, ContentElements don't understand IsHitTestVisible,
            // so we ignore them.
            //
            var parent = InputElement.GetContainingUIElement(uie._parent);

            if (parent == null || UIElementHelper.IsHitTestVisible(parent)) return BooleanBoxes.TrueBox;

            return BooleanBoxes.FalseBox;
        }

        return BooleanBoxes.FalseBox;
    }

    private static void OnIsHitTestVisibleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var uie = (UIElement)d;

        // Raise the public changed event.
        uie.RaiseDependencyPropertyChanged(IsHitTestVisibleChangedKey, e);

        // Invalidate the children so that they will inherit the new value.
        uie.InvalidateForceInheritPropertyOnChildren(e.Property);

        // The input manager needs to re-hittest because something changed
        // that is involved in the hit-testing we do, so a different result
        // could be returned.
        InputManager.SafeCurrentNotifyHitTestInvalidated();
    }

    private static object GetIsVisible(DependencyObject d, out BaseValueSourceInternal source)
    {
        source = BaseValueSourceInternal.Local;
        return ((UIElement)d).IsVisible ? BooleanBoxes.TrueBox : BooleanBoxes.FalseBox;
    }

    public event DependencyPropertyChangedEventHandler IsVisibleChanged
    {
        add => EventHandlersStoreAdd(IsVisibleChangedKey, value);
        remove => EventHandlersStoreRemove(IsVisibleChangedKey, value);
    }

    internal void UpdateIsVisibleCache() // Called from PresentationSource
    {
        // IsVisible is a read-only property.  It derives its "base" value
        // from the Visibility property.
        var isVisible = Visibility == Visibility.Visible;

        // We must be false if our parent is false, but we can be
        // either true or false if our parent is true.
        //
        // Another way of saying this is that we can only be true
        // if our parent is true, but we can always be false.
        if (isVisible)
        {
            var constraintAllowsVisible = false;

            // Our parent can constrain us.  We can be plugged into either
            // a "visual" or "content" tree.  If we are plugged into a
            // "content" tree, the visual tree is just considered a
            // visual representation, and is normally composed of raw
            // visuals, not UIElements, so we prefer the content tree.
            //
            // The content tree uses the "logical" links.  But not all
            // "logical" links lead to a content tree.
            //
            // However, ContentElements don't understand IsVisible,
            // so we ignore them.
            //
            var parent = InputElement.GetContainingUIElement(_parent);

            if (parent != null)
            {
                constraintAllowsVisible = UIElementHelper.IsVisible(parent);
            }
            else
            {
                // We cannot be visible if we have no visual parent, unless:
                // 1) We are the root, connected to a PresentationHost.
                var presentationSource = PresentationSource.CriticalFromVisual(this);
                if (presentationSource != null) constraintAllowsVisible = true;
                // What if We are the root of a VisualBrush?  How can we tell?
            }

            if (!constraintAllowsVisible) isVisible = false;
        }

        if (isVisible != IsVisible)
        {
            // Our IsVisible force-inherited property has changed.  Update our
            // cache and raise a change notification.

            WriteFlag(CoreFlags.IsVisibleCache, isVisible);
            NotifyPropertyChange(new DependencyPropertyChangedEventArgs(IsVisibleProperty, _isVisibleMetadata,
                BooleanBoxes.Box(!isVisible), BooleanBoxes.Box(isVisible)));
        }
    }

    private static void OnIsVisibleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var uie = (UIElement)d;

        // Raise the public changed event.
        uie.RaiseDependencyPropertyChanged(IsVisibleChangedKey, e);

        // Invalidate the children so that they will inherit the new value.
        uie.InvalidateForceInheritPropertyOnChildren(e.Property);

        // The input manager needs to re-hittest because something changed
        // that is involved in the hit-testing we do, so a different result
        // could be returned.
        InputManager.SafeCurrentNotifyHitTestInvalidated();
    }

    public event DependencyPropertyChangedEventHandler FocusableChanged
    {
        add => EventHandlersStoreAdd(FocusableChangedKey, value);
        remove => EventHandlersStoreRemove(FocusableChangedKey, value);
    }

    private static void OnFocusableChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var uie = (UIElement)d;

        // Raise the public changed event.
        uie.RaiseDependencyPropertyChanged(FocusableChangedKey, e);
    }


    protected virtual AutomationPeer OnCreateAutomationPeer()
    {
        if (!AccessibilitySwitches.ItemsControlDoesNotSupportAutomation)
            AutomationNotSupportedByDefaultField.SetValue(this, true);
        return null;
    }

    // work around (ItemsControl.GroupStyle doesn't show items in groups in the UIAutomation tree)
    internal virtual AutomationPeer OnCreateAutomationPeerInternal()
    {
        return null;
    }

    internal AutomationPeer CreateAutomationPeer()
    {
        VerifyAccess(); //this will ensure the AP is created in the right context

        AutomationPeer ap = null;

        if (HasAutomationPeer)
        {
            ap = AutomationPeerField.GetValue(this);
        }
        else
        {
            if (!AccessibilitySwitches.ItemsControlDoesNotSupportAutomation)
            {
                // work around (ItemsControl.GroupStyle doesn't show items in groups in the UIAutomation tree)
                AutomationNotSupportedByDefaultField.ClearValue(this);
                ap = OnCreateAutomationPeer();

                // if this element returns an explicit peer (even null), use
                // it.  But if it returns null by reaching the default method
                // above, give it a second chance to create a peer.
                // [This whole dance, including the UncommonField, would be
                // unnecessary once ItemsControl implements its own override
                // of OnCreateAutomationPeer.]
                if (ap == null && !AutomationNotSupportedByDefaultField.GetValue(this))
                    ap = OnCreateAutomationPeerInternal();
            }
            else
            {
                ap = OnCreateAutomationPeer();
            }

            if (ap != null)
            {
                AutomationPeerField.SetValue(this, ap);
                HasAutomationPeer = true;
            }
        }

        return ap;
    }

    internal AutomationPeer GetAutomationPeer()
    {
        VerifyAccess();

        if (HasAutomationPeer)
            return AutomationPeerField.GetValue(this);

        return null;
    }

    internal AutomationPeer CreateGenericRootAutomationPeer()
    {
        VerifyAccess(); //this will ensure the AP is created in the right context

        AutomationPeer ap = null;

        // If some peer was already created, specific or generic - use it.
        if (HasAutomationPeer)
        {
            ap = AutomationPeerField.GetValue(this);
        }
        else
        {
            ap = new GenericRootAutomationPeer(this);

            AutomationPeerField.SetValue(this, ap);
            HasAutomationPeer = true;
        }

        return ap;
    }

    internal void SetPersistId(int value)
    {
        _persistId = value;
    }

    // Helper method to retrieve and fire Clr Event handlers for DependencyPropertyChanged event
    private void RaiseDependencyPropertyChanged(EventPrivateKey key, DependencyPropertyChangedEventArgs args)
    {
        var store = EventHandlersStore;
        if (store != null)
        {
            var handler = store.Get(key);
            if (handler != null) ((DependencyPropertyChangedEventHandler)handler)(this, args);
        }
    }


    // Also called by FrameworkContentElement
    internal static void SynchronizeForceInheritProperties(
        UIElement uiElement,
        ContentElement contentElement,
        UIElement3D uiElement3D,
        DependencyObject parent)
    {
        if (uiElement != null || uiElement3D != null)
        {
            var parentValue = (bool)parent.GetValue(IsEnabledProperty);
            if (!parentValue)
            {
                // For Read/Write force-inherited properties, use the standard coersion pattern.
                //
                // The IsEnabled property must be coerced false if the parent is false.
                if (uiElement != null)
                    uiElement.CoerceValue(IsEnabledProperty);
                else
                    uiElement3D.CoerceValue(IsEnabledProperty);
            }

            parentValue = (bool)parent.GetValue(IsHitTestVisibleProperty);
            if (!parentValue)
            {
                // For Read/Write force-inherited properties, use the standard coersion pattern.
                //
                // The IsHitTestVisible property must be coerced false if the parent is false.
                if (uiElement != null)
                    uiElement.CoerceValue(IsHitTestVisibleProperty);
                else
                    uiElement3D.CoerceValue(IsHitTestVisibleProperty);
            }

            parentValue = (bool)parent.GetValue(IsVisibleProperty);
            if (parentValue)
            {
                // For Read-Only force-inherited properties, use a private update method.
                //
                // The IsVisible property can only be true if the parent is true.
                if (uiElement != null)
                    uiElement.UpdateIsVisibleCache();
                else
                    uiElement3D.UpdateIsVisibleCache();
            }
        }
        else if (contentElement != null)
        {
            var parentValue = (bool)parent.GetValue(IsEnabledProperty);
            if (!parentValue)
                // The IsEnabled property must be coerced false if the parent is false.
                contentElement.CoerceValue(IsEnabledProperty);
        }
    }

    // This is called from the force-inherit property changed events.
    internal static void InvalidateForceInheritPropertyOnChildren(Visual v, DependencyProperty property)
    {
        var cChildren = v.InternalVisual2DOr3DChildrenCount;
        for (var iChild = 0; iChild < cChildren; iChild++)
        {
            var child = v.InternalGet2DOr3DVisualChild(iChild);

            if (child is Visual vChild)
            {
                if (vChild is UIElement element)
                {
                    if (property == IsVisibleProperty)
                        // For Read-Only force-inherited properties, use
                        // a private update method.
                        element.UpdateIsVisibleCache();
                    else
                        // For Read/Write force-inherited properties, use
                        // the standard coersion pattern.
                        element.CoerceValue(property);
                }
                else
                {
                    // We have to "walk through" non-UIElement visuals.
                    vChild.InvalidateForceInheritPropertyOnChildren(property);
                }
            }
            else
            {
                if (child is Visual3D v3DChild)
                {
                    if (v3DChild is UIElement3D element3D)
                    {
                        if (property == IsVisibleProperty)
                            // For Read-Only force-inherited properties, use
                            // a private update method.
                            element3D.UpdateIsVisibleCache();
                        else
                            // For Read/Write force-inherited properties, use
                            // the standard coersion pattern.
                            element3D.CoerceValue(property);
                    }
                    else
                    {
                        // We have to "walk through" non-UIElement visuals.
                        v3DChild.InvalidateForceInheritPropertyOnChildren(property);
                    }
                }
            }
        }
    }

    private static void OnIsManipulationEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if ((bool)e.NewValue)
            ((UIElement)d).CoerceStylusProperties();
        else
            Manipulation.TryCompleteManipulation((UIElement)d);
    }

    private void CoerceStylusProperties()
    {
        // When manipulation is enabled, disable Stylus.IsFlicksEnabled property.
        // This property, when active, produces visible effects that don't apply
        // and are distracting during a manipulation.
        //
        // Not using coercion to avoid adding the cost of doing the callback
        // on all elements, even when they don't need it.
        if (IsDefaultValue(this, Stylus.IsFlicksEnabledProperty))
            SetCurrentValueInternal(Stylus.IsFlicksEnabledProperty, BooleanBoxes.FalseBox);
    }

    private static bool IsDefaultValue(DependencyObject dependencyObject, DependencyProperty dependencyProperty)
    {
        var source = dependencyObject.GetValueSource(dependencyProperty, null, out var hasModifiers,
            out var isExpression, out var isAnimated, out var isCoerced, out var isCurrent);
        return source == BaseValueSourceInternal.Default && !isExpression && !isAnimated && !isCoerced;
    }

    [CustomCategory(nameof(SR.Touch_Category))]
    public event EventHandler<ManipulationStartingEventArgs> ManipulationStarting
    {
        add => AddHandler(ManipulationStartingEvent, value, false);
        remove => RemoveHandler(ManipulationStartingEvent, value);
    }

    private static void OnManipulationStartingThunk(object sender, ManipulationStartingEventArgs e)
    {
        ((UIElement)sender).OnManipulationStarting(e);
    }

    protected virtual void OnManipulationStarting(ManipulationStartingEventArgs e)
    {
    }

    [CustomCategory(nameof(SR.Touch_Category))]
    public event EventHandler<ManipulationStartedEventArgs> ManipulationStarted
    {
        add => AddHandler(ManipulationStartedEvent, value, false);
        remove => RemoveHandler(ManipulationStartedEvent, value);
    }

    private static void OnManipulationStartedThunk(object sender, ManipulationStartedEventArgs e)
    {
        ((UIElement)sender).OnManipulationStarted(e);
    }

    protected virtual void OnManipulationStarted(ManipulationStartedEventArgs e)
    {
    }

    [CustomCategory(nameof(SR.Touch_Category))]
    public event EventHandler<ManipulationDeltaEventArgs> ManipulationDelta
    {
        add => AddHandler(ManipulationDeltaEvent, value, false);
        remove => RemoveHandler(ManipulationDeltaEvent, value);
    }

    private static void OnManipulationDeltaThunk(object sender, ManipulationDeltaEventArgs e)
    {
        ((UIElement)sender).OnManipulationDelta(e);
    }

    protected virtual void OnManipulationDelta(ManipulationDeltaEventArgs e)
    {
    }

    [CustomCategory(nameof(SR.Touch_Category))]
    public event EventHandler<ManipulationInertiaStartingEventArgs> ManipulationInertiaStarting
    {
        add => AddHandler(ManipulationInertiaStartingEvent, value, false);
        remove => RemoveHandler(ManipulationInertiaStartingEvent, value);
    }

    private static void OnManipulationInertiaStartingThunk(object sender, ManipulationInertiaStartingEventArgs e)
    {
        ((UIElement)sender).OnManipulationInertiaStarting(e);
    }

    protected virtual void OnManipulationInertiaStarting(ManipulationInertiaStartingEventArgs e)
    {
    }

    [CustomCategory(nameof(SR.Touch_Category))]
    public event EventHandler<ManipulationBoundaryFeedbackEventArgs> ManipulationBoundaryFeedback
    {
        add => AddHandler(ManipulationBoundaryFeedbackEvent, value, false);
        remove => RemoveHandler(ManipulationBoundaryFeedbackEvent, value);
    }

    private static void OnManipulationBoundaryFeedbackThunk(object sender, ManipulationBoundaryFeedbackEventArgs e)
    {
        ((UIElement)sender).OnManipulationBoundaryFeedback(e);
    }

    protected virtual void OnManipulationBoundaryFeedback(ManipulationBoundaryFeedbackEventArgs e)
    {
    }

    [CustomCategory(nameof(SR.Touch_Category))]
    public event EventHandler<ManipulationCompletedEventArgs> ManipulationCompleted
    {
        add => AddHandler(ManipulationCompletedEvent, value, false);
        remove => RemoveHandler(ManipulationCompletedEvent, value);
    }

    private static void OnManipulationCompletedThunk(object sender, ManipulationCompletedEventArgs e)
    {
        ((UIElement)sender).OnManipulationCompleted(e);
    }

    protected virtual void OnManipulationCompleted(ManipulationCompletedEventArgs e)
    {
    }

    public bool CaptureTouch(TouchDevice touchDevice)
    {
        ArgumentNullException.ThrowIfNull(touchDevice);

        return touchDevice.Capture(this);
    }

    public bool ReleaseTouchCapture(TouchDevice touchDevice)
    {
        ArgumentNullException.ThrowIfNull(touchDevice);

        if (touchDevice.Captured == this)
        {
            touchDevice.Capture(null);
            return true;
        }

        return false;
    }

    public void ReleaseAllTouchCaptures()
    {
        TouchDevice.ReleaseAllCaptures(this);
    }

    private class InputHitTestResult
    {
        public DependencyObject Result => HitTestResult?.VisualHit;

        public HitTestResult HitTestResult { get; private set; }

        public HitTestResultBehavior InputHitTestResultCallback(HitTestResult result)
        {
            HitTestResult = result;
            return HitTestResultBehavior.Stop;
        }
    }
}

[Flags]
internal enum CoreFlags : uint
{
    None = 0x00000000,
    SnapsToDevicePixelsCache = 0x00000001,
    ClipToBoundsCache = 0x00000002,
    MeasureDirty = 0x00000004,
    ArrangeDirty = 0x00000008,
    MeasureInProgress = 0x00000010,
    ArrangeInProgress = 0x00000020,
    NeverMeasured = 0x00000040,
    NeverArranged = 0x00000080,
    MeasureDuringArrange = 0x00000100,
    IsCollapsed = 0x00000200,
    IsKeyboardFocusWithinCache = 0x00000400,
    IsKeyboardFocusWithinChanged = 0x00000800,
    IsMouseOverCache = 0x00001000,
    IsMouseOverChanged = 0x00002000,
    IsMouseCaptureWithinCache = 0x00004000,
    IsMouseCaptureWithinChanged = 0x00008000,
    IsStylusOverCache = 0x00010000,
    IsStylusOverChanged = 0x00020000,
    IsStylusCaptureWithinCache = 0x00040000,
    IsStylusCaptureWithinChanged = 0x00080000,
    HasAutomationPeer = 0x00100000,
    RenderingInvalidated = 0x00200000,
    IsVisibleCache = 0x00400000,
    AreTransformsClean = 0x00800000,
    IsOpacitySuppressed = 0x01000000,
    ExistsEventHandlersStore = 0x02000000,
    TouchesOverCache = 0x04000000,
    TouchesOverChanged = 0x08000000,
    TouchesCapturedWithinCache = 0x10000000,
    TouchesCapturedWithinChanged = 0x20000000,
    TouchLeaveCache = 0x40000000,
    TouchEnterCache = 0x80000000
}