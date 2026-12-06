// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// See spec at CollectionView.mht
//

using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Controls;
using System.Windows.Threading;
using MS.Internal;
using MS.Internal.Data;

namespace System.Windows.Data;

public sealed class BindingListCollectionView : CollectionView, IComparer, IEditableCollectionView,
    ICollectionViewLiveShaping, IItemProperties
{
    private readonly IBindingListView _blv;
    private readonly CollectionViewGroupRoot _group;

    // to handle ItemRemoved directly, we need to remember the items -
    // IBL's event args tell us the index, not the item itself
    private IList _cachedList;
    private string _customFilter;
    private List<Action> _deferredActions;
    private bool _ignoreInnerRefresh;


    private bool _isFiltered;
    private bool _isGrouping;
    private bool? _isLiveGrouping = false;
    private bool _isLiveShapingDirty;
    private bool _isRemoving;
    private bool _isSorted;
    private bool? _itemsRaisePropertyChanged;
    private ObservableCollection<string> _liveFilteringProperties;
    private ObservableCollection<string> _liveGroupingProperties;
    private ObservableCollection<string> _liveSortingProperties;
    private object _newItem = NoNewItem;
    private int _newItemIndex; // position of _newItem in the source collection
    private NewItemPlaceholderPosition _newItemPlaceholderPosition;
    private IList _shadowList;
    private BindingListSortDescriptionCollection _sort;


    public BindingListCollectionView(IBindingList list)
        : base(list)
    {
        InternalList = list;
        _blv = list as IBindingListView;
        IsDataView = SystemDataHelper.IsDataView(list);

        SubscribeToChanges();

        _group = new CollectionViewGroupRoot(this);
        _group.GroupDescriptionChanged += OnGroupDescriptionChanged;
        ((INotifyCollectionChanged)_group).CollectionChanged += OnGroupChanged;
        ((INotifyCollectionChanged)_group.GroupDescriptions).CollectionChanged += OnGroupByChanged;
    }


    public override SortDescriptionCollection SortDescriptions
    {
        get
        {
            if (InternalList.SupportsSorting)
            {
                if (_sort == null)
                {
                    var allowAdvancedSorting = _blv != null && _blv.SupportsAdvancedSorting;
                    _sort = new BindingListSortDescriptionCollection(allowAdvancedSorting);
                    ((INotifyCollectionChanged)_sort).CollectionChanged += SortDescriptionsChanged;
                }

                return _sort;
            }

            return SortDescriptionCollection.Empty;
        }
    }

    public override bool CanSort => InternalList.SupportsSorting;

    private IComparer ActiveComparer { get; set; }

    public override bool CanFilter => false;

    public string CustomFilter
    {
        get => _customFilter;
        set
        {
            if (!CanCustomFilter)
                throw new NotSupportedException(SR.BindingListCannotCustomFilter);
            if (IsAddingNew || IsEditingItem)
                throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedDuringAddOrEdit, "CustomFilter"));
            if (AllowsCrossThreadChanges)
                VerifyAccess();

            _customFilter = value;

            RefreshOrDefer();
        }
    }

    public bool CanCustomFilter => _blv != null && _blv.SupportsFiltering;

    public override bool CanGroup => true;

    public override ObservableCollection<GroupDescription> GroupDescriptions => _group.GroupDescriptions;

    public override ReadOnlyObservableCollection<object> Groups => _isGrouping ? _group.Items : null;


    [DefaultValue(null)]
    public GroupDescriptionSelectorCallback GroupBySelector
    {
        get => _group.GroupBySelector;
        set
        {
            if (!CanGroup)
                throw new NotSupportedException();
            if (IsAddingNew || IsEditingItem)
                throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedDuringAddOrEdit, "GroupBySelector"));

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

    public override bool IsEmpty =>
        NewItemPlaceholderPosition == NewItemPlaceholderPosition.None &&
        CollectionProxy.Count == 0;

    public bool IsDataInGroupOrder
    {
        get => _group.IsDataInGroupOrder;
        set => _group.IsDataInGroupOrder = value;
    }


    private int InternalCount
    {
        get
        {
            if (_isGrouping)
                return _group.ItemCount;

            return (NewItemPlaceholderPosition == NewItemPlaceholderPosition.None ? 0 : 1) +
                   CollectionProxy.Count;
        }
    }

    private bool IsDataView { get; }

    // true if CurrentPosition points to item within view
    private bool IsCurrentInView => 0 <= CurrentPosition && CurrentPosition < InternalCount;

    private IList CollectionProxy
    {
        get
        {
            if (_shadowList != null)
                return _shadowList;
            return InternalList;
        }
    }

    private IBindingList InternalList { get; set; }

    private bool IsCustomFilterSet => _blv != null && !string.IsNullOrEmpty(_customFilter);

    // can the group name(s) for an item change after we've grouped the item?
    private bool CanGroupNamesChange =>
        // There's no way we can deduce this - the app has to tell us.
        // If this is true, removing a grouped item is quite difficult.
        // We cannot rely on its group names to tell us which group we inserted
        // it into (they may have been different at insertion time), so we
        // have to do a linear search.
        true;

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


    public bool CanChangeLiveSorting => false;

    public bool CanChangeLiveFiltering => false;

    public bool CanChangeLiveGrouping => true;


    public bool? IsLiveSorting
    {
        get => IsDataView ? true : null;
        set => throw new InvalidOperationException(SR.Format(SR.CannotChangeLiveShaping, "IsLiveSorting",
            "CanChangeLiveSorting"));
    }

    public bool? IsLiveFiltering
    {
        get => IsDataView ? true : null;
        set => throw new InvalidOperationException(SR.Format(SR.CannotChangeLiveShaping, "IsLiveFiltering",
            "CanChangeLiveFiltering"));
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
                RefreshOrDefer();

                OnPropertyChanged(nameof(IsLiveGrouping));
            }
        }
    }

    public ObservableCollection<string> LiveSortingProperties
    {
        get
        {
            _liveSortingProperties ??= new ObservableCollection<string>();
            return _liveSortingProperties;
        }
    }

    public ObservableCollection<string> LiveFilteringProperties
    {
        get
        {
            _liveFilteringProperties ??= new ObservableCollection<string>();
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


    int IComparer.Compare(object o1, object o2)
    {
        var i1 = InternalIndexOf(o1);
        var i2 = InternalIndexOf(o2);
        return i1 - i2;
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

                if (!_isGrouping)
                {
                    OnCollectionChanged(null, args);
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

    public bool CanAddNew => !IsEditingItem && InternalList.AllowNew;

    public object AddNew()
    {
        VerifyRefreshNotDeferred();

        if (IsEditingItem) CommitEdit(); // implicitly close a previous EditItem

        CommitNew(); // implicitly close a previous AddNew

        if (!CanAddNew)
            throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedForView, "AddNew"));

        object newItem = null;
        BindingOperations.AccessCollection(InternalList,
            () =>
            {
                ProcessPendingChanges();

                _newItemIndex = -2; // this is a signal that the next ItemAdded event comes from AddNew
                newItem = InternalList.AddNew();
            },
            true);

        Debug.Assert(_newItemIndex != -2 && newItem == _newItem, "AddNew did not raise expected events");

        MoveCurrentTo(newItem);

        var isi = newItem as ISupportInitialize;
        isi?.BeginInit();

        // DataView.AddNew calls BeginEdit on the new item, but other implementations
        // of IBL don't.  Make up for them.
        if (!IsDataView)
        {
            var ieo = newItem as IEditableObject;
            ieo?.BeginEdit();
        }

        return newItem;
    }

    public void CommitNew()
    {
        if (IsEditingItem)
            throw new InvalidOperationException(
                SR.Format(SR.MemberNotAllowedDuringTransaction, "CommitNew", "EditItem"));
        VerifyRefreshNotDeferred();

        if (_newItem == NoNewItem)
            return;

        BindingOperations.AccessCollection(InternalList,
            () =>
            {
                ProcessPendingChanges();

                if (InternalList is ICancelAddNew ican)
                    ican.EndNew(_newItemIndex);
                else if (_newItem is IEditableObject ieo) ieo.EndEdit();
            },
            true);

        // DataView raises events that cause us to update the view
        // correctly (including leaving AddNew mode).  BindingList<T> does not
        // raise these events.  If they haven't happened, do the work now.
        if (_newItem != NoNewItem)
        {
            var delta = NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning ? 1 : 0;
            var args = ProcessCommitNew(_newItemIndex, _newItemIndex + delta);
            if (args != null) OnCollectionChanged(InternalList, args);
        }
    }

    public void CancelNew()
    {
        if (IsEditingItem)
            throw new InvalidOperationException(
                SR.Format(SR.MemberNotAllowedDuringTransaction, "CancelNew", "EditItem"));
        VerifyRefreshNotDeferred();

        if (_newItem == NoNewItem)
            return;

        BindingOperations.AccessCollection(InternalList,
            () =>
            {
                ProcessPendingChanges();

                if (InternalList is ICancelAddNew ican)
                    ican.CancelNew(_newItemIndex);
                else if (_newItem is IEditableObject ieo) ieo.CancelEdit();
            },
            true);

        // DataView raises events that cause us to update the view
        // correctly (including leaving AddNew mode).  BindingList<T> does not
        // raise these events.  If they haven't happened, do the work now.
        if (_newItem != NoNewItem) Debug.Assert(true);
    }

    public bool IsAddingNew => _newItem != NoNewItem;

    public object CurrentAddItem => IsAddingNew ? _newItem : null;


    public bool CanRemove => !IsEditingItem && !IsAddingNew && InternalList.AllowRemove;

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
        SetEditItem(null);

        if (CurrentEditItem is IEditableObject ieo)
            BindingOperations.AccessCollection(InternalList,
                () =>
                {
                    ProcessPendingChanges();
                    ieo.EndEdit();
                },
                true);

        // editing may change the item's group names (and we can't tell whether
        // it really did).  The best we can do is remove the item and re-insert
        // it.
        if (_isGrouping)
        {
            RemoveItemFromGroups(editItem);
            AddItemToGroups(editItem);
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

    public bool CanCancelEdit => CurrentEditItem is IEditableObject;

    public bool IsEditingItem => CurrentEditItem != null;

    public object CurrentEditItem { get; private set; }


    public ReadOnlyCollection<ItemPropertyInfo> ItemProperties => GetItemProperties();


    public override bool PassesFilter(object item)
    {
        if (IsCustomFilterSet)
            return Contains(item); // need to ask inner list, not cheap but only way to determine
        return true; // every item is contained
    }

    public override bool Contains(object item)
    {
        VerifyRefreshNotDeferred();

        return item == NewItemPlaceholder
            ? NewItemPlaceholderPosition != NewItemPlaceholderPosition.None
            : CollectionProxy.Contains(item);
    }

    public override bool MoveCurrentToPosition(int position)
    {
        VerifyRefreshNotDeferred();

        ArgumentOutOfRangeException.ThrowIfLessThan(position, -1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(position, InternalCount);

        _MoveTo(position);
        return IsCurrentInView;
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

    protected override IEnumerator GetEnumerator()
    {
        VerifyRefreshNotDeferred();

        return InternalGetEnumerator();
    }

    public override void DetachFromSourceCollection()
    {
        if (InternalList != null && InternalList.SupportsChangeNotification) InternalList.ListChanged -= OnListChanged;

        InternalList = null;

        base.DetachFromSourceCollection();
    }

    // Calling IBL.AddNew() will raise an ItemAdded event.  We handle this specially
    // to adjust the position of the new item in the view (it should be adjacent
    // to the placeholder), and cache the new item for use by the other APIs
    // related to AddNew.  This method is called from ProcessCollectionChanged.
    // The index gives the adjusted position of the newItem in the view;  this
    // differs from its position in the source collection by 1 if we've added
    // a placeholder at the beginning.
    private void BeginAddNew(object newItem, int index)
    {
        Debug.Assert(_newItemIndex == -2 && _newItem == NoNewItem, "unexpected call to BeginAddNew");

        // remember the new item and its position in the underlying list
        SetNewItem(newItem);
        _newItemIndex = index;

        // adjust the position of the new item
        // (not needed when grouping, as we'll be inserting into the group structure)
        var position = index;
        if (!_isGrouping)
            switch (NewItemPlaceholderPosition)
            {
                case NewItemPlaceholderPosition.None:
                    break;
                case NewItemPlaceholderPosition.AtBeginning:
                    --_newItemIndex;
                    position = 1;
                    break;
                case NewItemPlaceholderPosition.AtEnd:
                    position = InternalCount - 2;
                    break;
            }

        // raise events as if the new item appeared in the adjusted position
        ProcessCollectionChanged(new NotifyCollectionChangedEventArgs(
            NotifyCollectionChangedAction.Add,
            newItem,
            position));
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

    private NotifyCollectionChangedEventArgs ProcessCommitNew(int fromIndex, int toIndex)
    {
        if (_isGrouping)
        {
            CommitNewForGrouping();
            return null;
        }

        // CommitNew either causes the list to raise an event, or not.
        // In either case, leave AddNew mode and raise a Move event if needed.
        switch (NewItemPlaceholderPosition)
        {
            case NewItemPlaceholderPosition.None:
                break;
            case NewItemPlaceholderPosition.AtBeginning:
                fromIndex = 1;
                break;
            case NewItemPlaceholderPosition.AtEnd:
                fromIndex = InternalCount - 2;
                break;
        }

        var newItem = EndAddNew(false);

        NotifyCollectionChangedEventArgs result = null;
        if (fromIndex != toIndex)
            result = new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Move, newItem, toIndex,
                fromIndex);

        return result;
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
        var newItem = EndAddNew(false);

        // remove item from its temporary position
        _group.RemoveSpecialItem(index, newItem, false /*loading*/);

        // add it to the groups
        AddItemToGroups(newItem);
    }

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

    private void RemoveImpl(object item, int index)
    {
        if (item == NewItemPlaceholder)
            throw new InvalidOperationException(SR.RemovingPlaceholder);

        BindingOperations.AccessCollection(InternalList,
            () =>
            {
                ProcessPendingChanges();

                // the pending changes may have moved (or even removed) the
                // item.   Verify the index.
                if (index >= InternalList.Count || !ItemsControl.EqualsEx(item, GetItemAt(index)))
                {
                    index = InternalList.IndexOf(item);
                    if (index < 0)
                        return;
                }

                // convert the index from "view-relative" to "list-relative"
                if (_isGrouping)
                {
                    index = InternalList.IndexOf(item);
                }
                else
                {
                    var delta = NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning ? 1 : 0;
                    index -= delta;
                }

                // remove the item from the list
                try
                {
                    _isRemoving = true;
                    InternalList.RemoveAt(index);
                }
                finally
                {
                    _isRemoving = false;
                    DoDeferredActions();
                }
            },
            true);
    }

    private void ImplicitlyCancelEdit()
    {
        var ieo = CurrentEditItem as IEditableObject;
        SetEditItem(null);

        ieo?.CancelEdit();
    }

    private void SetEditItem(object item)
    {
        if (!ItemsControl.EqualsEx(item, CurrentEditItem))
        {
            CurrentEditItem = item;

            OnPropertyChanged(nameof(CurrentEditItem));
            OnPropertyChanged(nameof(IsEditingItem));
            OnPropertyChanged(nameof(CanCancelEdit));
            OnPropertyChanged(nameof(CanAddNew));
            OnPropertyChanged(nameof(CanRemove));
        }
    }

    private void OnLivePropertyListChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        if (IsLiveGrouping == true) RefreshOrDefer();
    }


    protected override void RefreshOverride()
    {
        var oldCurrentItem = CurrentItem;
        var oldCurrentPosition = IsEmpty ? 0 : CurrentPosition;
        var oldIsCurrentAfterLast = IsCurrentAfterLast;
        var oldIsCurrentBeforeFirst = IsCurrentBeforeFirst;

        // force currency off the collection (gives user a chance to save dirty information)
        OnCurrentChanging();

        // changing filter and sorting will cause the inner IBindingList(View) to
        // raise refresh action; ignore those until done setting filter/sort
        _ignoreInnerRefresh = true;

        // IBindingListView can support filtering
        if (IsCustomFilterSet || _isFiltered)
            BindingOperations.AccessCollection(InternalList,
                () =>
                {
                    if (IsCustomFilterSet)
                    {
                        _isFiltered = true;
                        _blv.Filter = _customFilter;
                    }
                    else if (_isFiltered)
                    {
                        // app has cleared filter
                        _isFiltered = false;
                        _blv.RemoveFilter();
                    }
                },
                true);

        if (_sort != null && _sort.Count > 0 && CollectionProxy != null && CollectionProxy.Count > 0)
        {
            // convert Avalon SortDescription collection to .Net
            // (i.e. string property names become PropertyDescriptors)
            var sorts = ConvertSortDescriptionCollection(_sort);

            if (sorts.Count > 0)
            {
                _isSorted = true;
                BindingOperations.AccessCollection(InternalList,
                    () =>
                    {
                        if (_blv == null)
                            InternalList.ApplySort(sorts[0].PropertyDescriptor, sorts[0].SortDirection);
                        else
                            _blv.ApplySort(sorts);
                    },
                    true);
            }

            ActiveComparer = new SortFieldComparer(_sort, Culture);
        }
        else if (_isSorted)
        {
            // undo any previous sorting
            _isSorted = false;
            BindingOperations.AccessCollection(InternalList,
                () => { InternalList.RemoveSort(); },
                true);
            ActiveComparer = null;
        }

        InitializeGrouping();

        // refresh cached list with any changes
        PrepareCachedList();

        PrepareGroups();

        // reset currency
        if (oldIsCurrentBeforeFirst || IsEmpty)
        {
            SetCurrent(null, -1);
        }
        else if (oldIsCurrentAfterLast)
        {
            SetCurrent(null, InternalCount);
        }
        else
        {
            // oldCurrentItem may be null

            // if there are duplicates, use the position of the first matching item
            //ISSUE windows#868101 DataRowView.IndexOf(oldCurrentItem) returns wrong index, wrong current item gets restored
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

        _ignoreInnerRefresh = false;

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

    protected override void OnAllowsCrossThreadChangesChanged()
    {
        PrepareCachedList();
    }

    private void PrepareCachedList()
    {
        if (AllowsCrossThreadChanges)
            BindingOperations.AccessCollection(InternalList,
                () => { RebuildLists(); },
                false);
        else
            RebuildListsCore();
    }

    // this must be called under read-access protection to InternalList
    private void RebuildLists()
    {
        lock (SyncRoot)
        {
            ClearPendingChanges();
            RebuildListsCore();
        }
    }

    private void RebuildListsCore()
    {
        _cachedList = new ArrayList(InternalList);
        var lsList = _shadowList as LiveShapingList;

        lsList?.LiveShapingDirty -= OnLiveShapingDirty;

        if (_isGrouping && IsLiveGrouping == true)
        {
            _shadowList = lsList = new LiveShapingList(this, GetLiveShapingFlags(), ActiveComparer);

            foreach (var item in InternalList) lsList.Add(item);

            lsList.LiveShapingDirty += OnLiveShapingDirty;
        }
        else if (AllowsCrossThreadChanges)
        {
            _shadowList = new ArrayList(InternalList);
        }
        else
        {
            _shadowList = null;
        }
    }

    [Obsolete("Replaced by OnAllowsCrossThreadChangesChanged")]
    protected override void OnBeginChangeLogging(NotifyCollectionChangedEventArgs args)
    {
    }


    protected override void ProcessCollectionChanged(NotifyCollectionChangedEventArgs args)
    {
        var shouldRaiseEvent = false;

        ValidateCollectionChangedEventArgs(args);

        var originalCurrentPosition = CurrentPosition;
        var oldCurrentPosition = CurrentPosition;
        var oldCurrentItem = CurrentItem;
        var oldIsCurrentAfterLast = IsCurrentAfterLast;
        var oldIsCurrentBeforeFirst = IsCurrentBeforeFirst;
        var moveCurrency = false;

        switch (args.Action)
        {
            case NotifyCollectionChangedAction.Add:
                if (_newItemIndex == -2)
                {
                    // The ItemAdded event came from AddNew.
                    BeginAddNew(args.NewItems[0], args.NewStartingIndex);
                    return;
                }

                if (_isGrouping)
                {
                    AddItemToGroups(args.NewItems[0]);
                }
                else
                {
                    AdjustCurrencyForAdd(args.NewStartingIndex);
                    shouldRaiseEvent = true;
                }

                break;

            case NotifyCollectionChangedAction.Remove:
                if (_isGrouping)
                {
                    RemoveItemFromGroups(args.OldItems[0]);
                }
                else
                {
                    moveCurrency = AdjustCurrencyForRemove(args.OldStartingIndex);
                    shouldRaiseEvent = true;
                }

                break;

            case NotifyCollectionChangedAction.Replace:
                if (_isGrouping)
                {
                    RemoveItemFromGroups(args.OldItems[0]);
                    AddItemToGroups(args.NewItems[0]);
                }
                else
                {
                    moveCurrency = AdjustCurrencyForReplace(args.NewStartingIndex);
                    shouldRaiseEvent = true;
                }

                break;

            case NotifyCollectionChangedAction.Move:
                if (!_isGrouping)
                {
                    AdjustCurrencyForMove(args.OldStartingIndex, args.NewStartingIndex);
                    shouldRaiseEvent = true;
                }
                else
                {
                    _group.MoveWithinSubgroups(args.OldItems[0], null, InternalList, args.OldStartingIndex,
                        args.NewStartingIndex);
                }

                break;

            case NotifyCollectionChangedAction.Reset:
                if (_isGrouping)
                    RefreshOrDefer();
                else
                    shouldRaiseEvent = true;
                break;

            default:
                throw new NotSupportedException(SR.Format(SR.UnexpectedCollectionChangeAction, args.Action));
        }

        if (AllowsCrossThreadChanges) AdjustShadowCopy(args);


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

        if (shouldRaiseEvent)
        {
            OnCollectionChanged(args);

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
        if (moveCurrency)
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


    private int InternalIndexOf(object item)
    {
        if (_isGrouping) return _group.LeafIndexOf(item);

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
                    break;

                case NewItemPlaceholderPosition.AtBeginning:
                    return 1;

                case NewItemPlaceholderPosition.AtEnd:
                    return InternalCount - 2;
            }

        var index = CollectionProxy.IndexOf(item);

        // When you delete the last item from the list,
        // ADO returns a bad value.  Item will be "invalid", in the
        // sense that it is not connected to a table.  But IndexOf(item)
        // returns 10, even though there are only 10 entries in the list.
        // Looks like they're just returning item.Index without checking
        // anything.  So we have to do the checking for them.
        if (index >= CollectionProxy.Count) index = -1;

        if (NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning && index >= 0)
            index += IsAddingNew ? 2 : 1;

        return index;
    }

    private object InternalItemAt(int index)
    {
        if (_isGrouping) return _group.LeafAt(index);

        switch (NewItemPlaceholderPosition)
        {
            case NewItemPlaceholderPosition.None:
                break;

            case NewItemPlaceholderPosition.AtBeginning:
                if (index == 0)
                    return NewItemPlaceholder;
                --index;

                if (IsAddingNew)
                {
                    if (index == 0)
                        return _newItem;
                    if (index <= _newItemIndex + 1)
                        --index;
                }

                break;

            case NewItemPlaceholderPosition.AtEnd:
                if (index == InternalCount - 1)
                    return NewItemPlaceholder;
                if (IsAddingNew && index == InternalCount - 2)
                    return _newItem;
                break;
        }

        return CollectionProxy[index];
    }

    private bool InternalContains(object item)
    {
        if (item == NewItemPlaceholder)
            return NewItemPlaceholderPosition != NewItemPlaceholderPosition.None;

        return !_isGrouping ? CollectionProxy.Contains(item) : _group.LeafIndexOf(item) >= 0;
    }

    private IEnumerator InternalGetEnumerator()
    {
        if (!_isGrouping)
            return new PlaceholderAwareEnumerator(this, CollectionProxy.GetEnumerator(), NewItemPlaceholderPosition,
                _newItem);

        return _group.GetLeafEnumerator();
    }

    // Adjust the ShadowCopy so that it accurately reflects the state of the
    // Data Collection immediately after the CollectionChangeEvent
    private void AdjustShadowCopy(NotifyCollectionChangedEventArgs e)
    {
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add:
                _shadowList.Insert(e.NewStartingIndex, e.NewItems[0]);
                break;
            case NotifyCollectionChangedAction.Remove:
                _shadowList.RemoveAt(e.OldStartingIndex);
                break;
            case NotifyCollectionChangedAction.Replace:
                _shadowList[e.OldStartingIndex] = e.NewItems[0];
                break;
            case NotifyCollectionChangedAction.Move:
                _shadowList.Move(e.OldStartingIndex, e.NewStartingIndex);
                break;
        }
    }

    // move to a given index
    private void _MoveTo(int proposed)
    {
        if (proposed == CurrentPosition || IsEmpty)
            return;

        var proposedCurrentItem = 0 <= proposed && proposed < InternalCount ? GetItemAt(proposed) : null;

        if (proposedCurrentItem == NewItemPlaceholder)
            return; // ignore moves to the placeholder

        if (OKToChangeCurrent())
        {
            var oldIsCurrentAfterLast = IsCurrentAfterLast;
            var oldIsCurrentBeforeFirst = IsCurrentBeforeFirst;

            SetCurrent(proposedCurrentItem, proposed);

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

    // subscribe to change notifications
    private void SubscribeToChanges()
    {
        if (InternalList.SupportsChangeNotification)
            BindingOperations.AccessCollection(InternalList,
                () =>
                {
                    InternalList.ListChanged += OnListChanged;
                    RebuildLists();
                },
                false);
    }

    // IBindingList has changed
    // At this point we may not have entered the UIContext, but
    // the call to base.OnCollectionChanged will marshall the change over
    private void OnListChanged(object sender, ListChangedEventArgs args)
    {
        if (_ignoreInnerRefresh && args.ListChangedType == ListChangedType.Reset)
            return;

        NotifyCollectionChangedEventArgs forwardedArgs = null;
        object item = null;
        var delta = _isGrouping ? 0 : NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning ? 1 : 0;
        var index = args.NewIndex;

        switch (args.ListChangedType)
        {
            case ListChangedType.ItemAdded:
                // Some implementations of IBindingList raise an extra ItemAdded event
                // when the new item (from a previous call to AddNew) is "committed".
                // [The IBindingList documentation suggests that all implementations
                // should do this, but only DataView seems to obey this rather
                // bizarre requirement.]  We will ignore these extra events, unless
                // they arise from a commit that we initiated.  There's
                // no way to detect them from the event args;  we do it the same
                // way WinForms.DataGridView does - by comparing counts.
                if (InternalList.Count == _cachedList.Count)
                {
                    if (IsAddingNew && index == _newItemIndex)
                    {
                        Debug.Assert(_newItem == InternalList[index], "unexpected item while committing AddNew");
                        forwardedArgs = ProcessCommitNew(index + delta, index + delta);
                    }
                }
                else
                {
                    // normal ItemAdded event
                    item = InternalList[index];
                    forwardedArgs =
                        new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, item, index + delta);
                    _cachedList.Insert(index, item);
                    if (InternalList.Count != _cachedList.Count)
                        throw new InvalidOperationException(SR.Format(SR.InconsistentBindingList, InternalList,
                            args.ListChangedType));
                    if (index <= _newItemIndex) ++_newItemIndex;
                }

                break;

            case ListChangedType.ItemDeleted:
                item = _cachedList[index];
                _cachedList.RemoveAt(index);
                if (InternalList.Count != _cachedList.Count)
                    throw new InvalidOperationException(SR.Format(SR.InconsistentBindingList, InternalList,
                        args.ListChangedType));
                if (index < _newItemIndex) --_newItemIndex;

                // implicitly cancel AddNew and/or EditItem transactions if the relevant item is removed
                if (item == CurrentEditItem) ImplicitlyCancelEdit();
                if (item == CurrentAddItem)
                {
                    EndAddNew(true);

                    switch (NewItemPlaceholderPosition)
                    {
                        case NewItemPlaceholderPosition.AtBeginning:
                            index = 0;
                            break;
                        case NewItemPlaceholderPosition.AtEnd:
                            index = InternalCount - 1;
                            break;
                    }
                }

                forwardedArgs =
                    new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, item, index + delta);
                break;

            case ListChangedType.ItemMoved:
                if (IsAddingNew && args.OldIndex == _newItemIndex)
                {
                    // ItemMoved applied to the new item.  We assume this is the result
                    // of committing a new item when a sort is in effect - the item
                    // moves to its sorted position.  There's no way to verify this assumption.
                    item = _newItem;
                    Debug.Assert(item == InternalList[index], "unexpected item while committing AddNew");
                    forwardedArgs = ProcessCommitNew(args.OldIndex, index + delta);
                }
                else
                {
                    // normal ItemMoved event
                    item = InternalList[index];
                    forwardedArgs = new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Move, item,
                        index + delta, args.OldIndex + delta);
                    if (args.OldIndex < _newItemIndex && _newItemIndex < args.NewIndex)
                        --_newItemIndex;
                    else if (args.NewIndex <= _newItemIndex && _newItemIndex < args.OldIndex) ++_newItemIndex;
                }

                _cachedList.RemoveAt(args.OldIndex);
                _cachedList.Insert(args.NewIndex, item);
                if (InternalList.Count != _cachedList.Count)
                    throw new InvalidOperationException(SR.Format(SR.InconsistentBindingList, InternalList,
                        args.ListChangedType));
                break;

            case ListChangedType.ItemChanged:
                if (!_itemsRaisePropertyChanged.HasValue)
                {
                    // check whether individual items raise PropertyChanged events
                    // (DataRowView does)
                    item = InternalList[args.NewIndex];
                    _itemsRaisePropertyChanged = item is INotifyPropertyChanged;
                }

                // if items raise PropertyChanged, we can ignore ItemChanged;
                // otherwise, treat it like a Reset
                if (!_itemsRaisePropertyChanged.Value) goto case ListChangedType.Reset;
                break;

            case ListChangedType.Reset:
            // treat all other changes like Reset
            case ListChangedType.PropertyDescriptorAdded:
            case ListChangedType.PropertyDescriptorChanged:
            case ListChangedType.PropertyDescriptorDeleted:
                // implicitly cancel EditItem transactions
                if (IsEditingItem) ImplicitlyCancelEdit();

                // adjust AddNew transactions, depending on whether the new item
                // survived the Reset
                if (IsAddingNew)
                {
                    _newItemIndex = InternalList.IndexOf(_newItem);
                    if (_newItemIndex < 0) EndAddNew(true);
                }

                RefreshOrDefer();
                break;
        }

        if (forwardedArgs != null) OnCollectionChanged(sender, forwardedArgs);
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
    // return true if the current item was removed
    private bool AdjustCurrencyForRemove(int index)
    {
        var result = index == CurrentPosition;

        // adjust current index if deletion is earlier
        if (index < CurrentPosition) SetCurrent(CurrentItem, CurrentPosition - 1);

        return result;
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
    // return true if the current item was replaced
    private bool AdjustCurrencyForReplace(int index)
    {
        var result = index == CurrentPosition;

        if (result) SetCurrent(GetItemAt(index), index);

        return result;
    }

    private void MoveCurrencyOffDeletedElement(int oldCurrentPosition)
    {
        var lastPosition = InternalCount - 1; // OK if last is -1
        // if position falls beyond last position, move back to last position
        var newPosition = oldCurrentPosition < lastPosition ? oldCurrentPosition : lastPosition;

        OnCurrentChanging();

        if (newPosition < 0)
            SetCurrent(null, newPosition);
        else
            SetCurrent(InternalItemAt(newPosition), newPosition);

        OnCurrentChanged();
    }

    // SortDescription was added/removed, refresh CollView
    private void SortDescriptionsChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        if (IsAddingNew || IsEditingItem)
            throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedDuringAddOrEdit, "Sorting"));

        RefreshOrDefer();
    }

    // convert from Avalon SortDescriptions to the corresponding .NET collection
    private ListSortDescriptionCollection ConvertSortDescriptionCollection(SortDescriptionCollection sorts)
    {
        PropertyDescriptorCollection pdc;
        ITypedList itl;
        Type itemType;

        if ((itl = InternalList as ITypedList) != null)
            pdc = itl.GetItemProperties(null);
        else if ((itemType = GetItemType(true)) != null)
            pdc = TypeDescriptor.GetProperties(itemType);
        else
            pdc = null;

        if (pdc == null || pdc.Count == 0)
            throw new ArgumentException(SR.CannotDetermineSortByPropertiesForCollection);

        var sortDescriptions = new ListSortDescription[sorts.Count];
        for (var i = 0; i < sorts.Count; i++)
        {
            var dd = pdc.Find(sorts[i].PropertyName, true);
            if (dd == null)
            {
                var typeName = itl.GetListName(null);
                throw new ArgumentException(SR.Format(SR.PropertyToSortByNotFoundOnType, typeName,
                    sorts[i].PropertyName));
            }

            ListSortDescription sd = new(dd, sorts[i].Direction);
            sortDescriptions[i] = sd;
        }

        return new ListSortDescriptionCollection(sortDescriptions);
    }


    // initialization for grouping that should happen before preparing the local array
    private void InitializeGrouping()
    {
        // discard old groups
        _group.Clear();

        // initialize the synthetic top level group
        _group.Initialize();

        _isGrouping = _group.GroupBy != null;
    }


    // divide the data items into groups
    private void PrepareGroups()
    {
        if (!_isGrouping)
            return;

        var list = CollectionProxy;

        // reset the grouping comparer
        var comparer = ActiveComparer;
        if (comparer != null)
        {
            _group.ActiveComparer = comparer;
        }
        else
        {
            if (_group.ActiveComparer is CollectionViewGroupInternal.IListComparer ilc)
                ilc.ResetList(list);
            else
                _group.ActiveComparer = new CollectionViewGroupInternal.IListComparer(list);
        }

        // loop through the sorted/filtered list of items, dividing them
        // into groups (with special cases for placeholder and new item)
        if (NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning)
        {
            _group.InsertSpecialItem(0, NewItemPlaceholder, true /*loading*/);
            if (IsAddingNew) _group.InsertSpecialItem(1, _newItem, true /*loading*/);
        }

        var isLiveGrouping = IsLiveGrouping == true;
        var lsList = list as LiveShapingList;

        for (int k = 0, n = list.Count; k < n; ++k)
        {
            var item = list[k];
            var lsi = isLiveGrouping ? lsList.ItemAt(k) : null;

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
    private void AddItemToGroups(object item)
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
            _group.AddToSubgroups(item, null, false /*loading*/);
        }
    }

    // An item was removed from the collection.  Update the groups.
    private void RemoveItemFromGroups(object item)
    {
        if (CanGroupNamesChange || _group.RemoveFromSubgroups(item))
            // the item didn't appear where we expected it to.
            _group.RemoveItemFromSubgroupsByExhaustiveSearch(item);
    }


    private LiveShapingFlags GetLiveShapingFlags()
    {
        LiveShapingFlags result = 0;

        if (IsLiveGrouping == true)
            result |= LiveShapingFlags.Grouping;

        return result;
    }

    internal void RestoreLiveShaping()
    {
        if (CollectionProxy is not LiveShapingList list)
            return;

        // restore grouping
        if (_isGrouping)
        {
            List<AbandonedGroupItem> deleteList = new();
            foreach (var lsi in list.GroupDirtyItems)
                if (!lsi.IsDeleted)
                {
                    _group.RestoreGrouping(lsi, deleteList);
                    lsi.IsGroupDirty = false;
                }

            _group.DeleteAbandonedGroupItems(deleteList);
        }

        list.GroupDirtyItems.Clear();

        IsLiveShapingDirty = false;
    }

    private void OnLiveShapingDirty(object sender, EventArgs e)
    {
        IsLiveShapingDirty = true;
    }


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


    private class BindingListSortDescriptionCollection : SortDescriptionCollection
    {
        private readonly bool _allowMultipleDescriptions;

        internal BindingListSortDescriptionCollection(bool allowMultipleDescriptions)
        {
            _allowMultipleDescriptions = allowMultipleDescriptions;
        }

        protected override void InsertItem(int index, SortDescription item)
        {
            if (!_allowMultipleDescriptions && Count > 0)
                throw new InvalidOperationException(SR.BindingListCanOnlySortByOneProperty);
            base.InsertItem(index, item);
        }
    }
}