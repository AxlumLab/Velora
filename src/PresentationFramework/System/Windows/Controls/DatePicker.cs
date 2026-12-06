// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using MS.Internal.KnownBoxes;
using MS.Internal.Telemetry.PresentationFramework;

namespace System.Windows.Controls;

[TemplatePart(Name = ElementRoot, Type = typeof(Grid))]
[TemplatePart(Name = ElementTextBox, Type = typeof(DatePickerTextBox))]
[TemplatePart(Name = ElementButton, Type = typeof(Button))]
[TemplatePart(Name = ElementPopup, Type = typeof(Popup))]
public class DatePicker : Control
{
    private const string ElementRoot = "PART_Root";
    private const string ElementTextBox = "PART_TextBox";
    private const string ElementButton = "PART_Button";
    private const string ElementPopup = "PART_Popup";


    public static readonly RoutedEvent SelectedDateChangedEvent =
        EventManager.RegisterRoutedEvent("SelectedDateChanged", RoutingStrategy.Direct,
            typeof(EventHandler<SelectionChangedEventArgs>), typeof(DatePicker));

    public static readonly DependencyProperty CalendarStyleProperty =
        DependencyProperty.Register(
            "CalendarStyle",
            typeof(Style),
            typeof(DatePicker));

    public static readonly DependencyProperty DisplayDateProperty =
        DependencyProperty.Register(
            "DisplayDate",
            typeof(DateTime),
            typeof(DatePicker),
            new FrameworkPropertyMetadata(DateTime.Now, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, null,
                CoerceDisplayDate));

