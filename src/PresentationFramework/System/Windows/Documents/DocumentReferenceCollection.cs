// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Collections.Specialized;

//
// Description:
//      Implements the DocumentReferenceCollection as holder for a collection
//      of DocumentReference
//

namespace System.Windows.Documents;

[CLSCompliant(false)]
public sealed class DocumentReferenceCollection : IEnumerable<DocumentReference>, INotifyCollectionChanged
{
    private List<DocumentReference> _internalList;

    internal DocumentReferenceCollection()
    {
    }


    public int Count => _InternalList.Count;

    public DocumentReference this[int index] => _InternalList[index];


    // Aggregated IList
    private IList<DocumentReference> _InternalList
    {
        get
        {
            _internalList ??= new List<DocumentReference>();
            return _internalList;
        }
    }


    public IEnumerator<DocumentReference> GetEnumerator()
    {
        return _InternalList.GetEnumerator();
    }


    IEnumerator IEnumerable.GetEnumerator()
    {
        return this.GetEnumerator();
    }


    public event NotifyCollectionChangedEventHandler CollectionChanged;


    public void Add(DocumentReference item)
    {
        var count = _InternalList.Count;

        _InternalList.Add(item);

        OnCollectionChanged(NotifyCollectionChangedAction.Add, item, count);
    }

    public void CopyTo(DocumentReference[] array, int arrayIndex)
    {
        _InternalList.CopyTo(array, arrayIndex);
    }


    // fire CollectionChanged event to any listeners
    private void OnCollectionChanged(NotifyCollectionChangedAction action, object item, int index)
    {
        if (CollectionChanged != null)
        {
            NotifyCollectionChangedEventArgs args;
            args = new NotifyCollectionChangedEventArgs(action, item, index);

            CollectionChanged(this, args);
        }
    }
}