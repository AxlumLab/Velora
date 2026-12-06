// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

public static class Stylus
{
    public static readonly RoutedEvent PreviewStylusDownEvent = EventManager.RegisterRoutedEvent("PreviewStylusDown",
        RoutingStrategy.Tunnel, typeof(StylusDownEventHandler), typeof(Stylus));

    public static readonly RoutedEvent StylusDownEvent = EventManager.RegisterRoutedEvent("StylusDown",
        RoutingStrategy.Bubble, typeof(StylusDownEventHandler), typeof(Stylus));

    public static readonly RoutedEvent PreviewStylusUpEvent = EventManager.RegisterRoutedEvent("PreviewStylusUp",
        RoutingStrategy.Tunnel, typeof(StylusEventHandler), typeof(Stylus));

    public static readonly RoutedEvent StylusUpEvent = EventManager.RegisterRoutedEvent("StylusUp",
        RoutingStrategy.Bubble, typeof(StylusEventHandler), typeof(Stylus));

    public static readonly RoutedEvent PreviewStylusMoveEvent = EventManager.RegisterRoutedEvent("PreviewStylusMove",
        RoutingStrategy.Tunnel, typeof(StylusEventHandler), typeof(Stylus));

    public static readonly RoutedEvent StylusMoveEvent = EventManager.RegisterRoutedEvent("StylusMove",
        RoutingStrategy.Bubble, typeof(StylusEventHandler), typeof(Stylus));

    public static readonly RoutedEvent PreviewStylusInAirMoveEvent =
        EventManager.RegisterRoutedEvent("PreviewStylusInAirMove", RoutingStrategy.Tunnel, typeof(StylusEventHandler),
            typeof(Stylus));

    public static readonly RoutedEvent StylusInAirMoveEvent = EventManager.RegisterRoutedEvent("StylusInAirMove",
        RoutingStrategy.Bubble, typeof(StylusEventHandler), typeof(Stylus));

    public static readonly RoutedEvent StylusEnterEvent = EventManager.RegisterRoutedEvent("StylusEnter",
        RoutingStrategy.Direct, typeof(StylusEventHandler), typeof(Stylus));

    public static readonly RoutedEvent StylusLeaveEvent = EventManager.RegisterRoutedEvent("StylusLeave",
        RoutingStrategy.Direct, typeof(StylusEventHandler), typeof(Stylus));

    public static readonly RoutedEvent PreviewStylusInRangeEvent =
        EventManager.RegisterRoutedEvent("PreviewStylusInRange", RoutingStrategy.Tunnel, typeof(StylusEventHandler),
            typeof(Stylus));

    public static readonly RoutedEvent StylusInRangeEvent = EventManager.RegisterRoutedEvent("StylusInRange",
        RoutingStrategy.Bubble, typeof(StylusEventHandler), typeof(Stylus));

    public static readonly RoutedEvent PreviewStylusOutOfRangeEvent =
        EventManager.RegisterRoutedEvent("PreviewStylusOutOfRange", RoutingStrategy.Tunnel, typeof(StylusEventHandler),
            typeof(Stylus));

    public static readonly RoutedEvent StylusOutOfRangeEvent = EventManager.RegisterRoutedEvent("StylusOutOfRange",
        RoutingStrategy.Bubble, typeof(StylusEventHandler), typeof(Stylus));

    public static readonly RoutedEvent PreviewStylusSystemGestureEvent =
        EventManager.RegisterRoutedEvent("PreviewStylusSystemGesture", RoutingStrategy.Tunnel,
            typeof(StylusSystemGestureEventHandler), typeof(Stylus));

    public static readonly RoutedEvent StylusSystemGestureEvent =
        EventManager.RegisterRoutedEvent("StylusSystemGesture", RoutingStrategy.Bubble,
            typeof(StylusSystemGestureEventHandler), typeof(Stylus));

    public static readonly RoutedEvent GotStylusCaptureEvent = EventManager.RegisterRoutedEvent("GotStylusCapture",
        RoutingStrategy.Bubble, typeof(StylusEventHandler), typeof(Stylus));

    public static readonly RoutedEvent LostStylusCaptureEvent = EventManager.RegisterRoutedEvent("LostStylusCapture",
        RoutingStrategy.Bubble, typeof(StylusEventHandler), typeof(Stylus));

    public static readonly RoutedEvent StylusButtonDownEvent = EventManager.RegisterRoutedEvent("StylusButtonDown",
        RoutingStrategy.Bubble, typeof(StylusButtonEventHandler), typeof(Stylus));


