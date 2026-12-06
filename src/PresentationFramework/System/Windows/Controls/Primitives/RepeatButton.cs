// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Threading;

namespace System.Windows.Controls.Primitives;

public class RepeatButton : ButtonBase
{
    public static readonly DependencyProperty DelayProperty
        = DependencyProperty.Register("Delay", typeof(int), typeof(RepeatButton),
            new FrameworkPropertyMetadata(GetKeyboardDelay()),
            IsDelayValid);

    public static readonly DependencyProperty IntervalProperty
        = DependencyProperty.Register("Interval", typeof(int), typeof(RepeatButton),
            new FrameworkPropertyMetadata(GetKeyboardSpeed()),
            IsIntervalValid);

    private static readonly DependencyObjectType _dType;


    private DispatcherTimer _timer;

    static RepeatButton()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(RepeatButton),
            new FrameworkPropertyMetadata(typeof(RepeatButton)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(RepeatButton));
        ClickModeProperty.OverrideMetadata(typeof(RepeatButton), new FrameworkPropertyMetadata(ClickMode.Press));
    }

    [Bindable(true)]
    [Category("Behavior")]
    public int Delay
    {
        get => (int)GetValue(DelayProperty);
        set => SetValue(DelayProperty, value);
    }

    [Bindable(true)]
    [Category("Behavior")]
    public int Interval
    {
        get => (int)GetValue(IntervalProperty);
        set => SetValue(IntervalProperty, value);
    }

    //
    //  This property
    //  1. Finds the correct initial size for the _effectiveValues store on the current DependencyObject
    //  2. This is a performance optimization
    //
    internal override int EffectiveValuesInitialSize => 28;


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default 
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;


    private static bool IsDelayValid(object value)
    {
        return (int)value >= 0;
    }

    private static bool IsIntervalValid(object value)
    {
        return (int)value > 0;
    }

    private void StartTimer()
    {
        if (_timer == null)
        {
            _timer = new DispatcherTimer();
            _timer.Tick += OnTimeout;
        }
        else if (_timer.IsEnabled)
        {
            return;
        }

        _timer.Interval = TimeSpan.FromMilliseconds(Delay);
        _timer.Start();
    }

    private void StopTimer()
    {
        _timer?.Stop();
    }

    private void OnTimeout(object sender, EventArgs e)
    {
        var interval = TimeSpan.FromMilliseconds(Interval);
        if (_timer.Interval != interval)
            _timer.Interval = interval;

        if (IsPressed) OnClick();
    }

    internal static int GetKeyboardDelay()
    {
        var delay = SystemParameters.KeyboardDelay;
        // SPI_GETKEYBOARDDELAY 0,1,2,3 correspond to 250,500,750,1000ms
        if (delay is < 0 or > 3)
            delay = 0;
        return (delay + 1) * 250;
    }

    internal static int GetKeyboardSpeed()
    {
        var speed = SystemParameters.KeyboardSpeed;
        // SPI_GETKEYBOARDSPEED 0,...,31 correspond to 1000/2.5=400,...,1000/30 ms
        if (speed is < 0 or > 31)
            speed = 31;
        return (31 - speed) * (400 - 1000 / 30) / 31 + 1000 / 30;
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new RepeatButtonAutomationPeer(this);
    }

    protected override void OnClick()
    {
        if (AutomationPeer.ListenerExists(AutomationEvents.InvokePatternOnInvoked))
        {
            var peer = UIElementAutomationPeer.CreatePeerForElement(this);
            peer?.RaiseAutomationEvent(AutomationEvents.InvokePatternOnInvoked);
        }

        base.OnClick();
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);

        if (IsPressed && ClickMode != ClickMode.Hover) StartTimer();
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);

        if (ClickMode != ClickMode.Hover) StopTimer();
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        StopTimer();
    }

    protected override void OnMouseEnter(MouseEventArgs e)
    {
        base.OnMouseEnter(e);
        if (HandleIsMouseOverChanged()) e.Handled = true;
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        if (HandleIsMouseOverChanged()) e.Handled = true;
    }

    private bool HandleIsMouseOverChanged()
    {
        if (ClickMode == ClickMode.Hover)
        {
            if (IsMouseOver)
                StartTimer();
            else
                StopTimer();

            return true;
        }

        return false;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Space && ClickMode != ClickMode.Hover) StartTimer();
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (e.Key == Key.Space && ClickMode != ClickMode.Hover) StopTimer();
        base.OnKeyUp(e);
    }
}