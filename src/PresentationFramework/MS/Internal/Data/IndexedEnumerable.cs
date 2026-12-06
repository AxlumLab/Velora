// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: offers optimistic indexer, i.e. this[int index] { get; }
//      for a collection implementing IEnumerable, assuming that after an initial request
//      to read item[N], the following indices will be a sequence for index N+1, N+2 etc.
//

using System.Collections;
using System.Collections.Specialized;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace MS.Internal.Data;

internal class IndexedEnumerable : IEnumerable, IWeakEventListener
{
    private int _cachedCount = -1;
    private int _cachedIndex = -1;
    private bool? _cachedIsEmpty;
    private object _cachedItem;
    private int _cachedVersion = -1;
    private IEnumerator _changeTracker;


    private IEnumerator _enumerator;

    private int _enumeratorVersion;

    private PropertyInfo _reflectedCount;
    private MethodInfo _reflectedIndexOf;
    private PropertyInfo _reflectedItemAt;

    internal IndexedEnumerable(IEnumerable collection)
        : this(collection, null)
    {
    }

    internal IndexedEnumerable(IEnumerable collection, Predicate<object> filterCallback)
    {
        FilterCallback = filterCallback;
        SetCollection(collection);

        // observe source collection for changes to invalidate enumerators
        // for IList we can get all information directly from the source collection,
        // no need to track changes, no need to hook notification
        if (List == null)
            if (collection is INotifyCollectionChanged icc)
                CollectionChangedEventManager.AddHandler(icc, OnCollectionChanged);
    }


    internal int Count
    {
        get
        {
            EnsureCacheCurrent();

            // try if source collection has a Count property
            if (GetNativeCount(out var count)) return count;

            // use a previously calculated Count
            if (_cachedCount >= 0) return _cachedCount;

            // calculate and cache current Count value, using (filtered) enumerator
            count = 0;
            foreach (var unused in this) ++count;

            _cachedCount = count;
            _cachedIsEmpty = _cachedCount == 0;
            return count;
        }
    }

    // cheaper than (Count == 0)
    internal bool IsEmpty
    {
        get
        {
            // try if source collection has a IsEmpty property
            if (GetNativeIsEmpty(out var isEmpty)) return isEmpty;

            if (_cachedIsEmpty.HasValue) return _cachedIsEmpty.Value;

            // determine using (filtered) enumerator
            var ie = GetEnumerator();
            _cachedIsEmpty = !ie.MoveNext();

            var d = ie as IDisposable;
            d?.Dispose();

            if (_cachedIsEmpty.Value)
                _cachedCount = 0;
            return _cachedIsEmpty.Value;
        }
    }

    internal object this[int index]
    {
        get
        {
            // try if source collection has a indexer
            if (GetNativeItemAt(index, out var value)) return value;

            ArgumentOutOfRangeException.ThrowIfNegative(index);

            var moveBy = index - _cachedIndex;
            if (moveBy < 0)
            {
                // new index is before current position, need to reset enumerators
                UseNewEnumerator(); // recreate a new enumerator, must not call .Reset anymore
                moveBy = index + 1; // force at least one MoveNext
            }

            // if the enumerator is still valid, then we can
            // just use the cached value.
            if (EnsureCacheCurrent())
            {
                if (index == _cachedIndex)
                    return _cachedItem;
            }
            else
            {
                // there are new enumerators, caches were cleared, recalculate moveBy
                moveBy = index + 1; // force at least one MoveNext
            }

            // position enumerator at new index:
            while (moveBy > 0 && _enumerator.MoveNext()) moveBy--;

            // moved beyond the end of the enumerator?
            if (moveBy != 0) throw new ArgumentOutOfRangeException(nameof(index)); // validating the index argument

            CacheCurrentItem(index, _enumerator.Current);
            return _cachedItem;
        }
    }

    internal IEnumerable Enumerable { get; private set; }

    internal ICollection Collection { get; private set; }

