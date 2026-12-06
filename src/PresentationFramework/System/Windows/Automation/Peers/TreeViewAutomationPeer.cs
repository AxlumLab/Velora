// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Automation.Provider;
using System.Windows.Controls;

namespace System.Windows.Automation.Peers;

public class TreeViewAutomationPeer : ItemsControlAutomationPeer, ISelectionProvider
{
    public TreeViewAutomationPeer(TreeView owner) : base(owner)
    {
    }


    IRawElementProviderSimple[] ISelectionProvider.GetSelection()
    {
        IRawElementProviderSimple[] selection = null;
        var selectedContainer = ((TreeView)Owner).SelectedContainer;
        if (selectedContainer != null)
        {
            var peer = FromElement(selectedContainer);

            // With virtualization in effect TreeViewDataItemAP would be exposed to client not the Peer directly associated with UI
            // and Selection must return the relevant peer(TreeViewDataItemAP) stored in EventSource.
            if (peer.EventsSource != null)
                peer = peer.EventsSource;

            if (peer != null) selection = [ProviderFromPeer(peer)];
        }

        selection ??= [];

        return selection;
    }

    bool ISelectionProvider.CanSelectMultiple => false;

    bool ISelectionProvider.IsSelectionRequired => false;

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Tree;
    }

    protected override string GetClassNameCore()
    {
        return "TreeView";
    }

    public override object GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.Selection) return this;

        if (patternInterface == PatternInterface.Scroll)
        {
            var owner = (ItemsControl)Owner;
            if (owner.ScrollHost != null)
            {
                var scrollPeer = CreatePeerForElement(owner.ScrollHost);
                if (scrollPeer is not null and IScrollProvider)
                {
                    scrollPeer.EventsSource = this;
                    return (IScrollProvider)scrollPeer;
                }
            }
        }

        return base.GetPattern(patternInterface);
    }

    protected override List<AutomationPeer> GetChildrenCore()
    {
        // To avoid the situation on legacy systems which may not have new unmanaged core. with this change with old unmanaged core
        // the behavior would be same as earlier.
        if (IsVirtualized)
            return base.GetChildrenCore();
        var owner = (ItemsControl)Owner;
        var items = owner.Items;
        List<AutomationPeer> children = null;
        var oldChildren = ItemPeers; //cache the old ones for possible reuse
        ItemPeers = new ItemPeersStorage<ItemAutomationPeer>();

        if (items.Count > 0)
        {
            children = new List<AutomationPeer>(items.Count);
            for (var i = 0; i < items.Count; i++)
                if (owner.ItemContainerGenerator.ContainerFromIndex(i) is TreeViewItem treeViewItem)
                {
                    var peer = oldChildren[items[i]];
                    peer ??= CreateItemAutomationPeer(items[i]);

                    // perform hookup so the events sourced from wrapper peer are fired as if from the data item
                    if (peer != null)
                    {
                        var wrapperPeer = peer.GetWrapperPeer();
                        wrapperPeer?.EventsSource = peer;
                    }

                    // Not to add same Item again
                    if (ItemPeers[items[i]] == null)
                    {
                        children.Add(peer);
                        ItemPeers[items[i]] = peer;
                    }
                }

            return children;
        }

        return null;
    }

    protected override ItemAutomationPeer CreateItemAutomationPeer(object item)
    {
        return new TreeViewDataItemAutomationPeer(item, this, null);
    }

    internal override bool IsPropertySupportedByControlForFindItem(int id)
    {
        if (base.IsPropertySupportedByControlForFindItem(id))
            return true;
        if (SelectionItemPatternIdentifiers.IsSelectedProperty.Id == id)
            return true;
        return false;
    }

    internal override object GetSupportedPropertyValue(ItemAutomationPeer itemPeer, int propertyId)
    {
        if (SelectionItemPatternIdentifiers.IsSelectedProperty.Id == propertyId)
        {
            if (itemPeer.GetPattern(PatternInterface.SelectionItem) is ISelectionItemProvider selectionItem)
                return selectionItem.IsSelected;
            return null;
        }

        return base.GetSupportedPropertyValue(itemPeer, propertyId);
    }
}