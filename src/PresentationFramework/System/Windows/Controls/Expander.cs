// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using MS.Internal.KnownBoxes;
using MS.Internal.Telemetry.PresentationFramework;

namespace System.Windows.Controls;

public enum ExpandDirection
{
    Down = 0,
    Up = 1,
    Left = 2,
    Right = 3
}

[Localizability(LocalizationCategory.None,
    Readability = Readability.Unreadable)] // cannot be read & localized as string    
public class Expander : HeaderedContentControl
{
    private const string ExpanderToggleButtonTemplateName = "HeaderSite";

    public static readonly DependencyProperty ExpandDirectionProperty =
        DependencyProperty.Register(
            "ExpandDirection",
            typeof(ExpandDirection),
            typeof(Expander),
            new FrameworkPropertyMetadata(
                ExpandDirection.Down /* default value */,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnVisualStatePropertyChanged),
            IsValidExpandDirection);

    public static readonly DependencyProperty IsExpandedProperty =
        DependencyProperty.Register(
            "IsExpanded",
            typeof(bool),
            typeof(Expander),
            new FrameworkPropertyMetadata(
                BooleanBoxes.FalseBox /* default value */,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault | FrameworkPropertyMetadataOptions.Journal,
                OnIsExpandedChanged));

    public static readonly RoutedEvent ExpandedEvent =
        EventManager.RegisterRoutedEvent("Expanded",
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(Expander)
        );

    public static readonly RoutedEvent CollapsedEvent =
        EventManager.RegisterRoutedEvent("Collapsed",
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(Expander)
        );

    private static readonly DependencyObjectType _dType;


    static Expander()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(Expander), new FrameworkPropertyMetadata(typeof(Expander)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(Expander));

        IsTabStopProperty.OverrideMetadata(typeof(Expander), new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

        IsMouseOverPropertyKey.OverrideMetadata(typeof(Expander), new UIPropertyMetadata(OnVisualStatePropertyChanged));
        IsEnabledProperty.OverrideMetadata(typeof(Expander), new UIPropertyMetadata(OnVisualStatePropertyChanged));

        ControlsTraceLogger.AddControl(TelemetryControls.Expander);
    }


    [Bindable(true)]
    [Category("Behavior")]
    public ExpandDirection ExpandDirection
    {
        get => (ExpandDirection)GetValue(ExpandDirectionProperty);
        set => SetValue(ExpandDirectionProperty, value);
    }

    [Bindable(true)]
    [Category("Appearance")]
    public bool IsExpanded
    {
        get => (bool)GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, BooleanBoxes.Box(value));
    }


    internal bool IsExpanderToggleButtonFocused => ExpanderToggleButton?.IsKeyboardFocused ?? false;

    internal ToggleButton ExpanderToggleButton { get; private set; }


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default 
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;

    private static bool IsValidExpandDirection(object o)
    {
        var value = (ExpandDirection)o;

        return value is ExpandDirection.Down or
            ExpandDirection.Left or
            ExpandDirection.Right or
            ExpandDirection.Up;
    }

    private static void OnIsExpandedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ep = (Expander)d;

        var newValue = (bool)e.NewValue;

        // Fire accessibility event
        var peer = UIElementAutomationPeer.FromElement(ep) as ExpanderAutomationPeer;
        peer?.RaiseExpandCollapseAutomationEvent(!newValue, newValue);

        if (newValue)
            ep.OnExpanded();
        else
            ep.OnCollapsed();

        ep.UpdateVisualState();
    }

    public event RoutedEventHandler Expanded
    {
        add => AddHandler(ExpandedEvent, value);
        remove => RemoveHandler(ExpandedEvent, value);
    }

    public event RoutedEventHandler Collapsed
    {
        add => AddHandler(CollapsedEvent, value);
        remove => RemoveHandler(CollapsedEvent, value);
    }


    internal override void ChangeVisualState(bool useTransitions)
    {
        // Handle the Common states
        if (!IsEnabled)
            VisualStates.GoToState(this, useTransitions, VisualStates.StateDisabled, VisualStates.StateNormal);
        else if (IsMouseOver)
            VisualStates.GoToState(this, useTransitions, VisualStates.StateMouseOver, VisualStates.StateNormal);
        else
            VisualStates.GoToState(this, useTransitions, VisualStates.StateNormal);

        // Handle the Focused states
        if (IsKeyboardFocused)
            VisualStates.GoToState(this, useTransitions, VisualStates.StateFocused, VisualStates.StateUnfocused);
        else
            VisualStates.GoToState(this, useTransitions, VisualStates.StateUnfocused);

        if (IsExpanded)
            VisualStates.GoToState(this, useTransitions, VisualStates.StateExpanded);
        else
            VisualStates.GoToState(this, useTransitions, VisualStates.StateCollapsed);

        switch (ExpandDirection)
        {
            case ExpandDirection.Down:
                VisualStates.GoToState(this, useTransitions, VisualStates.StateExpandDown);
                break;

            case ExpandDirection.Up:
                VisualStates.GoToState(this, useTransitions, VisualStates.StateExpandUp);
                break;

            case ExpandDirection.Left:
                VisualStates.GoToState(this, useTransitions, VisualStates.StateExpandLeft);
                break;

            default:
                VisualStates.GoToState(this, useTransitions, VisualStates.StateExpandRight);
                break;
        }

        base.ChangeVisualState(useTransitions);
    }

    protected virtual void OnExpanded()
    {
        RoutedEventArgs args = new()
        {
            RoutedEvent = ExpandedEvent,
            Source = this
        };
        RaiseEvent(args);
    }

    protected virtual void OnCollapsed()
    {
        RaiseEvent(new RoutedEventArgs(CollapsedEvent, this));
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new ExpanderAutomationPeer(this);
    }


    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        ExpanderToggleButton = GetTemplateChild(ExpanderToggleButtonTemplateName) as ToggleButton;
    }
}