    internal IList List { get; private set; }

    internal CollectionView CollectionView { get; private set; }


    private Predicate<object> FilterCallback { get; set; }


    public IEnumerator GetEnumerator()
    {
        return new FilteredEnumerator(this, Enumerable, FilterCallback);
    }


    bool IWeakEventListener.ReceiveWeakEvent(Type managerType, object sender, EventArgs e)
    {
        return ReceiveWeakEvent(managerType, sender, e);
    }


    internal int IndexOf(object item)
    {
        // try if source collection has a IndexOf method
        if (GetNativeIndexOf(item, out var index)) return index;

        // if the enumerator is still valid, then we can
        // just use the cached item.
        if (EnsureCacheCurrent())
            if (item == _cachedItem)
                return _cachedIndex;

        // If item != cached item, that doesn’t mean that the enumerator
        // is `blown, it just means we have to go find the item represented by item.
        index = -1;
        // only ask for fresh enumerator if current enumerator already was moved before
        if (_cachedIndex >= 0)
            // force a new enumerator
            UseNewEnumerator();
        var i = 0;
        while (_enumerator.MoveNext())
        {
            if (Equals(_enumerator.Current, item))
            {
                index = i;
                break;
            }

            ++i;
        }

        // update cache if item was found
        if (index >= 0)
        {
            CacheCurrentItem(index, _enumerator.Current);
        }
        else
        {
            // item not found and moved enumerator to end -> release it
            ClearAllCaches();
            DisposeEnumerator(ref _enumerator);
        }

        return index;
    }

    internal static void CopyTo(IEnumerable collection, Array array, int index)
    {
        Invariant.Assert(collection != null, "collection is null");
        Invariant.Assert(array != null, "target array is null");
        Invariant.Assert(array.Rank == 1, "expected array of rank=1");
        Invariant.Assert(index >= 0, "index must be positive");

        if (collection is ICollection ic)
        {
            ic.CopyTo(array, index);
        }
        else
        {
            var list = (IList)array;

            foreach (var item in collection)
                if (index < array.Length)
                {
                    list[index] = item;
                    ++index;
                }
                else
                {
                    // The number of elements in the source ICollection is greater than
                    // the available space from index to the end of the destination array.
                    throw new ArgumentException(SR.CopyToNotEnoughSpace, nameof(index));
                }
        }
    }


    internal void Invalidate()
    {
        ClearAllCaches();

        // only track changes if source collection isn't already of type IList
        if (List == null)
            if (Enumerable is INotifyCollectionChanged icc)
                CollectionChangedEventManager.RemoveHandler(icc, OnCollectionChanged);

        Enumerable = null;
        DisposeEnumerator(ref _enumerator);
        DisposeEnumerator(ref _changeTracker);
        Collection = null;
        List = null;
        FilterCallback = null;
    }

    private void CacheCurrentItem(int index, object item)
    {
        _cachedIndex = index;
        _cachedItem = item;
        _cachedVersion = _enumeratorVersion;
    }

    // checks and returns if cached values are still current
    private bool EnsureCacheCurrent()
    {
        var version = EnsureEnumerator();

        if (version != _cachedVersion)
        {
            ClearAllCaches();
            _cachedVersion = version;
        }

        var isCacheCurrent = version == _cachedVersion && _cachedIndex >= 0;

#if DEBUG
        if (isCacheCurrent)
        {
            object current = null;
            try
            {
                current = _enumerator.Current;
            }
            catch (InvalidOperationException)
            {
                Debug.Fail("EnsureCacheCurrent: _enumerator.Current failed with InvalidOperationException");
            }

            Debug.Assert(ItemsControl.EqualsEx(_cachedItem, current),
                "EnsureCacheCurrent: _cachedItem out of sync with _enumerator.Current");
        }
#endif // DEBUG
        return isCacheCurrent;
    }


