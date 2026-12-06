// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows;

namespace MS.Internal;

internal class InheritanceContextChangedEventManager : WeakEventManager
{
    //
    //  Constructors
    //

    private InheritanceContextChangedEventManager()
    {
    }


    //
    //  Private Properties
    //

    // get the event manager for the current thread
    private static InheritanceContextChangedEventManager CurrentManager
    {
        get
        {
            var managerType = typeof(InheritanceContextChangedEventManager);
            var manager = (InheritanceContextChangedEventManager)GetCurrentManager(managerType);

            // at first use, create and register a new manager
            if (manager == null)
            {
                manager = new InheritanceContextChangedEventManager();
                SetCurrentManager(managerType, manager);
            }

            return manager;
        }
    }


    //
    //  Public Methods
    //

    public static void AddListener(DependencyObject source, IWeakEventListener listener)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(listener);

        // Freezable.Freeze() relies on the assumption that a frozen Freezable
        // has no listeners.  This is because Freeze() fails if the Freezable
        // has any Expressions on it, and only Expressions ever listen
        // to the InheritanceContextChanged event.
        Debug.Assert(listener is Expression);

        CurrentManager.ProtectedAddListener(source, listener);
    }

    public static void RemoveListener(DependencyObject source, IWeakEventListener listener)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(listener);

        CurrentManager.ProtectedRemoveListener(source, listener);
    }

    public static void AddHandler(DependencyObject source, EventHandler<EventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        CurrentManager.ProtectedAddHandler(source, handler);
    }

    public static void RemoveHandler(DependencyObject source, EventHandler<EventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        CurrentManager.ProtectedRemoveHandler(source, handler);
    }


    protected override ListenerList NewListenerList()
    {
        return new ListenerList<EventArgs>();
    }

    //
    //  Protected Methods
    //

    protected override void StartListening(object source)
    {
        var typedSource = (DependencyObject)source;
        typedSource.InheritanceContextChanged += OnInheritanceContextChanged;
    }

    protected override void StopListening(object source)
    {
        var typedSource = (DependencyObject)source;
        typedSource.InheritanceContextChanged -= OnInheritanceContextChanged;
    }


    //
    //  Private Methods
    //

    // event handler for InheritanceContextChanged event
    private void OnInheritanceContextChanged(object sender, EventArgs args)
    {
        DeliverEvent(sender, args);
    }
}