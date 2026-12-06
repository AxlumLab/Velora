// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows;

internal static class EventRouteFactory
{
    private static EventRoute[] _eventRouteStack;
    private static int _stackTop;
    private static readonly object _synchronized = new();

    internal static EventRoute FetchObject(RoutedEvent routedEvent)
    {
        var eventRoute = Pop();

        if (eventRoute == null)
            eventRoute = new EventRoute(routedEvent);
        else
            eventRoute.RoutedEvent = routedEvent;

        return eventRoute;
    }

    internal static void RecycleObject(EventRoute eventRoute)
    {
        // Cleanup all refernces held
        eventRoute.Clear();

        // Push instance on to the stack
        Push(eventRoute);
    }


    private static void Push(EventRoute eventRoute)
    {
        lock (_synchronized)
        {
            // In a normal scenario it is extremely rare to 
            // require more than 2 EventRoutes at the same time
            if (_eventRouteStack == null)
            {
                _eventRouteStack = new EventRoute[2];
                _stackTop = 0;
            }

            if (_stackTop < 2) _eventRouteStack[_stackTop++] = eventRoute;
        }
    }

    private static EventRoute Pop()
    {
        lock (_synchronized)
        {
            if (_stackTop > 0)
            {
                var eventRoute = _eventRouteStack[--_stackTop];
                _eventRouteStack[_stackTop] = null;
                return eventRoute;
            }
        }

        return null;
    }
}