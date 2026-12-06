// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Windows.Input;
using System.Windows.Media;
using MS.Internal.Commands;
using MS.Internal.KnownBoxes;
using MS.Internal.PresentationFramework;

namespace System.Windows.Controls.Primitives;

[DefaultEvent("Click")]
[Localizability(LocalizationCategory.Button)]
public abstract class ButtonBase : ContentControl, ICommandSource
{
    public static readonly RoutedEvent ClickEvent = EventManager.RegisterRoutedEvent("Click", RoutingStrategy.Bubble,
        typeof(RoutedEventHandler), typeof(ButtonBase));

    [CommonDependencyProperty] public static readonly DependencyProperty CommandProperty =
        DependencyProperty.Register(
            "Command",
            typeof(ICommand),
            typeof(ButtonBase),
            new FrameworkPropertyMetadata(null,
                OnCommandChanged));

    [CommonDependencyProperty] public static readonly DependencyProperty CommandParameterProperty =
        DependencyProperty.Register(
            "CommandParameter",
            typeof(object),
            typeof(ButtonBase),
            new FrameworkPropertyMetadata(
                null,
                OnCommandParameterChanged));

    [CommonDependencyProperty] public static readonly DependencyProperty CommandTargetProperty =
        DependencyProperty.Register(
            "CommandTarget",
            typeof(IInputElement),
            typeof(ButtonBase),
            new FrameworkPropertyMetadata((IInputElement)null));

