// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

// 
//
// Description: PartialList is used when the developer needs to pass an IList range to 
//              a function that takes generic IList interface.
// 
//
//  
//
//

using System.Collections;

namespace MS.Internal;

internal class PartialList<T> : IList<T>
{
    private readonly int _initialIndex;
    private readonly IList<T> _list;

    public PartialList(IList<T> list, int initialIndex, int count)
    {
        // make sure early that the caller didn't miscalculate index and count
        Debug.Assert(initialIndex >= 0 && initialIndex + count <= list.Count);

        _list = list;
        _initialIndex = initialIndex;
        Count = count;
    }


    public void RemoveAt(int index)
    {
        // PartialList is read only.
        throw new NotSupportedException();
    }

    public void Insert(int index, T item)
    {
        // PartialList is read only.
        throw new NotSupportedException();
    }

    public T this[int index]
    {
        get => _list[index + _initialIndex];
        set => throw
            // PartialList is read only.
            new NotSupportedException();
    }

    public int IndexOf(T item)
    {
        var index = _list.IndexOf(item);
        if (index == -1 || index < _initialIndex || index - _initialIndex >= Count)
            return -1;

        return index - _initialIndex;
    }


    public bool IsReadOnly => true;

    public void Clear()
    {
        // PartialList is read only.
        throw new NotSupportedException();
    }

    public void Add(T item)
    {
        // PartialList is read only.
        throw new NotSupportedException();
    }

    public bool Contains(T item)
    {
        return IndexOf(item) != -1;
    }

    public bool Remove(T item)
    {
        // PartialList is read only.
        throw new NotSupportedException();
    }

    public int Count { get; }

    public void CopyTo(T[] array, int arrayIndex)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(arrayIndex);

        for (var i = 0; i < Count; ++i)
            array[arrayIndex + i] = this[i];
    }


    IEnumerator<T> IEnumerable<T>.GetEnumerator()
    {
        for (var i = _initialIndex; i < _initialIndex + Count; ++i)
            yield return _list[i];
    }


    IEnumerator IEnumerable.GetEnumerator()
    {
        return ((IEnumerable<T>)this).GetEnumerator();
    }
}