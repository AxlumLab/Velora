// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using SC = System.Collections;

namespace System.Windows.Media;

public sealed class CharacterMetricsDictionary : IDictionary<int, CharacterMetrics>, SC.IDictionary
{
    internal const int LastDeviceFontCharacterCode = 0xFFFF;

    internal const int PageShift = 8;
    internal const int PageSize = 1 << PageShift;
    internal const int PageMask = PageSize - 1;
    internal const int PageCount = (LastDeviceFontCharacterCode + 1 + (PageSize - 1)) / PageSize;
    private int _count;

    private CharacterMetrics[][] _pageTable;

    internal CharacterMetricsDictionary()
    {
    }

    SC.IDictionaryEnumerator SC.IDictionary.GetEnumerator()
    {
        return new Enumerator(this);
    }

    bool SC.ICollection.IsSynchronized => false;

    object SC.ICollection.SyncRoot => this;

    void SC.ICollection.CopyTo(Array array, int index)
    {
        ArgumentNullException.ThrowIfNull(array);

        ArgumentOutOfRangeException.ThrowIfNegative(index);

        if (index >= array.Length)
            throw new ArgumentException(SR.Format(SR.Collection_CopyTo_IndexGreaterThanOrEqualToArrayLength, "index",
                "array"));

        if (Count > array.Length - index)
            throw new ArgumentException(SR.Format(SR.Collection_CopyTo_NumberOfElementsExceedsArrayLength, index,
                "array"));

        if (array is SC.DictionaryEntry[] typedArray)
        {
            // it's an array of the exact type
            foreach (var item in this) typedArray[index++] = new SC.DictionaryEntry(item.Key, item.Value);
        }
        else
        {
            // it's an array of some other type, e.g., object[]; make sure it's one dimensional
            if (array.Rank != 1)
                throw new ArgumentException(SR.Collection_CopyTo_ArrayCannotBeMultidimensional);

            // make sure the element type is compatible
            var elementType = array.GetType().GetElementType();
            if (!elementType.IsAssignableFrom(typeof(SC.DictionaryEntry)))
                throw new ArgumentException(SR.Format(SR.CannotConvertType, typeof(SC.DictionaryEntry), elementType));

            foreach (var item in this) array.SetValue(new SC.DictionaryEntry(item.Key, item.Value), index++);
        }
    }

    bool SC.IDictionary.IsFixedSize => false;

    object SC.IDictionary.this[object key]
    {
        get => key is int ? GetValue((int)key) : null;

        set => SetValue(ConvertKey(key), ConvertValue(value), false);
    }

    SC.ICollection SC.IDictionary.Keys => GetKeys();

    SC.ICollection SC.IDictionary.Values => GetValues();

    void SC.IDictionary.Add(object key, object value)
    {
        SetValue(ConvertKey(key), ConvertValue(value), false);
    }

    bool SC.IDictionary.Contains(object key)
    {
        return key is int && GetValue((int)key) != null;
    }

    void SC.IDictionary.Remove(object key)
    {
        if (key is int) RemoveValue((int)key, null);
    }


    [CLSCompliant(false)]
    public IEnumerator<KeyValuePair<int, CharacterMetrics>> GetEnumerator()
    {
        return new Enumerator(this);
    }

    SC.IEnumerator SC.IEnumerable.GetEnumerator()
    {
        return new Enumerator(this);
    }

    public bool TryGetValue(int key, out CharacterMetrics value)
    {
        value = GetValue(key);
        return value != null;
    }


    public int Count
    {
        get
        {
            if (_count == 0) _count = CountValues();
            return _count;
        }
    }

    public bool IsReadOnly => false;

    [CLSCompliant(false)]
    public void Add(KeyValuePair<int, CharacterMetrics> item)
    {
        SetValue(
            item.Key,
            item.Value,
            true // failIfExists
        );
    }

    public void Clear()
    {
        _count = 0;
        _pageTable = null;
    }

    [CLSCompliant(false)]
    public bool Contains(KeyValuePair<int, CharacterMetrics> item)
    {
        return item.Value != null && item.Value.Equals(GetValue(item.Key));
    }