    public static readonly RoutedEvent StylusButtonUpEvent = EventManager.RegisterRoutedEvent("StylusButtonUp",
        RoutingStrategy.Bubble, typeof(StylusButtonEventHandler), typeof(Stylus));


    public static readonly RoutedEvent PreviewStylusButtonDownEvent =
        EventManager.RegisterRoutedEvent("PreviewStylusButtonDown", RoutingStrategy.Tunnel,
            typeof(StylusButtonEventHandler), typeof(Stylus));


    public static readonly RoutedEvent PreviewStylusButtonUpEvent =
        EventManager.RegisterRoutedEvent("PreviewStylusButtonUp", RoutingStrategy.Tunnel,
            typeof(StylusButtonEventHandler), typeof(Stylus));

    public static readonly DependencyProperty IsPressAndHoldEnabledProperty
        = DependencyProperty.RegisterAttached("IsPressAndHoldEnabled", typeof(bool), typeof(Stylus),
            new PropertyMetadata(
                true)); // note we can't specify inherits in frameworkcore.  new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.Inherits)

    public static readonly DependencyProperty IsFlicksEnabledProperty
        = DependencyProperty.RegisterAttached("IsFlicksEnabled", typeof(bool), typeof(Stylus),
            new PropertyMetadata(
                true)); // note we can't specify inherits in frameworkcore.  new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.Inherits)

    public static readonly DependencyProperty IsTapFeedbackEnabledProperty
        = DependencyProperty.RegisterAttached("IsTapFeedbackEnabled", typeof(bool), typeof(Stylus),
            new PropertyMetadata(
                true)); // note we can't specify inherits in frameworkcore.  new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.Inherits)

    public static readonly DependencyProperty IsTouchFeedbackEnabledProperty
        = DependencyProperty.RegisterAttached("IsTouchFeedbackEnabled", typeof(bool), typeof(Stylus),
            new PropertyMetadata(
                true)); // note we can't specify inherits in frameworkcore.  new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.Inherits)


    public static IInputElement DirectlyOver => CurrentStylusDevice?.DirectlyOver;

    public static IInputElement Captured => CurrentStylusDevice?.Captured ?? Mouse.Captured;

    public static StylusDevice CurrentStylusDevice => StylusLogic.CurrentStylusLogic?.CurrentStylusDevice?.StylusDevice;

    public static void AddPreviewStylusDownHandler(DependencyObject element, StylusDownEventHandler handler)
    {
        UIElement.AddHandler(element, PreviewStylusDownEvent, handler);
    }

    public static void RemovePreviewStylusDownHandler(DependencyObject element, StylusDownEventHandler handler)
    {
        UIElement.RemoveHandler(element, PreviewStylusDownEvent, handler);
    }

    public static void AddStylusDownHandler(DependencyObject element, StylusDownEventHandler handler)
    {
        UIElement.AddHandler(element, StylusDownEvent, handler);
    }

    public static void RemoveStylusDownHandler(DependencyObject element, StylusDownEventHandler handler)
    {
        UIElement.RemoveHandler(element, StylusDownEvent, handler);
    }

    public static void AddPreviewStylusUpHandler(DependencyObject element, StylusEventHandler handler)
    {
        UIElement.AddHandler(element, PreviewStylusUpEvent, handler);
    }

    public static void RemovePreviewStylusUpHandler(DependencyObject element, StylusEventHandler handler)
    {
        UIElement.RemoveHandler(element, PreviewStylusUpEvent, handler);
    }

    public static void AddStylusUpHandler(DependencyObject element, StylusEventHandler handler)
    {
        UIElement.AddHandler(element, StylusUpEvent, handler);
    }

    public static void RemoveStylusUpHandler(DependencyObject element, StylusEventHandler handler)
    {
        UIElement.RemoveHandler(element, StylusUpEvent, handler);
    }

    public static void AddPreviewStylusMoveHandler(DependencyObject element, StylusEventHandler handler)
    {
        UIElement.AddHandler(element, PreviewStylusMoveEvent, handler);
    }

    public static void RemovePreviewStylusMoveHandler(DependencyObject element, StylusEventHandler handler)
    {
        UIElement.RemoveHandler(element, PreviewStylusMoveEvent, handler);
    }

    public static void AddStylusMoveHandler(DependencyObject element, StylusEventHandler handler)
    {
        UIElement.AddHandler(element, StylusMoveEvent, handler);
    }

