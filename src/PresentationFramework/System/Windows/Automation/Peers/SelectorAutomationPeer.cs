// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.CompilerServices;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace System.Windows.Automation.Peers;

public abstract class SelectorAutomationPeer : ItemsControlAutomationPeer, ISelectionProvider
{
    protected SelectorAutomationPeer(Selector owner) : base(owner)
    {
    }


    IRawElementProviderSimple[] ISelectionProvider.GetSelection()
    {
        var owner = (Selector)Owner;

        var count = owner._selectedItems.Count;
        var itemsCount = owner.Items.Count;

        if (count > 0 && itemsCount > 0)
        {
            List<IRawElementProviderSimple> selectedProviders = new(count);

            for (var i = 0; i < count; i++)
                if (FindOrCreateItemAutomationPeer(owner._selectedItems[i].Item) is SelectorItemAutomationPeer peer)
                    selectedProviders.Add(ProviderFromPeer(peer));

            return [.. selectedProviders];
        }

        return null;
    }

    bool ISelectionProvider.CanSelectMultiple
    {
        get
        {
            var owner = (Selector)Owner;
            return owner.CanSelectMultiple;
        }
    }

    bool ISelectionProvider.IsSelectionRequired => false;

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.List;
    }

    public override object GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.Selection) return this;

        return base.GetPattern(patternInterface); // ItemsControlAutomationPeer support Scroll pattern
    }

    internal override bool IsPropertySupportedByControlForFindItem(int id)
    {
        return IsPropertySupportedByControlForFindItemInternal(id);
    }

    internal new static bool IsPropertySupportedByControlForFindItemInternal(int id)
    {
        if (ItemsControlAutomationPeer.IsPropertySupportedByControlForFindItemInternal(id))
            return true;
        if (SelectionItemPatternIdentifiers.IsSelectedProperty.Id == id)
            return true;
        return false;
    }

    internal override object GetSupportedPropertyValue(ItemAutomationPeer itemPeer, int propertyId)
    {
        return GetSupportedPropertyValueInternal(itemPeer, propertyId);
    }

    internal new static object GetSupportedPropertyValueInternal(AutomationPeer itemPeer, int propertyId)
    {
        if (SelectionItemPatternIdentifiers.IsSelectedProperty.Id == propertyId)
        {
            if (itemPeer.GetPattern(PatternInterface.SelectionItem) is ISelectionItemProvider selectionItem)
                return selectionItem.IsSelected;
            return null;
        }

        return ItemsControlAutomationPeer.GetSupportedPropertyValueInternal(itemPeer, propertyId);
    }

    // Note: see bug 1555137 for details.
    // Never inline, as we don't want to unnecessarily link the
    // automation DLL via the ISelectionProvider interface type initialization.
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal void RaiseSelectionEvents(SelectionChangedEventArgs e)
    {
        if (ItemPeers.Count == 0)
        {
            //  ItemPeers.Count == 0 if children were never fetched.
            //  in the case, when client probably is not interested in the details
            //  of selection changes. but we still want to notify client about it.
            RaiseAutomationEvent(AutomationEvents.SelectionPatternOnInvalidated);

            return;
        }

        var owner = (Selector)Owner;

        // These counters are bound to selection only numAdded = number of items just added and included in the current selection,
        // numRemoved = number of items just removed from the selection, numSelected = total number of items currently selected after addition and removal.
        var numSelected = owner._selectedItems.Count;
        var numAdded = e.AddedItems.Count;
        var numRemoved = e.RemovedItems.Count;
        if (numSelected == 1 && numAdded == 1)
        {
            var peer = FindOrCreateItemAutomationPeer(owner._selectedItems[0].Item) as SelectorItemAutomationPeer;
            peer?.RaiseAutomationEvent(AutomationEvents.SelectionItemPatternOnElementSelected);
        }
        else
        {
            // If more than InvalidateLimit element change their state then we invalidate the selection container
            // Otherwise we fire Add/Remove from selection events
            if (numAdded + numRemoved > AutomationInteropProvider.InvalidateLimit)
            {
                RaiseAutomationEvent(AutomationEvents.SelectionPatternOnInvalidated);
            }
            else
            {
                int i;

                for (i = 0; i < numAdded; i++)
                {
                    var peer = FindOrCreateItemAutomationPeer(e.AddedItems[i]) as SelectorItemAutomationPeer;

                    peer?.RaiseAutomationEvent(AutomationEvents.SelectionItemPatternOnElementAddedToSelection);
                }

                for (i = 0; i < numRemoved; i++)
                {
                    var peer = FindOrCreateItemAutomationPeer(e.RemovedItems[i]) as SelectorItemAutomationPeer;

                    peer?.RaiseAutomationEvent(AutomationEvents.SelectionItemPatternOnElementRemovedFromSelection);
                }
            }
        }
    }
}