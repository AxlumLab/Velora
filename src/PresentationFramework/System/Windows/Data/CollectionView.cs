// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Base implementation of ICollectionView that enforces
// affinity to the UI thread dispatcher.
//
// See spec at CollectionView.mht
//


using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Threading;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Threading;
using MS.Internal;
using MS.Internal.Data;
using MS.Internal.Hashing.PresentationFramework;
// Invariant.Assert

// HashHelper

namespace System.Windows.Data;

public class CollectionView : DispatcherObject, ICollectionView, INotifyPropertyChanged
{
    internal const string CountPropertyName = "Count";
    internal const string IsEmptyPropertyName = "IsEmpty";
    internal const string CulturePropertyName = "Culture";
    internal const string CurrentPositionPropertyName = "CurrentPosition";
    internal const string CurrentItemPropertyName = "CurrentItem";
    internal const string IsCurrentBeforeFirstPropertyName = "IsCurrentBeforeFirst";
    internal const string IsCurrentAfterLastPropertyName = "IsCurrentAfterLast";

    private static readonly List<NotifyCollectionChangedEventArgs> s_emptyList = new();
    private static readonly string IEnumerableT = typeof(IEnumerable<>).Name;
    internal static readonly object NoNewItem = new NamedObject("NoNewItem");

    // since there's nothing in the uncancelable event args that is mutable,
    // just create one instance to be used universally.
    private static readonly CurrentChangingEventArgs uncancelableCurrentChangingEventArgs = new(false);


    private readonly Lock _changeLogLock = new();
    private readonly SimpleMonitor _currentChangedMonitor = new();
    private readonly DataBindEngine _engine;

    private List<NotifyCollectionChangedEventArgs> _changeLog = new();
    private CultureInfo _culture; // culture to use when sorting
    private bool _currentElementWasRemovedOrReplaced;
    private object _currentItem;
    private int _currentPosition;

    private DataBindOperation _databindOperation;
    private int _deferLevel;
    private IndexedEnumerable _enumerableWrapper;
    private Predicate<object> _filter;

    private CollectionViewFlags _flags = CollectionViewFlags.ShouldProcessCollectionChanged |
                                         CollectionViewFlags.NeedsRefresh;

    private IEnumerable _sourceCollection; // the underlying collection
    private List<NotifyCollectionChangedEventArgs> _tempChangeLog = s_emptyList;
    private object _vmData; // view manager's private data


    public CollectionView(IEnumerable collection)
        : this(collection, 0)
    {
    }

    internal CollectionView(IEnumerable collection, int moveToFirst)
    {
        ArgumentNullException.ThrowIfNull(collection);

        // Constructing a CollectionView itself (as opposed to a derived class)
        // is deprecated in NetFx3.5.  This used to use IndexedEnumerable to
        // support a view over a plain IEnumerable, but this scenario is now
        // supported by the EnumerableCollectionView derived class.  Internal
        // code does not create a CollectionView, but it is still
        // possible for an app to call "new CollectionView(myCollection)"
        // directly;  this is public API that we cannot remove.  Such an app
        // will continue to get the old behavior with IndexedEnumerable, bugs
        // and all.  As a courtesy, we detect this here and warn the user about
        // it through the tracing channel.
        if (GetType() == typeof(CollectionView))
            if (TraceData.IsEnabled)
                TraceData.TraceAndNotify(TraceEventType.Warning,
                    TraceData.CollectionViewIsUnsupported);

        _engine = DataBindEngine.CurrentDataBindEngine;

        if (!_engine.IsShutDown)
        {
            var syncInfo = _engine.ViewManager.GetSynchronizationInfo(collection);
            SetFlag(CollectionViewFlags.AllowsCrossThreadChanges, syncInfo.IsSynchronized);
        }
        else
        {
            // WPF doesn't really support doing anything on a thread whose dispatcher
            // has been shut down.  But for app-compat we should limp along
            // as well as we did in 4.0.  This means avoiding anything that
            // touches the ViewManager.
            moveToFirst = -1;
        }

        _sourceCollection = collection;

        // forward collection change events from underlying collection to our listeners.
        if (collection is INotifyCollectionChanged incc)
        {
            // BindingListCollectionView already listens to IBindingList.ListChanged;
            // Don't double-subscribe (bug 452474, 607512)
            IBindingList ibl;
            if (this is not BindingListCollectionView ||
                ((ibl = collection as IBindingList) != null && !ibl.SupportsChangeNotification))
                incc.CollectionChanged += OnCollectionChanged;
            SetFlag(CollectionViewFlags.IsDynamic, true);
        }

        // set currency to the first item if available
        object currentItem = null;
        var currentPosition = -1;
        if (moveToFirst >= 0)
            BindingOperations.AccessCollection(collection,
                () =>
                {
                    var e = collection.GetEnumerator();
                    if (e.MoveNext())
                    {
                        currentItem = e.Current;
                        currentPosition = 0;
                    }

                    var d = e as IDisposable;
                    d?.Dispose();
                },
                false);

        _currentItem = currentItem;
        _currentPosition = currentPosition;
        SetFlag(CollectionViewFlags.IsCurrentBeforeFirst, _currentPosition < 0);
        SetFlag(CollectionViewFlags.IsCurrentAfterLast, _currentPosition < 0);
        SetFlag(CollectionViewFlags.CachedIsEmpty, _currentPosition < 0);
    }

