// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;

// This file was generated, please do not edit it directly.
// 
// This file was generated using the common file located at:

namespace MS.Internal;

internal class WeakHashSet<T> : ICollection<T> where T : class
{
    private readonly WeakHashtable _hashTable = new();

    public void Add(T item)
    {
        if (!_hashTable.ContainsKey(item)) _hashTable.SetWeak(item, null);
    }

    public void Clear()
    {
        _hashTable.Clear();
    }

    public bool Contains(T item)
    {
        return _hashTable.ContainsKey(item);
    }

    public void CopyTo(T[] array, int arrayIndex)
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

    public bool Remove(T item)
    {
        if (_hashTable.ContainsKey(item))
        {
            _hashTable.Remove(item);
            return true;
        }

        return false;
    }


    public IEnumerator<T> GetEnumerator()
    {
        foreach (var key in _hashTable.Keys)
            if (key is WeakHashtable.EqualityWeakReference objRef)
                if (objRef.Target is T obj)
                    yield return obj;
    }


    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}