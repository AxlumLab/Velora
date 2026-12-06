// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Data Item Automation peer for TreeViewItem, it may be associated with the 
//              full-fleged peer called wrapper peer, TreeViewItemAutomationPeer, if the item is realized.
//


using System.Runtime.CompilerServices;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;

namespace System.Windows.Automation.Peers;

public class TreeViewDataItemAutomationPeer : ItemAutomationPeer, ISelectionItemProvider, IScrollItemProvider,
    IExpandCollapseProvider
{
    public TreeViewDataItemAutomationPeer(object item, ItemsControlAutomationPeer itemsControlAutomationPeer,
        TreeViewDataItemAutomationPeer parentDataItemAutomationPeer)
        : base(item, null)
    {
        if (itemsControlAutomationPeer.Owner is TreeView || parentDataItemAutomationPeer == null)
            ItemsControlAutomationPeer = itemsControlAutomationPeer;
        ParentDataItemAutomationPeer = parentDataItemAutomationPeer;
    }

    public TreeViewDataItemAutomationPeer ParentDataItemAutomationPeer { get; }

    // This is needed for scenarios where there is a deeply nested tree and client has hold of leaf DataItemPeer, now as it gets virtualized 
    // it’s parent’s WrapperPeer goes away but WeakRef collection won't as they will be reffered in this DataPeer corresponding to that parent.
    // And at later time when it gets realized the Wrapper will use the collection stored here.
    internal ItemPeersStorage<WeakReference> WeakRefElementProxyStorageCache { get; set; }

    void IExpandCollapseProvider.Expand()
    {
        if (GetWrapperPeer() is TreeViewItemAutomationPeer wrapperPeer)
        {
            var iExpandCollapseProvider = wrapperPeer as IExpandCollapseProvider;
            iExpandCollapseProvider.Expand();
        }
        else
        {
            ThrowElementNotAvailableException();
        }
    }

    void IExpandCollapseProvider.Collapse()
    {
        if (GetWrapperPeer() is TreeViewItemAutomationPeer wrapperPeer)
        {
            var iExpandCollapseProvider = wrapperPeer as IExpandCollapseProvider;
            iExpandCollapseProvider.Collapse();
        }
        else
        {
            ThrowElementNotAvailableException();
        }
    }


    ExpandCollapseState IExpandCollapseProvider.ExpandCollapseState
    {
        get
        {
            if (GetWrapperPeer() is TreeViewItemAutomationPeer wrapperPeer)
            {
                var iExpandCollapseProvider = wrapperPeer as IExpandCollapseProvider;
                return iExpandCollapseProvider.ExpandCollapseState;
            }

            ThrowElementNotAvailableException();
            return ExpandCollapseState.LeafNode;
        }
    }

    void IScrollItemProvider.ScrollIntoView()
    {
        if (GetWrapperPeer() is TreeViewItemAutomationPeer wrapperPeer)
        {
            var iScrollItemProvider = wrapperPeer as IScrollItemProvider;
            iScrollItemProvider.ScrollIntoView();
        }
        else
        {
            RecursiveScrollIntoView();
        }
    }


    void ISelectionItemProvider.Select()
    {
        if (GetWrapperPeer() is TreeViewItemAutomationPeer wrapperPeer)
        {
            var iSelectionItemProvider = wrapperPeer as ISelectionItemProvider;
            iSelectionItemProvider.Select();
        }
        else
        {
            ThrowElementNotAvailableException();
        }
    }

    void ISelectionItemProvider.AddToSelection()
    {
        if (GetWrapperPeer() is TreeViewItemAutomationPeer wrapperPeer)
        {
            var iSelectionItemProvider = wrapperPeer as ISelectionItemProvider;
            iSelectionItemProvider.AddToSelection();
        }
        else
        {
            ThrowElementNotAvailableException();
        }
    }

    void ISelectionItemProvider.RemoveFromSelection()
    {
        if (GetWrapperPeer() is TreeViewItemAutomationPeer wrapperPeer)
        {
            var iSelectionItemProvider = wrapperPeer as ISelectionItemProvider;
            iSelectionItemProvider.RemoveFromSelection();
        }
        else
        {
            ThrowElementNotAvailableException();
        }
    }

    bool ISelectionItemProvider.IsSelected
    {
        get
        {
            // Virtualized Element are treated as not selected.
            if (GetWrapperPeer() is TreeViewItemAutomationPeer wrapperPeer)
            {
                var iSelectionItemProvider = wrapperPeer as ISelectionItemProvider;
                return iSelectionItemProvider.IsSelected;
            }

            return false;
        }
    }

    IRawElementProviderSimple ISelectionItemProvider.SelectionContainer
    {
        get
        {
            if (GetWrapperPeer() is TreeViewItemAutomationPeer wrapperPeer)
            {
                var iSelectionItemProvider = wrapperPeer as ISelectionItemProvider;
                return iSelectionItemProvider.SelectionContainer;
            }

            ThrowElementNotAvailableException();

            return null;
        }
    }

    public override object GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.ExpandCollapse) return this;

        if (patternInterface == PatternInterface.SelectionItem) return this;

        if (patternInterface == PatternInterface.ScrollItem) return this;

        if (patternInterface is PatternInterface.ItemContainer or PatternInterface.SynchronizedInput)
            if (GetWrapperPeer() is TreeViewItemAutomationPeer treeViewItemAutomationPeer)
            {
                if (patternInterface == PatternInterface.SynchronizedInput)
                    return treeViewItemAutomationPeer.GetPattern(patternInterface);

                return treeViewItemAutomationPeer;
            }

        return base.GetPattern(patternInterface);
    }

    internal override AutomationPeer GetWrapperPeer()
    {
        var wrapperPeer = base.GetWrapperPeer();
        var treeViewItemWrapperPeer = wrapperPeer as TreeViewItemAutomationPeer;
        treeViewItemWrapperPeer?.AddDataPeerInfo(this);

        return wrapperPeer;
    }

    protected override string GetClassNameCore()
    {
        return "TreeViewItem";
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.TreeItem;
    }

    // Return the ItemsControlAP (wrapper peer) corresponding to parent data item, as that will have most up-to-date reference. Sometime along with items even the parent could 
    // be virtualized as well, for eg in case of muti-level TreeView, intermediate TreeView item nodes could be virtualized and realized at any point in time,  in that wrapper peer will be 
    // recreated as well. 
    internal override ItemsControlAutomationPeer GetItemsControlAutomationPeer()
    {
        if (ParentDataItemAutomationPeer == null)
            return base.GetItemsControlAutomationPeer();
        return ParentDataItemAutomationPeer.GetWrapperPeer() as ItemsControlAutomationPeer;
    }

    internal override void RealizeCore()
    {
        RecursiveScrollIntoView();
    }

    // BUG 1555137: Never inline, as we don't want to unnecessarily link the automation DLL
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal void RaiseExpandCollapseAutomationEvent(bool oldValue, bool newValue)
    {
        RaisePropertyChangedEvent(
            ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty,
            oldValue ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed,
            newValue ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed);
    }

    // BUG 1555137: Never inline, as we don't want to unnecessarily link the automation DLL
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal void RaiseAutomationIsSelectedChanged(bool isSelected)
    {
        RaisePropertyChangedEvent(
            SelectionItemPatternIdentifiers.IsSelectedProperty,
            !isSelected,
            isSelected);
    }


    private void RecursiveScrollIntoView()
    {
        var itemsControlAutomationPeer = ItemsControlAutomationPeer;
        // to check if the parent of this item is TreeViewItem.
        if (ParentDataItemAutomationPeer != null)
            // there might be a possibility that it's parent item is itself virtualized so we have to realize it and make a second attempt
            if (itemsControlAutomationPeer == null)
            {
                ParentDataItemAutomationPeer.RecursiveScrollIntoView();
                itemsControlAutomationPeer = ItemsControlAutomationPeer;
            }

        if (itemsControlAutomationPeer != null)
        {
            if (itemsControlAutomationPeer is TreeViewItemAutomationPeer treeViewItemAutomationPeer &&
                (treeViewItemAutomationPeer as IExpandCollapseProvider).ExpandCollapseState ==
                ExpandCollapseState.Collapsed) (treeViewItemAutomationPeer as IExpandCollapseProvider).Expand();

            if (itemsControlAutomationPeer.Owner is ItemsControl parent)
            {
                if (parent.ItemContainerGenerator.Status == GeneratorStatus.ContainersGenerated)
                    parent.OnBringItemIntoView(Item);
                else
                    // The items aren't generated, try at a later time
                    Dispatcher.BeginInvoke(DispatcherPriority.Loaded,
                        new DispatcherOperationCallback(parent.OnBringItemIntoView), Item);
            }
        }
    }
}