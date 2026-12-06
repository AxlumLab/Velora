// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: Subclass of AnnotationObservableCollection<T> which has slightly different
//              eventing behavior for ClearItems and SetItem methods.  This class
//              is used specifically for AnnotationResources.
//

using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Annotations;

namespace MS.Internal.Annotations;

internal sealed class AnnotationResourceCollection : AnnotationObservableCollection<AnnotationResource>
{
    public event PropertyChangedEventHandler ItemChanged;


    protected override void ProtectedClearItems()
    {
        // We want to fire for each item in the list
        List<AnnotationResource> list = new(this);
        Items.Clear(); // directly clear Collection<T> inner Items collection
        OnPropertyChanged(CountString);
        OnPropertyChanged(IndexerName);
        OnCollectionCleared(list);
    }

    protected override void ProtectedSetItem(int index, AnnotationResource item)
    {
        // Use the standard built in events (one for item removed and one for item added)
        ObservableCollectionSetItem(index, item); // Calls raw ObservableCollection method
    }


    // fire an event for each item removed from the collection
    private void OnCollectionCleared(IEnumerable<AnnotationResource> list)
    {
        foreach (object item in list)
            OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, item, 0));
    }

    private void OnPropertyChanged(string propertyName)
    {
        OnPropertyChanged(new PropertyChangedEventArgs(propertyName));
    }

    // raise CollectionChanged event to any listeners
    protected override void OnItemPropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        if (ItemChanged != null) ItemChanged(sender, e);
    }
}