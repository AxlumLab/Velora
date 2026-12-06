// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Data;
using MS.Internal.Controls;
using MS.Internal.Data;

namespace System.Windows.Automation.Peers;

public class GroupItemAutomationPeer : FrameworkElementAutomationPeer
{
    private AutomationPeer _expanderPeer;

    public GroupItemAutomationPeer(GroupItem owner) : base(owner)
    {
    }

    protected override string GetClassNameCore()
    {
        return "GroupItem";
    }

    protected override int GetPositionInSetCore()
    {
        var positionInSet = base.GetPositionInSetCore();

        if (positionInSet == AutomationProperties.AutomationPositionInSetDefault)
        {
            var groupItem = (GroupItem)Owner;
            if (groupItem.GetValue(ItemContainerGenerator.ItemForItemContainerProperty) is CollectionViewGroupInternal
                group)
            {
                CollectionViewGroup parent = group.Parent;
                if (parent != null) positionInSet = parent.Items.IndexOf(group) + 1;
            }
        }

        return positionInSet;
    }

    protected override int GetSizeOfSetCore()
    {
        var sizeOfSet = base.GetSizeOfSetCore();

        if (sizeOfSet == AutomationProperties.AutomationSizeOfSetDefault)
        {
            var groupItem = (GroupItem)Owner;
            if (groupItem.GetValue(ItemContainerGenerator.ItemForItemContainerProperty) is CollectionViewGroupInternal
                group)
            {
                CollectionViewGroup parent = group.Parent;
                if (parent != null) sizeOfSet = parent.Items.Count;
            }
        }

        return sizeOfSet;
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Group;
    }

