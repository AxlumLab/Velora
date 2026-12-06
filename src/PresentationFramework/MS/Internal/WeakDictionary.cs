// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;

namespace MS.Internal;

internal class WeakDictionary<TKey, TValue> : IDictionary<TKey, TValue> where TKey : class
{
    private readonly IWeakHashtable _hashTable = WeakHashtable.FromKeyType(typeof(TKey));
    private KeyCollection<TKey, TValue> _keys;
    private ValueCollection<TKey, TValue> _values;


    public void Add(TKey key, TValue value)
    {
        _hashTable.SetWeak(key, value);
    }

    public bool ContainsKey(TKey key)
    {
        return _hashTable.ContainsKey(key);
    }

    public ICollection<TKey> Keys
    {
        get
        {
            _keys ??= new KeyCollection<TKey, TValue>(this);
            return _keys;
        }
    }

    public bool Remove(TKey key)
    {
        if (_hashTable.ContainsKey(key))
        {
            _hashTable.Remove(key);
            return true;
        }

        return false;
    }

    public bool TryGetValue(TKey key, out TValue value)
    {
        if (_hashTable.ContainsKey(key))
        {
            value = (TValue)_hashTable[key];
            return true;
        }

        value = default;
        return false;
    }

    public ICollection<TValue> Values
    {
        get
        {
            _values ??= new ValueCollection<TKey, TValue>(this);
            return _values;
        }
    }

    public TValue this[TKey key]
    {
        get
        {
            if (!_hashTable.ContainsKey(key)) throw new KeyNotFoundException();
            return (TValue)_hashTable[key];
        }
        set => _hashTable.SetWeak(key, value);
    }


    public void Add(KeyValuePair<TKey, TValue> item)
    {
        Add(item.Key, item.Value);
    }

    public void Clear()
    {
        _hashTable.Clear();
    }

    public bool Contains(KeyValuePair<TKey, TValue> item)
    {
        if (!_hashTable.ContainsKey(item.Key)) return false;

        if (Equals(_hashTable[item.Key], item.Value)) return true;

        return false;
    }

    public void CopyTo(KeyValuePair<TKey, TValue>[] array, int arrayIndex)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(arrayIndex);
        ArgumentNullException.ThrowIfNull(array);

        var count = 0;
        foreach (var item in this) count++;

        ArgumentOutOfRangeException.ThrowIfGreaterThan(arrayIndex, array.Length - count);

        foreach (var item in this) array[arrayIndex++] = item;
    }

    public int Count => _hashTable.Count;

    public bool IsReadOnly => false;

    public bool Remove(KeyValuePair<TKey, TValue> item)
    {
        if (Contains(item)) return Remove(item.Key);
        return false;
    }


    public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator()
    {
        foreach (var obj in _hashTable.Keys)
            if (_hashTable.UnwrapKey(obj) is TKey key)
                yield return new KeyValuePair<TKey, TValue>(key, (TValue)_hashTable[obj]);
    }


    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    private class KeyCollection<KeyType, ValueType> : ICollection<KeyType> where KeyType : class
    {
        public KeyCollection(WeakDictionary<KeyType, ValueType> dict)
        {
            Dict = dict;
        }

        public WeakDictionary<KeyType, ValueType> Dict { get; }


        public void Add(KeyType item)
        {
            throw new NotImplementedException();
        }

        public void Clear()
        {
            throw new NotImplementedException();
        }

        public bool Contains(KeyType item)
        {
            return Dict.ContainsKey(item);
        }

        public void CopyTo(KeyType[] array, int arrayIndex)
        {
            throw new NotImplementedException();
        }

        public int Count => Dict.Count;

        public bool IsReadOnly => true;

        public bool Remove(KeyType item)
        {
            throw new NotImplementedException();
        }


        public IEnumerator<KeyType> GetEnumerator()
        {
            var hashTable = Dict._hashTable;
            foreach (var obj in hashTable.Keys)
                if (hashTable.UnwrapKey(obj) is KeyType key)
                    yield return key;
        }


        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }


    private class ValueCollection<KeyType, ValueType> : ICollection<ValueType> where KeyType : class
    {
        public ValueCollection(WeakDictionary<KeyType, ValueType> dict)
        {
            Dict = dict;
        }

        public WeakDictionary<KeyType, ValueType> Dict { get; }


        public void Add(ValueType item)
        {
            throw new NotImplementedException();
        }

        public void Clear()
        {
            throw new NotImplementedException();
        }

        public bool Contains(ValueType item)
        {
            throw new NotImplementedException();
        }

        public void CopyTo(ValueType[] array, int arrayIndex)
        {
            throw new NotImplementedException();
        }

        public int Count => Dict.Count;

        public bool IsReadOnly => true;

        public bool Remove(ValueType item)
        {
            throw new NotImplementedException();
        }


        public IEnumerator<ValueType> GetEnumerator()
        {
            var hashTable = Dict._hashTable;
            foreach (var obj in hashTable.Keys)
                if (hashTable.UnwrapKey(obj) is KeyType key)
                    yield return (ValueType)hashTable[obj];
        }


        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }
}