// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Shapes;
using MS.Internal;
using MS.Internal.Commands;
using MS.Internal.KnownBoxes;
using MS.Internal.Telemetry.PresentationFramework;

namespace System.Windows.Controls.Primitives;

[Localizability(LocalizationCategory.NeverLocalize)]
[TemplatePart(Name = "PART_Track", Type = typeof(Track))]
public class ScrollBar : RangeBase
{
    // Maximum distance you can drag from thumb before it snaps back
    private const double MaxPerpendicularDelta = 150;
    private const string TrackName = "PART_Track";

    public static readonly RoutedEvent ScrollEvent = EventManager.RegisterRoutedEvent("Scroll", RoutingStrategy.Bubble,
        typeof(ScrollEventHandler), typeof(ScrollBar));

    public static readonly DependencyProperty OrientationProperty
        = DependencyProperty.Register("Orientation", typeof(Orientation), typeof(ScrollBar),
            new FrameworkPropertyMetadata(Orientation.Vertical),
            IsValidOrientation);


    public static readonly DependencyProperty ViewportSizeProperty
        = DependencyProperty.Register("ViewportSize", typeof(double), typeof(ScrollBar),
            new FrameworkPropertyMetadata(0.0d),
            Shape.IsDoubleFiniteNonNegative);


    public static readonly RoutedCommand LineUpCommand = new("LineUp", typeof(ScrollBar));
    public static readonly RoutedCommand LineDownCommand = new("LineDown", typeof(ScrollBar));
    public static readonly RoutedCommand LineLeftCommand = new("LineLeft", typeof(ScrollBar));
    public static readonly RoutedCommand LineRightCommand = new("LineRight", typeof(ScrollBar));
    public static readonly RoutedCommand PageUpCommand = new("PageUp", typeof(ScrollBar));
    public static readonly RoutedCommand PageDownCommand = new("PageDown", typeof(ScrollBar));
    public static readonly RoutedCommand PageLeftCommand = new("PageLeft", typeof(ScrollBar));
    public static readonly RoutedCommand PageRightCommand = new("PageRight", typeof(ScrollBar));
    public static readonly RoutedCommand ScrollToEndCommand = new("ScrollToEnd", typeof(ScrollBar));
    public static readonly RoutedCommand ScrollToHomeCommand = new("ScrollToHome", typeof(ScrollBar));
    public static readonly RoutedCommand ScrollToRightEndCommand = new("ScrollToRightEnd", typeof(ScrollBar));
    public static readonly RoutedCommand ScrollToLeftEndCommand = new("ScrollToLeftEnd", typeof(ScrollBar));
    public static readonly RoutedCommand ScrollToTopCommand = new("ScrollToTop", typeof(ScrollBar));
    public static readonly RoutedCommand ScrollToBottomCommand = new("ScrollToBottom", typeof(ScrollBar));

    public static readonly RoutedCommand ScrollToHorizontalOffsetCommand =
        new("ScrollToHorizontalOffset", typeof(ScrollBar));

    public static readonly RoutedCommand ScrollToVerticalOffsetCommand =
        new("ScrollToVerticalOffset", typeof(ScrollBar));

    public static readonly RoutedCommand DeferScrollToHorizontalOffsetCommand =
        new("DeferScrollToToHorizontalOffset", typeof(ScrollBar));

    public static readonly RoutedCommand DeferScrollToVerticalOffsetCommand =
        new("DeferScrollToVerticalOffset", typeof(ScrollBar));

    public static readonly RoutedCommand ScrollHereCommand = new("ScrollHere", typeof(ScrollBar));

    private static readonly DependencyObjectType _dType;

    private bool _canScroll = true; // Maximum > Minimum by default
    private bool _hasScrolled; // Has the thumb been dragged

    private Point _latestRightButtonClickPoint = new(-1, -1);
    private bool _openingContextMenu;
    private double _previousValue;
    private Vector _thumbOffset;


