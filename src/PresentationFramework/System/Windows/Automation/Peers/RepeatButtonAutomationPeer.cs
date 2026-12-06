// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Automation.Provider;
using System.Windows.Controls.Primitives;

namespace System.Windows.Automation.Peers;

public class RepeatButtonAutomationPeer : ButtonBaseAutomationPeer, IInvokeProvider
{
    public RepeatButtonAutomationPeer(RepeatButton owner) : base(owner)
    {
    }

    void IInvokeProvider.Invoke()
    {
        if (!IsEnabled())
            throw new ElementNotEnabledException();

        var owner = (RepeatButton)Owner;
        owner.AutomationButtonBaseClick();
    }

    protected override string GetClassNameCore()
    {
        return "RepeatButton";
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Button;
    }

    public override object GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.Invoke) return this;

        return base.GetPattern(patternInterface);
    }
}