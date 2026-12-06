// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Manager for the CurrentChanging event in the "weak event listener"
//              pattern.  See WeakEventTable.cs for an overview.

using System.Windows;

namespace System.ComponentModel;

public class CurrentChangingEventManager : WeakEventManager
{
    //
    //  Constructors
    //

    private CurrentChangingEventManager()
    {
    }


    //
    //  Private Properties
    //

    // get the event manager for the current thread
    private static CurrentChangingEventManager CurrentManager
    {
        get
        {
            var managerType = typeof(CurrentChangingEventManager);
            var manager = (CurrentChangingEventManager)GetCurrentManager(managerType);

            // at first use, create and register a new manager
            if (manager == null)
            {
                manager = new CurrentChangingEventManager();
                SetCurrentManager(managerType, manager);
            }

            return manager;
        }
    }


    //
    //  Public Methods
    //

    public static void AddListener(ICollectionView source, IWeakEventListener listener)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(listener);

        CurrentManager.ProtectedAddListener(source, listener);
    }

    public static void RemoveListener(ICollectionView source, IWeakEventListener listener)
    {
        /* for app-compat, allow RemoveListener(null, x) - it's a no-op
        if (source == null)
            throw new ArgumentNullException("source");
        */
        ArgumentNullException.ThrowIfNull(listener);

        CurrentManager.ProtectedRemoveListener(source, listener);
    }

    public static void AddHandler(ICollectionView source, EventHandler<CurrentChangingEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        CurrentManager.ProtectedAddHandler(source, handler);
    }

    public static void RemoveHandler(ICollectionView source, EventHandler<CurrentChangingEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        CurrentManager.ProtectedRemoveHandler(source, handler);
    }


    //
    //  Protected Methods
    //

    protected override ListenerList NewListenerList()
    {
        return new ListenerList<CurrentChangingEventArgs>();
    }

    protected override void StartListening(object source)
    {
        var typedSource = (ICollectionView)source;
        typedSource.CurrentChanging += OnCurrentChanging;
    }

    protected override void StopListening(object source)
    {
        var typedSource = (ICollectionView)source;
        typedSource.CurrentChanging -= OnCurrentChanging;
    }


    //
    //  Private Methods
    //

    // event handler for CurrentChanging event
    private void OnCurrentChanging(object sender, CurrentChangingEventArgs args)
    {
        DeliverEvent(sender, args);
    }
}