    [CLSCompliant(false)]
    public void CopyTo(KeyValuePair<int, CharacterMetrics>[] array, int index)
    {
        ArgumentNullException.ThrowIfNull(array);

        ArgumentOutOfRangeException.ThrowIfNegative(index);

        if (index >= array.Length)
            throw new ArgumentException(SR.Format(SR.Collection_CopyTo_IndexGreaterThanOrEqualToArrayLength, "index",
                "array"));

        var pageTable = _pageTable;
        if (pageTable != null)
        {
            var k = index;

            for (var i = 0; i < pageTable.Length; ++i)
            {
                var page = pageTable[i];
                if (page != null)
                    for (var j = 0; j < page.Length; ++j)
                    {
                        var metrics = page[j];
                        if (metrics != null)
                        {
                            if (k >= array.Length)
                                throw new ArgumentException(SR.Format(
                                    SR.Collection_CopyTo_NumberOfElementsExceedsArrayLength, index, "array"));

                            array[k++] = new KeyValuePair<int, CharacterMetrics>(
                                (i << PageShift) | j,
                                metrics
                            );
                        }
                    }
            }
        }
    }

    [CLSCompliant(false)]
    public bool Remove(KeyValuePair<int, CharacterMetrics> item)
    {
        return item.Value != null && RemoveValue(item.Key, item.Value);
    }


    public void Add(int key, CharacterMetrics value)
    {
        SetValue(key, value, true);
    }

    public bool ContainsKey(int key)
    {
        return GetValue(key) != null;
    }

    public bool Remove(int key)
    {
        return RemoveValue(key, null);
    }

    public CharacterMetrics this[int key]
    {
        get => GetValue(key);
        set => SetValue(key, value, false);
    }

    [CLSCompliant(false)] public ICollection<int> Keys => GetKeys();

    [CLSCompliant(false)] public ICollection<CharacterMetrics> Values => GetValues();

    internal CharacterMetrics[] GetPage(int i)
    {
        return _pageTable?[i];
    }

    private CharacterMetrics[] GetPageFromUnicodeScalar(int unicodeScalar)
    {
        var i = unicodeScalar >> PageShift;

        CharacterMetrics[] page;

        if (_pageTable != null)
        {
            page = _pageTable[i];
            if (page == null) _pageTable[i] = page = new CharacterMetrics[PageSize];
        }
        else
        {
            _pageTable = new CharacterMetrics[PageCount][];
            _pageTable[i] = page = new CharacterMetrics[PageSize];
        }

        return page;
    }

    private void SetValue(int key, CharacterMetrics value, bool failIfExists)
    {
        if (key is < 0 or > LastDeviceFontCharacterCode)
            throw new ArgumentOutOfRangeException(SR.Format(SR.CodePointOutOfRange, key));

        ArgumentNullException.ThrowIfNull(value);

        var page = GetPageFromUnicodeScalar(key);
        var i = key & PageMask;

        if (failIfExists && page[i] != null)
            throw new ArgumentException(SR.Format(SR.CollectionDuplicateKey, key));

        page[i] = value;
        _count = 0;
    }

    internal CharacterMetrics GetValue(int key)
    {
        CharacterMetrics metrics = null;

        if (key >= 0 && key <= FontFamilyMap.LastUnicodeScalar && _pageTable != null)
        {
            var page = _pageTable[key >> PageShift];
            if (page != null)
                metrics = page[key & PageMask];
        }

        return metrics;
    }

    private bool RemoveValue(int key, CharacterMetrics value)
    {
        if (key >= 0 && key <= FontFamilyMap.LastUnicodeScalar && _pageTable != null)
        {
            var page = _pageTable[key >> PageShift];
            if (page != null)
            {
                var i = key & PageMask;
                var metrics = page[i];

                if (metrics != null && (value == null || metrics.Equals(value)))
                {
                    page[i] = null;
                    _count = 0;
                    return true;
                }
            }
        }

        return false;
    }

