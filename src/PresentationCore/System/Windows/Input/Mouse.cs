// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

public static class Mouse
{
    public const int MouseWheelDeltaForOneLine = 120;

    public static readonly RoutedEvent PreviewMouseMoveEvent = EventManager.RegisterRoutedEvent("PreviewMouseMove",
        RoutingStrategy.Tunnel, typeof(MouseEventHandler), typeof(Mouse));

    public static readonly RoutedEvent MouseMoveEvent = EventManager.RegisterRoutedEvent("MouseMove",
        RoutingStrategy.Bubble, typeof(MouseEventHandler), typeof(Mouse));

    public static readonly RoutedEvent PreviewMouseDownOutsideCapturedElementEvent =
        EventManager.RegisterRoutedEvent("PreviewMouseDownOutsideCapturedElement", RoutingStrategy.Tunnel,
            typeof(MouseButtonEventHandler), typeof(Mouse));

    public static readonly RoutedEvent PreviewMouseUpOutsideCapturedElementEvent =
        EventManager.RegisterRoutedEvent("PreviewMouseUpOutsideCapturedElement", RoutingStrategy.Tunnel,
            typeof(MouseButtonEventHandler), typeof(Mouse));

    public static readonly RoutedEvent PreviewMouseDownEvent = EventManager.RegisterRoutedEvent("PreviewMouseDown",
        RoutingStrategy.Tunnel, typeof(MouseButtonEventHandler), typeof(Mouse));

    public static readonly RoutedEvent MouseDownEvent = EventManager.RegisterRoutedEvent("MouseDown",
        RoutingStrategy.Bubble, typeof(MouseButtonEventHandler), typeof(Mouse));

    public static readonly RoutedEvent PreviewMouseUpEvent = EventManager.RegisterRoutedEvent("PreviewMouseUp",
        RoutingStrategy.Tunnel, typeof(MouseButtonEventHandler), typeof(Mouse));

    public static readonly RoutedEvent MouseUpEvent = EventManager.RegisterRoutedEvent("MouseUp",
        RoutingStrategy.Bubble, typeof(MouseButtonEventHandler), typeof(Mouse));

    public static readonly RoutedEvent PreviewMouseWheelEvent = EventManager.RegisterRoutedEvent("PreviewMouseWheel",
        RoutingStrategy.Tunnel, typeof(MouseWheelEventHandler), typeof(Mouse));

    public static readonly RoutedEvent MouseWheelEvent = EventManager.RegisterRoutedEvent("MouseWheel",
        RoutingStrategy.Bubble, typeof(MouseWheelEventHandler), typeof(Mouse));

    public static readonly RoutedEvent MouseEnterEvent = EventManager.RegisterRoutedEvent("MouseEnter",
        RoutingStrategy.Direct, typeof(MouseEventHandler), typeof(Mouse));

    public static readonly RoutedEvent MouseLeaveEvent = EventManager.RegisterRoutedEvent("MouseLeave",
        RoutingStrategy.Direct, typeof(MouseEventHandler), typeof(Mouse));

    public static readonly RoutedEvent GotMouseCaptureEvent = EventManager.RegisterRoutedEvent("GotMouseCapture",
        RoutingStrategy.Bubble, typeof(MouseEventHandler), typeof(Mouse));

    public static readonly RoutedEvent LostMouseCaptureEvent = EventManager.RegisterRoutedEvent("LostMouseCapture",
        RoutingStrategy.Bubble, typeof(MouseEventHandler), typeof(Mouse));

    public static readonly RoutedEvent QueryCursorEvent = EventManager.RegisterRoutedEvent("QueryCursor",
        RoutingStrategy.Bubble, typeof(QueryCursorEventHandler), typeof(Mouse));

    public static IInputElement DirectlyOver => PrimaryDevice.DirectlyOver;

    public static IInputElement Captured => PrimaryDevice.Captured;

    internal static CaptureMode CapturedMode => PrimaryDevice.CapturedMode;

    public static Cursor OverrideCursor
    {
        get => PrimaryDevice.OverrideCursor;

        set =>
            // forwarding to the MouseDevice, will be validated there.	
            PrimaryDevice.OverrideCursor = value;
    }

