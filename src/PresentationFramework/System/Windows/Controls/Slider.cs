// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;
using System.Globalization;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using MS.Internal;
using MS.Internal.Commands;
using MS.Internal.Telemetry.PresentationFramework;


// For typeconverter


namespace System.Windows.Controls;

[Localizability(LocalizationCategory.Ignore)]
[DefaultEvent("ValueChanged")]
[DefaultProperty("Value")]
[TemplatePart(Name = "PART_Track", Type = typeof(Track))]
[TemplatePart(Name = "PART_SelectionRange", Type = typeof(FrameworkElement))]
public class Slider : RangeBase
{
    private const string TrackName = "PART_Track";
    private const string SelectionRangeElementName = "PART_SelectionRange";
    private const string SelectedRangeElementName = "PART_SelectedRange";


    public static readonly DependencyProperty OrientationProperty =
        DependencyProperty.Register("Orientation", typeof(Orientation), typeof(Slider),
            new FrameworkPropertyMetadata(Orientation.Horizontal),
            ScrollBar.IsValidOrientation);


    public static readonly DependencyProperty IsDirectionReversedProperty
        = DependencyProperty.Register("IsDirectionReversed", typeof(bool), typeof(Slider),
            new FrameworkPropertyMetadata(false));

    public static readonly DependencyProperty DelayProperty =
        RepeatButton.DelayProperty.AddOwner(typeof(Slider),
            new FrameworkPropertyMetadata(RepeatButton.GetKeyboardDelay()));


    public static readonly DependencyProperty IntervalProperty =
        RepeatButton.IntervalProperty.AddOwner(typeof(Slider),
            new FrameworkPropertyMetadata(RepeatButton.GetKeyboardSpeed()));


    public static readonly DependencyProperty AutoToolTipPlacementProperty
        = DependencyProperty.Register("AutoToolTipPlacement", typeof(AutoToolTipPlacement), typeof(Slider),
            new FrameworkPropertyMetadata(AutoToolTipPlacement.None),
            IsValidAutoToolTipPlacement);


    public static readonly DependencyProperty AutoToolTipPrecisionProperty
        = DependencyProperty.Register("AutoToolTipPrecision", typeof(int), typeof(Slider),
            new FrameworkPropertyMetadata(0), IsValidAutoToolTipPrecision);


    /*
     * TickMark support
     *
     *   - double           TickFrequency
     *   - bool             IsSnapToTickEnabled
     *   - Enum             TickPlacement
     *   - DoubleCollection Ticks
     */
    public static readonly DependencyProperty IsSnapToTickEnabledProperty
        = DependencyProperty.Register("IsSnapToTickEnabled", typeof(bool), typeof(Slider),
            new FrameworkPropertyMetadata(false));

    public static readonly DependencyProperty TickPlacementProperty
        = DependencyProperty.Register("TickPlacement", typeof(TickPlacement), typeof(Slider),
            new FrameworkPropertyMetadata(TickPlacement.None),
            IsValidTickPlacement);

    public static readonly DependencyProperty TickFrequencyProperty
        = DependencyProperty.Register("TickFrequency", typeof(double), typeof(Slider),
            new FrameworkPropertyMetadata(1.0),
            IsValidDoubleValue);

    // Consider using List<double> instead of DoubleCollection, if we can get a better perf.

    public static readonly DependencyProperty TicksProperty
        = DependencyProperty.Register("Ticks", typeof(DoubleCollection), typeof(Slider),
            new FrameworkPropertyMetadata(new FreezableDefaultValueFactory(DoubleCollection.Empty)));

    /*
     * Selection support
     *
     *   - bool   IsSelectionRangeEnabled
     *   - double SelectionStart
     *   - double SelectionEnd
     */


    public static readonly DependencyProperty IsSelectionRangeEnabledProperty
        = DependencyProperty.Register("IsSelectionRangeEnabled", typeof(bool), typeof(Slider),
            new FrameworkPropertyMetadata(false));

