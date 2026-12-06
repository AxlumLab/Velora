// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: inner item collection view used by ItemsControl.
//                  This is a "cached" view which allows modifications while the view is
//                  sorted/filtered; it does not keep the view in sorted/filtered state.
//
// See specs at ItemsControl.mht
//

using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using MS.Internal.Data;

namespace MS.Internal.Controls;

internal sealed class InnerItemCollectionView : CollectionView, IList
{
    private readonly ArrayList _rawList;
    private bool _currentElementWasRemoved; // true if we need to MoveCurrencyOffDeletedElement
    private bool _isModified;


    private SortDescriptionCollection _sort;

    private ArrayList _viewList;

    // InnerItemCollectionView will return itself as SourceCollection (SourceCollection property is overridden);
    // shouldProcessCollectionChanged is turned off because this class will handle its own events.
    public InnerItemCollectionView(int capacity, ItemCollection itemCollection)
        : base(EmptyEnumerable.Instance, false)
    {
        // This list is cloned and diverged when Sort/Filter is applied.
        _rawList = _viewList = new ArrayList(capacity);
        ItemCollection = itemCollection;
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


    public override IEnumerable SourceCollection => this;

    public override bool IsEmpty => ViewCount == 0;

    public override bool NeedsRefresh => base.NeedsRefresh || _isModified;


    internal ItemCollection ItemCollection { get; }

    internal IEnumerator LogicalChildren => _rawList.GetEnumerator();


    internal int RawCount => _rawList.Count;

    private int ViewCount => _viewList.Count;

    // Cached Mode is when two lists are maintained.
    private bool IsCachedMode => _viewList != _rawList;

    private FrameworkElement ModelParentFE => ItemCollection.ModelParentFE;

    private bool IsCurrentInView => 0 <= CurrentPosition && CurrentPosition < ViewCount;

    public override bool Contains(object item)
    {
        return _viewList.Contains(item);
    }


    public object this[int index]
    {
        get => GetItemAt(index);
        set
        {
            // will throw an exception if item already has a model parent
            var node = AssertPristineModelChild(value);

            var changingCurrentItem = CurrentPosition == index;

            // getter checks index and will throw out of range exception
            var originalItem = _viewList[index];

            // add new item into list for now, but might be rolled back if things go wrong
            _viewList[index] = value;

            var originalIndexR = -1;
            if (IsCachedMode)
            {
                originalIndexR = _rawList.IndexOf(originalItem);
                _rawList[originalIndexR] = value;
            }

            // try setting model parent, be prepared to rollback item from ItemCollection
            var isAddSuccessful = true;
            if (node != null)
            {
                isAddSuccessful = false;
                try
                {
                    SetModelParent(value);
                    isAddSuccessful = true;
                }
                finally
                {
                    if (!isAddSuccessful)
                    {
                        // failed to set new model parent, back new item out of collection
                        // and keep old item in collection (note: its parent hasn't been cleared yet!)
                        _viewList[index] = originalItem;
                        if (originalIndexR > 0) _rawList[originalIndexR] = originalItem;
                    }
                    else
                    {
                        // was able to parent new item, now cleanup old item
                        ClearModelParent(originalItem);
                    }
                }
            }

            if (!isAddSuccessful)
                return;

            OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, value,
                originalItem, index));
            SetIsModified();
        }
    }

    public bool IsReadOnly => false;

    public bool IsFixedSize => false;

    // always adds at the end of list and view
    public int Add(object item)
    {
        // will throw an exception if item already has a model parent
        var node = AssertPristineModelChild(item);

        // add to collection before attempting to set model parent
        var indexV = _viewList.Add(item);
        var indexR = -1;
        if (IsCachedMode) indexR = _rawList.Add(item);

        // try setting model parent, be prepared to rollback item from ItemCollection
        var isAddSuccessful = true;
        if (node != null)
        {
            isAddSuccessful = false;
            try
            {
                SetModelParent(item);
                isAddSuccessful = true;
            }
            finally
            {
                if (!isAddSuccessful)
                {
                    // failed to set new model parent, back item out of collection
                    _viewList.RemoveAt(indexV);
                    if (indexR >= 0) _rawList.RemoveAt(indexR);
                    // also roll back the parent set
                    ClearModelParent(item);
                    indexV = -1;
                }
            }
        }

        if (!isAddSuccessful)
            return -1;

        AdjustCurrencyForAdd(indexV);
        SetIsModified();
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, item, indexV));
        return indexV;
    }

    public void Clear()
    {
        try
        {
            for (var i = _rawList.Count - 1; i >= 0; --i) ClearModelParent(_rawList[i]);
        }
        finally
        {
            _rawList.Clear();

            // Refresh will sync the _viewList to the cleared _rawList
            RefreshOrDefer();
        }
    }

    public void Insert(int index, object item)
    {
        // will throw an exception if item already has a model parent
        var node = AssertPristineModelChild(item);

        // add to collection before attempting to set model parent
        _viewList.Insert(index, item);
        var indexR = -1;
        if (IsCachedMode) indexR = _rawList.Add(item);

        // try setting model parent, be prepared to rollback item from ItemCollection
        var isAddSuccessful = true;
        if (node != null)
        {
            isAddSuccessful = false;
            try
            {
                SetModelParent(item);
                isAddSuccessful = true;
            }
            finally
            {
                if (!isAddSuccessful)
                {
                    // failed to set new model parent, back item out of collection
                    _viewList.RemoveAt(index);
                    if (indexR >= 0) _rawList.RemoveAt(indexR);
                    // also roll back the parent set
                    ClearModelParent(item);
                }
            }
        }

        if (!isAddSuccessful)
            return;

        AdjustCurrencyForAdd(index);
        SetIsModified();
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, item, index));
    }

    public void Remove(object item)
    {
        var indexV = _viewList.IndexOf(item);
        var indexR = -1;
        if (IsCachedMode) indexR = _rawList.IndexOf(item);

        _RemoveAt(indexV, indexR, item);
    }

    public void RemoveAt(int index)
    {
        if (0 <= index && index < ViewCount)
        {
            var item = this[index];
            var indexR = -1;
            if (IsCachedMode) indexR = _rawList.IndexOf(item);
            _RemoveAt(index, indexR, item);
        }
        else
        {
            throw new ArgumentOutOfRangeException(nameof(index),
                SR.ItemCollectionRemoveArgumentOutOfRange);
        }
    }


    bool ICollection.IsSynchronized => false;

    object ICollection.SyncRoot => _rawList.SyncRoot;

    void ICollection.CopyTo(Array array, int index)
    {
        _viewList.CopyTo(array, index);
    }

    public override int Count => ViewCount;


    public override int IndexOf(object item)
    {
        return _viewList.IndexOf(item);
    }

    public override object GetItemAt(int index)
    {
        return _viewList[index];
    }

    public override bool MoveCurrentTo(object item)
    {
        // if already on item, don't do anything
        if (ItemsControl.EqualsEx(CurrentItem, item))
            // also check that we're not fooled by a false null CurrentItem
            if (item != null || IsCurrentInView)
                return IsCurrentInView;

        return MoveCurrentToPosition(IndexOf(item));
    }

    public override bool MoveCurrentToPosition(int position)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(position, -1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(position, ViewCount);

        if (position != CurrentPosition && OKToChangeCurrent())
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


    protected override void RefreshOverride()
    {
        var wasEmpty = IsEmpty;
        var oldCurrentItem = CurrentItem;
        var oldIsCurrentAfterLast = IsCurrentAfterLast;
        var oldIsCurrentBeforeFirst = IsCurrentBeforeFirst;
        var oldCurrentPosition = CurrentPosition;

        // force currency off the collection (gives user a chance to save dirty information)
        OnCurrentChanging();

        if (SortDescriptions.Count > 0 || Filter != null)
        {
            // filter the view list
            if (Filter == null)
            {
                _viewList = new ArrayList(_rawList);
            }
            else
            {
                // optimized for footprint: initialize to size 0 and let AL amortize cost of growth
                _viewList = new ArrayList();
                for (var k = 0; k < _rawList.Count; ++k)
                    if (Filter(_rawList[k]))
                        _viewList.Add(_rawList[k]);
            }

            // sort the view list
            if (_sort != null && _sort.Count > 0 && ViewCount > 0)
                SortFieldComparer.SortHelper(_viewList, new SortFieldComparer(_sort, Culture));
        }
        else // no sort or filter
        {
            _viewList = _rawList;
        }

        if (IsEmpty || oldIsCurrentBeforeFirst)
        {
            _MoveCurrentToPosition(-1);
        }
        else if (oldIsCurrentAfterLast)
        {
            _MoveCurrentToPosition(ViewCount);
        }
        else if (oldCurrentItem != null) // set currency back to old current item, or first if not found
        {
            var index = _viewList.IndexOf(oldCurrentItem);
            if (index < 0) index = 0;
            _MoveCurrentToPosition(index);
        }

        ClearIsModified();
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

    protected override IEnumerator GetEnumerator()
    {
        return _viewList.GetEnumerator();
    }


    // called when making any modifying action on the collection that could cause a refresh to be needed.
    private void SetIsModified()
    {
        if (IsCachedMode)
            _isModified = true;
    }

    private void ClearIsModified()
    {
        _isModified = false;
    }

    private void _RemoveAt(int index, int indexR, object item)
    {
        if (index >= 0)
            _viewList.RemoveAt(index);
        if (indexR >= 0)
            _rawList.RemoveAt(indexR);

        try
        {
            // removing the model parent could throw, but we'd be left in a consistent state:
            // item is already removed from this collection when unparenting throws
            ClearModelParent(item);
        }
        finally
        {
            if (index >= 0)
            {
                AdjustCurrencyForRemove(index);
                //SetIsModified();  // A Remove is not affected by the view's sort and filter
                OnCollectionChanged(
                    new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, item, index));

                // currency has to change after firing the deletion event,
                // so event handlers have the right picture
                if (_currentElementWasRemoved) MoveCurrencyOffDeletedElement();
            }
        }
    }

    // check that item is not already parented
    // throws an exception if already parented
    private DependencyObject AssertPristineModelChild(object item)
    {
        if (item is not DependencyObject node) return null;

        // refuse a child which already has a different model parent!
        // NOTE: model tree spec would allow reparenting if the parent does not change
        //  but this code will throw: this is a efficient way to catch
        //  an attempt to add the same element twice to the collection
        if (LogicalTreeHelper.GetParent(node) != null)
            throw new InvalidOperationException(SR.ReparentModelChildIllegal);
        return node;
    }

    // NOTE: Only change the item's logical links if the host is a Visual (bug 986386)
    private void SetModelParent(object item)
    {
        // to avoid the unnecessary, expensive code in AddLogicalChild, check for DO first
        if (ModelParentFE != null && item is DependencyObject)
            LogicalTreeHelper.AddLogicalChild(ModelParentFE, null, item);
    }

    // if item implements IModelTree, clear model parent
    private void ClearModelParent(object item)
    {
        // ClearModelParent is also called for items that are not a DependencyObject;
        // to avoid the unnecessary, expensive code in RemoveLogicalChild, check for DO first
        if (ModelParentFE != null && item is DependencyObject)
            LogicalTreeHelper.RemoveLogicalChild(ModelParentFE, null, item);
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
        RefreshOrDefer();
    }

    // Just move it.  No argument check, no events, just move current to position.
    private void _MoveCurrentToPosition(int position)
    {
        if (position < 0)
            SetCurrent(null, -1);
        else if (position >= ViewCount)
            SetCurrent(null, ViewCount);
        else
            SetCurrent(_viewList[position], position);
    }

    // fix up CurrentPosition and CurrentItem after a collection change
    private void AdjustCurrencyForAdd(int index)
    {
        if (index < 0)
            return;

        if (ViewCount == 1)
        {
            // added first item; set current at BeforeFirst
            SetCurrent(null, -1);
        }
        else if (index <= CurrentPosition) // adjust current index if insertion is earlier
        {
            var newCurrentPosition = CurrentPosition + 1;
            if (newCurrentPosition < ViewCount)
                // CurrentItem might be out of sync if underlying list is not INCC
                // or if this Add is the result of a Replace (Rem + Add)
                SetCurrent(_viewList[newCurrentPosition], newCurrentPosition);
            else
                SetCurrent(null, ViewCount);
        }
    }

    // fix up CurrentPosition and CurrentItem after a collection change
    private void AdjustCurrencyForRemove(int index)
    {
        if (index < 0)
            return;

        // adjust current index if deletion is earlier
        if (index < CurrentPosition)
        {
            var newCurrentPosition = CurrentPosition - 1;
            SetCurrent(_viewList[newCurrentPosition], newCurrentPosition);
        }
        // move currency off the deleted element
        else if (index == CurrentPosition)
        {
            _currentElementWasRemoved = true;
        }
    }

    // set CurrentItem to the item at CurrentPosition
    private void MoveCurrencyOffDeletedElement()
    {
        var lastPosition = ViewCount - 1; // OK if last is -1
        // if position falls beyond last position, move back to last position
        var newPosition = CurrentPosition < lastPosition ? CurrentPosition : lastPosition;

        // reset this before raising events to avoid problems in re-entrancy
        _currentElementWasRemoved = false;

        // ignore cancel, there's no choice in this currency change
        OnCurrentChanging();
        // update CurrentItem to match new position
        _MoveCurrentToPosition(newPosition);

        OnCurrentChanged();
    }

    private void OnPropertyChanged(string propertyName)
    {
        OnPropertyChanged(new PropertyChangedEventArgs(propertyName));
    }
}