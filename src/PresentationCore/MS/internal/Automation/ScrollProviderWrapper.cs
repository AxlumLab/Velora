// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: Scroll pattern provider wrapper for WCP
//
//

using System.Windows.Automation;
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

internal class ScrollProviderWrapper : MarshalByRefObject, IScrollProvider
{
    private readonly IScrollProvider _iface;


    private readonly AutomationPeer _peer;


    private ScrollProviderWrapper(AutomationPeer peer, IScrollProvider iface)
    {
        _peer = peer;
        _iface = iface;
    }


    public void Scroll(ScrollAmount horizontalAmount, ScrollAmount verticalAmount)
    {
        ElementUtil.Invoke(_peer, Scroll, new[] { horizontalAmount, verticalAmount });
    }

    public void SetScrollPercent(double horizontalPercent, double verticalPercent)
    {
        ElementUtil.Invoke(_peer, SetScrollPercent, new[] { horizontalPercent, verticalPercent });
    }

    public double HorizontalScrollPercent => (double)ElementUtil.Invoke(_peer, GetHorizontalScrollPercent, null);

    public double VerticalScrollPercent => (double)ElementUtil.Invoke(_peer, GetVerticalScrollPercent, null);

    public double HorizontalViewSize => (double)ElementUtil.Invoke(_peer, GetHorizontalViewSize, null);

    public double VerticalViewSize => (double)ElementUtil.Invoke(_peer, GetVerticalViewSize, null);

    public bool HorizontallyScrollable => (bool)ElementUtil.Invoke(_peer, GetHorizontallyScrollable, null);

    public bool VerticallyScrollable => (bool)ElementUtil.Invoke(_peer, GetVerticallyScrollable, null);


    internal static object Wrap(AutomationPeer peer, object iface)
    {
        return new ScrollProviderWrapper(peer, (IScrollProvider)iface);
    }


    private object Scroll(object arg)
    {
        var args = (ScrollAmount[])arg;
        _iface.Scroll(args[0], args[1]);
        return null;
    }

    private object SetScrollPercent(object arg)
    {
        var args = (double[])arg;
        _iface.SetScrollPercent(args[0], args[1]);
        return null;
    }

    private object GetHorizontalScrollPercent(object unused)
    {
        return _iface.HorizontalScrollPercent;
    }

    private object GetVerticalScrollPercent(object unused)
    {
        return _iface.VerticalScrollPercent;
    }

    private object GetHorizontalViewSize(object unused)
    {
        return _iface.HorizontalViewSize;
    }

    private object GetVerticalViewSize(object unused)
    {
        return _iface.VerticalViewSize;
    }

    private object GetHorizontallyScrollable(object unused)
    {
        return _iface.HorizontallyScrollable;
    }

    private object GetVerticallyScrollable(object unused)
    {
        return _iface.VerticallyScrollable;
    }
}