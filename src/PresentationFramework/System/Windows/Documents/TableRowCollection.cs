// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Collection of TableRow objects.
//

using System.Collections;
using MS.Internal.Documents;

namespace System.Windows.Documents;

public sealed class TableRowCollection : IList<TableRow>, IList
{
    private readonly TableTextElementCollectionInternal<TableRowGroup, TableRow> _rowCollectionInternal;


    internal TableRowCollection(TableRowGroup owner)
    {
        _rowCollectionInternal = new TableTextElementCollectionInternal<TableRowGroup, TableRow>(owner);
    }

    public int Capacity
    {
        get => _rowCollectionInternal.Capacity;
        set => _rowCollectionInternal.Capacity = value;
    }


    private int PrivateCapacity
    {
        get => _rowCollectionInternal.PrivateCapacity;
        set => _rowCollectionInternal.PrivateCapacity = value;
    }


    public void CopyTo(Array array, int index)
    {
        _rowCollectionInternal.CopyTo(array, index);
    }


    int IList.Add(object value)
    {
        return ((IList)_rowCollectionInternal).Add(value);
    }

    void IList.Clear()
    {
        Clear();
    }

    bool IList.Contains(object value)
    {
        return ((IList)_rowCollectionInternal).Contains(value);
    }

    int IList.IndexOf(object value)
    {
        return ((IList)_rowCollectionInternal).IndexOf(value);
    }

    void IList.Insert(int index, object value)
    {
        ((IList)_rowCollectionInternal).Insert(index, value);
    }

    bool IList.IsFixedSize => ((IList)_rowCollectionInternal).IsFixedSize;

    bool IList.IsReadOnly => ((IList)_rowCollectionInternal).IsReadOnly;

    void IList.Remove(object value)
    {
        ((IList)_rowCollectionInternal).Remove(value);
    }

    void IList.RemoveAt(int index)
    {
        ((IList)_rowCollectionInternal).RemoveAt(index);
    }

    object IList.this[int index]
    {
        get => ((IList)_rowCollectionInternal)[index];

        set => ((IList)_rowCollectionInternal)[index] = value;
    }

    public bool IsSynchronized => ((IList)_rowCollectionInternal).IsSynchronized;

    public object SyncRoot => ((IList)_rowCollectionInternal).SyncRoot;

    public void CopyTo(TableRow[] array, int index)
    {
        _rowCollectionInternal.CopyTo(array, index);
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return _rowCollectionInternal.GetEnumerator();
    }

    IEnumerator<TableRow> IEnumerable<TableRow>.GetEnumerator()
    {
        return ((IEnumerable<TableRow>)_rowCollectionInternal).GetEnumerator();
    }

    public void Add(TableRow item)
    {
        _rowCollectionInternal.Add(item);
    }

    public void Clear()
    {
        _rowCollectionInternal.Clear();
    }

    public bool Contains(TableRow item)
    {
        return _rowCollectionInternal.Contains(item);
    }

    public int IndexOf(TableRow item)
    {
        return _rowCollectionInternal.IndexOf(item);
    }

    public void Insert(int index, TableRow item)
    {
        _rowCollectionInternal.Insert(index, item);
    }

    public bool Remove(TableRow item)
    {
        return _rowCollectionInternal.Remove(item);
    }

    public void RemoveAt(int index)
    {
        _rowCollectionInternal.RemoveAt(index);
    }


    public int Count => _rowCollectionInternal.Count;

    public bool IsReadOnly => ((IList)_rowCollectionInternal).IsReadOnly;

    public TableRow this[int index]
    {
        get => _rowCollectionInternal[index];
        set => _rowCollectionInternal[index] = value;
    }


    public void RemoveRange(int index, int count)
    {
        _rowCollectionInternal.RemoveRange(index, count);
    }

    public void TrimToSize()
    {
        _rowCollectionInternal.TrimToSize();
    }


    internal void InternalAdd(TableRow item)
    {
        _rowCollectionInternal.InternalAdd(item);
    }

    internal void InternalRemove(TableRow item)
    {
        _rowCollectionInternal.InternalRemove(item);
    }


    private void EnsureCapacity(int min)
    {
        _rowCollectionInternal.EnsureCapacity(min);
    }

    private void PrivateConnectChild(int index, TableRow item)
    {
        _rowCollectionInternal.PrivateConnectChild(index, item);
    }


    private void PrivateDisconnectChild(TableRow item)
    {
        _rowCollectionInternal.PrivateDisconnectChild(item);
    }

    // helper method: return true if the item belongs to the collection's owner
    private bool BelongsToOwner(TableRow item)
    {
        return _rowCollectionInternal.BelongsToOwner(item);
    }

    // Helper method - Searches the children collection for the index an item currently exists at -
    // NOTE - ITEM MUST BE IN TEXT TREE WHEN THIS IS CALLED.        
    private int FindInsertionIndex(TableRow item)
    {
        return _rowCollectionInternal.FindInsertionIndex(item);
    }
}