    public static void RemoveStylusMoveHandler(DependencyObject element, StylusEventHandler handler)
    {
        UIElement.RemoveHandler(element, StylusMoveEvent, handler);
    }

    public static void AddPreviewStylusInAirMoveHandler(DependencyObject element, StylusEventHandler handler)
    {
        UIElement.AddHandler(element, PreviewStylusInAirMoveEvent, handler);
    }

    public static void RemovePreviewStylusInAirMoveHandler(DependencyObject element, StylusEventHandler handler)
    {
        UIElement.RemoveHandler(element, PreviewStylusInAirMoveEvent, handler);
    }

    public static void AddStylusInAirMoveHandler(DependencyObject element, StylusEventHandler handler)
    {
        UIElement.AddHandler(element, StylusInAirMoveEvent, handler);
    }

    public static void RemoveStylusInAirMoveHandler(DependencyObject element, StylusEventHandler handler)
    {
        UIElement.RemoveHandler(element, StylusInAirMoveEvent, handler);
    }

    public static void AddStylusEnterHandler(DependencyObject element, StylusEventHandler handler)
    {
        UIElement.AddHandler(element, StylusEnterEvent, handler);
    }

    public static void RemoveStylusEnterHandler(DependencyObject element, StylusEventHandler handler)
    {
        UIElement.RemoveHandler(element, StylusEnterEvent, handler);
    }

    public static void AddStylusLeaveHandler(DependencyObject element, StylusEventHandler handler)
    {
        UIElement.AddHandler(element, StylusLeaveEvent, handler);
    }

    public static void RemoveStylusLeaveHandler(DependencyObject element, StylusEventHandler handler)
    {
        UIElement.RemoveHandler(element, StylusLeaveEvent, handler);
    }

    public static void AddPreviewStylusInRangeHandler(DependencyObject element, StylusEventHandler handler)
    {
        UIElement.AddHandler(element, PreviewStylusInRangeEvent, handler);
    }

    public static void RemovePreviewStylusInRangeHandler(DependencyObject element, StylusEventHandler handler)
    {
        UIElement.RemoveHandler(element, PreviewStylusInRangeEvent, handler);
    }

    public static void AddStylusInRangeHandler(DependencyObject element, StylusEventHandler handler)
    {
        UIElement.AddHandler(element, StylusInRangeEvent, handler);
    }

    public static void RemoveStylusInRangeHandler(DependencyObject element, StylusEventHandler handler)
    {
        UIElement.RemoveHandler(element, StylusInRangeEvent, handler);
    }

    public static void AddPreviewStylusOutOfRangeHandler(DependencyObject element, StylusEventHandler handler)
    {
        UIElement.AddHandler(element, PreviewStylusOutOfRangeEvent, handler);
    }

    public static void RemovePreviewStylusOutOfRangeHandler(DependencyObject element, StylusEventHandler handler)
    {
        UIElement.RemoveHandler(element, PreviewStylusOutOfRangeEvent, handler);
    }

    public static void AddStylusOutOfRangeHandler(DependencyObject element, StylusEventHandler handler)
    {
        UIElement.AddHandler(element, StylusOutOfRangeEvent, handler);
    }

    public static void RemoveStylusOutOfRangeHandler(DependencyObject element, StylusEventHandler handler)
    {
        UIElement.RemoveHandler(element, StylusOutOfRangeEvent, handler);
    }

    public static void AddPreviewStylusSystemGestureHandler(DependencyObject element,
        StylusSystemGestureEventHandler handler)
    {
        UIElement.AddHandler(element, PreviewStylusSystemGestureEvent, handler);
    }

    public static void RemovePreviewStylusSystemGestureHandler(DependencyObject element,
        StylusSystemGestureEventHandler handler)
    {
        UIElement.RemoveHandler(element, PreviewStylusSystemGestureEvent, handler);
    }

    public static void AddStylusSystemGestureHandler(DependencyObject element, StylusSystemGestureEventHandler handler)
    {
        UIElement.AddHandler(element, StylusSystemGestureEvent, handler);
    }

    public static void RemoveStylusSystemGestureHandler(DependencyObject element,
        StylusSystemGestureEventHandler handler)
    {
        UIElement.RemoveHandler(element, StylusSystemGestureEvent, handler);
    }

