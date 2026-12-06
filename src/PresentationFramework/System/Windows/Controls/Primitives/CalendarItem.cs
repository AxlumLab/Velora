// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Globalization;
using System.Windows.Data;
using System.Windows.Input;

namespace System.Windows.Controls.Primitives;

[TemplatePart(Name = ElementRoot, Type = typeof(FrameworkElement))]
[TemplatePart(Name = ElementHeaderButton, Type = typeof(Button))]
[TemplatePart(Name = ElementPreviousButton, Type = typeof(Button))]
[TemplatePart(Name = ElementNextButton, Type = typeof(Button))]
[TemplatePart(Name = ElementDayTitleTemplate, Type = typeof(DataTemplate))]
[TemplatePart(Name = ElementMonthView, Type = typeof(Grid))]
[TemplatePart(Name = ElementYearView, Type = typeof(Grid))]
[TemplatePart(Name = ElementDisabledVisual, Type = typeof(FrameworkElement))]
public sealed class CalendarItem : Control
{
    private const string ElementRoot = "PART_Root";
    private const string ElementHeaderButton = "PART_HeaderButton";
    private const string ElementPreviousButton = "PART_PreviousButton";
    private const string ElementNextButton = "PART_NextButton";
    private const string ElementDayTitleTemplate = "DayTitleTemplate";
    private const string ElementMonthView = "PART_MonthView";
    private const string ElementYearView = "PART_YearView";
    private const string ElementDisabledVisual = "PART_DisabledVisual";

    private const int COLS = 7;
    private const int ROWS = 7;
    private const int YEAR_COLS = 4;
    private const int YEAR_ROWS = 3;
    private const int NUMBER_OF_DAYS_IN_WEEK = 7;


    private static ComponentResourceKey _dayTitleTemplateResourceKey;

    private readonly Globalization.Calendar _calendar = new GregorianCalendar();
    private DataTemplate _dayTitleTemplate;
    private FrameworkElement _disabledVisual;
    private bool _isDayPressed;
    private bool _isMonthPressed;


