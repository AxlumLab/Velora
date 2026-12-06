// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Windows;
using System.Windows.Documents;

namespace MS.Internal.Documents;

internal class TableTextElementCollectionInternal<TParent, TElementType>
    : ContentElementCollection<TParent, TElementType>
    where TParent : TextElement, IAcceptInsertion
    where TElementType : TextElement, IIndexedChild<TParent>
{
    internal TableTextElementCollectionInternal(TParent owner)
        : base(owner)
    {
    }

    public override TElementType this[int index]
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

            if (value.Parent != null) throw new ArgumentException(SR.TableCollectionInOtherCollection);

            RemoveAt(index);
            Insert(index, value);
        }
    }

    public override void Add(TElementType item)
    {
        Version++;

        ArgumentNullException.ThrowIfNull(item);

        if (item.Parent != null) throw new ArgumentException(SR.TableCollectionInOtherCollection);

        Owner.InsertionIndex = Size;
        item.RepositionWithContent(Owner.ContentEnd);
        Owner.InsertionIndex = -1;
    }

    public override void Clear()
    {
        Version++;

        for (var i = Size - 1; i >= 0; --i)
        {
            Debug.Assert(BelongsToOwner(Items[i]));

            Remove(Items[i]);
        }

        Size = 0;
    }

    public override void Insert(int index, TElementType item)
    {
        Version++;

        if (index < 0 || index > Size) throw new ArgumentOutOfRangeException(SR.TableCollectionOutOfRange);
        ArgumentNullException.ThrowIfNull(item);

        if (item.Parent != null) throw new ArgumentException(SR.TableCollectionInOtherCollection);

        Owner.InsertionIndex = index;
        if (index == Size)
        {
            item.RepositionWithContent(Owner.ContentEnd);
        }
        else
        {
            var itemInsert = Items[index];
            TextPointer insertPosition = new(itemInsert.ContentStart, -1);
            item.RepositionWithContent(insertPosition);
        }

        Owner.InsertionIndex = -1;
    }

    public override bool Remove(TElementType item)
    {
        Version++;

        ArgumentNullException.ThrowIfNull(item);
        if (!BelongsToOwner(item)) return false;

        TextPointer startPosition = new(item.TextContainer, item.TextElementNode, ElementEdge.BeforeStart,
            LogicalDirection.Backward);
        TextPointer endPosition = new(item.TextContainer, item.TextElementNode, ElementEdge.AfterEnd,
            LogicalDirection.Backward);

        Owner.TextContainer.BeginChange();
        try
        {
            Owner.TextContainer.DeleteContentInternal(startPosition, endPosition);
        }
        finally
        {
            Owner.TextContainer.EndChange();
        }

        return true;
    }

    public override void RemoveAt(int index)
    {
        Version++;

        if (index < 0 || index >= Size) throw new ArgumentOutOfRangeException(SR.TableCollectionOutOfRange);

        Remove(Items[index]);
    }


    public override void RemoveRange(int index, int count)
    {
        Version++;

        if (index < 0 || index >= Size) throw new ArgumentOutOfRangeException(SR.TableCollectionOutOfRange);
        if (count < 0) throw new ArgumentOutOfRangeException(SR.TableCollectionCountNeedNonNegNum);
        if (Size - index < count) throw new ArgumentException(SR.TableCollectionRangeOutOfRange);

        if (count > 0)
            for (var i = index + count - 1; i >= index; --i)
            {
                Debug.Assert(BelongsToOwner(Items[i]));
                Remove(Items[i]);
            }
    }

    internal override void PrivateConnectChild(int index, TElementType item)
    {
        Debug.Assert(item != null && item.Index == -1);
        Debug.Assert(Items[index] == null);

        // If the TElementType is already parented correctly through a proxy, there's no need
        // to change parentage.  Otherwise, it should be parented to Owner.
        if (item.Parent is DummyProxy)
            if (LogicalTreeHelper.GetParent(item.Parent) != Owner)
                throw new ArgumentException(SR.TableCollectionWrongProxyParent);

        // add the item into collection's array
        Items[index] = item;
        item.Index = index;

        // notify the TElementType about the change
        item.OnEnterParentTree();
    }


    internal override void PrivateDisconnectChild(TElementType item)
    {
        Debug.Assert(BelongsToOwner(item) && Items[item.Index] == item);

        var index = item.Index;

        item.OnExitParentTree();

        // remove the item from collection's array
        Items[item.Index] = null;
        item.Index = -1;

        --Size;

        for (var i = index; i < Size; ++i)
        {
            Debug.Assert(BelongsToOwner(Items[i + 1]));

            Items[i] = Items[i + 1];
            Items[i].Index = i;
        }

        Items[Size] = null;

        item.OnAfterExitParentTree(Owner);
    }


    // Helper method - Searches the children collection for the index an item currently exists at -
    // NOTE - ITEM MUST BE IN TEXT TREE WHEN THIS IS CALLED.        
    internal int FindInsertionIndex(TElementType item)
    {
        var index = 0;
        object objectSearchFor = item;

        if (item.Parent is DummyProxy) objectSearchFor = item.Parent;

        IEnumerator enumChildren = Owner.IsEmpty
            ? new RangeContentEnumerator(null, null)
            : new RangeContentEnumerator(Owner.ContentStart, Owner.ContentEnd);

        while (enumChildren.MoveNext())
        {
            if (objectSearchFor == enumChildren.Current) return index;

            if (enumChildren.Current is TElementType or DummyProxy)
                index++;
            else
                // We handle junk in the tree, but it really shouldn't be there.                                       
                Debug.Fail("Garbage in logical tree.");
        }

        Invariant.Assert(false);
        return -1;
    }


    internal void InternalAdd(TElementType item)
    {
        if (Size == Items.Length) EnsureCapacity(Size + 1);

        int index;

        index = Owner.InsertionIndex;

        if (index == -1) index = FindInsertionIndex(item);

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

    internal void InternalRemove(TElementType item)
    {
        Debug.Assert(BelongsToOwner(item) && Items[item.Index] == item);

        PrivateDisconnectChild(item);
    }
}