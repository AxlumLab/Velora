// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: Grid pattern provider wrapper for WCP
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
internal class GridProviderWrapper : MarshalByRefObject, IGridProvider
{
    private readonly IGridProvider _iface;


    private readonly AutomationPeer _peer;


    private GridProviderWrapper(AutomationPeer peer, IGridProvider iface)
    {
        _peer = peer;
        _iface = iface;
    }


    public IRawElementProviderSimple GetItem(int row, int column)
    {
        return (IRawElementProviderSimple)ElementUtil.Invoke(_peer, GetItem, new[] { row, column });
    }

    public int RowCount => (int)ElementUtil.Invoke(_peer, GetRowCount, null);

    public int ColumnCount => (int)ElementUtil.Invoke(_peer, GetColumnCount, null);


    internal static object Wrap(AutomationPeer peer, object iface)
    {
        return new GridProviderWrapper(peer, (IGridProvider)iface);
    }


    private object GetItem(object arg)
    {
        var coords = (int[])arg;
        return _iface.GetItem(coords[0], coords[1]);
    }

    private object GetRowCount(object unused)
    {
        return _iface.RowCount;
    }

    private object GetColumnCount(object unused)
    {
        return _iface.ColumnCount;
    }
}