    private CharacterMetrics GetNextValue(ref int unicodeScalar)
    {
        var pageTable = _pageTable;
        if (pageTable != null)
        {
            var j = (unicodeScalar + 1) & PageMask;

            for (var i = (unicodeScalar + 1) >> PageShift; i < PageCount; ++i)
            {
                var page = pageTable[i];
                if (page != null)
                {
                    for (; j < PageSize; ++j)
                    {
                        var metrics = page[j];
                        if (metrics != null)
                        {
                            unicodeScalar = (i << PageShift) | j;
                            return metrics;
                        }
                    }

                    j = 0;
                }
            }
        }

        unicodeScalar = int.MaxValue;
        return null;
    }

    private int CountValues()
    {
        var c = 0;

        var pageTable = _pageTable;
        if (pageTable != null)
            for (var i = 0; i < pageTable.Length; ++i)
            {
                var page = pageTable[i];
                if (page != null)
                    for (var j = 0; j < page.Length; ++j)
                        if (page[j] != null)
                            ++c;
            }

        return c;
    }

    private int[] GetKeys()
    {
        var result = new int[Count];
        var i = 0;
        foreach (var pair in this) result[i++] = pair.Key;
        return result;
    }

    private CharacterMetrics[] GetValues()
    {
        var result = new CharacterMetrics[Count];
        var i = 0;
        foreach (var pair in this) result[i++] = pair.Value;
        return result;
    }

    internal static int ConvertKey(object key)
    {
        ArgumentNullException.ThrowIfNull(key);

        int value;

        if (key is string s)
        {
            var i = 0;
            if (!FontFamilyMap.ParseHexNumber(s, ref i, out value) || i < s.Length)
                throw new ArgumentException(SR.Format(SR.CannotConvertStringToType, s, "int"), nameof(key));
        }
        else if (key is int)
        {
            value = (int)key;
        }
        else
        {
            throw new ArgumentException(SR.Format(SR.CannotConvertType, key.GetType(), "int"), nameof(key));
        }

        if (value is < 0 or > FontFamilyMap.LastUnicodeScalar)
            throw new ArgumentException(SR.Format(SR.CodePointOutOfRange, value), nameof(key));

        return value;
    }

    private CharacterMetrics ConvertValue(object value)
    {
        if (value is CharacterMetrics metrics)
            return metrics;

        ArgumentNullException.ThrowIfNull(value);

        throw new ArgumentException(SR.Format(SR.CannotConvertType, typeof(CharacterMetrics), value.GetType()));
    }

    private struct Enumerator : SC.IDictionaryEnumerator, IEnumerator<KeyValuePair<int, CharacterMetrics>>
    {
        private readonly CharacterMetricsDictionary _dictionary;
        private int _unicodeScalar;
        private CharacterMetrics _value;

        internal Enumerator(CharacterMetricsDictionary dictionary)
        {
            _dictionary = dictionary;
            _unicodeScalar = -1;
            _value = null;
        }

        void IDisposable.Dispose()
        {
        }

        public bool MoveNext()
        {
            if (_unicodeScalar < int.MaxValue) _value = _dictionary.GetNextValue(ref _unicodeScalar);
            return _value != null;
        }

        void SC.IEnumerator.Reset()
        {
            _unicodeScalar = -1;
        }

        // Current object in the sequence, which for an IDictionaryEnumerator
        // is expected to be a DictionaryEntry.
        object SC.IEnumerator.Current
        {
            get
            {
                var entry = GetCurrentEntry();
                return new SC.DictionaryEntry(entry.Key, entry.Value);
            }
        }

        // Current property for generic enumerator.
        public KeyValuePair<int, CharacterMetrics> Current => new(_unicodeScalar, _value);

        private KeyValuePair<int, CharacterMetrics> GetCurrentEntry()
        {
            if (_value != null)
                return new KeyValuePair<int, CharacterMetrics>(_unicodeScalar, _value);
            throw new InvalidOperationException(SR.Enumerator_VerifyContext);
        }

        SC.DictionaryEntry SC.IDictionaryEnumerator.Entry
        {
            get
            {
                var entry = GetCurrentEntry();
                return new SC.DictionaryEntry(entry.Key, entry.Value);
            }
        }

        object SC.IDictionaryEnumerator.Key => GetCurrentEntry().Key;

        object SC.IDictionaryEnumerator.Value => GetCurrentEntry().Value;
    }
}