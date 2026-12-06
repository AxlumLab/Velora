// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using MS.Internal.FontFace;
using SC = System.Collections;

namespace System.Windows.Media;

public sealed class FontFamilyMapCollection : IList<FontFamilyMap>, SC.IList
{
    private const int InitialCapacity = 8;
    private readonly CompositeFontInfo _fontInfo;
    private FontFamilyMap[] _items;

    internal FontFamilyMapCollection(CompositeFontInfo fontInfo)
    {
        _fontInfo = fontInfo;
        _items = null;
        Count = 0;
    }

    void SC.ICollection.CopyTo(Array array, int index)
    {
        ArgumentNullException.ThrowIfNull(array);

        if (array.Rank != 1)
            throw new ArgumentException(SR.Collection_CopyTo_ArrayCannotBeMultidimensional);

        var elementType = array.GetType().GetElementType();
        if (!elementType.IsAssignableFrom(typeof(FamilyTypeface)))
            throw new ArgumentException(SR.Format(SR.CannotConvertType, typeof(FamilyTypeface), elementType));

        if (index >= array.Length)
            throw new ArgumentException(SR.Format(SR.Collection_CopyTo_IndexGreaterThanOrEqualToArrayLength, "index",
                "array"));

        if (Count > array.Length - index)
            throw new ArgumentException(SR.Format(SR.Collection_CopyTo_NumberOfElementsExceedsArrayLength, index,
                "array"));

        if (Count != 0)
            Array.Copy(_items, 0, array, index, Count);
    }

    bool SC.ICollection.IsSynchronized => false;

    object SC.ICollection.SyncRoot => _fontInfo != null ? _fontInfo : this;

    int SC.IList.Add(object value)
    {
        return InsertItem(Count, ConvertValue(value));
    }

    bool SC.IList.Contains(object value)
    {
        return FindItem(value as FontFamilyMap) >= 0;
    }

    int SC.IList.IndexOf(object value)
    {
        return FindItem(value as FontFamilyMap);
    }

    void SC.IList.Insert(int index, object item)
    {
        InsertItem(index, ConvertValue(item));
    }

    void SC.IList.Remove(object value)
    {
        VerifyChangeable();
        var i = FindItem(value as FontFamilyMap);
        if (i >= 0)
            RemoveItem(i);
    }

    bool SC.IList.IsFixedSize => IsReadOnly;

    object SC.IList.this[int index]
    {
        get
        {
            RangeCheck(index);
            return _items[index];
        }

        set => SetItem(index, ConvertValue(value));
    }


    public IEnumerator<FontFamilyMap> GetEnumerator()
    {
        return new Enumerator(_items, Count);
    }

    SC.IEnumerator SC.IEnumerable.GetEnumerator()
    {
        return new Enumerator(_items, Count);
    }


    public void Add(FontFamilyMap item)
    {
        InsertItem(Count, item);
    }

    public void Clear()
    {
        ClearItems();
    }

    public bool Contains(FontFamilyMap item)
    {
        return FindItem(item) >= 0;
    }

    public void CopyTo(FontFamilyMap[] array, int index)
    {
        ArgumentNullException.ThrowIfNull(array);

        if (index >= array.Length)
            throw new ArgumentException(SR.Format(SR.Collection_CopyTo_IndexGreaterThanOrEqualToArrayLength, "index",
                "array"));

        if (Count > array.Length - index)
            throw new ArgumentException(SR.Format(SR.Collection_CopyTo_NumberOfElementsExceedsArrayLength, index,
                "array"));

        if (Count != 0)
            Array.Copy(_items, 0, array, index, Count);
    }

    public bool Remove(FontFamilyMap item)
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

    public bool IsReadOnly => _fontInfo == null;


    public int IndexOf(FontFamilyMap item)
    {
        return FindItem(item);
    }

    public void Insert(int index, FontFamilyMap item)
    {
        InsertItem(index, item);
    }

    public void RemoveAt(int index)
    {
        RemoveItem(index);
    }

    public FontFamilyMap this[int index]
    {
        get
        {
            RangeCheck(index);
            return _items[index];
        }

        set => SetItem(index, value);
    }


    private int InsertItem(int index, FontFamilyMap item)
    {
        ArgumentNullException.ThrowIfNull(item);

        VerifyChangeable();

        // Limit the number of family maps because we use ushort indexes in the skip lists.
        // To exceed this limit a user would have to have a separate family maps for almost 
        // every Unicode value, in which case (since we search sequentially) performance
        // would become a problem.
        if (Count + 1 >= ushort.MaxValue)
            throw new InvalidOperationException(SR.CompositeFont_TooManyFamilyMaps);

        // Validate the index.
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, Count);

        // PrepareToAddFamilyMap validates the familyName and updates the internal state
        // of the CompositeFontInfo object.
        _fontInfo.PrepareToAddFamilyMap(item);

        // Make room for the new item.
        if (_items == null)
        {
            _items = new FontFamilyMap[InitialCapacity];
        }
        else if (Count == _items.Length)
        {
            var items = new FontFamilyMap[Count * 2];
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

    private void SetItem(int index, FontFamilyMap item)
    {
        ArgumentNullException.ThrowIfNull(item);

        VerifyChangeable();
        RangeCheck(index);

        // PrepareToAddFamilyMap validates the familyName and updates the internal state
        // of the CompositeFontInfo object.
        _fontInfo.PrepareToAddFamilyMap(item);

        if (item.Language != _items[index].Language) _fontInfo.InvalidateFamilyMapRanges();

        _items[index] = item;
    }

    private void ClearItems()
    {
        VerifyChangeable();

        _fontInfo.InvalidateFamilyMapRanges();

        Count = 0;
        _items = null;
    }

    private void RemoveItem(int index)
    {
        VerifyChangeable();
        RangeCheck(index);

        _fontInfo.InvalidateFamilyMapRanges();

        Count--;
        for (var i = index; i < Count; ++i) _items[i] = _items[i + 1];
        _items[Count] = null;
    }

    private int FindItem(FontFamilyMap item)
    {
        if (Count != 0 && item != null)
            for (var i = 0; i < Count; ++i)
                if (_items[i].Equals(item))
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
        if (_fontInfo == null)
            throw new NotSupportedException(SR.General_ObjectIsReadOnly);
    }

    private FontFamilyMap ConvertValue(object obj)
    {
        ArgumentNullException.ThrowIfNull(obj);

        if (obj is not FontFamilyMap familyMap)
            throw new ArgumentException(SR.Format(SR.CannotConvertType, obj.GetType(), typeof(FontFamilyMap)));

        return familyMap;
    }

    private class Enumerator : IEnumerator<FontFamilyMap>, SC.IEnumerator
    {
        private readonly int _count;
        private readonly FontFamilyMap[] _items;
        private int _index;

        internal Enumerator(FontFamilyMap[] items, int count)
        {
            _items = items;
            _count = count;
            _index = -1;
            Current = null;
        }

        public bool MoveNext()
        {
            if (_index < _count)
            {
                _index++;
                if (_index < _count)
                {
                    Current = _items[_index];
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

        public FontFamilyMap Current { get; private set; }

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