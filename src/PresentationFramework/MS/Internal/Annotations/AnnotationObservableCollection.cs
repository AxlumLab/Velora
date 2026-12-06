// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: Subclass of ObservableCollection<T> which also registers for 
//              INotifyPropertyChanged on each of its items (if T implements 
//              INotifyPropertyChanged) and passes on the events via the
//              ItemChanged event.
//

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System;
using SR = System.Windows.SR;

namespace MS.Internal.Annotations;

// An internal extension of INotifyPropertyChanged introduced in order to keep
// our use of it internal and not publicly expose this interface on our OM.
internal interface INotifyPropertyChanged2 : INotifyPropertyChanged
{
}

internal class AnnotationObservableCollection<T> : ObservableCollection<T>
    where T : INotifyPropertyChanged2, IOwnedObject
{
    internal readonly string CountString = "Count";
    internal readonly string IndexerName = "Item[]";


    private readonly PropertyChangedEventHandler _listener;

    public AnnotationObservableCollection()
    {
        _listener = OnItemPropertyChanged;
    }

    public AnnotationObservableCollection(List<T> list) : base(list)
    {
        _listener = OnItemPropertyChanged;
    }


    protected override void ClearItems()
    {
        foreach (INotifyPropertyChanged2 item in this) SetOwned(item, false);

        ProtectedClearItems();
    }

    protected override void RemoveItem(int index)
    {
        var removedItem = this[index];

        SetOwned(removedItem, false);

        base.RemoveItem(index);
    }

    protected override void InsertItem(int index, T item)
    {
        if (ItemOwned(item))
            throw new ArgumentException(SR.AlreadyHasParent);

        base.InsertItem(index, item);

        SetOwned(item, true);
    }

    protected override void SetItem(int index, T item)
    {
        if (ItemOwned(item))
            throw new ArgumentException(SR.AlreadyHasParent);

        var originalItem = this[index];

        SetOwned(originalItem, false);

        ProtectedSetItem(index, item);

        SetOwned(item, true);
    }

    protected virtual void ProtectedClearItems()
    {
        // Use the standard built-in event
        base.ClearItems();
    }

    protected virtual void ProtectedSetItem(int index, T item)
    {
        // We only want to fire one event here - this collection contains items that
        // are within a Resource so an assignment means one resource change, period.
        Items[index] = item; // directly set Collection<T> inner Items collection
        OnPropertyChanged(new PropertyChangedEventArgs(CountString));
        OnPropertyChanged(new PropertyChangedEventArgs(IndexerName));
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }

    protected void ObservableCollectionSetItem(int index, T item)
    {
        base.SetItem(index, item);
    }

    // raise CollectionChanged event to any listeners


    protected virtual void OnItemPropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }


    // returns whether this item already belongs to a parent object
    private bool ItemOwned(object item)
    {
        if (item != null)
        {
            var obj = item as IOwnedObject;
            return obj.Owned;
        }

        return false;
    }

    // sets whether this object belongs to a parent object
    private void SetOwned(object item, bool owned)
    {
        if (item != null)
        {
            var obj = item as IOwnedObject;
            obj.Owned = owned;

            if (owned)
                ((INotifyPropertyChanged2)item).PropertyChanged += _listener;
            else
                ((INotifyPropertyChanged2)item).PropertyChanged -= _listener;
        }
    }
}