    public static readonly DependencyProperty SelectionStartProperty
        = DependencyProperty.Register("SelectionStart", typeof(double), typeof(Slider),
            new FrameworkPropertyMetadata(0.0d,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnSelectionStartChanged,
                CoerceSelectionStart),
            IsValidDoubleValue);

    public static readonly DependencyProperty SelectionEndProperty
        = DependencyProperty.Register("SelectionEnd", typeof(double), typeof(Slider),
            new FrameworkPropertyMetadata(0.0d,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnSelectionEndChanged,
                CoerceSelectionEnd),
            IsValidDoubleValue);


    /*
     * Move-To-Point support
     *
     * Property
     *   - bool   IsMoveToPointEnabled
     *
     * Event Handlers
     *   - OnPreviewMouseLeftButtonDown
     *   - double SelectionEnd
     */

    public static readonly DependencyProperty IsMoveToPointEnabledProperty
        = DependencyProperty.Register("IsMoveToPointEnabled", typeof(bool), typeof(Slider),
            new FrameworkPropertyMetadata(false));

    private static readonly DependencyObjectType _dType;
    private ToolTip _autoToolTip;

    // Slider required parts
    private object _thumbOriginalToolTip;

    static Slider()
    {
        // Initialize CommandCollection & CommandLink(s)
        InitializeCommands();

        // Register all PropertyTypeMetadata
        MinimumProperty.OverrideMetadata(typeof(Slider),
            new FrameworkPropertyMetadata(0.0d, FrameworkPropertyMetadataOptions.AffectsMeasure));
        MaximumProperty.OverrideMetadata(typeof(Slider),
            new FrameworkPropertyMetadata(10.0d, FrameworkPropertyMetadataOptions.AffectsMeasure));
        ValueProperty.OverrideMetadata(typeof(Slider),
            new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsMeasure));

        // Register Event Handler for the Thumb
        EventManager.RegisterClassHandler(typeof(Slider), Thumb.DragStartedEvent,
            new DragStartedEventHandler(OnThumbDragStarted));
        EventManager.RegisterClassHandler(typeof(Slider), Thumb.DragDeltaEvent,
            new DragDeltaEventHandler(OnThumbDragDelta));
        EventManager.RegisterClassHandler(typeof(Slider), Thumb.DragCompletedEvent,
            new DragCompletedEventHandler(OnThumbDragCompleted));

        // Listen to MouseLeftButtonDown event to determine if slide should move focus to itself
        EventManager.RegisterClassHandler(typeof(Slider), Mouse.MouseDownEvent,
            new MouseButtonEventHandler(_OnMouseLeftButtonDown), true);

        DefaultStyleKeyProperty.OverrideMetadata(typeof(Slider), new FrameworkPropertyMetadata(typeof(Slider)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(Slider));

        ControlsTraceLogger.AddControl(TelemetryControls.Slider);
    }

    public static RoutedCommand IncreaseLarge { get; private set; }

    public static RoutedCommand DecreaseLarge { get; private set; }

    public static RoutedCommand IncreaseSmall { get; private set; }

    public static RoutedCommand DecreaseSmall { get; private set; }

    public static RoutedCommand MinimizeValue { get; private set; }

    public static RoutedCommand MaximizeValue { get; private set; }

    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    [Bindable(true)]
    [Category("Appearance")]
    public bool IsDirectionReversed
    {
        get => (bool)GetValue(IsDirectionReversedProperty);
        set => SetValue(IsDirectionReversedProperty, value);
    }

    [Bindable(true)]
    [Category("Behavior")]
    public int Delay
    {
        get => (int)GetValue(DelayProperty);
        set => SetValue(DelayProperty, value);
    }

    [Bindable(true)]
    [Category("Behavior")]
    public int Interval
    {
        get => (int)GetValue(IntervalProperty);
        set => SetValue(IntervalProperty, value);
    }

