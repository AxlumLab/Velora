// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Runtime.CompilerServices;
using System.Windows.Automation.Provider;
using System.Windows.Controls;

namespace System.Windows.Automation.Peers;

public sealed class DatePickerAutomationPeer : FrameworkElementAutomationPeer, IExpandCollapseProvider, IValueProvider
{
    public DatePickerAutomationPeer(DatePicker owner)
        : base(owner)
    {
    }


    private DatePicker OwningDatePicker => Owner as DatePicker;


    ExpandCollapseState IExpandCollapseProvider.ExpandCollapseState
    {
        get
        {
            if (OwningDatePicker.IsDropDownOpen) return ExpandCollapseState.Expanded;

            return ExpandCollapseState.Collapsed;
        }
    }

    void IExpandCollapseProvider.Collapse()
    {
        OwningDatePicker.IsDropDownOpen = false;
    }

    void IExpandCollapseProvider.Expand()
    {
        OwningDatePicker.IsDropDownOpen = true;
    }


    bool IValueProvider.IsReadOnly => false;

    string IValueProvider.Value => OwningDatePicker.ToString();

    void IValueProvider.SetValue(string value)
    {
        OwningDatePicker.Text = value;
    }


    public override object GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface is PatternInterface.ExpandCollapse or PatternInterface.Value) return this;

        return base.GetPattern(patternInterface);
    }


    protected override void SetFocusCore()
    {
        var owner = OwningDatePicker;
        if (owner.Focusable)
        {
            if (!owner.Focus())
            {
                var tb = owner.TextBox;
                //The focus should have gone to the TextBox inside DatePicker
                if (tb == null || !tb.IsKeyboardFocused) throw new InvalidOperationException(SR.SetFocusFailed);
            }
        }
        else
        {
            throw new InvalidOperationException(SR.SetFocusFailed);
        }
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Custom;
    }

    protected override List<AutomationPeer> GetChildrenCore()
    {
        var children = base.GetChildrenCore();

        if (OwningDatePicker.IsDropDownOpen && OwningDatePicker.Calendar != null)
            if (CreatePeerForElement(OwningDatePicker.Calendar) is CalendarAutomationPeer peer)
                children.Add(peer);

        return children;
    }

    protected override string GetClassNameCore()
    {
        return Owner.GetType().Name;
    }

    protected override string GetLocalizedControlTypeCore()
    {
        return SR.DatePickerAutomationPeer_LocalizedControlType;
    }


    // Never inline, as we don't want to unnecessarily link the automation DLL
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal void RaiseValuePropertyChangedEvent(string oldValue, string newValue)
    {
        if (oldValue != newValue) RaisePropertyChangedEvent(ValuePatternIdentifiers.ValueProperty, oldValue, newValue);
    }
}