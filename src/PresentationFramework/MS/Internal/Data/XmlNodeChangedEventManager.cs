// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Manager for the XmlNodeChanged event in the "weak event listener"
//              pattern.  See WeakEventTable.cs for an overview.
//

using System.Windows;
using System.Xml;

// WeakEventManager

namespace MS.Internal.Data;

internal class XmlNodeChangedEventManager : WeakEventManager
{
    //
    //  Constructors
    //

    private XmlNodeChangedEventManager()
    {
    }


    //
    //  Private Properties
    //

    // get the event manager for the current thread
    private static XmlNodeChangedEventManager CurrentManager
    {
        get
        {
            var managerType = typeof(XmlNodeChangedEventManager);
            var manager = (XmlNodeChangedEventManager)GetCurrentManager(managerType);

            // at first use, create and register a new manager
            if (manager == null)
            {
                manager = new XmlNodeChangedEventManager();
                SetCurrentManager(managerType, manager);
            }

            return manager;
        }
    }


    //
    //  Public Methods
    //

    public static void AddListener(XmlDocument source, IWeakEventListener listener)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(listener);

        CurrentManager.ProtectedAddListener(source, listener);
    }

    public static void RemoveListener(XmlDocument source, IWeakEventListener listener)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(listener);

        CurrentManager.ProtectedRemoveListener(source, listener);
    }

    public static void AddHandler(XmlDocument source, EventHandler<XmlNodeChangedEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        CurrentManager.ProtectedAddHandler(source, handler);
    }

    public static void RemoveHandler(XmlDocument source, EventHandler<XmlNodeChangedEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        CurrentManager.ProtectedRemoveHandler(source, handler);
    }


    protected override ListenerList NewListenerList()
    {
        return new ListenerList<XmlNodeChangedEventArgs>();
    }

    //
    //  Protected Methods
    //

    protected override void StartListening(object source)
    {
        XmlNodeChangedEventHandler handler = OnXmlNodeChanged;
        var doc = (XmlDocument)source;
        doc.NodeInserted += handler;
        doc.NodeRemoved += handler;
        doc.NodeChanged += handler;
    }

    protected override void StopListening(object source)
    {
        XmlNodeChangedEventHandler handler = OnXmlNodeChanged;
        var doc = (XmlDocument)source;
        doc.NodeInserted -= handler;
        doc.NodeRemoved -= handler;
        doc.NodeChanged -= handler;
    }


    //
    //  Private Methods
    //

    // event handler for XmlNodeChanged event
    private void OnXmlNodeChanged(object sender, XmlNodeChangedEventArgs args)
    {
        DeliverEvent(sender, args);
    }
}