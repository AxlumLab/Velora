// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Collection of TableColumn objects.
//

using System.Collections;
using MS.Internal.Documents;

namespace System.Windows.Documents;

public sealed class TableColumnCollection : IList<TableColumn>, IList
{
    private readonly TableColumnCollectionInternal _columnCollection;


    internal TableColumnCollection(Table owner)
    {
        _columnCollection = new TableColumnCollectionInternal(owner);
    }

    public int Capacity
    {
        get => _columnCollection.PrivateCapacity;
        set => _columnCollection.PrivateCapacity = value;
    }


    public void CopyTo(Array array, int index)
    {
        _columnCollection.CopyTo(array, index);
    }


    int IList.Add(object value)
    {
        if (value is not TableColumn item)
            throw new ArgumentException(SR.Format(SR.TableCollectionElementTypeExpected, nameof(TableColumn)),
                nameof(value));

        return ((IList)_columnCollection).Add(value);
    }

    void IList.Clear()
    {
        Clear();
    }

    bool IList.Contains(object value)
    {
        return ((IList)_columnCollection).Contains(value);
    }

    int IList.IndexOf(object value)
    {
        return ((IList)_columnCollection).IndexOf(value);
    }

    void IList.Insert(int index, object value)
    {
        ((IList)_columnCollection).Insert(index, value);
    }

    bool IList.IsFixedSize => ((IList)_columnCollection).IsFixedSize;

    bool IList.IsReadOnly => ((IList)_columnCollection).IsReadOnly;

    void IList.Remove(object value)
    {
        ((IList)_columnCollection).Remove(value);
    }

    void IList.RemoveAt(int index)
    {
        ((IList)_columnCollection).RemoveAt(index);
    }

    object IList.this[int index]
    {
        get => ((IList)_columnCollection)[index];

        set => ((IList)_columnCollection)[index] = value;
    }

    public bool IsSynchronized => _columnCollection.IsSynchronized;

    public object SyncRoot => _columnCollection.SyncRoot;

    public void CopyTo(TableColumn[] array, int index)
    {
        _columnCollection.CopyTo(array, index);
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return _columnCollection.GetEnumerator();
    }

    IEnumerator<TableColumn> IEnumerable<TableColumn>.GetEnumerator()
    {
        return ((IEnumerable<TableColumn>)_columnCollection).GetEnumerator();
    }

    public void Add(TableColumn item)
    {
        _columnCollection.Add(item);
    }

    public void Clear()
    {
        _columnCollection.Clear();
    }

    public bool Contains(TableColumn item)
    {
        return _columnCollection.Contains(item);
    }

    public int IndexOf(TableColumn item)
    {
        return _columnCollection.IndexOf(item);
    }

    public void Insert(int index, TableColumn item)
    {
        _columnCollection.Insert(index, item);
    }

    public bool Remove(TableColumn item)
    {
        return _columnCollection.Remove(item);
    }

    public void RemoveAt(int index)
    {
        _columnCollection.RemoveAt(index);
    }


    public int Count => _columnCollection.Count;

    public bool IsReadOnly =>
        _columnCollection.IsReadOnly; //  bool IList.IsReadOnly {get;}; bool ICollection<T>.IsReadOnly {get;}

    public TableColumn this[int index]
    {
        get => _columnCollection[index];
        set => _columnCollection[index] = value;
    }


    public void RemoveRange(int index, int count)
    {
        _columnCollection.RemoveRange(index, count);
    }

    public void TrimToSize()
    {
        _columnCollection.TrimToSize();
    }
}