    public static MouseButtonState LeftButton => PrimaryDevice.LeftButton;

    public static MouseButtonState RightButton => PrimaryDevice.RightButton;

    public static MouseButtonState MiddleButton => PrimaryDevice.MiddleButton;

    public static MouseButtonState XButton1 => PrimaryDevice.XButton1;

    public static MouseButtonState XButton2 => PrimaryDevice.XButton2;

    public static MouseDevice PrimaryDevice
    {
        get
        {
            MouseDevice mouseDevice;
            //there is a link demand on the Current property
            mouseDevice = InputManager.UnsecureCurrent.PrimaryMouseDevice;
            return mouseDevice;
        }
    }

    public static void AddPreviewMouseMoveHandler(DependencyObject element, MouseEventHandler handler)
    {
        UIElement.AddHandler(element, PreviewMouseMoveEvent, handler);
    }

    public static void RemovePreviewMouseMoveHandler(DependencyObject element, MouseEventHandler handler)
    {
        UIElement.RemoveHandler(element, PreviewMouseMoveEvent, handler);
    }

    public static void AddMouseMoveHandler(DependencyObject element, MouseEventHandler handler)
    {
        UIElement.AddHandler(element, MouseMoveEvent, handler);
    }

    public static void RemoveMouseMoveHandler(DependencyObject element, MouseEventHandler handler)
    {
        UIElement.RemoveHandler(element, MouseMoveEvent, handler);
    }

    public static void AddPreviewMouseDownOutsideCapturedElementHandler(DependencyObject element,
        MouseButtonEventHandler handler)
    {
        UIElement.AddHandler(element, PreviewMouseDownOutsideCapturedElementEvent, handler);
    }

    public static void RemovePreviewMouseDownOutsideCapturedElementHandler(DependencyObject element,
        MouseButtonEventHandler handler)
    {
        UIElement.RemoveHandler(element, PreviewMouseDownOutsideCapturedElementEvent, handler);
    }

    public static void AddPreviewMouseUpOutsideCapturedElementHandler(DependencyObject element,
        MouseButtonEventHandler handler)
    {
        UIElement.AddHandler(element, PreviewMouseUpOutsideCapturedElementEvent, handler);
    }

    public static void RemovePreviewMouseUpOutsideCapturedElementHandler(DependencyObject element,
        MouseButtonEventHandler handler)
    {
        UIElement.RemoveHandler(element, PreviewMouseUpOutsideCapturedElementEvent, handler);
    }

    public static void AddPreviewMouseDownHandler(DependencyObject element, MouseButtonEventHandler handler)
    {
        UIElement.AddHandler(element, PreviewMouseDownEvent, handler);
    }

    public static void RemovePreviewMouseDownHandler(DependencyObject element, MouseButtonEventHandler handler)
    {
        UIElement.RemoveHandler(element, PreviewMouseDownEvent, handler);
    }

    public static void AddMouseDownHandler(DependencyObject element, MouseButtonEventHandler handler)
    {
        UIElement.AddHandler(element, MouseDownEvent, handler);
    }

    public static void RemoveMouseDownHandler(DependencyObject element, MouseButtonEventHandler handler)
    {
        UIElement.RemoveHandler(element, MouseDownEvent, handler);
    }

    public static void AddPreviewMouseUpHandler(DependencyObject element, MouseButtonEventHandler handler)
    {
        UIElement.AddHandler(element, PreviewMouseUpEvent, handler);
    }

    public static void RemovePreviewMouseUpHandler(DependencyObject element, MouseButtonEventHandler handler)
    {
        UIElement.RemoveHandler(element, PreviewMouseUpEvent, handler);
    }

    public static void AddMouseUpHandler(DependencyObject element, MouseButtonEventHandler handler)
    {
        UIElement.AddHandler(element, MouseUpEvent, handler);
    }

    public static void RemoveMouseUpHandler(DependencyObject element, MouseButtonEventHandler handler)
    {
        UIElement.RemoveHandler(element, MouseUpEvent, handler);
    }

