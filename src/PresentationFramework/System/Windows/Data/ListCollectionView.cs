// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: ICollectionView for collections implementing IList
//
// See spec at CollectionView.mht
//

using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Threading;
using MS.Internal;
using MS.Internal.Data;
// ConstructorInfo

namespace System.Windows.Data;

public class ListCollectionView : CollectionView, IComparer, IEditableCollectionViewAddNewItem,
    ICollectionViewLiveShaping, IItemProperties
{
    public ListCollectionView(IList list)
        : base(list)
    {
        if (AllowsCrossThreadChanges)
            BindingOperations.AccessCollection(list,
                () =>
                {
                    ClearPendingChanges();
                    ShadowCollection = new ArrayList((ICollection)SourceCollection);
                    InternalList = ShadowCollection;
                },
                false);
        else
            InternalList = list;

        if (InternalList.Count == 0) // don't call virtual IsEmpty in ctor
            SetCurrent(null, -1, 0);
        else
            SetCurrent(InternalList[0], 0, 1);

        _group = new CollectionViewGroupRoot(this);
        _group.GroupDescriptionChanged += OnGroupDescriptionChanged;
        ((INotifyCollectionChanged)_group).CollectionChanged += OnGroupChanged;
        ((INotifyCollectionChanged)_group.GroupDescriptions).CollectionChanged += OnGroupByChanged;
    }


    protected override void RefreshOverride()
    {
        if (AllowsCrossThreadChanges)
            BindingOperations.AccessCollection(SourceCollection,
                () =>
                {
                    lock (SyncRoot)
                    {
                        ClearPendingChanges();
                        ShadowCollection = new ArrayList((ICollection)SourceCollection);
                    }
                },
                false);

        var oldCurrentItem = CurrentItem;
        var oldCurrentPosition = IsEmpty ? -1 : CurrentPosition;
        var oldIsCurrentAfterLast = IsCurrentAfterLast;
        var oldIsCurrentBeforeFirst = IsCurrentBeforeFirst;

        // force currency off the collection (gives user a chance to save dirty information)
        OnCurrentChanging();

        PrepareLocalArray();

        if (oldIsCurrentBeforeFirst || IsEmpty)
        {
            SetCurrent(null, -1);
        }
        else if (oldIsCurrentAfterLast)
        {
            SetCurrent(null, InternalCount);
        }
        else // set currency back to old current item
        {
            // oldCurrentItem may be null

            // if there are duplicates, use the position of the first matching item
            var newPosition = InternalIndexOf(oldCurrentItem);

            if (newPosition < 0)
            {
                // oldCurrentItem not found: move to first item
                object newItem;
                newPosition = NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning ? 1 : 0;
                if (newPosition < InternalCount && (newItem = InternalItemAt(newPosition)) != NewItemPlaceholder)
                    SetCurrent(newItem, newPosition);
                else
                    SetCurrent(null, -1);
            }
            else
            {
                SetCurrent(oldCurrentItem, newPosition);
            }
        }

        // tell listeners everything has changed
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));

        OnCurrentChanged();

        if (IsCurrentAfterLast != oldIsCurrentAfterLast)
            OnPropertyChanged(IsCurrentAfterLastPropertyName);

        if (IsCurrentBeforeFirst != oldIsCurrentBeforeFirst)
            OnPropertyChanged(IsCurrentBeforeFirstPropertyName);

        if (oldCurrentPosition != CurrentPosition)
            OnPropertyChanged(CurrentPositionPropertyName);

        if (oldCurrentItem != CurrentItem)
            OnPropertyChanged(CurrentItemPropertyName);
    }

    public override bool Contains(object item)
    {
        VerifyRefreshNotDeferred();

        return InternalContains(item);
    }

    public override bool MoveCurrentToPosition(int position)
    {
        VerifyRefreshNotDeferred();

        ArgumentOutOfRangeException.ThrowIfLessThan(position, -1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(position, InternalCount);


        if (position != CurrentPosition || !IsCurrentInSync)
        {
            var proposedCurrentItem = 0 <= position && position < InternalCount ? InternalItemAt(position) : null;

            // ignore moves to the placeholder
            if (proposedCurrentItem != NewItemPlaceholder)
                if (OKToChangeCurrent())
                {
                    var oldIsCurrentAfterLast = IsCurrentAfterLast;
                    var oldIsCurrentBeforeFirst = IsCurrentBeforeFirst;

                    SetCurrent(proposedCurrentItem, position);

                    OnCurrentChanged();

                    // notify that the properties have changed.
                    if (IsCurrentAfterLast != oldIsCurrentAfterLast)
                        OnPropertyChanged(IsCurrentAfterLastPropertyName);

                    if (IsCurrentBeforeFirst != oldIsCurrentBeforeFirst)
                        OnPropertyChanged(IsCurrentBeforeFirstPropertyName);

                    OnPropertyChanged(CurrentPositionPropertyName);
                    OnPropertyChanged(CurrentItemPropertyName);
                }
        }

        return IsCurrentInView;
    }

    public override bool CanGroup => true;

    public override ObservableCollection<GroupDescription> GroupDescriptions => _group.GroupDescriptions;

    public override ReadOnlyObservableCollection<object> Groups => IsGrouping ? _group.Items : null;


    public override bool PassesFilter(object item)
    {
        return ActiveFilter == null || ActiveFilter(item);
    }

    public override int IndexOf(object item)
    {
        VerifyRefreshNotDeferred();

        return InternalIndexOf(item);
    }

    public override object GetItemAt(int index)
    {
        VerifyRefreshNotDeferred();

        return InternalItemAt(index);
    }


    int IComparer.Compare(object o1, object o2)
    {
        return Compare(o1, o2);
    }

    protected virtual int Compare(object o1, object o2)
    {
        if (!IsGrouping)
        {
            if (ActiveComparer != null)
                return ActiveComparer.Compare(o1, o2);

            var i1 = InternalList.IndexOf(o1);
            var i2 = InternalList.IndexOf(o2);
            return i1 - i2;
        }
        else
        {
            var i1 = InternalIndexOf(o1);
            var i2 = InternalIndexOf(o2);
            return i1 - i2;
        }
    }


    protected override IEnumerator GetEnumerator()
    {
        VerifyRefreshNotDeferred();

        return InternalGetEnumerator();
    }


    public override SortDescriptionCollection SortDescriptions
    {
        get
        {
            if (_sort == null)
                SetSortDescriptions(new SortDescriptionCollection());
            return _sort;
        }
    }

    public override bool CanSort => true;

    public override bool CanFilter => true;

    public override Predicate<object> Filter
    {
        get => base.Filter;
        set
        {
            if (AllowsCrossThreadChanges)
                VerifyAccess();
            if (IsAddingNew || IsEditingItem)
                throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedDuringAddOrEdit, "Filter"));

            base.Filter = value;
        }
    }


    public IComparer CustomSort
    {
        get => _customSort;
        set
        {
            if (AllowsCrossThreadChanges)
                VerifyAccess();
            if (IsAddingNew || IsEditingItem)
                throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedDuringAddOrEdit, "CustomSort"));
            _customSort = value;

            SetSortDescriptions(null);

            RefreshOrDefer();
        }
    }

    [DefaultValue(null)]
    public virtual GroupDescriptionSelectorCallback GroupBySelector
    {
        get => _group.GroupBySelector;
        set
        {
            if (!CanGroup)
                throw new NotSupportedException();
            if (IsAddingNew || IsEditingItem)
                throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedDuringAddOrEdit, "Grouping"));

            _group.GroupBySelector = value;

            RefreshOrDefer();
        }
    }

    public override int Count
    {
        get
        {
            VerifyRefreshNotDeferred();

            return InternalCount;
        }
    }

    public override bool IsEmpty => InternalCount == 0;

    public bool IsDataInGroupOrder
    {
        get => _group.IsDataInGroupOrder;
        set => _group.IsDataInGroupOrder = value;
    }


    public NewItemPlaceholderPosition NewItemPlaceholderPosition
    {
        get => _newItemPlaceholderPosition;
        set
        {
            VerifyRefreshNotDeferred();

            if (value != _newItemPlaceholderPosition && IsAddingNew)
                throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedDuringTransaction,
                    "NewItemPlaceholderPosition", "AddNew"));

            if (value != _newItemPlaceholderPosition && _isRemoving)
            {
                DeferAction(() => { NewItemPlaceholderPosition = value; });
                return;
            }

            NotifyCollectionChangedEventArgs args = null;
            int oldIndex = -1, newIndex = -1;

            // we're adding, removing, or moving the placeholder.
            // Determine the appropriate events.
            switch (value)
            {
                case NewItemPlaceholderPosition.None:
                    switch (_newItemPlaceholderPosition)
                    {
                        case NewItemPlaceholderPosition.None:
                            break;
                        case NewItemPlaceholderPosition.AtBeginning:
                            oldIndex = 0;
                            args = new NotifyCollectionChangedEventArgs(
                                NotifyCollectionChangedAction.Remove,
                                NewItemPlaceholder,
                                oldIndex);
                            break;
                        case NewItemPlaceholderPosition.AtEnd:
                            oldIndex = InternalCount - 1;
                            args = new NotifyCollectionChangedEventArgs(
                                NotifyCollectionChangedAction.Remove,
                                NewItemPlaceholder,
                                oldIndex);
                            break;
                    }

                    break;

                case NewItemPlaceholderPosition.AtBeginning:
                    switch (_newItemPlaceholderPosition)
                    {
                        case NewItemPlaceholderPosition.None:
                            newIndex = 0;
                            args = new NotifyCollectionChangedEventArgs(
                                NotifyCollectionChangedAction.Add,
                                NewItemPlaceholder,
                                newIndex);
                            break;
                        case NewItemPlaceholderPosition.AtBeginning:
                            break;
                        case NewItemPlaceholderPosition.AtEnd:
                            oldIndex = InternalCount - 1;
                            newIndex = 0;
                            args = new NotifyCollectionChangedEventArgs(
                                NotifyCollectionChangedAction.Move,
                                NewItemPlaceholder,
                                newIndex,
                                oldIndex);
                            break;
                    }

                    break;

                case NewItemPlaceholderPosition.AtEnd:
                    switch (_newItemPlaceholderPosition)
                    {
                        case NewItemPlaceholderPosition.None:
                            newIndex = InternalCount;
                            args = new NotifyCollectionChangedEventArgs(
                                NotifyCollectionChangedAction.Add,
                                NewItemPlaceholder,
                                newIndex);
                            break;
                        case NewItemPlaceholderPosition.AtBeginning:
                            oldIndex = 0;
                            newIndex = InternalCount - 1;
                            args = new NotifyCollectionChangedEventArgs(
                                NotifyCollectionChangedAction.Move,
                                NewItemPlaceholder,
                                newIndex,
                                oldIndex);
                            break;
                        case NewItemPlaceholderPosition.AtEnd:
                            break;
                    }

                    break;
            }

            // now make the change and raise the events
            if (args != null)
            {
                _newItemPlaceholderPosition = value;

                if (!IsGrouping)
                {
                    ProcessCollectionChangedWithAdjustedIndex(args, oldIndex, newIndex);
                }
                else
                {
                    if (oldIndex >= 0)
                    {
                        var index = oldIndex == 0 ? 0 : _group.Items.Count - 1;
                        _group.RemoveSpecialItem(index, NewItemPlaceholder, false /*loading*/);
                    }

                    if (newIndex >= 0)
                    {
                        var index = newIndex == 0 ? 0 : _group.Items.Count;
                        _group.InsertSpecialItem(index, NewItemPlaceholder, false /*loading*/);
                    }
                }

                OnPropertyChanged(nameof(NewItemPlaceholderPosition));
            }
        }
    }

    public bool CanAddNew => !IsEditingItem && !SourceList.IsFixedSize && CanConstructItem;

    public bool CanAddNewItem => !IsEditingItem && !SourceList.IsFixedSize;

    private bool CanConstructItem
    {
        get
        {
            if (!_isItemConstructorValid) EnsureItemConstructor();

            return _itemConstructor != null;
        }
    }

    private void EnsureItemConstructor()
    {
        if (!_isItemConstructorValid)
        {
            var itemType = GetItemType(true);
            if (itemType != null)
            {
                _itemConstructor = itemType.GetConstructor(Type.EmptyTypes);
                _isItemConstructorValid = true;
            }
        }
    }

    public object AddNew()
    {
        VerifyRefreshNotDeferred();

        if (IsEditingItem) CommitEdit(); // implicitly close a previous EditItem

        CommitNew(); // implicitly close a previous AddNew

        if (!CanAddNew)
            throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedForView, "AddNew"));

        return AddNewCommon(_itemConstructor.Invoke(null));
    }

    public object AddNewItem(object newItem)
    {
        VerifyRefreshNotDeferred();

        if (IsEditingItem) CommitEdit(); // implicitly close a previous EditItem

        CommitNew(); // implicitly close a previous AddNew

        if (!CanAddNewItem)
            throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedForView, "AddNewItem"));

        return AddNewCommon(newItem);
    }

    private object AddNewCommon(object newItem)
    {
        BindingOperations.AccessCollection(SourceList,
            () =>
            {
                ProcessPendingChanges(); // bring the shadow list up to date

                _newItemIndex = -2; // this is a signal that the next Add event comes from AddNew
                var index = SourceList.Add(newItem);

                // if the source doesn't raise collection change events, fake one
                if (SourceList is not INotifyCollectionChanged)
                {
                    // the index returned by IList.Add isn't always reliable
                    if (!ItemsControl.EqualsEx(newItem, SourceList[index])) index = SourceList.IndexOf(newItem);

                    BeginAddNew(newItem, index);
                }
            },
            true);

        Debug.Assert(_newItemIndex != -2 && ItemsControl.EqualsEx(newItem, _newItem),
            "AddNew did not raise expected events");

        MoveCurrentTo(newItem);

        var isi = newItem as ISupportInitialize;
        isi?.BeginInit();

        var ieo = newItem as IEditableObject;
        ieo?.BeginEdit();

        return newItem;
    }

    // Calling IList.Add() will raise an ItemAdded event.  We handle this specially
    // to adjust the position of the new item in the view (it should be adjacent
    // to the placeholder), and cache the new item for use by the other APIs
    // related to AddNew.  This method is called from ProcessCollectionChanged.
    private void BeginAddNew(object newItem, int index)
    {
        Debug.Assert(_newItemIndex == -2 && _newItem == NoNewItem, "unexpected call to BeginAddNew");

        // remember the new item and its position in the underlying list
        SetNewItem(newItem);
        _newItemIndex = index;

        // adjust the position of the new item
        var position = -1;
        switch (NewItemPlaceholderPosition)
        {
            case NewItemPlaceholderPosition.None:
                position = UsesLocalArray ? InternalCount - 1 : _newItemIndex;
                break;
            case NewItemPlaceholderPosition.AtBeginning:
                position = 1;
                break;
            case NewItemPlaceholderPosition.AtEnd:
                position = InternalCount - 2;
                break;
        }

        // raise events as if the new item appeared in the adjusted position
        ProcessCollectionChangedWithAdjustedIndex(
            new NotifyCollectionChangedEventArgs(
                NotifyCollectionChangedAction.Add,
                newItem,
                position),
            -1, position);
    }

    public void CommitNew()
    {
        if (IsEditingItem)
            throw new InvalidOperationException(
                SR.Format(SR.MemberNotAllowedDuringTransaction, "CommitNew", "EditItem"));
        VerifyRefreshNotDeferred();

        if (_newItem == NoNewItem)
            return;

        // grouping works differently
        if (IsGrouping)
        {
            CommitNewForGrouping();
            return;
        }

        // from the POV of view clients, the new item is moving from its
        // position adjacent to the placeholder to its real position.
        // Remember its current position (have to do this before calling EndNew,
        // because InternalCount depends on "adding-new" mode).
        var fromIndex = 0;
        switch (NewItemPlaceholderPosition)
        {
            case NewItemPlaceholderPosition.None:
                fromIndex = UsesLocalArray ? InternalCount - 1 : _newItemIndex;
                break;
            case NewItemPlaceholderPosition.AtBeginning:
                fromIndex = 1;
                break;
            case NewItemPlaceholderPosition.AtEnd:
                fromIndex = InternalCount - 2;
                break;
        }

        // End the AddNew transaction
        var newItem = EndAddNew(false);

        // Tell the view clients what happened to the new item
        var toIndex = AdjustBefore(NotifyCollectionChangedAction.Add, newItem, _newItemIndex);

        if (toIndex < 0)
        {
            // item is effectively removed (due to filter), raise a Remove event
            ProcessCollectionChangedWithAdjustedIndex(
                new NotifyCollectionChangedEventArgs(
                    NotifyCollectionChangedAction.Remove,
                    newItem,
                    fromIndex),
                fromIndex, -1);
        }
        else if (fromIndex == toIndex)
        {
            // item isn't moving, so no events are needed.  But the item does need
            // to be added to the local array.
            if (UsesLocalArray)
            {
                if (NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning) --toIndex;
                InternalList.Insert(toIndex, newItem);
            }
        }
        else
        {
            // item is moving
            ProcessCollectionChangedWithAdjustedIndex(
                new NotifyCollectionChangedEventArgs(
                    NotifyCollectionChangedAction.Move,
                    newItem,
                    toIndex, fromIndex),
                fromIndex, toIndex);
        }
    }

    private void CommitNewForGrouping()
    {
        // for grouping we cannot pretend that the new item moves to a different position,
        // since it may actually appear in several new positions (belonging to several groups).
        // Instead, we remove the item from its temporary position, then add it to the groups
        // as if it had just been added to the underlying collection.
        var index = NewItemPlaceholderPosition switch
        {
            NewItemPlaceholderPosition.AtBeginning => 1,
            NewItemPlaceholderPosition.AtEnd => _group.Items.Count - 2,
            _ => _group.Items.Count - 1
        };

        // End the AddNew transaction
        var newItemIndex = _newItemIndex;
        var newItem = EndAddNew(false);

        // remove item from its temporary position
        _group.RemoveSpecialItem(index, newItem, false /*loading*/);

        // now pretend it just got added to the collection.  This will add it
        // to the internal list with sort/filter, and to the groups
        ProcessCollectionChanged(
            new NotifyCollectionChangedEventArgs(
                NotifyCollectionChangedAction.Add,
                newItem,
                newItemIndex));
    }

    public void CancelNew()
    {
        if (IsEditingItem)
            throw new InvalidOperationException(
                SR.Format(SR.MemberNotAllowedDuringTransaction, "CancelNew", "EditItem"));
        VerifyRefreshNotDeferred();

        if (_newItem == NoNewItem)
            return;

        // remove the new item from the underlying collection.  Normally the
        // collection will raise a Remove event, which we'll handle by calling
        // EndNew to leave AddNew mode.
        BindingOperations.AccessCollection(SourceList,
            () =>
            {
                ProcessPendingChanges();
                SourceList.RemoveAt(_newItemIndex);

                // if the collection doesn't raise events, do the work explicitly on its behalf
                if (_newItem != NoNewItem)
                {
                    var index = AdjustBefore(NotifyCollectionChangedAction.Remove, _newItem, _newItemIndex);
                    var newItem = EndAddNew(true);

                    ProcessCollectionChangedWithAdjustedIndex(
                        new NotifyCollectionChangedEventArgs(
                            NotifyCollectionChangedAction.Remove,
                            newItem,
                            index),
                        index, -1);
                }
            },
            true);
    }

    // Common functionality used by CommitNew, CancelNew, and when the
    // new item is removed by Remove or Refresh.
    private object EndAddNew(bool cancel)
    {
        var newItem = _newItem;

        SetNewItem(NoNewItem); // leave "adding-new" mode

        if (newItem is IEditableObject ieo)
        {
            if (cancel)
                ieo.CancelEdit();
            else
                ieo.EndEdit();
        }

        var isi = newItem as ISupportInitialize;
        isi?.EndInit();

        return newItem;
    }

    public bool IsAddingNew => _newItem != NoNewItem;

    public object CurrentAddItem => IsAddingNew ? _newItem : null;

    private void SetNewItem(object item)
    {
        if (!ItemsControl.EqualsEx(item, _newItem))
        {
            _newItem = item;

            OnPropertyChanged(nameof(CurrentAddItem));
            OnPropertyChanged(nameof(IsAddingNew));
            OnPropertyChanged(nameof(CanRemove));
        }
    }


    public bool CanRemove => !IsEditingItem && !IsAddingNew && !SourceList.IsFixedSize;

    public void RemoveAt(int index)
    {
        if (IsEditingItem || IsAddingNew)
            throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedDuringAddOrEdit, "RemoveAt"));
        VerifyRefreshNotDeferred();

        RemoveImpl(GetItemAt(index), index);
    }

    public void Remove(object item)
    {
        if (IsEditingItem || IsAddingNew)
            throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedDuringAddOrEdit, "Remove"));
        VerifyRefreshNotDeferred();

        var index = InternalIndexOf(item);
        if (index >= 0) RemoveImpl(item, index);
    }

    private void RemoveImpl(object item, int index)
    {
        if (item == NewItemPlaceholder)
            throw new InvalidOperationException(SR.RemovingPlaceholder);

        BindingOperations.AccessCollection(SourceList,
            () =>
            {
                ProcessPendingChanges();

                // the pending changes may have moved (or even removed) the
                // item.   Verify the index.
                if (index >= InternalCount || !ItemsControl.EqualsEx(item, GetItemAt(index)))
                {
                    index = InternalIndexOf(item);
                    if (index < 0)
                        return;
                }

                // convert the index from "view-relative" to "list-relative"
                var delta = NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning ? 1 : 0;

                var listIndex = index - delta;
                var raiseEvent = SourceList is not INotifyCollectionChanged;

                // remove the item from the list
                try
                {
                    _isRemoving = true;
                    if (UsesLocalArray || IsGrouping)
                    {
                        if (raiseEvent)
                        {
                            listIndex = SourceList.IndexOf(item);
                            SourceList.RemoveAt(listIndex);
                        }
                        else
                        {
                            SourceList.Remove(item);
                        }
                    }
                    else
                    {
                        SourceList.RemoveAt(listIndex);
                    }

                    // if the list doesn't raise CollectionChanged events, fake one
                    if (raiseEvent)
                        ProcessCollectionChanged(new NotifyCollectionChangedEventArgs(
                            NotifyCollectionChangedAction.Remove,
                            item,
                            listIndex));
                }
                finally
                {
                    _isRemoving = false;
                    DoDeferredActions();
                }
            },
            true);
    }


    public void EditItem(object item)
    {
        VerifyRefreshNotDeferred();

        if (item == NewItemPlaceholder)
            throw new ArgumentException(SR.CannotEditPlaceholder, nameof(item));

        if (IsAddingNew)
        {
            if (ItemsControl.EqualsEx(item, _newItem))
                return; // EditItem(newItem) is a no-op

            CommitNew(); // implicitly close a previous AddNew
        }

        CommitEdit(); // implicitly close a previous EditItem transaction

        SetEditItem(item);

        var ieo = item as IEditableObject;
        ieo?.BeginEdit();
    }

    public void CommitEdit()
    {
        if (IsAddingNew)
            throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedDuringTransaction, "CommitEdit",
                "AddNew"));
        VerifyRefreshNotDeferred();

        if (CurrentEditItem == null)
            return;

        var editItem = CurrentEditItem;
        var ieo = CurrentEditItem as IEditableObject;
        SetEditItem(null);

        ieo?.EndEdit();

        // see if the item is entering or leaving the view
        var fromIndex = InternalIndexOf(editItem);
        var wasInView = fromIndex >= 0;
        var isInView = wasInView
            ? PassesFilter(editItem)
            : SourceList.Contains(editItem) && PassesFilter(editItem);

        // editing may change the item's group names (and we can't tell whether
        // it really did).  The best we can do is remove the item and re-insert
        // it.
        if (IsGrouping)
        {
            if (wasInView) RemoveItemFromGroups(editItem);
            if (isInView)
            {
                var lsList = InternalList as LiveShapingList;
                var lsi = lsList?.ItemAt(lsList.IndexOf(editItem));
                AddItemToGroups(editItem, lsi);
            }

            return;
        }

        // the edit may cause the item to move.  If so, report it.
        if (UsesLocalArray)
        {
            var list = InternalList;
            var delta = NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning ? 1 : 0;
            var toIndex = -1;

            if (wasInView)
            {
                if (!isInView)
                {
                    // the item has been effectively removed
                    ProcessCollectionChangedWithAdjustedIndex(
                        new NotifyCollectionChangedEventArgs(
                            NotifyCollectionChangedAction.Remove,
                            editItem,
                            fromIndex),
                        fromIndex, -1);
                }
                else if (ActiveComparer != null)
                {
                    // the item may have moved within the view
                    var localIndex = fromIndex - delta;
                    if (localIndex > 0 && ActiveComparer.Compare(list[localIndex - 1], editItem) > 0)
                    {
                        // the item has moved toward the front of the list
                        toIndex = list.Search(0, localIndex, editItem, ActiveComparer);
                        if (toIndex < 0)
                            toIndex = ~toIndex;
                    }
                    else if (localIndex < list.Count - 1 && ActiveComparer.Compare(editItem, list[localIndex + 1]) > 0)
                    {
                        // the item has moved toward the back of the list
                        toIndex = list.Search(localIndex + 1, list.Count - localIndex - 1, editItem, ActiveComparer);
                        if (toIndex < 0)
                            toIndex = ~toIndex;
                        --toIndex; // because the item is leaving its old position
                    }

                    if (toIndex >= 0)
                        // the item has effectively moved
                        ProcessCollectionChangedWithAdjustedIndex(
                            new NotifyCollectionChangedEventArgs(
                                NotifyCollectionChangedAction.Move,
                                editItem,
                                toIndex + delta, fromIndex),
                            fromIndex, toIndex + delta);
                }
            }
            else if (isInView)
            {
                // the item has effectively been added
                toIndex = AdjustBefore(NotifyCollectionChangedAction.Add, editItem, SourceList.IndexOf(editItem));
                ProcessCollectionChangedWithAdjustedIndex(
                    new NotifyCollectionChangedEventArgs(
                        NotifyCollectionChangedAction.Add,
                        editItem,
                        toIndex + delta),
                    -1, toIndex + delta);
            }
        }
    }

    public void CancelEdit()
    {
        if (IsAddingNew)
            throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedDuringTransaction, "CancelEdit",
                "AddNew"));
        VerifyRefreshNotDeferred();

        if (CurrentEditItem == null)
            return;

        SetEditItem(null);

        if (CurrentEditItem is IEditableObject ieo)
            ieo.CancelEdit();
        else
            throw new InvalidOperationException(SR.CancelEditNotSupported);
    }

    private void ImplicitlyCancelEdit()
    {
        var ieo = CurrentEditItem as IEditableObject;
        SetEditItem(null);

        ieo?.CancelEdit();
    }

    public bool CanCancelEdit => CurrentEditItem is IEditableObject;

    public bool IsEditingItem => CurrentEditItem != null;

    public object CurrentEditItem { get; private set; }

    private void SetEditItem(object item)
    {
        if (!ItemsControl.EqualsEx(item, CurrentEditItem))
        {
            CurrentEditItem = item;

            OnPropertyChanged(nameof(CurrentEditItem));
            OnPropertyChanged(nameof(IsEditingItem));
            OnPropertyChanged(nameof(CanCancelEdit));
            OnPropertyChanged(nameof(CanAddNew));
            OnPropertyChanged(nameof(CanAddNewItem));
            OnPropertyChanged(nameof(CanRemove));
        }
    }


    public bool CanChangeLiveSorting => true;

    public bool CanChangeLiveFiltering => true;

    public bool CanChangeLiveGrouping => true;


    public bool? IsLiveSorting
    {
        get => _isLiveSorting;
        set
        {
            if (value == null)
                throw new ArgumentNullException(nameof(value));

            if (value != _isLiveSorting)
            {
                _isLiveSorting = value;
                RebuildLocalArray();

                OnPropertyChanged(nameof(IsLiveSorting));
            }
        }
    }

    public bool? IsLiveFiltering
    {
        get => _isLiveFiltering;
        set
        {
            if (value == null)
                throw new ArgumentNullException(nameof(value));

            if (value != _isLiveFiltering)
            {
                _isLiveFiltering = value;
                RebuildLocalArray();

                OnPropertyChanged(nameof(IsLiveFiltering));
            }
        }
    }

    public bool? IsLiveGrouping
    {
        get => _isLiveGrouping;
        set
        {
            if (value == null)
                throw new ArgumentNullException(nameof(value));

            if (value != _isLiveGrouping)
            {
                _isLiveGrouping = value;
                RebuildLocalArray();

                OnPropertyChanged(nameof(IsLiveGrouping));
            }
        }
    }

    private bool IsLiveShaping => IsLiveSorting == true || IsLiveFiltering == true || IsLiveGrouping == true;

    public ObservableCollection<string> LiveSortingProperties
    {
        get
        {
            if (_liveSortingProperties == null)
            {
                _liveSortingProperties = new ObservableCollection<string>();
                _liveSortingProperties.CollectionChanged += OnLivePropertyListChanged;
            }

            return _liveSortingProperties;
        }
    }

    public ObservableCollection<string> LiveFilteringProperties
    {
        get
        {
            if (_liveFilteringProperties == null)
            {
                _liveFilteringProperties = new ObservableCollection<string>();
                _liveFilteringProperties.CollectionChanged += OnLivePropertyListChanged;
            }

            return _liveFilteringProperties;
        }
    }

    public ObservableCollection<string> LiveGroupingProperties
    {
        get
        {
            if (_liveGroupingProperties == null)
            {
                _liveGroupingProperties = new ObservableCollection<string>();
                _liveGroupingProperties.CollectionChanged += OnLivePropertyListChanged;
            }

            return _liveGroupingProperties;
        }
    }

    private void OnLivePropertyListChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        if (IsLiveShaping) RebuildLocalArray();
    }

