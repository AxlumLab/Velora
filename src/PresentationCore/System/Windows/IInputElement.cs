// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Input;

namespace System.Windows;

public interface IInputElement
{
    // Mouse          

    bool IsMouseOver { get; }

    bool IsMouseDirectlyOver { get; }

    bool IsMouseCaptured { get; }

    // Stylus
    bool IsStylusOver { get; }

    bool IsStylusDirectlyOver { get; }

    bool IsStylusCaptured { get; }

    bool IsKeyboardFocusWithin { get; }

    bool IsKeyboardFocused { get; }

    bool IsEnabled { get; }

    bool Focusable { get; set; }

    void RaiseEvent(RoutedEventArgs e);

    void AddHandler(RoutedEvent routedEvent, Delegate handler);

    void RemoveHandler(RoutedEvent routedEvent, Delegate handler);

    event MouseButtonEventHandler PreviewMouseLeftButtonDown;

    event MouseButtonEventHandler MouseLeftButtonDown;

    event MouseButtonEventHandler PreviewMouseLeftButtonUp;

    event MouseButtonEventHandler MouseLeftButtonUp;

    event MouseButtonEventHandler PreviewMouseRightButtonDown;

    event MouseButtonEventHandler MouseRightButtonDown;

    event MouseButtonEventHandler PreviewMouseRightButtonUp;

    event MouseButtonEventHandler MouseRightButtonUp;

    event MouseEventHandler PreviewMouseMove;

    event MouseEventHandler MouseMove;

    event MouseWheelEventHandler PreviewMouseWheel;

    event MouseWheelEventHandler MouseWheel;

    event MouseEventHandler MouseEnter;

    event MouseEventHandler MouseLeave;


    event MouseEventHandler GotMouseCapture;

    event MouseEventHandler LostMouseCapture;

    bool CaptureMouse();

    void ReleaseMouseCapture();

    event StylusDownEventHandler PreviewStylusDown;

    event StylusDownEventHandler StylusDown;

    event StylusEventHandler PreviewStylusUp;

    event StylusEventHandler StylusUp;

    event StylusEventHandler PreviewStylusMove;

    event StylusEventHandler StylusMove;

    event StylusEventHandler PreviewStylusInAirMove;

    event StylusEventHandler StylusInAirMove;

    event StylusEventHandler StylusEnter;

    event StylusEventHandler StylusLeave;

    event StylusEventHandler PreviewStylusInRange;

    event StylusEventHandler StylusInRange;

    event StylusEventHandler PreviewStylusOutOfRange;

    event StylusEventHandler StylusOutOfRange;

    event StylusSystemGestureEventHandler PreviewStylusSystemGesture;

    event StylusSystemGestureEventHandler StylusSystemGesture;

    event StylusButtonEventHandler StylusButtonDown;

    event StylusButtonEventHandler PreviewStylusButtonDown;

    event StylusButtonEventHandler PreviewStylusButtonUp;

    event StylusButtonEventHandler StylusButtonUp;

    event StylusEventHandler GotStylusCapture;

    event StylusEventHandler LostStylusCapture;

    bool CaptureStylus();

    void ReleaseStylusCapture();

    // Keyboard         

    event KeyEventHandler PreviewKeyDown;

    event KeyEventHandler KeyDown;

    event KeyEventHandler PreviewKeyUp;

    event KeyEventHandler KeyUp;

    bool Focus();

    event KeyboardFocusChangedEventHandler PreviewGotKeyboardFocus;

    event KeyboardFocusChangedEventHandler GotKeyboardFocus;

    event KeyboardFocusChangedEventHandler PreviewLostKeyboardFocus;

    event KeyboardFocusChangedEventHandler LostKeyboardFocus;

    // Text

    event TextCompositionEventHandler PreviewTextInput;

    event TextCompositionEventHandler TextInput;
}