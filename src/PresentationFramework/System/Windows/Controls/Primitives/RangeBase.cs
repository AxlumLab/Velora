// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Threading;

namespace System.Windows.Controls.Primitives;

[DefaultEvent("ValueChanged")]
[DefaultProperty("Value")]
public abstract class RangeBase : Control
{
    public static readonly RoutedEvent ValueChangedEvent = EventManager.RegisterRoutedEvent("ValueChanged",
        RoutingStrategy.Bubble, typeof(RoutedPropertyChangedEventHandler<double>), typeof(RangeBase));

    public static readonly DependencyProperty MinimumProperty =
        DependencyProperty.Register(
            "Minimum",
            typeof(double),
            typeof(RangeBase),
            new FrameworkPropertyMetadata(
                0.0d,
                OnMinimumChanged),
            IsValidDoubleValue);

    public static readonly DependencyProperty MaximumProperty =
        DependencyProperty.Register(
            "Maximum",
            typeof(double),
            typeof(RangeBase),
            new FrameworkPropertyMetadata(
                1.0d,
                OnMaximumChanged,
                CoerceMaximum),
            IsValidDoubleValue);

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            "Value",
            typeof(double),
            typeof(RangeBase),
            new FrameworkPropertyMetadata(
                0.0d,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault | FrameworkPropertyMetadataOptions.Journal,
                OnValueChanged,
                ConstrainToRange),
            IsValidDoubleValue);

    public static readonly DependencyProperty LargeChangeProperty
        = DependencyProperty.Register("LargeChange", typeof(double), typeof(RangeBase),
            new FrameworkPropertyMetadata(1.0),
            IsValidChange);


    public static readonly DependencyProperty SmallChangeProperty
        = DependencyProperty.Register("SmallChange", typeof(double), typeof(RangeBase),
            new FrameworkPropertyMetadata(0.1),
            IsValidChange);

    static RangeBase()
    {
        IsEnabledProperty.OverrideMetadata(typeof(RangeBase), new UIPropertyMetadata(OnVisualStatePropertyChanged));
        IsMouseOverPropertyKey.OverrideMetadata(typeof(RangeBase),
            new UIPropertyMetadata(OnVisualStatePropertyChanged));
    }

    [Bindable(true)]
    [Category("Behavior")]
    public double Minimum
    {
        get => (double)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    [Bindable(true)]
    [Category("Behavior")]
    public double Maximum
    {
        get => (double)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    [Bindable(true)]
    [Category("Behavior")]
    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    [Bindable(true)]
    [Category("Behavior")]
    public double LargeChange
    {
        get => (double)GetValue(LargeChangeProperty);
        set => SetValue(LargeChangeProperty, value);
    }

    [Bindable(true)]
    [Category("Behavior")]
    public double SmallChange
    {
        get => (double)GetValue(SmallChangeProperty);
        set => SetValue(SmallChangeProperty, value);
    }

    [Category("Behavior")]
    public event RoutedPropertyChangedEventHandler<double> ValueChanged
    {
        add => AddHandler(ValueChangedEvent, value);
        remove => RemoveHandler(ValueChangedEvent, value);
    }

    private static void OnMinimumChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (RangeBase)d;

        var peer = UIElementAutomationPeer.FromElement(ctrl) as RangeBaseAutomationPeer;
        peer?.RaiseMinimumPropertyChangedEvent((double)e.OldValue, (double)e.NewValue);

        ctrl.CoerceValue(MaximumProperty);
        ctrl.CoerceValue(ValueProperty);
        ctrl.OnMinimumChanged((double)e.OldValue, (double)e.NewValue);
    }

    protected virtual void OnMinimumChanged(double oldMinimum, double newMinimum)
    {
    }

    private static object CoerceMaximum(DependencyObject d, object value)
    {
        var ctrl = (RangeBase)d;
        var min = ctrl.Minimum;
        if ((double)value < min) return min;
        return value;
    }

    private static void OnMaximumChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (RangeBase)d;

        var peer = UIElementAutomationPeer.FromElement(ctrl) as RangeBaseAutomationPeer;
        peer?.RaiseMaximumPropertyChangedEvent((double)e.OldValue, (double)e.NewValue);

        ctrl.CoerceValue(ValueProperty);
        ctrl.OnMaximumChanged((double)e.OldValue, (double)e.NewValue);
    }

    protected virtual void OnMaximumChanged(double oldMaximum, double newMaximum)
    {
    }

    // made this internal because Slider wants to leverage it
    internal static object ConstrainToRange(DependencyObject d, object value)
    {
        var ctrl = (RangeBase)d;
        var min = ctrl.Minimum;
        var v = (double)value;
        if (v < min) return min;

        var max = ctrl.Maximum;
        if (v > max) return max;

        return value;
    }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (RangeBase)d;

        var peer = UIElementAutomationPeer.FromElement(ctrl) as RangeBaseAutomationPeer;
        peer?.RaiseValuePropertyChangedEvent((double)e.OldValue, (double)e.NewValue);

        ctrl.OnValueChanged((double)e.OldValue, (double)e.NewValue);
    }

    protected virtual void OnValueChanged(double oldValue, double newValue)
    {
        RoutedPropertyChangedEventArgs<double> args = new(oldValue, newValue)
        {
            RoutedEvent = ValueChangedEvent
        };
        RaiseEvent(args);
    }

    private static bool IsValidDoubleValue(object value)
    {
        var d = (double)value;

        return !(double.IsNaN(d) || double.IsInfinity(d));
    }

    private static bool IsValidChange(object value)
    {
        var d = (double)value;

        return IsValidDoubleValue(value) && d >= 0.0;
    }


    internal override void ChangeVisualState(bool useTransitions)
    {
        if (!IsEnabled)
            VisualStates.GoToState(this, useTransitions, VisualStates.StateDisabled, VisualStates.StateNormal);
        else if (IsMouseOver)
            VisualStates.GoToState(this, useTransitions, VisualStates.StateMouseOver, VisualStates.StateNormal);
        else
            VisualStateManager.GoToState(this, VisualStates.StateNormal, useTransitions);

        if (IsKeyboardFocused)
            VisualStates.GoToState(this, useTransitions, VisualStates.StateFocused, VisualStates.StateUnfocused);
        else
            VisualStateManager.GoToState(this, VisualStates.StateUnfocused, useTransitions);

        base.ChangeVisualState(useTransitions);
    }

    public override string ToString()
    {
        var typeText = GetType().ToString();
        var min = double.NaN;
        var max = double.NaN;
        var val = double.NaN;
        var valuesDefined = false;

        // Accessing RangeBase properties may be thread sensitive
        if (CheckAccess())
        {
            min = Minimum;
            max = Maximum;
            val = Value;
            valuesDefined = true;
        }
        else
        {
            //Not on dispatcher, try posting to the dispatcher with 20ms timeout
            Dispatcher.Invoke(DispatcherPriority.Send, new TimeSpan(0, 0, 0, 0, 20), new DispatcherOperationCallback(
                delegate
                {
                    min = Minimum;
                    max = Maximum;
                    val = Value;
                    valuesDefined = true;
                    return null;
                }), null);
        }

        // If min, max, value are defined
        if (valuesDefined) return SR.Format(SR.ToStringFormatString_RangeBase, typeText, min, max, val);

        // Not able to access the dispatcher
        return typeText;
    }
}