    // returns the current EnumeratorVersion to indicate
    // whether any cached values may be valid.
    private int EnsureEnumerator()
    {
        if (_enumerator == null)
            UseNewEnumerator();
        else
            try
            {
                _changeTracker.MoveNext();
            }
            catch (InvalidOperationException)
            {
                // collection was changed - start over with a new enumerator
                UseNewEnumerator();
            }

        return _enumeratorVersion;
    }

    private void UseNewEnumerator()
    {
        // if _enumeratorVersion exceeds MaxValue, then it
        // will roll back to MinValue, and continue on from there.
        unchecked
        {
            ++_enumeratorVersion;
        }

        DisposeEnumerator(ref _changeTracker);
        _changeTracker = Enumerable.GetEnumerator();
        DisposeEnumerator(ref _enumerator);
        _enumerator = GetEnumerator();
        _cachedIndex = -1; // will force at least one MoveNext
        _cachedItem = null;
    }

    private void InvalidateEnumerator()
    {
        // if _enumeratorVersion exceeds MaxValue, then it
        // will roll back to MinValue, and continue on from there.
        unchecked
        {
            ++_enumeratorVersion;
        }

        DisposeEnumerator(ref _enumerator);
        ClearAllCaches();
    }

    private void DisposeEnumerator(ref IEnumerator ie)
    {
        var d = ie as IDisposable;
        d?.Dispose();

        ie = null;
    }

    private void ClearAllCaches()
    {
        _cachedItem = null;
        _cachedIndex = -1;
        _cachedCount = -1;
    }

    private void SetCollection(IEnumerable collection)
    {
        Invariant.Assert(collection != null);
        Enumerable = collection;
        Collection = collection as ICollection;
        List = collection as IList;
        CollectionView = collection as CollectionView;

        // try finding Count, IndexOf and indexer members via reflection
        if (List == null && CollectionView == null)
        {
            var srcType = collection.GetType();
            // try reflection for IndexOf(object)
            var mi = srcType.GetMethod("IndexOf", [typeof(object)]);
            if (mi != null && mi.ReturnType == typeof(int)) _reflectedIndexOf = mi;

            // find matching indexer
            var defaultMembers = srcType.GetDefaultMembers();
            for (var i = 0; i <= defaultMembers.Length - 1; i++)
            {
                var pi = defaultMembers[i] as PropertyInfo;
                if (pi != null)
                {
                    var indexerParameters = pi.GetIndexParameters();
                    if (indexerParameters.Length == 1)
                        if (indexerParameters[0].ParameterType.IsAssignableFrom(typeof(int)))
                        {
                            _reflectedItemAt = pi;
                            break;
                        }
                }
            }

            if (Collection == null)
            {
                // try reflection for Count property
                var pi = srcType.GetProperty("Count", typeof(int));
                if (pi != null) _reflectedCount = pi;
            }
        }
    }

    // to avoid slower calculation walking a IEnumerable,
    // try retreiving the requested value from source collection
    // if it implements ICollection, IList or CollectionView
    private bool GetNativeCount(out int value)
    {
        var isNativeValue = false;
        value = -1;
        if (Collection != null)
        {
            value = Collection.Count;
            isNativeValue = true;
        }
        else if (CollectionView != null)
        {
            value = CollectionView.Count;
            isNativeValue = true;
        }
        else if (_reflectedCount != null)
        {
            try
            {
                value = (int)_reflectedCount.GetValue(Enumerable, null);
                isNativeValue = true;
            }
            catch (MethodAccessException)
            {
                // revert to walking the IEnumerable
                // under partial trust, some properties are not accessible even though they are public
                // see bug 1415832
                _reflectedCount = null;
                isNativeValue = false;
            }
        }

        return isNativeValue;
    }

