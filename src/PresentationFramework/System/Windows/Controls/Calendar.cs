// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using MS.Internal.Telemetry.PresentationFramework;

namespace System.Windows.Controls;

[TemplatePart(Name = ElementRoot, Type = typeof(Panel))]
[TemplatePart(Name = ElementMonth, Type = typeof(CalendarItem))]
public class Calendar : Control
{
    private const string ElementRoot = "PART_Root";
    private const string ElementMonth = "PART_CalendarItem";

    private const int COLS = 7;
    private const int ROWS = 7;
    private const int YEAR_ROWS = 3;
    private const int YEAR_COLS = 4;
    private const int YEARS_PER_DECADE = 10;


    public static readonly RoutedEvent SelectedDatesChangedEvent =
        EventManager.RegisterRoutedEvent("SelectedDatesChanged", RoutingStrategy.Direct,
            typeof(EventHandler<SelectionChangedEventArgs>), typeof(Calendar));

    public static readonly DependencyProperty CalendarButtonStyleProperty =
        DependencyProperty.Register(
            "CalendarButtonStyle",
            typeof(Style),
            typeof(Calendar));

    public static readonly DependencyProperty CalendarDayButtonStyleProperty =
        DependencyProperty.Register(
            "CalendarDayButtonStyle",
            typeof(Style),
            typeof(Calendar));

    public static readonly DependencyProperty CalendarItemStyleProperty =
        DependencyProperty.Register(
            "CalendarItemStyle",
            typeof(Style),
            typeof(Calendar));

    public static readonly DependencyProperty DisplayDateProperty =
        DependencyProperty.Register(
            "DisplayDate",
            typeof(DateTime),
            typeof(Calendar),
            new FrameworkPropertyMetadata(DateTime.MinValue, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnDisplayDateChanged, CoerceDisplayDate));