    public override object GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.ExpandCollapse)
        {
            var groupItem = (GroupItem)Owner;
            if (groupItem.Expander != null)
            {
                var expanderPeer = CreatePeerForElement(groupItem.Expander);
                if (expanderPeer is not null and IExpandCollapseProvider)
                {
                    expanderPeer.EventsSource = this;
                    return (IExpandCollapseProvider)expanderPeer;
                }
            }
        }

        return base.GetPattern(patternInterface);
    }

    protected override List<AutomationPeer> GetChildrenCore()
    {
        var owner = (GroupItem)Owner;
        var itemsControl = ItemsControl.ItemsControlFromItemContainer(Owner);
        if (itemsControl != null)
            if (itemsControl.CreateAutomationPeer() is ItemsControlAutomationPeer itemsControlAP)
            {
                List<AutomationPeer> children = new();
                var useNetFx472CompatibleAccessibilityFeatures =
                    AccessibilitySwitches.UseNetFx472CompatibleAccessibilityFeatures;

                if (!useNetFx472CompatibleAccessibilityFeatures && owner.Expander != null)
                {
                    _expanderPeer = CreatePeerForElement(owner.Expander);

                    if (_expanderPeer != null)
                    {
                        _expanderPeer.EventsSource = this;

                        // Call GetChildren so the Expander's toggle button updates its EventsSource as well
                        _expanderPeer.GetChildren();
                    }
                }

                var itemsHost = owner.ItemsHost;

                if (itemsHost == null)
                {
                    if (_expanderPeer == null) return null;

                    children.Add(_expanderPeer);
                    return children;
                }

                IList childItems = itemsHost.Children;
                ItemPeersStorage<ItemAutomationPeer> addedChildren = new();


                foreach (UIElement child in childItems)
                    if (!((IGeneratorHost)itemsControl).IsItemItsOwnContainer(child))
                    {
                        if (child.CreateAutomationPeer() is UIElementAutomationPeer peer)
                        {
                            children.Add(peer);

                            if (useNetFx472CompatibleAccessibilityFeatures)
                            {
                                //
                                // The AncestorsInvalid check is meant so that we do this call to invalidate the
                                // GroupItemPeers containing the realized item peers only when we arrive here from an
                                // UpdateSubtree call because that call does not otherwise descend into parts of the tree
                                // that have their children invalid as an optimization.
                                //
                                if (itemsControlAP.RecentlyRealizedPeers.Count > 0 && AncestorsInvalid)
                                {
                                    var groupItemPeer = peer as GroupItemAutomationPeer;
                                    groupItemPeer?.InvalidateGroupItemPeersContainingRecentlyRealizedPeers(
                                        itemsControlAP.RecentlyRealizedPeers);
                                }
                            }
                            else
                            {
                                //
                                // The AncestorsInvalid check is meant so that we do this call to invalidate the
                                // GroupItemPeers only when we arrive here from an
                                // UpdateSubtree call because that call does not otherwise descend into parts of the tree
                                // that have their children invalid as an optimization.
                                //
                                if (AncestorsInvalid)
                                    if (peer is GroupItemAutomationPeer groupItemPeer)
                                    {
                                        // invalidate all GroupItemAP children, so
                                        // that the top-level ItemsControlAP's
                                        // ItemPeers collection is repopulated.
                                        groupItemPeer.AncestorsInvalid = true;
                                        groupItemPeer.ChildrenValid = true;
                                    }
                            }
                        }
                    }
                    else
                    {
                        var item = itemsControl.ItemContainerGenerator.ItemFromContainer(child);

                        // ItemFromContainer can return {UnsetValue} if we're in a re-entrant
                        // call while the generator is in the midst of unhooking the container.
                        // Ignore such children.
                        if (item == DependencyProperty.UnsetValue) continue;

                        // try to reuse old peer if it exists either in Current AT or in WeakRefStorage of Peers being sent to Client
                        var peer = useNetFx472CompatibleAccessibilityFeatures
                            ? itemsControlAP.ItemPeers[item]
                            : itemsControlAP.ReusablePeerFor(item);

                        peer = itemsControlAP.ReusePeerForItem(peer, item);

                        if (peer != null)
                        {
                            if (useNetFx472CompatibleAccessibilityFeatures)
                            {
                                //
                                // We have now connected the realized peer to its actual parent. Hence the cache can be cleared
                                //
                                var realizedPeerIndex = itemsControlAP.RecentlyRealizedPeers.IndexOf(peer);
                                if (realizedPeerIndex >= 0)
                                    itemsControlAP.RecentlyRealizedPeers.RemoveAt(realizedPeerIndex);
                            }
                        }
                        else
                        {
                            peer = itemsControlAP.CreateItemAutomationPeerInternal(item);
                        }

                        //perform hookup so the events sourced from wrapper peer are fired as if from the data item
                        if (peer != null)
                        {
                            var wrapperPeer = peer.GetWrapperPeer();
                            if (wrapperPeer != null)
                            {
                                wrapperPeer.EventsSource = peer;
                                if (peer.ChildrenValid && peer.Children == null && AncestorsInvalid)
                                {
                                    peer.AncestorsInvalid = true;
                                    wrapperPeer.AncestorsInvalid = true;
                                }
                            }
                        }

                        //protection from indistinguishable items - for example, 2 strings with same value
                        //this scenario does not work in ItemsControl however is not checked for.
                        //  Our parent's ItemPeerStorage collection may not have been cleared,
                        // this would cause us to report 0 children, if the peer is already in the collection
                        // check its parent, if it has been set to us, we should add it to the return collection,
                        // but only if we haven't added a peer for this item during this GetChildrenCore call.
                        var itemMissingPeerInGlobalStorage = itemsControlAP.ItemPeers[item] == null;

                        if (peer != null && (itemMissingPeerInGlobalStorage
                                             || (peer.GetParent() == this && addedChildren[item] == null)))
                        {
                            children.Add(peer);
                            addedChildren[item] = peer;

                            if (itemMissingPeerInGlobalStorage) itemsControlAP.ItemPeers[item] = peer;
                        }
                    }

                return children;
            }

        return null;
    }

    // *** DEAD CODE   Only call is from dead code when UseNetFx472CompatibleAccessibilityFeatures==true ***
    internal void InvalidateGroupItemPeersContainingRecentlyRealizedPeers(
        List<ItemAutomationPeer> recentlyRealizedPeers)
    {
        var itemsControl = ItemsControl.ItemsControlFromItemContainer(Owner);
        if (itemsControl != null)
            if (itemsControl.ItemContainerGenerator.ItemFromContainer(Owner) is CollectionViewGroupInternal cvg)
                for (var i = 0; i < recentlyRealizedPeers.Count; i++)
                {
                    var peer = recentlyRealizedPeers[i];
                    var item = peer.Item;

                    if (cvg.LeafIndexOf(item) >= 0)
                    {
                        AncestorsInvalid = true;
                        ChildrenValid = true;
                    }
                }
    }


    protected override void SetFocusCore()
    {
        var owner = (GroupItem)Owner;
        if (!AccessibilitySwitches.UseNetFx472CompatibleAccessibilityFeatures && owner.Expander != null)
        {
            if (owner.Expander.ExpanderToggleButton?.Focus() != true)
                throw new InvalidOperationException(SR.SetFocusFailed);
        }
        else
        {
            base.SetFocusCore();
        }
    }


    protected override bool IsKeyboardFocusableCore()
    {
        if (_expanderPeer != null) return _expanderPeer.IsKeyboardFocusable();

        return base.IsKeyboardFocusableCore();
    }

    protected override bool HasKeyboardFocusCore()
    {
        if (_expanderPeer != null) return _expanderPeer.HasKeyboardFocus();
        return base.HasKeyboardFocusCore();
    }
}