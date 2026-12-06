// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.CompilerServices;
using System.Windows.Automation.Provider;
using System.Windows.Controls.Primitives;

namespace System.Windows.Automation.Peers;

public abstract class SelectorItemAutomationPeer : ItemAutomationPeer, ISelectionItemProvider
{
    protected SelectorItemAutomationPeer(object owner, SelectorAutomationPeer selectorAutomationPeer)
        : base(owner, selectorAutomationPeer)
    {
    }

    void ISelectionItemProvider.Select()
    {
        if (!IsEnabled())
            throw new ElementNotEnabledException();

        var parentSelector = (Selector)ItemsControlAutomationPeer.Owner;
        if (parentSelector == null) throw new InvalidOperationException(SR.UIA_OperationCannotBePerformed);

        parentSelector.SelectionChange.SelectJustThisItem(parentSelector.NewItemInfo(Item),
            true /* assumeInItemsCollection */);
    }


    void ISelectionItemProvider.AddToSelection()
    {
        if (!IsEnabled())
            throw new ElementNotEnabledException();

        var parentSelector = (Selector)ItemsControlAutomationPeer.Owner;
        if (parentSelector == null || (!parentSelector.CanSelectMultiple && parentSelector.SelectedItem != null &&
                                       parentSelector.SelectedItem != Item))
            // Parent must exist and be multi-select
            // in single-select mode the selected item should be null or Owner
            throw new InvalidOperationException(SR.UIA_OperationCannotBePerformed);

        parentSelector.SelectionChange.Begin();
        parentSelector.SelectionChange.Select(parentSelector.NewItemInfo(Item), true);
        parentSelector.SelectionChange.End();
    }


    void ISelectionItemProvider.RemoveFromSelection()
    {
        if (!IsEnabled())
            throw new ElementNotEnabledException();

        var parentSelector = (Selector)ItemsControlAutomationPeer.Owner;

        parentSelector.SelectionChange.Begin();
        parentSelector.SelectionChange.Unselect(parentSelector.NewItemInfo(Item));
        parentSelector.SelectionChange.End();
    }


    bool ISelectionItemProvider.IsSelected
    {
        get
        {
            var parentSelector = (Selector)ItemsControlAutomationPeer.Owner;
            return parentSelector._selectedItems.Contains(parentSelector.NewItemInfo(Item));
        }
    }


    IRawElementProviderSimple ISelectionItemProvider.SelectionContainer => ProviderFromPeer(ItemsControlAutomationPeer);

    public override object GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.SelectionItem) return this;
        return base.GetPattern(patternInterface);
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
}