    internal static readonly DependencyPropertyKey IsPressedPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "IsPressed",
            typeof(bool),
            typeof(ButtonBase),
            new FrameworkPropertyMetadata(
                BooleanBoxes.FalseBox,
                OnIsPressedChanged));

    [CommonDependencyProperty] public static readonly DependencyProperty IsPressedProperty =
        IsPressedPropertyKey.DependencyProperty;

    public static readonly DependencyProperty ClickModeProperty =
        DependencyProperty.Register(
            "ClickMode",
            typeof(ClickMode),
            typeof(ButtonBase),
            new FrameworkPropertyMetadata(ClickMode.Release),
            IsValidClickMode);

    static ButtonBase()
    {
        EventManager.RegisterClassHandler(typeof(ButtonBase), AccessKeyManager.AccessKeyPressedEvent,
            new AccessKeyPressedEventHandler(OnAccessKeyPressed));
        KeyboardNavigation.AcceptsReturnProperty.OverrideMetadata(typeof(ButtonBase),
            new FrameworkPropertyMetadata(BooleanBoxes.TrueBox));

        // Disable IME on button.
        //  - key typing should not be eaten by IME.
        //  - when the button has a focus, IME's disabled status should be indicated as
        //    grayed buttons on the language bar.
        InputMethod.IsInputMethodEnabledProperty.OverrideMetadata(typeof(ButtonBase),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox, FrameworkPropertyMetadataOptions.Inherits));

        IsMouseOverPropertyKey.OverrideMetadata(typeof(ButtonBase),
            new UIPropertyMetadata(OnVisualStatePropertyChanged));
        IsEnabledProperty.OverrideMetadata(typeof(ButtonBase), new UIPropertyMetadata(OnVisualStatePropertyChanged));
    }


    private bool IsInMainFocusScope => FocusManager.GetFocusScope(this) is not Visual focusScope ||
                                       VisualTreeHelper.GetParent(focusScope) == null;

    [Browsable(false)]
    [Category("Appearance")]
    [ReadOnly(true)]
    public bool IsPressed
    {
        get => (bool)GetValue(IsPressedProperty);
        protected set => SetValue(IsPressedPropertyKey, BooleanBoxes.Box(value));
    }

    protected override bool IsEnabledCore => base.IsEnabledCore && CanExecute;


    [Bindable(true)]
    [Category("Behavior")]
    public ClickMode ClickMode
    {
        get => (ClickMode)GetValue(ClickModeProperty);
        set => SetValue(ClickModeProperty, value);
    }

    private bool IsSpaceKeyDown
    {
        get => ReadControlFlag(ControlBoolFlags.IsSpaceKeyDown);
        set => WriteControlFlag(ControlBoolFlags.IsSpaceKeyDown, value);
    }

    private bool CanExecute
    {
        get => !ReadControlFlag(ControlBoolFlags.CommandDisabled);
        set
        {
            if (value != CanExecute)
            {
                WriteControlFlag(ControlBoolFlags.CommandDisabled, !value);
                CoerceValue(IsEnabledProperty);
            }
        }
    }

    [Bindable(true)]
    [Category("Action")]
    [Localizability(LocalizationCategory.NeverLocalize)]
    public ICommand Command
    {
        get => (ICommand)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    [Bindable(true)]
    [Category("Action")]
    [Localizability(LocalizationCategory.NeverLocalize)]
    public object CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    [Bindable(true)]
    [Category("Action")]
    public IInputElement CommandTarget
    {
        get => (IInputElement)GetValue(CommandTargetProperty);
        set => SetValue(CommandTargetProperty, value);
    }


    protected virtual void OnClick()
    {
        RoutedEventArgs newEvent = new(ClickEvent, this);
        RaiseEvent(newEvent);

        CommandHelpers.ExecuteCommandSource(this);
    }


    protected virtual void OnIsPressedChanged(DependencyPropertyChangedEventArgs e)
    {
        OnVisualStatePropertyChanged(this, e);
    }

    internal void AutomationButtonBaseClick()
    {
        OnClick();
    }

    private static bool IsValidClickMode(object o)
    {
        var value = (ClickMode)o;
        return value is ClickMode.Press
            or ClickMode.Release
            or ClickMode.Hover;
    }

    protected internal override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);

        // *** Workaround ***
        // We need OnMouseRealyOver Property here
        //
        // There is a problem when Button is capturing the Mouse and resizing untill the mouse fall of the Button
        // During that time, Button and Mouse didn't really move. However, we need to update the IsPressed property
        // because mouse is no longer over the button.
        // We migth need a new property called *** IsMouseReallyOver *** property, so we can update IsPressed when
        // it's changed. (Can't use IsMouseOver or IsMouseDirectlyOver 'coz once Mouse is captured, they're alway 'true'.
        //

        // Update IsPressed property
        if (IsMouseCaptured && Mouse.PrimaryDevice.LeftButton == MouseButtonState.Pressed && !IsSpaceKeyDown)
            // At this point, RenderSize is not updated. We must use finalSize instead.
            UpdateIsPressed();
    }

    private static void OnIsPressedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (ButtonBase)d;
        ctrl.OnIsPressedChanged(e);
    }

    private static void OnAccessKeyPressed(object sender, AccessKeyPressedEventArgs e)
    {
        if (!e.Handled && e.Scope == null && e.Target == null) e.Target = (UIElement)sender;
    }

    private void UpdateIsPressed()
    {
        var pos = Mouse.PrimaryDevice.GetPosition(this);

        if (pos.X >= 0 && pos.X <= ActualWidth && pos.Y >= 0 && pos.Y <= ActualHeight)
        {
            if (!IsPressed) SetIsPressed(true);
        }
        else if (IsPressed)
        {
            SetIsPressed(false);
        }
    }

    [Category("Behavior")]
    public event RoutedEventHandler Click
    {
        add => AddHandler(ClickEvent, value);
        remove => RemoveHandler(ClickEvent, value);
    }

    private void SetIsPressed(bool pressed)
    {
        if (pressed)
            SetValue(IsPressedPropertyKey, BooleanBoxes.Box(pressed));
        else
            ClearValue(IsPressedPropertyKey);
    }

    private static void OnCommandChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var b = (ButtonBase)d;
        b.OnCommandChanged((ICommand)e.OldValue, (ICommand)e.NewValue);
    }

    private void OnCommandChanged(ICommand oldCommand, ICommand newCommand)
    {
        if (oldCommand != null) UnhookCommand(oldCommand);
        if (newCommand != null) HookCommand(newCommand);
    }

    private void UnhookCommand(ICommand command)
    {
        CanExecuteChangedEventManager.RemoveHandler(command, OnCanExecuteChanged);
        UpdateCanExecute();
    }

    private void HookCommand(ICommand command)
    {
        CanExecuteChangedEventManager.AddHandler(command, OnCanExecuteChanged);
        UpdateCanExecute();
    }

    private void OnCanExecuteChanged(object sender, EventArgs e)
    {
        UpdateCanExecute();
    }

    private void UpdateCanExecute()
    {
        if (Command != null)
            CanExecute = CommandHelpers.CanExecuteCommandSource(this);
        else
            CanExecute = true;
    }

    private static void OnCommandParameterChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var b = (ButtonBase)d;
        b.UpdateCanExecute();
    }


    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        // Ignore when in hover-click mode.
        if (ClickMode != ClickMode.Hover)
        {
            e.Handled = true;

            // Always set focus on itself
            // In case ButtonBase is inside a nested focus scope we should restore the focus OnLostMouseCapture
            Focus();

            // It is possible that the mouse state could have changed during all of
            // the call-outs that have happened so far.
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                // Capture the mouse, and make sure we got it.
                // WARNING: callout
                CaptureMouse();
                if (IsMouseCaptured)
                {
                    // Though we have already checked this state, our call to CaptureMouse
                    // could also end up changing the state, so we check it again.
                    if (e.ButtonState == MouseButtonState.Pressed)
                    {
                        if (!IsPressed) SetIsPressed(true);
                    }
                    else
                    {
                        // Release capture since we decided not to press the button.
                        ReleaseMouseCapture();
                    }
                }
            }

            if (ClickMode == ClickMode.Press)
            {
                var exceptionThrown = true;
                try
                {
                    OnClick();
                    exceptionThrown = false;
                }
                finally
                {
                    if (exceptionThrown)
                    {
                        // Cleanup the buttonbase state
                        SetIsPressed(false);
                        ReleaseMouseCapture();
                    }
                }
            }
        }

        base.OnMouseLeftButtonDown(e);
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        // Ignore when in hover-click mode.
        if (ClickMode != ClickMode.Hover)
        {
            e.Handled = true;
            var shouldClick = !IsSpaceKeyDown && IsPressed && ClickMode == ClickMode.Release;

            if (IsMouseCaptured && !IsSpaceKeyDown) ReleaseMouseCapture();

            if (shouldClick) OnClick();
        }

        base.OnMouseLeftButtonUp(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (ClickMode != ClickMode.Hover &&
            IsMouseCaptured && Mouse.PrimaryDevice.LeftButton == MouseButtonState.Pressed && !IsSpaceKeyDown)
        {
            UpdateIsPressed();

            e.Handled = true;
        }
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);

        if (e.OriginalSource == this && ClickMode != ClickMode.Hover && !IsSpaceKeyDown)
        {
            // If we are inside a nested focus scope - we should restore the focus to the main focus scope
            // This will cover the scenarios like ToolBar buttons
            if (IsKeyboardFocused && !IsInMainFocusScope)
                Keyboard.Focus(null);

            // When we lose capture, the button should not look pressed anymore
            // -- unless the spacebar is still down, in which case we are still pressed.
            SetIsPressed(false);
        }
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
            {
                // Hovering over the button will click in the OnHover click mode
                SetIsPressed(true);
                OnClick();
            }
            else
            {
                SetIsPressed(false);
            }

            return true;
        }

        return false;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (ClickMode == ClickMode.Hover)
            // Ignore when in hover-click mode.
            return;

        if (e.Key == Key.Space)
        {
            // Alt+Space should bring up system menu, we shouldn't handle it.
            if ((Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Alt)) != ModifierKeys.Alt)
                if (!IsMouseCaptured && e.OriginalSource == this)
                {
                    IsSpaceKeyDown = true;
                    SetIsPressed(true);
                    CaptureMouse();

                    if (ClickMode == ClickMode.Press) OnClick();

                    e.Handled = true;
                }
        }
        else if (e.Key == Key.Enter && (bool)GetValue(KeyboardNavigation.AcceptsReturnProperty))
        {
            if (e.OriginalSource == this)
            {
                IsSpaceKeyDown = false;
                SetIsPressed(false);
                if (IsMouseCaptured) ReleaseMouseCapture();

                OnClick();
                e.Handled = true;
            }
        }
        else
        {
            // On any other key we set IsPressed to false only if Space key is pressed
            if (IsSpaceKeyDown)
            {
                SetIsPressed(false);
                IsSpaceKeyDown = false;
                if (IsMouseCaptured) ReleaseMouseCapture();
            }
        }
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);

        if (ClickMode == ClickMode.Hover)
            // Ignore when in hover-click mode.
            return;

        if (e.Key == Key.Space && IsSpaceKeyDown)
            // Alt+Space should bring up system menu, we shouldn't handle it.
            if ((Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Alt)) != ModifierKeys.Alt)
            {
                IsSpaceKeyDown = false;
                if (GetMouseLeftButtonReleased())
                {
                    var shouldClick = IsPressed && ClickMode == ClickMode.Release;

                    // Release mouse capture if left mouse button is not pressed
                    if (IsMouseCaptured)
                        // OnLostMouseCapture set IsPressed to false
                        ReleaseMouseCapture();

                    if (shouldClick)
                        OnClick();
                }
                else
                {
                    // IsPressed state is updated only if mouse is captured (bugfix 919349)
                    if (IsMouseCaptured)
                        UpdateIsPressed();
                }

                e.Handled = true;
            }
    }

    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);

        if (ClickMode == ClickMode.Hover)
            // Ignore when in hover-click mode.
            return;

        if (e.OriginalSource == this)
        {
            if (IsPressed) SetIsPressed(false);

            if (IsMouseCaptured)
                ReleaseMouseCapture();

            IsSpaceKeyDown = false;
        }
    }

    protected override void OnAccessKey(AccessKeyEventArgs e)
    {
        if (e.IsMultiple)
            base.OnAccessKey(e);
        else
            // Don't call the base b/c we don't want to take focus
            OnClick();
    }

    private bool GetMouseLeftButtonReleased()
    {
        return InputManager.Current.PrimaryMouseDevice.LeftButton == MouseButtonState.Released;
    }


    internal override void ChangeVisualState(bool useTransitions)
    {
        if (!IsEnabled)
            VisualStateManager.GoToState(this, VisualStates.StateDisabled, useTransitions);
        else if (IsPressed)
            VisualStateManager.GoToState(this, VisualStates.StatePressed, useTransitions);
        else if (IsMouseOver)
            VisualStateManager.GoToState(this, VisualStates.StateMouseOver, useTransitions);
        else
            VisualStateManager.GoToState(this, VisualStates.StateNormal, useTransitions);

        if (IsKeyboardFocused)
            VisualStateManager.GoToState(this, VisualStates.StateFocused, useTransitions);
        else
            VisualStateManager.GoToState(this, VisualStates.StateUnfocused, useTransitions);

        base.ChangeVisualState(useTransitions);
    }
}