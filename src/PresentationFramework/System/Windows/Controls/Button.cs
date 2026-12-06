// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using MS.Internal.Commands;
using MS.Internal.KnownBoxes;
using MS.Internal.Telemetry.PresentationFramework;

namespace System.Windows.Controls;

public class Button : ButtonBase
{
    public static readonly DependencyProperty IsDefaultProperty
        = DependencyProperty.Register("IsDefault", typeof(bool), typeof(Button),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox,
                OnIsDefaultChanged));


    public static readonly DependencyProperty IsCancelProperty =
        DependencyProperty.Register(
            "IsCancel",
            typeof(bool),
            typeof(Button),
            new FrameworkPropertyMetadata(
                BooleanBoxes.FalseBox,
                OnIsCancelChanged));


    private static readonly DependencyPropertyKey IsDefaultedPropertyKey
        = DependencyProperty.RegisterReadOnly("IsDefaulted", typeof(bool), typeof(Button),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

    public static readonly DependencyProperty IsDefaultedProperty
        = IsDefaultedPropertyKey.DependencyProperty;


    // This field is used to hang on to the event handler that we 
    // hand out to KeyboardNavigation.  On the KeyNav side it's tracked
    // as a WeakReference so when we hand it out we need to make sure 
    // that we hold a strong reference ourselves.  We only need this
    // handler when we are a Default button (very uncommon).
    private static readonly UncommonField<KeyboardFocusChangedEventHandler> FocusChangedEventHandlerField = new();

    private static readonly DependencyObjectType _dType;

    static Button()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(Button), new FrameworkPropertyMetadata(typeof(Button)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(Button));

        // WORKAROUND: the following if statement is a workaround to get the ButtonBase cctor to run before we
        // override metadata.
        if (CommandProperty != null)
            IsEnabledProperty.OverrideMetadata(typeof(Button), new FrameworkPropertyMetadata(OnIsEnabledChanged));

        ControlsTraceLogger.AddControl(TelemetryControls.Button);
    }

    public bool IsDefault
    {
        get => (bool)GetValue(IsDefaultProperty);
        set => SetValue(IsDefaultProperty, BooleanBoxes.Box(value));
    }

    public bool IsCancel
    {
        get => (bool)GetValue(IsCancelProperty);
        set => SetValue(IsCancelProperty, BooleanBoxes.Box(value));
    }

    public bool IsDefaulted => (bool)GetValue(IsDefaultedProperty);

    //
    //  This property
    //  1. Finds the correct initial size for the _effectiveValues store on the current DependencyObject
    //  2. This is a performance optimization
    //
    internal override int EffectiveValuesInitialSize => 42;


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default 
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;

    private static void OnIsDefaultChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var b = d as Button;
        var focusChangedEventHandler = FocusChangedEventHandlerField.GetValue(b);
        if (focusChangedEventHandler == null)
        {
            focusChangedEventHandler = b.OnFocusChanged;
            FocusChangedEventHandlerField.SetValue(b, focusChangedEventHandler);
        }

        if ((bool)e.NewValue)
        {
            AccessKeyManager.Register("\x000D", b);
            KeyboardNavigation.Current.FocusChanged += focusChangedEventHandler;
            b.UpdateIsDefaulted(Keyboard.FocusedElement);
        }
        else
        {
            AccessKeyManager.Unregister("\x000D", b);
            KeyboardNavigation.Current.FocusChanged -= focusChangedEventHandler;
            b.UpdateIsDefaulted(null);
        }
    }

    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // This value is cached in FE, so all we have to do here is look at the new value
        var b = (Button)d;

        // If it's not a default button we don't need to update the IsDefaulted property
        if (b.IsDefault) b.UpdateIsDefaulted(Keyboard.FocusedElement);
    }

    private static void OnIsCancelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var b = d as Button;
        if ((bool)e.NewValue)
            AccessKeyManager.Register("\x001B", b);
        else
            AccessKeyManager.Unregister("\x001B", b);
    }


    private void OnFocusChanged(object sender, KeyboardFocusChangedEventArgs e)
    {
        UpdateIsDefaulted(Keyboard.FocusedElement);
    }

    private void UpdateIsDefaulted(IInputElement focus)
    {
        // If it's not a default button, or nothing is focused, or it's disabled then it's not defaulted.
        if (!IsDefault || focus == null || !IsEnabled)
        {
            SetValue(IsDefaultedPropertyKey, BooleanBoxes.FalseBox);
            return;
        }

        var focusDO = focus as DependencyObject;
        object thisScope, focusScope;

        // If the focused thing is not in this scope then IsDefaulted = false
        AccessKeyPressedEventArgs e;

        var isDefaulted = BooleanBoxes.FalseBox;
        try
        {
            // Step 1: Determine the AccessKey scope from currently focused element
            e = new AccessKeyPressedEventArgs();
            focus.RaiseEvent(e);
            focusScope = e.Scope;

            // Step 2: Determine the AccessKey scope from this button
            e = new AccessKeyPressedEventArgs();
            RaiseEvent(e);
            thisScope = e.Scope;

            // Step 3: Compare scopes
            if (thisScope == focusScope &&
                (focusDO == null || !(bool)focusDO.GetValue(KeyboardNavigation.AcceptsReturnProperty)))
                isDefaulted = BooleanBoxes.TrueBox;
        }
        finally
        {
            SetValue(IsDefaultedPropertyKey, isDefaulted);
        }
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new ButtonAutomationPeer(this);
    }

    protected override void OnClick()
    {
        if (AutomationPeer.ListenerExists(AutomationEvents.InvokePatternOnInvoked))
        {
            var peer = UIElementAutomationPeer.CreatePeerForElement(this);
            peer?.RaiseAutomationEvent(AutomationEvents.InvokePatternOnInvoked);
        }

        // base.OnClick should be called first. 
        // Our default command for Cancel Button to close dialog should happen 
        // after Button's click event handler has been called.
        // If there is excption and it's a Cancel button and RoutedCommand is null, 
        // We will raise Window.DialogCancelCommand.
        try
        {
            base.OnClick();
        }
        finally
        {
            // When the Button RoutedCommand is null, if it's a Cancel Button, Window.DialogCancelCommand will
            // be the default command. Do not assign Window.DialogCancelCommand to Button.Command.
            // If in Button click handler user nulls the Command, we still want to provide the default behavior.
            if (Command == null && IsCancel)
                // Can't invoke Window.DialogCancelCommand directly. Have to raise event.
                // Filed bug 936090: Commanding perf issue: can't directly invoke a command.
                CommandHelpers.ExecuteCommand(Window.DialogCancelCommand, null, this);
        }
    }
}