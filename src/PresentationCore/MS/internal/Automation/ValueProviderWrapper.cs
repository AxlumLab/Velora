// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: Value pattern provider wrapper for WCP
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
internal class ValueProviderWrapper : MarshalByRefObject, IValueProvider
{
    private readonly IValueProvider _iface;


    private readonly AutomationPeer _peer;


    private ValueProviderWrapper(AutomationPeer peer, IValueProvider iface)
    {
        _peer = peer;
        _iface = iface;
    }


    public void SetValue(string val)
    {
        ElementUtil.Invoke(_peer, SetValueInternal, val);
    }

    public string Value => (string)ElementUtil.Invoke(_peer, GetValue, null);

    public bool IsReadOnly => (bool)ElementUtil.Invoke(_peer, GetIsReadOnly, null);


    internal static object Wrap(AutomationPeer peer, object iface)
    {
        return new ValueProviderWrapper(peer, (IValueProvider)iface);
    }


    private object SetValueInternal(object arg)
    {
        _iface.SetValue((string)arg);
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
}