// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: Selection pattern provider wrapper for WCP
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
internal class SelectionProviderWrapper : MarshalByRefObject, ISelectionProvider
{
    private readonly ISelectionProvider _iface;


    private readonly AutomationPeer _peer;


    private SelectionProviderWrapper(AutomationPeer peer, ISelectionProvider iface)
    {
        _peer = peer;
        _iface = iface;
    }


    public IRawElementProviderSimple[] GetSelection()
    {
        return (IRawElementProviderSimple[])ElementUtil.Invoke(_peer, GetSelection, null);
    }

    public bool CanSelectMultiple => (bool)ElementUtil.Invoke(_peer, GetCanSelectMultiple, null);

    public bool IsSelectionRequired => (bool)ElementUtil.Invoke(_peer, GetIsSelectionRequired, null);


    internal static object Wrap(AutomationPeer peer, object iface)
    {
        return new SelectionProviderWrapper(peer, (ISelectionProvider)iface);
    }


    private object GetSelection(object unused)
    {
        return _iface.GetSelection();
    }

    private object GetCanSelectMultiple(object unused)
    {
        return _iface.CanSelectMultiple;
    }

    private object GetIsSelectionRequired(object unused)
    {
        return _iface.IsSelectionRequired;
    }
}