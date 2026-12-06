// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;

namespace MS.Internal;

internal struct PartialArray<T> : IList<T>
{
    private readonly T[] _array;
    private readonly int _initialIndex;

    public PartialArray(T[] array, int initialIndex, int count)
    {
        // make sure early that the caller didn't miscalculate index and count
        Debug.Assert(initialIndex >= 0 && initialIndex + count <= array.Length);

        _array = array;
        _initialIndex = initialIndex;
        Count = count;
    }

    public PartialArray(T[] array) : this(array, 0, array.Length)
    {
    }


    public bool IsReadOnly => false;

    public bool Contains(T item)
    {
        return IndexOf(item) >= 0;
    }

    public bool IsFixedSize => true;

    public bool Remove(T item)
    {
        throw new NotSupportedException(SR.CollectionIsFixedSize);
    }

    public void RemoveAt(int index)
    {
        throw new NotSupportedException(SR.CollectionIsFixedSize);
    }

    public void Clear()
    {
        throw new NotSupportedException();
    }

    public void Add(T item)
    {
        throw new NotSupportedException(SR.CollectionIsFixedSize);
    }

    public void Insert(int index, T item)
    {
        throw new NotSupportedException(SR.CollectionIsFixedSize);
    }

    public T this[int index]
    {
        get => _array[index + _initialIndex];
        set => _array[index + _initialIndex] = value;
    }

    public int IndexOf(T item)
    {
        var index = Array.IndexOf(_array, item, _initialIndex, Count);
        if (index >= 0) return index - _initialIndex;

        return -1;
    }


    public int Count { get; }

    public void CopyTo(T[] array, int arrayIndex)
    {
        // parameter validations
        ArgumentNullException.ThrowIfNull(array);

        if (array.Rank != 1)
            throw new ArgumentException(
                SR.Collection_CopyTo_ArrayCannotBeMultidimensional,
                nameof(array));

        ArgumentOutOfRangeException.ThrowIfNegative(arrayIndex);

        if (arrayIndex >= array.Length)
            throw new ArgumentException(
                SR.Format(
                    SR.Collection_CopyTo_IndexGreaterThanOrEqualToArrayLength,
                    "arrayIndex",
                    "array"),
                nameof(arrayIndex));

        if (array.Length - Count - arrayIndex < 0)
            throw new ArgumentException(
                SR.Format(
                    SR.Collection_CopyTo_NumberOfElementsExceedsArrayLength,
                    "arrayIndex",
                    "array"));


        // do the copying here
        for (var i = 0; i < Count; i++) array[arrayIndex + i] = this[i];
    }


    IEnumerator<T> IEnumerable<T>.GetEnumerator()
    {
        for (var i = 0; i < Count; i++) yield return this[i];
    }


    IEnumerator IEnumerable.GetEnumerator()
    {
        return ((IEnumerable<T>)this).GetEnumerator();
    }
}