    public static void AddPreviewMouseWheelHandler(DependencyObject element, MouseWheelEventHandler handler)
    {
        UIElement.AddHandler(element, PreviewMouseWheelEvent, handler);
    }

    public static void RemovePreviewMouseWheelHandler(DependencyObject element, MouseWheelEventHandler handler)
    {
        UIElement.RemoveHandler(element, PreviewMouseWheelEvent, handler);
    }

    public static void AddMouseWheelHandler(DependencyObject element, MouseWheelEventHandler handler)
    {
        UIElement.AddHandler(element, MouseWheelEvent, handler);
    }

    public static void RemoveMouseWheelHandler(DependencyObject element, MouseWheelEventHandler handler)
    {
        UIElement.RemoveHandler(element, MouseWheelEvent, handler);
    }

    public static void AddMouseEnterHandler(DependencyObject element, MouseEventHandler handler)
    {
        UIElement.AddHandler(element, MouseEnterEvent, handler);
    }

    public static void RemoveMouseEnterHandler(DependencyObject element, MouseEventHandler handler)
    {
        UIElement.RemoveHandler(element, MouseEnterEvent, handler);
    }

    public static void AddMouseLeaveHandler(DependencyObject element, MouseEventHandler handler)
    {
        UIElement.AddHandler(element, MouseLeaveEvent, handler);
    }

    public static void RemoveMouseLeaveHandler(DependencyObject element, MouseEventHandler handler)
    {
        UIElement.RemoveHandler(element, MouseLeaveEvent, handler);
    }

    public static void AddGotMouseCaptureHandler(DependencyObject element, MouseEventHandler handler)
    {
        UIElement.AddHandler(element, GotMouseCaptureEvent, handler);
    }

    public static void RemoveGotMouseCaptureHandler(DependencyObject element, MouseEventHandler handler)
    {
        UIElement.RemoveHandler(element, GotMouseCaptureEvent, handler);
    }

    public static void AddLostMouseCaptureHandler(DependencyObject element, MouseEventHandler handler)
    {
        UIElement.AddHandler(element, LostMouseCaptureEvent, handler);
    }

    public static void RemoveLostMouseCaptureHandler(DependencyObject element, MouseEventHandler handler)
    {
        UIElement.RemoveHandler(element, LostMouseCaptureEvent, handler);
    }

    public static void AddQueryCursorHandler(DependencyObject element, QueryCursorEventHandler handler)
    {
        UIElement.AddHandler(element, QueryCursorEvent, handler);
    }

    public static void RemoveQueryCursorHandler(DependencyObject element, QueryCursorEventHandler handler)
    {
        UIElement.RemoveHandler(element, QueryCursorEvent, handler);
    }

    public static bool Capture(IInputElement element)
    {
        return PrimaryDevice.Capture(element);
    }

    public static bool Capture(IInputElement element, CaptureMode captureMode)
    {
        return PrimaryDevice.Capture(element, captureMode);
    }

    public static int GetIntermediatePoints(IInputElement relativeTo, Point[] points)
    {
        // Security Mitigation: do not give out input state if the device is not active.
        if (PrimaryDevice.IsActive)
            if (relativeTo != null)
            {
                var inputSource =
                    PresentationSource.FromDependencyObject(
                        InputElement.GetContainingVisual(relativeTo as DependencyObject));
                if (inputSource != null)
                    if (inputSource.GetInputProvider(typeof(MouseDevice)) is IMouseInputProvider mouseInputProvider)
                        return mouseInputProvider.GetIntermediatePoints(relativeTo, points);
            }

        return -1;
    }

    public static bool SetCursor(Cursor cursor)
    {
        return PrimaryDevice.SetCursor(cursor);
    }

    public static Point GetPosition(IInputElement relativeTo)
    {
        return PrimaryDevice.GetPosition(relativeTo);
    }

    public static void Synchronize()
    {
        PrimaryDevice.Synchronize();
    }

    public static void UpdateCursor()
    {
        PrimaryDevice.UpdateCursor();
    }
}