    public static void AddGotStylusCaptureHandler(DependencyObject element, StylusEventHandler handler)
    {
        UIElement.AddHandler(element, GotStylusCaptureEvent, handler);
    }

    public static void RemoveGotStylusCaptureHandler(DependencyObject element, StylusEventHandler handler)
    {
        UIElement.RemoveHandler(element, GotStylusCaptureEvent, handler);
    }

    public static void AddLostStylusCaptureHandler(DependencyObject element, StylusEventHandler handler)
    {
        UIElement.AddHandler(element, LostStylusCaptureEvent, handler);
    }

    public static void RemoveLostStylusCaptureHandler(DependencyObject element, StylusEventHandler handler)
    {
        UIElement.RemoveHandler(element, LostStylusCaptureEvent, handler);
    }

    public static void AddStylusButtonDownHandler(DependencyObject element, StylusButtonEventHandler handler)
    {
        UIElement.AddHandler(element, StylusButtonDownEvent, handler);
    }

    public static void RemoveStylusButtonDownHandler(DependencyObject element, StylusButtonEventHandler handler)
    {
        UIElement.RemoveHandler(element, StylusButtonDownEvent, handler);
    }

    public static void AddStylusButtonUpHandler(DependencyObject element, StylusButtonEventHandler handler)
    {
        UIElement.AddHandler(element, StylusButtonUpEvent, handler);
    }

    public static void RemoveStylusButtonUpHandler(DependencyObject element, StylusButtonEventHandler handler)
    {
        UIElement.RemoveHandler(element, StylusButtonUpEvent, handler);
    }

    public static void AddPreviewStylusButtonDownHandler(DependencyObject element, StylusButtonEventHandler handler)
    {
        UIElement.AddHandler(element, PreviewStylusButtonDownEvent, handler);
    }

    public static void RemovePreviewStylusButtonDownHandler(DependencyObject element, StylusButtonEventHandler handler)
    {
        UIElement.RemoveHandler(element, PreviewStylusButtonDownEvent, handler);
    }

    public static void AddPreviewStylusButtonUpHandler(DependencyObject element, StylusButtonEventHandler handler)
    {
        UIElement.AddHandler(element, PreviewStylusButtonUpEvent, handler);
    }

    public static void RemovePreviewStylusButtonUpHandler(DependencyObject element, StylusButtonEventHandler handler)
    {
        UIElement.RemoveHandler(element, PreviewStylusButtonUpEvent, handler);
    }


    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetIsPressAndHoldEnabled(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        var boolValue = element.GetValue(IsPressAndHoldEnabledProperty);

        if (boolValue == null)
            return false; // If we don't find property then return false.
        return (bool)boolValue;
    }

    public static void SetIsPressAndHoldEnabled(DependencyObject element, bool enabled)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(IsPressAndHoldEnabledProperty, enabled);
    }


    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetIsFlicksEnabled(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        var boolValue = element.GetValue(IsFlicksEnabledProperty);

        if (boolValue == null)
            return false; // If we don't find property then return false.
        return (bool)boolValue;
    }

    public static void SetIsFlicksEnabled(DependencyObject element, bool enabled)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(IsFlicksEnabledProperty, enabled);
    }


    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetIsTapFeedbackEnabled(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        var boolValue = element.GetValue(IsTapFeedbackEnabledProperty);

        if (boolValue == null)
            return false; // If we don't find property then return false.
        return (bool)boolValue;
    }

    public static void SetIsTapFeedbackEnabled(DependencyObject element, bool enabled)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(IsTapFeedbackEnabledProperty, enabled);
    }


    public static bool GetIsTouchFeedbackEnabled(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        var boolValue = element.GetValue(IsTouchFeedbackEnabledProperty);

        if (boolValue == null)
            return false; // If we don't find property then return false.
        return (bool)boolValue;
    }

    public static void SetIsTouchFeedbackEnabled(DependencyObject element, bool enabled)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(IsTouchFeedbackEnabledProperty, enabled);
    }

    public static bool Capture(IInputElement element)
    {
        return Capture(element, CaptureMode.Element);
    }

    public static bool Capture(IInputElement element, CaptureMode captureMode)
    {
        // The stylus code watches mouse capture changes and it will trigger us to
        // sync up all the stylusdevice capture settings to be the same as the mouse.
        // So we just call Mouse.Capture() here to trigger this all to happen.
        return Mouse.Capture(element, captureMode);
    }


    public static void Synchronize()
    {
        CurrentStylusDevice?.Synchronize();
    }
}