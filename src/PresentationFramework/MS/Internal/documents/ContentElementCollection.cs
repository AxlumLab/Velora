// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Generic Collection of Table related objects.
//

using System.Collections;
using System.Windows;
using System.Windows.Documents;

namespace MS.Internal.Documents;

internal abstract class ContentElementCollection<TParent, TItem> : IList<TItem>, IList
    where TParent : TextElement, IAcceptInsertion
    where TItem : FrameworkContentElement, IIndexedChild<TParent>
{
    protected const int c_defaultCapacity = 8; //  default capacity of the collection


    internal ContentElementCollection(TParent owner)
    {
        Debug.Assert(owner != null);
        Owner = owner;
        Items = new TItem[DefaultCapacity];
    }

    public int Capacity
    {
        get => PrivateCapacity;
        set => PrivateCapacity = value;
    }

    public TParent Owner { get; }


    protected TItem[] Items { get; private set; }

    protected int Size { get; set; }

    protected int Version { get; set; }

    protected int DefaultCapacity => c_defaultCapacity;


    internal int PrivateCapacity
    {
        get => Items.Length;
        set
        {
            if (value != Items.Length)
            {
                if (value < Size) throw new ArgumentOutOfRangeException(SR.TableCollectionNotEnoughCapacity);

                if (value > 0)
                {
                    var newItems = new TItem[value];
                    if (Size > 0) Array.Copy(Items, 0, newItems, 0, Size);
                    Items = newItems;
                }
                else
                {
                    Items = new TItem[DefaultCapacity];
                }
            }
        }
    }


    public void CopyTo(Array array, int index)
    {
        ArgumentNullException.ThrowIfNull(array);
        if (array.Rank != 1) throw new ArgumentException(SR.TableCollectionRankMultiDimNotSupported);
        if (index < 0) throw new ArgumentOutOfRangeException(nameof(index), SR.TableCollectionOutOfRangeNeedNonNegNum);
        if (array.Length - index < Size) throw new ArgumentException(SR.TableCollectionInvalidOffLen);

        Array.Copy(Items, 0, array, index, Size);
    }


    int IList.Add(object value)
    {
        ArgumentNullException.ThrowIfNull(value);

        var item = value as TItem;

        // <CR NOTE>: This chunk is moved to the correcponding override in TableCollumnCollection, to keep same behavior
        //if (item == null)
        //{
        //    throw new ArgumentException(SR.Format(SR.TableCollectionElementTypeExpected, typeof(TItem).Name), "value");
        //}

        Add(item);

        return ((IList)this).IndexOf(item);
    }

    void IList.Clear()
    {
        Clear();
    }

    bool IList.Contains(object value)
    {
        if (value is not TItem item) return false;

        return Contains(item);
    }

    int IList.IndexOf(object value)
    {
        if (value is not TItem item) return -1;

        return IndexOf(item);
    }

    void IList.Insert(int index, object value)
    {
        ArgumentNullException.ThrowIfNull(value);


        if (value is not TItem newItem)
            throw new ArgumentException(SR.Format(SR.TableCollectionElementTypeExpected, typeof(TItem).Name),
                nameof(value));

        Insert(index, newItem);
    }

    bool IList.IsFixedSize => false;

    bool IList.IsReadOnly => IsReadOnly;

    void IList.Remove(object value)
    {
        if (value is not TItem item) return;

        Remove(item);
    }

    void IList.RemoveAt(int index)
    {
        RemoveAt(index);
    }

    object IList.this[int index]
    {
        get => this[index];

        set
        {
            ArgumentNullException.ThrowIfNull(value);


            if (value is not TItem item)
                throw new ArgumentException(SR.Format(SR.TableCollectionElementTypeExpected, typeof(TItem).Name),
                    nameof(value));

            this[index] = item;
        }
    }

    public bool IsSynchronized => false;

    public object SyncRoot =>
        // Need to figure out what is the correct behavior.
        //       current code won't do what's expected.
        this;

    public void CopyTo(TItem[] array, int index)
    {
        ArgumentNullException.ThrowIfNull(array);
        if (index < 0) throw new ArgumentOutOfRangeException(nameof(index), SR.TableCollectionOutOfRangeNeedNonNegNum);
        if (array.Length - index < Size) throw new ArgumentException(SR.TableCollectionInvalidOffLen);

        Array.Copy(Items, 0, array, index, Size);
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    IEnumerator<TItem> IEnumerable<TItem>.GetEnumerator()
    {
        return new ContentElementCollectionEnumeratorSimple(this);
    }

    public abstract void Add(TItem item);

    public abstract void Clear();

    public bool Contains(TItem item)
    {
        if (BelongsToOwner(item))
        {
            Debug.Assert(Items[item.Index] == item);
            return true;
        }

        return false;
    }

    public int IndexOf(TItem item)
    {
        if (BelongsToOwner(item)) return item.Index;

        return -1;
    }

    public abstract void Insert(int index, TItem item);

    public abstract bool Remove(TItem item);

    public abstract void RemoveAt(int index);


    public abstract TItem this[int index] { get; set; }

    public int Count => Size;

    public bool IsReadOnly => false; //  bool IList.IsReadOnly {get;}; bool ICollection<T>.IsReadOnly {get;}

    internal IEnumerator GetEnumerator()
    {
        return new ContentElementCollectionEnumeratorSimple(this);
    }


    public abstract void RemoveRange(int index, int count);


    public void TrimToSize()
    {
        PrivateCapacity = Size;
    }


    internal void EnsureCapacity(int min)
    {
        if (PrivateCapacity < min) PrivateCapacity = Math.Max(min, PrivateCapacity * 2);
    }

    internal abstract void PrivateConnectChild(int index, TItem item);


    internal abstract void PrivateDisconnectChild(TItem item);


    internal void PrivateRemove(TItem item)
    {
        Debug.Assert(BelongsToOwner(item) && Items[item.Index] == item);

        var index = item.Index;

        PrivateDisconnectChild(item);

        --Size;

        for (var i = index; i < Size; ++i)
        {
            Debug.Assert(BelongsToOwner(Items[i + 1]));

            Items[i] = Items[i + 1];
            Items[i].Index = i;
        }

        Items[Size] = null;
    }

    // helper method: return true if the item belongs to the collection's owner
    internal bool BelongsToOwner(TItem item)
    {
        if (item == null)
            return false;

        var node = item.Parent;
        if (node is DummyProxy) node = LogicalTreeHelper.GetParent(node);

        return node == Owner;
    }


    protected class ContentElementCollectionEnumeratorSimple : IEnumerator<TItem>, IEnumerator
    {
        private readonly ContentElementCollection<TParent, TItem> _collection;
        protected int Version;
        private object _currentElement;
        private int _index;

        internal ContentElementCollectionEnumeratorSimple(ContentElementCollection<TParent, TItem> collection)
        {
            Debug.Assert(collection != null);

            _collection = collection;
            _index = -1;
            Version = _collection.Version;
            _currentElement = collection;
        }

        public bool MoveNext()
        {
            if (Version != _collection.Version) throw new InvalidOperationException(SR.EnumeratorVersionChanged);

            if (_index < _collection.Size - 1)
            {
                _index++;
                _currentElement = _collection[_index];
                return true;
            }

            _currentElement = _collection;
            _index = _collection.Size;
            return false;
        }

        public TItem Current
        {
            get
            {
                if (_currentElement == _collection)
                {
                    if (_index == -1) throw new InvalidOperationException(SR.EnumeratorNotStarted);

                    throw new InvalidOperationException(SR.EnumeratorReachedEnd);
                }

                return (TItem)_currentElement;
            }
        }

        object IEnumerator.Current => Current;


        public void Reset()
        {
            if (Version != _collection.Version) throw new InvalidOperationException(SR.EnumeratorVersionChanged);
            _currentElement = _collection;
            _index = -1;
        }

        public void Dispose()
        {
            GC.SuppressFinalize(this);
        }
    }

    protected class DummyProxy : DependencyObject
    {
    }
}