    internal CollectionView(IEnumerable collection, bool shouldProcessCollectionChanged)
        : this(collection)
    {
        SetFlag(CollectionViewFlags.ShouldProcessCollectionChanged, shouldProcessCollectionChanged);
    }


    public virtual int Count
    {
        get
        {
            VerifyRefreshNotDeferred();

            return EnumerableWrapper.Count;
        }
    }

    public virtual IComparer Comparer => this as IComparer;

    public virtual bool NeedsRefresh => CheckFlag(CollectionViewFlags.NeedsRefresh);

    public virtual bool IsInUse =>
        CollectionChanged != null || PropertyChanged != null ||
        CurrentChanged != null || CurrentChanging != null;

    public static object NewItemPlaceholder { get; } = new NamedObject("NewItemPlaceholder");


    protected bool IsDynamic => CheckFlag(CollectionViewFlags.IsDynamic);

    protected bool AllowsCrossThreadChanges => CheckFlag(CollectionViewFlags.AllowsCrossThreadChanges);

    protected bool UpdatedOutsideDispatcher => AllowsCrossThreadChanges;

    protected bool IsRefreshDeferred => _deferLevel > 0;

    protected bool IsCurrentInSync
    {
        get
        {
            if (IsCurrentInView)
                return GetItemAt(CurrentPosition) == CurrentItem;
            return CurrentItem == null;
        }
    }


    internal object SyncRoot { get; } = new();

    // Timestamp is used by the PlaceholderAwareEnumerator to determine if a
    // collection change has occurred since the enumerator began.  (If so,
    // MoveNext should throw.)
    internal int Timestamp { get; private set; }


    private bool IsCurrentInView
    {
        get
        {
            VerifyRefreshNotDeferred();
            return 0 <= CurrentPosition && CurrentPosition < Count;
        }
    }

    private IndexedEnumerable EnumerableWrapper
    {
        get
        {
            if (_enumerableWrapper == null)
            {
                IndexedEnumerable newWrapper = new(SourceCollection, PassesFilter);
                Interlocked.CompareExchange(ref _enumerableWrapper, newWrapper, null);
            }

            return _enumerableWrapper;
        }
    }


