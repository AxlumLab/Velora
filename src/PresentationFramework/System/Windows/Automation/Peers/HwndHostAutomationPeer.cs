// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Interop;
using MS.Internal.Automation;

namespace System.Windows.Automation.Peers;

internal class HwndHostAutomationPeer : FrameworkElementAutomationPeer
{
    private InteropAutomationProvider _interopProvider;

    public HwndHostAutomationPeer(HwndHost owner) : base(owner)
    {
        IsInteropPeer = true;
    }

    protected override string GetClassNameCore()
    {
        return "HwndHost";
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Pane;
    }

    internal override InteropAutomationProvider GetInteropChild()
    {
        if (_interopProvider == null)
        {
            HostedWindowWrapper wrapper = null;

            var host = (HwndHost)Owner;
            var hwnd = host.Handle;

            if (hwnd != IntPtr.Zero) wrapper = HostedWindowWrapper.CreateInternal(hwnd);

            _interopProvider = new InteropAutomationProvider(wrapper, this);
        }

        return _interopProvider;
    }
}