    static ScrollBar()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ScrollBar), new FrameworkPropertyMetadata(typeof(ScrollBar)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(ScrollBar));

        var onScrollCommand = new ExecutedRoutedEventHandler(OnScrollCommand);
        var onQueryScrollCommand = new CanExecuteRoutedEventHandler(OnQueryScrollCommand);

        FocusableProperty.OverrideMetadata(typeof(ScrollBar), new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

        // Register Event Handler for the Thumb
        EventManager.RegisterClassHandler(typeof(ScrollBar), Thumb.DragStartedEvent,
            new DragStartedEventHandler(OnThumbDragStarted));
        EventManager.RegisterClassHandler(typeof(ScrollBar), Thumb.DragDeltaEvent,
            new DragDeltaEventHandler(OnThumbDragDelta));
        EventManager.RegisterClassHandler(typeof(ScrollBar), Thumb.DragCompletedEvent,
            new DragCompletedEventHandler(OnThumbDragCompleted));

        // ScrollBar has common handler for ScrollHere command.
        CommandHelpers.RegisterCommandHandler(typeof(ScrollBar), ScrollHereCommand, onScrollCommand,
            OnQueryScrollHereCommand);
        // Vertical Commands
        CommandHelpers.RegisterCommandHandler(typeof(ScrollBar), LineUpCommand, onScrollCommand, onQueryScrollCommand,
            Key.Up);
        CommandHelpers.RegisterCommandHandler(typeof(ScrollBar), LineDownCommand, onScrollCommand, onQueryScrollCommand,
            Key.Down);
        CommandHelpers.RegisterCommandHandler(typeof(ScrollBar), PageUpCommand, onScrollCommand, onQueryScrollCommand,
            Key.PageUp);
        CommandHelpers.RegisterCommandHandler(typeof(ScrollBar), PageDownCommand, onScrollCommand, onQueryScrollCommand,
            Key.PageDown);
        CommandHelpers.RegisterCommandHandler(typeof(ScrollBar), ScrollToTopCommand, onScrollCommand,
            onQueryScrollCommand, new KeyGesture(Key.Home, ModifierKeys.Control));
        CommandHelpers.RegisterCommandHandler(typeof(ScrollBar), ScrollToBottomCommand, onScrollCommand,
            onQueryScrollCommand, new KeyGesture(Key.End, ModifierKeys.Control));
        // Horizontal Commands
        CommandHelpers.RegisterCommandHandler(typeof(ScrollBar), LineLeftCommand, onScrollCommand, onQueryScrollCommand,
            Key.Left);
        CommandHelpers.RegisterCommandHandler(typeof(ScrollBar), LineRightCommand, onScrollCommand,
            onQueryScrollCommand, Key.Right);
        CommandHelpers.RegisterCommandHandler(typeof(ScrollBar), PageLeftCommand, onScrollCommand,
            onQueryScrollCommand);
        CommandHelpers.RegisterCommandHandler(typeof(ScrollBar), PageRightCommand, onScrollCommand,
            onQueryScrollCommand);
        CommandHelpers.RegisterCommandHandler(typeof(ScrollBar), ScrollToLeftEndCommand, onScrollCommand,
            onQueryScrollCommand, Key.Home);
        CommandHelpers.RegisterCommandHandler(typeof(ScrollBar), ScrollToRightEndCommand, onScrollCommand,
            onQueryScrollCommand, Key.End);

        MaximumProperty.OverrideMetadata(typeof(ScrollBar), new FrameworkPropertyMetadata(ViewChanged));
        MinimumProperty.OverrideMetadata(typeof(ScrollBar), new FrameworkPropertyMetadata(ViewChanged));

        ContextMenuProperty.OverrideMetadata(typeof(ScrollBar), new FrameworkPropertyMetadata(null, CoerceContextMenu));

        ControlsTraceLogger.AddControl(TelemetryControls.ScrollBar);
    }

    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double ViewportSize
    {
        get => (double)GetValue(ViewportSizeProperty);
        set => SetValue(ViewportSizeProperty, value);
    }


    public Track Track { get; private set; }


    protected override bool IsEnabledCore => base.IsEnabledCore && _canScroll;

    private IInputElement CommandTarget
    {
        get
        {
            var target = TemplatedParent as IInputElement;
            target ??= this;

            return target;
        }
    }

    // Is the scrollbar outside of a scrollviewer?
    internal bool IsStandalone { get; set; } = true;


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;

    private static ContextMenu VerticalContextMenu
    {
        get
        {
            ContextMenu verticalContextMenu = new();
            verticalContextMenu.Items.Add(CreateMenuItem(nameof(SR.ScrollBar_ContextMenu_ScrollHere), "ScrollHere",
                ScrollHereCommand));
            verticalContextMenu.Items.Add(new Separator());
            verticalContextMenu.Items.Add(CreateMenuItem(nameof(SR.ScrollBar_ContextMenu_Top), "Top",
                ScrollToTopCommand));
            verticalContextMenu.Items.Add(CreateMenuItem(nameof(SR.ScrollBar_ContextMenu_Bottom), "Bottom",
                ScrollToBottomCommand));
            verticalContextMenu.Items.Add(new Separator());
            verticalContextMenu.Items.Add(CreateMenuItem(nameof(SR.ScrollBar_ContextMenu_PageUp), "PageUp",
                PageUpCommand));
            verticalContextMenu.Items.Add(CreateMenuItem(nameof(SR.ScrollBar_ContextMenu_PageDown), "PageDown",
                PageDownCommand));
            verticalContextMenu.Items.Add(new Separator());
            verticalContextMenu.Items.Add(CreateMenuItem(nameof(SR.ScrollBar_ContextMenu_ScrollUp), "ScrollUp",
                LineUpCommand));
            verticalContextMenu.Items.Add(CreateMenuItem(nameof(SR.ScrollBar_ContextMenu_ScrollDown), "ScrollDown",
                LineDownCommand));
            return verticalContextMenu;
        }
    }

    // LeftToRight menu
    private static ContextMenu HorizontalContextMenuLTR
    {
        get
        {
            ContextMenu horizontalContextMenuLeftToRight = new();
            horizontalContextMenuLeftToRight.Items.Add(CreateMenuItem(nameof(SR.ScrollBar_ContextMenu_ScrollHere),
                "ScrollHere", ScrollHereCommand));
            horizontalContextMenuLeftToRight.Items.Add(new Separator());
            horizontalContextMenuLeftToRight.Items.Add(CreateMenuItem(nameof(SR.ScrollBar_ContextMenu_LeftEdge),
                "LeftEdge", ScrollToLeftEndCommand));
            horizontalContextMenuLeftToRight.Items.Add(CreateMenuItem(nameof(SR.ScrollBar_ContextMenu_RightEdge),
                "RightEdge", ScrollToRightEndCommand));
            horizontalContextMenuLeftToRight.Items.Add(new Separator());
            horizontalContextMenuLeftToRight.Items.Add(CreateMenuItem(nameof(SR.ScrollBar_ContextMenu_PageLeft),
                "PageLeft", PageLeftCommand));
            horizontalContextMenuLeftToRight.Items.Add(CreateMenuItem(nameof(SR.ScrollBar_ContextMenu_PageRight),
                "PageRight", PageRightCommand));
            horizontalContextMenuLeftToRight.Items.Add(new Separator());
            horizontalContextMenuLeftToRight.Items.Add(CreateMenuItem(nameof(SR.ScrollBar_ContextMenu_ScrollLeft),
                "ScrollLeft", LineLeftCommand));
            horizontalContextMenuLeftToRight.Items.Add(CreateMenuItem(nameof(SR.ScrollBar_ContextMenu_ScrollRight),
                "ScrollRight", LineRightCommand));
            return horizontalContextMenuLeftToRight;
        }
    }

    // RightToLeft menu
    private static ContextMenu HorizontalContextMenuRTL
    {
        get
        {
            ContextMenu horizontalContextMenuRightToLeft = new();
            horizontalContextMenuRightToLeft.Items.Add(CreateMenuItem(nameof(SR.ScrollBar_ContextMenu_ScrollHere),
                "ScrollHere", ScrollHereCommand));
            horizontalContextMenuRightToLeft.Items.Add(new Separator());
            horizontalContextMenuRightToLeft.Items.Add(CreateMenuItem(nameof(SR.ScrollBar_ContextMenu_LeftEdge),
                "LeftEdge", ScrollToRightEndCommand));
            horizontalContextMenuRightToLeft.Items.Add(CreateMenuItem(nameof(SR.ScrollBar_ContextMenu_RightEdge),
                "RightEdge", ScrollToLeftEndCommand));
            horizontalContextMenuRightToLeft.Items.Add(new Separator());
            horizontalContextMenuRightToLeft.Items.Add(CreateMenuItem(nameof(SR.ScrollBar_ContextMenu_PageLeft),
                "PageLeft", PageRightCommand));
            horizontalContextMenuRightToLeft.Items.Add(CreateMenuItem(nameof(SR.ScrollBar_ContextMenu_PageRight),
                "PageRight", PageLeftCommand));
            horizontalContextMenuRightToLeft.Items.Add(new Separator());
            horizontalContextMenuRightToLeft.Items.Add(CreateMenuItem(nameof(SR.ScrollBar_ContextMenu_ScrollLeft),
                "ScrollLeft", LineRightCommand));
            horizontalContextMenuRightToLeft.Items.Add(CreateMenuItem(nameof(SR.ScrollBar_ContextMenu_ScrollRight),
                "ScrollRight", LineLeftCommand));
            return horizontalContextMenuRightToLeft;
        }
    }

    //
    //  This property
    //  1. Finds the correct initial size for the _effectiveValues store on the current DependencyObject
    //  2. This is a performance optimization
    //
    internal override int EffectiveValuesInitialSize => 42;

    [Category("Behavior")]
    public event ScrollEventHandler Scroll
    {
        add => AddHandler(ScrollEvent, value);
        remove => RemoveHandler(ScrollEvent, value);
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new ScrollBarAutomationPeer(this);
    }

    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        _thumbOffset = new Vector();
        if (Track != null &&
            Track.IsMouseOver &&
            (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift)
        {
            // Move Thumb to the Mouse location
            var pt = e.MouseDevice.GetPosition(Track);
            var newValue = Track.ValueFromPoint(pt);
            if (Shape.IsDoubleFinite(newValue)) ChangeValue(newValue, false /* defer */);

            if (Track.Thumb != null && Track.Thumb.IsMouseOver)
            {
                var thumbPoint = e.MouseDevice.GetPosition(Track.Thumb);
                _thumbOffset = thumbPoint - new Point(Track.Thumb.ActualWidth * 0.5, Track.Thumb.ActualHeight * 0.5);
            }
            else
            {
                e.Handled = true;
            }
        }

        base.OnPreviewMouseLeftButtonDown(e);
    }

    protected override void OnPreviewMouseRightButtonUp(MouseButtonEventArgs e)
    {
        if (Track != null)
            // Remember the mouse point (relative to Track's co-ordinate).
            _latestRightButtonClickPoint = e.MouseDevice.GetPosition(Track);
        else
            // Clear the mouse point
            _latestRightButtonClickPoint = new Point(-1, -1);

        base.OnPreviewMouseRightButtonUp(e);
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        Track = GetTemplateChild(TrackName) as Track;
    }


    private static void OnThumbDragStarted(object sender, DragStartedEventArgs e)
    {
        if (sender is not ScrollBar scrollBar) return;

        scrollBar._hasScrolled = false;
        scrollBar._previousValue = scrollBar.Value;
    }

    // Event handler to listen to thumb events.
    private static void OnThumbDragDelta(object sender, DragDeltaEventArgs e)
    {
        if (sender is not ScrollBar scrollBar) return;

        scrollBar.UpdateValue(e.HorizontalChange + scrollBar._thumbOffset.X,
            e.VerticalChange + scrollBar._thumbOffset.Y);
    }

    // Update ScrollBar Value based on the Thumb drag delta.
    // Deal with pixel -> logical scrolling unit conversion, and restrict the value to within [Minimum, Maximum].
    private void UpdateValue(double horizontalDragDelta, double verticalDragDelta)
    {
        if (Track != null)
        {
            var valueDelta = Track.ValueFromDistance(horizontalDragDelta, verticalDragDelta);
            if (Shape.IsDoubleFinite(valueDelta)
                && !DoubleUtil.IsZero(valueDelta))
            {
                var currentValue = Value;
                var newValue = currentValue + valueDelta;

                double perpendicularDragDelta;

                // Compare distances from thumb for horizontal and vertical orientations
                if (Orientation == Orientation.Horizontal)
                    perpendicularDragDelta = Math.Abs(verticalDragDelta);
                else //Orientation == Orientation.Vertical
                    perpendicularDragDelta = Math.Abs(horizontalDragDelta);

                if (DoubleUtil.GreaterThan(perpendicularDragDelta, MaxPerpendicularDelta)) newValue = _previousValue;

                if (!DoubleUtil.AreClose(currentValue, newValue))
                {
                    _hasScrolled = true;
                    ChangeValue(newValue, true /* defer */);
                    RaiseScrollEvent(ScrollEventType.ThumbTrack);
                }
            }
        }
    }

    private static void OnThumbDragCompleted(object sender, DragCompletedEventArgs e)
    {
        ((ScrollBar)sender).OnThumbDragCompleted(e);
    }

    private void OnThumbDragCompleted(DragCompletedEventArgs e)
    {
        if (_hasScrolled)
        {
            FinishDrag();
            RaiseScrollEvent(ScrollEventType.EndScroll);
        }
    }

    private void FinishDrag()
    {
        var value = Value;
        var target = CommandTarget;
        var command = Orientation == Orientation.Horizontal
            ? DeferScrollToHorizontalOffsetCommand
            : DeferScrollToVerticalOffsetCommand;

        if (command.CanExecute(value, target))
            // If we were reporting drag commands, we need to give a final scroll command
            ChangeValue(value, false /* defer */);
    }


    private void ChangeValue(double newValue, bool defer)
    {
        newValue = Math.Min(Math.Max(newValue, Minimum), Maximum);
        if (IsStandalone)
        {
            Value = newValue;
        }
        else
        {
            var target = CommandTarget;
            RoutedCommand command = null;
            var horizontal = Orientation == Orientation.Horizontal;

            // Fire the deferred (drag) version of the command
            if (defer)
            {
                command = horizontal ? DeferScrollToHorizontalOffsetCommand : DeferScrollToVerticalOffsetCommand;
                if (command.CanExecute(newValue, target))
                    // The defer version of the command is enabled, fire this command and not the scroll version
                    command.Execute(newValue, target);
                else
                    // The defer version of the command is not enabled, reset and try the scroll version
                    command = null;
            }

            if (command == null)
            {
                // Either we're not dragging or the drag command is not enabled, try the scroll version
                command = horizontal ? ScrollToHorizontalOffsetCommand : ScrollToVerticalOffsetCommand;
                if (command.CanExecute(newValue, target)) command.Execute(newValue, target);
            }
        }
    }

    internal void ScrollToLastMousePoint()
    {
        Point pt = new(-1, -1);
        if (Track != null && _latestRightButtonClickPoint != pt)
        {
            var newValue = Track.ValueFromPoint(_latestRightButtonClickPoint);
            if (Shape.IsDoubleFinite(newValue))
            {
                ChangeValue(newValue, false /* defer */);
                _latestRightButtonClickPoint = pt;
                RaiseScrollEvent(ScrollEventType.ThumbPosition);
            }
        }
    }

    internal void RaiseScrollEvent(ScrollEventType scrollEventType)
    {
        ScrollEventArgs newEvent = new(scrollEventType, Value)
        {
            Source = this
        };
        RaiseEvent(newEvent);
    }

    private static void OnScrollCommand(object target, ExecutedRoutedEventArgs args)
    {
        var scrollBar = (ScrollBar)target;
        if (args.Command == ScrollHereCommand) scrollBar.ScrollToLastMousePoint();

        if (scrollBar.IsStandalone)
        {
            if (scrollBar.Orientation == Orientation.Vertical)
            {
                if (args.Command == LineUpCommand)
                    scrollBar.LineUp();
                else if (args.Command == LineDownCommand)
                    scrollBar.LineDown();
                else if (args.Command == PageUpCommand)
                    scrollBar.PageUp();
                else if (args.Command == PageDownCommand)
                    scrollBar.PageDown();
                else if (args.Command == ScrollToTopCommand)
                    scrollBar.ScrollToTop();
                else if (args.Command == ScrollToBottomCommand) scrollBar.ScrollToBottom();
            }
            else //Horizontal
            {
                if (args.Command == LineLeftCommand)
                    scrollBar.LineLeft();
                else if (args.Command == LineRightCommand)
                    scrollBar.LineRight();
                else if (args.Command == PageLeftCommand)
                    scrollBar.PageLeft();
                else if (args.Command == PageRightCommand)
                    scrollBar.PageRight();
                else if (args.Command == ScrollToLeftEndCommand)
                    scrollBar.ScrollToLeftEnd();
                else if (args.Command == ScrollToRightEndCommand) scrollBar.ScrollToRightEnd();
            }
        }
    }

    private void SmallDecrement()
    {
        var newValue = Math.Max(Value - SmallChange, Minimum);
        if (Value != newValue)
        {
            Value = newValue;
            RaiseScrollEvent(ScrollEventType.SmallDecrement);
        }
    }

    private void SmallIncrement()
    {
        var newValue = Math.Min(Value + SmallChange, Maximum);
        if (Value != newValue)
        {
            Value = newValue;
            RaiseScrollEvent(ScrollEventType.SmallIncrement);
        }
    }

    private void LargeDecrement()
    {
        var newValue = Math.Max(Value - LargeChange, Minimum);
        if (Value != newValue)
        {
            Value = newValue;
            RaiseScrollEvent(ScrollEventType.LargeDecrement);
        }
    }

    private void LargeIncrement()
    {
        var newValue = Math.Min(Value + LargeChange, Maximum);
        if (Value != newValue)
        {
            Value = newValue;
            RaiseScrollEvent(ScrollEventType.LargeIncrement);
        }
    }

    private void ToMinimum()
    {
        if (Value != Minimum)
        {
            Value = Minimum;
            RaiseScrollEvent(ScrollEventType.First);
        }
    }

    private void ToMaximum()
    {
        if (Value != Maximum)
        {
            Value = Maximum;
            RaiseScrollEvent(ScrollEventType.Last);
        }
    }

    private void LineUp()
    {
        SmallDecrement();
    }

    private void LineDown()
    {
        SmallIncrement();
    }

    private void PageUp()
    {
        LargeDecrement();
    }

    private void PageDown()
    {
        LargeIncrement();
    }

    private void ScrollToTop()
    {
        ToMinimum();
    }

    private void ScrollToBottom()
    {
        ToMaximum();
    }

    private void LineLeft()
    {
        SmallDecrement();
    }

    private void LineRight()
    {
        SmallIncrement();
    }

    private void PageLeft()
    {
        LargeDecrement();
    }

    private void PageRight()
    {
        LargeIncrement();
    }

    private void ScrollToLeftEnd()
    {
        ToMinimum();
    }

    private void ScrollToRightEnd()
    {
        ToMaximum();
    }

    private static void OnQueryScrollHereCommand(object target, CanExecuteRoutedEventArgs args)
    {
        args.CanExecute = args.Command == ScrollHereCommand;
    }

    private static void OnQueryScrollCommand(object target, CanExecuteRoutedEventArgs args)
    {
        args.CanExecute = ((ScrollBar)target).IsStandalone;
    }

    private static void ViewChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var scrollBar = (ScrollBar)d;

        var canScrollNew = scrollBar.Maximum > scrollBar.Minimum;

        if (canScrollNew != scrollBar._canScroll)
        {
            scrollBar._canScroll = canScrollNew;
            scrollBar.CoerceValue(IsEnabledProperty);
        }
    }

    // Consider adding a verify for ViewportSize to check > 0.0

    internal static bool IsValidOrientation(object o)
    {
        var value = (Orientation)o;
        return value is Orientation.Horizontal
            or Orientation.Vertical;
    }


    private static object CoerceContextMenu(DependencyObject o, object value)
    {
        var sb = (ScrollBar)o;
        if (sb._openingContextMenu &&
            sb.GetValueSource(ContextMenuProperty, null, out var hasModifiers) == BaseValueSourceInternal.Default &&
            !hasModifiers)
        {
            // Use a default menu
            if (sb.Orientation == Orientation.Vertical) return VerticalContextMenu;

            if (sb.FlowDirection == FlowDirection.LeftToRight) return HorizontalContextMenuLTR;

            return HorizontalContextMenuRTL;
        }

        return value;
    }

    protected override void OnContextMenuOpening(ContextMenuEventArgs e)
    {
        base.OnContextMenuOpening(e);

        if (!e.Handled)
        {
            _openingContextMenu = true;
            CoerceValue(ContextMenuProperty);
        }
    }

    protected override void OnContextMenuClosing(ContextMenuEventArgs e)
    {
        base.OnContextMenuClosing(e);

        _openingContextMenu = false;
        CoerceValue(ContextMenuProperty);
    }

    private static MenuItem CreateMenuItem(string name, string automationId, RoutedCommand command)
    {
        MenuItem menuItem = new()
        {
            Header = SR.GetResourceString(name),
            Command = command
        };
        AutomationProperties.SetAutomationId(menuItem, automationId);

        Binding binding = new()
        {
            Path = new PropertyPath(ContextMenu.PlacementTargetProperty),
            Mode = BindingMode.OneWay,
            RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(ContextMenu), 1)
        };
        menuItem.SetBinding(MenuItem.CommandTargetProperty, binding);

        return menuItem;
    }
}

public enum ScrollEventType
{
    EndScroll,
    First,
    LargeDecrement,
    LargeIncrement,
    Last,
    SmallDecrement,
    SmallIncrement,
    ThumbPosition,
    ThumbTrack
}