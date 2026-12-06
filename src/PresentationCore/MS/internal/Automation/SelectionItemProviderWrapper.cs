// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: Selection Item pattern provider wrapper for WCP
//
//

using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;

namespace MS.Internal.Automation;

// Automation/WCP Wrapper class: Implements that UIAutomation I...Provider
// interface, and calls through to a WCP AutomationPeer which implements the corresponding
// I...Provider inteface. Marshalls the call from the RPC thread onto the
// target AutomationPeer's context.
//
// Class has two major parts to it:
// * Implementation of the I...Provider, which uses Dispatcher.Invoke
//   to call a private method (lives in second half of the class) via a delegate,
//   if necessary, packages any params into an object param. Return type of Invoke
//   must be cast from object to appropriate type.
// * private methods - one for each interface entry point - which get called back
//   on the right context. These call through to the peer that's actually
//   implenting the I...Provider version of the interface. 

internal class SelectionItemProviderWrapper : MarshalByRefObject, ISelectionItemProvider
{
    private readonly ISelectionItemProvider _iface;


    private readonly AutomationPeer _peer;


    private SelectionItemProviderWrapper(AutomationPeer peer, ISelectionItemProvider iface)
    {
        _peer = peer;
        _iface = iface;
    }


    public void Select()
    {
        ElementUtil.Invoke(_peer, Select, null);
    }

    public void AddToSelection()
    {
        ElementUtil.Invoke(_peer, AddToSelection, null);
    }

    public void RemoveFromSelection()
    {
        ElementUtil.Invoke(_peer, RemoveFromSelection, null);
    }

    public bool IsSelected => (bool)ElementUtil.Invoke(_peer, GetIsSelected, null);

    public IRawElementProviderSimple SelectionContainer =>
        (IRawElementProviderSimple)ElementUtil.Invoke(_peer, GetSelectionContainer, null);


    internal static object Wrap(AutomationPeer peer, object iface)
    {
        return new SelectionItemProviderWrapper(peer, (ISelectionItemProvider)iface);
    }


    private object Select(object unused)
    {
        _iface.Select();
        return null;
    }

    private object AddToSelection(object unused)
    {
        _iface.AddToSelection();
        return null;
    }

    private object RemoveFromSelection(object unused)
    {
        _iface.RemoveFromSelection();
        return null;
    }

    private object GetIsSelected(object unused)
    {
        return _iface.IsSelected;
    }

    private object GetSelectionContainer(object unused)
    {
        return _iface.SelectionContainer;
    }
}