// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: Window pattern provider wrapper for WCP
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
internal class WindowProviderWrapper : MarshalByRefObject, IWindowProvider
{
    private readonly IWindowProvider _iface;


    private readonly AutomationPeer _peer;


    private WindowProviderWrapper(AutomationPeer peer, IWindowProvider iface)
    {
        _peer = peer;
        _iface = iface;
    }


    public void SetVisualState(WindowVisualState state)
    {
        ElementUtil.Invoke(_peer, SetVisualState, state);
    }

    public void Close()
    {
        ElementUtil.Invoke(_peer, Close, null);
    }

    public bool WaitForInputIdle(int milliseconds)
    {
        return (bool)ElementUtil.Invoke(_peer, WaitForInputIdle, milliseconds);
    }

    public bool Maximizable => (bool)ElementUtil.Invoke(_peer, GetMaximizable, null);

    public bool Minimizable => (bool)ElementUtil.Invoke(_peer, GetMinimizable, null);

    public bool IsModal => (bool)ElementUtil.Invoke(_peer, GetIsModal, null);

    public WindowVisualState VisualState => (WindowVisualState)ElementUtil.Invoke(_peer, GetVisualState, null);

    public WindowInteractionState InteractionState =>
        (WindowInteractionState)ElementUtil.Invoke(_peer, GetInteractionState, null);

    public bool IsTopmost => (bool)ElementUtil.Invoke(_peer, GetIsTopmost, null);


    internal static object Wrap(AutomationPeer peer, object iface)
    {
        return new WindowProviderWrapper(peer, (IWindowProvider)iface);
    }


    private object SetVisualState(object arg)
    {
        _iface.SetVisualState((WindowVisualState)arg);
        return null;
    }

    private object WaitForInputIdle(object arg)
    {
        return _iface.WaitForInputIdle((int)arg);
    }

    private object Close(object unused)
    {
        _iface.Close();
        return null;
    }

    private object GetMaximizable(object unused)
    {
        return _iface.Maximizable;
    }

    private object GetMinimizable(object unused)
    {
        return _iface.Minimizable;
    }

    private object GetIsModal(object unused)
    {
        return _iface.IsModal;
    }

    private object GetVisualState(object unused)
    {
        return _iface.VisualState;
    }

    private object GetInteractionState(object unused)
    {
        return _iface.InteractionState;
    }

    private object GetIsTopmost(object unused)
    {
        return _iface.IsTopmost;
    }
}