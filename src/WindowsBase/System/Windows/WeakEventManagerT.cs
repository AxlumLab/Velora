// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: Generic weak event manager.
//

using System.Reflection;

namespace System.Windows;

public class WeakEventManager<TEventSource, TEventArgs> : WeakEventManager
    where TEventArgs : EventArgs
{
    private readonly EventInfo _eventInfo;
    private readonly string _eventName;


    private readonly Delegate _handler;

    //
    //  Constructors
    //

    private WeakEventManager(string eventName)
    {
        _eventName = eventName;
        _eventInfo = typeof(TEventSource).GetEvent(_eventName);

        if (_eventInfo == null)
            throw new ArgumentException(SR.Format(SR.EventNotFound, typeof(TEventSource).FullName, eventName));

        _handler = Delegate.CreateDelegate(_eventInfo.EventHandlerType, this, DeliverEventMethodInfo);
    }


    //
    //  Public Methods
    //

    public static void AddHandler(TEventSource source, string eventName, EventHandler<TEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        CurrentManager(eventName).ProtectedAddHandler(source, handler);
    }

    public static void RemoveHandler(TEventSource source, string eventName, EventHandler<TEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        CurrentManager(eventName).ProtectedRemoveHandler(source, handler);
    }


    //
    //  Protected Methods
    //

    protected override ListenerList NewListenerList()
    {
        return new ListenerList<TEventArgs>();
    }

    protected override void StartListening(object source)
    {
        _eventInfo.AddEventHandler(source, _handler);
    }

    protected override void StopListening(object source)
    {
        _eventInfo.RemoveEventHandler(source, _handler);
    }


    //
    //  Private Properties
    //

    // get the event manager for the current thread
    private static WeakEventManager<TEventSource, TEventArgs> CurrentManager(string eventName)
    {
        var managerType = typeof(WeakEventManager<TEventSource, TEventArgs>);
        var manager = (WeakEventManager<TEventSource, TEventArgs>)GetCurrentManager(typeof(TEventSource), eventName);

        // at first use, create and register a new manager
        if (manager == null)
        {
            manager = new WeakEventManager<TEventSource, TEventArgs>(eventName);
            SetCurrentManager(typeof(TEventSource), eventName, manager);
        }

        return manager;
    }
}