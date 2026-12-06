// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Globalization;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using MS.Internal.Automation;
using Calendar = System.Windows.Controls.Calendar;

namespace System.Windows.Automation.Peers;

public sealed class CalendarAutomationPeer : FrameworkElementAutomationPeer, IGridProvider, IMultipleViewProvider,
    ISelectionProvider, ITableProvider, IItemContainerProvider
{
    public CalendarAutomationPeer(Calendar owner)
        : base(owner)
    {
    }


    private Calendar OwningCalendar => Owner as Calendar;

    private Grid OwningGrid
    {
        get
        {
            if (OwningCalendar != null && OwningCalendar.MonthControl != null)
            {
                if (OwningCalendar.DisplayMode == CalendarMode.Month) return OwningCalendar.MonthControl.MonthView;

                return OwningCalendar.MonthControl.YearView;
            }

            return null;
        }
    }


    private Dictionary<DateTimeCalendarModePair, DateTimeAutomationPeer> DateTimePeers { get; set; } = new();

    private Dictionary<DateTimeCalendarModePair, WeakReference> WeakRefElementProxyStorage { get; } = new();


    int IGridProvider.ColumnCount
    {
        get
        {
            if (OwningGrid != null) return OwningGrid.ColumnDefinitions.Count;

            return 0;
        }
    }

    int IGridProvider.RowCount
    {
        get
        {
            if (OwningGrid != null)
            {
                if (OwningCalendar.DisplayMode == CalendarMode.Month)
                    // In Month DisplayMode, since first row is DayTitles, we return the RowCount-1
                    return Math.Max(0, OwningGrid.RowDefinitions.Count - 1);

                return OwningGrid.RowDefinitions.Count;
            }

            return 0;
        }
    }

    IRawElementProviderSimple IGridProvider.GetItem(int row, int column)
    {
        if (OwningCalendar.DisplayMode == CalendarMode.Month)
            // In Month DisplayMode, since first row is DayTitles, we increment the row number by 1
            row++;

        if (OwningGrid != null && row >= 0 && row < OwningGrid.RowDefinitions.Count && column >= 0 &&
            column < OwningGrid.ColumnDefinitions.Count)
            foreach (UIElement child in OwningGrid.Children)
            {
                var childRow = (int)child.GetValue(Grid.RowProperty);
                var childColumn = (int)child.GetValue(Grid.ColumnProperty);
                if (childRow == row && childColumn == column)
                {
                    var dataContext = (child as FrameworkElement).DataContext;
                    if (dataContext is DateTime date)
                    {
                        AutomationPeer peer = GetOrCreateDateTimeAutomationPeer(date, OwningCalendar.DisplayMode);
                        return ProviderFromPeer(peer);
                    }
                }
            }

        return null;
    }


    IRawElementProviderSimple IItemContainerProvider.FindItemByProperty(IRawElementProviderSimple startAfterProvider,
        int propertyId, object value)
    {
        DateTimeAutomationPeer startAfterDatePeer = null;

        if (startAfterProvider != null)
        {
            startAfterDatePeer = PeerFromProvider(startAfterProvider) as DateTimeAutomationPeer;
            // if provider is not null, peer must exist
            if (startAfterDatePeer == null) throw new InvalidOperationException(SR.InavalidStartItem);
        }

        DateTime? nextDate = null;
        CalendarMode currentMode = 0;

        if (propertyId == SelectionItemPatternIdentifiers.IsSelectedProperty.Id)
        {
            currentMode = CalendarMode.Month;
            nextDate = GetNextSelectedDate(startAfterDatePeer, (bool)value);
        }
        else if (propertyId == AutomationElementIdentifiers.NameProperty.Id)
        {
            // finds the button for the given DateTime
            var format = DateTimeHelper.GetCurrentDateFormat();
            if (DateTime.TryParse(value as string, format, DateTimeStyles.None, out var parsedDate))
                nextDate = parsedDate;

            if (!nextDate.HasValue || (startAfterDatePeer != null && nextDate <= startAfterDatePeer.Date))
                throw new InvalidOperationException(SR.CalendarNamePropertyValueNotValid);

            currentMode = startAfterDatePeer != null ? startAfterDatePeer.ButtonMode : OwningCalendar.DisplayMode;
        }
        else if (propertyId == 0 || propertyId == AutomationElementIdentifiers.ControlTypeProperty.Id)
        {
            // propertyId = 0 returns the button next to the startAfter or the DisplayDate if startAfter is null
            // All items here are buttons, so same behaviour as propertyId = 0
            if (propertyId == AutomationElementIdentifiers.ControlTypeProperty.Id &&
                (int)value != ControlType.Button.Id) return null;
            currentMode = startAfterDatePeer != null ? startAfterDatePeer.ButtonMode : OwningCalendar.DisplayMode;
            nextDate = GetNextDate(startAfterDatePeer, currentMode);
        }
        else
        {
            throw new ArgumentException(SR.PropertyNotSupported);
        }

        if (nextDate.HasValue)
        {
            AutomationPeer nextPeer = GetOrCreateDateTimeAutomationPeer(nextDate.Value, currentMode);
            if (nextPeer != null) return ProviderFromPeer(nextPeer);
        }

        return null;
    }


    int IMultipleViewProvider.CurrentView => (int)OwningCalendar.DisplayMode;

    int[] IMultipleViewProvider.GetSupportedViews()
    {
        int[] supportedViews =
        [
            (int)CalendarMode.Month,
            (int)CalendarMode.Year,
            (int)CalendarMode.Decade
        ];
        return supportedViews;
    }

    string IMultipleViewProvider.GetViewName(int viewId)
    {
        switch (viewId)
        {
            case 0:
            {
                return SR.CalendarAutomationPeer_MonthMode;
            }

            case 1:
            {
                return SR.CalendarAutomationPeer_YearMode;
            }

            case 2:
            {
                return SR.CalendarAutomationPeer_DecadeMode;
            }
        }

        return string.Empty;
    }

    void IMultipleViewProvider.SetCurrentView(int viewId)
    {
        OwningCalendar.DisplayMode = (CalendarMode)viewId;
    }


    bool ISelectionProvider.CanSelectMultiple =>
        OwningCalendar.SelectionMode is CalendarSelectionMode.SingleRange or CalendarSelectionMode.MultipleRange;

    bool ISelectionProvider.IsSelectionRequired => false;

    IRawElementProviderSimple[] ISelectionProvider.GetSelection()
    {
        List<IRawElementProviderSimple> providers = new();

        foreach (var date in OwningCalendar.SelectedDates)
        {
            AutomationPeer peer = GetOrCreateDateTimeAutomationPeer(date, CalendarMode.Month);
            providers.Add(ProviderFromPeer(peer));
        }

        if (providers.Count > 0) return [.. providers];

        return null;
    }


    RowOrColumnMajor ITableProvider.RowOrColumnMajor => RowOrColumnMajor.RowMajor;

    IRawElementProviderSimple[] ITableProvider.GetColumnHeaders()
    {
        if (OwningCalendar.DisplayMode == CalendarMode.Month)
        {
            List<IRawElementProviderSimple> providers = new();

            foreach (UIElement child in OwningGrid.Children)
            {
                var childRow = (int)child.GetValue(Grid.RowProperty);

                if (childRow == 0)
                {
                    var peer = CreatePeerForElement(child);

                    if (peer != null) providers.Add(ProviderFromPeer(peer));
                }
            }

            if (providers.Count > 0) return [.. providers];
        }

        return null;
    }

    // If WeekNumber functionality is supported by Calendar in the future,
    // this method should return weeknumbers
    IRawElementProviderSimple[] ITableProvider.GetRowHeaders()
    {
        return null;
    }


    public override object GetPattern(PatternInterface patternInterface)
    {
        switch (patternInterface)
        {
            case PatternInterface.Grid:
            case PatternInterface.Table:
            case PatternInterface.MultipleView:
            case PatternInterface.Selection:
            case PatternInterface.ItemContainer:
            {
                if (OwningGrid != null) return this;

                break;
            }
        }

        return base.GetPattern(patternInterface);
    }


    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Calendar;
    }

    protected override List<AutomationPeer> GetChildrenCore()
    {
        if (OwningCalendar.MonthControl == null) return null;

        List<AutomationPeer> peers = new();
        Dictionary<DateTimeCalendarModePair, DateTimeAutomationPeer> newChildren = new();

        // Step 1: Add previous, header and next buttons
        AutomationPeer buttonPeer;
        buttonPeer = CreatePeerForElement(OwningCalendar.MonthControl.PreviousButton);
        if (buttonPeer != null) peers.Add(buttonPeer);
        buttonPeer = CreatePeerForElement(OwningCalendar.MonthControl.HeaderButton);
        if (buttonPeer != null) peers.Add(buttonPeer);
        buttonPeer = CreatePeerForElement(OwningCalendar.MonthControl.NextButton);
        if (buttonPeer != null) peers.Add(buttonPeer);

        // Step 2: Add Calendar Buttons depending on the Calendar.DisplayMode
        DateTime date;
        DateTimeAutomationPeer peer;
        foreach (UIElement child in OwningGrid.Children)
        {
            var childRow = (int)child.GetValue(Grid.RowProperty);
            // first row is day titles
            if (OwningCalendar.DisplayMode == CalendarMode.Month && childRow == 0)
            {
                var dayTitlePeer = CreatePeerForElement(child);
                if (dayTitlePeer != null) peers.Add(dayTitlePeer);
            }
            else
            {
                if (child is Button owningButton && owningButton.DataContext is DateTime)
                {
                    date = (DateTime)owningButton.DataContext;
                    peer = GetOrCreateDateTimeAutomationPeer(date, OwningCalendar.DisplayMode, /*addParentInfo*/ false);
                    peers.Add(peer);

                    DateTimeCalendarModePair key = new(date, OwningCalendar.DisplayMode);
                    newChildren.Add(key, peer);
                }
            }
        }

        DateTimePeers = newChildren;
        return peers;
    }

    protected override string GetClassNameCore()
    {
        return Owner.GetType().Name;
    }

    protected override void SetFocusCore()
    {
        var owner = OwningCalendar;
        if (owner.Focusable)
        {
            if (!owner.Focus())
            {
                DateTime focusedDate;
                // Focus should have moved to either SelectedDate or DisplayDate
                if (owner.SelectedDate.HasValue &&
                    DateTimeHelper.CompareYearMonth(owner.SelectedDate.Value, owner.DisplayDateInternal) == 0)
                    focusedDate = owner.SelectedDate.Value;
                else
                    focusedDate = owner.DisplayDate;

                var focusedItem =
                    GetOrCreateDateTimeAutomationPeer(focusedDate, owner.DisplayMode, /*addParentInfo*/ false);
                FrameworkElement focusedButton = focusedItem.OwningButton;

                if (focusedButton == null || !focusedButton.IsKeyboardFocused)
                    throw new InvalidOperationException(SR.SetFocusFailed);
            }
        }
        else
        {
            throw new InvalidOperationException(SR.SetFocusFailed);
        }
    }


    private DateTimeAutomationPeer GetOrCreateDateTimeAutomationPeer(DateTime date, CalendarMode buttonMode)
    {
        return GetOrCreateDateTimeAutomationPeer(date, buttonMode, /*addParentInfo*/ true);
    }

    private DateTimeAutomationPeer GetOrCreateDateTimeAutomationPeer(DateTime date, CalendarMode buttonMode,
        bool addParentInfo)
    {
        // try to reuse old peer if it exists either in Current AT or in WeakRefStorage of Peers being sent to Client
        DateTimeCalendarModePair key = new(date, buttonMode);
        DateTimePeers.TryGetValue(key, out var peer);

        if (peer == null)
        {
            peer = GetPeerFromWeakRefStorage(key);
            if (peer != null && !addParentInfo)
            {
                // As cached peer is getting used it must be invalidated. addParentInfo check ensures that call is coming from GetChildrenCore
                peer.AncestorsInvalid = false;
                peer.ChildrenValid = false;
            }
        }

        if (peer == null)
        {
            peer = new DateTimeAutomationPeer(date, OwningCalendar, buttonMode);

            // Sets hwnd and parent info
            if (addParentInfo) peer?.TrySetParentInfo(this);
        }

        // Set EventsSource if visual exists
        AutomationPeer wrapperPeer = peer.WrapperPeer;
        wrapperPeer?.EventsSource = peer;

        return peer;
    }

    // Provides Peer if exist in Weak Reference Storage
    private DateTimeAutomationPeer GetPeerFromWeakRefStorage(DateTimeCalendarModePair dateTimeCalendarModePairKey)
    {
        DateTimeAutomationPeer returnPeer = null;
        WeakRefElementProxyStorage.TryGetValue(dateTimeCalendarModePairKey, out var weakRefEP);

        if (weakRefEP != null)
        {
            if (weakRefEP.Target is ElementProxy provider)
            {
                returnPeer = PeerFromProvider(provider) as DateTimeAutomationPeer;
                if (returnPeer == null)
                    WeakRefElementProxyStorage.Remove(dateTimeCalendarModePairKey);
            }
            else
            {
                WeakRefElementProxyStorage.Remove(dateTimeCalendarModePairKey);
            }
        }

        return returnPeer;
    }

    // Called by DateTimeAutomationPeer
    internal void AddProxyToWeakRefStorage(WeakReference wr, DateTimeAutomationPeer dateTimePeer)
    {
        DateTimeCalendarModePair key = new(dateTimePeer.Date, dateTimePeer.ButtonMode);

        if (GetPeerFromWeakRefStorage(key) == null)
            WeakRefElementProxyStorage.Add(key, wr);
    }


    internal void RaiseSelectionEvents(SelectionChangedEventArgs e)
    {
        var numSelected = OwningCalendar.SelectedDates.Count;
        var numAdded = e.AddedItems.Count;

        if (ListenerExists(AutomationEvents.SelectionItemPatternOnElementSelected) && numSelected == 1 && numAdded == 1)
        {
            var peer = GetOrCreateDateTimeAutomationPeer((DateTime)e.AddedItems[0], CalendarMode.Month);
            peer?.RaiseAutomationEvent(AutomationEvents.SelectionItemPatternOnElementSelected);
        }
        else
        {
            if (ListenerExists(AutomationEvents.SelectionItemPatternOnElementAddedToSelection))
                foreach (DateTime date in e.AddedItems)
                {
                    var peer = GetOrCreateDateTimeAutomationPeer(date, CalendarMode.Month);
                    peer?.RaiseAutomationEvent(AutomationEvents.SelectionItemPatternOnElementAddedToSelection);
                }
        }

        if (ListenerExists(AutomationEvents.SelectionItemPatternOnElementRemovedFromSelection))
            foreach (DateTime date in e.RemovedItems)
            {
                var peer = GetOrCreateDateTimeAutomationPeer(date, CalendarMode.Month);
                peer?.RaiseAutomationEvent(AutomationEvents.SelectionItemPatternOnElementRemovedFromSelection);
            }
    }

    private DateTime? GetNextDate(DateTimeAutomationPeer currentDatePeer, CalendarMode currentMode)
    {
        DateTime? nextDate = null;

        var startDate = currentDatePeer != null ? currentDatePeer.Date : OwningCalendar.DisplayDate;

        if (currentMode == CalendarMode.Month)
            nextDate = startDate.AddDays(1);
        else if (currentMode == CalendarMode.Year)
            nextDate = startDate.AddMonths(1);
        else if (currentMode == CalendarMode.Decade)
            nextDate = startDate.AddYears(1);

        return nextDate;
    }

    private DateTime? GetNextSelectedDate(DateTimeAutomationPeer currentDatePeer, bool isSelected)
    {
        var startDate = currentDatePeer != null ? currentDatePeer.Date : OwningCalendar.DisplayDate;

        if (isSelected)
        {
            // If SelectedDates is empty or startDate is beyond last SelectedDate
            if (!OwningCalendar.SelectedDates.MaximumDate.HasValue ||
                OwningCalendar.SelectedDates.MaximumDate <= startDate) return null;
            // startDate is before first SelectedDate
            if (OwningCalendar.SelectedDates.MinimumDate.HasValue &&
                startDate < OwningCalendar.SelectedDates.MinimumDate) return OwningCalendar.SelectedDates.MinimumDate;
        }

        while (true)
        {
            startDate = startDate.AddDays(1);
            if (OwningCalendar.SelectedDates.Contains(startDate) == isSelected) break;
        }

        return startDate;
    }
}

internal struct DateTimeCalendarModePair
{
    internal DateTimeCalendarModePair(DateTime date, CalendarMode mode)
    {
        ButtonMode = mode;
        Date = date;
    }

    private CalendarMode ButtonMode;
    private DateTime Date;
}