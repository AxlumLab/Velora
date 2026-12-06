// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using MS.Utility;

namespace System.Windows;

internal class EventHandlersStore
{
    // Map of EventPrivateKey/RoutedEvent to Delegate/FrugalObjectList<RoutedEventHandlerInfo> (respectively)
    private FrugalMap _entries;

    public EventHandlersStore()
    {
        _entries = new FrugalMap();
    }

    public EventHandlersStore(EventHandlersStore source)
    {
        _entries = source._entries;
    }

    // Returns Handlers for the given key
    internal FrugalObjectList<RoutedEventHandlerInfo> this[RoutedEvent key]
    {
        get
        {
            Debug.Assert(key != null, "Search key cannot be null");

            var list = _entries[key.GlobalIndex];
            if (list == DependencyProperty.UnsetValue) return null;

            return (FrugalObjectList<RoutedEventHandlerInfo>)list;
        }
    }

    internal Delegate this[EventPrivateKey key]
    {
        get
        {
            Debug.Assert(key != null, "Search key cannot be null");

            var existingDelegate = _entries[key.GlobalIndex];
            if (existingDelegate == DependencyProperty.UnsetValue) return null;

            return (Delegate)existingDelegate;
        }
    }

    internal int Count => _entries.Count;


    public void Add(EventPrivateKey key, Delegate handler)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(handler);

        // Get the entry corresponding to the given key
        var existingDelegate = this[key];

        if (existingDelegate == null)
            _entries[key.GlobalIndex] = handler;
        else
            _entries[key.GlobalIndex] = Delegate.Combine(existingDelegate, handler);
    }


    public void Remove(EventPrivateKey key, Delegate handler)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(handler);

        // Get the entry corresponding to the given key
        var existingDelegate = this[key];
        if (existingDelegate != null)
        {
            existingDelegate = Delegate.Remove(existingDelegate, handler);
            if (existingDelegate == null)
                // last handler for this event was removed -- reclaim space in
                // underlying FrugalMap by setting value to DependencyProperty.UnsetValue
                _entries[key.GlobalIndex] = DependencyProperty.UnsetValue;
            else
                _entries[key.GlobalIndex] = existingDelegate;
        }
    }

    public Delegate Get(EventPrivateKey key)
    {
        ArgumentNullException.ThrowIfNull(key);

        // Return the handlers corresponding to the given key
        return this[key];
    }


    public void AddRoutedEventHandler(
        RoutedEvent routedEvent,
        Delegate handler,
        bool handledEventsToo)
    {
        ArgumentNullException.ThrowIfNull(routedEvent);
        ArgumentNullException.ThrowIfNull(handler);
        if (!routedEvent.IsLegalHandler(handler)) throw new ArgumentException(SR.HandlerTypeIllegal);

        // Create a new RoutedEventHandler
        RoutedEventHandlerInfo routedEventHandlerInfo =
            new(handler, handledEventsToo);

        // Get the entry corresponding to the given RoutedEvent
        var handlers = this[routedEvent];
        if (handlers == null)
            _entries[routedEvent.GlobalIndex] = handlers = new FrugalObjectList<RoutedEventHandlerInfo>(1);

        // Add the RoutedEventHandlerInfo to the list
        handlers.Add(routedEventHandlerInfo);
    }

    public void RemoveRoutedEventHandler(RoutedEvent routedEvent, Delegate handler)
    {
        ArgumentNullException.ThrowIfNull(routedEvent);
        ArgumentNullException.ThrowIfNull(handler);
        if (!routedEvent.IsLegalHandler(handler)) throw new ArgumentException(SR.HandlerTypeIllegal);

        // Get the entry corresponding to the given RoutedEvent
        var handlers = this[routedEvent];
        if (handlers != null && handlers.Count > 0)
        {
            if (handlers.Count == 1 && handlers[0].Handler == handler)
                // this is the only handler for this event and it's being removed
                // reclaim space in underlying FrugalMap by setting value to
                // DependencyProperty.UnsetValue
                _entries[routedEvent.GlobalIndex] = DependencyProperty.UnsetValue;
            else
                // When a matching instance is found remove it
                for (var i = 0; i < handlers.Count; i++)
                    if (handlers[i].Handler == handler)
                    {
                        handlers.RemoveAt(i);
                        break;
                    }
        }
    }


    public bool Contains(RoutedEvent routedEvent)
    {
        ArgumentNullException.ThrowIfNull(routedEvent);

        var handlers = this[routedEvent];

        return handlers != null && handlers.Count != 0;
    }

    public RoutedEventHandlerInfo[] GetRoutedEventHandlers(RoutedEvent routedEvent)
    {
        ArgumentNullException.ThrowIfNull(routedEvent);

        var handlers = this[routedEvent];
        if (handlers != null) return handlers.ToArray();

        return null;
    }
}