#if LiveShapingInstrumentation
    public void ResetComparisons()
    {
        LiveShapingList lsList = InternalList as LiveShapingList;
        if (lsList != null)
        {
            lsList.ResetComparisons();
        }
    }

    public void ResetCopies()
    {
        LiveShapingList lsList = InternalList as LiveShapingList;
        if (lsList != null)
        {
            lsList.ResetCopies();
        }
    }

    public void ResetAverageCopy()
    {
        LiveShapingList lsList = InternalList as LiveShapingList;
        if (lsList != null)
        {
            lsList.ResetAverageCopy();
        }
    }

    public int GetComparisons()
    {
        LiveShapingList lsList = InternalList as LiveShapingList;
        return (lsList != null) ? lsList.GetComparisons() : 0;
    }

    public int GetCopies()
    {
        LiveShapingList lsList = InternalList as LiveShapingList;
        return (lsList != null) ? lsList.GetCopies() : 0;
    }

    public double GetAverageCopy()
    {
        LiveShapingList lsList = InternalList as LiveShapingList;
        return (lsList != null) ? lsList.GetAverageCopy() : 0.0;
    }

#endif // LiveShapingInstrumentation


    public ReadOnlyCollection<ItemPropertyInfo> ItemProperties => GetItemProperties();


    protected override void OnAllowsCrossThreadChangesChanged()
    {
        if (AllowsCrossThreadChanges)
        {
            BindingOperations.AccessCollection(SourceCollection,
                () =>
                {
                    lock (SyncRoot)
                    {
                        ClearPendingChanges();
                        ShadowCollection = new ArrayList((ICollection)SourceCollection);

                        if (!UsesLocalArray) InternalList = ShadowCollection;
                    }
                },
                false);
        }
        else
        {
            ShadowCollection = null;
            if (!UsesLocalArray) InternalList = SourceList;
        }
    }

    [Obsolete("Replaced by OnAllowsCrossThreadChangesChanged")]
    protected override void OnBeginChangeLogging(NotifyCollectionChangedEventArgs args)
    {
    }

    protected override void ProcessCollectionChanged(NotifyCollectionChangedEventArgs args)
    {
        ArgumentNullException.ThrowIfNull(args);

        ValidateCollectionChangedEventArgs(args);

        // adding or replacing an item can change CanAddNew, by providing a
        // non-null representative
        if (!_isItemConstructorValid)
            switch (args.Action)
            {
                case NotifyCollectionChangedAction.Reset:
                case NotifyCollectionChangedAction.Add:
                case NotifyCollectionChangedAction.Replace:
                    OnPropertyChanged(nameof(CanAddNew));
                    break;
            }

        var adjustedOldIndex = -1;
        var adjustedNewIndex = -1;

        // apply the change to the shadow copy
        if (AllowsCrossThreadChanges)
            if (args.Action != NotifyCollectionChangedAction.Reset)
            {
                if ((args.Action != NotifyCollectionChangedAction.Remove && args.NewStartingIndex < 0)
                    || (args.Action != NotifyCollectionChangedAction.Add && args.OldStartingIndex < 0))
                {
                    Debug.Fail("Cannot update collection view from outside UIContext without index in event args");
                    return; // support cross-thread changes from all collections
                }

                AdjustShadowCopy(args);
            }

        // If the Action is Reset then we do a Refresh.
        if (args.Action == NotifyCollectionChangedAction.Reset)
        {
            // implicitly cancel EditItem transactions
            if (IsEditingItem) ImplicitlyCancelEdit();

            // adjust AddNew transactions, depending on whether the new item
            // survived the Reset
            if (IsAddingNew)
            {
                _newItemIndex = SourceList.IndexOf(_newItem);
                if (_newItemIndex < 0) EndAddNew(true);
            }

            RefreshOrDefer();
            return; // the Refresh raises collection change event, so there's nothing left to do
        }

        if (args.Action == NotifyCollectionChangedAction.Add && _newItemIndex == -2)
        {
            // The Add event came from AddNew.
            BeginAddNew(args.NewItems[0], args.NewStartingIndex);
            return;
        }

        // If the Action is one that can be expected to have a valid NewItems[0] and NewStartingIndex then
        // adjust the index for filtering and sorting.
        if (args.Action != NotifyCollectionChangedAction.Remove)
            adjustedNewIndex = AdjustBefore(NotifyCollectionChangedAction.Add, args.NewItems[0], args.NewStartingIndex);

        // If the Action is one that can be expected to have a valid OldItems[0] and OldStartingIndex then
        // adjust the index for filtering and sorting.
        if (args.Action != NotifyCollectionChangedAction.Add)
        {
            adjustedOldIndex = AdjustBefore(NotifyCollectionChangedAction.Remove, args.OldItems[0],
                args.OldStartingIndex);

            // the new index needs further adjustment if the action removes (or moves)
            // something before it
            if (UsesLocalArray && adjustedOldIndex >= 0 && adjustedOldIndex < adjustedNewIndex) --adjustedNewIndex;
        }

        // handle interaction with AddNew and EditItem
        switch (args.Action)
        {
            case NotifyCollectionChangedAction.Add:
                if (IsAddingNew && args.NewStartingIndex <= _newItemIndex) ++_newItemIndex;
                break;

            case NotifyCollectionChangedAction.Remove:
                if (IsAddingNew && args.OldStartingIndex < _newItemIndex) --_newItemIndex;

                // implicitly cancel AddNew and/or EditItem transactions if the relevant item is removed
                var item = args.OldItems[0];

                if (item == CurrentEditItem)
                    ImplicitlyCancelEdit();
                else if (item == CurrentAddItem) EndAddNew(true);
                break;

            case NotifyCollectionChangedAction.Move:
                if (IsAddingNew)
                {
                    if (args.OldStartingIndex == _newItemIndex)
                        _newItemIndex = args.NewStartingIndex;
                    else if (args.OldStartingIndex < _newItemIndex && _newItemIndex <= args.NewStartingIndex)
                        --_newItemIndex;
                    else if (args.NewStartingIndex <= _newItemIndex && _newItemIndex < args.OldStartingIndex)
                        ++_newItemIndex;
                }

                if (ActiveComparer != null && adjustedOldIndex == adjustedNewIndex)
                    // when we're sorting, ignore Move from the underlying collection -
                    // the position is irrelevant
                    return;
                break;
        }

        ProcessCollectionChangedWithAdjustedIndex(args, adjustedOldIndex, adjustedNewIndex);
    }

    private void ProcessCollectionChangedWithAdjustedIndex(NotifyCollectionChangedEventArgs args, int adjustedOldIndex,
        int adjustedNewIndex)
    {
        // Finding out the effective Action after filtering and sorting.
        //
        var effectiveAction = args.Action;
        if (adjustedOldIndex == adjustedNewIndex && adjustedOldIndex >= 0)
        {
            effectiveAction = NotifyCollectionChangedAction.Replace;
        }
        else if (adjustedOldIndex == -1) // old index is unknown
        {
            // we weren't told the old index, but it may have been in the view.
            if (adjustedNewIndex < 0)
                // The new item will not be in the filtered view,
                // so an Add is a no-op and anything else is a Remove.
                if (args.Action != NotifyCollectionChangedAction.Add)
                    effectiveAction = NotifyCollectionChangedAction.Remove;
        }
        else if (adjustedOldIndex < -1) // old item is known to be NOT in filtered view
        {
            if (adjustedNewIndex >= 0)
                // item changes from filtered to unfiltered - effectively it's an Add
                effectiveAction = NotifyCollectionChangedAction.Add;
            else if (effectiveAction == NotifyCollectionChangedAction.Move)
                // filtered item has moved - nothing to do
                return;
            // otherwise since the old item wasn't in the filtered view, and the new
            // item would not be in the filtered view, this is a no-op.
            // (Except that we may have to remove an entry from the internal
            // live-filtered list.)
        }
        else // old item was in view
        {
            if (adjustedNewIndex < 0)
                effectiveAction = NotifyCollectionChangedAction.Remove;
            else
                effectiveAction = NotifyCollectionChangedAction.Move;
        }

        var delta = IsGrouping ? 0 :
            NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning ? IsAddingNew ? 2 : 1 : 0;

        var originalCurrentPosition = CurrentPosition;
        var oldCurrentPosition = CurrentPosition;
        var oldCurrentItem = CurrentItem;
        var oldIsCurrentAfterLast = IsCurrentAfterLast;
        var oldIsCurrentBeforeFirst = IsCurrentBeforeFirst;

        var oldItem = args.OldItems != null && args.OldItems.Count > 0 ? args.OldItems[0] : null;
        var newItem = args.NewItems != null && args.NewItems.Count > 0 ? args.NewItems[0] : null;

        var lsList = InternalList as LiveShapingList;
        LiveShapingItem lsi;

        // in the case of a replace that has a new adjustedPosition
        // (likely caused by sorting), the only way to effectively communicate
        // this change is through raising Remove followed by Insert.
        NotifyCollectionChangedEventArgs args2 = null;

        switch (effectiveAction)
        {
            case NotifyCollectionChangedAction.Add:
                // when adding a filtered item, all we need to do is enroll it
                // for live filtering
                if (adjustedNewIndex == -2)
                {
                    if (lsList != null && IsLiveFiltering == true) lsList.AddFilteredItem(newItem);
                    return;
                }

                // insert into private view
                // (unless it's a special item - placeholder or new item)
                var isSpecialItem = newItem == NewItemPlaceholder ||
                                    (IsAddingNew && ItemsControl.EqualsEx(_newItem, newItem));
                if (UsesLocalArray && !isSpecialItem) InternalList.Insert(adjustedNewIndex - delta, newItem);

                if (!IsGrouping)
                {
                    AdjustCurrencyForAdd(adjustedNewIndex);
                    args = new NotifyCollectionChangedEventArgs(effectiveAction, newItem, adjustedNewIndex);
                }
                else
                {
                    lsi = lsList == null || isSpecialItem ? null : lsList.ItemAt(adjustedNewIndex - delta);
                    AddItemToGroups(newItem, lsi);
                }

                break;

            case NotifyCollectionChangedAction.Remove:
                // when removing a filtered item, all we need do is remove it from
                // live filtering
                if (adjustedOldIndex == -2)
                {
                    if (lsList != null && IsLiveFiltering == true) lsList.RemoveFilteredItem(oldItem);
                    return;
                }

                // remove from private view, unless it's not there to start with
                // (e.g. when CommitNew is applied to an item that fails the filter)
                if (UsesLocalArray)
                {
                    var localOldIndex = adjustedOldIndex - delta;

                    if (localOldIndex < InternalList.Count &&
                        ItemsControl.EqualsEx(ItemFrom(InternalList[localOldIndex]), oldItem))
                        InternalList.RemoveAt(localOldIndex);
                }

                if (!IsGrouping)
                {
                    AdjustCurrencyForRemove(adjustedOldIndex);
                    args = new NotifyCollectionChangedEventArgs(effectiveAction, args.OldItems[0], adjustedOldIndex);
                }
                else
                {
                    RemoveItemFromGroups(oldItem);
                }

                break;

            case NotifyCollectionChangedAction.Replace:
                // when replacing a filtered item, all we need do is update
                // the live filtering list
                if (adjustedOldIndex == -2)
                {
                    if (lsList != null && IsLiveFiltering == true) lsList.ReplaceFilteredItem(oldItem, newItem);
                    return;
                }

                // replace item in private view
                if (UsesLocalArray) InternalList[adjustedOldIndex - delta] = newItem;

                if (!IsGrouping)
                {
                    AdjustCurrencyForReplace(adjustedOldIndex);
                    args = new NotifyCollectionChangedEventArgs(effectiveAction, args.NewItems[0], args.OldItems[0],
                        adjustedOldIndex);
                }
                else
                {
                    lsi = lsList?.ItemAt(adjustedNewIndex - delta);
                    RemoveItemFromGroups(oldItem);
                    AddItemToGroups(newItem, lsi);
                }

                break;

            case NotifyCollectionChangedAction.Move:
                // move within private view

                var simpleMove = ItemsControl.EqualsEx(oldItem, newItem);

                if (UsesLocalArray && (lsList == null || !lsList.IsRestoringLiveSorting))
                {
                    var localOldIndex = adjustedOldIndex - delta;
                    var localNewIndex = adjustedNewIndex - delta;

                    // move the item to its new position, except in special cases
                    if (localOldIndex < InternalList.Count &&
                        ItemsControl.EqualsEx(InternalList[localOldIndex], oldItem))
                    {
                        if (NewItemPlaceholder != newItem)
                        {
                            // normal case - just move, and possibly replace
                            InternalList.Move(localOldIndex, localNewIndex);

                            if (!simpleMove) InternalList[localNewIndex] = newItem;
                        }
                        else
                        {
                            // moving the placeholder - just remove it
                            InternalList.RemoveAt(localOldIndex);
                        }
                    }
                    else
                    {
                        if (NewItemPlaceholder != newItem)
                            // old item wasn't present - just insert
                            // (this happens when the item is the object of CommitNew)
                            InternalList.Insert(localNewIndex, newItem);
                        // the remaining case - old item absent, new item is placeholder -
                        // is a no-op
                    }
                }

                if (!IsGrouping)
                {
                    AdjustCurrencyForMove(adjustedOldIndex, adjustedNewIndex);

                    if (simpleMove)
                    {
                        // simple move
                        args = new NotifyCollectionChangedEventArgs(effectiveAction, args.OldItems[0], adjustedNewIndex,
                            adjustedOldIndex);
                    }
                    else
                    {
                        // move/replace
                        args2 = new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, args.NewItems,
                            adjustedNewIndex);
                        args = new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, args.OldItems,
                            adjustedOldIndex);
                    }
                }
                else
                {
                    lsi = lsList?.ItemAt(adjustedNewIndex);
                    if (simpleMove)
                    {
                        // simple move
                        MoveItemWithinGroups(oldItem, lsi, adjustedOldIndex, adjustedNewIndex);
                    }
                    else
                    {
                        // move/replace
                        RemoveItemFromGroups(oldItem);
                        AddItemToGroups(newItem, lsi);
                    }
                }

                break;
            default:
                Invariant.Assert(false, SR.Format(SR.UnexpectedCollectionChangeAction, effectiveAction));
                break;
        }

        // remember whether scalar properties of the view have changed.
        // They may change again during the collection change event, so we
        // need to do the test before raising that event.
        var afterLastHasChanged = IsCurrentAfterLast != oldIsCurrentAfterLast;
        var beforeFirstHasChanged = IsCurrentBeforeFirst != oldIsCurrentBeforeFirst;
        var currentPositionHasChanged = CurrentPosition != oldCurrentPosition;
        var currentItemHasChanged = CurrentItem != oldCurrentItem;

        // take a new snapshot of the scalar properties, so that we can detect
        // changes made during the collection change event
        oldIsCurrentAfterLast = IsCurrentAfterLast;
        oldIsCurrentBeforeFirst = IsCurrentBeforeFirst;
        oldCurrentPosition = CurrentPosition;
        oldCurrentItem = CurrentItem;

        // base class will raise an event to our listeners
        if (!IsGrouping)
        {
            // we've already returned if (args.Action == NotifyCollectionChangedAction.Reset) above
            OnCollectionChanged(args);
            if (args2 != null)
                OnCollectionChanged(args2);

            // Any scalar properties that changed don't need a further notification,
            // but do need a new snapshot
            if (IsCurrentAfterLast != oldIsCurrentAfterLast)
            {
                afterLastHasChanged = false;
                oldIsCurrentAfterLast = IsCurrentAfterLast;
            }

            if (IsCurrentBeforeFirst != oldIsCurrentBeforeFirst)
            {
                beforeFirstHasChanged = false;
                oldIsCurrentBeforeFirst = IsCurrentBeforeFirst;
            }

            if (CurrentPosition != oldCurrentPosition)
            {
                currentPositionHasChanged = false;
                oldCurrentPosition = CurrentPosition;
            }

            if (CurrentItem != oldCurrentItem)
            {
                currentItemHasChanged = false;
                oldCurrentItem = CurrentItem;
            }
        }

        // currency has to change after firing the deletion event,
        // so event handlers have the right picture
        if (_currentElementWasRemoved)
        {
            MoveCurrencyOffDeletedElement(originalCurrentPosition);

            // changes to the scalar properties need notification
            afterLastHasChanged = afterLastHasChanged || IsCurrentAfterLast != oldIsCurrentAfterLast;
            beforeFirstHasChanged = beforeFirstHasChanged || IsCurrentBeforeFirst != oldIsCurrentBeforeFirst;
            currentPositionHasChanged = currentPositionHasChanged || CurrentPosition != oldCurrentPosition;
            currentItemHasChanged = currentItemHasChanged || CurrentItem != oldCurrentItem;
        }

        // notify that the properties have changed.  We may end up doing
        // double notification for properties that change during the collection
        // change event, but that's not harmful.  Detecting the double change
        // is more trouble than it's worth.
        if (afterLastHasChanged)
            OnPropertyChanged(IsCurrentAfterLastPropertyName);

        if (beforeFirstHasChanged)
            OnPropertyChanged(IsCurrentBeforeFirstPropertyName);

        if (currentPositionHasChanged)
            OnPropertyChanged(CurrentPositionPropertyName);

        if (currentItemHasChanged)
            OnPropertyChanged(CurrentItemPropertyName);
    }

    protected int InternalIndexOf(object item)
    {
        if (IsGrouping) return _group.LeafIndexOf(item);

        if (item == NewItemPlaceholder)
            switch (NewItemPlaceholderPosition)
            {
                case NewItemPlaceholderPosition.None:
                    return -1;

                case NewItemPlaceholderPosition.AtBeginning:
                    return 0;

                case NewItemPlaceholderPosition.AtEnd:
                    return InternalCount - 1;
            }
        else if (IsAddingNew && ItemsControl.EqualsEx(item, _newItem))
            switch (NewItemPlaceholderPosition)
            {
                case NewItemPlaceholderPosition.None:
                    if (UsesLocalArray) return InternalCount - 1;
                    break;

                case NewItemPlaceholderPosition.AtBeginning:
                    return 1;

                case NewItemPlaceholderPosition.AtEnd:
                    return InternalCount - 2;
            }

        var index = InternalList.IndexOf(item);

        if (NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning && index >= 0)
            index += IsAddingNew ? 2 : 1;

        return index;
    }

    protected object InternalItemAt(int index)
    {
        if (IsGrouping) return _group.LeafAt(index);

        switch (NewItemPlaceholderPosition)
        {
            case NewItemPlaceholderPosition.None:
                if (IsAddingNew && UsesLocalArray)
                    if (index == InternalCount - 1)
                        return _newItem;
                break;

            case NewItemPlaceholderPosition.AtBeginning:
                if (index == 0)
                    return NewItemPlaceholder;
                --index;

                if (IsAddingNew)
                {
                    if (index == 0)
                        return _newItem;

                    if (UsesLocalArray || index <= _newItemIndex) --index;
                }

                break;

            case NewItemPlaceholderPosition.AtEnd:
                if (index == InternalCount - 1)
                    return NewItemPlaceholder;
                if (IsAddingNew)
                {
                    if (index == InternalCount - 2)
                        return _newItem;
                    if (!UsesLocalArray && index >= _newItemIndex)
                        ++index;
                }

                break;
        }

        return InternalList[index];
    }

    protected bool InternalContains(object item)
    {
        if (item == NewItemPlaceholder)
            return NewItemPlaceholderPosition != NewItemPlaceholderPosition.None;

        return !IsGrouping ? InternalList.Contains(item) : _group.LeafIndexOf(item) >= 0;
    }

    protected IEnumerator InternalGetEnumerator()
    {
        if (!IsGrouping)
            return new PlaceholderAwareEnumerator(this, InternalList.GetEnumerator(), NewItemPlaceholderPosition,
                _newItem);

        return _group.GetLeafEnumerator();
    }

    protected bool UsesLocalArray =>
        ActiveComparer != null || ActiveFilter != null || (IsGrouping && IsLiveGrouping == true);

    protected IList InternalList { get; private set; }

    protected IComparer ActiveComparer { get; set; }

    protected Predicate<object> ActiveFilter { get; set; }

    protected bool IsGrouping { get; private set; }

    protected int InternalCount
    {
        get
        {
            if (IsGrouping)
                return _group.ItemCount;

            var delta = NewItemPlaceholderPosition == NewItemPlaceholderPosition.None ? 0 : 1;
            if (UsesLocalArray && IsAddingNew)
                ++delta;

            return delta + InternalList.Count;
        }
    }


    internal ArrayList ShadowCollection { get; set; }

    // why not protected? -> Need to rethink extensibility of ListCollView
    // Adjust the ShadowCopy so that it accurately reflects the state of the
    // Data Collection immediately after the CollectionChangeEvent
    internal void AdjustShadowCopy(NotifyCollectionChangedEventArgs e)
    {
        int tempIndex;

        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add:
                if (e.NewStartingIndex > _unknownIndex)
                    ShadowCollection.Insert(e.NewStartingIndex, e.NewItems[0]);
                else
                    ShadowCollection.Add(e.NewItems[0]);
                break;
            case NotifyCollectionChangedAction.Remove:
                if (e.OldStartingIndex > _unknownIndex)
                    ShadowCollection.RemoveAt(e.OldStartingIndex);
                else
                    ShadowCollection.Remove(e.OldItems[0]);
                break;
            case NotifyCollectionChangedAction.Replace:
                if (e.OldStartingIndex > _unknownIndex)
                {
                    ShadowCollection[e.OldStartingIndex] = e.NewItems[0];
                }
                else
                {
                    // allow the ShadowCollection to throw the IndexOutOfRangeException
                    // if the item is not found.
                    tempIndex = ShadowCollection.IndexOf(e.OldItems[0]);
                    ShadowCollection[tempIndex] = e.NewItems[0];
                }

                break;
            case NotifyCollectionChangedAction.Move:
                tempIndex = e.OldStartingIndex;
                if (tempIndex < 0) tempIndex = ShadowCollection.IndexOf(e.NewItems[0]);
                ShadowCollection.RemoveAt(tempIndex);
                ShadowCollection.Insert(e.NewStartingIndex, e.NewItems[0]);
                break;

            default:
                throw new NotSupportedException(SR.Format(SR.UnexpectedCollectionChangeAction, e.Action));
        }
    }

    // returns true if this ListCollectionView has sort descriptions,
    // without tripping off lazy creation of .SortDescriptions collection
    internal bool HasSortDescriptions => _sort != null && _sort.Count > 0;

    // return an appropriate comparer.   Common logic used by ListCollectionView
    // and by CollectionViewGroupInternal.
    internal static IComparer PrepareComparer(IComparer customSort, SortDescriptionCollection sort,
        Func<object, CollectionView> lazyGetCollectionView, object state)
    {
        if (customSort != null) return customSort;

        if (sort != null && sort.Count > 0)
        {
            var view = lazyGetCollectionView(state);
            Debug.Assert(view != null, "lazyGetCollectionView should not return null");

            if (view.SourceCollection != null)
            {
                var xmlComparer = SystemXmlHelper.PrepareXmlComparer(view.SourceCollection, sort, view.Culture);
                if (xmlComparer != null) return xmlComparer;
            }

            return new SortFieldComparer(sort, view.Culture);
        }

        return null;
    }


    // true if CurrentPosition points to item within view
    private bool IsCurrentInView => 0 <= CurrentPosition && CurrentPosition < InternalCount;

    // can the group name(s) for an item change after we've grouped the item?
    private bool CanGroupNamesChange =>
        // There's no way we can deduce this - the app has to tell us.
        // If this is true, removing a grouped item is quite difficult.
        // We cannot rely on its group names to tell us which group we inserted
        // it into (they may have been different at insertion time), so we
        // have to do a linear search.
        true;

    private IList SourceList => SourceCollection as IList;


    private void ValidateCollectionChangedEventArgs(NotifyCollectionChangedEventArgs e)
    {
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add:
                if (e.NewItems.Count != 1)
                    throw new NotSupportedException(SR.RangeActionsNotSupported);
                break;

            case NotifyCollectionChangedAction.Remove:
                if (e.OldItems.Count != 1)
                    throw new NotSupportedException(SR.RangeActionsNotSupported);
                break;

            case NotifyCollectionChangedAction.Replace:
                if (e.NewItems.Count != 1 || e.OldItems.Count != 1)
                    throw new NotSupportedException(SR.RangeActionsNotSupported);
                break;

            case NotifyCollectionChangedAction.Move:
                if (e.NewItems.Count != 1)
                    throw new NotSupportedException(SR.RangeActionsNotSupported);
                if (e.NewStartingIndex < 0)
                    throw new InvalidOperationException(SR.CannotMoveToUnknownPosition);
                break;

            case NotifyCollectionChangedAction.Reset:
                break;

            default:
                throw new NotSupportedException(SR.Format(SR.UnexpectedCollectionChangeAction, e.Action));
        }
    }


    private void PrepareLocalArray()
    {
        PrepareShaping();

        if (InternalList is LiveShapingList lsList)
        {
            lsList.LiveShapingDirty -= OnLiveShapingDirty;
            lsList.Clear();
        }

        var list = AllowsCrossThreadChanges ? ShadowCollection : SourceCollection as IList;

        if (!UsesLocalArray)
        {
            // if there's no sort/filter, just use the collection's array
            InternalList = list;
        }
        else
        {
            // otherwise use a private copy - either a simple list or a LiveShapingList
            var size = list.Count;
            var localList = IsLiveShaping
                ? new LiveShapingList(this, GetLiveShapingFlags(), ActiveComparer)
                : (IList)new ArrayList(size);
            lsList = localList as LiveShapingList;

            lsList?.LiveShapingDirty += OnLiveShapingDirty;

            // filter the collection's array into the local array
            for (var k = 0; k < size; ++k)
            {
                if (IsAddingNew && k == _newItemIndex)
                    continue; // the AddNew item is held separately

                var item = list[k];
                if (ActiveFilter == null || ActiveFilter(item))
                    localList.Add(item);
                else if (IsLiveFiltering == true) lsList.AddFilteredItem(item);
            }

            // sort the local array
            if (ActiveComparer != null) localList.Sort(ActiveComparer);

            InternalList = localList;
        }

        PrepareGroups();
    }

    private void OnLiveShapingDirty(object sender, EventArgs e)
    {
        IsLiveShapingDirty = true;
    }

    // rebuild the local array, called when a live-shaping property changes
    private void RebuildLocalArray()
    {
        if (IsRefreshDeferred)
            RefreshOrDefer();
        else
            PrepareLocalArray();
    }

    private void MoveCurrencyOffDeletedElement(int oldCurrentPosition)
    {
        var lastPosition = InternalCount - 1; // OK if last is -1
        // if position falls beyond last position, move back to last position
        var newPosition = oldCurrentPosition < lastPosition ? oldCurrentPosition : lastPosition;

        // reset this to false before raising events to avoid problems in re-entrancy
        _currentElementWasRemoved = false;

        OnCurrentChanging();

        if (newPosition < 0)
            SetCurrent(null, newPosition);
        else
            SetCurrent(InternalItemAt(newPosition), newPosition);

        OnCurrentChanged();
    }

    // Convert the collection's index to an index into the view.
    // Return -1 if the index is unknown or moot (Reset events).
    // Return -2 if the event doesn't apply to this view.
    private int AdjustBefore(NotifyCollectionChangedAction action, object item, int index)
    {
        // index is not relevant to Reset events
        if (action == NotifyCollectionChangedAction.Reset)
            return -1;

        if (item == NewItemPlaceholder)
            return NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning
                ? 0
                : InternalCount - 1;

        if (IsAddingNew && NewItemPlaceholderPosition != NewItemPlaceholderPosition.None &&
            ItemsControl.EqualsEx(item, _newItem))
            // we should only get here when removing the AddNew item - i.e. from CancelNew -
            // and only when the placeholder is active.
            // In that case the item's index in the view is 1 when the placeholder
            // is AtBeginning, and just before the placeholder when it's AtEnd.
            // The numerical value for the latter case dependds on whether there's
            // a sort/filter or not, i.e. whether we're using a local array.  That's
            // because the item has already been removed from the collection, but
            // not from the local array.  (DDB 201860)
            return NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning
                ? 1
                : UsesLocalArray
                    ? InternalCount - 2
                    : index;

        var delta = IsGrouping
            ? 0
            : NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning
                ? IsAddingNew ? 2 : 1
                : 0;
        var ilFull = (AllowsCrossThreadChanges ? ShadowCollection : SourceCollection) as IList;

        // validate input
        if (index < -1 || index > ilFull.Count)
            throw new InvalidOperationException(SR.Format(SR.CollectionChangeIndexOutOfRange, index, ilFull.Count));

        if (action == NotifyCollectionChangedAction.Add)
        {
            if (index >= 0)
            {
                if (!ItemsControl.EqualsEx(item, ilFull[index]))
                    throw new InvalidOperationException(SR.Format(SR.AddedItemNotAtIndex, index));
            }
            else
            {
                // event didn't specify index - determine it the hard way
                index = ilFull.IndexOf(item);
                if (index < 0)
                    throw new InvalidOperationException(SR.AddedItemNotInCollection);
            }
        }

        // if there's no sort or filter, use the index into the full array
        if (!UsesLocalArray)
        {
            if (IsAddingNew)
                if (NewItemPlaceholderPosition != NewItemPlaceholderPosition.None &&
                    index > _newItemIndex)
                    --index; // the new item has been artificially moved elsewhere

            return index < 0 ? index : index + delta;
        }

        if (action == NotifyCollectionChangedAction.Add)
        {
            // if the item isn't in the filter, return -2
            if (!PassesFilter(item))
                return -2;

            // search the local array
            if (!UsesLocalArray)
            {
                index = -1;
            }
            else if (ActiveComparer != null)
            {
                // if there's a sort order, use binary search
                index = InternalList.Search(item, ActiveComparer);
                if (index < 0)
                    index = ~index;
            }
            else
            {
                // otherwise, do a linear search
                index = MatchingSearch(item, index, ilFull, InternalList);
            }
        }
        else if (action == NotifyCollectionChangedAction.Remove)
        {
            if (!IsAddingNew || item != _newItem)
            {
                // a deleted item should already be in the local array
                index = InternalList.IndexOf(item);

                // but may not be, if it was already filtered out (can't use
                // PassesFilter here, because the item could have changed
                // while it was out of our sight)
                if (index < 0)
                    return -2;
            }
            else
            {
                // the new item is in a special position
                switch (NewItemPlaceholderPosition)
                {
                    case NewItemPlaceholderPosition.None:
                        return InternalCount - 1;
                    case NewItemPlaceholderPosition.AtBeginning:
                        return 1;
                    case NewItemPlaceholderPosition.AtEnd:
                        return InternalCount - 2;
                }
            }
        }
        else
        {
            index = -1;
        }

        return index < 0 ? index : index + delta;
    }

    private int MatchingSearch(object item, int index, IList ilFull, IList ilPartial)
    {
        // do a linear search of the full array, advancing
        // localIndex past elements that appear in the local array,
        // until either (a) reaching the position of the item in the
        // full array, or (b) falling off the end of the local array.
        // localIndex is now the desired index.
        // One small wrinkle:  we have to ignore the target item in
        // the local array (this arises in a Move event).
        int fullIndex = 0, localIndex = 0;

        while (fullIndex < index && localIndex < InternalList.Count)
            if (ItemsControl.EqualsEx(ilFull[fullIndex], ilPartial[localIndex]))
            {
                // match - current item passes filter.  Skip it.
                ++fullIndex;
                ++localIndex;
            }
            else if (ItemsControl.EqualsEx(item, ilPartial[localIndex]))
            {
                // skip over an unmatched copy of the target item
                // (this arises in a Move event)
                ++localIndex;
            }
            else
            {
                // no match - current item fails filter.  Ignore it.
                ++fullIndex;
            }

        return localIndex;
    }

    // fix up CurrentPosition and CurrentItem after a collection change
    private void AdjustCurrencyForAdd(int index)
    {
        if (InternalCount == 1)
        {
            // added first item; set current at BeforeFirst
            SetCurrent(null, -1);
        }
        else if (index <= CurrentPosition) // adjust current index if insertion is earlier
        {
            var newPosition = CurrentPosition + 1;
            if (newPosition < InternalCount)
                // CurrentItem might be out of sync if underlying list is not INCC
                // or if this Add is the result of a Replace (Rem + Add)
                SetCurrent(GetItemAt(newPosition), newPosition);
            else
                SetCurrent(null, InternalCount);
        }
    }

    // fix up CurrentPosition and CurrentItem after a collection change
    private void AdjustCurrencyForRemove(int index)
    {
        // adjust current index if deletion is earlier
        if (index < CurrentPosition)
            SetCurrent(CurrentItem, CurrentPosition - 1);
        // remember to move currency off the deleted element
        else if (index == CurrentPosition) _currentElementWasRemoved = true;
    }

    // fix up CurrentPosition and CurrentItem after a collection change
    private void AdjustCurrencyForMove(int oldIndex, int newIndex)
    {
        if (oldIndex == CurrentPosition)
            // moving the current item - currency moves with the item (bug 1942184)
            SetCurrent(GetItemAt(newIndex), newIndex);
        else if (oldIndex < CurrentPosition && CurrentPosition <= newIndex)
            // moving an item from before current position to after -
            // current item shifts back one position
            SetCurrent(CurrentItem, CurrentPosition - 1);
        else if (newIndex <= CurrentPosition && CurrentPosition < oldIndex)
            // moving an item from after current position to before -
            // current item shifts ahead one position
            SetCurrent(CurrentItem, CurrentPosition + 1);
        // else no change necessary
    }

    // fix up CurrentPosition and CurrentItem after a collection change
    private void AdjustCurrencyForReplace(int index)
    {
        // remember to move currency off the deleted element
        if (index == CurrentPosition) _currentElementWasRemoved = true;
    }

    // build the shaping information from the relevant properties
    private void PrepareShaping()
    {
        // sort:  prepare the comparer
        ActiveComparer = PrepareComparer(_customSort, _sort, static state => (ListCollectionView)state, this);

        // filter:  prepare the Predicate<object> filter
        ActiveFilter = Filter;

        // group : prepare the group descriptions

        // discard old groups
        _group.Clear();

        // initialize the synthetic top level group
        _group.Initialize();

        IsGrouping = _group.GroupBy != null;
    }

    // set new SortDescription collection; rehook collection change notification handler
    private void SetSortDescriptions(SortDescriptionCollection descriptions)
    {
        if (_sort != null) ((INotifyCollectionChanged)_sort).CollectionChanged -= SortDescriptionsChanged;

        _sort = descriptions;

        if (_sort != null)
        {
            Invariant.Assert(_sort.Count == 0, "must be empty SortDescription collection");
            ((INotifyCollectionChanged)_sort).CollectionChanged += SortDescriptionsChanged;
        }
    }

    // SortDescription was added/removed, refresh CollectionView
    private void SortDescriptionsChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        if (IsAddingNew || IsEditingItem)
            throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedDuringAddOrEdit, "Sorting"));

        // adding to SortDescriptions overrides custom sort
        if (_sort.Count > 0) _customSort = null;

        RefreshOrDefer();
    }


    // divide the data items into groups
    private void PrepareGroups()
    {
        // if there's no grouping, there's nothing to do
        if (!IsGrouping)
            return;

        // reset the grouping comparer
        var comparer = ActiveComparer;
        if (comparer != null)
        {
            _group.ActiveComparer = comparer;
        }
        else
        {
            if (_group.ActiveComparer is CollectionViewGroupInternal.IListComparer ilc)
                ilc.ResetList(InternalList);
            else
                _group.ActiveComparer = new CollectionViewGroupInternal.IListComparer(InternalList);
        }

        // loop through the sorted/filtered list of items, dividing them
        // into groups (with special cases for placeholder and new item)
        if (NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning)
        {
            _group.InsertSpecialItem(0, NewItemPlaceholder, true /*loading*/);
            if (IsAddingNew) _group.InsertSpecialItem(1, _newItem, true /*loading*/);
        }

        var isLiveGrouping = IsLiveGrouping == true;
        var lsList = InternalList as LiveShapingList;

        for (int k = 0, n = InternalList.Count; k < n; ++k)
        {
            var item = InternalList[k];
            var lsi = lsList?.ItemAt(k);

            if (!IsAddingNew || !ItemsControl.EqualsEx(_newItem, item))
                _group.AddToSubgroups(item, lsi, true /*loading*/);
        }

        if (IsAddingNew && NewItemPlaceholderPosition != NewItemPlaceholderPosition.AtBeginning)
            _group.InsertSpecialItem(_group.Items.Count, _newItem, true /*loading*/);
        if (NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtEnd)
            _group.InsertSpecialItem(_group.Items.Count, NewItemPlaceholder, true /*loading*/);
    }


    // For the Group to report collection changed
    private void OnGroupChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Add)
            AdjustCurrencyForAdd(e.NewStartingIndex);
        else if (e.Action == NotifyCollectionChangedAction.Remove) AdjustCurrencyForRemove(e.OldStartingIndex);
        OnCollectionChanged(e);
    }

    // The GroupDescriptions collection changed
    private void OnGroupByChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        if (IsAddingNew || IsEditingItem)
            throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedDuringAddOrEdit, "Grouping"));

        // This is a huge change.  Just refresh the view.
        RefreshOrDefer();
    }

    // A group description for one of the subgroups changed
    private void OnGroupDescriptionChanged(object sender, EventArgs e)
    {
        if (IsAddingNew || IsEditingItem)
            throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedDuringAddOrEdit, "Grouping"));

        // This is a huge change.  Just refresh the view.
        RefreshOrDefer();
    }

    // An item was inserted into the collection.  Update the groups.
    private void AddItemToGroups(object item, LiveShapingItem lsi)
    {
        if (IsAddingNew && item == _newItem)
        {
            var index = NewItemPlaceholderPosition switch
            {
                NewItemPlaceholderPosition.AtBeginning => 1,
                NewItemPlaceholderPosition.AtEnd => _group.Items.Count - 1,
                _ => _group.Items.Count
            };
            _group.InsertSpecialItem(index, item, false /*loading*/);
        }
        else
        {
            _group.AddToSubgroups(item, lsi, false /*loading*/);
        }
    }

    // An item was removed from the collection.  Update the groups.
    private void RemoveItemFromGroups(object item)
    {
        if (CanGroupNamesChange || _group.RemoveFromSubgroups(item))
            // the item didn't appear where we expected it to.
            _group.RemoveItemFromSubgroupsByExhaustiveSearch(item);
    }

    // An item has moved.  Update the groups
    private void MoveItemWithinGroups(object item, LiveShapingItem lsi, int oldIndex, int newIndex)
    {
        _group.MoveWithinSubgroups(item, lsi, InternalList, oldIndex, newIndex);
    }


    private const double LiveSortingDensityThreshold = 0.8;

    private LiveShapingFlags GetLiveShapingFlags()
    {
        LiveShapingFlags result = 0;

        if (IsLiveSorting == true)
            result |= LiveShapingFlags.Sorting;
        if (IsLiveFiltering == true)
            result |= LiveShapingFlags.Filtering;
        if (IsLiveGrouping == true)
            result |= LiveShapingFlags.Grouping;

        return result;
    }

    internal void RestoreLiveShaping()
    {
        if (InternalList is not LiveShapingList list)
            return;


        // restore sorting
        if (ActiveComparer != null)
        {
            var dirtyDensity = (double)list.SortDirtyItems.Count / (list.Count + 1);
            if (dirtyDensity < LiveSortingDensityThreshold)
                // when few elements are dirty, restore them one-by-one
                foreach (var lsi in list.SortDirtyItems)
                {
                    if (!lsi.IsSortDirty || lsi.IsDeleted || !lsi.ForwardChanges)
                        continue;

                    lsi.IsSortDirty = false;
                    lsi.IsSortPendingClean = false;
                    list.FindPosition(lsi, out var oldIndex, out var newIndex);

                    if (oldIndex != newIndex)
                    {
                        if (oldIndex < newIndex)
                            newIndex -= 1;

                        ProcessLiveShapingCollectionChange(
                            new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Move,
                                lsi.Item, oldIndex, newIndex),
                            oldIndex, newIndex);

                        Debug.Assert(list.VerifyLiveSorting(lsi), "live sorting failed");
                    }
                }
            else
                // when most elements are dirty, do a full InsertionSort
                list.RestoreLiveSortingByInsertionSort(ProcessLiveShapingCollectionChange);

            Debug.Assert(list.VerifyLiveSorting(null), "live sorting not resotred");
        }

        list.SortDirtyItems.Clear();

        // restore filtering
        if (ActiveFilter != null)
            foreach (var lsi in list.FilterDirtyItems)
            {
                if (!lsi.IsFilterDirty || !lsi.ForwardChanges)
                    continue;

                var item = lsi.Item;
                var oldFailsFilter = lsi.FailsFilter;
                var newFailsFilter = !PassesFilter(item);
                int index;

                if (oldFailsFilter != newFailsFilter)
                {
                    if (newFailsFilter)
                    {
                        // remove item from the main list
                        index = list.IndexOf(lsi);
                        ProcessLiveShapingCollectionChange(
                            new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove,
                                item, index),
                            index, -1);

                        // add it to the filtered list
                        list.AddFilteredItem(lsi);
                    }
                    else
                    {
                        // remove item from the filtered list
                        list.RemoveFilteredItem(lsi);

                        // find where it belongs in the main list
                        if (ActiveComparer != null)
                        {
                            // if there's a sort order, do a binary search
                            index = list.Search(0, list.Count, item);
                            if (index < 0)
                                index = ~index;
                        }
                        else
                        {
                            // otherwise, do it the hard way
                            // First find its index in the source list, starting at
                            // the position of the previous duplicate
                            var ilFull = (AllowsCrossThreadChanges ? ShadowCollection : SourceCollection) as IList;
                            for (index = lsi.GetAndClearStartingIndex(); index < ilFull.Count; ++index)
                                if (ItemsControl.EqualsEx(item, ilFull[index]))
                                    break;

                            // record the index, for use by the next duplicate
                            list.SetStartingIndexForFilteredItem(item, index + 1);

                            // now do a linear search in the partial list
                            index = MatchingSearch(item, index, ilFull, list);
                        }

                        ProcessLiveShapingCollectionChange(
                            new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add,
                                item, index),
                            -1, index);
                    }
                }

                lsi.IsFilterDirty = false;
            }

        list.FilterDirtyItems.Clear();

        // restore grouping
        if (IsGrouping)
        {
            List<AbandonedGroupItem> deleteList = new();
            foreach (var lsi in list.GroupDirtyItems)
            {
                if (!lsi.IsGroupDirty || lsi.IsDeleted || !lsi.ForwardChanges)
                    continue;

                _group.RestoreGrouping(lsi, deleteList);

                lsi.IsGroupDirty = false;
            }

            _group.DeleteAbandonedGroupItems(deleteList);
        }

        list.GroupDirtyItems.Clear();


        IsLiveShapingDirty = false;
    }

    // changes from the LiveShaping list need indices adjusted for NewItemPlaceholder
    private void ProcessLiveShapingCollectionChange(NotifyCollectionChangedEventArgs args, int oldIndex, int newIndex)
    {
        if (!IsGrouping && NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning)
        {
            if (oldIndex >= 0) ++oldIndex;
            if (newIndex >= 0) ++newIndex;
        }

        ProcessCollectionChangedWithAdjustedIndex(args, oldIndex, newIndex);
    }

    internal bool IsLiveShapingDirty
    {
        get => _isLiveShapingDirty;
        set
        {
            if (value == _isLiveShapingDirty)
                return;

            _isLiveShapingDirty = value;
            if (value) Dispatcher.BeginInvoke(DispatcherPriority.DataBind, (Action)RestoreLiveShaping);
        }
    }

    private object ItemFrom(object o)
    {
        return o is not LiveShapingItem lsi ? o : lsi.Item;
    }


    private void OnPropertyChanged(string propertyName)
    {
        OnPropertyChanged(new PropertyChangedEventArgs(propertyName));
    }


    // defer work until the current activity completes
    private void DeferAction(Action action)
    {
        _deferredActions ??= new List<Action>();
        _deferredActions.Add(action);
    }

    // perform the deferred work, if any
    private void DoDeferredActions()
    {
        if (_deferredActions != null)
        {
            var deferredActions = _deferredActions;
            _deferredActions = null;

            foreach (var action in deferredActions) action();
        }
    }


    private readonly CollectionViewGroupRoot _group;
    private SortDescriptionCollection _sort;
    private IComparer _customSort;
    private bool _currentElementWasRemoved; // true if we need to MoveCurrencyOffDeletedElement
    private object _newItem = NoNewItem;
    private int _newItemIndex; // position _newItem in the source collection
    private NewItemPlaceholderPosition _newItemPlaceholderPosition;
    private bool _isItemConstructorValid;
    private ConstructorInfo _itemConstructor;
    private List<Action> _deferredActions;
    private ObservableCollection<string> _liveSortingProperties;
    private ObservableCollection<string> _liveFilteringProperties;
    private ObservableCollection<string> _liveGroupingProperties;
    private bool? _isLiveSorting = false;
    private bool? _isLiveFiltering = false;
    private bool? _isLiveGrouping = false;
    private bool _isLiveShapingDirty;
    private bool _isRemoving;

    private const int _unknownIndex = -1;
}

public delegate GroupDescription GroupDescriptionSelectorCallback(CollectionViewGroup group, int level);