// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Manager for the ErrorsChanged event in the "weak event listener"
//              pattern.  See WeakEventTable.cs for an overview.

using System.Windows;

namespace System.ComponentModel;

public class ErrorsChangedEventManager : WeakEventManager
{
    //
    //  Constructors
    //

    private ErrorsChangedEventManager()
    {
    }


    //
    //  Private Properties
    //

    // get the event manager for the current thread
    private static ErrorsChangedEventManager CurrentManager
    {
        get
        {
            var managerType = typeof(ErrorsChangedEventManager);
            var manager = (ErrorsChangedEventManager)GetCurrentManager(managerType);

            // at first use, create and register a new manager
            if (manager == null)
            {
                manager = new ErrorsChangedEventManager();
                SetCurrentManager(managerType, manager);
            }

            return manager;
        }
    }


    //
    //  Public Methods
    //

    public static void AddHandler(INotifyDataErrorInfo source, EventHandler<DataErrorsChangedEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(handler);

        CurrentManager.ProtectedAddHandler(source, handler);
    }

    public static void RemoveHandler(INotifyDataErrorInfo source, EventHandler<DataErrorsChangedEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(handler);

        CurrentManager.ProtectedRemoveHandler(source, handler);
    }


    //
    //  Protected Methods
    //

    protected override ListenerList NewListenerList()
    {
        return new ListenerList<DataErrorsChangedEventArgs>();
    }

    protected override void StartListening(object source)
    {
        var typedSource = (INotifyDataErrorInfo)source;
        typedSource.ErrorsChanged += OnErrorsChanged;
    }

    protected override void StopListening(object source)
    {
        var typedSource = (INotifyDataErrorInfo)source;
        typedSource.ErrorsChanged -= OnErrorsChanged;
    }


    //
    //  Private Methods
    //

    // event handler for ErrorsChanged event
    private void OnErrorsChanged(object sender, DataErrorsChangedEventArgs args)
    {
        DeliverEvent(sender, args);
    }
}