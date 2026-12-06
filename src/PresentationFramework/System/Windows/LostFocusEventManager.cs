// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: Manager for the LostFocus event in the "weak event listener"
//              pattern.  See WeakEventTable.cs for an overview.
//

using MS.Internal;

// Helper

namespace System.Windows;

public class LostFocusEventManager : WeakEventManager
{
    //
    //  Constructors
    //

    private LostFocusEventManager()
    {
    }


    //
    //  Private Properties
    //

    // get the event manager for the current thread
    private static LostFocusEventManager CurrentManager
    {
        get
        {
            var managerType = typeof(LostFocusEventManager);
            var manager = (LostFocusEventManager)GetCurrentManager(managerType);

            // at first use, create and register a new manager
            if (manager == null)
            {
                manager = new LostFocusEventManager();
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

        CurrentManager.ProtectedAddListener(source, listener);
    }

    public static void RemoveListener(DependencyObject source, IWeakEventListener listener)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(listener);

        CurrentManager.ProtectedRemoveListener(source, listener);
    }

    public static void AddHandler(DependencyObject source, EventHandler<RoutedEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        CurrentManager.ProtectedAddHandler(source, handler);
    }

    public static void RemoveHandler(DependencyObject source, EventHandler<RoutedEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        CurrentManager.ProtectedRemoveHandler(source, handler);
    }


    //
    //  Protected Methods
    //

    protected override ListenerList NewListenerList()
    {
        return new ListenerList<RoutedEventArgs>();
    }

    protected override void StartListening(object source)
    {
        var typedSource = (DependencyObject)source;
        Helper.DowncastToFEorFCE(typedSource, out var fe, out var fce, true);

        if (fe != null)
            fe.LostFocus += OnLostFocus;
        else
            fce?.LostFocus += OnLostFocus;
    }

    protected override void StopListening(object source)
    {
        var typedSource = (DependencyObject)source;
        Helper.DowncastToFEorFCE(typedSource, out var fe, out var fce, true);

        if (fe != null)
            fe.LostFocus -= OnLostFocus;
        else
            fce?.LostFocus -= OnLostFocus;
    }


    //
    //  Private Methods
    //

    // event handler for LostFocus event
    private void OnLostFocus(object sender, RoutedEventArgs args)
    {
        DeliverEvent(sender, args);
    }
}