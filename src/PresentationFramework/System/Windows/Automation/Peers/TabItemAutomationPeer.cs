// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace System.Windows.Automation.Peers;

public class TabItemAutomationPeer : SelectorItemAutomationPeer, ISelectionItemProvider
{
    public TabItemAutomationPeer(object owner, TabControlAutomationPeer tabControlAutomationPeer)
        : base(owner, tabControlAutomationPeer)
    {
    }

    void ISelectionItemProvider.RemoveFromSelection()
    {
        if (!IsEnabled())
            throw new ElementNotEnabledException();

        if (GetWrapper() is TabItem tabItem && tabItem.IsSelected)
            throw new InvalidOperationException(SR.UIA_OperationCannotBePerformed);
    }

    protected override string GetClassNameCore()
    {
        return "TabItem";
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.TabItem;
    }

    // Return the base without the AccessKey character
    protected override string GetNameCore()
    {
        var result = base.GetNameCore();
        if (!string.IsNullOrEmpty(result))
            if (GetWrapper() is TabItem tabItem && tabItem.Header is string)
                return AccessText.RemoveAccessKeyMarker(result);

        return result;
    }

    // Selected TabItem content is located under the TabControl style visual tree
    protected override List<AutomationPeer> GetChildrenCore()
    {
        // Call the base in case we have children in the header
        var headerChildren = base.GetChildrenCore();

        // Only if the TabItem is selected we need to add its visual children
        if (GetWrapper() is TabItem tabItem && tabItem.IsSelected)
            if (ItemsControlAutomationPeer.Owner is TabControl parentTabControl)
            {
                var contentHost = parentTabControl.SelectedContentPresenter;
                if (contentHost != null)
                {
                    AutomationPeer contentHostPeer = new FrameworkElementAutomationPeer(contentHost);
                    var contentChildren = contentHostPeer.GetChildren();
                    if (contentChildren != null)
                    {
                        if (headerChildren == null)
                            headerChildren = contentChildren;
                        else
                            headerChildren.AddRange(contentChildren);
                    }
                }
            }

        return headerChildren;
    }

    internal override void RealizeCore()
    {
        var parentSelector = (Selector)ItemsControlAutomationPeer.Owner;
        if (parentSelector != null && this is ISelectionItemProvider selectionItemProvider)
        {
            if (parentSelector.CanSelectMultiple)
                selectionItemProvider.AddToSelection();
            else
                selectionItemProvider.Select();
        }
    }
}