// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: Item Container pattern provider wrapper for WPF
//
//

using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;

namespace MS.Internal.Automation;

// Automation/WPF Wrapper class: Implements that UIAutomation I...Provider
// interface, and calls through to a WPF AutomationPeer which implements the corresponding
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
internal class ItemContainerProviderWrapper : MarshalByRefObject, IItemContainerProvider
{
    private readonly IItemContainerProvider _iface;


    private readonly AutomationPeer _peer;


    private ItemContainerProviderWrapper(AutomationPeer peer, IItemContainerProvider iface)
    {
        _peer = peer;
        _iface = iface;
    }


    public IRawElementProviderSimple FindItemByProperty(IRawElementProviderSimple startAfter, int propertyId,
        object value)
    {
        object[] args = [startAfter, propertyId, value];
        return (IRawElementProviderSimple)ElementUtil.Invoke(_peer, FindItemByProperty, args);
    }


    internal static object Wrap(AutomationPeer peer, object iface)
    {
        return new ItemContainerProviderWrapper(peer, (IItemContainerProvider)iface);
    }


    private object FindItemByProperty(object arg)
    {
        var args = (object[])arg;
        var startAfter = (IRawElementProviderSimple)args[0];
        var propertyId = (int)args[1];
        var value = args[2];

        return _iface.FindItemByProperty(startAfter, propertyId, value);
    }
}