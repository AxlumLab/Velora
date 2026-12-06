// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace System.ComponentModel;

public class SortDescriptionCollection : Collection<SortDescription>, INotifyCollectionChanged
{
    public static readonly SortDescriptionCollection Empty = new EmptySortDescriptionCollection();


    event NotifyCollectionChangedEventHandler INotifyCollectionChanged.CollectionChanged
    {
        add => CollectionChanged += value;
        remove => CollectionChanged -= value;
    }

    protected event NotifyCollectionChangedEventHandler CollectionChanged;


    protected override void ClearItems()
    {
        base.ClearItems();
        OnCollectionChanged(NotifyCollectionChangedAction.Reset);
    }

    protected override void RemoveItem(int index)
    {
        var removedItem = this[index];
        base.RemoveItem(index);
        OnCollectionChanged(NotifyCollectionChangedAction.Remove, removedItem, index);
    }

    protected override void InsertItem(int index, SortDescription item)
    {
        item.Seal();
        base.InsertItem(index, item);
        OnCollectionChanged(NotifyCollectionChangedAction.Add, item, index);
    }

    protected override void SetItem(int index, SortDescription item)
    {
        item.Seal();
        var originalItem = this[index];
        base.SetItem(index, item);
        OnCollectionChanged(NotifyCollectionChangedAction.Remove, originalItem, index);
        OnCollectionChanged(NotifyCollectionChangedAction.Add, item, index);
    }

    private void OnCollectionChanged(NotifyCollectionChangedAction action, object item, int index)
    {
        if (CollectionChanged != null)
            CollectionChanged(this, new NotifyCollectionChangedEventArgs(action, item, index));
    }

    // raise CollectionChanged event to any listeners
    private void OnCollectionChanged(NotifyCollectionChangedAction action)
    {
        if (CollectionChanged != null) CollectionChanged(this, new NotifyCollectionChangedEventArgs(action));
    }


    private class EmptySortDescriptionCollection : SortDescriptionCollection, IList
    {
        // explicit implementation to override the IsReadOnly and IsFixedSize properties

        bool IList.IsFixedSize => true;

        bool IList.IsReadOnly => true;


        protected override void ClearItems()
        {
            throw new NotSupportedException();
        }

        protected override void RemoveItem(int index)
        {
            throw new NotSupportedException();
        }

        protected override void InsertItem(int index, SortDescription item)
        {
            throw new NotSupportedException();
        }

        protected override void SetItem(int index, SortDescription item)
        {
            throw new NotSupportedException();
        }
    }
}