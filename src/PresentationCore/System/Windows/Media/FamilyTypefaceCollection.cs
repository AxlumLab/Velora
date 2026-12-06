// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using SC = System.Collections;

namespace System.Windows.Media;

public sealed class FamilyTypefaceCollection : IList<FamilyTypeface>, SC.IList
{
    private const int InitialCapacity = 2;
    private readonly ICollection<Typeface> _innerList;
    private FamilyTypeface[] _items;

    internal FamilyTypefaceCollection()
    {
        _innerList = null;
        _items = null;
        Count = 0;
    }

    internal FamilyTypefaceCollection(ICollection<Typeface> innerList)
    {
        _innerList = innerList;
        _items = null;
        Count = innerList.Count;
    }

    void SC.ICollection.CopyTo(Array array, int index)
    {
        CopyItems(array, index);
    }

    bool SC.ICollection.IsSynchronized => false;

    object SC.ICollection.SyncRoot => this;

    int SC.IList.Add(object value)
    {
        return InsertItem(Count, ConvertValue(value));
    }

    bool SC.IList.Contains(object value)
    {
        return FindItem(value as FamilyTypeface) >= 0;
    }

    int SC.IList.IndexOf(object value)
    {
        return FindItem(value as FamilyTypeface);
    }

    void SC.IList.Insert(int index, object item)
    {
        InsertItem(index, ConvertValue(item));
    }

    void SC.IList.Remove(object value)
    {
        VerifyChangeable();
        var i = FindItem(value as FamilyTypeface);
        if (i >= 0)
            RemoveItem(i);
    }

    bool SC.IList.IsFixedSize => IsReadOnly;

    object SC.IList.this[int index]
    {
        get => GetItem(index);

        set => SetItem(index, ConvertValue(value));
    }


    public IEnumerator<FamilyTypeface> GetEnumerator()
    {
        return new Enumerator(this);
    }

    SC.IEnumerator SC.IEnumerable.GetEnumerator()
    {
        return new Enumerator(this);
    }


    public void Add(FamilyTypeface item)
    {
        InsertItem(Count, item);
    }

    public void Clear()
    {
        ClearItems();
    }

    public bool Contains(FamilyTypeface item)
    {
        return FindItem(item) >= 0;
    }

    public void CopyTo(FamilyTypeface[] array, int index)
    {
        CopyItems(array, index);
    }

    public bool Remove(FamilyTypeface item)
    {
        VerifyChangeable();
        var i = FindItem(item);
        if (i >= 0)
        {
            RemoveAt(i);
            return true;
        }

        return false;
    }

    public int Count { get; private set; }

    public bool IsReadOnly => _innerList != null;


    public int IndexOf(FamilyTypeface item)
    {
        return FindItem(item);
    }

    public void Insert(int index, FamilyTypeface item)
    {
        InsertItem(index, item);
    }

    public void RemoveAt(int index)
    {
        RemoveItem(index);
    }

    public FamilyTypeface this[int index]
    {
        get => GetItem(index);

        set => SetItem(index, value);
    }


    private int InsertItem(int index, FamilyTypeface item)
    {
        ArgumentNullException.ThrowIfNull(item);

        VerifyChangeable();

        // Validate the index.
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, Count);

        // We can't have two items with same style, weight, stretch.
        if (FindItem(item) >= 0)
            throw new ArgumentException(SR.CompositeFont_DuplicateTypeface);

        // Make room for the new item.
        if (_items == null)
        {
            _items = new FamilyTypeface[InitialCapacity];
        }
        else if (Count == _items.Length)
        {
            var items = new FamilyTypeface[Count * 2];
            for (var i = 0; i < index; ++i)
                items[i] = _items[i];
            for (var i = index; i < Count; ++i)
                items[i + 1] = _items[i];
            _items = items;
        }
        else if (index < Count)
        {
            for (var i = Count - 1; i >= index; --i)
                _items[i + 1] = _items[i];
        }

        // Add the item.
        _items[index] = item;
        Count++;

