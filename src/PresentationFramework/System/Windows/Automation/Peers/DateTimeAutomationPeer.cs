// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Threading;

namespace System.Windows.Automation.Peers;

public sealed class DateTimeAutomationPeer : AutomationPeer, IGridItemProvider, ISelectionItemProvider,
    ITableItemProvider, IInvokeProvider, IVirtualizedItemProvider
{
    internal DateTimeAutomationPeer(DateTime date, Calendar owningCalendar, CalendarMode buttonMode)
    {
        ArgumentNullException.ThrowIfNull(owningCalendar);

        Date = date;
        ButtonMode = buttonMode;
        OwningCalendar = owningCalendar;
    }

    internal override bool AncestorsInvalid
    {
        get => base.AncestorsInvalid;
        set
        {
            base.AncestorsInvalid = value;
            if (value)
                return;
            AutomationPeer wrapperPeer = WrapperPeer;
            wrapperPeer?.AncestorsInvalid = false;
        }
    }


    private Calendar OwningCalendar { get; }

    internal DateTime Date { get; }

    internal CalendarMode ButtonMode { get; }

    internal bool IsDayButton => ButtonMode == CalendarMode.Month;

    private IRawElementProviderSimple OwningCalendarProvider
    {
        get
        {
            if (OwningCalendar != null)
            {
                var peer = FrameworkElementAutomationPeer.CreatePeerForElement(OwningCalendar);

                if (peer != null) return ProviderFromPeer(peer);
            }

            return null;
        }
    }

    internal Button OwningButton
    {
        get
        {
            if (OwningCalendar.DisplayMode != ButtonMode) return null;

            if (IsDayButton) return OwningCalendar.MonthControl?.GetCalendarDayButton(Date);

            return OwningCalendar.MonthControl?.GetCalendarButton(Date, ButtonMode);
        }
    }

    internal FrameworkElementAutomationPeer WrapperPeer
    {
        get
        {
            var owningButton = OwningButton;
            if (owningButton != null)
                return FrameworkElementAutomationPeer.CreatePeerForElement(owningButton) as
                    FrameworkElementAutomationPeer;
            return null;
        }
    }


    int IGridItemProvider.Column
    {
        get
        {
            var owningButton = OwningButton;
            if (owningButton != null) return (int)owningButton.GetValue(Grid.ColumnProperty);

            throw new ElementNotAvailableException(SR.VirtualizedElement);
        }
    }

    int IGridItemProvider.ColumnSpan
    {
        get
        {
            var owningButton = OwningButton;
            if (owningButton != null) return (int)owningButton.GetValue(Grid.ColumnSpanProperty);

            throw new ElementNotAvailableException(SR.VirtualizedElement);
        }
    }

    IRawElementProviderSimple IGridItemProvider.ContainingGrid => OwningCalendarProvider;

    int IGridItemProvider.Row
    {
        get
        {
            var owningButton = OwningButton;
            if (owningButton != null)
            {
                if (IsDayButton)
                {
                    Debug.Assert((int)owningButton.GetValue(Grid.RowProperty) > 0);

                    // we decrement the Row value by one since the first row is composed of DayTitles
                    return (int)owningButton.GetValue(Grid.RowProperty) - 1;
                }

                return (int)owningButton.GetValue(Grid.RowProperty);
            }

            throw new ElementNotAvailableException(SR.VirtualizedElement);
        }
    }

    int IGridItemProvider.RowSpan
    {
        get
        {
            var owningButton = OwningButton;
            if (owningButton != null)
            {
                if (IsDayButton) return (int)owningButton.GetValue(Grid.RowSpanProperty);

                return 1;
            }

            throw new ElementNotAvailableException(SR.VirtualizedElement);
        }
    }


    void IInvokeProvider.Invoke()
    {
        var owningButton = OwningButton;
        if (owningButton == null || !IsEnabled())
            throw new ElementNotEnabledException();

        // Async call of click event
        // In ClickHandler opens a dialog and suspend the execution we don't want to block this thread
        Dispatcher.BeginInvoke(DispatcherPriority.Input, new DispatcherOperationCallback(delegate
        {
            owningButton.AutomationButtonBaseClick();

            return null;
        }), null);
    }


    bool ISelectionItemProvider.IsSelected
    {
        get
        {
            if (IsDayButton) return OwningCalendar.SelectedDates.Contains(Date);

            return false;
        }
    }

    IRawElementProviderSimple ISelectionItemProvider.SelectionContainer => OwningCalendarProvider;

    void ISelectionItemProvider.AddToSelection()
    {
        // Return if the day is already selected or if it is a BlackoutDate
        if (((ISelectionItemProvider)this).IsSelected) return;

        if (IsDayButton && EnsureSelection())
        {
            if (OwningCalendar.SelectionMode == CalendarSelectionMode.SingleDate)
                OwningCalendar.SelectedDate = Date;
            else
                OwningCalendar.SelectedDates.Add(Date);
        }
    }

    void ISelectionItemProvider.RemoveFromSelection()
    {
        // Return if the item is not already selected.
        if (!((ISelectionItemProvider)this).IsSelected) return;

        if (IsDayButton) OwningCalendar.SelectedDates.Remove(Date);
    }

    void ISelectionItemProvider.Select()
    {
        var owningButton = OwningButton;
        if (IsDayButton)
        {
            if (EnsureSelection() && OwningCalendar.SelectionMode == CalendarSelectionMode.SingleDate)
                OwningCalendar.SelectedDate = Date;
        }
        else if (owningButton != null && owningButton.IsEnabled)
        {
            owningButton.Focus();
        }
    }


    IRawElementProviderSimple[] ITableItemProvider.GetColumnHeaderItems()
    {
        if (IsDayButton && OwningButton != null)
            if (OwningCalendar != null && OwningCalendarProvider != null)
            {
                var headers = ((ITableProvider)FrameworkElementAutomationPeer.CreatePeerForElement(OwningCalendar))
                    .GetColumnHeaders();

                if (headers != null)
                {
                    var column = ((IGridItemProvider)this).Column;
                    return [headers[column]];
                }
            }

        return null;
    }

    IRawElementProviderSimple[] ITableItemProvider.GetRowHeaderItems()
    {
        return null;
    }


    void IVirtualizedItemProvider.Realize()
    {
        // Change Display mode
        if (OwningCalendar.DisplayMode != ButtonMode) OwningCalendar.DisplayMode = ButtonMode;

        // Bring into view
        OwningCalendar.DisplayDate = Date;
    }


    protected override string GetAcceleratorKeyCore()
    {
        AutomationPeer wrapperPeer = WrapperPeer;
        if (wrapperPeer != null) return wrapperPeer.GetAcceleratorKey();

        ThrowElementNotAvailableException();

        return string.Empty;
    }

    protected override string GetAccessKeyCore()
    {
        AutomationPeer wrapperPeer = WrapperPeer;
        if (wrapperPeer != null) return wrapperPeer.GetAccessKey();

        ThrowElementNotAvailableException();

        return string.Empty;
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Button;
    }

    protected override string GetAutomationIdCore()
    {
        AutomationPeer wrapperPeer = WrapperPeer;
        if (wrapperPeer != null) return wrapperPeer.GetAutomationId();

        ThrowElementNotAvailableException();

        return string.Empty;
    }

    protected override Rect GetBoundingRectangleCore()
    {
        AutomationPeer wrapperPeer = WrapperPeer;
        if (wrapperPeer != null) return wrapperPeer.GetBoundingRectangle();

        ThrowElementNotAvailableException();

        return new Rect();
    }

    protected override List<AutomationPeer> GetChildrenCore()
    {
        AutomationPeer wrapperPeer = WrapperPeer;
        if (wrapperPeer != null) return wrapperPeer.GetChildren();

        ThrowElementNotAvailableException();

        return null;
    }

    protected override string GetClassNameCore()
    {
        AutomationPeer wrapperPeer = WrapperPeer;
        return wrapperPeer != null ? wrapperPeer.GetClassName() : IsDayButton ? "CalendarDayButton" : "CalendarButton";
    }

    protected override Point GetClickablePointCore()
    {
        AutomationPeer wrapperPeer = WrapperPeer;
        if (wrapperPeer != null) return wrapperPeer.GetClickablePoint();

        ThrowElementNotAvailableException();

        return new Point(double.NaN, double.NaN);
    }

    protected override string GetHelpTextCore()
    {
        var dateString = DateTimeHelper.ToLongDateString(Date, DateTimeHelper.GetCulture(OwningCalendar));
        if (IsDayButton && OwningCalendar.BlackoutDates.Contains(Date))
            return string.Format(DateTimeHelper.GetCurrentDateFormat(), SR.CalendarAutomationPeer_BlackoutDayHelpText,
                dateString);

        return dateString;
    }

    protected override string GetItemStatusCore()
    {
        AutomationPeer wrapperPeer = WrapperPeer;
        if (wrapperPeer != null) return wrapperPeer.GetItemStatus();

        ThrowElementNotAvailableException();

        return string.Empty;
    }

    protected override string GetItemTypeCore()
    {
        AutomationPeer wrapperPeer = WrapperPeer;
        if (wrapperPeer != null) return wrapperPeer.GetItemType();

        ThrowElementNotAvailableException();

        return string.Empty;
    }

    protected override AutomationPeer GetLabeledByCore()
    {
        AutomationPeer wrapperPeer = WrapperPeer;
        if (wrapperPeer != null) return wrapperPeer.GetLabeledBy();

        ThrowElementNotAvailableException();

        return null;
    }

    protected override AutomationLiveSetting GetLiveSettingCore()
    {
        AutomationPeer wrapperPeer = WrapperPeer;
        if (wrapperPeer != null) return wrapperPeer.GetLiveSetting();

        ThrowElementNotAvailableException();

        return AutomationLiveSetting.Off;
    }

    protected override string GetLocalizedControlTypeCore()
    {
        return IsDayButton
            ? SR.CalendarAutomationPeer_DayButtonLocalizedControlType
            : SR.CalendarAutomationPeer_CalendarButtonLocalizedControlType;
    }

    protected override string GetNameCore()
    {
        var dateString = "";

        switch (ButtonMode)
        {
            case CalendarMode.Month:
                dateString = DateTimeHelper.ToLongDateString(Date, DateTimeHelper.GetCulture(OwningCalendar));
                break;
            case CalendarMode.Year:
                dateString = DateTimeHelper.ToYearMonthPatternString(Date, DateTimeHelper.GetCulture(OwningCalendar));
                break;
            case CalendarMode.Decade:
                dateString = DateTimeHelper.ToYearString(Date, DateTimeHelper.GetCulture(OwningCalendar));
                break;
        }

        return dateString;
    }

    protected override AutomationOrientation GetOrientationCore()
    {
        AutomationPeer wrapperPeer = WrapperPeer;
        if (wrapperPeer != null) return wrapperPeer.GetOrientation();

        ThrowElementNotAvailableException();

        return AutomationOrientation.None;
    }

    public override object GetPattern(PatternInterface patternInterface)
    {
        object result = null;
        var owningButton = OwningButton;

        switch (patternInterface)
        {
            case PatternInterface.Invoke:
            case PatternInterface.GridItem:
            {
                if (owningButton != null) result = this;
                break;
            }
            case PatternInterface.TableItem:
            {
                if (IsDayButton && owningButton != null) result = this;
                break;
            }
            case PatternInterface.SelectionItem:
            {
                result = this;
                break;
            }
            case PatternInterface.VirtualizedItem:
                if (VirtualizedItemPatternIdentifiers.Pattern != null)
                {
                    if (owningButton == null)
                    {
                        result = this;
                    }
                    else
                    {
                        // If the Item is in Automation Tree we consider it Realized and need not return VirtualizedItem pattern.
                        if (!IsItemInAutomationTree()) return this;
                    }
                }

                break;
        }

        return result;
    }

    protected override int GetPositionInSetCore()
    {
        AutomationPeer wrapperPeer = WrapperPeer;
        if (wrapperPeer != null) return wrapperPeer.GetPositionInSet();

        ThrowElementNotAvailableException();

        return AutomationProperties.AutomationPositionInSetDefault;
    }

    protected override int GetSizeOfSetCore()
    {
        AutomationPeer wrapperPeer = WrapperPeer;
        if (wrapperPeer != null) return wrapperPeer.GetSizeOfSet();

        ThrowElementNotAvailableException();

        return AutomationProperties.AutomationSizeOfSetDefault;
    }

    protected override AutomationHeadingLevel GetHeadingLevelCore()
    {
        AutomationPeer wrapperPeer = WrapperPeer;
        var headingLevel = AutomationHeadingLevel.None;

        if (wrapperPeer != null)
            headingLevel = wrapperPeer.GetHeadingLevel();
        else
            ThrowElementNotAvailableException();

        return headingLevel;
    }

    internal override Rect GetVisibleBoundingRectCore()
    {
        AutomationPeer wrapperPeer = WrapperPeer;
        return wrapperPeer != null ? wrapperPeer.GetVisibleBoundingRect() : GetBoundingRectangle();
    }

    protected override bool HasKeyboardFocusCore()
    {
        AutomationPeer wrapperPeer = WrapperPeer;
        if (wrapperPeer != null) return wrapperPeer.HasKeyboardFocus();

        ThrowElementNotAvailableException();

        return false;
    }

    protected override bool IsContentElementCore()
    {
        AutomationPeer wrapperPeer = WrapperPeer;
        if (wrapperPeer != null) return wrapperPeer.IsContentElement();

        ThrowElementNotAvailableException();

        return true;
    }

    protected override bool IsControlElementCore()
    {
        AutomationPeer wrapperPeer = WrapperPeer;
        if (wrapperPeer != null) return wrapperPeer.IsControlElement();

        ThrowElementNotAvailableException();

        return true;
    }

    protected override bool IsDialogCore()
    {
        AutomationPeer wrapperPeer = WrapperPeer;
        if (wrapperPeer != null) return wrapperPeer.IsDialog();

        ThrowElementNotAvailableException();

        return false;
    }

    protected override bool IsEnabledCore()
    {
        AutomationPeer wrapperPeer = WrapperPeer;
        if (wrapperPeer != null) return wrapperPeer.IsEnabled();

        ThrowElementNotAvailableException();

        return false;
    }

    protected override bool IsKeyboardFocusableCore()
    {
        AutomationPeer wrapperPeer = WrapperPeer;
        if (wrapperPeer != null) return wrapperPeer.IsKeyboardFocusable();

        ThrowElementNotAvailableException();

        return false;
    }

    protected override bool IsOffscreenCore()
    {
        AutomationPeer wrapperPeer = WrapperPeer;
        if (wrapperPeer != null) return wrapperPeer.IsOffscreen();

        ThrowElementNotAvailableException();

        return true;
    }

    protected override bool IsPasswordCore()
    {
        AutomationPeer wrapperPeer = WrapperPeer;
        if (wrapperPeer != null) return wrapperPeer.IsPassword();

        ThrowElementNotAvailableException();

        return false;
    }

    protected override bool IsRequiredForFormCore()
    {
        AutomationPeer wrapperPeer = WrapperPeer;
        if (wrapperPeer != null) return wrapperPeer.IsRequiredForForm();

        ThrowElementNotAvailableException();

        return false;
    }

    protected override void SetFocusCore()
    {
        UIElementAutomationPeer wrapperPeer = WrapperPeer;
        if (wrapperPeer != null)
            wrapperPeer.SetFocus();
        else
            ThrowElementNotAvailableException();
    }


    internal override bool IsDataItemAutomationPeer()
    {
        return true;
    }

    internal override void AddToParentProxyWeakRefCache()
    {
        var owningCalendarPeer =
            FrameworkElementAutomationPeer.CreatePeerForElement(OwningCalendar) as CalendarAutomationPeer;
        owningCalendarPeer?.AddProxyToWeakRefStorage(ElementProxyWeakReference, this);
    }


    private bool EnsureSelection()
    {
        // If the day is a blackout day or the SelectionMode is None, selection is not allowed
        if (OwningCalendar.BlackoutDates.Contains(Date) ||
            OwningCalendar.SelectionMode == CalendarSelectionMode.None)
            return false;

        return true;
    }

    private bool IsItemInAutomationTree()
    {
        var parent = GetParent();
        if (Index != -1 && parent != null && parent.Children != null && Index < parent.Children.Count &&
            parent.Children[Index] == this)
            return true;
        return false;
    }

    private void ThrowElementNotAvailableException()
    {
        // To avoid the situation on legacy systems which may not have new unmanaged core. this check with old unmanaged core
        // avoids throwing exception and provide older behavior returning default values for items which are virtualized rather than throwing exception.
        if (VirtualizedItemPatternIdentifiers.Pattern != null)
            throw new ElementNotAvailableException(SR.VirtualizedElement);
    }
}