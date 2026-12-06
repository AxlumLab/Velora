// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: ItemCollection holds the list of items that constitute the content of a ItemsControl.
//
// See specs at ItemsControl.mht
//              model tree -- design.doc
//


using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;
using MS.Internal.Controls;
using MS.Internal.Data;
using MS.Internal.KnownBoxes;
using MS.Internal.Utility;
// for CollectionContainer
// for IndexedEnumerable
// for BooleanBoxes


namespace System.Windows.Controls;

[Localizability(LocalizationCategory.Ignore)]
public sealed class ItemCollection : CollectionView, IList, IEditableCollectionViewAddNewItem,
    ICollectionViewLiveShaping, IItemProperties, IWeakEventListener
{
    private readonly int _defaultCapacity = 16;

    private readonly WeakReference _modelParent; // use WeakRef to avoid leaking the parent
    private IDisposable _deferInnerRefresh;

    private int _deferLevel;


    private InnerItemCollectionView _internalView; // direct-mode list and view
    private bool _isInitializing; // when true, ItemCollection does not listen to events of _collectionView

    private ShapingStorage _shapingStorage;

    // ItemCollection cannot be created standalone, it is created by ItemsControl

    internal ItemCollection(DependencyObject modelParent)
        : base(EmptyEnumerable.Instance, false)
    {
        _modelParent = new WeakReference(modelParent);
    }

    internal ItemCollection(FrameworkElement modelParent, int capacity)
        : base(EmptyEnumerable.Instance, false)
    {
        _defaultCapacity = capacity;
        _modelParent = new WeakReference(modelParent);
    }

    public override bool IsEmpty
    {
        get
        {
            if (!EnsureCollectionView())
                return true;

            VerifyRefreshNotDeferred();

            return CollectionView.IsEmpty;
        }
    }

    public override IEnumerable SourceCollection
    {
        get
        {
            if (IsUsingItemsSource) return ItemsSource;

            EnsureInternalView();
            return this;
        }
    }

    public override bool NeedsRefresh => EnsureCollectionView() ? CollectionView.NeedsRefresh : false;

    public override SortDescriptionCollection SortDescriptions
    {
        get
        {
            // always hand out this ItemCollection's SortDescription collection;
            // in ItemsSource mode the inner collection view will be kept in synch with this collection
            if (MySortDescriptions == null)
            {
                MySortDescriptions = new SortDescriptionCollection();
                if (CollectionView != null)
                    // no need to do this under the monitor - we haven't hooked up events yet
                    CloneList(MySortDescriptions, CollectionView.SortDescriptions);

                ((INotifyCollectionChanged)MySortDescriptions).CollectionChanged += SortDescriptionsChanged;
            }

            return MySortDescriptions;
        }
    }

    public override bool CanSort => EnsureCollectionView() ? CollectionView.CanSort : true;


    public override Predicate<object> Filter
    {
        get => EnsureCollectionView() ? CollectionView.Filter : MyFilter;
        set
        {
            MyFilter = value;
            CollectionView?.Filter = value;
        }
    }

    public override bool CanFilter => EnsureCollectionView() ? CollectionView.CanFilter : true;

    public override bool CanGroup => EnsureCollectionView() ? CollectionView.CanGroup : false;

    public override ObservableCollection<GroupDescription> GroupDescriptions
    {
        get
        {
            // always hand out this ItemCollection's GroupDescription collection;
            // in ItemsSource mode the inner collection view will be kept in synch with this collection
            if (MyGroupDescriptions == null)
            {
                MyGroupDescriptions = new ObservableCollection<GroupDescription>();
                if (CollectionView != null)
                    // no need to do this under the monitor - we haven't hooked up events yet
                    CloneList(MyGroupDescriptions, CollectionView.GroupDescriptions);

                ((INotifyCollectionChanged)MyGroupDescriptions).CollectionChanged += GroupDescriptionsChanged;
            }

            return MyGroupDescriptions;
        }
    }

    public override ReadOnlyObservableCollection<object> Groups =>
        EnsureCollectionView() ? CollectionView.Groups : null;


    public override int CurrentPosition
    {
        get
        {
            if (!EnsureCollectionView())
                return -1;

            VerifyRefreshNotDeferred();

            return CollectionView.CurrentPosition;
        }
    }

    public override object CurrentItem
    {
        get
        {
            if (!EnsureCollectionView())
                return null;

            VerifyRefreshNotDeferred();

            return CollectionView.CurrentItem;
        }
    }

    public override bool IsCurrentAfterLast
    {
        get
        {
            if (!EnsureCollectionView())
                return false;

            VerifyRefreshNotDeferred();

            return CollectionView.IsCurrentAfterLast;
        }
    }

    public override bool IsCurrentBeforeFirst
    {
        get
        {
            if (!EnsureCollectionView())
                return false;

            VerifyRefreshNotDeferred();

            return CollectionView.IsCurrentBeforeFirst;
        }
    }


    internal DependencyObject ModelParent => (DependencyObject)_modelParent.Target;

    internal FrameworkElement ModelParentFE => ModelParent as FrameworkElement;

    // Read-only property used by ItemsControl
    internal IEnumerable ItemsSource { get; private set; }

    internal bool IsUsingItemsSource { get; private set; }

    internal CollectionView CollectionView { get; private set; }

    internal IEnumerator LogicalChildren
    {
        get
        {
            EnsureInternalView();
            return _internalView.LogicalChildren;
        }
    }


    private new bool IsRefreshDeferred => _deferLevel > 0;


    private bool IsShapingActive => _shapingStorage != null;


    private SortDescriptionCollection MySortDescriptions
    {
        get => IsShapingActive ? _shapingStorage._sort : null;
        set
        {
            EnsureShapingStorage();
            _shapingStorage._sort = value;
        }
    }

    private bool IsSortingSet
    {
        get => IsShapingActive ? _shapingStorage._isSortingSet : false;
        set
        {
            Debug.Assert(IsShapingActive, "Shaping storage not available");
            _shapingStorage._isSortingSet = value;
        }
    }

    private MonitorWrapper SortDescriptionsMonitor
    {
        get
        {
            _shapingStorage._sortDescriptionsMonitor ??= new MonitorWrapper();
            return _shapingStorage._sortDescriptionsMonitor;
        }
    }


    private Predicate<object> MyFilter
    {
        get => IsShapingActive ? _shapingStorage._filter : null;
        set
        {
            EnsureShapingStorage();
            _shapingStorage._filter = value;
        }
    }


    private ObservableCollection<GroupDescription> MyGroupDescriptions
    {
        get => IsShapingActive ? _shapingStorage._groupBy : null;
        set
        {
            EnsureShapingStorage();
            _shapingStorage._groupBy = value;
        }
    }

    private bool IsGroupingSet
    {
        get => IsShapingActive ? _shapingStorage._isGroupingSet : false;
        set
        {
            if (IsShapingActive)
                _shapingStorage._isGroupingSet = value;
            else
                Debug.Assert(!value, "Shaping storage not available");
        }
    }

    private MonitorWrapper GroupDescriptionsMonitor
    {
        get
        {
            _shapingStorage._groupDescriptionsMonitor ??= new MonitorWrapper();
            return _shapingStorage._groupDescriptionsMonitor;
        }
    }


    private bool? MyIsLiveSorting
    {
        get => IsShapingActive ? _shapingStorage._isLiveSorting : null;
        set
        {
            EnsureShapingStorage();
            _shapingStorage._isLiveSorting = value;
        }
    }

    private ObservableCollection<string> MyLiveSortingProperties
    {
        get => IsShapingActive ? _shapingStorage._liveSortingProperties : null;
        set
        {
            EnsureShapingStorage();
            _shapingStorage._liveSortingProperties = value;
        }
    }

    private bool IsLiveSortingSet
    {
        get => IsShapingActive ? _shapingStorage._isLiveSortingSet : false;
        set
        {
            Debug.Assert(IsShapingActive, "Shaping storage not available");
            _shapingStorage._isLiveSortingSet = value;
        }
    }

    private MonitorWrapper LiveSortingMonitor
    {
        get
        {
            _shapingStorage._liveSortingMonitor ??= new MonitorWrapper();
            return _shapingStorage._liveSortingMonitor;
        }
    }


    private bool? MyIsLiveFiltering
    {
        get => IsShapingActive ? _shapingStorage._isLiveFiltering : null;
        set
        {
            EnsureShapingStorage();
            _shapingStorage._isLiveFiltering = value;
        }
    }

    private ObservableCollection<string> MyLiveFilteringProperties
    {
        get => IsShapingActive ? _shapingStorage._liveFilteringProperties : null;
        set
        {
            EnsureShapingStorage();
            _shapingStorage._liveFilteringProperties = value;
        }
    }

    private bool IsLiveFilteringSet
    {
        get => IsShapingActive ? _shapingStorage._isLiveFilteringSet : false;
        set
        {
            Debug.Assert(IsShapingActive, "Shaping storage not available");
            _shapingStorage._isLiveFilteringSet = value;
        }
    }

    private MonitorWrapper LiveFilteringMonitor
    {
        get
        {
            _shapingStorage._liveFilteringMonitor ??= new MonitorWrapper();
            return _shapingStorage._liveFilteringMonitor;
        }
    }


    private bool? MyIsLiveGrouping
    {
        get => IsShapingActive ? _shapingStorage._isLiveGrouping : null;
        set
        {
            EnsureShapingStorage();
            _shapingStorage._isLiveGrouping = value;
        }
    }

    private ObservableCollection<string> MyLiveGroupingProperties
    {
        get => IsShapingActive ? _shapingStorage._liveGroupingProperties : null;
        set
        {
            EnsureShapingStorage();
            _shapingStorage._liveGroupingProperties = value;
        }
    }

    private bool IsLiveGroupingSet
    {
        get => IsShapingActive ? _shapingStorage._isLiveGroupingSet : false;
        set
        {
            Debug.Assert(IsShapingActive, "Shaping storage not available");
            _shapingStorage._isLiveGroupingSet = value;
        }
    }

    private MonitorWrapper LiveGroupingMonitor
    {
        get
        {
            _shapingStorage._liveGroupingMonitor ??= new MonitorWrapper();
            return _shapingStorage._liveGroupingMonitor;
        }
    }


    public bool CanChangeLiveSorting =>
        CollectionView is ICollectionViewLiveShaping cvls ? cvls.CanChangeLiveSorting : false;

    public bool CanChangeLiveFiltering =>
        CollectionView is ICollectionViewLiveShaping cvls ? cvls.CanChangeLiveFiltering : false;

    public bool CanChangeLiveGrouping =>
        CollectionView is ICollectionViewLiveShaping cvls ? cvls.CanChangeLiveGrouping : false;


    public bool? IsLiveSorting
    {
        get
        {
            var cvls = CollectionView as ICollectionViewLiveShaping;
            return cvls?.IsLiveSorting;
        }
        set
        {
            MyIsLiveSorting = value;
            if (CollectionView is ICollectionViewLiveShaping cvls && cvls.CanChangeLiveSorting)
                cvls.IsLiveSorting = value;
        }
    }

    public bool? IsLiveFiltering
    {
        get
        {
            var cvls = CollectionView as ICollectionViewLiveShaping;
            return cvls?.IsLiveFiltering;
        }
        set
        {
            MyIsLiveFiltering = value;
            if (CollectionView is ICollectionViewLiveShaping cvls && cvls.CanChangeLiveFiltering)
                cvls.IsLiveFiltering = value;
        }
    }

    public bool? IsLiveGrouping
    {
        get
        {
            var cvls = CollectionView as ICollectionViewLiveShaping;
            return cvls?.IsLiveGrouping;
        }
        set
        {
            MyIsLiveGrouping = value;
            if (CollectionView is ICollectionViewLiveShaping cvls && cvls.CanChangeLiveGrouping)
                cvls.IsLiveGrouping = value;
        }
    }


    public ObservableCollection<string> LiveSortingProperties
    {
        get
        {
            // always hand out this ItemCollection's LiveSortingProperties collection;
            // in ItemsSource mode the inner collection view will be kept in synch with this collection
            if (MyLiveSortingProperties == null)
            {
                MyLiveSortingProperties = new ObservableCollection<string>();
                if (CollectionView is ICollectionViewLiveShaping icvls)
                    // no need to do this under the monitor - we haven't hooked up events yet
                    CloneList(MyLiveSortingProperties, icvls.LiveSortingProperties);

                ((INotifyCollectionChanged)MyLiveSortingProperties).CollectionChanged += LiveSortingChanged;
            }

            return MyLiveSortingProperties;
        }
    }

    public ObservableCollection<string> LiveFilteringProperties
    {
        get
        {
            // always hand out this ItemCollection's LiveFilteringProperties collection;
            // in ItemsSource mode the inner collection view will be kept in synch with this collection
            if (MyLiveFilteringProperties == null)
            {
                MyLiveFilteringProperties = new ObservableCollection<string>();
                if (CollectionView is ICollectionViewLiveShaping icvls)
                    // no need to do this under the monitor - we haven't hooked up events yet
                    CloneList(MyLiveFilteringProperties, icvls.LiveFilteringProperties);

                ((INotifyCollectionChanged)MyLiveFilteringProperties).CollectionChanged += LiveFilteringChanged;
            }

            return MyLiveFilteringProperties;
        }
    }

    public ObservableCollection<string> LiveGroupingProperties
    {
        get
        {
            // always hand out this ItemCollection's LiveGroupingProperties collection;
            // in ItemsSource mode the inner collection view will be kept in synch with this collection
            if (MyLiveGroupingProperties == null)
            {
                MyLiveGroupingProperties = new ObservableCollection<string>();
                if (CollectionView is ICollectionViewLiveShaping icvls)
                    // no need to do this under the monitor - we haven't hooked up events yet
                    CloneList(MyLiveGroupingProperties, icvls.LiveGroupingProperties);

                ((INotifyCollectionChanged)MyLiveGroupingProperties).CollectionChanged += LiveGroupingChanged;
            }

            return MyLiveGroupingProperties;
        }
    }


    NewItemPlaceholderPosition IEditableCollectionView.NewItemPlaceholderPosition
    {
        get
        {
            if (CollectionView is IEditableCollectionView ecv) return ecv.NewItemPlaceholderPosition;

            return NewItemPlaceholderPosition.None;
        }
        set
        {
            if (CollectionView is IEditableCollectionView ecv)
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
            if (CollectionView is IEditableCollectionView ecv) return ecv.CanAddNew;

            return false;
        }
    }

    object IEditableCollectionView.AddNew()
    {
        if (CollectionView is IEditableCollectionView ecv) return ecv.AddNew();

        throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedForView, "AddNew"));
    }


    void IEditableCollectionView.CommitNew()
    {
        if (CollectionView is IEditableCollectionView ecv)
            ecv.CommitNew();
        else
            throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedForView, "CommitNew"));
    }

    void IEditableCollectionView.CancelNew()
    {
        if (CollectionView is IEditableCollectionView ecv)
            ecv.CancelNew();
        else
            throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedForView, "CancelNew"));
    }

    bool IEditableCollectionView.IsAddingNew
    {
        get
        {
            if (CollectionView is IEditableCollectionView ecv) return ecv.IsAddingNew;

            return false;
        }
    }

    object IEditableCollectionView.CurrentAddItem
    {
        get
        {
            if (CollectionView is IEditableCollectionView ecv) return ecv.CurrentAddItem;

            return null;
        }
    }


    bool IEditableCollectionView.CanRemove
    {
        get
        {
            if (CollectionView is IEditableCollectionView ecv) return ecv.CanRemove;

            return false;
        }
    }

    void IEditableCollectionView.RemoveAt(int index)
    {
        if (CollectionView is IEditableCollectionView ecv)
            ecv.RemoveAt(index);
        else
            throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedForView, "RemoveAt"));
    }

    void IEditableCollectionView.Remove(object item)
    {
        if (CollectionView is IEditableCollectionView ecv)
            ecv.Remove(item);
        else
            throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedForView, "Remove"));
    }


    void IEditableCollectionView.EditItem(object item)
    {
        if (CollectionView is IEditableCollectionView ecv)
            ecv.EditItem(item);
        else
            throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedForView, "EditItem"));
    }

    void IEditableCollectionView.CommitEdit()
    {
        if (CollectionView is IEditableCollectionView ecv)
            ecv.CommitEdit();
        else
            throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedForView, "CommitEdit"));
    }

    void IEditableCollectionView.CancelEdit()
    {
        if (CollectionView is IEditableCollectionView ecv)
            ecv.CancelEdit();
        else
            throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedForView, "CancelEdit"));
    }

    bool IEditableCollectionView.CanCancelEdit
    {
        get
        {
            if (CollectionView is IEditableCollectionView ecv) return ecv.CanCancelEdit;

            return false;
        }
    }

    bool IEditableCollectionView.IsEditingItem
    {
        get
        {
            if (CollectionView is IEditableCollectionView ecv) return ecv.IsEditingItem;

            return false;
        }
    }

    object IEditableCollectionView.CurrentEditItem
    {
        get
        {
            if (CollectionView is IEditableCollectionView ecv) return ecv.CurrentEditItem;

            return null;
        }
    }


    bool IEditableCollectionViewAddNewItem.CanAddNewItem
    {
        get
        {
            if (CollectionView is IEditableCollectionViewAddNewItem ani) return ani.CanAddNewItem;

            return false;
        }
    }

    object IEditableCollectionViewAddNewItem.AddNewItem(object newItem)
    {
        if (CollectionView is IEditableCollectionViewAddNewItem ani) return ani.AddNewItem(newItem);

        throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedForView, "AddNewItem"));
    }


    ReadOnlyCollection<ItemPropertyInfo> IItemProperties.ItemProperties
    {
        get
        {
            if (CollectionView is IItemProperties iip) return iip.ItemProperties;

            return null;
        }
    }

    public int Add(object newItem)
    {
        CheckIsUsingInnerView();
        var index = _internalView.Add(newItem);
        ModelParent.SetValue(ItemsControl.HasItemsPropertyKey, BooleanBoxes.TrueBox);
        return index;
    }

    public void Clear()
    {
        // Not using CheckIsUsingInnerView() because we don't want to create internal list

        VerifyRefreshNotDeferred();

        if (IsUsingItemsSource) throw new InvalidOperationException(SR.ItemsSourceInUse);

        _internalView?.Clear();
        ModelParent.ClearValue(ItemsControl.HasItemsPropertyKey);
    }

    public override bool Contains(object containItem)
    {
        if (!EnsureCollectionView())
            return false;

        VerifyRefreshNotDeferred();

        return CollectionView.Contains(containItem);
    }

    public void CopyTo(Array array, int index)
    {
        ArgumentNullException.ThrowIfNull(array);
        if (array.Rank > 1)
            throw new ArgumentException(SR.BadTargetArray, nameof(array)); // array is multidimensional.
        ArgumentOutOfRangeException.ThrowIfNegative(index);

        // use the view instead of the collection, because it may have special sort/filter
        if (!EnsureCollectionView())
            return; // there is no collection (bind returned no collection) and therefore nothing to copy

        VerifyRefreshNotDeferred();

        IndexedEnumerable.CopyTo(CollectionView, array, index);
    }

    public override int IndexOf(object item)
    {
        if (!EnsureCollectionView())
            return -1;

        VerifyRefreshNotDeferred();

        return CollectionView.IndexOf(item);
    }


    public void Insert(int insertIndex, object insertItem)
    {
        CheckIsUsingInnerView();
        _internalView.Insert(insertIndex, insertItem);
        ModelParent.SetValue(ItemsControl.HasItemsPropertyKey, BooleanBoxes.TrueBox);
    }

    public void Remove(object removeItem)
    {
        CheckIsUsingInnerView();
        _internalView.Remove(removeItem);
        if (IsEmpty) ModelParent.ClearValue(ItemsControl.HasItemsPropertyKey);
    }

    public void RemoveAt(int removeIndex)
    {
        CheckIsUsingInnerView();
        _internalView.RemoveAt(removeIndex);
        if (IsEmpty) ModelParent.ClearValue(ItemsControl.HasItemsPropertyKey);
    }


    public override int Count
    {
        get
        {
            if (!EnsureCollectionView())
                return 0;

            VerifyRefreshNotDeferred();

            return CollectionView.Count;
        }
    }

    public object this[int index]
    {
        get => GetItemAt(index);
        set
        {
            CheckIsUsingInnerView();

            ArgumentOutOfRangeException.ThrowIfNegative(index);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, _internalView.Count);

            _internalView[index] = value;
        }
    }

    bool ICollection.IsSynchronized => false;

    object ICollection.SyncRoot
    {
        get
        {
            if (IsUsingItemsSource)
                // see discussion in XML comment above.
                throw new NotSupportedException(SR.ItemCollectionShouldUseInnerSyncRoot);

            return _internalView.SyncRoot;
        }
    }

    bool IList.IsFixedSize => IsUsingItemsSource;

    bool IList.IsReadOnly => IsUsingItemsSource;

    bool IWeakEventListener.ReceiveWeakEvent(Type managerType, object sender, EventArgs e)
    {
        return false; // this method is no longer used (but must remain, for compat)
    }


    // These currency methods do not call OKToChangeCurrent() because
    // ItemCollection already picks up and forwards the CurrentChanging
    // event from the inner _collectionView.

    public override bool MoveCurrentToFirst()
    {
        if (!EnsureCollectionView())
            return false;

        VerifyRefreshNotDeferred();

        return CollectionView.MoveCurrentToFirst();
    }

    public override bool MoveCurrentToNext()
    {
        if (!EnsureCollectionView())
            return false;

        VerifyRefreshNotDeferred();

        return CollectionView.MoveCurrentToNext();
    }

    public override bool MoveCurrentToPrevious()
    {
        if (!EnsureCollectionView())
            return false;

        VerifyRefreshNotDeferred();

        return CollectionView.MoveCurrentToPrevious();
    }

    public override bool MoveCurrentToLast()
    {
        if (!EnsureCollectionView())
            return false;

        VerifyRefreshNotDeferred();

        return CollectionView.MoveCurrentToLast();
    }

    public override bool MoveCurrentTo(object item)
    {
        if (!EnsureCollectionView())
            return false;

        VerifyRefreshNotDeferred();

        return CollectionView.MoveCurrentTo(item);
    }

    public override bool MoveCurrentToPosition(int position)
    {
        if (!EnsureCollectionView())
            return false;

        VerifyRefreshNotDeferred();

        return CollectionView.MoveCurrentToPosition(position);
    }


    protected override IEnumerator GetEnumerator()
    {
        if (!EnsureCollectionView())
            return EmptyEnumerator.Instance;

        return ((IEnumerable)CollectionView).GetEnumerator();
    }

    public override object GetItemAt(int index)
    {
        // only check lower bound because Count could be expensive
        ArgumentOutOfRangeException.ThrowIfNegative(index);

        VerifyRefreshNotDeferred();

        if (!EnsureCollectionView())
            throw new InvalidOperationException(SR.ItemCollectionHasNoCollection);

        if (CollectionView == _internalView)
            // check upper bound here because we know it's not expensive
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, _internalView.Count);

        return CollectionView.GetItemAt(index);
    }


    public override bool PassesFilter(object item)
    {
        if (!EnsureCollectionView())
            return true;
        return CollectionView.PassesFilter(item);
    }

    protected override void RefreshOverride()
    {
        if (CollectionView != null)
        {
            if (CollectionView.NeedsRefresh)
                CollectionView.Refresh();
            else
                // if the view is up to date, we only need to raise the Reset event
                OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        }
    }

    public override IDisposable DeferRefresh()
    {
        // if already deferred (level > 0) and there is a _collectionView, there should be a _deferInnerRefresh
        Debug.Assert(_deferLevel == 0 || CollectionView == null || _deferInnerRefresh != null);

        // if not already deferred, there should NOT be a _deferInnerRefresh
        Debug.Assert(_deferLevel != 0 || _deferInnerRefresh == null);

        if (_deferLevel == 0 && CollectionView != null) _deferInnerRefresh = CollectionView.DeferRefresh();

        ++_deferLevel; // do this after inner DeferRefresh, in case it throws

        return new DeferHelper(this);
    }

    // This puts the ItemCollection into ItemsSource mode.
    internal void SetItemsSource(IEnumerable value, Func<object, object> GetSourceItem = null)
    {
        // Allow this while refresh is deferred.

        // If we're switching from Normal mode, first make sure it's legal.
        if (!IsUsingItemsSource && _internalView != null && _internalView.RawCount > 0)
            throw new InvalidOperationException(SR.CannotUseItemsSource);

        ItemsSource = value;
        IsUsingItemsSource = true;

        SetCollectionView(CollectionViewSource.GetDefaultCollectionView(ItemsSource, ModelParent, GetSourceItem));
    }

    // This returns ItemCollection to direct mode.
    internal void ClearItemsSource()
    {
        if (IsUsingItemsSource)
        {
            // return to normal mode
            ItemsSource = null;
            IsUsingItemsSource = false;

            SetCollectionView(_internalView); // it's ok if _internalView is null; just like uninitialized
        }
        // already in normal mode - no-op
    }

    internal void BeginInit()
    {
        Debug.Assert(!_isInitializing);
        _isInitializing = true;
        if (CollectionView != null) // disconnect from collectionView to cut extraneous events
            UnhookCollectionView(CollectionView);
    }

    internal void EndInit()
    {
        Debug.Assert(_isInitializing);
        EnsureCollectionView();
        _isInitializing = false; // now we allow collectionView to be hooked up again
        if (CollectionView != null)
        {
            HookCollectionView(CollectionView);
            Refresh(); // apply any sort or filter for the first time
        }
    }

    internal override void GetCollectionChangedSources(int level, Action<int, object, bool?, List<string>> format,
        List<string> sources)
    {
        format(level, this, false, sources);
        CollectionView?.GetCollectionChangedSources(level + 1, format, sources);
    }


    // ===== Lazy creation of InternalView =====
    // When ItemCollection is instantiated, it is uninitialized (_collectionView == null).
    // It remains so until SetItemsSource() puts it into ItemsSource mode
    // or a modifying method call such as Add() or Insert() puts it into direct mode.

    // Several ItemCollection methods check EnsureCollectionView, which returns false if
    // (_collectionView == null) and (InternalView == null), and it can mean two things:
    //   1) ItemCollection is uninitialized
    //   2) ItemsControl is in ItemsSource mode, but the ItemsSource binding returned null
    // for either of these cases, a reasonable default return value or behavior is provided.

    // EnsureCollectionView() will set _collectionView to the InternalView if the mode is correct.
    private bool EnsureCollectionView()
    {
        if (CollectionView == null && !IsUsingItemsSource && _internalView != null)
        {
            // If refresh is not necessary, fake initialization so that SetCollectionView
            // doesn't raise a refresh event.
            if (_internalView.IsEmpty)
            {
                var wasInitializing = _isInitializing;
                _isInitializing = true;
                SetCollectionView(_internalView);
                _isInitializing = wasInitializing;
            }
            else
            {
                SetCollectionView(_internalView);
            }

            // If we're not in Begin/End Init, now's a good time to hook up listeners
            if (!_isInitializing)
                HookCollectionView(CollectionView);
        }

        return CollectionView != null;
    }

    private void EnsureInternalView()
    {
        // lazy creation of the InnerItemCollectionView
        _internalView ??= new InnerItemCollectionView(_defaultCapacity, this);
    }

    // Change the collection view in use, unhook/hook event handlers
    private void SetCollectionView(CollectionView view)
    {
        if (CollectionView == view)
            return;

        if (CollectionView != null)
        {
            // Unhook events first, to avoid unnecessary refresh while it is still the active view.
            if (!_isInitializing)
                UnhookCollectionView(CollectionView);

            if (IsRefreshDeferred) // we've been deferring refresh on the _collectionView
            {
                // end defer refresh on the _collectionView that we're letting go
                _deferInnerRefresh.Dispose();
                _deferInnerRefresh = null;
            }
        }

        var raiseReset = false;
        CollectionView = view;
        InvalidateEnumerableWrapper();

        if (CollectionView != null)
        {
            _deferInnerRefresh = CollectionView.DeferRefresh();

            ApplySortFilterAndGroup();

            // delay event hook-up when initializing.  see BeginInit() and EndInit().
            if (!_isInitializing)
                HookCollectionView(CollectionView);

            if (!IsRefreshDeferred)
            {
                // make sure we get at least one refresh
                raiseReset = !CollectionView.NeedsRefresh;

                _deferInnerRefresh.Dispose(); // This fires refresh event that should reach ItemsControl listeners
                _deferInnerRefresh = null;
            }
            // when refresh is deferred, we hold on to the inner DeferRefresh until EndDefer()
        }
        else // ItemsSource binding returned null
        {
            if (!IsRefreshDeferred) raiseReset = true;
        }

        if (raiseReset)
            // notify listeners that the view is changed
            OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));

        // with a new view, we have new live shaping behavior
        OnPropertyChanged(new PropertyChangedEventArgs(nameof(IsLiveSorting)));
        OnPropertyChanged(new PropertyChangedEventArgs(nameof(IsLiveFiltering)));
        OnPropertyChanged(new PropertyChangedEventArgs(nameof(IsLiveGrouping)));
    }

    private void ApplySortFilterAndGroup()
    {
        if (!IsShapingActive)
            return;

        // Only apply sort/filter/group if new view supports it and ItemCollection has real values
        if (CollectionView.CanSort)
        {
            // if user has added SortDescriptions to this.SortDescriptions, those settings get pushed to
            // the newly attached collection view
            // if no SortDescriptions are set on ItemCollection,
            // the inner collection view's .SortDescriptions gets copied to this.SortDescriptions
            // when switching back to direct mode and no user-set on this.SortDescriptions
            // then clear any .SortDescriptions set from previous inner collection view
            var source = IsSortingSet ? MySortDescriptions : CollectionView.SortDescriptions;
            var target = IsSortingSet ? CollectionView.SortDescriptions : MySortDescriptions;

            using (SortDescriptionsMonitor.Enter())
            {
                CloneList(target, source);
            }
        }

        if (CollectionView.CanFilter && MyFilter != null)
            CollectionView.Filter = MyFilter;

        if (CollectionView.CanGroup)
        {
            // if user has added GroupDescriptions to this.GroupDescriptions, those settings get pushed to
            // the newly attached collection view
            // if no GroupDescriptions are set on ItemCollection,
            // the inner collection view's .GroupDescriptions gets copied to this.GroupDescriptions
            // when switching back to direct mode and no user-set on this.GroupDescriptions
            // then clear any .GroupDescriptions set from previous inner collection view
            var source = IsGroupingSet ? MyGroupDescriptions : CollectionView.GroupDescriptions;
            var target = IsGroupingSet ? CollectionView.GroupDescriptions : MyGroupDescriptions;

            using (GroupDescriptionsMonitor.Enter())
            {
                CloneList(target, source);
            }
        }

        if (CollectionView is ICollectionViewLiveShaping cvls)
        {
            if (MyIsLiveSorting != null && cvls.CanChangeLiveSorting) cvls.IsLiveSorting = MyIsLiveSorting;
            if (MyIsLiveFiltering != null && cvls.CanChangeLiveFiltering) cvls.IsLiveFiltering = MyIsLiveFiltering;
            if (MyIsLiveGrouping != null && cvls.CanChangeLiveGrouping) cvls.IsLiveGrouping = MyIsLiveGrouping;
        }
    }

    private void HookCollectionView(CollectionView view)
    {
        CollectionChangedEventManager.AddHandler(view, OnViewCollectionChanged);
        CurrentChangingEventManager.AddHandler(view, OnCurrentChanging);
        CurrentChangedEventManager.AddHandler(view, OnCurrentChanged);
        PropertyChangedEventManager.AddHandler(view, OnViewPropertyChanged, string.Empty);

        var sort = view.SortDescriptions;
        if (sort != null && sort != SortDescriptionCollection.Empty)
            CollectionChangedEventManager.AddHandler(sort, OnInnerSortDescriptionsChanged);

        var group = view.GroupDescriptions;
        if (group != null) CollectionChangedEventManager.AddHandler(group, OnInnerGroupDescriptionsChanged);

        if (view is ICollectionViewLiveShaping iclvs)
        {
            var liveSortingProperties = iclvs.LiveSortingProperties;
            if (liveSortingProperties != null)
                CollectionChangedEventManager.AddHandler(liveSortingProperties, OnInnerLiveSortingChanged);

            var liveFilteringProperties = iclvs.LiveFilteringProperties;
            if (liveFilteringProperties != null)
                CollectionChangedEventManager.AddHandler(liveFilteringProperties, OnInnerLiveFilteringChanged);

            var liveGroupingProperties = iclvs.LiveGroupingProperties;
            if (liveGroupingProperties != null)
                CollectionChangedEventManager.AddHandler(liveGroupingProperties, OnInnerLiveGroupingChanged);
        }
    }

    private void UnhookCollectionView(CollectionView view)
    {
        CollectionChangedEventManager.RemoveHandler(view, OnViewCollectionChanged);
        CurrentChangingEventManager.RemoveHandler(view, OnCurrentChanging);
        CurrentChangedEventManager.RemoveHandler(view, OnCurrentChanged);
        PropertyChangedEventManager.RemoveHandler(view, OnViewPropertyChanged, string.Empty);

        var sort = view.SortDescriptions;
        if (sort != null && sort != SortDescriptionCollection.Empty)
            CollectionChangedEventManager.RemoveHandler(sort, OnInnerSortDescriptionsChanged);

        var group = view.GroupDescriptions;
        if (group != null) CollectionChangedEventManager.RemoveHandler(group, OnInnerGroupDescriptionsChanged);

        if (view is ICollectionViewLiveShaping iclvs)
        {
            var liveSortingProperties = iclvs.LiveSortingProperties;
            if (liveSortingProperties != null)
                CollectionChangedEventManager.RemoveHandler(liveSortingProperties, OnInnerLiveSortingChanged);

            var liveFilteringProperties = iclvs.LiveFilteringProperties;
            if (liveFilteringProperties != null)
                CollectionChangedEventManager.RemoveHandler(liveFilteringProperties, OnInnerLiveFilteringChanged);

            var liveGroupingProperties = iclvs.LiveGroupingProperties;
            if (liveGroupingProperties != null)
                CollectionChangedEventManager.RemoveHandler(liveGroupingProperties, OnInnerLiveGroupingChanged);
        }

        // cancel any pending AddNew or EditItem transactions
        if (CollectionView is IEditableCollectionView iev)
        {
            if (iev.IsAddingNew) iev.CancelNew();

            if (iev.IsEditingItem)
            {
                if (iev.CanCancelEdit)
                    iev.CancelEdit();
                else
                    iev.CommitEdit();
            }
        }
    }

    private void OnViewCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        // when the collection changes, the enumerator is no longer valid.
        // This should be detected by IndexedEnumerable, but isn't because
        // of bug in CollectionView (CollectionView's enumerators
        // do not invalidate after a collection change).
        // As a partial remedy discard the
        // enumerator here.
        //
        // Remove this line when the CollectionView bug is fixed.
        InvalidateEnumerableWrapper();

        // notify listeners on ItemsControl (like ItemContainerGenerator)
        OnCollectionChanged(e);
    }

    private void OnCurrentChanged(object sender, EventArgs e)
    {
        Debug.Assert(sender == CollectionView);
        OnCurrentChanged();
    }

    private void OnCurrentChanging(object sender, CurrentChangingEventArgs e)
    {
        Debug.Assert(sender == CollectionView);
        OnCurrentChanging(e);
    }

    private void OnViewPropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        OnPropertyChanged(e);
    }

    // Before any modifying access, first call CheckIsUsingInnerView() because
    // a) InternalView is lazily created
    // b) modifying access is only allowed when the InnerView is being used
    // c) modifying access is only allowed when Refresh is not deferred
    private void CheckIsUsingInnerView()
    {
        if (IsUsingItemsSource)
            throw new InvalidOperationException(SR.ItemsSourceInUse);
        EnsureInternalView();
        EnsureCollectionView();
        Debug.Assert(CollectionView != null);
        VerifyRefreshNotDeferred();
    }

    private void EndDefer()
    {
        --_deferLevel;

        if (_deferLevel == 0)
        {
            // if there is a _collectionView, there should be a _deferInnerRefresh
            Debug.Assert(CollectionView == null || _deferInnerRefresh != null);

            if (_deferInnerRefresh != null)
            {
                // set _deferInnerRefresh to null before calling Dispose,
                // in case Dispose throws an exception.
                var deferInnerRefresh = _deferInnerRefresh;
                _deferInnerRefresh = null;
                deferInnerRefresh.Dispose();
            }
            else
            {
                OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
            }
        }
    }

    // Helper to validate that we are not in the middle of a DeferRefresh
    // and throw if that is the case. The reason that this *new* version of VerifyRefreshNotDeferred
    // on ItemCollection is needed is that ItemCollection has its own *new* IsRefreshDeferred
    // which overrides IsRefreshDeferred on the base class (CollectionView), and we need to
    // be sure that we reference that member on the derived class.
    private new void VerifyRefreshNotDeferred()
    {
        // If the Refresh is being deferred to change filtering or sorting of the
        // data by this CollectionView, then CollectionView will not reflect the correct
        // state of the underlying data.

        if (IsRefreshDeferred)
            throw new InvalidOperationException(SR.NoCheckOrChangeWhenDeferred);
    }

    // SortDescription was added/removed to/from this ItemCollection.SortDescriptions, refresh CollView
    private void SortDescriptionsChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        if (SortDescriptionsMonitor.Busy)
            return;

        // if we have an inner collection view, keep its .SortDescriptions collection it up-to-date
        if (CollectionView != null && CollectionView.CanSort)
            using (SortDescriptionsMonitor.Enter())
            {
                SynchronizeCollections(e, MySortDescriptions, CollectionView.SortDescriptions);
            }

        IsSortingSet = true; // most recent change came from ItemCollection
    }

    // SortDescription was added/removed to/from inner collectionView
    private void OnInnerSortDescriptionsChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        if (!IsShapingActive || SortDescriptionsMonitor.Busy)
            return;

        // keep this ItemColl.SortDescriptions in synch with inner collection view's
        using (SortDescriptionsMonitor.Enter())
        {
            SynchronizeCollections(e, CollectionView.SortDescriptions, MySortDescriptions);
        }

        IsSortingSet = false; // most recent change came from inner collection view
    }

    // GroupDescription was added/removed to/from this ItemCollection.GroupDescriptions, refresh CollView
    private void GroupDescriptionsChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        if (GroupDescriptionsMonitor.Busy)
            return;

        // if we have an inner collection view, keep its .SortDescriptions collection it up-to-date
        if (CollectionView != null && CollectionView.CanGroup)
            using (GroupDescriptionsMonitor.Enter())
            {
                SynchronizeCollections(e, MyGroupDescriptions, CollectionView.GroupDescriptions);
            }

        IsGroupingSet = true; // most recent change came from ItemCollection
    }

    // GroupDescription was added/removed to/from inner collectionView
    private void OnInnerGroupDescriptionsChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        if (!IsShapingActive || GroupDescriptionsMonitor.Busy)
            return;

        // keep this ItemColl.GroupDescriptions in synch with inner collection view's
        using (GroupDescriptionsMonitor.Enter())
        {
            SynchronizeCollections(e, CollectionView.GroupDescriptions, MyGroupDescriptions);
        }

        IsGroupingSet = false; // most recent change came from inner collection view
    }


    // Property was added/removed to/from this ItemCollection.LiveSortingProperties, refresh CollView
    private void LiveSortingChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        if (LiveSortingMonitor.Busy)
            return;

        // if we have an inner collection view, keep its LiveSortingProperties collection in sync
        if (CollectionView is ICollectionViewLiveShaping icvls)
            using (LiveSortingMonitor.Enter())
            {
                SynchronizeCollections(e, MyLiveSortingProperties, icvls.LiveSortingProperties);
            }

        IsLiveSortingSet = true; // most recent change came from ItemCollection
    }

    // Property was added/removed to/from inner collectionView's LiveSortingProperties
    private void OnInnerLiveSortingChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        if (!IsShapingActive || LiveSortingMonitor.Busy)
            return;

        // keep this ItemColl.LiveSortingProperties in sync with inner collection view's
        if (CollectionView is ICollectionViewLiveShaping icvls)
            using (LiveSortingMonitor.Enter())
            {
                SynchronizeCollections(e, icvls.LiveSortingProperties, MyLiveSortingProperties);
            }

        IsLiveSortingSet = false; // most recent change came from inner collection view
    }


    // Property was added/removed to/from this ItemCollection.LiveFilteringProperties, refresh CollView
    private void LiveFilteringChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        if (LiveFilteringMonitor.Busy)
            return;

        // if we have an inner collection view, keep its LiveFilteringProperties collection in sync
        if (CollectionView is ICollectionViewLiveShaping icvls)
            using (LiveFilteringMonitor.Enter())
            {
                SynchronizeCollections(e, MyLiveFilteringProperties, icvls.LiveFilteringProperties);
            }

        IsLiveFilteringSet = true; // most recent change came from ItemCollection
    }

    // Property was added/removed to/from inner collectionView's LiveFilteringProperties
    private void OnInnerLiveFilteringChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        if (!IsShapingActive || LiveFilteringMonitor.Busy)
            return;

        // keep this ItemColl.LiveFilteringProperties in sync with inner collection view's
        if (CollectionView is ICollectionViewLiveShaping icvls)
            using (LiveFilteringMonitor.Enter())
            {
                SynchronizeCollections(e, icvls.LiveFilteringProperties, MyLiveFilteringProperties);
            }

        IsLiveFilteringSet = false; // most recent change came from inner collection view
    }


    // Property was added/removed to/from this ItemCollection.LiveGroupingProperties, refresh CollView
    private void LiveGroupingChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        if (LiveGroupingMonitor.Busy)
            return;

        // if we have an inner collection view, keep its LiveGroupingProperties collection in sync
        if (CollectionView is ICollectionViewLiveShaping icvls)
            using (LiveGroupingMonitor.Enter())
            {
                SynchronizeCollections(e, MyLiveGroupingProperties, icvls.LiveGroupingProperties);
            }

        IsLiveGroupingSet = true; // most recent change came from ItemCollection
    }

    // Property was added/removed to/from inner collectionView's LiveGroupingProperties
    private void OnInnerLiveGroupingChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        if (!IsShapingActive || LiveGroupingMonitor.Busy)
            return;

        // keep this ItemColl.LiveGroupingProperties in sync with inner collection view's
        if (CollectionView is ICollectionViewLiveShaping icvls)
            using (LiveGroupingMonitor.Enter())
            {
                SynchronizeCollections(e, icvls.LiveGroupingProperties, MyLiveGroupingProperties);
            }

        IsLiveGroupingSet = false; // most recent change came from inner collection view
    }


    // keep collections in sync
    private void SynchronizeCollections<T>(NotifyCollectionChangedEventArgs e, Collection<T> origin,
        Collection<T> clone)
    {
        if (clone == null)
            return; // the clone might be lazily-created

        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add:
                Debug.Assert(e.NewStartingIndex >= 0);
                if (clone.Count + e.NewItems.Count != origin.Count)
                    goto case NotifyCollectionChangedAction.Reset;
                for (var i = 0; i < e.NewItems.Count; i++) clone.Insert(e.NewStartingIndex + i, (T)e.NewItems[i]);
                break;
            case NotifyCollectionChangedAction.Remove:
                if (clone.Count - e.OldItems.Count != origin.Count)
                    goto case NotifyCollectionChangedAction.Reset;
                Debug.Assert(e.OldStartingIndex >= 0);
                for (var i = 0; i < e.OldItems.Count; i++) clone.RemoveAt(e.OldStartingIndex);
                break;

            case NotifyCollectionChangedAction.Replace:
                Debug.Assert(e.OldStartingIndex >= 0);
                if (clone.Count != origin.Count)
                    goto case NotifyCollectionChangedAction.Reset;
                for (var i = 0; i < e.OldItems.Count; i++) clone[e.OldStartingIndex + i] = (T)e.NewItems[i];
                break;

            case NotifyCollectionChangedAction.Move:
                Debug.Assert(e.OldStartingIndex >= 0);
                if (clone.Count != origin.Count)
                    goto case NotifyCollectionChangedAction.Reset;
                if (e.NewItems.Count == 1)
                {
                    clone.RemoveAt(e.OldStartingIndex);
                    clone.Insert(e.NewStartingIndex, (T)e.NewItems[0]);
                }
                else
                {
                    for (var i = 0; i < e.OldItems.Count; i++) clone.RemoveAt(e.OldStartingIndex);
                    for (var i = 0; i < e.NewItems.Count; i++) clone.Insert(e.NewStartingIndex + i, (T)e.NewItems[i]);
                }

                break;

            // this arm also handles cases where the two collections have gotten
            // out of sync (typically because exceptions prevented a previous sync
            // from happening)
            case NotifyCollectionChangedAction.Reset:
                CloneList(clone, origin);
                break;

            default:
                throw new NotSupportedException(SR.Format(SR.UnexpectedCollectionChangeAction, e.Action));
        }
    }

    private void CloneList(IList clone, IList master)
    {
        // if either party is null, do nothing.  Allowing null lets the caller
        // avoid a lazy instantiation of the Sort/Group description collection.
        if (clone == null || master == null)
            return;

        if (clone.Count > 0) clone.Clear();

        for (int i = 0, n = master.Count; i < n; ++i) clone.Add(master[i]);
    }

    private void EnsureShapingStorage()
    {
        if (!IsShapingActive) _shapingStorage = new ShapingStorage();
    }


    // ItemCollection rarely uses shaping directly.   Make it pay-for-play
    private class ShapingStorage
    {
        public Predicate<object> _filter; // storage for Filter when _collectionView is not available

        public ObservableCollection<GroupDescription>
            _groupBy; // storage for GroupDescriptions; will forward to _collectionView.GroupDescriptions when available

        public MonitorWrapper _groupDescriptionsMonitor;
        public bool _isGroupingSet; // true when user has added to this.GroupDescriptions
        public bool? _isLiveFiltering; // true if live Filtering is requested
        public bool _isLiveFilteringSet; // true when user has added to this.LiveFilteringProperties
        public bool? _isLiveGrouping; // true if live Grouping is requested
        public bool _isLiveGroupingSet; // true when user has added to this.LiveGroupingProperties

        public bool? _isLiveSorting; // true if live Sorting is requested
        public bool _isLiveSortingSet; // true when user has added to this.LiveSortingProperties
        public bool _isSortingSet; // true when user has added to this.SortDescriptions
        public MonitorWrapper _liveFilteringMonitor;

        public ObservableCollection<string>
            _liveFilteringProperties; // storage for LiveFilteringProperties; will forward to _collectionView.LiveFilteringProperties when available

        public MonitorWrapper _liveGroupingMonitor;

        public ObservableCollection<string>
            _liveGroupingProperties; // storage for LiveGroupingProperties; will forward to _collectionView.LiveGroupingProperties when available

        public MonitorWrapper _liveSortingMonitor;

        public ObservableCollection<string>
            _liveSortingProperties; // storage for LiveSortingProperties; will forward to _collectionView.LiveSortingProperties when available

        public SortDescriptionCollection
            _sort; // storage for SortDescriptions; will forward to _collectionView.SortDescriptions when available

        public MonitorWrapper _sortDescriptionsMonitor;
    }

    private class DeferHelper : IDisposable
    {
        private ItemCollection _itemCollection;

        public DeferHelper(ItemCollection itemCollection)
        {
            _itemCollection = itemCollection;
        }

        public void Dispose()
        {
            _itemCollection?.EndDefer();
            _itemCollection = null;

            GC.SuppressFinalize(this);
        }
    }
}