    static CalendarItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(CalendarItem),
            new FrameworkPropertyMetadata(typeof(CalendarItem)));
        FocusableProperty.OverrideMetadata(typeof(CalendarItem), new FrameworkPropertyMetadata(false));
        KeyboardNavigation.TabNavigationProperty.OverrideMetadata(typeof(CalendarItem),
            new FrameworkPropertyMetadata(KeyboardNavigationMode.Once));
        KeyboardNavigation.DirectionalNavigationProperty.OverrideMetadata(typeof(CalendarItem),
            new FrameworkPropertyMetadata(KeyboardNavigationMode.Contained));

        IsEnabledProperty.OverrideMetadata(typeof(CalendarItem), new UIPropertyMetadata(OnVisualStatePropertyChanged));
    }


    internal Grid MonthView { get; private set; }

    internal Calendar Owner { get; set; }

    internal Grid YearView { get; private set; }


    private CalendarMode DisplayMode => Owner != null ? Owner.DisplayMode : CalendarMode.Month;

    internal Button HeaderButton { get; private set; }

    internal Button NextButton { get; private set; }

    internal Button PreviousButton { get; private set; }

    private DateTime DisplayDate => Owner != null ? Owner.DisplayDate : DateTime.Today;


    public static ComponentResourceKey DayTitleTemplateResourceKey
    {
        get
        {
            _dayTitleTemplateResourceKey ??= new ComponentResourceKey(typeof(CalendarItem), ElementDayTitleTemplate);

            return _dayTitleTemplateResourceKey;
        }
    }


    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        PreviousButton?.Click -= PreviousButton_Click;
        NextButton?.Click -= NextButton_Click;
        HeaderButton?.Click -= HeaderButton_Click;

        MonthView = GetTemplateChild(ElementMonthView) as Grid;
        YearView = GetTemplateChild(ElementYearView) as Grid;
        PreviousButton = GetTemplateChild(ElementPreviousButton) as Button;
        NextButton = GetTemplateChild(ElementNextButton) as Button;
        HeaderButton = GetTemplateChild(ElementHeaderButton) as Button;
        _disabledVisual = GetTemplateChild(ElementDisabledVisual) as FrameworkElement;

        // WPF Compat: Unlike SL, WPF is not able to get elements in template resources with GetTemplateChild()
        _dayTitleTemplate = null;
        if (Template != null && Template.Resources.Contains(DayTitleTemplateResourceKey))
            _dayTitleTemplate = Template.Resources[DayTitleTemplateResourceKey] as DataTemplate;

        if (PreviousButton != null)
        {
            // If the user does not provide a Content value in template, we provide a helper text that can be used in Accessibility
            // this text is not shown on the UI, just used for Accessibility purposes
            PreviousButton.Content ??= SR.Calendar_PreviousButtonName;

            PreviousButton.Click += PreviousButton_Click;
        }

        if (NextButton != null)
        {
            // If the user does not provide a Content value in template, we provide a helper text that can be used in Accessibility
            // this text is not shown on the UI, just used for Accessibility purposes
            NextButton.Content ??= SR.Calendar_NextButtonName;

            NextButton.Click += NextButton_Click;
        }

        HeaderButton?.Click += HeaderButton_Click;

        PopulateGrids();

        if (Owner != null)
            switch (Owner.DisplayMode)
            {
                case CalendarMode.Year:
                    UpdateYearMode();
                    break;
                case CalendarMode.Decade:
                    UpdateDecadeMode();
                    break;
                case CalendarMode.Month:
                    UpdateMonthMode();
                    break;

                default:
                    Debug.Assert(false);
                    break;
            }
        else
            UpdateMonthMode();
    }


    internal override void ChangeVisualState(bool useTransitions)
    {
        if (!IsEnabled)
            VisualStateManager.GoToState(this, VisualStates.StateDisabled, useTransitions);
        else
            VisualStateManager.GoToState(this, VisualStates.StateNormal, useTransitions);

        base.ChangeVisualState(useTransitions);
    }

    protected override void OnMouseUp(MouseButtonEventArgs e)
    {
        base.OnMouseUp(e);

        if (IsMouseCaptured) ReleaseMouseCapture();

        _isMonthPressed = false;
        _isDayPressed = false;

        // In Month mode, we may need to end a drag selection even if  the mouse up isn't on the calendar.
        if (!e.Handled &&
            Owner.DisplayMode == CalendarMode.Month &&
            Owner.HoverEnd.HasValue)
            FinishSelection(Owner.HoverEnd.Value);
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);

        if (!IsMouseCaptured)
        {
            _isDayPressed = false;
            _isMonthPressed = false;
        }
    }


    internal void UpdateDecadeMode()
    {
        DateTime selectedYear;

        if (Owner != null)
            selectedYear = Owner.DisplayYear;
        else
            selectedYear = DateTime.Today;

        var decade = GetDecadeForDecadeMode(selectedYear);
        var decadeEnd = decade + 9;

        SetDecadeModeHeaderButton(decade);
        SetDecadeModePreviousButton(decade);
        SetDecadeModeNextButton(decadeEnd);

        if (YearView != null) SetYearButtons(decade, decadeEnd);
    }

    internal void UpdateMonthMode()
    {
        SetMonthModeHeaderButton();
        SetMonthModePreviousButton();
        SetMonthModeNextButton();

        if (MonthView != null)
        {
            SetMonthModeDayTitles();
            SetMonthModeCalendarDayButtons();
            AddMonthModeHighlight();
        }
    }

    internal void UpdateYearMode()
    {
        SetYearModeHeaderButton();
        SetYearModePreviousButton();
        SetYearModeNextButton();

        if (YearView != null) SetYearModeMonthButtons();
    }

    internal IEnumerable<CalendarDayButton> GetCalendarDayButtons()
    {
        // should be updated if we support MultiCalendar
        var count = ROWS * COLS;
        if (MonthView != null)
        {
            var dayButtonsHost = MonthView.Children;
            for (var childIndex = COLS; childIndex < count; childIndex++)
                if (dayButtonsHost[childIndex] is CalendarDayButton b)
                    yield return b;
        }
    }

    internal CalendarDayButton GetFocusedCalendarDayButton()
    {
        foreach (var b in GetCalendarDayButtons())
            if (b != null && b.IsFocused)
                return b;

        return null;
    }

    internal CalendarDayButton GetCalendarDayButton(DateTime date)
    {
        foreach (var b in GetCalendarDayButtons())
            if (b != null && b.DataContext is DateTime)
                if (DateTimeHelper.CompareDays(date, (DateTime)b.DataContext) == 0)
                    return b;

        return null;
    }

    internal CalendarButton GetCalendarButton(DateTime date, CalendarMode mode)
    {
        Debug.Assert(mode != CalendarMode.Month);

        foreach (var b in GetCalendarButtons())
            if (b != null && b.DataContext is DateTime)
            {
                if (mode == CalendarMode.Year)
                {
                    if (DateTimeHelper.CompareYearMonth(date, (DateTime)b.DataContext) == 0) return b;
                }
                else
                {
                    if (date.Year == ((DateTime)b.DataContext).Year) return b;
                }
            }

        return null;
    }

    internal CalendarButton GetFocusedCalendarButton()
    {
        foreach (var b in GetCalendarButtons())
            if (b != null && b.IsFocused)
                return b;

        return null;
    }

    private IEnumerable<CalendarButton> GetCalendarButtons()
    {
        foreach (UIElement element in YearView.Children)
            if (element is CalendarButton b)
                yield return b;
    }

    internal void FocusDate(DateTime date)
    {
        FrameworkElement focusTarget = null;

        switch (DisplayMode)
        {
            case CalendarMode.Month:
            {
                focusTarget = GetCalendarDayButton(date);
                break;
            }

            case CalendarMode.Year:
            case CalendarMode.Decade:
            {
                focusTarget = GetCalendarButton(date, DisplayMode);
                break;
            }

            default:
            {
                Debug.Assert(false);
                break;
            }
        }

        if (focusTarget != null && !focusTarget.IsFocused)
            focusTarget.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
    }


    private int GetDecadeForDecadeMode(DateTime selectedYear)
    {
        var decade = DateTimeHelper.DecadeOfDate(selectedYear);

        // Adjust the decade value if the mouse move selection is on,
        // such that if first or last year among the children are selected
        // then return the current selected decade as is.
        if (_isMonthPressed && YearView != null)
        {
            var yearViewChildren = YearView.Children;
            var count = yearViewChildren.Count;

            if (count > 0)
                if (yearViewChildren[0] is CalendarButton child &&
                    child.DataContext is DateTime &&
                    ((DateTime)child.DataContext).Year == selectedYear.Year)
                    return decade + 10;

            if (count > 1)
                if (yearViewChildren[count - 1] is CalendarButton child &&
                    child.DataContext is DateTime &&
                    ((DateTime)child.DataContext).Year == selectedYear.Year)
                    return decade - 10;
        }

        return decade;
    }

    private void EndDrag(bool ctrl, DateTime selectedDate)
    {
        if (Owner != null)
        {
            Owner.CurrentDate = selectedDate;

            if (Owner.HoverStart.HasValue)
            {
                if (
                        ctrl &&
                        DateTime.Compare(Owner.HoverStart.Value, selectedDate) == 0 &&
                        (Owner.SelectionMode == CalendarSelectionMode.SingleDate ||
                         Owner.SelectionMode == CalendarSelectionMode.MultipleRange))
                    // Ctrl + single click = toggle
                    Owner.SelectedDates.Toggle(selectedDate);
                else
                    // this is selection with Mouse, we do not guarantee the range does not include BlackOutDates.
                    // Use the internal AddRange that omits BlackOutDates based on the SelectionMode
                    Owner.SelectedDates.AddRangeInternal(Owner.HoverStart.Value, selectedDate);

                Owner.OnDayClick(selectedDate);
            }
        }
    }

    private void CellOrMonth_PreviewKeyDown(object sender, RoutedEventArgs e)
    {
        Debug.Assert(e != null);

        if (Owner == null) return;

        Owner.OnDayOrMonthPreviewKeyDown(e);
    }

    private void Cell_Clicked(object sender, RoutedEventArgs e)
    {
        if (Owner == null) return;

        var b = sender as CalendarDayButton;
        Debug.Assert(b != null);

        if (b.DataContext is not DateTime) return;

        // If the day is a blackout day selection is not allowed
        if (!b.IsBlackedOut)
        {
            var clickedDate = (DateTime)b.DataContext;

            CalendarKeyboardHelper.GetMetaKeyState(out var ctrl, out var shift);

            switch (Owner.SelectionMode)
            {
                case CalendarSelectionMode.None:
                {
                    break;
                }

                case CalendarSelectionMode.SingleDate:
                {
                    if (!ctrl)
                        Owner.SelectedDate = clickedDate;
                    else
                        Owner.SelectedDates.Toggle(clickedDate);

                    break;
                }

                case CalendarSelectionMode.SingleRange:
                {
                    DateTime? lastDate = Owner.CurrentDate;
                    Owner.SelectedDates.ClearInternal(true /*fireChangeNotification*/);
                    if (shift && lastDate.HasValue)
                    {
                        Owner.SelectedDates.AddRangeInternal(lastDate.Value, clickedDate);
                    }
                    else
                    {
                        Owner.SelectedDate = clickedDate;
                        Owner.HoverStart = null;
                        Owner.HoverEnd = null;
                    }

                    break;
                }

                case CalendarSelectionMode.MultipleRange:
                {
                    if (!ctrl) Owner.SelectedDates.ClearInternal(true /*fireChangeNotification*/);

                    if (shift)
                    {
                        Owner.SelectedDates.AddRangeInternal(Owner.CurrentDate, clickedDate);
                    }
                    else
                    {
                        if (!ctrl)
                        {
                            Owner.SelectedDate = clickedDate;
                        }
                        else
                        {
                            Owner.SelectedDates.Toggle(clickedDate);
                            Owner.HoverStart = null;
                            Owner.HoverEnd = null;
                        }
                    }

                    break;
                }
            }

            Owner.OnDayClick(clickedDate);
        }
    }

    private void Cell_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not CalendarDayButton b) return;

        if (Owner == null || b.DataContext is not DateTime) return;

        if (b.IsBlackedOut)
        {
            Owner.HoverStart = null;
        }
        else
        {
            _isDayPressed = true;
            Mouse.Capture(this, CaptureMode.SubTree);

            b.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));

            CalendarKeyboardHelper.GetMetaKeyState(out var ctrl, out var shift);

            var selectedDate = (DateTime)b.DataContext;

            switch (Owner.SelectionMode)
            {
                case CalendarSelectionMode.None:
                {
                    break;
                }

                case CalendarSelectionMode.SingleDate:
                {
                    Owner.DatePickerDisplayDateFlag = true;
                    if (!ctrl)
                        Owner.SelectedDate = selectedDate;
                    else
                        Owner.SelectedDates.Toggle(selectedDate);

                    break;
                }

                case CalendarSelectionMode.SingleRange:
                {
                    Owner.SelectedDates.ClearInternal();

                    if (shift)
                    {
                        if (!Owner.HoverStart.HasValue) Owner.HoverStart = Owner.HoverEnd = Owner.CurrentDate;
                    }
                    else
                    {
                        Owner.HoverStart = Owner.HoverEnd = selectedDate;
                    }

                    break;
                }

                case CalendarSelectionMode.MultipleRange:
                {
                    if (!ctrl) Owner.SelectedDates.ClearInternal();

                    if (shift)
                    {
                        if (!Owner.HoverStart.HasValue) Owner.HoverStart = Owner.HoverEnd = Owner.CurrentDate;
                    }
                    else
                    {
                        Owner.HoverStart = Owner.HoverEnd = selectedDate;
                    }

                    break;
                }
            }

            Owner.CurrentDate = selectedDate;
            Owner.UpdateCellItems();
        }
    }

    private void Cell_MouseEnter(object sender, MouseEventArgs e)
    {
        if (sender is not CalendarDayButton b) return;

        if (b.IsBlackedOut) return;

        if (e.LeftButton == MouseButtonState.Pressed && _isDayPressed)
        {
            b.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));

            if (Owner == null || b.DataContext is not DateTime) return;

            var selectedDate = (DateTime)b.DataContext;

            switch (Owner.SelectionMode)
            {
                case CalendarSelectionMode.SingleDate:
                {
                    Owner.DatePickerDisplayDateFlag = true;
                    Owner.HoverStart = Owner.HoverEnd = null;
                    if (Owner.SelectedDates.Count == 0)
                        Owner.SelectedDates.Add(selectedDate);
                    else
                        Owner.SelectedDates[0] = selectedDate;

                    return;
                }
            }

            Owner.HoverEnd = selectedDate;
            Owner.CurrentDate = selectedDate;
            Owner.UpdateCellItems();
        }
    }


    private void Cell_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is not CalendarDayButton b) return;

        if (Owner == null) return;

        if (!b.IsBlackedOut) Owner.OnDayButtonMouseUp(e);

        if (b.DataContext is not DateTime) return;

        FinishSelection((DateTime)b.DataContext);
        e.Handled = true;
    }

    private void FinishSelection(DateTime selectedDate)
    {
        CalendarKeyboardHelper.GetMetaKeyState(out var ctrl, out var shift);

        if (Owner.SelectionMode is CalendarSelectionMode.None or CalendarSelectionMode.SingleDate)
        {
            Owner.OnDayClick(selectedDate);
            return;
        }

        if (Owner.HoverStart.HasValue)
        {
            switch (Owner.SelectionMode)
            {
                case CalendarSelectionMode.SingleRange:
                {
                    // Update SelectedDates
                    Owner.SelectedDates.ClearInternal();
                    EndDrag(ctrl, selectedDate);
                    break;
                }

                case CalendarSelectionMode.MultipleRange:
                {
                    // add the selection (either single day or SingleRange day)
                    EndDrag(ctrl, selectedDate);
                    break;
                }
            }
        }
        else
        {
            // If the day is blacked out but also a trailing day we should be able to switch months
            var b = GetCalendarDayButton(selectedDate);
            if (b != null && b.IsInactive && b.IsBlackedOut) Owner.OnDayClick(selectedDate);
        }
    }

    private void Month_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is CalendarButton b)
        {
            _isMonthPressed = true;
            Mouse.Capture(this, CaptureMode.SubTree);

            Owner?.OnCalendarButtonPressed(b, false);
        }
    }

    private void Month_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is CalendarButton b && Owner != null) Owner.OnCalendarButtonPressed(b, true);
    }

    private void Month_MouseEnter(object sender, MouseEventArgs e)
    {
        if (sender is CalendarButton b)
            if (_isMonthPressed && Owner != null)
                Owner.OnCalendarButtonPressed(b, false);
    }

    private void Month_Clicked(object sender, RoutedEventArgs e)
    {
        if (sender is CalendarButton b) Owner.OnCalendarButtonPressed(b, true);
    }

    private void HeaderButton_Click(object sender, RoutedEventArgs e)
    {
        if (Owner != null)
        {
            if (Owner.DisplayMode == CalendarMode.Month)
            {
                Owner.SetCurrentValueInternal(Calendar.DisplayModeProperty, CalendarMode.Year);
            }
            else
            {
                Debug.Assert(Owner.DisplayMode == CalendarMode.Year);

                Owner.SetCurrentValueInternal(Calendar.DisplayModeProperty, CalendarMode.Decade);
            }

            FocusDate(DisplayDate);
        }
    }

    private void PreviousButton_Click(object sender, RoutedEventArgs e)
    {
        Owner?.OnPreviousClick();
    }

    private void NextButton_Click(object sender, RoutedEventArgs e)
    {
        Owner?.OnNextClick();
    }

    private void PopulateGrids()
    {
        if (MonthView != null)
        {
            for (var i = 0; i < COLS; i++)
            {
                var titleCell = _dayTitleTemplate != null
                    ? (FrameworkElement)_dayTitleTemplate.LoadContent()
                    : new ContentControl();
                titleCell.SetValue(Grid.RowProperty, 0);
                titleCell.SetValue(Grid.ColumnProperty, i);
                MonthView.Children.Add(titleCell);
            }

            for (var i = 1; i < ROWS; i++)
            for (var j = 0; j < COLS; j++)
            {
                CalendarDayButton dayCell = new()
                {
                    Owner = Owner
                };
                dayCell.SetValue(Grid.RowProperty, i);
                dayCell.SetValue(Grid.ColumnProperty, j);
                dayCell.SetBinding(StyleProperty, GetOwnerBinding("CalendarDayButtonStyle"));

                dayCell.AddHandler(MouseLeftButtonDownEvent, new MouseButtonEventHandler(Cell_MouseLeftButtonDown),
                    true);
                dayCell.AddHandler(MouseLeftButtonUpEvent, new MouseButtonEventHandler(Cell_MouseLeftButtonUp), true);
                dayCell.AddHandler(MouseEnterEvent, new MouseEventHandler(Cell_MouseEnter), true);
                dayCell.Click += Cell_Clicked;
                dayCell.AddHandler(PreviewKeyDownEvent, new RoutedEventHandler(CellOrMonth_PreviewKeyDown), true);

                MonthView.Children.Add(dayCell);
            }
        }

        if (YearView != null)
        {
            CalendarButton monthCell;
            var count = 0;
            for (var i = 0; i < YEAR_ROWS; i++)
            for (var j = 0; j < YEAR_COLS; j++)
            {
                monthCell = new CalendarButton
                {
                    Owner = Owner
                };
                monthCell.SetValue(Grid.RowProperty, i);
                monthCell.SetValue(Grid.ColumnProperty, j);
                monthCell.SetBinding(StyleProperty, GetOwnerBinding("CalendarButtonStyle"));

                monthCell.AddHandler(MouseLeftButtonDownEvent, new MouseButtonEventHandler(Month_MouseLeftButtonDown),
                    true);
                monthCell.AddHandler(MouseLeftButtonUpEvent, new MouseButtonEventHandler(Month_MouseLeftButtonUp),
                    true);
                monthCell.AddHandler(MouseEnterEvent, new MouseEventHandler(Month_MouseEnter), true);
                monthCell.AddHandler(PreviewKeyDownEvent, new RoutedEventHandler(CellOrMonth_PreviewKeyDown), true);
                monthCell.Click += Month_Clicked;

                YearView.Children.Add(monthCell);
                count++;
            }
        }
    }


    private void SetMonthModeDayTitles()
    {
        if (MonthView != null)
        {
            var shortestDayNames = DateTimeHelper.GetDateFormat(DateTimeHelper.GetCulture(this)).ShortestDayNames;

            for (var childIndex = 0; childIndex < COLS; childIndex++)
                if (MonthView.Children[childIndex] is FrameworkElement daytitle && shortestDayNames != null &&
                    shortestDayNames.Length > 0)
                {
                    if (Owner != null)
                        daytitle.DataContext =
                            shortestDayNames[(childIndex + (int)Owner.FirstDayOfWeek) % shortestDayNames.Length];
                    else
                        daytitle.DataContext =
                            shortestDayNames[
                                (childIndex + (int)DateTimeHelper.GetDateFormat(DateTimeHelper.GetCulture(this))
                                    .FirstDayOfWeek) % shortestDayNames.Length];
                }
        }
    }

    private void SetMonthModeCalendarDayButtons()
    {
        var firstDayOfMonth = DateTimeHelper.DiscardDayTime(DisplayDate);
        var lastMonthToDisplay = GetNumberOfDisplayedDaysFromPreviousMonth(firstDayOfMonth);

        var isMinMonth = DateTimeHelper.CompareYearMonth(firstDayOfMonth, DateTime.MinValue) <= 0;
        var isMaxMonth = DateTimeHelper.CompareYearMonth(firstDayOfMonth, DateTime.MaxValue) >= 0;
        var daysInMonth = _calendar.GetDaysInMonth(firstDayOfMonth.Year, firstDayOfMonth.Month);
        var culture = DateTimeHelper.GetCulture(this);

        var count = ROWS * COLS;
        for (var childIndex = COLS; childIndex < count; childIndex++)
        {
            var childButton = MonthView.Children[childIndex] as CalendarDayButton;

            Debug.Assert(childButton != null);

            var dayOffset = childIndex - lastMonthToDisplay - COLS;
            if ((!isMinMonth || dayOffset >= 0) && (!isMaxMonth || dayOffset < daysInMonth))
            {
                var dateToAdd = _calendar.AddDays(firstDayOfMonth, dayOffset);
                SetMonthModeDayButtonState(childButton, dateToAdd);
                childButton.DataContext = dateToAdd;
                childButton.SetContentInternal(DateTimeHelper.ToDayString(dateToAdd, culture));
            }
            else
            {
                SetMonthModeDayButtonState(childButton, null);
                childButton.DataContext = null;
                childButton.SetContentInternal(DateTimeHelper.ToDayString(null, culture));
            }
        }
    }

    private void SetMonthModeDayButtonState(CalendarDayButton childButton, DateTime? dateToAdd)
    {
        if (Owner != null)
        {
            if (dateToAdd.HasValue)
            {
                childButton.Visibility = Visibility.Visible;

                // If the day is outside the DisplayDateStart/End boundary, do not show it
                if (DateTimeHelper.CompareDays(dateToAdd.Value, Owner.DisplayDateStartInternal) < 0 ||
                    DateTimeHelper.CompareDays(dateToAdd.Value, Owner.DisplayDateEndInternal) > 0)
                {
                    childButton.IsEnabled = false;
                    childButton.Visibility = Visibility.Hidden;
                }
                else
                {
                    childButton.IsEnabled = true;

                    // SET IF THE DAY IS SELECTABLE OR NOT
                    childButton.SetValue(
                        CalendarDayButton.IsBlackedOutPropertyKey,
                        Owner.BlackoutDates.Contains(dateToAdd.Value));

                    // SET IF THE DAY IS ACTIVE OR NOT: set if the day is a trailing day or not
                    childButton.SetValue(
                        CalendarDayButton.IsInactivePropertyKey,
                        DateTimeHelper.CompareYearMonth(dateToAdd.Value, Owner.DisplayDateInternal) != 0);

                    // SET IF THE DAY IS TODAY OR NOT
                    if (DateTimeHelper.CompareDays(dateToAdd.Value, DateTime.Today) == 0)
                        childButton.SetValue(CalendarDayButton.IsTodayPropertyKey, true);
                    else
                        childButton.SetValue(CalendarDayButton.IsTodayPropertyKey, false);

                    // the child button doesn't get change notificaitons from Calendar.IsTodayHighlighted
                    // so we need up change visual states to ensure the IsToday is up to date.
                    childButton.NotifyNeedsVisualStateUpdate();

                    // SET IF THE DAY IS SELECTED OR NOT
                    // Since we should be comparing the Date values not DateTime values, we can't use this.Owner.SelectedDates.Contains(dateToAdd) directly
                    var isSelected = false;
                    foreach (var item in Owner.SelectedDates)
                        isSelected |= DateTimeHelper.CompareDays(dateToAdd.Value, item) == 0;

                    childButton.SetValue(CalendarDayButton.IsSelectedPropertyKey, isSelected);
                }
            }
            else
            {
                childButton.Visibility = Visibility.Hidden;
                childButton.IsEnabled = false;
                childButton.SetValue(CalendarDayButton.IsBlackedOutPropertyKey, false);
                childButton.SetValue(CalendarDayButton.IsInactivePropertyKey, true);
                childButton.SetValue(CalendarDayButton.IsTodayPropertyKey, false);
                childButton.SetValue(CalendarDayButton.IsSelectedPropertyKey, false);
            }
        }
    }

    private void AddMonthModeHighlight()
    {
        var owner = Owner;
        if (owner == null) return;

        if (owner.HoverStart.HasValue && owner.HoverEnd.HasValue)
        {
            var hStart = owner.HoverEnd.Value;
            var hEnd = owner.HoverEnd.Value;

            var daysToHighlight = DateTimeHelper.CompareDays(owner.HoverEnd.Value, owner.HoverStart.Value);
            if (daysToHighlight < 0)
                hEnd = owner.HoverStart.Value;
            else
                hStart = owner.HoverStart.Value;

            var count = ROWS * COLS;

            for (var childIndex = COLS; childIndex < count; childIndex++)
            {
                var childButton = MonthView.Children[childIndex] as CalendarDayButton;
                if (childButton.DataContext is DateTime date)
                    childButton.SetValue(
                        CalendarDayButton.IsHighlightedPropertyKey,
                        daysToHighlight != 0 && DateTimeHelper.InRange(date, hStart, hEnd));
                else
                    childButton.SetValue(CalendarDayButton.IsHighlightedPropertyKey, false);
            }
        }
        else
        {
            var count = ROWS * COLS;

            for (var childIndex = COLS; childIndex < count; childIndex++)
            {
                var childButton = MonthView.Children[childIndex] as CalendarDayButton;
                childButton.SetValue(CalendarDayButton.IsHighlightedPropertyKey, false);
            }
        }
    }

    private void SetMonthModeHeaderButton()
    {
        if (HeaderButton != null)
        {
            HeaderButton.Content =
                DateTimeHelper.ToYearMonthPatternString(DisplayDate, DateTimeHelper.GetCulture(this));

            if (Owner != null) HeaderButton.IsEnabled = true;
        }
    }

    private void SetMonthModeNextButton()
    {
        if (Owner != null && NextButton != null)
        {
            var firstDayOfMonth = DateTimeHelper.DiscardDayTime(DisplayDate);

            // DisplayDate is equal to DateTime.MaxValue
            if (DateTimeHelper.CompareYearMonth(firstDayOfMonth, DateTime.MaxValue) == 0)
            {
                NextButton.IsEnabled = false;
            }
            else
            {
                // Since we are sure DisplayDate is not equal to DateTime.MaxValue,
                // it is safe to use AddMonths
                var firstDayOfNextMonth = _calendar.AddMonths(firstDayOfMonth, 1);
                NextButton.IsEnabled =
                    DateTimeHelper.CompareDays(Owner.DisplayDateEndInternal, firstDayOfNextMonth) > -1;
            }
        }
    }

    private void SetMonthModePreviousButton()
    {
        if (Owner != null && PreviousButton != null)
        {
            var firstDayOfMonth = DateTimeHelper.DiscardDayTime(DisplayDate);
            PreviousButton.IsEnabled = DateTimeHelper.CompareDays(Owner.DisplayDateStartInternal, firstDayOfMonth) < 0;
        }
    }


    private void SetYearButtons(int decade, int decadeEnd)
    {
        int year;
        var count = -1;
        foreach (var child in YearView.Children)
        {
            var childButton = child as CalendarButton;
            Debug.Assert(childButton != null);
            year = decade + count;

            if (year <= DateTime.MaxValue.Year && year >= DateTime.MinValue.Year)
            {
                // There should be no time component. Time is 12:00 AM
                DateTime day = new(year, 1, 1);
                childButton.DataContext = day;
                childButton.SetContentInternal(DateTimeHelper.ToYearString(day, DateTimeHelper.GetCulture(this)));
                childButton.Visibility = Visibility.Visible;

                if (Owner != null)
                {
                    childButton.HasSelectedDays = Owner.DisplayDate.Year == year;

                    if (year < Owner.DisplayDateStartInternal.Year || year > Owner.DisplayDateEndInternal.Year)
                    {
                        childButton.IsEnabled = false;
                        childButton.Opacity = 0;
                    }
                    else
                    {
                        childButton.IsEnabled = true;
                        childButton.Opacity = 1;
                    }
                }

                // SET IF THE YEAR IS INACTIVE OR NOT: set if the year is a trailing year or not
                childButton.IsInactive = year < decade || year > decadeEnd;
            }
            else
            {
                childButton.DataContext = null;
                childButton.IsEnabled = false;
                childButton.Opacity = 0;
            }

            count++;
        }
    }

    private void SetYearModeMonthButtons()
    {
        var count = 0;
        foreach (var child in YearView.Children)
        {
            var childButton = child as CalendarButton;
            Debug.Assert(childButton != null);

            // There should be no time component. Time is 12:00 AM
            DateTime day = new(DisplayDate.Year, count + 1, 1);
            childButton.DataContext = day;
            childButton.SetContentInternal(
                DateTimeHelper.ToAbbreviatedMonthString(day, DateTimeHelper.GetCulture(this)));
            childButton.Visibility = Visibility.Visible;

            if (Owner != null)
            {
                childButton.HasSelectedDays = DateTimeHelper.CompareYearMonth(day, Owner.DisplayDateInternal) == 0;

                if (DateTimeHelper.CompareYearMonth(day, Owner.DisplayDateStartInternal) < 0 ||
                    DateTimeHelper.CompareYearMonth(day, Owner.DisplayDateEndInternal) > 0)
                {
                    childButton.IsEnabled = false;
                    childButton.Opacity = 0;
                }
                else
                {
                    childButton.IsEnabled = true;
                    childButton.Opacity = 1;
                }
            }

            childButton.IsInactive = false;
            count++;
        }
    }

    private void SetYearModeHeaderButton()
    {
        if (HeaderButton != null)
        {
            HeaderButton.IsEnabled = true;
            HeaderButton.Content = DateTimeHelper.ToYearString(DisplayDate, DateTimeHelper.GetCulture(this));
        }
    }

    private void SetYearModeNextButton()
    {
        if (Owner != null && NextButton != null)
            NextButton.IsEnabled = Owner.DisplayDateEndInternal.Year != DisplayDate.Year;
    }

    private void SetYearModePreviousButton()
    {
        if (Owner != null && PreviousButton != null)
            PreviousButton.IsEnabled = Owner.DisplayDateStartInternal.Year != DisplayDate.Year;
    }


    private void SetDecadeModeHeaderButton(int decade)
    {
        if (HeaderButton != null)
        {
            HeaderButton.Content = DateTimeHelper.ToDecadeRangeString(decade, this);
            HeaderButton.IsEnabled = false;
        }
    }

    private void SetDecadeModeNextButton(int decadeEnd)
    {
        if (Owner != null && NextButton != null) NextButton.IsEnabled = Owner.DisplayDateEndInternal.Year > decadeEnd;
    }

    private void SetDecadeModePreviousButton(int decade)
    {
        if (Owner != null && PreviousButton != null)
            PreviousButton.IsEnabled = decade > Owner.DisplayDateStartInternal.Year;
    }


    // How many days of the previous month need to be displayed
    private int GetNumberOfDisplayedDaysFromPreviousMonth(DateTime firstOfMonth)
    {
        var day = _calendar.GetDayOfWeek(firstOfMonth);
        int i;

        if (Owner != null)
            i = (day - Owner.FirstDayOfWeek + NUMBER_OF_DAYS_IN_WEEK) % NUMBER_OF_DAYS_IN_WEEK;
        else
            i = (day - DateTimeHelper.GetDateFormat(DateTimeHelper.GetCulture(this)).FirstDayOfWeek +
                 NUMBER_OF_DAYS_IN_WEEK) % NUMBER_OF_DAYS_IN_WEEK;

        if (i == 0) return NUMBER_OF_DAYS_IN_WEEK;

        return i;
    }

    private BindingBase GetOwnerBinding(string propertyName)
    {
        Binding result = new(propertyName)
        {
            Source = Owner
        };
        return result;
    }
}