    [Bindable(true)]
    [Category("Behavior")]
    public AutoToolTipPlacement AutoToolTipPlacement
    {
        get => (AutoToolTipPlacement)GetValue(AutoToolTipPlacementProperty);
        set => SetValue(AutoToolTipPlacementProperty, value);
    }

    [Bindable(true)]
    [Category("Appearance")]
    public int AutoToolTipPrecision
    {
        get => (int)GetValue(AutoToolTipPrecisionProperty);
        set => SetValue(AutoToolTipPrecisionProperty, value);
    }

    [Bindable(true)]
    [Category("Behavior")]
    public bool IsSnapToTickEnabled
    {
        get => (bool)GetValue(IsSnapToTickEnabledProperty);
        set => SetValue(IsSnapToTickEnabledProperty, value);
    }

    [Bindable(true)]
    [Category("Appearance")]
    public TickPlacement TickPlacement
    {
        get => (TickPlacement)GetValue(TickPlacementProperty);
        set => SetValue(TickPlacementProperty, value);
    }

    [Bindable(true)]
    [Category("Appearance")]
    public double TickFrequency
    {
        get => (double)GetValue(TickFrequencyProperty);
        set => SetValue(TickFrequencyProperty, value);
    }

    [Bindable(true)]
    [Category("Appearance")]
    public DoubleCollection Ticks
    {
        get => (DoubleCollection)GetValue(TicksProperty);
        set => SetValue(TicksProperty, value);
    }

    [Bindable(true)]
    [Category("Appearance")]
    public bool IsSelectionRangeEnabled
    {
        get => (bool)GetValue(IsSelectionRangeEnabledProperty);
        set => SetValue(IsSelectionRangeEnabledProperty, value);
    }

    [Bindable(true)]
    [Category("Appearance")]
    public double SelectionStart
    {
        get => (double)GetValue(SelectionStartProperty);
        set => SetValue(SelectionStartProperty, value);
    }

    [Bindable(true)]
    [Category("Appearance")]
    public double SelectionEnd
    {
        get => (double)GetValue(SelectionEndProperty);
        set => SetValue(SelectionEndProperty, value);
    }

    [Bindable(true)]
    [Category("Behavior")]
    public bool IsMoveToPointEnabled
    {
        get => (bool)GetValue(IsMoveToPointEnabledProperty);
        set => SetValue(IsMoveToPointEnabledProperty, value);
    }

    internal Track Track { get; set; }


    internal FrameworkElement SelectionRangeElement { get; set; }

    internal FrameworkElement SelectedRangeElement { get; set; }


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;

    private static void InitializeCommands()
    {
        IncreaseLarge = new RoutedCommand("IncreaseLarge", typeof(Slider));
        DecreaseLarge = new RoutedCommand("DecreaseLarge", typeof(Slider));
        IncreaseSmall = new RoutedCommand("IncreaseSmall", typeof(Slider));
        DecreaseSmall = new RoutedCommand("DecreaseSmall", typeof(Slider));
        MinimizeValue = new RoutedCommand("MinimizeValue", typeof(Slider));
        MaximizeValue = new RoutedCommand("MaximizeValue", typeof(Slider));

        CommandHelpers.RegisterCommandHandler(typeof(Slider), IncreaseLarge, OnIncreaseLargeCommand,
            new SliderGesture(Key.PageUp, Key.PageDown, false));

        CommandHelpers.RegisterCommandHandler(typeof(Slider), DecreaseLarge, OnDecreaseLargeCommand,
            new SliderGesture(Key.PageDown, Key.PageUp, false));

        CommandHelpers.RegisterCommandHandler(typeof(Slider), IncreaseSmall, OnIncreaseSmallCommand,
            new SliderGesture(Key.Up, Key.Down, false),
            new SliderGesture(Key.Right, Key.Left, true));

        CommandHelpers.RegisterCommandHandler(typeof(Slider), DecreaseSmall, OnDecreaseSmallCommand,
            new SliderGesture(Key.Down, Key.Up, false),
            new SliderGesture(Key.Left, Key.Right, true));

        CommandHelpers.RegisterCommandHandler(typeof(Slider), MinimizeValue, OnMinimizeValueCommand,
            Key.Home);

        CommandHelpers.RegisterCommandHandler(typeof(Slider), MaximizeValue, OnMaximizeValueCommand,
            Key.End);
    }


