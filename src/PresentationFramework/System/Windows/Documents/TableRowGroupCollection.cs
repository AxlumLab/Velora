// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Collection of TableRowGroup objects.
//

using System.Collections;
using MS.Internal.Documents;

namespace System.Windows.Documents;

public sealed class TableRowGroupCollection : IList<TableRowGroup>, IList
{
    private readonly TableTextElementCollectionInternal<Table, TableRowGroup> _rowGroupCollectionInternal;


    internal TableRowGroupCollection(Table owner)
    {
        _rowGroupCollectionInternal = new TableTextElementCollectionInternal<Table, TableRowGroup>(owner);
    }

    public int Capacity
    {
        get => _rowGroupCollectionInternal.Capacity;
        set => _rowGroupCollectionInternal.Capacity = value;
    }


    private int PrivateCapacity
    {
        get => _rowGroupCollectionInternal.PrivateCapacity;
        set => _rowGroupCollectionInternal.PrivateCapacity = value;
    }


    public void CopyTo(Array array, int index)
    {
        _rowGroupCollectionInternal.CopyTo(array, index);
    }


    int IList.Add(object value)
    {
        return ((IList)_rowGroupCollectionInternal).Add(value);
    }

    void IList.Clear()
    {
        Clear();
    }

    bool IList.Contains(object value)
    {
        return ((IList)_rowGroupCollectionInternal).Contains(value);
    }

    int IList.IndexOf(object value)
    {
        return ((IList)_rowGroupCollectionInternal).IndexOf(value);
    }

    void IList.Insert(int index, object value)
    {
        ((IList)_rowGroupCollectionInternal).Insert(index, value);
    }

    bool IList.IsFixedSize => ((IList)_rowGroupCollectionInternal).IsFixedSize;

    bool IList.IsReadOnly => ((IList)_rowGroupCollectionInternal).IsReadOnly;

    void IList.Remove(object value)
    {
        ((IList)_rowGroupCollectionInternal).Remove(value);
    }

    void IList.RemoveAt(int index)
    {
        ((IList)_rowGroupCollectionInternal).RemoveAt(index);
    }

    object IList.this[int index]
    {
        get => ((IList)_rowGroupCollectionInternal)[index];

        set => ((IList)_rowGroupCollectionInternal)[index] = value;
    }

    public bool IsSynchronized => _rowGroupCollectionInternal.IsSynchronized;

    public object SyncRoot => _rowGroupCollectionInternal.SyncRoot;

    public void CopyTo(TableRowGroup[] array, int index)
    {
        _rowGroupCollectionInternal.CopyTo(array, index);
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return _rowGroupCollectionInternal.GetEnumerator();
    }

    IEnumerator<TableRowGroup> IEnumerable<TableRowGroup>.GetEnumerator()
    {
        return ((IEnumerable<TableRowGroup>)_rowGroupCollectionInternal).GetEnumerator();
    }

    public void Add(TableRowGroup item)
    {
        _rowGroupCollectionInternal.Add(item);
    }

    public void Clear()
    {
        _rowGroupCollectionInternal.Clear();
    }

    public bool Contains(TableRowGroup item)
    {
        return _rowGroupCollectionInternal.Contains(item);
    }

    public int IndexOf(TableRowGroup item)
    {
        return _rowGroupCollectionInternal.IndexOf(item);
    }

    public void Insert(int index, TableRowGroup item)
    {
        _rowGroupCollectionInternal.Insert(index, item);
    }

    public bool Remove(TableRowGroup item)
    {
        return _rowGroupCollectionInternal.Remove(item);
    }

    public void RemoveAt(int index)
    {
        _rowGroupCollectionInternal.RemoveAt(index);
    }


    public int Count => _rowGroupCollectionInternal.Count;

    public bool IsReadOnly => _rowGroupCollectionInternal.IsReadOnly;

    public TableRowGroup this[int index]
    {
        get => _rowGroupCollectionInternal[index];
        set => _rowGroupCollectionInternal[index] = value;
    }


    public void RemoveRange(int index, int count)
    {
        _rowGroupCollectionInternal.RemoveRange(index, count);
    }

    public void TrimToSize()
    {
        _rowGroupCollectionInternal.TrimToSize();
    }


    internal void InternalAdd(TableRowGroup item)
    {
        _rowGroupCollectionInternal.InternalAdd(item);
    }

    internal void InternalRemove(TableRowGroup item)
    {
        _rowGroupCollectionInternal.InternalRemove(item);
    }


    private void EnsureCapacity(int min)
    {
        _rowGroupCollectionInternal.EnsureCapacity(min);
    }

    private void PrivateConnectChild(int index, TableRowGroup item)
    {
        _rowGroupCollectionInternal.PrivateConnectChild(index, item);
    }


    private void PrivateDisconnectChild(TableRowGroup item)
    {
        _rowGroupCollectionInternal.PrivateDisconnectChild(item);
    }

    // helper method: return true if the item belongs to the collection's owner
    private bool BelongsToOwner(TableRowGroup item)
    {
        return _rowGroupCollectionInternal.BelongsToOwner(item);
    }

    // Helper method - Searches the children collection for the index an item currently exists at -
    // NOTE - ITEM MUST BE IN TEXT TREE WHEN THIS IS CALLED.        
    private int FindInsertionIndex(TableRowGroup item)
    {
        return _rowGroupCollectionInternal.FindInsertionIndex(item);
    }
}