// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Manager for the CollectionChanged event in the "weak event listener"
//              pattern.  See WeakEventTable.cs for an overview.

using System.Windows;

// WeakEventManager

namespace System.Collections.Specialized;

public class CollectionChangedEventManager : WeakEventManager
{
    //
    //  Constructors
    //

    private CollectionChangedEventManager()
    {
    }


    //
    //  Private Properties
    //

    // get the event manager for the current thread
    private static CollectionChangedEventManager CurrentManager
    {
        get
        {
            var managerType = typeof(CollectionChangedEventManager);
            var manager = (CollectionChangedEventManager)GetCurrentManager(managerType);

            // at first use, create and register a new manager
            if (manager == null)
            {
                manager = new CollectionChangedEventManager();
                SetCurrentManager(managerType, manager);
            }

            return manager;
        }
    }


    //
    //  Public Methods
    //

    public static void AddListener(INotifyCollectionChanged source, IWeakEventListener listener)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(listener);

        CurrentManager.ProtectedAddListener(source, listener);
    }

    public static void RemoveListener(INotifyCollectionChanged source, IWeakEventListener listener)
    {
        /* for app-compat, allow RemoveListener(null, x) - it's a no-op
        if (source == null)
            throw new ArgumentNullException("source");
        */
        ArgumentNullException.ThrowIfNull(listener);

        CurrentManager.ProtectedRemoveListener(source, listener);
    }

    public static void AddHandler(INotifyCollectionChanged source,
        EventHandler<NotifyCollectionChangedEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        CurrentManager.ProtectedAddHandler(source, handler);
    }

    public static void RemoveHandler(INotifyCollectionChanged source,
        EventHandler<NotifyCollectionChangedEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        CurrentManager.ProtectedRemoveHandler(source, handler);
    }


    //
    //  Protected Methods
    //

    protected override ListenerList NewListenerList()
    {
        return new ListenerList<NotifyCollectionChangedEventArgs>();
    }

    protected override void StartListening(object source)
    {
        var typedSource = (INotifyCollectionChanged)source;
        typedSource.CollectionChanged += OnCollectionChanged;
    }

    protected override void StopListening(object source)
    {
        var typedSource = (INotifyCollectionChanged)source;
        typedSource.CollectionChanged -= OnCollectionChanged;
    }


    //
    //  Private Methods
    //

    // event handler for CollectionChanged event
    private void OnCollectionChanged(object sender, NotifyCollectionChangedEventArgs args)
    {
        DeliverEvent(sender, args);
    }
}