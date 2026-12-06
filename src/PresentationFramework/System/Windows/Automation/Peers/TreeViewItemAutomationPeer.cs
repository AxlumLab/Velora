// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.CompilerServices;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Media;

namespace System.Windows.Automation.Peers;

public class TreeViewItemAutomationPeer : ItemsControlAutomationPeer, IExpandCollapseProvider, ISelectionItemProvider,
    IScrollItemProvider
{
    public TreeViewItemAutomationPeer(TreeViewItem owner) : base(owner)
    {
    }

    void IExpandCollapseProvider.Expand()
    {
        if (!IsEnabled())
            throw new ElementNotEnabledException();

        var treeViewItem = (TreeViewItem)Owner;

        if (!treeViewItem.HasItems) throw new InvalidOperationException(SR.UIA_OperationCannotBePerformed);

        treeViewItem.IsExpanded = true;
    }

    void IExpandCollapseProvider.Collapse()
    {
        if (!IsEnabled())
            throw new ElementNotEnabledException();

        var treeViewItem = (TreeViewItem)Owner;

        if (!treeViewItem.HasItems) throw new InvalidOperationException(SR.UIA_OperationCannotBePerformed);

        treeViewItem.IsExpanded = false;
    }

    ExpandCollapseState IExpandCollapseProvider.ExpandCollapseState
    {
        get
        {
            var treeViewItem = (TreeViewItem)Owner;
            if (treeViewItem.HasItems)
                return treeViewItem.IsExpanded ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;
            return ExpandCollapseState.LeafNode;
        }
    }

    void IScrollItemProvider.ScrollIntoView()
    {
        ((TreeViewItem)Owner).BringIntoView();
    }


    void ISelectionItemProvider.Select()
    {
        ((TreeViewItem)Owner).IsSelected = true;
    }

    void ISelectionItemProvider.AddToSelection()
    {
        var treeView = ((TreeViewItem)Owner).ParentTreeView;
        // If TreeView already has a selected item different from current - we cannot add to selection and throw
        if (treeView == null || (treeView.SelectedItem != null && treeView.SelectedContainer != Owner))
            throw new InvalidOperationException(SR.UIA_OperationCannotBePerformed);
        ((TreeViewItem)Owner).IsSelected = true;
    }

    void ISelectionItemProvider.RemoveFromSelection()
    {
        ((TreeViewItem)Owner).IsSelected = false;
    }

    bool ISelectionItemProvider.IsSelected => ((TreeViewItem)Owner).IsSelected;

    IRawElementProviderSimple ISelectionItemProvider.SelectionContainer
    {
        get
        {
            var parent = ((TreeViewItem)Owner).ParentItemsControl;
            if (parent != null)
            {
                var peer = FromElement(parent);
                if (peer != null)
                    return ProviderFromPeer(peer);
            }

            return null;
        }
    }

    protected override string GetClassNameCore()
    {
        return "TreeViewItem";
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.TreeItem;
    }

    public override object GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.ExpandCollapse) return this;

        if (patternInterface == PatternInterface.SelectionItem) return this;

        if (patternInterface == PatternInterface.ScrollItem) return this;

        return base.GetPattern(patternInterface);
    }

    protected override List<AutomationPeer> GetChildrenCore()
    {
        List<AutomationPeer> children = null;
        var oldChildren = ItemPeers; //cache the old ones for possible reuse
        ItemPeers = new ItemPeersStorage<ItemAutomationPeer>();

        if (Owner is TreeViewItem owner)
            iterate(this, owner,
                delegate(AutomationPeer peer)
                {
                    children ??= new List<AutomationPeer>();

                    children.Add(peer);
                    return false;
                }, ItemPeers, oldChildren);
        return children;
    }

    //
    private static bool iterate(TreeViewItemAutomationPeer logicalParentAp, DependencyObject parent,
        IteratorCallback callback, ItemPeersStorage<ItemAutomationPeer> dataChildren,
        ItemPeersStorage<ItemAutomationPeer> oldChildren)
    {
        var done = false;

        if (parent != null)
        {
            AutomationPeer peer = null;
            var count = VisualTreeHelper.GetChildrenCount(parent);
            for (var i = 0; i < count && !done; i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);

                if (child is not null
                    and UIElement)
                {
                    if (child is TreeViewItem)
                    {
                        var dataItem = child as UIElement != null
                            ? (logicalParentAp.Owner as ItemsControl).GetItemOrContainerFromContainer(
                                child as UIElement)
                            : child;
                        peer = oldChildren[dataItem];

                        if (peer == null)
                        {
                            peer = logicalParentAp.GetPeerFromWeakRefStorage(dataItem);
                            if (peer != null)
                            {
                                // As cached peer is getting used it must be invalidated.
                                peer.AncestorsInvalid = false;
                                peer.ChildrenValid = false;
                            }
                        }

                        peer ??= logicalParentAp.CreateItemAutomationPeer(dataItem);

                        //perform hookup so the events sourced from wrapper peer are fired as if from the data item
                        if (peer != null)
                        {
                            var wrapperPeer = (peer as ItemAutomationPeer).GetWrapperPeer();
                            wrapperPeer?.EventsSource = peer;

                            if (dataChildren[dataItem] == null && peer is ItemAutomationPeer)
                            {
                                callback(peer);
                                dataChildren[dataItem] = peer as ItemAutomationPeer;
                            }
                        }
                    }
                    else
                    {
                        peer = CreatePeerForElement((UIElement)child);

                        if (peer != null)
                            done = callback(peer);
                    }

                    if (peer == null)
                        done = iterate(logicalParentAp, child, callback, dataChildren, oldChildren);
                }
                else
                {
                    done = iterate(logicalParentAp, child, callback, dataChildren, oldChildren);
                }
            }
        }

        return done;
    }


    protected internal override ItemAutomationPeer FindOrCreateItemAutomationPeer(object item)
    {
        var peer = ItemPeers[item];
        AutomationPeer parentPeer = this;
        if (EventsSource as TreeViewDataItemAutomationPeer != null)
            parentPeer = EventsSource as TreeViewDataItemAutomationPeer;

        peer ??= GetPeerFromWeakRefStorage(item);

        if (peer == null)
        {
            peer = CreateItemAutomationPeer(item);

            peer?.TrySetParentInfo(parentPeer);
        }

        if (peer != null)
        {
            var wrapperPeer = peer.GetWrapperPeer();
            wrapperPeer?.EventsSource = peer;
        }

        return peer;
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

    protected override ItemAutomationPeer CreateItemAutomationPeer(object item)
    {
        return new TreeViewDataItemAutomationPeer(item, this, EventsSource as TreeViewDataItemAutomationPeer);
    }

    //
    internal override IDisposable UpdateChildren()
    {
        // To ensure that the Updation of children should be initiated from DataPeer so as to have the right parent value stored for children
        if (EventsSource is TreeViewDataItemAutomationPeer dataPeer)
            dataPeer.UpdateChildrenInternal(AutomationInteropProvider.ItemsInvalidateLimit);
        else
            UpdateChildrenInternal(AutomationInteropProvider.ItemsInvalidateLimit);
        WeakRefElementProxyStorage.PurgeWeakRefCollection();
        return null;
    }

    internal void AddDataPeerInfo(TreeViewDataItemAutomationPeer dataPeer)
    {
        EventsSource = dataPeer;
        UpdateWeakRefStorageFromDataPeer();
    }

    internal void UpdateWeakRefStorageFromDataPeer()
    {
        // To use the already stored WeakRef collection of it's children Items which might be created when last time this item was realized.
        if (EventsSource as TreeViewDataItemAutomationPeer != null)
        {
            if ((EventsSource as TreeViewDataItemAutomationPeer).WeakRefElementProxyStorageCache == null)
                (EventsSource as TreeViewDataItemAutomationPeer).WeakRefElementProxyStorageCache =
                    WeakRefElementProxyStorage;
            else if (WeakRefElementProxyStorage.Count == 0)
                WeakRefElementProxyStorage =
                    (EventsSource as TreeViewDataItemAutomationPeer).WeakRefElementProxyStorageCache;
        }
    }

    // BUG 1555137: Never inline, as we don't want to unnecessarily link the automation DLL
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal void RaiseExpandCollapseAutomationEvent(bool oldValue, bool newValue)
    {
        if (EventsSource as TreeViewDataItemAutomationPeer != null)
            (EventsSource as TreeViewDataItemAutomationPeer).RaiseExpandCollapseAutomationEvent(oldValue, newValue);
        else
            RaisePropertyChangedEvent(
                ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty,
                oldValue ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed,
                newValue ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed);
    }

    // BUG 1555137: Never inline, as we don't want to unnecessarily link the automation DLL
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal void RaiseAutomationIsSelectedChanged(bool isSelected)
    {
        if (EventsSource as TreeViewDataItemAutomationPeer != null)
            (EventsSource as TreeViewDataItemAutomationPeer).RaiseAutomationIsSelectedChanged(isSelected);
        else
            RaisePropertyChangedEvent(
                SelectionItemPatternIdentifiers.IsSelectedProperty,
                !isSelected,
                isSelected);
    }

    // Selection Events needs to be raised on DataItem Peers now when they exist.
    internal void RaiseAutomationSelectionEvent(AutomationEvents eventId)
    {
        if (EventsSource != null)
            EventsSource.RaiseAutomationEvent(eventId);
        else
            RaiseAutomationEvent(eventId);
    }

    private delegate bool IteratorCallback(AutomationPeer peer);
}