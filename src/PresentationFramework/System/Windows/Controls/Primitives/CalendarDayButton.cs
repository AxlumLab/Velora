// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Automation.Peers;

namespace System.Windows.Controls.Primitives;

public sealed class CalendarDayButton : Button
{
    private const int DEFAULTCONTENT = 1;


    internal static readonly DependencyPropertyKey IsTodayPropertyKey = DependencyProperty.RegisterReadOnly(
        "IsToday",
        typeof(bool),
        typeof(CalendarDayButton),
        new FrameworkPropertyMetadata(false, OnVisualStatePropertyChanged));

    public static readonly DependencyProperty IsTodayProperty = IsTodayPropertyKey.DependencyProperty;


    internal static readonly DependencyPropertyKey IsSelectedPropertyKey = DependencyProperty.RegisterReadOnly(
        "IsSelected",
        typeof(bool),
        typeof(CalendarDayButton),
        new FrameworkPropertyMetadata(false, OnVisualStatePropertyChanged));

    public static readonly DependencyProperty IsSelectedProperty = IsSelectedPropertyKey.DependencyProperty;


    internal static readonly DependencyPropertyKey IsInactivePropertyKey = DependencyProperty.RegisterReadOnly(
        "IsInactive",
        typeof(bool),
        typeof(CalendarDayButton),
        new FrameworkPropertyMetadata(false, OnVisualStatePropertyChanged));

    public static readonly DependencyProperty IsInactiveProperty = IsInactivePropertyKey.DependencyProperty;


    internal static readonly DependencyPropertyKey IsBlackedOutPropertyKey = DependencyProperty.RegisterReadOnly(
        "IsBlackedOut",
        typeof(bool),
        typeof(CalendarDayButton),
        new FrameworkPropertyMetadata(false, OnVisualStatePropertyChanged));

    public static readonly DependencyProperty IsBlackedOutProperty = IsBlackedOutPropertyKey.DependencyProperty;


    internal static readonly DependencyPropertyKey IsHighlightedPropertyKey = DependencyProperty.RegisterReadOnly(
        "IsHighlighted",
        typeof(bool),
        typeof(CalendarDayButton),
        new FrameworkPropertyMetadata(false, OnVisualStatePropertyChanged));

    public static readonly DependencyProperty IsHighlightedProperty = IsHighlightedPropertyKey.DependencyProperty;


    static CalendarDayButton()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(CalendarDayButton),
            new FrameworkPropertyMetadata(typeof(CalendarDayButton)));
    }

    public bool IsToday => (bool)GetValue(IsTodayProperty);

    public bool IsSelected => (bool)GetValue(IsSelectedProperty);

    public bool IsInactive => (bool)GetValue(IsInactiveProperty);

    public bool IsBlackedOut => (bool)GetValue(IsBlackedOutProperty);

    public bool IsHighlighted => (bool)GetValue(IsHighlightedProperty);


    internal Calendar Owner { get; set; }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new CalendarButtonAutomationPeer(this);
    }


    internal override void ChangeVisualState(bool useTransitions)
    {
        // During the visual state change, refresh group state so that proper foreground and background colors are set.

        // Update the ActiveStates group
        // (Visual state "Inactive" doesn't take effect on previous selected CalendarDayButton in other month)
        // Force refresh to have matching InActive foreground and background colors.
        VisualStates.GoToState(this, useTransitions, VisualStates.StateActive, VisualStates.StateInactive);
        if (IsInactive) VisualStateManager.GoToState(this, VisualStates.StateInactive, useTransitions);

        // Update the DayStates group
        // (Visual state "Today" doesn't take effect when select and unselect today)
        // Force refresh to have matching Today foreground and background colors.
        VisualStateManager.GoToState(this, VisualStates.StateRegularDay, useTransitions);
        if (IsToday && Owner != null && Owner.IsTodayHighlighted)
            VisualStates.GoToState(this, useTransitions, VisualStates.StateToday, VisualStates.StateRegularDay);

        // Update the SelectionStates group last, to take priority over previous group state changes.
        // Force refresh to have matching Selected foreground and background colors.
        VisualStateManager.GoToState(this, VisualStates.StateUnselected, useTransitions);
        if (IsSelected || IsHighlighted)
            VisualStates.GoToState(this, useTransitions, VisualStates.StateSelected, VisualStates.StateUnselected);

        // Update the BlackoutDayStates group
        if (IsBlackedOut)
            VisualStates.GoToState(this, useTransitions, VisualStates.StateBlackoutDay, VisualStates.StateNormalDay);
        else
            VisualStateManager.GoToState(this, VisualStates.StateNormalDay, useTransitions);

        // Update the FocusStates group
        if (IsKeyboardFocused)
            VisualStates.GoToState(this, useTransitions, VisualStates.StateCalendarButtonFocused,
                VisualStates.StateCalendarButtonUnfocused);
        else
            VisualStateManager.GoToState(this, VisualStates.StateCalendarButtonUnfocused, useTransitions);

        base.ChangeVisualState(useTransitions);
    }

    internal void NotifyNeedsVisualStateUpdate()
    {
        UpdateVisualState();
    }

    internal void SetContentInternal(string value)
    {
        SetCurrentValueInternal(ContentProperty, value);
    }
}