// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: SelectedItemCollection holds the list of selected items of a Selector.
//

using System.Collections.ObjectModel;
using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

internal class SelectedItemCollection : ObservableCollection<object>
{
    private readonly Changer _changer;


    // Keep a reference for Selector owner
    private readonly Selector _selector;

    private int _changeCount;

    // We need a flag for indicating user bulk selection mode. We cannot re-use SelectionChange.IsActive because there are cases when SelectionChange.IsActive==true and SelectedItems.Add is called internally (End()) to update the collection
    // When EndUpdateSelectedItems() is called we first reset this flag to allow SelectedItems.Add to change the collection
    private bool _updatingSelectedItems;

    public SelectedItemCollection(Selector selector)
    {
        _selector = selector;
        _changer = new Changer(this);
    }


    internal bool IsChanging => _changeCount > 0;

    internal bool IsUpdatingSelectedItems => _selector.SelectionChange.IsActive || _updatingSelectedItems;


    protected override void ClearItems()
    {
        if (_updatingSelectedItems)
            foreach (var current in _selector._selectedItems)
                _selector.SelectionChange.Unselect(current);
        else
            using (ChangeSelectedItems())
            {
                base.ClearItems();
            }
    }

    protected override void RemoveItem(int index)
    {
        if (_updatingSelectedItems)
            _selector.SelectionChange.Unselect(_selector.NewItemInfo(this[index]));
        else
            using (ChangeSelectedItems())
            {
                base.RemoveItem(index);
            }
    }

    protected override void InsertItem(int index, object item)
    {
        if (_updatingSelectedItems)
        {
            // For defered selection we should allow only Add method
            if (index == Count)
                _selector.SelectionChange.Select(_selector.NewItemInfo(item), true /* assumeInItemsCollection */);
            else
                throw new InvalidOperationException(SR.InsertInDeferSelectionActive);
        }
        else
        {
            using (ChangeSelectedItems())
            {
                base.InsertItem(index, item);
            }
        }
    }

    protected override void SetItem(int index, object item)
    {
        if (_updatingSelectedItems) throw new InvalidOperationException(SR.SetInDeferSelectionActive);

        using (ChangeSelectedItems())
        {
            base.SetItem(index, item);
        }
    }

    protected override void MoveItem(int oldIndex, int newIndex)
    {
        if (oldIndex != newIndex)
        {
            if (_updatingSelectedItems) throw new InvalidOperationException(SR.MoveInDeferSelectionActive);

            using (ChangeSelectedItems())
            {
                base.MoveItem(oldIndex, newIndex);
            }
        }
    }

    private IDisposable ChangeSelectedItems()
    {
        ++_changeCount;
        return _changer;
    }

    private void FinishChange()
    {
        if (--_changeCount == 0) _selector.FinishSelectedItemsChange();
    }


    internal void BeginUpdateSelectedItems()
    {
        if (_selector.SelectionChange.IsActive || _updatingSelectedItems)
            throw new InvalidOperationException(SR.DeferSelectionActive);
        _updatingSelectedItems = true;
        _selector.SelectionChange.Begin();
    }

    internal void EndUpdateSelectedItems()
    {
        if (!_selector.SelectionChange.IsActive || !_updatingSelectedItems)
            throw new InvalidOperationException(SR.DeferSelectionNotActive);
        _updatingSelectedItems = false;
        _selector.SelectionChange.End();
    }

    internal void Add(ItemsControl.ItemInfo info)
    {
        if (!_selector.SelectionChange.IsActive || !_updatingSelectedItems)
            throw new InvalidOperationException(SR.DeferSelectionNotActive);

        _selector.SelectionChange.Select(info, true /* assumeInItemsCollection */);
    }

    internal void Remove(ItemsControl.ItemInfo info)
    {
        if (!_selector.SelectionChange.IsActive || !_updatingSelectedItems)
            throw new InvalidOperationException(SR.DeferSelectionNotActive);

        _selector.SelectionChange.Unselect(info);
    }

    private class Changer : IDisposable
    {
        private readonly SelectedItemCollection _owner;

        public Changer(SelectedItemCollection owner)
        {
            _owner = owner;
        }

        public void Dispose()
        {
            _owner.FinishChange();
        }
    }
}