    private bool GetNativeIsEmpty(out bool isEmpty)
    {
        var isNativeValue = false;
        isEmpty = true;
        if (Collection != null)
        {
            isEmpty = Collection.Count == 0;
            isNativeValue = true;
        }
        else if (CollectionView != null)
        {
            isEmpty = CollectionView.IsEmpty;
            isNativeValue = true;
        }
        else if (_reflectedCount != null)
        {
            try
            {
                isEmpty = (int)_reflectedCount.GetValue(Enumerable, null) == 0;
                isNativeValue = true;
            }
            catch (MethodAccessException)
            {
                // revert to walking the IEnumerable
                // under partial trust, some properties are not accessible even though they are public
                // see bug 1415832
                _reflectedCount = null;
                isNativeValue = false;
            }
        }

        return isNativeValue;
    }

    private bool GetNativeIndexOf(object item, out int value)
    {
        var isNativeValue = false;
        value = -1;
        if (List != null && FilterCallback == null)
        {
            value = List.IndexOf(item);
            isNativeValue = true;
        }
        else if (CollectionView != null)
        {
            value = CollectionView.IndexOf(item);
            isNativeValue = true;
        }
        else if (_reflectedIndexOf != null)
        {
            try
            {
                value = (int)_reflectedIndexOf.Invoke(Enumerable, [item]);
                isNativeValue = true;
            }
            catch (MethodAccessException)
            {
                // revert to walking the IEnumerable
                // under partial trust, some properties are not accessible even though they are public
                // see bug 1415832
                _reflectedIndexOf = null;
                isNativeValue = false;
            }
        }

        return isNativeValue;
    }

    private bool GetNativeItemAt(int index, out object value)
    {
        var isNativeValue = false;
        value = null;
        if (List != null)
        {
            value = List[index];
            isNativeValue = true;
        }
        else if (CollectionView != null)
        {
            value = CollectionView.GetItemAt(index);
            isNativeValue = true;
        }
        else if (_reflectedItemAt != null)
        {
            try
            {
                value = _reflectedItemAt.GetValue(Enumerable, [index]);
                isNativeValue = true;
            }
            catch (MethodAccessException)
            {
                // revert to walking the IEnumerable
                // under partial trust, some properties are not accessible even though they are public
                // see bug 1415832
                _reflectedItemAt = null;
                isNativeValue = false;
            }
        }

        return isNativeValue;
    }

    protected virtual bool ReceiveWeakEvent(Type managerType, object sender, EventArgs e)
    {
        return false; // this method is no longer used (but must remain, for compat)
    }

    private void OnCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        InvalidateEnumerator();
    }


    private class FilteredEnumerator : IEnumerator, IDisposable
    {
        private readonly IEnumerable _enumerable;
        private readonly Predicate<object> _filterCallback;
        private readonly IndexedEnumerable _indexedEnumerable;
        private IEnumerator _enumerator;

        public FilteredEnumerator(IndexedEnumerable indexedEnumerable, IEnumerable enumerable,
            Predicate<object> filterCallback)
        {
            _enumerable = enumerable;
            _enumerator = _enumerable.GetEnumerator();
            _filterCallback = filterCallback;
            _indexedEnumerable = indexedEnumerable;
        }

        public void Dispose()
        {
            var d = _enumerator as IDisposable;
            d?.Dispose();
            _enumerator = null;
        }

        void IEnumerator.Reset()
        {
            if (_indexedEnumerable.Enumerable == null)
                throw new InvalidOperationException(SR.EnumeratorVersionChanged);

            Dispose();
            _enumerator = _enumerable.GetEnumerator();
        }

        bool IEnumerator.MoveNext()
        {
            bool returnValue;

            if (_indexedEnumerable.Enumerable == null)
                throw new InvalidOperationException(SR.EnumeratorVersionChanged);

            if (_filterCallback == null)
                returnValue = _enumerator.MoveNext();
            else
                while ((returnValue = _enumerator.MoveNext()) && !_filterCallback(_enumerator.Current))
                    ;

            return returnValue;
        }

        object IEnumerator.Current => _enumerator.Current;
    }
}