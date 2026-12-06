// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

public static class Keyboard
{
    public static readonly RoutedEvent PreviewKeyDownEvent = EventManager.RegisterRoutedEvent("PreviewKeyDown",
        RoutingStrategy.Tunnel, typeof(KeyEventHandler), typeof(Keyboard));

    public static readonly RoutedEvent KeyDownEvent = EventManager.RegisterRoutedEvent("KeyDown",
        RoutingStrategy.Bubble, typeof(KeyEventHandler), typeof(Keyboard));

    public static readonly RoutedEvent PreviewKeyUpEvent = EventManager.RegisterRoutedEvent("PreviewKeyUp",
        RoutingStrategy.Tunnel, typeof(KeyEventHandler), typeof(Keyboard));

    public static readonly RoutedEvent KeyUpEvent = EventManager.RegisterRoutedEvent("KeyUp", RoutingStrategy.Bubble,
        typeof(KeyEventHandler), typeof(Keyboard));

    public static readonly RoutedEvent PreviewGotKeyboardFocusEvent =
        EventManager.RegisterRoutedEvent("PreviewGotKeyboardFocus", RoutingStrategy.Tunnel,
            typeof(KeyboardFocusChangedEventHandler), typeof(Keyboard));

    public static readonly RoutedEvent PreviewKeyboardInputProviderAcquireFocusEvent =
        EventManager.RegisterRoutedEvent("PreviewKeyboardInputProviderAcquireFocus", RoutingStrategy.Tunnel,
            typeof(KeyboardInputProviderAcquireFocusEventHandler), typeof(Keyboard));

    public static readonly RoutedEvent KeyboardInputProviderAcquireFocusEvent =
        EventManager.RegisterRoutedEvent("KeyboardInputProviderAcquireFocus", RoutingStrategy.Bubble,
            typeof(KeyboardInputProviderAcquireFocusEventHandler), typeof(Keyboard));

    public static readonly RoutedEvent GotKeyboardFocusEvent = EventManager.RegisterRoutedEvent("GotKeyboardFocus",
        RoutingStrategy.Bubble, typeof(KeyboardFocusChangedEventHandler), typeof(Keyboard));

    public static readonly RoutedEvent PreviewLostKeyboardFocusEvent =
        EventManager.RegisterRoutedEvent("PreviewLostKeyboardFocus", RoutingStrategy.Tunnel,
            typeof(KeyboardFocusChangedEventHandler), typeof(Keyboard));

    public static readonly RoutedEvent LostKeyboardFocusEvent = EventManager.RegisterRoutedEvent("LostKeyboardFocus",
        RoutingStrategy.Bubble, typeof(KeyboardFocusChangedEventHandler), typeof(Keyboard));

    public static IInputElement FocusedElement => PrimaryDevice.FocusedElement;

    public static RestoreFocusMode DefaultRestoreFocusMode
    {
        get => PrimaryDevice.DefaultRestoreFocusMode;

        set => PrimaryDevice.DefaultRestoreFocusMode = value;
    }

    public static ModifierKeys Modifiers => PrimaryDevice.Modifiers;

    public static KeyboardDevice PrimaryDevice
    {
        get
        {
            var keyboardDevice = InputManager.UnsecureCurrent.PrimaryKeyboardDevice;
            return keyboardDevice;
        }
    }

    public static void AddPreviewKeyDownHandler(DependencyObject element, KeyEventHandler handler)
    {
        UIElement.AddHandler(element, PreviewKeyDownEvent, handler);
    }

    public static void RemovePreviewKeyDownHandler(DependencyObject element, KeyEventHandler handler)
    {
        UIElement.RemoveHandler(element, PreviewKeyDownEvent, handler);
    }

    public static void AddKeyDownHandler(DependencyObject element, KeyEventHandler handler)
    {
        UIElement.AddHandler(element, KeyDownEvent, handler);
    }

    public static void RemoveKeyDownHandler(DependencyObject element, KeyEventHandler handler)
    {
        UIElement.RemoveHandler(element, KeyDownEvent, handler);
    }

    public static void AddPreviewKeyUpHandler(DependencyObject element, KeyEventHandler handler)
    {
        UIElement.AddHandler(element, PreviewKeyUpEvent, handler);
    }

    public static void RemovePreviewKeyUpHandler(DependencyObject element, KeyEventHandler handler)
    {
        UIElement.RemoveHandler(element, PreviewKeyUpEvent, handler);
    }

    public static void AddKeyUpHandler(DependencyObject element, KeyEventHandler handler)
    {
        UIElement.AddHandler(element, KeyUpEvent, handler);
    }

    public static void RemoveKeyUpHandler(DependencyObject element, KeyEventHandler handler)
    {
        UIElement.RemoveHandler(element, KeyUpEvent, handler);
    }

    public static void AddPreviewGotKeyboardFocusHandler(DependencyObject element,
        KeyboardFocusChangedEventHandler handler)
    {
        UIElement.AddHandler(element, PreviewGotKeyboardFocusEvent, handler);
    }

