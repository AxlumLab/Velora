// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Manager for the DataChanged event in the "weak event listener"
//              pattern.  See WeakEventTable.cs for an overview.
//

namespace System.Windows.Data;

public class DataChangedEventManager : WeakEventManager
{
    //
    //  Constructors
    //

    private DataChangedEventManager()
    {
    }


    //
    //  Private Properties
    //

    // get the event manager for the current thread
    private static DataChangedEventManager CurrentManager
    {
        get
        {
            var managerType = typeof(DataChangedEventManager);
            var manager = (DataChangedEventManager)GetCurrentManager(managerType);

            // at first use, create and register a new manager
            if (manager == null)
            {
                manager = new DataChangedEventManager();
                SetCurrentManager(managerType, manager);
            }

            return manager;
        }
    }


    //
    //  Public Methods
    //

    public static void AddListener(DataSourceProvider source, IWeakEventListener listener)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(listener);

        CurrentManager.ProtectedAddListener(source, listener);
    }

    public static void RemoveListener(DataSourceProvider source, IWeakEventListener listener)
    {
        /* for app-compat, allow RemoveListener(null, x) - it's a no-op
        if (source == null)
            throw new ArgumentNullException("source");
        */
        ArgumentNullException.ThrowIfNull(listener);

        CurrentManager.ProtectedRemoveListener(source, listener);
    }

    public static void AddHandler(DataSourceProvider source, EventHandler<EventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        CurrentManager.ProtectedAddHandler(source, handler);
    }

    public static void RemoveHandler(DataSourceProvider source, EventHandler<EventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        CurrentManager.ProtectedRemoveHandler(source, handler);
    }


    //
    //  Protected Methods
    //

    protected override ListenerList NewListenerList()
    {
        return new ListenerList<EventArgs>();
    }

    protected override void StartListening(object source)
    {
        var typedSource = (DataSourceProvider)source;
        typedSource.DataChanged += OnDataChanged;
    }

    protected override void StopListening(object source)
    {
        var typedSource = (DataSourceProvider)source;
        typedSource.DataChanged -= OnDataChanged;
    }


    //
    //  Private Methods
    //

    // event handler for DataChanged event
    private void OnDataChanged(object sender, EventArgs args)
    {
        DeliverEvent(sender, args);
    }
}