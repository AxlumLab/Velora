// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Automation.Provider;
using System.Windows.Controls;

namespace System.Windows.Automation.Peers;

public class ListBoxItemAutomationPeer : SelectorItemAutomationPeer, IScrollItemProvider
{
    public ListBoxItemAutomationPeer(object owner, SelectorAutomationPeer selectorAutomationPeer)
        : base(owner, selectorAutomationPeer)
    {
    }

    void IScrollItemProvider.ScrollIntoView()
    {
        if (ItemsControlAutomationPeer.Owner is ListBox parent)
        {
            parent.ScrollIntoView(Item);
        }
        else
        {
            var parentPeer = ItemsControlAutomationPeer as ComboBoxAutomationPeer;
            parentPeer?.ScrollItemIntoView(Item);
        }
    }

    protected override string GetClassNameCore()
    {
        return "ListBoxItem";
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.ListItem;
    }

    public override object GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.ScrollItem) return this;
        return base.GetPattern(patternInterface);
    }

    internal override void RealizeCore()
    {
        if (ItemsControlAutomationPeer.Owner is ComboBox parent)
        {
            IExpandCollapseProvider iecp =
                (IExpandCollapseProvider)UIElementAutomationPeer.FromElement(parent) as ComboBoxAutomationPeer;
            if (iecp.ExpandCollapseState != ExpandCollapseState.Expanded)
                iecp.Expand();
        }

        base.RealizeCore();
    }
}