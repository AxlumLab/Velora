// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Automation peer for hyperlink
//

using System.Windows.Automation.Provider;
using System.Windows.Documents;
// IRawElementProviderSimple

namespace System.Windows.Automation.Peers;

public class HyperlinkAutomationPeer : TextElementAutomationPeer, IInvokeProvider
{
    public HyperlinkAutomationPeer(Hyperlink owner)
        : base(owner)
    {
    }

    //Invoke Pattern implementation
    void IInvokeProvider.Invoke()
    {
        if (!IsEnabled())
            throw new ElementNotEnabledException();

        var owner = (Hyperlink)Owner;
        owner.DoClick();
    }

    public override object GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.Invoke) return this;

        return base.GetPattern(patternInterface);
    }

    //Default Automation properties
    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Hyperlink;
    }

    protected override string GetNameCore()
    {
        var name = base.GetNameCore();

        if (name.Length == 0)
        {
            var owner = (Hyperlink)Owner;

            if (owner.Text != null)
                name = owner.Text;
        }

        return name;
    }

    protected override string GetClassNameCore()
    {
        return "Hyperlink";
    }

    protected override bool IsControlElementCore()
    {
        // We only want this peer to show up in the Control view if it is visible
        // For compat we allow falling back to legacy behavior (returning true always)
        // based on AppContext flags, IncludeInvisibleElementsInControlView evaluates them.
        return IncludeInvisibleElementsInControlView || IsTextViewVisible == true;
    }
}