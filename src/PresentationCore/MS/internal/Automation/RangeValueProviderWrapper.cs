// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: Range Value pattern provider wrapper for WCP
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
internal class RangeValueProviderWrapper : MarshalByRefObject, IRangeValueProvider
{
    private readonly IRangeValueProvider _iface;


    private readonly AutomationPeer _peer;


    private RangeValueProviderWrapper(AutomationPeer peer, IRangeValueProvider iface)
    {
        _peer = peer;
        _iface = iface;
    }


    public void SetValue(double val)
    {
        ElementUtil.Invoke(_peer, SetValueInternal, val);
    }

    public double Value => (double)ElementUtil.Invoke(_peer, GetValue, null);

    public bool IsReadOnly => (bool)ElementUtil.Invoke(_peer, GetIsReadOnly, null);

    public double Maximum => (double)ElementUtil.Invoke(_peer, GetMaximum, null);

    public double Minimum => (double)ElementUtil.Invoke(_peer, GetMinimum, null);

    public double LargeChange => (double)ElementUtil.Invoke(_peer, GetLargeChange, null);

    public double SmallChange => (double)ElementUtil.Invoke(_peer, GetSmallChange, null);


    internal static object Wrap(AutomationPeer peer, object iface)
    {
        return new RangeValueProviderWrapper(peer, (IRangeValueProvider)iface);
    }


    private object SetValueInternal(object arg)
    {
        _iface.SetValue((double)arg);
        return null;
    }

    private object GetValue(object unused)
    {
        return _iface.Value;
    }

    private object GetIsReadOnly(object unused)
    {
        return _iface.IsReadOnly;
    }

    private object GetMaximum(object unused)
    {
        return _iface.Maximum;
    }

    private object GetMinimum(object unused)
    {
        return _iface.Minimum;
    }

    private object GetLargeChange(object unused)
    {
        return _iface.LargeChange;
    }

    private object GetSmallChange(object unused)
    {
        return _iface.SmallChange;
    }
}