// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;

namespace System.Windows;

public static class EventManager
{
    public static RoutedEvent RegisterRoutedEvent(
        string name,
        RoutingStrategy routingStrategy,
        Type handlerType,
        Type ownerType)
    {
        ArgumentNullException.ThrowIfNull(name);

        if (routingStrategy is not RoutingStrategy.Tunnel and
            not RoutingStrategy.Bubble and
            not RoutingStrategy.Direct)
            throw new InvalidEnumArgumentException("routingStrategy", (int)routingStrategy, typeof(RoutingStrategy));

        ArgumentNullException.ThrowIfNull(handlerType);

        ArgumentNullException.ThrowIfNull(ownerType);

        if (GlobalEventManager.GetRoutedEventFromName(name, ownerType, false) != null)
            throw new ArgumentException(SR.Format(SR.DuplicateEventName, name, ownerType));

        return GlobalEventManager.RegisterRoutedEvent(name, routingStrategy, handlerType, ownerType);
    }

    public static void RegisterClassHandler(
        Type classType,
        RoutedEvent routedEvent,
        Delegate handler)
    {
        // HandledEventToo defaults to false
        // Call forwarded
        RegisterClassHandler(classType, routedEvent, handler, false);
    }

    public static void RegisterClassHandler(
        Type classType,
        RoutedEvent routedEvent,
        Delegate handler,
        bool handledEventsToo)
    {
        ArgumentNullException.ThrowIfNull(classType);

        ArgumentNullException.ThrowIfNull(routedEvent);

        ArgumentNullException.ThrowIfNull(handler);

        if (!typeof(UIElement).IsAssignableFrom(classType) &&
            !typeof(ContentElement).IsAssignableFrom(classType) &&
            !typeof(UIElement3D).IsAssignableFrom(classType))
            throw new ArgumentException(SR.ClassTypeIllegal);

        if (!routedEvent.IsLegalHandler(handler)) throw new ArgumentException(SR.HandlerTypeIllegal);

        GlobalEventManager.RegisterClassHandler(classType, routedEvent, handler, handledEventsToo);
    }

    public static RoutedEvent[] GetRoutedEvents()
    {
        return GlobalEventManager.GetRoutedEvents();
    }

    public static RoutedEvent[] GetRoutedEventsForOwner(Type ownerType)
    {
        ArgumentNullException.ThrowIfNull(ownerType);

        return GlobalEventManager.GetRoutedEventsForOwner(ownerType);
    }

    internal static RoutedEvent GetRoutedEventFromName(string name, Type ownerType)
    {
        ArgumentNullException.ThrowIfNull(name);

        ArgumentNullException.ThrowIfNull(ownerType);

        return GlobalEventManager.GetRoutedEventFromName(name, ownerType, true);
    }
}