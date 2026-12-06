// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows;
using System.Windows.Documents;

namespace MS.Internal.Documents;

internal class TableColumnCollectionInternal : ContentElementCollection<Table, TableColumn>
{
    internal TableColumnCollectionInternal(Table owner)
        : base(owner)
    {
    }

    public override TableColumn this[int index]
    {
        get
        {
            if (index < 0 || index >= Size) throw new ArgumentOutOfRangeException(SR.TableCollectionOutOfRange);
            return Items[index];
        }
        set
        {
            if (index < 0 || index >= Size) throw new ArgumentOutOfRangeException(SR.TableCollectionOutOfRange);

            ArgumentNullException.ThrowIfNull(value);

            PrivateDisconnectChild(Items[index]);
            PrivateConnectChild(index, value);
        }
    }

    public override void Add(TableColumn item)
    {
        Version++;

        ArgumentNullException.ThrowIfNull(item);
        if (Size == Items.Length) EnsureCapacity(Size + 1);

        var index = Size++;
        Debug.Assert(Items[index] == null);

        PrivateConnectChild(index, item);
    }

    public override void Clear()
    {
        Version++;

        for (var i = 0; i < Size; ++i)
        {
            Debug.Assert(BelongsToOwner(Items[i]));

            PrivateDisconnectChild(Items[i]);
            Items[i] = null;
        }

        Size = 0;
    }

    public override void Insert(int index, TableColumn item)
    {
        Version++;

        if (index < 0 || index > Size) throw new ArgumentOutOfRangeException(SR.TableCollectionOutOfRange);
        ArgumentNullException.ThrowIfNull(item);
        if (Size == Items.Length) EnsureCapacity(Size + 1);

        for (var i = Size - 1; i >= index; --i)
        {
            Debug.Assert(BelongsToOwner(Items[i]));

            Items[i + 1] = Items[i];
            Items[i].Index = i + 1;
        }

        Items[index] = null;

        Size++;
        PrivateConnectChild(index, item);
    }

    internal override void PrivateConnectChild(int index, TableColumn item)
    {
        Debug.Assert(item != null && item.Index == -1);
        Debug.Assert(Items[index] == null);

        // If the TItem is already parented correctly through a proxy, there's no need
        // to change parentage.  Otherwise, it should be parented to Owner.
        if (item.Parent is DummyProxy)
        {
            if (LogicalTreeHelper.GetParent(item.Parent) != Owner)
                throw new ArgumentException(SR.TableCollectionWrongProxyParent);
        }
        else
        {
            if (item.Parent != null) throw new ArgumentException(SR.TableCollectionInOtherCollection);

            Owner.AddLogicalChild(item);
        }

        // add the item into collection's array
        Items[index] = item;
        item.Index = index;

        // notify the TItem about the change
        item.OnEnterParentTree();
    }

    internal override void PrivateDisconnectChild(TableColumn item)
    {
        Debug.Assert(item != null);

        // notify the TItem about the change
        item.OnExitParentTree();

        // remove the item from collection's array
        Items[item.Index] = null;
        item.Index = -1;

        // remove from model tree
        // If the item is parented through a proxy then the parent link of the item is 
        // not to Owner and we should not change the parentage.
        if (item.Parent is not DummyProxy proxy) Owner.RemoveLogicalChild(item);
    }

    public override bool Remove(TableColumn item)
    {
        Version++;

        ArgumentNullException.ThrowIfNull(item);
        if (!BelongsToOwner(item)) return false;

        PrivateRemove(item);

        return true;
    }

    public override void RemoveAt(int index)
    {
        Version++;

        if (index < 0 || index >= Size) throw new ArgumentOutOfRangeException(SR.TableCollectionOutOfRange);

        PrivateRemove(Items[index]);
    }


    public override void RemoveRange(int index, int count)
    {
        Version++;

        if (index < 0 || index >= Size) throw new ArgumentOutOfRangeException(SR.TableCollectionOutOfRange);
        if (count < 0) throw new ArgumentOutOfRangeException(SR.TableCollectionCountNeedNonNegNum);
        if (Size - index < count) throw new ArgumentException(SR.TableCollectionRangeOutOfRange);

        if (count > 0)
        {
            for (var i = index + count - 1; i >= index; --i)
            {
                Debug.Assert(BelongsToOwner(Items[i]));

                PrivateDisconnectChild(Items[i]);
            }

            Size -= count;
            for (var i = index; i < Size; ++i)
            {
                Debug.Assert(BelongsToOwner(Items[i + count]));

                Items[i] = Items[i + count];
                Items[i].Index = i;
                Items[i + count] = null;
            }
        }
    }
}