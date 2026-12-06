// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// See spec at CollectionView.mht
//
// Description: Proxy that adds context affinity to an ICollectionView that
//              doesn't already have it.
//

using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Threading;
using System.Windows.Data;
using System;
using SR = System.Windows.SR;

namespace MS.Internal.Data;

internal class CollectionViewProxy : CollectionView, IEditableCollectionViewAddNewItem, ICollectionViewLiveShaping,
    IItemProperties
{
    private IndexedEnumerable _indexer;
    private ObservableCollection<string> _liveFilteringProperties; // dummy collection
    private ObservableCollection<string> _liveGroupingProperties; // dummy collection

    private ObservableCollection<string> _liveSortingProperties; // dummy collection


    internal CollectionViewProxy(ICollectionView view)
        : base(view.SourceCollection, false)
    {
        ProxiedView = view;

        view.CollectionChanged += _OnViewChanged;

        view.CurrentChanging += _OnCurrentChanging;
        view.CurrentChanged += _OnCurrentChanged;

        var ipc = view as INotifyPropertyChanged;
        ipc?.PropertyChanged += _OnPropertyChanged;
    }


    public override CultureInfo Culture
    {
        get => ProxiedView.Culture;
        set => ProxiedView.Culture = value;
    }

    public override IEnumerable SourceCollection => base.SourceCollection;

    public override Predicate<object> Filter
    {
        get => ProxiedView.Filter;
        set => ProxiedView.Filter = value;
    }

    public override bool CanFilter => ProxiedView.CanFilter;

    public override SortDescriptionCollection SortDescriptions => ProxiedView.SortDescriptions;

    public override bool CanSort => ProxiedView.CanSort;

    public override bool CanGroup => ProxiedView.CanGroup;

    public override ObservableCollection<GroupDescription> GroupDescriptions => ProxiedView.GroupDescriptions;

    public override ReadOnlyObservableCollection<object> Groups => ProxiedView.Groups;

    public override object CurrentItem => ProxiedView.CurrentItem;

    public override int CurrentPosition => ProxiedView.CurrentPosition;

    public override bool IsCurrentAfterLast => ProxiedView.IsCurrentAfterLast;

    public override bool IsCurrentBeforeFirst => ProxiedView.IsCurrentBeforeFirst;


    public override int Count => EnumerableWrapper.Count;

    public override bool IsEmpty => ProxiedView.IsEmpty;


    public ICollectionView ProxiedView { get; private set; }

    private IndexedEnumerable EnumerableWrapper
    {
        get
        {
            if (_indexer == null)
            {
                IndexedEnumerable newIndexer = new(ProxiedView, PassesFilter);
                Interlocked.CompareExchange(ref _indexer, newIndexer, null);
            }

            return _indexer;
        }
    }


    bool ICollectionViewLiveShaping.CanChangeLiveSorting =>
        ProxiedView is ICollectionViewLiveShaping cvls ? cvls.CanChangeLiveSorting : false;

    bool ICollectionViewLiveShaping.CanChangeLiveFiltering =>
        ProxiedView is ICollectionViewLiveShaping cvls ? cvls.CanChangeLiveFiltering : false;

    bool ICollectionViewLiveShaping.CanChangeLiveGrouping =>
        ProxiedView is ICollectionViewLiveShaping cvls ? cvls.CanChangeLiveGrouping : false;


    bool? ICollectionViewLiveShaping.IsLiveSorting
    {
        get
        {
            var cvls = ProxiedView as ICollectionViewLiveShaping;
            return cvls?.IsLiveSorting;
        }
        set
        {
            if (ProxiedView is ICollectionViewLiveShaping cvls)
                cvls.IsLiveSorting = value;
            else
                throw new InvalidOperationException(SR.Format(SR.CannotChangeLiveShaping, "IsLiveSorting",
                    "CanChangeLiveSorting"));
        }
    }

    bool? ICollectionViewLiveShaping.IsLiveFiltering
    {
        get
        {
            var cvls = ProxiedView as ICollectionViewLiveShaping;
            return cvls?.IsLiveFiltering;
        }
        set
        {
            if (ProxiedView is ICollectionViewLiveShaping cvls)
                cvls.IsLiveFiltering = value;
            else
                throw new InvalidOperationException(SR.Format(SR.CannotChangeLiveShaping, "IsLiveFiltering",
                    "CanChangeLiveFiltering"));
        }
    }

    bool? ICollectionViewLiveShaping.IsLiveGrouping
    {
        get
        {
            var cvls = ProxiedView as ICollectionViewLiveShaping;
            return cvls?.IsLiveGrouping;
        }
        set
        {
            if (ProxiedView is ICollectionViewLiveShaping cvls)
                cvls.IsLiveGrouping = value;
            else
                throw new InvalidOperationException(SR.Format(SR.CannotChangeLiveShaping, "IsLiveGrouping",
                    "CanChangeLiveGrouping"));
        }
    }


    ObservableCollection<string> ICollectionViewLiveShaping.LiveSortingProperties
    {
        get
        {
            if (ProxiedView is ICollectionViewLiveShaping cvls)
                return cvls.LiveSortingProperties;

            // use a dummy collection.  Its elements are ignored, but at least it won't crash.
            _liveSortingProperties ??= new ObservableCollection<string>();
            return _liveSortingProperties;
        }
    }

    ObservableCollection<string> ICollectionViewLiveShaping.LiveFilteringProperties
    {
        get
        {
            if (ProxiedView is ICollectionViewLiveShaping cvls)
                return cvls.LiveFilteringProperties;

            // use a dummy collection.  Its elements are ignored, but at least it won't crash.
            _liveFilteringProperties ??= new ObservableCollection<string>();
            return _liveFilteringProperties;
        }
    }

    ObservableCollection<string> ICollectionViewLiveShaping.LiveGroupingProperties
    {
        get
        {
            if (ProxiedView is ICollectionViewLiveShaping cvls)
                return cvls.LiveGroupingProperties;

            // use a dummy collection.  Its elements are ignored, but at least it won't crash.
            _liveGroupingProperties ??= new ObservableCollection<string>();
            return _liveGroupingProperties;
        }
    }


    NewItemPlaceholderPosition IEditableCollectionView.NewItemPlaceholderPosition
    {
        get
        {
            if (ProxiedView is IEditableCollectionView ecv) return ecv.NewItemPlaceholderPosition;

            return NewItemPlaceholderPosition.None;
        }
        set
        {
            if (ProxiedView is IEditableCollectionView ecv)
                ecv.NewItemPlaceholderPosition = value;
            else
                throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedForView,
                    "NewItemPlaceholderPosition"));
        }
    }

    bool IEditableCollectionView.CanAddNew
    {
        get
        {
            if (ProxiedView is IEditableCollectionView ecv) return ecv.CanAddNew;

            return false;
        }
    }

    object IEditableCollectionView.AddNew()
    {
        if (ProxiedView is IEditableCollectionView ecv) return ecv.AddNew();

        throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedForView, "AddNew"));
    }


    void IEditableCollectionView.CommitNew()
    {
        if (ProxiedView is IEditableCollectionView ecv)
            ecv.CommitNew();
        else
            throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedForView, "CommitNew"));
    }

    void IEditableCollectionView.CancelNew()
    {
        if (ProxiedView is IEditableCollectionView ecv)
            ecv.CancelNew();
        else
            throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedForView, "CancelNew"));
    }

    bool IEditableCollectionView.IsAddingNew
    {
        get
        {
            if (ProxiedView is IEditableCollectionView ecv) return ecv.IsAddingNew;

            return false;
        }
    }

    object IEditableCollectionView.CurrentAddItem
    {
        get
        {
            if (ProxiedView is IEditableCollectionView ecv) return ecv.CurrentAddItem;

            return null;
        }
    }


    bool IEditableCollectionView.CanRemove
    {
        get
        {
            if (ProxiedView is IEditableCollectionView ecv) return ecv.CanRemove;

            return false;
        }
    }

    void IEditableCollectionView.RemoveAt(int index)
    {
        if (ProxiedView is IEditableCollectionView ecv)
            ecv.RemoveAt(index);
        else
            throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedForView, "RemoveAt"));
    }

    void IEditableCollectionView.Remove(object item)
    {
        if (ProxiedView is IEditableCollectionView ecv)
            ecv.Remove(item);
        else
            throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedForView, "Remove"));
    }


    void IEditableCollectionView.EditItem(object item)
    {
        if (ProxiedView is IEditableCollectionView ecv)
            ecv.EditItem(item);
        else
            throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedForView, "EditItem"));
    }

    void IEditableCollectionView.CommitEdit()
    {
        if (ProxiedView is IEditableCollectionView ecv)
            ecv.CommitEdit();
        else
            throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedForView, "CommitEdit"));
    }

    void IEditableCollectionView.CancelEdit()
    {
        if (ProxiedView is IEditableCollectionView ecv)
            ecv.CancelEdit();
        else
            throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedForView, "CancelEdit"));
    }

    bool IEditableCollectionView.CanCancelEdit
    {
        get
        {
            if (ProxiedView is IEditableCollectionView ecv) return ecv.CanCancelEdit;

            return false;
        }
    }

    bool IEditableCollectionView.IsEditingItem
    {
        get
        {
            if (ProxiedView is IEditableCollectionView ecv) return ecv.IsEditingItem;

            return false;
        }
    }

    object IEditableCollectionView.CurrentEditItem
    {
        get
        {
            if (ProxiedView is IEditableCollectionView ecv) return ecv.CurrentEditItem;

            return null;
        }
    }


    bool IEditableCollectionViewAddNewItem.CanAddNewItem
    {
        get
        {
            if (ProxiedView is IEditableCollectionViewAddNewItem ani) return ani.CanAddNewItem;

            return false;
        }
    }

    object IEditableCollectionViewAddNewItem.AddNewItem(object newItem)
    {
        if (ProxiedView is IEditableCollectionViewAddNewItem ani) return ani.AddNewItem(newItem);

        throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedForView, "AddNewItem"));
    }


    ReadOnlyCollection<ItemPropertyInfo> IItemProperties.ItemProperties
    {
        get
        {
            if (ProxiedView is IItemProperties iip) return iip.ItemProperties;

            return null;
        }
    }

    public override bool Contains(object item)
    {
        return ProxiedView.Contains(item);
    }

    public override void Refresh()
    {
        var indexer = Interlocked.Exchange(ref _indexer, null);
        indexer?.Invalidate();

        ProxiedView.Refresh();
    }

    public override IDisposable DeferRefresh()
    {
        return ProxiedView.DeferRefresh();
    }

    public override bool MoveCurrentToFirst()
    {
        return ProxiedView.MoveCurrentToFirst();
    }

    public override bool MoveCurrentToPrevious()
    {
        return ProxiedView.MoveCurrentToPrevious();
    }

    public override bool MoveCurrentToNext()
    {
        return ProxiedView.MoveCurrentToNext();
    }

    public override bool MoveCurrentToLast()
    {
        return ProxiedView.MoveCurrentToLast();
    }

    public override bool MoveCurrentTo(object item)
    {
        return ProxiedView.MoveCurrentTo(item);
    }

    public override bool MoveCurrentToPosition(int position)
    {
        //
        // If the index is out of range here, I'll let the
        // ProxiedView be the one to make that determination.
        //
        return ProxiedView.MoveCurrentToPosition(position);
    }

    public override event CurrentChangingEventHandler CurrentChanging
    {
        add => PrivateCurrentChanging += value;
        remove => PrivateCurrentChanging -= value;
    }

    public override event EventHandler CurrentChanged
    {
        add => PrivateCurrentChanged += value;
        remove => PrivateCurrentChanged -= value;
    }


    public override int IndexOf(object item)
    {
        return EnumerableWrapper.IndexOf(item);
    }

    public override bool PassesFilter(object item)
    {
        if (ProxiedView.CanFilter && ProxiedView.Filter != null &&
            item != NewItemPlaceholder && item != ((IEditableCollectionView)this).CurrentAddItem)
            return ProxiedView.Filter(item);

        return true;
    }

    public override object GetItemAt(int index)
    {
        // only check lower bound because Count could be expensive
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        return EnumerableWrapper[index];
    }

    public override void DetachFromSourceCollection()
    {
        if (ProxiedView != null)
        {
            ProxiedView.CollectionChanged -= _OnViewChanged;

            ProxiedView.CurrentChanging -= _OnCurrentChanging;
            ProxiedView.CurrentChanged -= _OnCurrentChanged;

            var ipc = ProxiedView as INotifyPropertyChanged;
            ipc?.PropertyChanged -= _OnPropertyChanged;

            ProxiedView = null;
        }

        base.DetachFromSourceCollection();
    }


    protected override IEnumerator GetEnumerator()
    {
        return ProxiedView.GetEnumerator();
    }


    internal override void GetCollectionChangedSources(int level, Action<int, object, bool?, List<string>> format,
        List<string> sources)
    {
        format(level, this, false, sources);
        if (ProxiedView != null)
        {
            format(level + 1, ProxiedView, true, sources);

            object collection = ProxiedView.SourceCollection;
            if (collection != null) format(level + 2, collection, null, sources);
        }
    }


    private void _OnPropertyChanged(object sender, PropertyChangedEventArgs args)
    {
        OnPropertyChanged(args);
    }

    private void _OnViewChanged(object sender, NotifyCollectionChangedEventArgs args)
    {
        //             VerifyAccess();    // will throw an exception if caller is not in correct UiContext

        OnCollectionChanged(args);
    }

    private void _OnCurrentChanging(object sender, CurrentChangingEventArgs args)
    {
        //             VerifyAccess();    // will throw an exception if caller is not in correct UiContext

        if (PrivateCurrentChanging != null)
            PrivateCurrentChanging(this, args);
    }

    private void _OnCurrentChanged(object sender, EventArgs args)
    {
        //             VerifyAccess();    // will throw an exception if caller is not in correct UiContext

        if (PrivateCurrentChanged != null)
            PrivateCurrentChanged(this, args);
    }

    private event CurrentChangingEventHandler PrivateCurrentChanging;
    private event EventHandler PrivateCurrentChanged;
}