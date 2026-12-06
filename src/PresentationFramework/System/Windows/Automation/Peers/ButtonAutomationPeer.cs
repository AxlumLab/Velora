// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Threading;

namespace System.Windows.Automation.Peers;

public class ButtonAutomationPeer : ButtonBaseAutomationPeer, IInvokeProvider
{
    public ButtonAutomationPeer(Button owner) : base(owner)
    {
    }

    void IInvokeProvider.Invoke()
    {
        if (!IsEnabled())
            throw new ElementNotEnabledException();

        // Async call of click event
        // In ClickHandler opens a dialog and suspend the execution we don't want to block this thread
        Dispatcher.BeginInvoke(DispatcherPriority.Input, new DispatcherOperationCallback(delegate
        {
            ((Button)Owner).AutomationButtonBaseClick();
            return null;
        }), null);
    }

    protected override string GetClassNameCore()
    {
        return "Button";
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Button;
    }

    public override object GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.Invoke)
            return this;
        return base.GetPattern(patternInterface);
    }
}