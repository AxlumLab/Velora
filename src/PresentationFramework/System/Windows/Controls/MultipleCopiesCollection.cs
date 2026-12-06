// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;

namespace System.Windows.Controls;

internal class MultipleCopiesCollection :
    IList,
    ICollection,
    IEnumerable,
    INotifyCollectionChanged,
    INotifyPropertyChanged
{
    private const string CountName = "Count";
    private const string IndexerName = "Item[]";
    private int _count;


    private object _item; // consider WeakReference

    internal MultipleCopiesCollection(object item, int count)
    {
        Debug.Assert(item != null, "item should not be null.");
        Debug.Assert(count >= 0, "count should not be negative.");

        CopiedItem = item;
        _count = count;
    }

    internal object CopiedItem
    {
        get => _item;

        set
        {
            if (value == CollectionView.NewItemPlaceholder)
                // If we populate the collection with the CollectionView's
                // NewItemPlaceholder, it will confuse the CollectionView.
                value = DataGrid.NewItemPlaceholder;

            if (_item != value)
            {
                var oldValue = _item;
                _item = value;

                OnPropertyChanged(IndexerName);

                // Report replacing each item with the new item
                for (var i = 0; i < _count; i++) OnReplace(oldValue, _item, i);
            }
        }
    }

    private int RepeatCount
    {
        get => _count;

        set
        {
            if (_count != value)
            {
                _count = value;
                OnPropertyChanged(CountName);
                OnPropertyChanged(IndexerName);
            }
        }
    }


    public int Add(object value)
    {
        throw new NotSupportedException(SR.DataGrid_ReadonlyCellsItemsSource);
    }

    public void Clear()
    {
        throw new NotSupportedException(SR.DataGrid_ReadonlyCellsItemsSource);
    }

    public bool Contains(object value)
    {
        ArgumentNullException.ThrowIfNull(value);

        return _item == value;
    }

    public int IndexOf(object value)
    {
        ArgumentNullException.ThrowIfNull(value);

        return _item == value ? 0 : -1;
    }

    public void Insert(int index, object value)
    {
        throw new NotSupportedException(SR.DataGrid_ReadonlyCellsItemsSource);
    }

    public bool IsFixedSize => false;

    public bool IsReadOnly => true;

    public void Remove(object value)
    {
        throw new NotSupportedException(SR.DataGrid_ReadonlyCellsItemsSource);
    }

    void IList.RemoveAt(int index)
    {
        throw new NotSupportedException(SR.DataGrid_ReadonlyCellsItemsSource);
    }

    public object this[int index]
    {
        get
        {
            ArgumentOutOfRangeException.ThrowIfNegative(index);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, RepeatCount);

            Debug.Assert(_item != null, "_item should be non-null.");
            return _item;
        }

        set => throw new InvalidOperationException();
    }


    public void CopyTo(Array array, int index)
    {
        throw new NotSupportedException();
    }

    public int Count => RepeatCount;

    public bool IsSynchronized => false;

    public object SyncRoot => this;


    public IEnumerator GetEnumerator()
    {
        return new MultipleCopiesCollectionEnumerator(this);
    }


    public event NotifyCollectionChangedEventHandler CollectionChanged;


    public event PropertyChangedEventHandler PropertyChanged;


    internal void MirrorCollectionChange(NotifyCollectionChangedEventArgs e)
    {
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add:
                Debug.Assert(
                    e.NewItems.Count == 1,
                    "We're mirroring the Columns collection which is an ObservableCollection and only supports adding one item at a time");
                Insert(e.NewStartingIndex);
                break;

            case NotifyCollectionChangedAction.Move:
                Debug.Assert(
                    e.NewItems.Count == 1,
                    "We're mirroring the Columns collection which is an ObservableCollection and only supports moving one item at a time");
                Move(e.OldStartingIndex, e.NewStartingIndex);
                break;

            case NotifyCollectionChangedAction.Remove:
                Debug.Assert(
                    e.OldItems.Count == 1,
                    "We're mirroring the Columns collection which is an ObservableCollection and only supports removing one item at a time");
                RemoveAt(e.OldStartingIndex);
                break;

            case NotifyCollectionChangedAction.Replace:
                Debug.Assert(
                    e.NewItems.Count == 1,
                    "We're mirroring the Columns collection which is an ObservableCollection and only supports replacing one item at a time");
                OnReplace(CopiedItem, CopiedItem, e.NewStartingIndex);
                break;

            case NotifyCollectionChangedAction.Reset:
                Reset();
                break;
        }
    }

    internal void SyncToCount(int newCount)
    {
        var oldCount = RepeatCount;

        if (newCount != oldCount)
        {
            if (newCount > oldCount)
            {
                // Insert at end
                InsertRange(oldCount, newCount - oldCount);
            }
            else
            {
                // Remove from the end
                var numToRemove = oldCount - newCount;
                RemoveRange(oldCount - numToRemove, numToRemove);
            }

            Debug.Assert(RepeatCount == newCount, "We should have properly updated the RepeatCount");
        }
    }

    private void Insert(int index)
    {
        RepeatCount++;
        OnCollectionChanged(NotifyCollectionChangedAction.Add, CopiedItem, index);
    }

    private void InsertRange(int index, int count)
    {
        // True range operations are not supported by CollectionView so we instead fire many changed events.
        for (var i = 0; i < count; i++)
        {
            Insert(index);
            index++;
        }
    }

    private void Move(int oldIndex, int newIndex)
    {
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Move, CopiedItem,
            newIndex, oldIndex));
    }

    private void RemoveAt(int index)
    {
        Debug.Assert(index >= 0 && index < RepeatCount, "Index out of range");

        RepeatCount--;
        OnCollectionChanged(NotifyCollectionChangedAction.Remove, CopiedItem, index);
    }

    private void RemoveRange(int index, int count)
    {
        // True range operations are not supported by CollectionView so we instead fire many changed events.
        for (var i = 0; i < count; i++) RemoveAt(index);
    }

    private void OnReplace(object oldItem, object newItem, int index)
    {
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, newItem,
            oldItem, index));
    }

    private void Reset()
    {
        RepeatCount = 0;
        OnCollectionReset();
    }

    private void OnCollectionChanged(NotifyCollectionChangedAction action, object item, int index)
    {
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(action, item, index));
    }

    private void OnCollectionReset()
    {
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }

    private void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
    {
        if (CollectionChanged != null) CollectionChanged(this, e);
    }

    private void OnPropertyChanged(string propertyName)
    {
        OnPropertyChanged(new PropertyChangedEventArgs(propertyName));
    }

    private void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        if (PropertyChanged != null) PropertyChanged(this, e);
    }

    private class MultipleCopiesCollectionEnumerator : IEnumerator
    {
        private readonly MultipleCopiesCollection _collection;
        private readonly int _count;


        private readonly object _item;
        private int _current;

        public MultipleCopiesCollectionEnumerator(MultipleCopiesCollection collection)
        {
            _collection = collection;
            _item = _collection.CopiedItem;
            _count = _collection.RepeatCount;
            _current = -1;
        }

        private bool IsCollectionUnchanged => _collection.RepeatCount == _count && _collection.CopiedItem == _item;


        object IEnumerator.Current
        {
            get
            {
                if (_current >= 0)
                {
                    if (_current < _count) return _item;

                    throw new InvalidOperationException();
                }

                return null;
            }
        }

        bool IEnumerator.MoveNext()
        {
            if (IsCollectionUnchanged)
            {
                var newIndex = _current + 1;
                if (newIndex < _count)
                {
                    _current = newIndex;
                    return true;
                }

                return false;
            }

            throw new InvalidOperationException();
        }

        void IEnumerator.Reset()
        {
            if (IsCollectionUnchanged)
                _current = -1;
            else
                throw new InvalidOperationException();
        }
    }
}