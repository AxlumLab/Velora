// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Automation.Peers;

namespace System.Windows.Controls.Primitives;

public sealed class CalendarButton : Button
{
    internal static readonly DependencyPropertyKey HasSelectedDaysPropertyKey = DependencyProperty.RegisterReadOnly(
        "HasSelectedDays",
        typeof(bool),
        typeof(CalendarButton),
        new FrameworkPropertyMetadata(false, OnVisualStatePropertyChanged));

    public static readonly DependencyProperty HasSelectedDaysProperty = HasSelectedDaysPropertyKey.DependencyProperty;


    internal static readonly DependencyPropertyKey IsInactivePropertyKey = DependencyProperty.RegisterReadOnly(
        "IsInactive",
        typeof(bool),
        typeof(CalendarButton),
        new FrameworkPropertyMetadata(false, OnVisualStatePropertyChanged));

    public static readonly DependencyProperty IsInactiveProperty = IsInactivePropertyKey.DependencyProperty;

    static CalendarButton()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(CalendarButton),
            new FrameworkPropertyMetadata(typeof(CalendarButton)));
    }

    public bool HasSelectedDays
    {
        get => (bool)GetValue(HasSelectedDaysProperty);
        internal set => SetValue(HasSelectedDaysPropertyKey, value);
    }

    public bool IsInactive
    {
        get => (bool)GetValue(IsInactiveProperty);
        internal set => SetValue(IsInactivePropertyKey, value);
    }


    internal Calendar Owner { get; set; }


    internal override void ChangeVisualState(bool useTransitions)
    {
        // Update the SelectionStates group
        if (HasSelectedDays)
            VisualStates.GoToState(this, useTransitions, VisualStates.StateSelected, VisualStates.StateUnselected);
        else
            VisualStateManager.GoToState(this, VisualStates.StateUnselected, useTransitions);

        // Update the ActiveStates group
        if (!IsInactive)
            VisualStates.GoToState(this, useTransitions, VisualStates.StateActive, VisualStates.StateInactive);
        else
            VisualStateManager.GoToState(this, VisualStates.StateInactive, useTransitions);

        // Update the FocusStates group
        if (IsKeyboardFocused)
            VisualStates.GoToState(this, useTransitions, VisualStates.StateCalendarButtonFocused,
                VisualStates.StateCalendarButtonUnfocused);
        else
            VisualStateManager.GoToState(this, VisualStates.StateCalendarButtonUnfocused, useTransitions);

        base.ChangeVisualState(useTransitions);
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new CalendarButtonAutomationPeer(this);
    }


    internal void SetContentInternal(string value)
    {
        SetCurrentValueInternal(ContentProperty, value);
    }
}