// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: AutomationPeer associated with TextBlock.
//

using System.Windows.Controls;
using MS.Internal.Documents;
// TextBlock

// TextContainerHelper

namespace System.Windows.Automation.Peers;

public class TextBlockAutomationPeer : FrameworkElementAutomationPeer
{
    public TextBlockAutomationPeer(TextBlock owner)
        : base(owner)
    {
    }

    protected override List<AutomationPeer> GetChildrenCore()
    {
        List<AutomationPeer> peers = null;
        var owner = (TextBlock)Owner;
        // TextBlock has children only if it has complex content.
        if (owner.HasComplexContent)
            peers = TextContainerHelper.GetAutomationPeersFromRange(owner.TextContainer.Start, owner.TextContainer.End,
                null);
        return peers;
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Text;
    }

    protected override string GetClassNameCore()
    {
        return "TextBlock";
    }

    protected override bool IsControlElementCore()
    {
        // Return false if TextBlock is part of a ControlTemplate, otherwise return the base method
        var tb = (TextBlock)Owner;
        var templatedParent = tb.TemplatedParent;

        // If the templatedParent is a ContentPresenter, this TextBlock is generated from a DataTemplate
        if (templatedParent is null or ContentPresenter) return base.IsControlElementCore();

        return false;
    }
}