    private static void OnIncreaseSmallCommand(object sender, ExecutedRoutedEventArgs e)
    {
        var slider = sender as Slider;
        slider?.OnIncreaseSmall();
    }

    private static void OnDecreaseSmallCommand(object sender, ExecutedRoutedEventArgs e)
    {
        var slider = sender as Slider;
        slider?.OnDecreaseSmall();
    }

    private static void OnMaximizeValueCommand(object sender, ExecutedRoutedEventArgs e)
    {
        var slider = sender as Slider;
        slider?.OnMaximizeValue();
    }

    private static void OnMinimizeValueCommand(object sender, ExecutedRoutedEventArgs e)
    {
        var slider = sender as Slider;
        slider?.OnMinimizeValue();
    }

    private static void OnIncreaseLargeCommand(object sender, ExecutedRoutedEventArgs e)
    {
        var slider = sender as Slider;
        slider?.OnIncreaseLarge();
    }

    private static void OnDecreaseLargeCommand(object sender, ExecutedRoutedEventArgs e)
    {
        var slider = sender as Slider;
        slider?.OnDecreaseLarge();
    }

    private static bool IsValidAutoToolTipPlacement(object o)
    {
        var placement = (AutoToolTipPlacement)o;
        return placement is AutoToolTipPlacement.None or
            AutoToolTipPlacement.TopLeft or
            AutoToolTipPlacement.BottomRight;
    }

    private static bool IsValidAutoToolTipPrecision(object o)
    {
        return (int)o >= 0;
    }

    private static bool IsValidTickPlacement(object o)
    {
        var value = (TickPlacement)o;
        return value is TickPlacement.None or
            TickPlacement.TopLeft or
            TickPlacement.BottomRight or
            TickPlacement.Both;
    }

    private static void OnSelectionStartChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (Slider)d;
        var oldValue = (double)e.OldValue;
        var newValue = (double)e.NewValue;