        return index;
    }

    private void InitializeItemsFromInnerList()
    {
        if (_innerList != null && _items == null)
        {
            // Create the array.
            var items = new FamilyTypeface[Count];

            // Create a FamilyTypeface for each Typeface in the inner list.
            var i = 0;
            foreach (var face in _innerList) items[i++] = new FamilyTypeface(face);

            // For thread-safety, set _items to the fully-initialized array at the end.
            _items = items;
        }
    }

    private FamilyTypeface GetItem(int index)
    {
        RangeCheck(index);
        InitializeItemsFromInnerList();
        return _items[index];
    }

    private void SetItem(int index, FamilyTypeface item)
    {
        ArgumentNullException.ThrowIfNull(item);

        VerifyChangeable();
        RangeCheck(index);

        _items[index] = item;
    }

    private void ClearItems()
    {
        VerifyChangeable();

        Count = 0;
        _items = null;
    }

    private void RemoveItem(int index)
    {
        VerifyChangeable();
        RangeCheck(index);

        Count--;
        for (var i = index; i < Count; ++i) _items[i] = _items[i + 1];
        _items[Count] = null;
    }

    private int FindItem(FamilyTypeface item)
    {
        InitializeItemsFromInnerList();
        if (Count != 0 && item != null)
            for (var i = 0; i < Count; ++i)
                if (GetItem(i).Equals(item))
                    return i;

        return -1;
    }

    private void RangeCheck(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Count);
    }

    private void VerifyChangeable()
    {
        if (_innerList != null)
            throw new NotSupportedException(SR.General_ObjectIsReadOnly);
    }

    private FamilyTypeface ConvertValue(object obj)
    {
        ArgumentNullException.ThrowIfNull(obj);

        if (obj is not FamilyTypeface familyTypeface)
            throw new ArgumentException(SR.Format(SR.CannotConvertType, obj.GetType(), typeof(FamilyTypeface)));

        return familyTypeface;
    }

    private void CopyItems(Array array, int index)
    {
        ArgumentNullException.ThrowIfNull(array);

        if (array.Rank != 1)
            throw new ArgumentException(SR.Collection_CopyTo_ArrayCannotBeMultidimensional);

        var elementType = array.GetType().GetElementType();
        if (!elementType.IsAssignableFrom(typeof(FamilyTypeface)))
            throw new ArgumentException(SR.Format(SR.CannotConvertType, typeof(FamilyTypeface[]), elementType));

        if (index >= array.Length)
            throw new ArgumentException(SR.Format(SR.Collection_CopyTo_IndexGreaterThanOrEqualToArrayLength, "index",
                "array"));

        if (Count > array.Length - index)
            throw new ArgumentException(SR.Format(SR.Collection_CopyTo_NumberOfElementsExceedsArrayLength, index,
                "array"));

        if (Count != 0)
        {
            InitializeItemsFromInnerList();
            Array.Copy(_items, 0, array, index, Count);
        }
    }

    private class Enumerator : IEnumerator<FamilyTypeface>, SC.IEnumerator
    {
        private readonly FamilyTypefaceCollection _list;
        private int _index;

        internal Enumerator(FamilyTypefaceCollection list)
        {
            _list = list;
            _index = -1;
            Current = null;
        }

        public bool MoveNext()
        {
            var count = _list.Count;

            if (_index < count)
            {
                _index++;
                if (_index < count)
                {
                    Current = _list[_index];
                    return true;
                }
            }

            Current = null;
            return false;
        }

        void SC.IEnumerator.Reset()
        {
            _index = -1;
        }

        public FamilyTypeface Current { get; private set; }

        object SC.IEnumerator.Current
        {
            get
            {
                // If there is no current item a non-generic IEnumerator should throw an exception,
                // but a generic IEnumerator<T> is not required to.
                if (Current == null)
                    throw new InvalidOperationException(SR.Enumerator_VerifyContext);

                return Current;
            }
        }

        public void Dispose()
        {
        }
    }
}