    public static void RemovePreviewGotKeyboardFocusHandler(DependencyObject element,
        KeyboardFocusChangedEventHandler handler)
    {
        UIElement.RemoveHandler(element, PreviewGotKeyboardFocusEvent, handler);
    }

    public static void AddPreviewKeyboardInputProviderAcquireFocusHandler(DependencyObject element,
        KeyboardInputProviderAcquireFocusEventHandler handler)
    {
        UIElement.AddHandler(element, PreviewKeyboardInputProviderAcquireFocusEvent, handler);
    }

    public static void RemovePreviewKeyboardInputProviderAcquireFocusHandler(DependencyObject element,
        KeyboardInputProviderAcquireFocusEventHandler handler)
    {
        UIElement.RemoveHandler(element, PreviewKeyboardInputProviderAcquireFocusEvent, handler);
    }

    public static void AddKeyboardInputProviderAcquireFocusHandler(DependencyObject element,
        KeyboardInputProviderAcquireFocusEventHandler handler)
    {
        UIElement.AddHandler(element, KeyboardInputProviderAcquireFocusEvent, handler);
    }

    public static void RemoveKeyboardInputProviderAcquireFocusHandler(DependencyObject element,
        KeyboardInputProviderAcquireFocusEventHandler handler)
    {
        UIElement.RemoveHandler(element, KeyboardInputProviderAcquireFocusEvent, handler);
    }

    public static void AddGotKeyboardFocusHandler(DependencyObject element, KeyboardFocusChangedEventHandler handler)
    {
        UIElement.AddHandler(element, GotKeyboardFocusEvent, handler);
    }

    public static void RemoveGotKeyboardFocusHandler(DependencyObject element, KeyboardFocusChangedEventHandler handler)
    {
        UIElement.RemoveHandler(element, GotKeyboardFocusEvent, handler);
    }

    public static void AddPreviewLostKeyboardFocusHandler(DependencyObject element,
        KeyboardFocusChangedEventHandler handler)
    {
        UIElement.AddHandler(element, PreviewLostKeyboardFocusEvent, handler);
    }

    public static void RemovePreviewLostKeyboardFocusHandler(DependencyObject element,
        KeyboardFocusChangedEventHandler handler)
    {
        UIElement.RemoveHandler(element, PreviewLostKeyboardFocusEvent, handler);
    }

    public static void AddLostKeyboardFocusHandler(DependencyObject element, KeyboardFocusChangedEventHandler handler)
    {
        UIElement.AddHandler(element, LostKeyboardFocusEvent, handler);
    }

    public static void RemoveLostKeyboardFocusHandler(DependencyObject element,
        KeyboardFocusChangedEventHandler handler)
    {
        UIElement.RemoveHandler(element, LostKeyboardFocusEvent, handler);
    }

    public static void ClearFocus()
    {
        PrimaryDevice.ClearFocus();
    }

    public static IInputElement Focus(IInputElement element)
    {
        return PrimaryDevice.Focus(element);
    }

    public static bool IsKeyDown(Key key)
    {
        return PrimaryDevice.IsKeyDown(key);
    }

    public static bool IsKeyUp(Key key)
    {
        return PrimaryDevice.IsKeyUp(key);
    }

    public static bool IsKeyToggled(Key key)
    {
        return PrimaryDevice.IsKeyToggled(key);
    }

    public static KeyStates GetKeyStates(Key key)
    {
        return PrimaryDevice.GetKeyStates(key);
    }

    // Check for Valid enum, as any int can be casted to the enum.
    internal static bool IsValidKey(Key key)
    {
        return (int)key is >= (int)Key.None and <= (int)Key.OemClear;
    }

    internal static bool IsFocusable(DependencyObject element)
    {
        // This should really be its own property, but it is hard to do efficiently.
        if (element == null) return false;

        var uie = element as UIElement;
        if (uie != null)
            if (!uie.IsVisible)
                return false;

        if (!(bool)element.GetValue(UIElement.IsEnabledProperty)) return false;

        // There are too many conflicting desires for whether or not
        // an element is focusable.  We need to differentiate between
        // a false default value, and the user specifying false
        // explicitly.
        //
        var valueSource = element.GetValueSource(UIElement.FocusableProperty, null, out var hasModifiers);
        var focusable = (bool)element.GetValue(UIElement.FocusableProperty);

        if (!focusable && valueSource == BaseValueSourceInternal.Default && !hasModifiers)
        {
            // The Focusable property was not explicitly set to anything.
            // The default value is generally false, but true in a few cases.

            if (FocusManager.GetIsFocusScope(element))
                // Focus scopes are considered focusable, even if
                // the Focusable property is false.
                return true;

            if (uie != null && uie.InternalVisualParent == null)
            {
                var presentationSource = PresentationSource.CriticalFromVisual(uie);
                if (presentationSource != null)
                    // A UIElements that is the root of a PresentationSource is considered focusable.
                    return true;
            }
        }

        return focusable;
    }
}