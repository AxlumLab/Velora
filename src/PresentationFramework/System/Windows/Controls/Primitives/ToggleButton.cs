// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Threading;
using MS.Internal.KnownBoxes;

namespace System.Windows.Controls.Primitives;

[DefaultEvent("Checked")]
public class ToggleButton : ButtonBase
{
    public static readonly RoutedEvent CheckedEvent = EventManager.RegisterRoutedEvent("Checked",
        RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(ToggleButton));

    public static readonly RoutedEvent UncheckedEvent = EventManager.RegisterRoutedEvent("Unchecked",
        RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(ToggleButton));

    public static readonly RoutedEvent IndeterminateEvent = EventManager.RegisterRoutedEvent("Indeterminate",
        RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(ToggleButton));

    public static readonly DependencyProperty IsCheckedProperty =
        DependencyProperty.Register(
            "IsChecked",
            typeof(bool?),
            typeof(ToggleButton),
            new FrameworkPropertyMetadata(
                BooleanBoxes.FalseBox,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault | FrameworkPropertyMetadataOptions.Journal,
                OnIsCheckedChanged));

    public static readonly DependencyProperty IsThreeStateProperty =
        DependencyProperty.Register(
            "IsThreeState",
            typeof(bool),
            typeof(ToggleButton),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

    private static readonly DependencyObjectType _dType;

    static ToggleButton()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ToggleButton),
            new FrameworkPropertyMetadata(typeof(ToggleButton)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(ToggleButton));
    }

    [Category("Appearance")]
    [TypeConverter(typeof(NullableBoolConverter))]
    [Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
    public bool? IsChecked
    {
        get
        {
            // Because Nullable<bool> unboxing is very slow (uses reflection) first we cast to bool
            var value = GetValue(IsCheckedProperty);
            if (value == null)
                return new bool?();
            return (bool)value;
        }
        set => SetValue(IsCheckedProperty, value.HasValue ? BooleanBoxes.Box(value.Value) : null);
    }

    [Bindable(true)]
    [Category("Behavior")]
    public bool IsThreeState
    {
        get => (bool)GetValue(IsThreeStateProperty);
        set => SetValue(IsThreeStateProperty, BooleanBoxes.Box(value));
    }


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;

    [Category("Behavior")]
    public event RoutedEventHandler Checked
    {
        add => AddHandler(CheckedEvent, value);

        remove => RemoveHandler(CheckedEvent, value);
    }

    [Category("Behavior")]
    public event RoutedEventHandler Unchecked
    {
        add => AddHandler(UncheckedEvent, value);

        remove => RemoveHandler(UncheckedEvent, value);
    }

    [Category("Behavior")]
    public event RoutedEventHandler Indeterminate
    {
        add => AddHandler(IndeterminateEvent, value);

        remove => RemoveHandler(IndeterminateEvent, value);
    }

    private static object OnGetIsChecked(DependencyObject d)
    {
        return ((ToggleButton)d).IsChecked;
    }

    private static void OnIsCheckedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var button = (ToggleButton)d;
        var oldValue = (bool?)e.OldValue;
        var newValue = (bool?)e.NewValue;

        //doing soft casting here because the peer can be that of RadioButton and it is not derived from
        //ToggleButtonAutomationPeer - specifically to avoid implementing TogglePattern
        var peer = UIElementAutomationPeer.FromElement(button) as ToggleButtonAutomationPeer;
        peer?.RaiseToggleStatePropertyChangedEvent(oldValue, newValue);

        if (newValue == true)
            button.OnChecked(new RoutedEventArgs(CheckedEvent));
        else if (newValue == false)
            button.OnUnchecked(new RoutedEventArgs(UncheckedEvent));
        else
            button.OnIndeterminate(new RoutedEventArgs(IndeterminateEvent));

        button.UpdateVisualState();
    }

    protected virtual void OnChecked(RoutedEventArgs e)
    {
        RaiseEvent(e);
    }

    protected virtual void OnUnchecked(RoutedEventArgs e)
    {
        RaiseEvent(e);
    }

    protected virtual void OnIndeterminate(RoutedEventArgs e)
    {
        RaiseEvent(e);
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new ToggleButtonAutomationPeer(this);
    }

    protected override void OnClick()
    {
        OnToggle();
        base.OnClick();
    }


    internal override void ChangeVisualState(bool useTransitions)
    {
        base.ChangeVisualState(useTransitions);

        // Update the Check state group
        var isChecked = IsChecked;
        if (isChecked == true)
            VisualStateManager.GoToState(this, VisualStates.StateChecked, useTransitions);
        else if (isChecked == false)
            VisualStateManager.GoToState(this, VisualStates.StateUnchecked, useTransitions);
        else
            // isChecked is null
            VisualStates.GoToState(this, useTransitions, VisualStates.StateIndeterminate, VisualStates.StateUnchecked);
    }

    public override string ToString()
    {
        var typeText = GetType().ToString();
        var contentText = string.Empty;
        bool? isChecked = false;
        var valuesDefined = false;

        // Accessing ToggleButton properties may be thread sensitive
        if (CheckAccess())
        {
            contentText = GetPlainText();
            isChecked = IsChecked;
            valuesDefined = true;
        }
        else
        {
            //Not on dispatcher, try posting to the dispatcher with 20ms timeout
            Dispatcher.Invoke(DispatcherPriority.Send, new TimeSpan(0, 0, 0, 0, 20), new DispatcherOperationCallback(
                delegate
                {
                    contentText = GetPlainText();
                    isChecked = IsChecked;
                    valuesDefined = true;
                    return null;
                }), null);
        }

        // If Content and isChecked are defined
        if (valuesDefined)
            return SR.Format(SR.ToStringFormatString_ToggleButton, typeText, contentText,
                isChecked.HasValue ? isChecked.Value.ToString() : "null");

        // Not able to access the dispatcher
        return typeText;
    }


    protected internal virtual void OnToggle()
    {
        // If IsChecked == true && IsThreeState == true   --->  IsChecked = null
        // If IsChecked == true && IsThreeState == false  --->  IsChecked = false
        // If IsChecked == false                          --->  IsChecked = true
        // If IsChecked == null                           --->  IsChecked = false
        bool? isChecked;
        if (IsChecked == true)
            isChecked = IsThreeState ? null : false;
        else // false or null
            isChecked = IsChecked.HasValue; // HasValue returns true if IsChecked==false
        SetCurrentValueInternal(IsCheckedProperty, isChecked);
    }
}