    [TypeConverter(typeof(CultureInfoIetfLanguageTagConverter))]
    public virtual CultureInfo Culture
    {
        get => _culture;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            if (_culture != value)
            {
                _culture = value;
                OnPropertyChanged(CulturePropertyName);
            }
        }
    }

    public virtual bool Contains(object item)
    {
        VerifyRefreshNotDeferred();

        return IndexOf(item) >= 0;
    }

    public virtual IEnumerable SourceCollection => _sourceCollection;

    public virtual Predicate<object> Filter
    {
        get => _filter;
        set
        {
            if (!CanFilter)
                throw new NotSupportedException();

            _filter = value;

            RefreshOrDefer();
        }
    }

    public virtual bool CanFilter => true;

    public virtual SortDescriptionCollection SortDescriptions => SortDescriptionCollection.Empty;

    public virtual bool CanSort => false;

    public virtual bool CanGroup => false;

    public virtual ObservableCollection<GroupDescription> GroupDescriptions => null;

    public virtual ReadOnlyObservableCollection<object> Groups => null;

    public virtual void Refresh()
    {
        if (this is IEditableCollectionView ecv && (ecv.IsAddingNew || ecv.IsEditingItem))
            throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedDuringAddOrEdit, "Refresh"));

        RefreshInternal();
    }

    public virtual IDisposable DeferRefresh()
    {
        if (AllowsCrossThreadChanges)
            VerifyAccess();

        if (this is IEditableCollectionView ecv && (ecv.IsAddingNew || ecv.IsEditingItem))
            throw new InvalidOperationException(SR.Format(SR.MemberNotAllowedDuringAddOrEdit, "DeferRefresh"));

        ++_deferLevel;
        return new DeferHelper(this);
    }

    public virtual object CurrentItem
    {
        get
        {
            VerifyRefreshNotDeferred();

            return _currentItem;
        }
    }

    public virtual int CurrentPosition
    {
        get
        {
            VerifyRefreshNotDeferred();

            return _currentPosition;
        }
    }

    public virtual bool IsCurrentAfterLast
    {
        get
        {
            VerifyRefreshNotDeferred();

            return CheckFlag(CollectionViewFlags.IsCurrentAfterLast);
        }
    }


    public virtual bool IsCurrentBeforeFirst
    {
        get
        {
            VerifyRefreshNotDeferred();

            return CheckFlag(CollectionViewFlags.IsCurrentBeforeFirst);
        }
    }

    public virtual bool MoveCurrentToFirst()
    {
        VerifyRefreshNotDeferred();

        var index = 0;
        if (this is IEditableCollectionView ecv &&
            ecv.NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning) index = 1;

        return MoveCurrentToPosition(index);
    }

    public virtual bool MoveCurrentToLast()
    {
        VerifyRefreshNotDeferred();

        var index = Count - 1;
        if (this is IEditableCollectionView ecv &&
            ecv.NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtEnd) index -= 1;

        return MoveCurrentToPosition(index);
    }

    public virtual bool MoveCurrentToNext()
    {
        VerifyRefreshNotDeferred();

        var index = CurrentPosition + 1;
        var count = Count;
        var ecv = this as IEditableCollectionView;

        if (ecv != null && index == 0 &&
            ecv.NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning) index = 1;
        if (ecv != null && index == count - 1 &&
            ecv.NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtEnd) index = count;

        if (index <= count) return MoveCurrentToPosition(index);

        return false;
    }

    public virtual bool MoveCurrentToPrevious()
    {
        VerifyRefreshNotDeferred();

        var index = CurrentPosition - 1;
        var count = Count;
        var ecv = this as IEditableCollectionView;

        if (ecv != null && index == count - 1 && ecv.NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtEnd)
            index = count - 2;
        if (ecv != null && index == 0 &&
            ecv.NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning) index = -1;

        if (index >= -1) return MoveCurrentToPosition(index);

        return false;
    }

    public virtual bool MoveCurrentTo(object item)
    {
        VerifyRefreshNotDeferred();

        // if already on item, or item is the placeholder, don't do anything
        if (ItemsControl.EqualsEx(CurrentItem, item) || ItemsControl.EqualsEx(NewItemPlaceholder, item))
            // also check that we're not fooled by a false null _currentItem
            if (item != null || IsCurrentInView)
                return IsCurrentInView;

        var index = -1;
        var isNewItem = this is IEditableCollectionView ecv && ecv.IsAddingNew &&
                        ItemsControl.EqualsEx(item, ecv.CurrentAddItem);
        if (isNewItem || PassesFilter(item))
            // if the item is not found IndexOf() will return -1, and
            // the MoveCurrentToPosition() below will move current to BeforeFirst
            index = IndexOf(item);

        return MoveCurrentToPosition(index);
    }

    public virtual bool MoveCurrentToPosition(int position)
    {
        VerifyRefreshNotDeferred();

        ArgumentOutOfRangeException.ThrowIfLessThan(position, -1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(position, Count);

        // ignore request to move onto the placeholder
        if (this is IEditableCollectionView ecv &&
            ((position == 0 && ecv.NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning) ||
             (position == Count - 1 && ecv.NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtEnd)))
            return IsCurrentInView;

        if ((position != CurrentPosition || !IsCurrentInSync)
            && OKToChangeCurrent())
        {
            var oldIsCurrentAfterLast = IsCurrentAfterLast;
            var oldIsCurrentBeforeFirst = IsCurrentBeforeFirst;

            _MoveCurrentToPosition(position);
            OnCurrentChanged();

            if (IsCurrentAfterLast != oldIsCurrentAfterLast)
                OnPropertyChanged(IsCurrentAfterLastPropertyName);

            if (IsCurrentBeforeFirst != oldIsCurrentBeforeFirst)
                OnPropertyChanged(IsCurrentBeforeFirstPropertyName);

            OnPropertyChanged(CurrentPositionPropertyName);
            OnPropertyChanged(CurrentItemPropertyName);
        }

        return IsCurrentInView;
    }

    public virtual event CurrentChangingEventHandler CurrentChanging;

    public virtual event EventHandler CurrentChanged;


    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    public virtual bool IsEmpty => EnumerableWrapper.IsEmpty;

    event NotifyCollectionChangedEventHandler INotifyCollectionChanged.CollectionChanged
    {
        add => CollectionChanged += value;
        remove => CollectionChanged -= value;
    }


    event PropertyChangedEventHandler INotifyPropertyChanged.PropertyChanged
    {
        add => PropertyChanged += value;
        remove => PropertyChanged -= value;
    }

    internal void RefreshInternal()
    {
        if (AllowsCrossThreadChanges)
            VerifyAccess();

        RefreshOverride();

        SetFlag(CollectionViewFlags.NeedsRefresh, false);
    }


    public virtual bool PassesFilter(object item)
    {
        if (CanFilter && Filter != null)
            return Filter(item);

        return true;
    }

    public virtual int IndexOf(object item)
    {
        VerifyRefreshNotDeferred();

        return EnumerableWrapper.IndexOf(item);
    }

    public virtual object GetItemAt(int index)
    {
        // only check lower bound because Count could be expensive
        ArgumentOutOfRangeException.ThrowIfNegative(index);

        return EnumerableWrapper[index];
    }

    public virtual void DetachFromSourceCollection()
    {
        if (_sourceCollection is INotifyCollectionChanged incc)
        {
            IBindingList ibl;
            if (this is not BindingListCollectionView ||
                ((ibl = _sourceCollection as IBindingList) != null && !ibl.SupportsChangeNotification))
                incc.CollectionChanged -= OnCollectionChanged;
        }

        _sourceCollection = null;
    }


    protected virtual event NotifyCollectionChangedEventHandler CollectionChanged;

    protected virtual void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        if (PropertyChanged != null) PropertyChanged(this, e);
    }

    protected virtual event PropertyChangedEventHandler PropertyChanged;


    protected virtual void RefreshOverride()
    {
        if (SortDescriptions.Count > 0)
            throw new InvalidOperationException(SR.Format(SR.ImplementOtherMembersWithSort, "Refresh()"));

        var oldCurrentItem = _currentItem;
        var oldIsCurrentAfterLast = CheckFlag(CollectionViewFlags.IsCurrentAfterLast);
        var oldIsCurrentBeforeFirst = CheckFlag(CollectionViewFlags.IsCurrentBeforeFirst);
        var oldCurrentPosition = _currentPosition;

        // force currency off the collection (gives user a chance to save dirty information)
        OnCurrentChanging();

        InvalidateEnumerableWrapper();

        if (IsEmpty || oldIsCurrentBeforeFirst)
        {
            _MoveCurrentToPosition(-1);
        }
        else if (oldIsCurrentAfterLast)
        {
            _MoveCurrentToPosition(Count);
        }
        else if (oldCurrentItem != null) // set currency back to old current item, or first if not found
        {
            var index = EnumerableWrapper.IndexOf(oldCurrentItem);
            if (index < 0) index = 0;
            _MoveCurrentToPosition(index);
        }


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

    protected virtual IEnumerator GetEnumerator()
    {
        VerifyRefreshNotDeferred();

        if (SortDescriptions.Count > 0)
            throw new InvalidOperationException(SR.Format(SR.ImplementOtherMembersWithSort, "GetEnumerator()"));

        return EnumerableWrapper.GetEnumerator();
    }


    protected virtual void OnCollectionChanged(NotifyCollectionChangedEventArgs args)
    {
        ArgumentNullException.ThrowIfNull(args);

        unchecked
        {
            ++Timestamp;
        } // invalidate enumerators because of a change

        if (CollectionChanged != null)
            CollectionChanged(this, args);

        // Collection changes change the count unless an item is being
        // replaced or moved within the collection.
        if (args.Action is not NotifyCollectionChangedAction.Replace and
            not NotifyCollectionChangedAction.Move)
            OnPropertyChanged(CountPropertyName);

        var isEmpty = IsEmpty;
        if (isEmpty != CheckFlag(CollectionViewFlags.CachedIsEmpty))
        {
            SetFlag(CollectionViewFlags.CachedIsEmpty, isEmpty);
            OnPropertyChanged(IsEmptyPropertyName);
        }
    }

    protected void SetCurrent(object newItem, int newPosition)
    {
        var count = newItem != null ? 0 : IsEmpty ? 0 : Count;
        SetCurrent(newItem, newPosition, count);
    }

    protected void SetCurrent(object newItem, int newPosition, int count)
    {
        if (newItem != null)
        {
            // non-null item implies position is within range.
            // We ignore count - it's just a placeholder
            SetFlag(CollectionViewFlags.IsCurrentBeforeFirst, false);
            SetFlag(CollectionViewFlags.IsCurrentAfterLast, false);
        }
        else if (count == 0)
        {
            // empty collection - by convention both flags are true and position is -1
            SetFlag(CollectionViewFlags.IsCurrentBeforeFirst, true);
            SetFlag(CollectionViewFlags.IsCurrentAfterLast, true);
            newPosition = -1;
        }
        else
        {
            // null item, possibly within range.
            SetFlag(CollectionViewFlags.IsCurrentBeforeFirst, newPosition < 0);
            SetFlag(CollectionViewFlags.IsCurrentAfterLast, newPosition >= count);
        }

        _currentItem = newItem;
        _currentPosition = newPosition;
    }

    protected bool OKToChangeCurrent()
    {
        CurrentChangingEventArgs args = new();
        OnCurrentChanging(args);
        return !args.Cancel;
    }

    protected void OnCurrentChanging()
    {
        _currentPosition = -1;
        OnCurrentChanging(uncancelableCurrentChangingEventArgs);
    }

    protected virtual void OnCurrentChanging(CurrentChangingEventArgs args)
    {
        ArgumentNullException.ThrowIfNull(args);

        if (_currentChangedMonitor.Busy)
        {
            if (args.IsCancelable)
                args.Cancel = true;
            return;
        }

        if (CurrentChanging != null) CurrentChanging(this, args);
    }

    protected virtual void OnCurrentChanged()
    {
        if (CurrentChanged != null && _currentChangedMonitor.Enter())
            using (_currentChangedMonitor)
            {
                CurrentChanged(this, EventArgs.Empty);
            }
    }

    protected virtual void ProcessCollectionChanged(NotifyCollectionChangedEventArgs args)
    {
        //
        // Steps for ProcessCollectionChanged:
        //
        // 1) Validate that the values in the args are acceptable.
        // 2) Translate the indices if necessary.
        // 3) Raise CollectionChanged.
        // 4) Adjust Currency.
        // 5) Raise any PropertyChanged events that apply.
        //

        ValidateCollectionChangedEventArgs(args);

        var oldCurrentItem = _currentItem;
        var oldIsCurrentAfterLast = CheckFlag(CollectionViewFlags.IsCurrentAfterLast);
        var oldIsCurrentBeforeFirst = CheckFlag(CollectionViewFlags.IsCurrentBeforeFirst);
        var oldCurrentPosition = _currentPosition;
        var raiseChanged = false;

        switch (args.Action)
        {
            case NotifyCollectionChangedAction.Add:
                if (PassesFilter(args.NewItems[0]))
                {
                    raiseChanged = true;
                    AdjustCurrencyForAdd(args.NewStartingIndex);
                }

                break;

            case NotifyCollectionChangedAction.Remove:
                if (PassesFilter(args.OldItems[0]))
                {
                    raiseChanged = true;
                    AdjustCurrencyForRemove(args.OldStartingIndex);
                }

                break;

            case NotifyCollectionChangedAction.Replace:
                if (PassesFilter(args.OldItems[0]) || PassesFilter(args.NewItems[0]))
                {
                    raiseChanged = true;
                    AdjustCurrencyForReplace(args.OldStartingIndex);
                }

                break;

            case NotifyCollectionChangedAction.Move:
                if (PassesFilter(args.NewItems[0]))
                {
                    raiseChanged = true;
                    AdjustCurrencyForMove(args.OldStartingIndex, args.NewStartingIndex);
                }

                break;

            case NotifyCollectionChangedAction.Reset:
                // collection has completely changed
                RefreshOrDefer();
                return; // Refresh already raises the event
        }

        // we've already returned if (args.Action == NotifyCollectionChangedAction.Reset) above
        if (raiseChanged)
            OnCollectionChanged(args);

        // currency has to change after firing the deletion event,
        // so event handlers have the right picture
        if (_currentElementWasRemovedOrReplaced)
        {
            MoveCurrencyOffDeletedElement();
            _currentElementWasRemovedOrReplaced = false;
        }


        // notify that the properties have changed.
        if (IsCurrentAfterLast != oldIsCurrentAfterLast)
            OnPropertyChanged(IsCurrentAfterLastPropertyName);

        if (IsCurrentBeforeFirst != oldIsCurrentBeforeFirst)
            OnPropertyChanged(IsCurrentBeforeFirstPropertyName);

        if (_currentPosition != oldCurrentPosition)
            OnPropertyChanged(CurrentPositionPropertyName);

        if (_currentItem != oldCurrentItem)
            OnPropertyChanged(CurrentItemPropertyName);
    }

    protected void OnCollectionChanged(object sender, NotifyCollectionChangedEventArgs args)
    {
        if (CheckFlag(CollectionViewFlags.ShouldProcessCollectionChanged))
        {
            if (!AllowsCrossThreadChanges)
            {
                if (!CheckAccess())
                    throw new NotSupportedException(SR.MultiThreadedCollectionChangeNotSupported);
                ProcessCollectionChanged(args);
            }
            else
            {
                PostChange(args);
            }
        }
    }

    protected virtual void OnAllowsCrossThreadChangesChanged()
    {
    }

    protected void ClearPendingChanges()
    {
        lock (_changeLogLock)
        {
            _changeLog.Clear();
            _tempChangeLog.Clear();
        }
    }

    protected void ProcessPendingChanges()
    {
        lock (_changeLogLock)
        {
            ProcessChangeLog(_changeLog, true);
            _changeLog.Clear();
        }
    }

    [Obsolete("Replaced by OnAllowsCrossThreadChangesChanged")]
    protected virtual void OnBeginChangeLogging(NotifyCollectionChangedEventArgs args)
    {
    }

    [Obsolete("Replaced by ClearPendingChanges")]
    protected void ClearChangeLog()
    {
        ClearPendingChanges();
    }

    protected void RefreshOrDefer()
    {
        if (IsRefreshDeferred)
            SetFlag(CollectionViewFlags.NeedsRefresh, true);
        else
            RefreshInternal();
    }

    internal void SetAllowsCrossThreadChanges(bool value)
    {
        var oldValue = CheckFlag(CollectionViewFlags.AllowsCrossThreadChanges);
        if (oldValue == value)
            return;

        SetFlag(CollectionViewFlags.AllowsCrossThreadChanges, value);
        OnAllowsCrossThreadChangesChanged();
    }


    internal void SetViewManagerData(object value)
    {
        object[] array;

        if (_vmData == null)
        {
            // 90% case - store a single value directly
            _vmData = value;
        }
        else if ((array = _vmData as object[]) == null)
        {
            // BindingListCollectionView appears in the table for both
            // DataTable and DataView - keep both references (bug 1745899)
            _vmData = new[] { _vmData, value };
        }
        else
        {
            // in case a view is held by more than two tables, keep all
            // references.  This doesn't happen in current code, but there's
            // nothing preventing it, either.
            var newArray = new object[array.Length + 1];
            array.CopyTo(newArray, 0);
            newArray[array.Length] = value;
            _vmData = newArray;
        }
    }


    // determine whether the items have reliable hash codes
    internal virtual bool HasReliableHashCodes()
    {
        // default implementation - sample the first item
        return IsEmpty || HashHelper.HasReliableHashCode(GetItemAt(0));
    }

    // helper to validate that we are not in the middle of a DeferRefresh
    // and throw if that is the case.
    internal void VerifyRefreshNotDeferred()
    {
        if (AllowsCrossThreadChanges)
            VerifyAccess();

        // If the Refresh is being deferred to change filtering or sorting of the
        // data by this CollectionView, then CollectionView will not reflect the correct
        // state of the underlying data.

        if (IsRefreshDeferred)
            throw new InvalidOperationException(SR.NoCheckOrChangeWhenDeferred);
    }

    internal void InvalidateEnumerableWrapper()
    {
        var wrapper = Interlocked.Exchange(ref _enumerableWrapper, null);
        wrapper?.Invalidate();
    }

    internal ReadOnlyCollection<ItemPropertyInfo> GetItemProperties()
    {
        var collection = SourceCollection;
        if (collection == null)
            return null;

        IEnumerable properties = null;

        Type itemType;
        object item;

        if (collection is ITypedList itl)
        {
            // ITypedList has the information
            properties = itl.GetItemProperties(null);
        }
        else if ((itemType = GetItemType(false)) != null)
        {
            // If we know the item type, use its properties.
            properties = TypeDescriptor.GetProperties(itemType);
        }
        else if ((item = GetRepresentativeItem()) != null)
        {
            // If we have a representative item, use its properties.
            // It's cheaper to use the item type, but we cannot do that
            // when all we know is a representative item.  If the item
            // has synthetic properties (via ICustomTypeDescriptor or
            // TypeDescriptorProvider), they don't show up on the type -
            // only on the item.
            if (item is not ICustomTypeProvider ictp)
                properties = TypeDescriptor.GetProperties(item);
            else
                properties = ictp.GetCustomType().GetProperties();
        }

        if (properties == null)
            return null;

        // convert the properties to ItemPropertyInfo
        List<ItemPropertyInfo> list = new();
        foreach (var property in properties)
        {
            PropertyInfo pi;

            if (property is PropertyDescriptor pd)
                list.Add(new ItemPropertyInfo(pd.Name, pd.PropertyType, pd));
            else if ((pi = property as PropertyInfo) != null)
                list.Add(new ItemPropertyInfo(pi.Name, pi.PropertyType, pi));
        }

        // return the result as a read-only collection
        return new ReadOnlyCollection<ItemPropertyInfo>(list);
    }

    internal Type GetItemType(bool useRepresentativeItem)
    {
        var collectionType = SourceCollection.GetType();
        var interfaces = collectionType.GetInterfaces();

        // Look for IEnumerable<T>.  All generic collections should implement
        // this.  We loop through the interface list, rather than call
        // GetInterface(IEnumerableT), so that we handle an ambiguous match
        // (by using the first match) without an exception.
        for (var i = 0; i < interfaces.Length; ++i)
        {
            var interfaceType = interfaces[i];

            if (interfaceType.Name == IEnumerableT)
            {
                // found IEnumerable<>, extract T
                var typeParameters = interfaceType.GetGenericArguments();
                if (typeParameters.Length == 1)
                {
                    var type = typeParameters[0];

                    if (typeof(ICustomTypeProvider).IsAssignableFrom(type))
                        // if the item type can point to a custom type
                        // for reflection, we need the custom type.
                        // We can only get it from a representative item.
                        break;

                    if (type == typeof(object))
                        // IEnumerable<Object> is useless;  we need a representative
                        // item.   But keep going - perhaps IEnumerable<T> shows up later.
                        continue;

                    return type;
                }
            }
        }

        // No generic information found.  Use a representative item instead.
        if (useRepresentativeItem)
        {
            // get type of a representative item
            var item = GetRepresentativeItem();
            return ReflectionHelper.GetReflectionType(item);
        }

        return null;
    }

    internal object GetRepresentativeItem()
    {
        if (IsEmpty)
            return null;

        object result = null;
        var ie = GetEnumerator();
        while (ie.MoveNext())
        {
            var item = ie.Current;
            if (item != null && item != NewItemPlaceholder)
            {
                result = item;
                break;
            }
        }

        var d = ie as IDisposable;
        d?.Dispose();

        return result;
    }

    internal virtual void GetCollectionChangedSources(int level, Action<int, object, bool?, List<string>> format,
        List<string> sources)
    {
        format(level, this, null, sources);
        if (_sourceCollection != null) format(level + 1, _sourceCollection, null, sources);
    }


    // Just move it.  No argument check, no events, just move current to position.
    private void _MoveCurrentToPosition(int position)
    {
        if (position < 0)
        {
            SetFlag(CollectionViewFlags.IsCurrentBeforeFirst, true);
            SetCurrent(null, -1);
        }
        else if (position >= Count)
        {
            SetFlag(CollectionViewFlags.IsCurrentAfterLast, true);
            SetCurrent(null, Count);
        }
        else
        {
            SetFlag(CollectionViewFlags.IsCurrentBeforeFirst | CollectionViewFlags.IsCurrentAfterLast, false);
            SetCurrent(EnumerableWrapper[position], position);
        }
    }

    private void MoveCurrencyOffDeletedElement()
    {
        var lastPosition = Count - 1;
        // if position falls beyond last position, move back to last position
        var newPosition = _currentPosition < lastPosition ? _currentPosition : lastPosition;

        // ignore cancel, there's no choice in this currency change
        OnCurrentChanging();
        _MoveCurrentToPosition(newPosition);
        OnCurrentChanged();
    }

    private void EndDefer()
    {
        --_deferLevel;

        if (_deferLevel == 0 && CheckFlag(CollectionViewFlags.NeedsRefresh)) Refresh();
    }

    private void DeferProcessing(List<NotifyCollectionChangedEventArgs> changeLog)
    {
        Debug.Assert(changeLog != null && changeLog.Count > 0, "don't defer when there's no work");

        lock (SyncRoot)
        {
            lock (_changeLogLock)
            {
                _changeLog.InsertRange(0, changeLog);

                if (_databindOperation != null)
                    _engine.ChangeCost(_databindOperation, changeLog.Count);
                else
                    _databindOperation = _engine.Marshal(ProcessInvoke, null, changeLog.Count);
            }
        }
    }

    private List<NotifyCollectionChangedEventArgs> ProcessChangeLog(List<NotifyCollectionChangedEventArgs> changeLog,
        bool processAll = false)
    {
        var currentIndex = 0;
        var mustDeferProcessing = false;
        var beginTime = DateTime.Now.Ticks;

        for (; currentIndex < changeLog.Count && !mustDeferProcessing; currentIndex++)
        {
            ProcessCollectionChanged(changeLog[currentIndex]);

            if (!processAll) mustDeferProcessing = DateTime.Now.Ticks - beginTime > DataBindEngine.CrossThreadThreshold;
        }

        if (mustDeferProcessing && currentIndex < changeLog.Count)
        {
            // create an unprocessed subset of changeLog
            changeLog.RemoveRange(0, currentIndex);
            return changeLog;
        }

        return null;
    }

    // returns true if ANY flag in flags is set.
    private bool CheckFlag(CollectionViewFlags flags)
    {
        return (_flags & flags) != 0;
    }

    private void SetFlag(CollectionViewFlags flags, bool value)
    {
        if (value)
            _flags |= flags;
        else
            _flags &= ~flags;
    }

    // Post a change on the UI thread Dispatcher and updated the _changeLog.
    private void PostChange(NotifyCollectionChangedEventArgs args)
    {
        lock (SyncRoot)
        {
            lock (_changeLogLock)
            {
                // we can ignore everything before a Reset
                if (args.Action == NotifyCollectionChangedAction.Reset) _changeLog.Clear();

                if (_changeLog.Count == 0 && CheckAccess())
                {
                    // when a change arrives on the UI thread and there are
                    // no pending cross-thread changes, process the event
                    // synchronously.   This is important for editing operations
                    // (AddNew, Remove), which expect to get notified about
                    // the changes they make directly.
                    ProcessCollectionChanged(args);
                }
                else
                {
                    // the change (or another pending change) arrived on the
                    // wrong thread.  Marshal it to the UI thread.
                    _changeLog.Add(args);

                    _databindOperation ??= _engine.Marshal(
                        ProcessInvoke,
                        null, _changeLog.Count);
                }
            }
        }
    }

    // Callback that is passed to Dispatcher.BeginInvoke in PostChange
    private object ProcessInvoke(object arg)
    {
        // work on a private copy of the change log, so that other threads
        // can add to the main change log
        lock (SyncRoot)
        {
            lock (_changeLogLock)
            {
                _databindOperation = null;
                _tempChangeLog = _changeLog;
                _changeLog = new List<NotifyCollectionChangedEventArgs>();
            }
        }

        // process the changes
        var unprocessedChanges = ProcessChangeLog(_tempChangeLog);

        // if changes remain (because we ran out of time), reschedule them
        if (unprocessedChanges != null && unprocessedChanges.Count > 0) DeferProcessing(unprocessedChanges);

        _tempChangeLog = s_emptyList;

        return null;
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
                if (e.OldStartingIndex < 0)
                    throw new InvalidOperationException(SR.RemovedItemNotFound);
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

    // fix up CurrentPosition and CurrentItem after a collection change
    private void AdjustCurrencyForAdd(int index)
    {
        // adjust current index if insertion is earlier
        if (Count == 1)
        {
            _currentPosition = -1;
        }
        else if (index <= _currentPosition)
        {
            ++_currentPosition;

            if (_currentPosition < Count) _currentItem = EnumerableWrapper[_currentPosition];
        }
    }

    // Fix up CurrentPosition and CurrentItem after an item was removed.
    private void AdjustCurrencyForRemove(int index)
    {
        // adjust current index if deletion is earlier
        if (index < _currentPosition)
            --_currentPosition;

        // move currency off the deleted element
        else if (index == _currentPosition) _currentElementWasRemovedOrReplaced = true;
    }

    // Fix up CurrentPosition and CurrentItem after an item was moved.
    private void AdjustCurrencyForMove(int oldIndex, int newIndex)
    {
        // if entire move was before or after current item, then there
        // is nothing that needs to be done.
        if ((oldIndex < CurrentPosition && newIndex < CurrentPosition)
            || (oldIndex > CurrentPosition && newIndex > CurrentPosition))
            return;

        if (oldIndex <= CurrentPosition)
            AdjustCurrencyForRemove(oldIndex);
        else if (newIndex <= CurrentPosition)
            AdjustCurrencyForAdd(newIndex);
    }


    // fix up CurrentPosition and CurrentItem after a collection change
    private void AdjustCurrencyForReplace(int index)
    {
        // CurrentItem was replaced
        if (index == _currentPosition) _currentElementWasRemovedOrReplaced = true;
    }

    private void OnPropertyChanged(string propertyName)
    {
        OnPropertyChanged(new PropertyChangedEventArgs(propertyName));
    }


    internal class PlaceholderAwareEnumerator : IEnumerator
    {
        private readonly IEnumerator _baseEnumerator;

        private readonly CollectionView _collectionView;
        private readonly object _newItem;
        private readonly NewItemPlaceholderPosition _placeholderPosition;
        private readonly int _timestamp;
        private Position _position;

        public PlaceholderAwareEnumerator(CollectionView collectionView, IEnumerator baseEnumerator,
            NewItemPlaceholderPosition placeholderPosition, object newItem)
        {
            _collectionView = collectionView;
            _timestamp = collectionView.Timestamp;
            _baseEnumerator = baseEnumerator;
            _placeholderPosition = placeholderPosition;
            _newItem = newItem;
        }

        public bool MoveNext()
        {
            if (_timestamp != _collectionView.Timestamp)
                throw new InvalidOperationException(SR.EnumeratorVersionChanged);

            switch (_position)
            {
                case Position.BeforePlaceholder:
                    // AtBeginning - move to the placeholder
                    if (_placeholderPosition == NewItemPlaceholderPosition.AtBeginning)
                    {
                        _position = Position.OnPlaceholder;
                    }
                    // None or AtEnd - advance base, skipping the new item
                    else if (_baseEnumerator.MoveNext() &&
                             (_newItem == NoNewItem || _baseEnumerator.Current != _newItem
                                                    || _baseEnumerator.MoveNext()))
                    {
                    }
                    // if base has reached the end, move to new item or placeholder
                    else if (_newItem != NoNewItem)
                    {
                        _position = Position.OnNewItem;
                    }
                    else if (_placeholderPosition == NewItemPlaceholderPosition.None)
                    {
                        return false;
                    }
                    else
                    {
                        _position = Position.OnPlaceholder;
                    }

                    return true;

                case Position.OnPlaceholder:
                    // AtBeginning - move from placeholder to new item (if present)
                    if (_newItem != NoNewItem && _placeholderPosition == NewItemPlaceholderPosition.AtBeginning)
                    {
                        _position = Position.OnNewItem;
                        return true;
                    }

                    break;

                case Position.OnNewItem:
                    // AtEnd - move from new item to placeholder
                    if (_placeholderPosition == NewItemPlaceholderPosition.AtEnd)
                    {
                        _position = Position.OnPlaceholder;
                        return true;
                    }

                    break;
            }

            // in all other cases, simply advance base, skipping the new item
            _position = Position.AfterPlaceholder;
            return _baseEnumerator.MoveNext() &&
                   (_newItem == NoNewItem || _baseEnumerator.Current != _newItem
                                          || _baseEnumerator.MoveNext());
        }

        public object Current =>
            _position == Position.OnPlaceholder ? NewItemPlaceholder
            : _position == Position.OnNewItem ? _newItem
            : _baseEnumerator.Current;

        public void Reset()
        {
            _position = Position.BeforePlaceholder;
            _baseEnumerator.Reset();
        }

        private enum Position
        {
            BeforePlaceholder,
            OnPlaceholder,
            OnNewItem,
            AfterPlaceholder
        }
    }


    private class DeferHelper : IDisposable
    {
        private CollectionView _collectionView;

        public DeferHelper(CollectionView collectionView)
        {
            _collectionView = collectionView;
        }

        public void Dispose()
        {
            _collectionView?.EndDefer();
            _collectionView = null;

            GC.SuppressFinalize(this);
        }
    }


    // this class helps prevent reentrant calls
    private class SimpleMonitor : IDisposable
    {
        public bool Busy { get; private set; }

        public void Dispose()
        {
            Busy = false;
            GC.SuppressFinalize(this);
        }

        public bool Enter()
        {
            if (Busy)
                return false;

            Busy = true;
            return true;
        }
    }

    [Flags]
    private enum CollectionViewFlags
    {
        UpdatedOutsideDispatcher = 0x2,
        ShouldProcessCollectionChanged = 0x4,
        IsCurrentBeforeFirst = 0x8,
        IsCurrentAfterLast = 0x10,
        IsDynamic = 0x20,
        IsDataInGroupOrder = 0x40,
        NeedsRefresh = 0x80,
        AllowsCrossThreadChanges = 0x100,
        CachedIsEmpty = 0x200
    }
}