        ctrl.CoerceValue(SelectionEndProperty);
        ctrl.UpdateSelectionRangeElementPositionAndSize();
    }

    private static object CoerceSelectionStart(DependencyObject d, object value)
    {
        var slider = (Slider)d;
        var selection = (double)value;

        var min = slider.Minimum;
        var max = slider.Maximum;

        if (selection < min) return min;
        if (selection > max) return max;
        return value;
    }

    private static void OnSelectionEndChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (Slider)d;
        ctrl.UpdateSelectionRangeElementPositionAndSize();
    }

    private static object CoerceSelectionEnd(DependencyObject d, object value)
    {
        var slider = (Slider)d;
        var selection = (double)value;

        var min = slider.SelectionStart;
        var max = slider.Maximum;

        if (selection < min) return min;
        if (selection > max) return max;
        return value;
    }

    private static object OnGetSelectionEnd(DependencyObject d)
    {
        return ((Slider)d).SelectionEnd;
    }

    protected override void OnMinimumChanged(double oldMinimum, double newMinimum)
    {
        CoerceValue(SelectionStartProperty);
    }

    protected override void OnMaximumChanged(double oldMaximum, double newMaximum)
    {
        CoerceValue(SelectionStartProperty);
        CoerceValue(SelectionEndProperty);
    }

    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (IsMoveToPointEnabled && Track != null && Track.Thumb != null && !Track.Thumb.IsMouseOver)
        {
            // Move Thumb to the Mouse location

            var pt = e.MouseDevice.GetPosition(Track);

            var newValue = Track.ValueFromPoint(pt);
            if (Shape.IsDoubleFinite(newValue)) UpdateValue(newValue);
            e.Handled = true;
        }

        base.OnPreviewMouseLeftButtonDown(e);
    }


    private static void OnThumbDragStarted(object sender, DragStartedEventArgs e)
    {
        var slider = sender as Slider;
        slider.OnThumbDragStarted(e);
    }

    private static void OnThumbDragDelta(object sender, DragDeltaEventArgs e)
    {
        var slider = sender as Slider;

        slider.OnThumbDragDelta(e);
    }

    private static void OnThumbDragCompleted(object sender, DragCompletedEventArgs e)
    {
        var slider = sender as Slider;
        slider.OnThumbDragCompleted(e);
    }

    protected virtual void OnThumbDragStarted(DragStartedEventArgs e)
    {
        // Show AutoToolTip if needed.

        if (e.OriginalSource is not Thumb thumb || AutoToolTipPlacement == AutoToolTipPlacement.None) return;

        // Save original tooltip
        _thumbOriginalToolTip = thumb.ToolTip;

        _autoToolTip ??= new ToolTip
        {
            Placement = PlacementMode.Custom,
            PlacementTarget = thumb,
            CustomPopupPlacementCallback = AutoToolTipCustomPlacementCallback
        };

        thumb.ToolTip = _autoToolTip;
        _autoToolTip.Content = GetAutoToolTipNumber();
        _autoToolTip.IsOpen = true;
        ((Popup)_autoToolTip.Parent).Reposition();
    }

    protected virtual void OnThumbDragDelta(DragDeltaEventArgs e)
    {
        var thumb = e.OriginalSource as Thumb;
        // Convert to Track's co-ordinate
        if (Track != null && thumb == Track.Thumb)
        {
            var newValue = Value + Track.ValueFromDistance(e.HorizontalChange, e.VerticalChange);
            if (Shape.IsDoubleFinite(newValue)) UpdateValue(newValue);

            // Show AutoToolTip if needed
            if (AutoToolTipPlacement != AutoToolTipPlacement.None)
            {
                _autoToolTip ??= new ToolTip();

                _autoToolTip.Content = GetAutoToolTipNumber();

                if (thumb.ToolTip != _autoToolTip) thumb.ToolTip = _autoToolTip;

                if (!_autoToolTip.IsOpen) _autoToolTip.IsOpen = true;
                ((Popup)_autoToolTip.Parent).Reposition();
            }
        }
    }

    private string GetAutoToolTipNumber()
    {
        var format = (NumberFormatInfo)NumberFormatInfo.CurrentInfo.Clone();
        format.NumberDecimalDigits = AutoToolTipPrecision;
        return Value.ToString("N", format);
    }

    protected virtual void OnThumbDragCompleted(DragCompletedEventArgs e)
    {
        // Show AutoToolTip if needed.

        if (e.OriginalSource is not Thumb thumb || AutoToolTipPlacement == AutoToolTipPlacement.None) return;

        _autoToolTip?.IsOpen = false;

        thumb.ToolTip = _thumbOriginalToolTip;
    }


    private CustomPopupPlacement[] AutoToolTipCustomPlacementCallback(Size popupSize, Size targetSize, Point offset)
    {
        switch (AutoToolTipPlacement)
        {
            case AutoToolTipPlacement.TopLeft:
                if (Orientation == Orientation.Horizontal)
                    // Place popup at top of thumb
                    return
                    [
                        new CustomPopupPlacement(
                            new Point((targetSize.Width - popupSize.Width) * 0.5, -popupSize.Height),
                            PopupPrimaryAxis.Horizontal)
                    ];

                // Place popup at left of thumb
                return
                [
                    new CustomPopupPlacement(
                        new Point(-popupSize.Width, (targetSize.Height - popupSize.Height) * 0.5),
                        PopupPrimaryAxis.Vertical)
                ];

            case AutoToolTipPlacement.BottomRight:
                if (Orientation == Orientation.Horizontal)
                    // Place popup at bottom of thumb
                    return
                    [
                        new CustomPopupPlacement(
                            new Point((targetSize.Width - popupSize.Width) * 0.5, targetSize.Height),
                            PopupPrimaryAxis.Horizontal)
                    ];

                // Place popup at right of thumb
                return
                [
                    new CustomPopupPlacement(
                        new Point(targetSize.Width, (targetSize.Height - popupSize.Height) * 0.5),
                        PopupPrimaryAxis.Vertical)
                ];

            default:
                return [];
        }
    }


    private void UpdateSelectionRangeElementPositionAndSize()
    {
        Size trackSize = new(0d, 0d);
        Size thumbSize = new(0d, 0d);

        if (Track == null || DoubleUtil.LessThan(SelectionEnd, SelectionStart)) return;

        trackSize = Track.RenderSize;
        thumbSize = Track.Thumb != null ? Track.Thumb.RenderSize : new Size(0d, 0d);

        var range = Maximum - Minimum;
        double valueToSize;


        if (SelectionRangeElement is not FrameworkElement rangeElement) return;

        if (Orientation == Orientation.Horizontal)
        {
            // Calculate part size for HorizontalSlider
            if (DoubleUtil.AreClose(range, 0d) || DoubleUtil.AreClose(trackSize.Width, thumbSize.Width))
                valueToSize = 0d;
            else
                valueToSize = Math.Max(0.0, (trackSize.Width - thumbSize.Width) / range);

            rangeElement.Width = (SelectionEnd - SelectionStart) * valueToSize;
            if (IsDirectionReversed)
                Canvas.SetLeft(rangeElement, thumbSize.Width * 0.5 + Math.Max(Maximum - SelectionEnd, 0) * valueToSize);
            else
                Canvas.SetLeft(rangeElement,
                    thumbSize.Width * 0.5 + Math.Max(SelectionStart - Minimum, 0) * valueToSize);
        }
        else
        {
            // Calculate part size for VerticalSlider
            if (DoubleUtil.AreClose(range, 0d) || DoubleUtil.AreClose(trackSize.Height, thumbSize.Height))
                valueToSize = 0d;
            else
                valueToSize = Math.Max(0.0, (trackSize.Height - thumbSize.Height) / range);

            rangeElement.Height = (SelectionEnd - SelectionStart) * valueToSize;
            if (IsDirectionReversed)
                Canvas.SetTop(rangeElement,
                    thumbSize.Height * 0.5 + Math.Max(SelectionStart - Minimum, 0) * valueToSize);
            else
                Canvas.SetTop(rangeElement, thumbSize.Height * 0.5 + Math.Max(Maximum - SelectionEnd, 0) * valueToSize);
        }
    }

    private void UpdateSelectedRangeElementSize()
    {
        if (Track == null) return;


        if (SelectedRangeElement is not FrameworkElement rangeElement) return;

        var trackSize = Track.RenderSize;
        var thumbSize = Track.Thumb != null ? Track.Thumb.RenderSize : new Size(0d, 0d);
        var range = Maximum - Minimum;
        double valueToSize;

        if (Orientation == Orientation.Horizontal)
        {
            // Calculate part size for HorizontalSlider
            if (DoubleUtil.AreClose(range, 0d) || DoubleUtil.AreClose(trackSize.Width, thumbSize.Width))
                valueToSize = 0d;
            else
                valueToSize = Math.Max(0.0, (trackSize.Width - thumbSize.Width) / range);

            rangeElement.Width = (Value - Minimum) * valueToSize;

            if (IsDirectionReversed)
                // Canvas.SetLeft(rangeElement, (thumbSize.Width * 0.5) + (Maximum - Value) * valueToSize);
                Canvas.SetRight(rangeElement, thumbSize.Width * 0.5);
            else
                Canvas.SetLeft(rangeElement, thumbSize.Width * 0.5);
        }
        else
        {
            // Calculate part size for VerticalSlider
            if (DoubleUtil.AreClose(range, 0d) || DoubleUtil.AreClose(trackSize.Height, thumbSize.Height))
                valueToSize = 0d;
            else
                valueToSize = Math.Max(0.0, (trackSize.Height - thumbSize.Height) / range);

            rangeElement.Height = (Value - Minimum) * valueToSize;

            if (IsDirectionReversed)
                Canvas.SetTop(rangeElement, thumbSize.Height * 0.5);
            else
                Canvas.SetBottom(rangeElement, thumbSize.Height * 0.5);
        }
    }

    private double SnapToTick(double value)
    {
        if (IsSnapToTickEnabled)
        {
            var previous = Minimum;
            var next = Maximum;

            // This property is rarely set so let's try to avoid the GetValue
            // caching of the mutable default value
            DoubleCollection ticks = null;
            if (GetValueSource(TicksProperty, null, out var hasModifiers)
                != BaseValueSourceInternal.Default || hasModifiers)
                ticks = Ticks;

            // If ticks collection is available, use it.
            // Note that ticks may be unsorted.
            if (ticks != null && ticks.Count > 0)
            {
                for (var i = 0; i < ticks.Count; i++)
                {
                    var tick = ticks[i];
                    if (DoubleUtil.AreClose(tick, value)) return value;

                    if (DoubleUtil.LessThan(tick, value) && DoubleUtil.GreaterThan(tick, previous))
                        previous = tick;
                    else if (DoubleUtil.GreaterThan(tick, value) && DoubleUtil.LessThan(tick, next)) next = tick;
                }
            }
            else if (DoubleUtil.GreaterThanZero(TickFrequency))
            {
                previous = Minimum + Math.Round((value - Minimum) / TickFrequency) * TickFrequency;
                next = Math.Min(Maximum, previous + TickFrequency);
            }

            // Choose the closest value between previous and next. If tie, snap to 'next'.
            value = DoubleUtil.GreaterThanOrClose(value, (previous + next) * 0.5) ? next : previous;
        }

        return value;
    }

    // Sets Value = SnapToTick(value+direction), unless the result of SnapToTick is Value,
    // then it searches for the next tick greater(if direction is positive) than value
    // and sets Value to that tick
    private void MoveToNextTick(double direction)
    {
        if (direction != 0.0)
        {
            var value = Value;

            // Find the next value by snapping
            var next = SnapToTick(Math.Max(Minimum, Math.Min(Maximum, value + direction)));

            var greaterThan = direction > 0; //search for the next tick greater than value?

            // If the snapping brought us back to value, find the next tick point
            if (next == value
                && !(greaterThan && value == Maximum) // Stop if searching up if already at Max
                && !(!greaterThan && value == Minimum)) // Stop if searching down if already at Min
            {
                // This property is rarely set so let's try to avoid the GetValue
                // caching of the mutable default value
                DoubleCollection ticks = null;
                if (GetValueSource(TicksProperty, null, out var hasModifiers)
                    != BaseValueSourceInternal.Default || hasModifiers)
                    ticks = Ticks;

                // If ticks collection is available, use it.
                // Note that ticks may be unsorted.
                if (ticks != null && ticks.Count > 0)
                {
                    for (var i = 0; i < ticks.Count; i++)
                    {
                        var tick = ticks[i];

                        // Find the smallest tick greater than value or the largest tick less than value
                        if ((greaterThan && DoubleUtil.GreaterThan(tick, value) &&
                             (DoubleUtil.LessThan(tick, next) || next == value))
                            || (!greaterThan && DoubleUtil.LessThan(tick, value) &&
                                (DoubleUtil.GreaterThan(tick, next) || next == value)))
                            next = tick;
                    }
                }
                else if (DoubleUtil.GreaterThanZero(TickFrequency))
                {
                    // Find the current tick we are at
                    var tickNumber = Math.Round((value - Minimum) / TickFrequency);

                    if (greaterThan)
                        tickNumber += 1.0;
                    else
                        tickNumber -= 1.0;

                    next = Minimum + tickNumber * TickFrequency;
                }
            }


            // Update if we've found a better value
            if (next != value) SetCurrentValueInternal(ValueProperty, next);
        }
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new SliderAutomationPeer(this);
    }

    private static void _OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left) return;

        var slider = (Slider)sender;

        // When someone click on the Slider's part, and it's not focusable
        // Slider need to take the focus in order to process keyboard correctly
        if (!slider.IsKeyboardFocusWithin) e.Handled = slider.Focus() || e.Handled;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var size = base.ArrangeOverride(finalSize);

        UpdateSelectionRangeElementPositionAndSize();
        UpdateSelectedRangeElementSize();

        return size;
    }

    protected override void OnValueChanged(double oldValue, double newValue)
    {
        base.OnValueChanged(oldValue, newValue);
        UpdateSelectionRangeElementPositionAndSize();
        UpdateSelectedRangeElementSize();
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        SelectionRangeElement = GetTemplateChild(SelectionRangeElementName) as FrameworkElement;
        SelectedRangeElement = GetTemplateChild(SelectedRangeElementName) as FrameworkElement;
        Track = GetTemplateChild(TrackName) as Track;

        _autoToolTip?.PlacementTarget = Track?.Thumb;
    }


    protected virtual void OnIncreaseLarge()
    {
        MoveToNextTick(LargeChange);
    }

    protected virtual void OnDecreaseLarge()
    {
        MoveToNextTick(-LargeChange);
    }

    protected virtual void OnIncreaseSmall()
    {
        MoveToNextTick(SmallChange);
    }

    protected virtual void OnDecreaseSmall()
    {
        MoveToNextTick(-SmallChange);
    }

    protected virtual void OnMaximizeValue()
    {
        SetCurrentValueInternal(ValueProperty, Maximum);
    }

    protected virtual void OnMinimizeValue()
    {
        SetCurrentValueInternal(ValueProperty, Minimum);
    }


    private void UpdateValue(double value)
    {
        var snappedValue = SnapToTick(value);

        if (snappedValue != Value)
            SetCurrentValueInternal(ValueProperty, Math.Max(Minimum, Math.Min(Maximum, snappedValue)));
    }

    private static bool IsValidDoubleValue(object value)
    {
        var d = (double)value;

        return !(double.IsNaN(d) || double.IsInfinity(d));
    }

    private class SliderGesture : InputGesture
    {
        private readonly bool _forHorizontal;
        private readonly Key _inverted;

        private readonly Key _normal;

        public SliderGesture(Key normal, Key inverted, bool forHorizontal)
        {
            _normal = normal;
            _inverted = inverted;
            _forHorizontal = forHorizontal;
        }

        public override bool Matches(object targetElement, InputEventArgs inputEventArgs)
        {
            if (inputEventArgs is KeyEventArgs keyEventArgs && targetElement is Slider slider &&
                Keyboard.Modifiers == ModifierKeys.None)
            {
                if ((int)_normal == (int)keyEventArgs.RealKey) return !IsInverted(slider);
                if ((int)_inverted == (int)keyEventArgs.RealKey) return IsInverted(slider);
            }

            return false;
        }

        private bool IsInverted(Slider slider)
        {
            if (_forHorizontal)
                return slider.IsDirectionReversed != (slider.FlowDirection == FlowDirection.RightToLeft);

            return slider.IsDirectionReversed;
        }
    }
}