    public static readonly DependencyProperty DisplayDateEndProperty =
        DependencyProperty.Register(
            "DisplayDateEnd",
            typeof(DateTime?),
            typeof(Calendar),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnDisplayDateEndChanged, CoerceDisplayDateEnd));

    public static readonly DependencyProperty DisplayDateStartProperty =
        DependencyProperty.Register(
            "DisplayDateStart",
            typeof(DateTime?),
            typeof(Calendar),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnDisplayDateStartChanged, CoerceDisplayDateStart));

    public static readonly DependencyProperty DisplayModeProperty =
        DependencyProperty.Register(
            "DisplayMode",
            typeof(CalendarMode),
            typeof(Calendar),
            new FrameworkPropertyMetadata(CalendarMode.Month, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnDisplayModePropertyChanged),
            IsValidDisplayMode);

    public static readonly DependencyProperty FirstDayOfWeekProperty =
        DependencyProperty.Register(
            "FirstDayOfWeek",
            typeof(DayOfWeek),
            typeof(Calendar),
            new FrameworkPropertyMetadata(DateTimeHelper.GetCurrentDateFormat().FirstDayOfWeek,
                OnFirstDayOfWeekChanged),
            IsValidFirstDayOfWeek);

    public static readonly DependencyProperty IsTodayHighlightedProperty =
        DependencyProperty.Register(
            "IsTodayHighlighted",
            typeof(bool),
            typeof(Calendar),
            new FrameworkPropertyMetadata(true, OnIsTodayHighlightedChanged));

    public static readonly DependencyProperty SelectedDateProperty =
        DependencyProperty.Register(
            "SelectedDate",
            typeof(DateTime?),
            typeof(Calendar),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnSelectedDateChanged));

    public static readonly DependencyProperty SelectionModeProperty =
        DependencyProperty.Register(
            "SelectionMode",
            typeof(CalendarSelectionMode),
            typeof(Calendar),
            new FrameworkPropertyMetadata(CalendarSelectionMode.SingleDate, OnSelectionModeChanged),
            IsValidSelectionMode);

    private DateTime? _currentDate;
    private DateTime? _hoverEnd;


    private DateTime? _hoverStart;
    private bool _isShiftPressed;


    static Calendar()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(Calendar), new FrameworkPropertyMetadata(typeof(Calendar)));
        KeyboardNavigation.TabNavigationProperty.OverrideMetadata(typeof(Calendar),
            new FrameworkPropertyMetadata(KeyboardNavigationMode.Once));
        KeyboardNavigation.DirectionalNavigationProperty.OverrideMetadata(typeof(Calendar),
            new FrameworkPropertyMetadata(KeyboardNavigationMode.Contained));
        LanguageProperty.OverrideMetadata(typeof(Calendar), new FrameworkPropertyMetadata(OnLanguageChanged));

        EventManager.RegisterClassHandler(typeof(Calendar), GotFocusEvent, new RoutedEventHandler(OnGotFocus));

        ControlsTraceLogger.AddControl(TelemetryControls.Calendar);
    }

    public Calendar()
    {
        BlackoutDates = new CalendarBlackoutDatesCollection(this);
        SelectedDates = new SelectedDatesCollection(this);
        SetCurrentValueInternal(DisplayDateProperty, DateTime.Today);
    }


    public CalendarBlackoutDatesCollection BlackoutDates { get; }


    public Style CalendarButtonStyle
    {
        get => (Style)GetValue(CalendarButtonStyleProperty);
        set => SetValue(CalendarButtonStyleProperty, value);
    }


    public Style CalendarDayButtonStyle
    {
        get => (Style)GetValue(CalendarDayButtonStyleProperty);
        set => SetValue(CalendarDayButtonStyleProperty, value);
    }


    public Style CalendarItemStyle
    {
        get => (Style)GetValue(CalendarItemStyleProperty);
        set => SetValue(CalendarItemStyleProperty, value);
    }


    public DateTime DisplayDate
    {
        get => (DateTime)GetValue(DisplayDateProperty);
        set => SetValue(DisplayDateProperty, value);
    }


    public DateTime? DisplayDateEnd
    {
        get => (DateTime?)GetValue(DisplayDateEndProperty);
        set => SetValue(DisplayDateEndProperty, value);
    }


    public DateTime? DisplayDateStart
    {
        get => (DateTime?)GetValue(DisplayDateStartProperty);
        set => SetValue(DisplayDateStartProperty, value);
    }


    public CalendarMode DisplayMode
    {
        get => (CalendarMode)GetValue(DisplayModeProperty);
        set => SetValue(DisplayModeProperty, value);
    }


    public DayOfWeek FirstDayOfWeek
    {
        get => (DayOfWeek)GetValue(FirstDayOfWeekProperty);
        set => SetValue(FirstDayOfWeekProperty, value);
    }


    public bool IsTodayHighlighted
    {
        get => (bool)GetValue(IsTodayHighlightedProperty);
        set => SetValue(IsTodayHighlightedProperty, value);
    }


    public DateTime? SelectedDate
    {
        get => (DateTime?)GetValue(SelectedDateProperty);
        set => SetValue(SelectedDateProperty, value);
    }


    // Should it be of type ObservableCollection?

    public SelectedDatesCollection SelectedDates { get; }


    public CalendarSelectionMode SelectionMode
    {
        get => (CalendarSelectionMode)GetValue(SelectionModeProperty);
        set => SetValue(SelectionModeProperty, value);
    }


    internal bool DatePickerDisplayDateFlag { get; set; }

    internal DateTime DisplayDateInternal { get; private set; }

    internal DateTime DisplayDateEndInternal => DisplayDateEnd.GetValueOrDefault(DateTime.MaxValue);

    internal DateTime DisplayDateStartInternal => DisplayDateStart.GetValueOrDefault(DateTime.MinValue);

    internal DateTime CurrentDate
    {
        get => _currentDate.GetValueOrDefault(DisplayDateInternal);
        set => _currentDate = value;
    }

    internal DateTime? HoverStart
    {
        get => SelectionMode == CalendarSelectionMode.None ? null : _hoverStart;

        set => _hoverStart = value;
    }

    internal DateTime? HoverEnd
    {
        get => SelectionMode == CalendarSelectionMode.None ? null : _hoverEnd;

        set => _hoverEnd = value;
    }

    internal CalendarItem MonthControl { get; private set; }

    internal DateTime DisplayMonth => DateTimeHelper.DiscardDayTime(DisplayDate);

    internal DateTime DisplayYear => new(DisplayDate.Year, 1, 1);

    public event EventHandler<SelectionChangedEventArgs> SelectedDatesChanged
    {
        add => AddHandler(SelectedDatesChangedEvent, value);
        remove => RemoveHandler(SelectedDatesChangedEvent, value);
    }

    public event EventHandler<CalendarDateChangedEventArgs> DisplayDateChanged;

    public event EventHandler<CalendarModeChangedEventArgs> DisplayModeChanged;

    public event EventHandler<EventArgs> SelectionModeChanged;

    private static void OnDisplayDateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var c = d as Calendar;
        Debug.Assert(c != null);

        c.DisplayDateInternal = DateTimeHelper.DiscardDayTime((DateTime)e.NewValue);
        c.UpdateCellItems();
        c.OnDisplayDateChanged(new CalendarDateChangedEventArgs((DateTime)e.OldValue, (DateTime)e.NewValue));
    }

    private static object CoerceDisplayDate(DependencyObject d, object value)
    {
        var c = d as Calendar;

        var date = (DateTime)value;
        if (c.DisplayDateStart.HasValue && date < c.DisplayDateStart.Value)
            value = c.DisplayDateStart.Value;
        else if (c.DisplayDateEnd.HasValue && date > c.DisplayDateEnd.Value) value = c.DisplayDateEnd.Value;

        return value;
    }

    private static void OnDisplayDateEndChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var c = d as Calendar;
        Debug.Assert(c != null);

        c.CoerceValue(DisplayDateProperty);
        c.UpdateCellItems();
    }

    private static object CoerceDisplayDateEnd(DependencyObject d, object value)
    {
        var c = d as Calendar;

        var date = (DateTime?)value;

        if (date.HasValue)
        {
            if (c.DisplayDateStart.HasValue && date.Value < c.DisplayDateStart.Value) value = c.DisplayDateStart;

            var maxSelectedDate = c.SelectedDates.MaximumDate;
            if (maxSelectedDate.HasValue && date.Value < maxSelectedDate.Value) value = maxSelectedDate;
        }

        return value;
    }

    private static void OnDisplayDateStartChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var c = d as Calendar;
        Debug.Assert(c != null);

        c.CoerceValue(DisplayDateEndProperty);
        c.CoerceValue(DisplayDateProperty);
        c.UpdateCellItems();
    }

    private static object CoerceDisplayDateStart(DependencyObject d, object value)
    {
        var c = d as Calendar;

        var date = (DateTime?)value;

        if (date.HasValue)
        {
            var minSelectedDate = c.SelectedDates.MinimumDate;
            if (minSelectedDate.HasValue && date.Value > minSelectedDate.Value) value = minSelectedDate;
        }

        return value;
    }

    private static void OnDisplayModePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var c = d as Calendar;
        Debug.Assert(c != null);
        var mode = (CalendarMode)e.NewValue;
        var oldMode = (CalendarMode)e.OldValue;
        var monthControl = c.MonthControl;

        switch (mode)
        {
            case CalendarMode.Month:
            {
                if (oldMode is CalendarMode.Year or CalendarMode.Decade)
                {
                    // Cancel highlight when switching to month display mode
                    c.HoverStart = c.HoverEnd = null;
                    c.CurrentDate = c.DisplayDate;
                }

                c.UpdateCellItems();
                break;
            }

            case CalendarMode.Year:
            case CalendarMode.Decade:
                if (oldMode == CalendarMode.Month) c.SetCurrentValueInternal(DisplayDateProperty, c.CurrentDate);

                c.UpdateCellItems();
                break;

            default:
                Debug.Assert(false);
                break;
        }

        c.OnDisplayModeChanged(new CalendarModeChangedEventArgs((CalendarMode)e.OldValue, mode));
    }

    private static void OnFirstDayOfWeekChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var c = d as Calendar;
        c.UpdateCellItems();
    }

    private static void OnIsTodayHighlightedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var c = d as Calendar;

        var i = DateTimeHelper.CompareYearMonth(c.DisplayDateInternal, DateTime.Today);

        if (i is > -2 and < 2) c.UpdateCellItems();
    }


    private static void OnLanguageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var c = d as Calendar;
        if (DependencyPropertyHelper.GetValueSource(d, FirstDayOfWeekProperty).BaseValueSource ==
            BaseValueSource.Default)
        {
            c.SetCurrentValueInternal(FirstDayOfWeekProperty,
                DateTimeHelper.GetDateFormat(DateTimeHelper.GetCulture(c)).FirstDayOfWeek);
            c.UpdateCellItems();
        }
    }

    private static void OnSelectedDateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var c = d as Calendar;
        Debug.Assert(c != null);

        if (c.SelectionMode != CalendarSelectionMode.None || e.NewValue == null)
        {
            DateTime? addedDate;

            addedDate = (DateTime?)e.NewValue;

            if (IsValidDateSelection(c, addedDate))
            {
                if (!addedDate.HasValue)
                {
                    c.SelectedDates.ClearInternal(true /*fireChangeNotification*/);
                }
                else
                {
                    if (addedDate.HasValue && !(c.SelectedDates.Count > 0 && c.SelectedDates[0] == addedDate.Value))
                    {
                        c.SelectedDates.ClearInternal();
                        c.SelectedDates.Add(addedDate.Value);
                    }
                }

                // We update the current date for only the Single mode.For the other modes it automatically gets updated
                if (c.SelectionMode == CalendarSelectionMode.SingleDate)
                {
                    if (addedDate.HasValue) c.CurrentDate = addedDate.Value;

                    c.UpdateCellItems();
                }
            }
            else
            {
                throw new ArgumentOutOfRangeException(nameof(d), SR.Calendar_OnSelectedDateChanged_InvalidValue);
            }
        }
        else
        {
            throw new InvalidOperationException(SR.Calendar_OnSelectedDateChanged_InvalidOperation);
        }
    }

    private static void OnSelectionModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var c = d as Calendar;
        Debug.Assert(c != null);

        c.HoverStart = c.HoverEnd = null;
        c.SelectedDates.ClearInternal(true /*fireChangeNotification*/);
        c.OnSelectionModeChanged(EventArgs.Empty);
    }


    internal event MouseButtonEventHandler DayButtonMouseUp;

    internal event RoutedEventHandler DayOrMonthPreviewKeyDown;


    public override void OnApplyTemplate()
    {
        MonthControl?.Owner = null;

        base.OnApplyTemplate();

        MonthControl = GetTemplateChild(ElementMonth) as CalendarItem;

        MonthControl?.Owner = this;

        CurrentDate = DisplayDate;
        UpdateCellItems();
    }

    public override string ToString()
    {
        if (SelectedDate != null)
            return SelectedDate.Value.ToString(DateTimeHelper.GetDateFormat(DateTimeHelper.GetCulture(this)));

        return string.Empty;
    }


    protected virtual void OnSelectedDatesChanged(SelectionChangedEventArgs e)
    {
        RaiseEvent(e);
    }

    protected virtual void OnDisplayDateChanged(CalendarDateChangedEventArgs e)
    {
        var handler = DisplayDateChanged;
        if (handler != null) handler(this, e);
    }

    protected virtual void OnDisplayModeChanged(CalendarModeChangedEventArgs e)
    {
        var handler = DisplayModeChanged;

        if (handler != null) handler(this, e);
    }

    protected virtual void OnSelectionModeChanged(EventArgs e)
    {
        var handler = SelectionModeChanged;

        if (handler != null) handler(this, e);
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new CalendarAutomationPeer(this);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (!e.Handled) e.Handled = ProcessCalendarKey(e);
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (!e.Handled)
            if (e.Key is Key.LeftShift or Key.RightShift)
                ProcessShiftKeyUp();
    }


    internal CalendarDayButton FindDayButtonFromDay(DateTime day)
    {
        if (MonthControl != null)
            foreach (var b in MonthControl.GetCalendarDayButtons())
                if (b.DataContext is DateTime)
                    if (DateTimeHelper.CompareDays((DateTime)b.DataContext, day) == 0)
                        return b;

        return null;
    }

    internal static bool IsValidDateSelection(Calendar cal, object value)
    {
        return value == null || !cal.BlackoutDates.Contains((DateTime)value);
    }

    internal void OnDayButtonMouseUp(MouseButtonEventArgs e)
    {
        var handler = DayButtonMouseUp;
        if (null != handler) handler(this, e);
    }

    internal void OnDayOrMonthPreviewKeyDown(RoutedEventArgs e)
    {
        var handler = DayOrMonthPreviewKeyDown;
        if (null != handler) handler(this, e);
    }

    // If the day is a trailing day, Update the DisplayDate
    internal void OnDayClick(DateTime selectedDate)
    {
        if (SelectionMode == CalendarSelectionMode.None) CurrentDate = selectedDate;

        if (DateTimeHelper.CompareYearMonth(selectedDate, DisplayDateInternal) != 0)
        {
            MoveDisplayTo(selectedDate);
        }
        else
        {
            UpdateCellItems();
            FocusDate(selectedDate);
        }
    }

    internal void OnCalendarButtonPressed(CalendarButton b, bool switchDisplayMode)
    {
        if (b.DataContext is DateTime d)
        {
            DateTime? newDate = null;
            var newMode = CalendarMode.Month;

            switch (DisplayMode)
            {
                case CalendarMode.Month:
                {
                    Debug.Assert(false);
                    break;
                }

                case CalendarMode.Year:
                {
                    newDate = DateTimeHelper.SetYearMonth(DisplayDate, d);
                    newMode = CalendarMode.Month;
                    break;
                }

                case CalendarMode.Decade:
                {
                    newDate = DateTimeHelper.SetYear(DisplayDate, d.Year);
                    newMode = CalendarMode.Year;
                    break;
                }

                default:
                    Debug.Assert(false);
                    break;
            }

            if (newDate.HasValue)
            {
                DisplayDate = newDate.Value;
                if (switchDisplayMode)
                {
                    SetCurrentValueInternal(DisplayModeProperty, newMode);
                    FocusDate(DisplayMode == CalendarMode.Month ? CurrentDate : DisplayDate);
                }
            }
        }
    }

    private DateTime? GetDateOffset(DateTime date, int offset, CalendarMode displayMode)
    {
        DateTime? result = null;
        switch (displayMode)
        {
            case CalendarMode.Month:
            {
                result = DateTimeHelper.AddMonths(date, offset);
                break;
            }

            case CalendarMode.Year:
            {
                result = DateTimeHelper.AddYears(date, offset);
                break;
            }

            case CalendarMode.Decade:
            {
                result = DateTimeHelper.AddYears(DisplayDate, offset * YEARS_PER_DECADE);
                break;
            }

            default:
                Debug.Assert(false);
                break;
        }

        return result;
    }

    private void MoveDisplayTo(DateTime? date)
    {
        if (date.HasValue)
        {
            var d = date.Value.Date;
            switch (DisplayMode)
            {
                case CalendarMode.Month:
                {
                    SetCurrentValueInternal(DisplayDateProperty, DateTimeHelper.DiscardDayTime(d));
                    CurrentDate = d;
                    UpdateCellItems();

                    break;
                }

                case CalendarMode.Year:
                case CalendarMode.Decade:
                {
                    SetCurrentValueInternal(DisplayDateProperty, d);
                    UpdateCellItems();

                    break;
                }

                default:
                    Debug.Assert(false);
                    break;
            }

            FocusDate(d);
        }
    }

    internal void OnNextClick()
    {
        var nextDate = GetDateOffset(DisplayDate, 1, DisplayMode);
        if (nextDate.HasValue) MoveDisplayTo(DateTimeHelper.DiscardDayTime(nextDate.Value));
    }

    internal void OnPreviousClick()
    {
        var nextDate = GetDateOffset(DisplayDate, -1, DisplayMode);
        if (nextDate.HasValue) MoveDisplayTo(DateTimeHelper.DiscardDayTime(nextDate.Value));
    }

    internal void OnSelectedDatesCollectionChanged(SelectionChangedEventArgs e)
    {
        if (IsSelectionChanged(e))
        {
            if (AutomationPeer.ListenerExists(AutomationEvents.SelectionItemPatternOnElementSelected) ||
                AutomationPeer.ListenerExists(AutomationEvents.SelectionItemPatternOnElementAddedToSelection) ||
                AutomationPeer.ListenerExists(AutomationEvents.SelectionItemPatternOnElementRemovedFromSelection))
            {
                var peer = FrameworkElementAutomationPeer.FromElement(this) as CalendarAutomationPeer;
                peer?.RaiseSelectionEvents(e);
            }

            CoerceFromSelection();
            OnSelectedDatesChanged(e);
        }
    }

    internal void UpdateCellItems()
    {
        var monthControl = MonthControl;
        if (monthControl != null)
            switch (DisplayMode)
            {
                case CalendarMode.Month:
                {
                    monthControl.UpdateMonthMode();
                    break;
                }

                case CalendarMode.Year:
                {
                    monthControl.UpdateYearMode();
                    break;
                }

                case CalendarMode.Decade:
                {
                    monthControl.UpdateDecadeMode();
                    break;
                }

                default:
                    Debug.Assert(false);
                    break;
            }
    }


    private void CoerceFromSelection()
    {
        CoerceValue(DisplayDateStartProperty);
        CoerceValue(DisplayDateEndProperty);
        CoerceValue(DisplayDateProperty);
    }

    // This method adds the days that were selected by Keyboard to the SelectedDays Collection
    private void AddKeyboardSelection()
    {
        if (HoverStart != null)
        {
            SelectedDates.ClearInternal();

            // In keyboard selection, we are sure that the collection does not include any blackout days
            SelectedDates.AddRange(HoverStart.Value, CurrentDate);
        }
    }

    private static bool IsSelectionChanged(SelectionChangedEventArgs e)
    {
        if (e.AddedItems.Count != e.RemovedItems.Count) return true;

        foreach (DateTime addedDate in e.AddedItems)
            if (!e.RemovedItems.Contains(addedDate))
                return true;

        return false;
    }

    private static bool IsValidDisplayMode(object value)
    {
        var mode = (CalendarMode)value;

        return mode is CalendarMode.Month
            or CalendarMode.Year
            or CalendarMode.Decade;
    }

    internal static bool IsValidFirstDayOfWeek(object value)
    {
        var day = (DayOfWeek)value;

        return day is DayOfWeek.Sunday
            or DayOfWeek.Monday
            or DayOfWeek.Tuesday
            or DayOfWeek.Wednesday
            or DayOfWeek.Thursday
            or DayOfWeek.Friday
            or DayOfWeek.Saturday;
    }

    private static bool IsValidKeyboardSelection(Calendar cal, object value)
    {
        if (value == null) return true;

        if (cal.BlackoutDates.Contains((DateTime)value)) return false;

        return DateTime.Compare((DateTime)value, cal.DisplayDateStartInternal) >= 0 &&
               DateTime.Compare((DateTime)value, cal.DisplayDateEndInternal) <= 0;
    }

    private static bool IsValidSelectionMode(object value)
    {
        var mode = (CalendarSelectionMode)value;

        return mode is CalendarSelectionMode.SingleDate
            or CalendarSelectionMode.SingleRange
            or CalendarSelectionMode.MultipleRange
            or CalendarSelectionMode.None;
    }

    private void OnSelectedMonthChanged(DateTime? selectedMonth)
    {
        if (selectedMonth.HasValue)
        {
            Debug.Assert(DisplayMode == CalendarMode.Year);
            SetCurrentValueInternal(DisplayDateProperty, selectedMonth.Value);

            UpdateCellItems();

            FocusDate(selectedMonth.Value);
        }
    }

    private void OnSelectedYearChanged(DateTime? selectedYear)
    {
        if (selectedYear.HasValue)
        {
            Debug.Assert(DisplayMode == CalendarMode.Decade);
            SetCurrentValueInternal(DisplayDateProperty, selectedYear.Value);

            UpdateCellItems();

            FocusDate(selectedYear.Value);
        }
    }

    internal void FocusDate(DateTime date)
    {
        MonthControl?.FocusDate(date);
    }


    private static void OnGotFocus(object sender, RoutedEventArgs e)
    {
        // When Calendar gets focus move it to the DisplayDate
        var c = (Calendar)sender;
        if (!e.Handled && e.OriginalSource == c)
        {
            // This check is for the case where the DisplayDate is the first of the month
            // and the SelectedDate is in the middle of the month.  If you tab into the Calendar
            // the focus should go to the SelectedDate, not the DisplayDate.
            if (c.SelectedDate.HasValue &&
                DateTimeHelper.CompareYearMonth(c.SelectedDate.Value, c.DisplayDateInternal) == 0)
                c.FocusDate(c.SelectedDate.Value);
            else
                c.FocusDate(c.DisplayDate);

            e.Handled = true;
        }
    }

    private bool ProcessCalendarKey(KeyEventArgs e)
    {
        if (DisplayMode == CalendarMode.Month)
        {
            // If a blackout day is inactive, when clicked on it, the previous inactive day which is not a blackout day can get the focus.
            // In this case we should allow keyboard functions on that inactive day
            var currentDayButton = MonthControl?.GetCalendarDayButton(CurrentDate);

            if (DateTimeHelper.CompareYearMonth(CurrentDate, DisplayDateInternal) != 0 && currentDayButton != null &&
                !currentDayButton.IsInactive) return false;
        }

        CalendarKeyboardHelper.GetMetaKeyState(out var ctrl, out var shift);

        switch (e.Key)
        {
            case Key.Up:
            {
                ProcessUpKey(ctrl, shift);
                return true;
            }

            case Key.Down:
            {
                ProcessDownKey(ctrl, shift);
                return true;
            }

            case Key.Left:
            {
                ProcessLeftKey(shift);
                return true;
            }

            case Key.Right:
            {
                ProcessRightKey(shift);
                return true;
            }

            case Key.PageDown:
            {
                ProcessPageDownKey(shift);
                return true;
            }

            case Key.PageUp:
            {
                ProcessPageUpKey(shift);
                return true;
            }

            case Key.Home:
            {
                ProcessHomeKey(shift);
                return true;
            }

            case Key.End:
            {
                ProcessEndKey(shift);
                return true;
            }

            case Key.Enter:
            case Key.Space:
            {
                return ProcessEnterKey();
            }
        }

        return false;
    }

    private void ProcessDownKey(bool ctrl, bool shift)
    {
        switch (DisplayMode)
        {
            case CalendarMode.Month:
            {
                if (!ctrl || shift)
                {
                    var selectedDate = BlackoutDates.GetNonBlackoutDate(DateTimeHelper.AddDays(CurrentDate, COLS), 1);
                    ProcessSelection(shift, selectedDate);
                }

                break;
            }

            case CalendarMode.Year:
            {
                if (ctrl)
                {
                    SetCurrentValueInternal(DisplayModeProperty, CalendarMode.Month);
                    FocusDate(DisplayDate);
                }
                else
                {
                    var selectedMonth = DateTimeHelper.AddMonths(DisplayDate, YEAR_COLS);
                    OnSelectedMonthChanged(selectedMonth);
                }

                break;
            }

            case CalendarMode.Decade:
            {
                if (ctrl)
                {
                    SetCurrentValueInternal(DisplayModeProperty, CalendarMode.Year);
                    FocusDate(DisplayDate);
                }
                else
                {
                    var selectedYear = DateTimeHelper.AddYears(DisplayDate, YEAR_COLS);
                    OnSelectedYearChanged(selectedYear);
                }

                break;
            }
        }
    }

    private void ProcessEndKey(bool shift)
    {
        switch (DisplayMode)
        {
            case CalendarMode.Month:
            {
                DateTime? selectedDate = new DateTime(DisplayDateInternal.Year, DisplayDateInternal.Month, 1);

                if (DateTimeHelper.CompareYearMonth(DateTime.MaxValue, selectedDate.Value) > 0)
                {
                    // since DisplayDate is not equal to DateTime.MaxValue we are sure selectedDate is not null
                    selectedDate = DateTimeHelper.AddMonths(selectedDate.Value, 1).Value;
                    selectedDate = DateTimeHelper.AddDays(selectedDate.Value, -1).Value;
                }
                else
                {
                    selectedDate = DateTime.MaxValue;
                }

                ProcessSelection(shift, selectedDate);

                break;
            }

            case CalendarMode.Year:
            {
                DateTime selectedMonth = new(DisplayDate.Year, 12, 1);
                OnSelectedMonthChanged(selectedMonth);
                break;
            }

            case CalendarMode.Decade:
            {
                DateTime? selectedYear = new DateTime(DateTimeHelper.EndOfDecade(DisplayDate), 1, 1);
                OnSelectedYearChanged(selectedYear);
                break;
            }
        }
    }

    private bool ProcessEnterKey()
    {
        switch (DisplayMode)
        {
            case CalendarMode.Year:
            {
                SetCurrentValueInternal(DisplayModeProperty, CalendarMode.Month);
                FocusDate(DisplayDate);
                return true;
            }

            case CalendarMode.Decade:
            {
                SetCurrentValueInternal(DisplayModeProperty, CalendarMode.Year);
                FocusDate(DisplayDate);
                return true;
            }
        }

        return false;
    }

    private void ProcessHomeKey(bool shift)
    {
        switch (DisplayMode)
        {
            case CalendarMode.Month:
            {
                // Not all types of calendars start with Day1. If Non-Gregorian is supported check this:
                DateTime? selectedDate = new DateTime(DisplayDateInternal.Year, DisplayDateInternal.Month, 1);
                ProcessSelection(shift, selectedDate);
                break;
            }

            case CalendarMode.Year:
            {
                DateTime selectedMonth = new(DisplayDate.Year, 1, 1);
                OnSelectedMonthChanged(selectedMonth);
                break;
            }

            case CalendarMode.Decade:
            {
                DateTime? selectedYear = new DateTime(DateTimeHelper.DecadeOfDate(DisplayDate), 1, 1);
                OnSelectedYearChanged(selectedYear);
                break;
            }
        }
    }

    private void ProcessLeftKey(bool shift)
    {
        var moveAmmount = !IsRightToLeft ? -1 : 1;
        switch (DisplayMode)
        {
            case CalendarMode.Month:
            {
                var selectedDate =
                    BlackoutDates.GetNonBlackoutDate(DateTimeHelper.AddDays(CurrentDate, moveAmmount), moveAmmount);
                ProcessSelection(shift, selectedDate);
                break;
            }

            case CalendarMode.Year:
            {
                var selectedMonth = DateTimeHelper.AddMonths(DisplayDate, moveAmmount);
                OnSelectedMonthChanged(selectedMonth);
                break;
            }

            case CalendarMode.Decade:
            {
                var selectedYear = DateTimeHelper.AddYears(DisplayDate, moveAmmount);
                OnSelectedYearChanged(selectedYear);
                break;
            }
        }
    }

    private void ProcessPageDownKey(bool shift)
    {
        switch (DisplayMode)
        {
            case CalendarMode.Month:
            {
                var selectedDate = BlackoutDates.GetNonBlackoutDate(DateTimeHelper.AddMonths(CurrentDate, 1), 1);
                ProcessSelection(shift, selectedDate);
                break;
            }

            case CalendarMode.Year:
            {
                var selectedMonth = DateTimeHelper.AddYears(DisplayDate, 1);
                OnSelectedMonthChanged(selectedMonth);
                break;
            }

            case CalendarMode.Decade:
            {
                var selectedYear = DateTimeHelper.AddYears(DisplayDate, 10);
                OnSelectedYearChanged(selectedYear);
                break;
            }
        }
    }

    private void ProcessPageUpKey(bool shift)
    {
        switch (DisplayMode)
        {
            case CalendarMode.Month:
            {
                var selectedDate = BlackoutDates.GetNonBlackoutDate(DateTimeHelper.AddMonths(CurrentDate, -1), -1);
                ProcessSelection(shift, selectedDate);
                break;
            }

            case CalendarMode.Year:
            {
                var selectedMonth = DateTimeHelper.AddYears(DisplayDate, -1);
                OnSelectedMonthChanged(selectedMonth);
                break;
            }

            case CalendarMode.Decade:
            {
                var selectedYear = DateTimeHelper.AddYears(DisplayDate, -10);
                OnSelectedYearChanged(selectedYear);
                break;
            }
        }
    }

    private void ProcessRightKey(bool shift)
    {
        var moveAmmount = !IsRightToLeft ? 1 : -1;
        switch (DisplayMode)
        {
            case CalendarMode.Month:
            {
                var selectedDate =
                    BlackoutDates.GetNonBlackoutDate(DateTimeHelper.AddDays(CurrentDate, moveAmmount), moveAmmount);
                ProcessSelection(shift, selectedDate);
                break;
            }

            case CalendarMode.Year:
            {
                var selectedMonth = DateTimeHelper.AddMonths(DisplayDate, moveAmmount);
                OnSelectedMonthChanged(selectedMonth);
                break;
            }

            case CalendarMode.Decade:
            {
                var selectedYear = DateTimeHelper.AddYears(DisplayDate, moveAmmount);
                OnSelectedYearChanged(selectedYear);
                break;
            }
        }
    }

    private void ProcessSelection(bool shift, DateTime? lastSelectedDate)
    {
        if (SelectionMode == CalendarSelectionMode.None && lastSelectedDate != null)
        {
            OnDayClick(lastSelectedDate.Value);
            return;
        }

        if (lastSelectedDate != null && IsValidKeyboardSelection(this, lastSelectedDate.Value))
        {
            if (SelectionMode is CalendarSelectionMode.SingleRange or CalendarSelectionMode.MultipleRange)
            {
                SelectedDates.ClearInternal();
                if (shift)
                {
                    _isShiftPressed = true;
                    if (!HoverStart.HasValue) HoverStart = HoverEnd = CurrentDate;

                    // If we hit a BlackOutDay with keyboard we do not update the HoverEnd
                    CalendarDateRange range;

                    if (DateTime.Compare(HoverStart.Value, lastSelectedDate.Value) < 0)
                        range = new CalendarDateRange(HoverStart.Value, lastSelectedDate.Value);
                    else
                        range = new CalendarDateRange(lastSelectedDate.Value, HoverStart.Value);

                    if (!BlackoutDates.ContainsAny(range))
                    {
                        _currentDate = lastSelectedDate;
                        HoverEnd = lastSelectedDate;
                    }

                    OnDayClick(CurrentDate);
                }
                else
                {
                    HoverStart = HoverEnd = CurrentDate = lastSelectedDate.Value;
                    AddKeyboardSelection();
                    OnDayClick(lastSelectedDate.Value);
                }
            }
            else
            {
                // ON CLEAR
                CurrentDate = lastSelectedDate.Value;
                HoverStart = HoverEnd = null;
                if (SelectedDates.Count > 0)
                    SelectedDates[0] = lastSelectedDate.Value;
                else
                    SelectedDates.Add(lastSelectedDate.Value);

                OnDayClick(lastSelectedDate.Value);
            }

            UpdateCellItems();
        }
    }

    private void ProcessShiftKeyUp()
    {
        if (_isShiftPressed && (SelectionMode == CalendarSelectionMode.SingleRange ||
                                SelectionMode == CalendarSelectionMode.MultipleRange))
        {
            AddKeyboardSelection();
            _isShiftPressed = false;
            HoverStart = HoverEnd = null;
        }
    }

    private void ProcessUpKey(bool ctrl, bool shift)
    {
        switch (DisplayMode)
        {
            case CalendarMode.Month:
            {
                if (ctrl)
                {
                    SetCurrentValueInternal(DisplayModeProperty, CalendarMode.Year);
                    FocusDate(DisplayDate);
                }
                else
                {
                    var selectedDate = BlackoutDates.GetNonBlackoutDate(DateTimeHelper.AddDays(CurrentDate, -COLS), -1);
                    ProcessSelection(shift, selectedDate);
                }

                break;
            }

            case CalendarMode.Year:
            {
                if (ctrl)
                {
                    SetCurrentValueInternal(DisplayModeProperty, CalendarMode.Decade);
                    FocusDate(DisplayDate);
                }
                else
                {
                    var selectedMonth = DateTimeHelper.AddMonths(DisplayDate, -YEAR_COLS);
                    OnSelectedMonthChanged(selectedMonth);
                }

                break;
            }

            case CalendarMode.Decade:
            {
                if (!ctrl)
                {
                    var selectedYear = DateTimeHelper.AddYears(DisplayDate, -YEAR_COLS);
                    OnSelectedYearChanged(selectedYear);
                }

                break;
            }
        }
    }
}