    public static readonly DependencyProperty DisplayDateEndProperty =
        DependencyProperty.Register(
            "DisplayDateEnd",
            typeof(DateTime?),
            typeof(DatePicker),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnDisplayDateEndChanged, CoerceDisplayDateEnd));

    public static readonly DependencyProperty DisplayDateStartProperty =
        DependencyProperty.Register(
            "DisplayDateStart",
            typeof(DateTime?),
            typeof(DatePicker),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnDisplayDateStartChanged, CoerceDisplayDateStart));

    public static readonly DependencyProperty FirstDayOfWeekProperty =
        DependencyProperty.Register(
            "FirstDayOfWeek",
            typeof(DayOfWeek),
            typeof(DatePicker),
            null,
            Calendar.IsValidFirstDayOfWeek);

    public static readonly DependencyProperty IsDropDownOpenProperty =
        DependencyProperty.Register(
            "IsDropDownOpen",
            typeof(bool),
            typeof(DatePicker),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnIsDropDownOpenChanged, OnCoerceIsDropDownOpen));

    public static readonly DependencyProperty IsTodayHighlightedProperty =
        DependencyProperty.Register(
            "IsTodayHighlighted",
            typeof(bool),
            typeof(DatePicker));

    public static readonly DependencyProperty SelectedDateProperty =
        DependencyProperty.Register(
            "SelectedDate",
            typeof(DateTime?),
            typeof(DatePicker),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnSelectedDateChanged, CoerceSelectedDate));

    public static readonly DependencyProperty SelectedDateFormatProperty =
        DependencyProperty.Register(
            "SelectedDateFormat",
            typeof(DatePickerFormat),
            typeof(DatePicker),
            new FrameworkPropertyMetadata(DatePickerFormat.Long, OnSelectedDateFormatChanged),
            IsValidSelectedDateFormat);

    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(
            "Text",
            typeof(string),
            typeof(DatePicker),
            new FrameworkPropertyMetadata(string.Empty, OnTextChanged));


    private string _defaultText;
    private bool _disablePopupReopen;
    private ButtonBase _dropDownButton;
    private IDictionary<DependencyProperty, bool> _isHandlerSuspended;
    private DateTime? _originalSelectedDate;
    private Popup _popUp;
    private DatePickerTextBox _textBox;


    static DatePicker()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(DatePicker), new FrameworkPropertyMetadata(typeof(DatePicker)));
        EventManager.RegisterClassHandler(typeof(DatePicker), GotFocusEvent, new RoutedEventHandler(OnGotFocus));
        KeyboardNavigation.TabNavigationProperty.OverrideMetadata(typeof(DatePicker),
            new FrameworkPropertyMetadata(KeyboardNavigationMode.Once));
        KeyboardNavigation.IsTabStopProperty.OverrideMetadata(typeof(DatePicker), new FrameworkPropertyMetadata(false));
        IsEnabledProperty.OverrideMetadata(typeof(DatePicker), new UIPropertyMetadata(OnIsEnabledChanged));
        LanguageProperty.OverrideMetadata(typeof(DatePicker), new FrameworkPropertyMetadata(OnLanguageChanged));

        ControlsTraceLogger.AddControl(TelemetryControls.DatePicker);
    }

    public DatePicker()
    {
        InitializeCalendar();
        _defaultText = string.Empty;

        SetCurrentValueInternal(FirstDayOfWeekProperty, DateTimeHelper.GetCurrentDateFormat().FirstDayOfWeek);
        SetCurrentValueInternal(DisplayDateProperty, DateTime.Today);
    }


    public CalendarBlackoutDatesCollection BlackoutDates => Calendar.BlackoutDates;


    public Style CalendarStyle
    {
        get => (Style)GetValue(CalendarStyleProperty);
        set => SetValue(CalendarStyleProperty, value);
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


    public DayOfWeek FirstDayOfWeek
    {
        get => (DayOfWeek)GetValue(FirstDayOfWeekProperty);
        set => SetValue(FirstDayOfWeekProperty, value);
    }


    public bool IsDropDownOpen
    {
        get => (bool)GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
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


    public DatePickerFormat SelectedDateFormat
    {
        get => (DatePickerFormat)GetValue(SelectedDateFormatProperty);
        set => SetValue(SelectedDateFormatProperty, value);
    }


    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }


    internal Calendar Calendar { get; private set; }

    internal TextBox TextBox => _textBox;

    protected internal override bool HasEffectiveKeyboardFocus
    {
        get
        {
            if (_textBox != null) return _textBox.HasEffectiveKeyboardFocus;
            return base.HasEffectiveKeyboardFocus;
        }
    }

    public event RoutedEventHandler CalendarClosed;

    public event RoutedEventHandler CalendarOpened;

    public event EventHandler<DatePickerDateValidationErrorEventArgs> DateValidationError;

    public event EventHandler<SelectionChangedEventArgs> SelectedDateChanged
    {
        add => AddHandler(SelectedDateChangedEvent, value);
        remove => RemoveHandler(SelectedDateChangedEvent, value);
    }

    private static object CoerceDisplayDate(DependencyObject d, object value)
    {
        var dp = d as DatePicker;

        // We set _calendar.DisplayDate in order to get _calendar to compute the coerced value
        dp.Calendar.DisplayDate = (DateTime)value;
        return dp.Calendar.DisplayDate;
    }

    private static void OnDisplayDateEndChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dp = d as DatePicker;
        Debug.Assert(dp != null);

        dp.CoerceValue(DisplayDateProperty);
    }

    private static object CoerceDisplayDateEnd(DependencyObject d, object value)
    {
        var dp = d as DatePicker;

        // We set _calendar.DisplayDateEnd in order to get _calendar to compute the coerced value
        dp.Calendar.DisplayDateEnd = (DateTime?)value;
        return dp.Calendar.DisplayDateEnd;
    }

    private static void OnDisplayDateStartChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dp = d as DatePicker;
        Debug.Assert(dp != null);

        dp.CoerceValue(DisplayDateEndProperty);
        dp.CoerceValue(DisplayDateProperty);
    }

    private static object CoerceDisplayDateStart(DependencyObject d, object value)
    {
        var dp = d as DatePicker;

        // We set _calendar.DisplayDateStart in order to get _calendar to compute the coerced value
        dp.Calendar.DisplayDateStart = (DateTime?)value;
        return dp.Calendar.DisplayDateStart;
    }

    private static object OnCoerceIsDropDownOpen(DependencyObject d, object baseValue)
    {
        var dp = d as DatePicker;
        Debug.Assert(dp != null);

        if (!dp.IsEnabled) return false;

        return baseValue;
    }

    private static void OnIsDropDownOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dp = d as DatePicker;
        Debug.Assert(dp != null);

        var newValue = (bool)e.NewValue;
        if (dp._popUp != null && dp._popUp.IsOpen != newValue)
        {
            dp._popUp.IsOpen = newValue;
            if (newValue)
            {
                dp._originalSelectedDate = dp.SelectedDate;

                // When the popup is opened set focus to the DisplayDate button.
                // Do this asynchronously because the IsDropDownOpen could
                // have been set even before the template for the DatePicker is
                // applied. And this would mean that the visuals wouldn't be available yet.

                dp.Dispatcher.BeginInvoke(DispatcherPriority.Input, (Action)delegate
                {
                    // setting the focus to the calendar will focus the correct date.
                    dp.Calendar.Focus();
                });
            }
        }
    }

    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dp = d as DatePicker;
        Debug.Assert(dp != null);

        dp.CoerceValue(IsDropDownOpenProperty);

        OnVisualStatePropertyChanged(d, e);
    }


    private static void OnLanguageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var datePicker = (DatePicker)d;
        if (DependencyPropertyHelper.GetValueSource(datePicker, FirstDayOfWeekProperty).BaseValueSource ==
            BaseValueSource.Default)
            datePicker.SetCurrentValueInternal(FirstDayOfWeekProperty,
                DateTimeHelper.GetDateFormat(DateTimeHelper.GetCulture(datePicker)).FirstDayOfWeek);
    }

    private static void OnSelectedDateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dp = d as DatePicker;
        Debug.Assert(dp != null);

        Collection<DateTime> addedItems = new();
        Collection<DateTime> removedItems = new();
        DateTime? addedDate;
        DateTime? removedDate;

        dp.CoerceValue(DisplayDateStartProperty);
        dp.CoerceValue(DisplayDateEndProperty);
        dp.CoerceValue(DisplayDateProperty);

        addedDate = (DateTime?)e.NewValue;
        removedDate = (DateTime?)e.OldValue;

        if (dp.SelectedDate.HasValue)
        {
            var day = dp.SelectedDate.Value;
            dp.SetTextInternal(dp.DateTimeToString(day));

            // When DatePickerDisplayDateFlag is TRUE, the SelectedDate change is coming from the Calendar UI itself,
            // so, we shouldn't change the DisplayDate since it will automatically be changed by the Calendar
            if ((day.Month != dp.DisplayDate.Month || day.Year != dp.DisplayDate.Year) &&
                !dp.Calendar.DatePickerDisplayDateFlag) dp.SetCurrentValueInternal(DisplayDateProperty, day);

            dp.Calendar.DatePickerDisplayDateFlag = false;
        }
        else
        {
            dp.SetWaterMarkText();
        }

        if (addedDate.HasValue) addedItems.Add(addedDate.Value);

        if (removedDate.HasValue) removedItems.Add(removedDate.Value);

        dp.OnSelectedDateChanged(
            new CalendarSelectionChangedEventArgs(SelectedDateChangedEvent, removedItems, addedItems));

        // Raise the propetyChangeEvent for Value if Automation Peer exist
        if (UIElementAutomationPeer.FromElement(dp) is DatePickerAutomationPeer peer)
        {
            var addedDateString = addedDate.HasValue ? dp.DateTimeToString(addedDate.Value) : "";
            var removedDateString = removedDate.HasValue ? dp.DateTimeToString(removedDate.Value) : "";
            peer.RaiseValuePropertyChangedEvent(removedDateString, addedDateString);
        }
    }

    private static object CoerceSelectedDate(DependencyObject d, object value)
    {
        var dp = d as DatePicker;

        // We set _calendar.SelectedDate in order to get _calendar to compute the coerced value
        dp.Calendar.SelectedDate = (DateTime?)value;
        return dp.Calendar.SelectedDate;
    }

    private static void OnSelectedDateFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dp = d as DatePicker;
        Debug.Assert(dp != null);

        if (dp._textBox != null)
        {
            // Update DatePickerTextBox.Text
            if (string.IsNullOrEmpty(dp._textBox.Text))
            {
                dp.SetWaterMarkText();
            }
            else
            {
                var date = dp.ParseText(dp._textBox.Text);

                if (date != null) dp.SetTextInternal(dp.DateTimeToString((DateTime)date));
            }
        }
    }

    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dp = d as DatePicker;
        Debug.Assert(dp != null);

        if (!dp.IsHandlerSuspended(TextProperty))
        {
            if (e.NewValue is string newValue)
            {
                if (dp._textBox != null)
                    dp._textBox.Text = newValue;
                else
                    dp._defaultText = newValue;

                dp.SetSelectedDate();
            }
            else
            {
                dp.SetValueNoCallback(SelectedDateProperty, null);
            }
        }
    }


    private void SetTextInternal(string value)
    {
        SetCurrentValueInternal(TextProperty, value);
    }


    public override void OnApplyTemplate()
    {
        if (_popUp != null)
        {
            _popUp.RemoveHandler(PreviewMouseLeftButtonDownEvent,
                new MouseButtonEventHandler(PopUp_PreviewMouseLeftButtonDown));
            _popUp.Opened -= PopUp_Opened;
            _popUp.Closed -= PopUp_Closed;
            _popUp.Child = null;
        }

        if (_dropDownButton != null)
        {
            _dropDownButton.Click -= DropDownButton_Click;
            _dropDownButton.RemoveHandler(MouseLeaveEvent, new MouseEventHandler(DropDownButton_MouseLeave));
        }

        if (_textBox != null)
        {
            _textBox.RemoveHandler(KeyDownEvent, new KeyEventHandler(TextBox_KeyDown));
            _textBox.RemoveHandler(TextBox.TextChangedEvent, new TextChangedEventHandler(TextBox_TextChanged));
            _textBox.RemoveHandler(LostFocusEvent, new RoutedEventHandler(TextBox_LostFocus));
        }

        base.OnApplyTemplate();

        _popUp = GetTemplateChild(ElementPopup) as Popup;

        if (_popUp != null)
        {
            _popUp.AddHandler(PreviewMouseLeftButtonDownEvent,
                new MouseButtonEventHandler(PopUp_PreviewMouseLeftButtonDown));
            _popUp.Opened += PopUp_Opened;
            _popUp.Closed += PopUp_Closed;
            _popUp.Child = Calendar;

            if (IsDropDownOpen) _popUp.IsOpen = true;
        }

        _dropDownButton = GetTemplateChild(ElementButton) as Button;
        if (_dropDownButton != null)
        {
            _dropDownButton.Click += DropDownButton_Click;
            _dropDownButton.AddHandler(MouseLeaveEvent, new MouseEventHandler(DropDownButton_MouseLeave), true);

            // If the user does not provide a Content value in template, we provide a helper text that can be used in Accessibility
            // this text is not shown on the UI, just used for Accessibility purposes
            _dropDownButton.Content ??= SR.DatePicker_DropDownButtonName;
        }

        _textBox = GetTemplateChild(ElementTextBox) as DatePickerTextBox;

        if (SelectedDate == null) SetWaterMarkText();

        if (_textBox != null)
        {
            _textBox.AddHandler(KeyDownEvent, new KeyEventHandler(TextBox_KeyDown), true);
            _textBox.AddHandler(TextBox.TextChangedEvent, new TextChangedEventHandler(TextBox_TextChanged), true);
            _textBox.AddHandler(LostFocusEvent, new RoutedEventHandler(TextBox_LostFocus), true);

            if (SelectedDate == null)
            {
                if (!string.IsNullOrEmpty(_defaultText))
                {
                    _textBox.Text = _defaultText;
                    SetSelectedDate();
                }
            }
            else
            {
                _textBox.Text = DateTimeToString((DateTime)SelectedDate);
            }
        }
    }

    public override string ToString()
    {
        if (SelectedDate != null)
            return SelectedDate.Value.ToString(DateTimeHelper.GetDateFormat(DateTimeHelper.GetCulture(this)));

        return string.Empty;
    }


    internal override void ChangeVisualState(bool useTransitions)
    {
        if (!IsEnabled)
            VisualStates.GoToState(this, useTransitions, VisualStates.StateDisabled, VisualStates.StateNormal);
        else
            VisualStateManager.GoToState(this, VisualStates.StateNormal, useTransitions);

        base.ChangeVisualState(useTransitions);
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new DatePickerAutomationPeer(this);
    }

    protected virtual void OnCalendarClosed(RoutedEventArgs e)
    {
        var handler = CalendarClosed;
        if (null != handler) handler(this, e);
    }

    protected virtual void OnCalendarOpened(RoutedEventArgs e)
    {
        var handler = CalendarOpened;
        if (null != handler) handler(this, e);
    }

    protected virtual void OnSelectedDateChanged(SelectionChangedEventArgs e)
    {
        RaiseEvent(e);
    }

    protected virtual void OnDateValidationError(DatePickerDateValidationErrorEventArgs e)
    {
        var handler = DateValidationError;
        if (handler != null) handler(this, e);
    }


    private static void OnGotFocus(object sender, RoutedEventArgs e)
    {
        // When Datepicker gets focus move it to the TextBox
        var picker = (DatePicker)sender;
        if (!e.Handled && picker._textBox != null)
        {
            if (e.OriginalSource == picker)
            {
                picker._textBox.Focus();
                e.Handled = true;
            }
            else if (e.OriginalSource == picker._textBox)
            {
                picker._textBox.SelectAll();
                e.Handled = true;
            }
        }
    }

    private void SetValueNoCallback(DependencyProperty property, object value)
    {
        SetIsHandlerSuspended(property, true);
        try
        {
            SetCurrentValue(property, value);
        }
        finally
        {
            SetIsHandlerSuspended(property, false);
        }
    }

    private bool IsHandlerSuspended(DependencyProperty property)
    {
        return _isHandlerSuspended != null && _isHandlerSuspended.ContainsKey(property);
    }

    private void SetIsHandlerSuspended(DependencyProperty property, bool value)
    {
        if (value)
        {
            _isHandlerSuspended ??= new Dictionary<DependencyProperty, bool>(2);

            _isHandlerSuspended[property] = true;
        }
        else
        {
            _isHandlerSuspended?.Remove(property);
        }
    }

    private void PopUp_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is Popup popup && !popup.StaysOpen)
            if (_dropDownButton != null)
                if (_dropDownButton.InputHitTest(e.GetPosition(_dropDownButton)) != null)
                    // This popup is being closed by a mouse press on the drop down button
                    // The following mouse release will cause the closed popup to immediately reopen.
                    // Raise a flag to block reopeneing the popup
                    _disablePopupReopen = true;
    }

    private void PopUp_Opened(object sender, EventArgs e)
    {
        if (!IsDropDownOpen) SetCurrentValueInternal(IsDropDownOpenProperty, BooleanBoxes.TrueBox);

        if (Calendar != null)
        {
            Calendar.DisplayMode = CalendarMode.Month;
            Calendar.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
        }

        OnCalendarOpened(new RoutedEventArgs());
    }

    private void PopUp_Closed(object sender, EventArgs e)
    {
        if (IsDropDownOpen) SetCurrentValueInternal(IsDropDownOpenProperty, BooleanBoxes.FalseBox);

        if (Calendar.IsKeyboardFocusWithin) MoveFocus(new TraversalRequest(FocusNavigationDirection.First));

        OnCalendarClosed(new RoutedEventArgs());
    }

    private void Calendar_DayButtonMouseUp(object sender, MouseButtonEventArgs e)
    {
        SetCurrentValueInternal(IsDropDownOpenProperty, BooleanBoxes.FalseBox);
    }

    private void CalendarDayOrMonthButton_PreviewKeyDown(object sender, RoutedEventArgs e)
    {
        var c = sender as Calendar;
        var args = (KeyEventArgs)e;

        Debug.Assert(c != null);
        Debug.Assert(args != null);

        if (args.Key == Key.Escape ||
            ((args.Key == Key.Enter || args.Key == Key.Space) && c.DisplayMode == CalendarMode.Month))
        {
            SetCurrentValueInternal(IsDropDownOpenProperty, BooleanBoxes.FalseBox);
            if (args.Key == Key.Escape) SetCurrentValueInternal(SelectedDateProperty, _originalSelectedDate);
        }
    }

    private void Calendar_DisplayDateChanged(object sender, CalendarDateChangedEventArgs e)
    {
        if (e.AddedDate != DisplayDate) SetCurrentValueInternal(DisplayDateProperty, (DateTime)e.AddedDate);
    }

    private void Calendar_SelectedDatesChanged(object sender, SelectionChangedEventArgs e)
    {
        Debug.Assert(e.AddedItems.Count < 2);

        if (e.AddedItems.Count > 0 && SelectedDate.HasValue &&
            DateTime.Compare((DateTime)e.AddedItems[0], SelectedDate.Value) != 0)
        {
            SetCurrentValueInternal(SelectedDateProperty, (DateTime?)e.AddedItems[0]);
        }
        else
        {
            if (e.AddedItems.Count == 0)
            {
                SetCurrentValueInternal(SelectedDateProperty, null);
                return;
            }

            if (!SelectedDate.HasValue)
                if (e.AddedItems.Count > 0)
                    SetCurrentValueInternal(SelectedDateProperty, (DateTime?)e.AddedItems[0]);
        }
    }

    private string DateTimeToString(DateTime d)
    {
        var dtfi = DateTimeHelper.GetDateFormat(DateTimeHelper.GetCulture(this));

        switch (SelectedDateFormat)
        {
            case DatePickerFormat.Short:
            {
                return d.ToString(dtfi.ShortDatePattern, dtfi);
            }

            case DatePickerFormat.Long:
            {
                return d.ToString(dtfi.LongDatePattern, dtfi);
            }
        }

        return null;
    }

    private static DateTime DiscardDayTime(DateTime d)
    {
        var year = d.Year;
        var month = d.Month;
        DateTime newD = new(year, month, 1, 0, 0, 0);
        return newD;
    }

    private static DateTime? DiscardTime(DateTime? d)
    {
        if (d == null) return null;

        var discarded = (DateTime)d;
        var year = discarded.Year;
        var month = discarded.Month;
        var day = discarded.Day;
        DateTime newD = new(year, month, day, 0, 0, 0);
        return newD;
    }

    private void DropDownButton_Click(object sender, RoutedEventArgs e)
    {
        TogglePopUp();
    }

    private void DropDownButton_MouseLeave(object sender, MouseEventArgs e)
    {
        _disablePopupReopen = false;
    }

    private void TogglePopUp()
    {
        if (IsDropDownOpen)
        {
            SetCurrentValueInternal(IsDropDownOpenProperty, BooleanBoxes.FalseBox);
        }
        else
        {
            if (_disablePopupReopen)
            {
                _disablePopupReopen = false;
            }
            else
            {
                SetSelectedDate();
                SetCurrentValueInternal(IsDropDownOpenProperty, BooleanBoxes.TrueBox);
            }
        }
    }

    private void InitializeCalendar()
    {
        Calendar = new Calendar();
        Calendar.DayButtonMouseUp += Calendar_DayButtonMouseUp;
        Calendar.DisplayDateChanged += Calendar_DisplayDateChanged;
        Calendar.SelectedDatesChanged += Calendar_SelectedDatesChanged;
        Calendar.DayOrMonthPreviewKeyDown += CalendarDayOrMonthButton_PreviewKeyDown;
        Calendar.HorizontalAlignment = HorizontalAlignment.Left;
        Calendar.VerticalAlignment = VerticalAlignment.Top;

        Calendar.SelectionMode = CalendarSelectionMode.SingleDate;
        Calendar.SetBinding(ForegroundProperty, GetDatePickerBinding(ForegroundProperty));
        Calendar.SetBinding(StyleProperty, GetDatePickerBinding(CalendarStyleProperty));
        Calendar.SetBinding(Calendar.IsTodayHighlightedProperty, GetDatePickerBinding(IsTodayHighlightedProperty));
        Calendar.SetBinding(Calendar.FirstDayOfWeekProperty, GetDatePickerBinding(FirstDayOfWeekProperty));
        Calendar.SetBinding(FlowDirectionProperty, GetDatePickerBinding(FlowDirectionProperty));

        RenderOptions.SetClearTypeHint(Calendar, ClearTypeHint.Enabled);
    }

    private BindingBase GetDatePickerBinding(DependencyProperty property)
    {
        Binding binding = new(property.Name)
        {
            Source = this
        };
        return binding;
    }

    private static bool IsValidSelectedDateFormat(object value)
    {
        var format = (DatePickerFormat)value;

        return format is DatePickerFormat.Long
            or DatePickerFormat.Short;
    }

    // iT SHOULD RETURN NULL IF THE STRING IS NOT VALID, RETURN THE DATETIME VALUE IF IT IS VALID

    private DateTime? ParseText(string text)
    {
        DateTime newSelectedDate;

        // TryParse is not used in order to be able to pass the exception to the TextParseError event
        try
        {
            newSelectedDate = DateTime.Parse(text, DateTimeHelper.GetDateFormat(DateTimeHelper.GetCulture(this)));

            if (Calendar.IsValidDateSelection(Calendar, newSelectedDate)) return newSelectedDate;

            DatePickerDateValidationErrorEventArgs dateValidationError =
                new(new ArgumentOutOfRangeException(nameof(text), SR.Calendar_OnSelectedDateChanged_InvalidValue),
                    text);
            OnDateValidationError(dateValidationError);

            if (dateValidationError.ThrowException) throw dateValidationError.Exception;
        }
        catch (FormatException ex)
        {
            DatePickerDateValidationErrorEventArgs textParseError = new(ex, text);
            OnDateValidationError(textParseError);

            if (textParseError.ThrowException && textParseError.Exception != null) throw textParseError.Exception;
        }

        return null;
    }

    private bool ProcessDatePickerKey(KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.System:
            {
                switch (e.SystemKey)
                {
                    case Key.Down:
                    {
                        if ((Keyboard.Modifiers & ModifierKeys.Alt) == ModifierKeys.Alt)
                        {
                            TogglePopUp();
                            return true;
                        }

                        break;
                    }
                }

                break;
            }

            case Key.Enter:
            {
                SetSelectedDate();
                return true;
            }
        }

        return false;
    }

    private void SetSelectedDate()
    {
        if (_textBox != null)
        {
            if (!string.IsNullOrEmpty(_textBox.Text))
            {
                var s = _textBox.Text;

                if (SelectedDate != null)
                {
                    // If the string value of the SelectedDate and the TextBox string value are equal,
                    // we do not parse the string again
                    // if we do an extra parse, we lose data in M/d/yy format
                    // ex: SelectedDate = DateTime(1008,12,19) but when "12/19/08" is parsed it is interpreted as DateTime(2008,12,19)
                    var selectedDate = DateTimeToString(SelectedDate.Value);

                    if (string.Equals(selectedDate, s, StringComparison.Ordinal)) return;
                }

                var d = SetTextBoxValue(s);
                if (!SelectedDate.Equals(d))
                {
                    SetCurrentValueInternal(SelectedDateProperty, d);
                    SetCurrentValueInternal(DisplayDateProperty, d);
                }
            }
            else
            {
                if (SelectedDate.HasValue) SetCurrentValueInternal(SelectedDateProperty, null);
            }
        }
        else
        {
            var d = SetTextBoxValue(_defaultText);
            if (!SelectedDate.Equals(d)) SetCurrentValueInternal(SelectedDateProperty, d);
        }
    }

    private void SafeSetText(string s)
    {
        if (!string.Equals(Text, s, StringComparison.Ordinal)) SetCurrentValueInternal(TextProperty, s);
    }

    private DateTime? SetTextBoxValue(string s)
    {
        if (string.IsNullOrEmpty(s))
        {
            SafeSetText(s);
            return SelectedDate;
        }

        var d = ParseText(s);

        if (d != null)
        {
            SafeSetText(DateTimeToString((DateTime)d));
            return d;
        }

        // If parse error:
        // TextBox should have the latest valid selecteddate value:
        if (SelectedDate != null)
        {
            var newtext = DateTimeToString((DateTime)SelectedDate);
            SafeSetText(newtext);
            return SelectedDate;
        }

        SetWaterMarkText();
        return null;
    }

    private void SetWaterMarkText()
    {
        if (_textBox != null)
        {
            var dtfi = DateTimeHelper.GetDateFormat(DateTimeHelper.GetCulture(this));
            SetTextInternal(string.Empty);
            _defaultText = string.Empty;

            switch (SelectedDateFormat)
            {
                case DatePickerFormat.Long:
                {
                    _textBox.Watermark = string.Format(CultureInfo.CurrentCulture, SR.DatePicker_WatermarkText,
                        dtfi.LongDatePattern);
                    break;
                }

                case DatePickerFormat.Short:
                {
                    _textBox.Watermark = string.Format(CultureInfo.CurrentCulture, SR.DatePicker_WatermarkText,
                        dtfi.ShortDatePattern);
                    break;
                }
            }
        }
    }

    private void TextBox_LostFocus(object sender, RoutedEventArgs e)
    {
        SetSelectedDate();
    }

    private void TextBox_KeyDown(object sender, KeyEventArgs e)
    {
        e.Handled = ProcessDatePickerKey(e) || e.Handled;
    }

    private void TextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        SetValueNoCallback(TextProperty, _textBox.Text);
    }
}