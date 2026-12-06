// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Media;

internal sealed class UniqueEventHelper<TEventArgs> : UniqueEventHelperBase<EventHandler<TEventArgs>>
    where TEventArgs : EventArgs
{
    internal UniqueEventHelper<TEventArgs> Clone()
    {
        var ueh = new UniqueEventHelper<TEventArgs>();
        if (_delegates != null) ueh._delegates = new Dictionary<EventHandler<TEventArgs>, int>(_delegates);

        return ueh;
    }

    internal void InvokeEvents(object sender, TEventArgs args)
    {
        Debug.Assert(sender != null, "Sender is null");
        foreach (var handler in CopyHandlers())
        {
            Debug.Assert(handler != null, "Event handler is null");
            handler(sender, args);
        }
    }
}

internal sealed class UniqueEventHelper : UniqueEventHelperBase<EventHandler>
{
    internal UniqueEventHelper Clone()
    {
        var ueh = new UniqueEventHelper();
        if (_delegates != null) ueh._delegates = new Dictionary<EventHandler, int>(_delegates);

        return ueh;
    }

    internal void InvokeEvents(object sender, EventArgs args)
    {
        Debug.Assert(sender != null, "Sender is null");
        foreach (var handler in CopyHandlers())
        {
            Debug.Assert(handler != null, "Event handler is null");
            handler(sender, args);
        }
    }
}

internal abstract class UniqueEventHelperBase<TEventHandler> where TEventHandler : Delegate
{
    protected Dictionary<TEventHandler, int> _delegates;

    internal void AddEvent(TEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        if (_delegates is Dictionary<TEventHandler, int> delegates)
        {
            delegates.TryGetValue(handler, out var refCount);
            delegates[handler] = refCount + 1;
        }
        else
        {
            _delegates = new Dictionary<TEventHandler, int> { { handler, 1 } };
        }
    }

    internal void RemoveEvent(TEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        if (_delegates is Dictionary<TEventHandler, int> delegates &&
            delegates.TryGetValue(handler, out var refCount))
        {
            if (refCount == 1)
                delegates.Remove(handler);
            else
                delegates[handler] = refCount - 1;
        }
    }

    protected TEventHandler[] CopyHandlers()
    {
        if (_delegates is { Count: > 0 } delegates)
        {
            var handlers = new TEventHandler[delegates.Count];
            delegates.Keys.CopyTo(handlers, 0);
            return handlers;
        }

        return [];
    }
}