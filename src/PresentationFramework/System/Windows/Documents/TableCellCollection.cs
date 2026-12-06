// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Collection of TableCell objects.
//

using System.Collections;
using MS.Internal.Documents;

namespace System.Windows.Documents;

public sealed class TableCellCollection : IList<TableCell>, IList
{
    private readonly TableTextElementCollectionInternal<TableRow, TableCell> _cellCollectionInternal;


    internal TableCellCollection(TableRow owner)
    {
        _cellCollectionInternal = new TableTextElementCollectionInternal<TableRow, TableCell>(owner);
    }

    public int Capacity
    {
        get => _cellCollectionInternal.Capacity;
        set => _cellCollectionInternal.Capacity = value;
    }


    private int PrivateCapacity
    {
        get => _cellCollectionInternal.PrivateCapacity;
        set => _cellCollectionInternal.PrivateCapacity = value;
    }


    public void CopyTo(Array array, int index)
    {
        _cellCollectionInternal.CopyTo(array, index);
    }


    int IList.Add(object value)
    {
        return ((IList)_cellCollectionInternal).Add(value);
    }

    void IList.Clear()
    {
        Clear();
    }

    bool IList.Contains(object value)
    {
        return ((IList)_cellCollectionInternal).Contains(value);
    }

    int IList.IndexOf(object value)
    {
        return ((IList)_cellCollectionInternal).IndexOf(value);
    }

    void IList.Insert(int index, object value)
    {
        ((IList)_cellCollectionInternal).Insert(index, value);
    }

    bool IList.IsFixedSize => ((IList)_cellCollectionInternal).IsFixedSize;

    bool IList.IsReadOnly => ((IList)_cellCollectionInternal).IsReadOnly;

    void IList.Remove(object value)
    {
        ((IList)_cellCollectionInternal).Remove(value);
    }

    void IList.RemoveAt(int index)
    {
        ((IList)_cellCollectionInternal).RemoveAt(index);
    }

    object IList.this[int index]
    {
        get => ((IList)_cellCollectionInternal)[index];

        set => ((IList)_cellCollectionInternal)[index] = value;
    }

    public bool IsSynchronized => ((IList)_cellCollectionInternal).IsSynchronized;

    public object SyncRoot => ((IList)_cellCollectionInternal).SyncRoot;

    public void CopyTo(TableCell[] array, int index)
    {
        _cellCollectionInternal.CopyTo(array, index);
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return _cellCollectionInternal.GetEnumerator();
    }

    IEnumerator<TableCell> IEnumerable<TableCell>.GetEnumerator()
    {
        return ((IEnumerable<TableCell>)_cellCollectionInternal).GetEnumerator();
    }

    public void Add(TableCell item)
    {
        _cellCollectionInternal.Add(item);
    }

    public void Clear()
    {
        _cellCollectionInternal.Clear();
    }

    public bool Contains(TableCell item)
    {
        return _cellCollectionInternal.Contains(item);
    }

    public int IndexOf(TableCell item)
    {
        return _cellCollectionInternal.IndexOf(item);
    }

    public void Insert(int index, TableCell item)
    {
        _cellCollectionInternal.Insert(index, item);
    }

    public bool Remove(TableCell item)
    {
        return _cellCollectionInternal.Remove(item);
    }

    public void RemoveAt(int index)
    {
        _cellCollectionInternal.RemoveAt(index);
    }


    public int Count => _cellCollectionInternal.Count;

    public bool IsReadOnly => ((IList)_cellCollectionInternal).IsReadOnly;

    public TableCell this[int index]
    {
        get => _cellCollectionInternal[index];
        set => _cellCollectionInternal[index] = value;
    }


    public void RemoveRange(int index, int count)
    {
        _cellCollectionInternal.RemoveRange(index, count);
    }

    public void TrimToSize()
    {
        _cellCollectionInternal.TrimToSize();
    }


    internal void InternalAdd(TableCell item)
    {
        _cellCollectionInternal.InternalAdd(item);
    }

    internal void InternalRemove(TableCell item)
    {
        _cellCollectionInternal.InternalRemove(item);
    }


    private void EnsureCapacity(int min)
    {
        _cellCollectionInternal.EnsureCapacity(min);
    }

    private void PrivateConnectChild(int index, TableCell item)
    {
        _cellCollectionInternal.PrivateConnectChild(index, item);
    }


    private void PrivateDisconnectChild(TableCell item)
    {
        _cellCollectionInternal.PrivateDisconnectChild(item);
    }

    // helper method: return true if the item belongs to the collection's owner
    private bool BelongsToOwner(TableCell item)
    {
        return _cellCollectionInternal.BelongsToOwner(item);
    }

    // Helper method - Searches the children collection for the index an item currently exists at -
    // NOTE - ITEM MUST BE IN TEXT TREE WHEN THIS IS CALLED.        
    private int FindInsertionIndex(TableCell item)
    {
        return _cellCollectionInternal.FindInsertionIndex(item);
    }
}