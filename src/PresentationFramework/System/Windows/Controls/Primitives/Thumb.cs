// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using MS.Internal.KnownBoxes;
using MS.Internal.PresentationFramework;

// SafeSecurityHelper

namespace System.Windows.Controls.Primitives;

[DefaultEvent("DragDelta")]
[Localizability(LocalizationCategory.NeverLocalize)]
public class Thumb : Control
{
    public static readonly RoutedEvent DragStartedEvent = EventManager.RegisterRoutedEvent("DragStarted",
        RoutingStrategy.Bubble, typeof(DragStartedEventHandler), typeof(Thumb));

    public static readonly RoutedEvent DragDeltaEvent = EventManager.RegisterRoutedEvent("DragDelta",
        RoutingStrategy.Bubble, typeof(DragDeltaEventHandler), typeof(Thumb));

    public static readonly RoutedEvent DragCompletedEvent = EventManager.RegisterRoutedEvent("DragCompleted",
        RoutingStrategy.Bubble, typeof(DragCompletedEventHandler), typeof(Thumb));


    private static readonly DependencyPropertyKey IsDraggingPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "IsDragging",
            typeof(bool),
            typeof(Thumb),
            new FrameworkPropertyMetadata(
                BooleanBoxes.FalseBox,
                OnIsDraggingPropertyChanged));

    public static readonly DependencyProperty IsDraggingProperty = IsDraggingPropertyKey.DependencyProperty;

    private static readonly DependencyObjectType _dType;

    private Point _originScreenCoordPosition;


    private Point _originThumbPoint; //

    private Point _previousScreenCoordPosition;

    static Thumb()
    {
        // Register metadata for dependency properties
        DefaultStyleKeyProperty.OverrideMetadata(typeof(Thumb), new FrameworkPropertyMetadata(typeof(Thumb)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(Thumb));
        FocusableProperty.OverrideMetadata(typeof(Thumb), new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

        EventManager.RegisterClassHandler(typeof(Thumb), Mouse.LostMouseCaptureEvent,
            new MouseEventHandler(OnLostMouseCapture));

        IsEnabledProperty.OverrideMetadata(typeof(Thumb), new UIPropertyMetadata(OnVisualStatePropertyChanged));
        IsMouseOverPropertyKey.OverrideMetadata(typeof(Thumb), new UIPropertyMetadata(OnVisualStatePropertyChanged));
    }

    [Bindable(true)]
    [Browsable(false)]
    [Category("Appearance")]
    public bool IsDragging
    {
        get => (bool)GetValue(IsDraggingProperty);
        protected set => SetValue(IsDraggingPropertyKey, BooleanBoxes.Box(value));
    }

    //
    //  This property
    //  1. Finds the correct initial size for the _effectiveValues store on the current DependencyObject
    //  2. This is a performance optimization
    //
    internal override int EffectiveValuesInitialSize => 19;


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;

    [Category("Behavior")]
    public event DragStartedEventHandler DragStarted
    {
        add => AddHandler(DragStartedEvent, value);
        remove => RemoveHandler(DragStartedEvent, value);
    }

    [Category("Behavior")]
    public event DragDeltaEventHandler DragDelta
    {
        add => AddHandler(DragDeltaEvent, value);
        remove => RemoveHandler(DragDeltaEvent, value);
    }

    [Category("Behavior")]
    public event DragCompletedEventHandler DragCompleted
    {
        add => AddHandler(DragCompletedEvent, value);
        remove => RemoveHandler(DragCompletedEvent, value);
    }


    private static void OnIsDraggingPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var thumb = (Thumb)d;
        thumb.OnDraggingChanged(e);
        thumb.UpdateVisualState();
    }


    public void CancelDrag()
    {
        if (IsDragging)
        {
            if (IsMouseCaptured) ReleaseMouseCapture();
            ClearValue(IsDraggingPropertyKey);
            RaiseEvent(new DragCompletedEventArgs(_previousScreenCoordPosition.X - _originScreenCoordPosition.X,
                _previousScreenCoordPosition.Y - _originScreenCoordPosition.Y, true));
        }
    }


    protected virtual void OnDraggingChanged(DependencyPropertyChangedEventArgs e)
    {
    }


    internal override void ChangeVisualState(bool useTransitions)
    {
        // See ButtonBase.ChangeVisualState.
        // This method should be exactly like it, except we use IsDragging instead of IsPressed for the pressed state
        if (!IsEnabled)
            VisualStateManager.GoToState(this, VisualStates.StateDisabled, useTransitions);
        else if (IsDragging)
            VisualStateManager.GoToState(this, VisualStates.StatePressed, useTransitions);
        else if (IsMouseOver)
            VisualStateManager.GoToState(this, VisualStates.StateMouseOver, useTransitions);
        else
            VisualStateManager.GoToState(this, VisualStates.StateNormal, useTransitions);

        if (IsKeyboardFocused)
            VisualStateManager.GoToState(this, VisualStates.StateFocused, useTransitions);
        else
            VisualStateManager.GoToState(this, VisualStates.StateUnfocused, useTransitions);

        base.ChangeVisualState(useTransitions);
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new ThumbAutomationPeer(this);
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (!IsDragging)
        {
            e.Handled = true;
            Focus();
            CaptureMouse();
            SetValue(IsDraggingPropertyKey, true);
            _originThumbPoint = e.GetPosition(this);
            _previousScreenCoordPosition =
                _originScreenCoordPosition = SafeSecurityHelper.ClientToScreen(this, _originThumbPoint);
            var exceptionThrown = true;
            try
            {
                RaiseEvent(new DragStartedEventArgs(_originThumbPoint.X, _originThumbPoint.Y));
                exceptionThrown = false;
            }
            finally
            {
                if (exceptionThrown) CancelDrag();
            }
        }
        else
        {
            // This is weird, Thumb shouldn't get MouseLeftButtonDown event while dragging.
            // This may be the case that something ate MouseLeftButtonUp event, so Thumb never had a chance to
            // reset IsDragging property
            Debug.Fail("Got MouseLeftButtonDown event while dragging!");
        }

        base.OnMouseLeftButtonDown(e);
    }


    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if (IsMouseCaptured && IsDragging)
        {
            e.Handled = true;
            ClearValue(IsDraggingPropertyKey);
            ReleaseMouseCapture();
            Point pt = SafeSecurityHelper.ClientToScreen(this, e.MouseDevice.GetPosition(this));
            RaiseEvent(new DragCompletedEventArgs(pt.X - _originScreenCoordPosition.X,
                pt.Y - _originScreenCoordPosition.Y, false));
        }

        base.OnMouseLeftButtonUp(e);
    }

    // Cancel Drag if we lost capture
    private static void OnLostMouseCapture(object sender, MouseEventArgs e)
    {
        var thumb = (Thumb)sender;

        if (Mouse.Captured != thumb) thumb.CancelDrag();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (IsDragging)
        {
            if (e.MouseDevice.LeftButton == MouseButtonState.Pressed)
            {
                var thumbCoordPosition = e.GetPosition(this);
                // Get client point then convert to screen point
                Point screenCoordPosition = SafeSecurityHelper.ClientToScreen(this, thumbCoordPosition);

                // We will fire DragDelta event only when the mouse is really moved
                if (screenCoordPosition != _previousScreenCoordPosition)
                {
                    _previousScreenCoordPosition = screenCoordPosition;
                    e.Handled = true;
                    RaiseEvent(new DragDeltaEventArgs(thumbCoordPosition.X - _originThumbPoint.X,
                        thumbCoordPosition.Y - _originThumbPoint.Y));
                }
            }
            else
            {
                if (e.MouseDevice.Captured == this)
                    ReleaseMouseCapture();
                ClearValue(IsDraggingPropertyKey);
                _originThumbPoint.X = 0;
                _originThumbPoint.Y = 0;
            }
        }
    }
}