// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Collection of Uri objects used to specify location of custom dictionaries.
//

using System.Collections;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using MS.Internal.IO.Packaging;

namespace System.Windows.Controls;

internal class CustomDictionarySources : IList<Uri>, IList
{
    private readonly TextBoxBase _owner;

    private readonly List<Uri> _uriList;

    internal CustomDictionarySources(TextBoxBase owner)
    {
        _owner = owner;
        _uriList = new List<Uri>();
    }


    private Speller Speller
    {
        get
        {
            if (_owner.TextEditor == null) return null;
            return _owner.TextEditor.Speller;
        }
    }


    int IList.Add(object value)
    {
        ((IList<Uri>)this).Add((Uri)value);
        return _uriList.IndexOf((Uri)value);
    }

    void IList.Clear()
    {
        ((IList<Uri>)this).Clear();
    }

    bool IList.Contains(object value)
    {
        return ((IList)_uriList).Contains(value);
    }

    int IList.IndexOf(object value)
    {
        return ((IList)_uriList).IndexOf(value);
    }

    void IList.Insert(int index, object value)
    {
        ((IList<Uri>)this).Insert(index, (Uri)value);
    }

    bool IList.IsFixedSize => ((IList)_uriList).IsFixedSize;

    bool IList.IsReadOnly => ((IList)_uriList).IsReadOnly;

    void IList.Remove(object value)
    {
        ((IList<Uri>)this).Remove((Uri)value);
    }

    void IList.RemoveAt(int index)
    {
        ((IList<Uri>)this).RemoveAt(index);
    }

    object IList.this[int index]
    {
        get => _uriList[index];
        set => ((IList<Uri>)this)[index] = (Uri)value;
    }


    void ICollection.CopyTo(Array array, int index)
    {
        ((ICollection)_uriList).CopyTo(array, index);
    }

    int ICollection.Count => ((IList<Uri>)this).Count;

    bool ICollection.IsSynchronized => ((ICollection)_uriList).IsSynchronized;

    object ICollection.SyncRoot => ((ICollection)_uriList).SyncRoot;


    public IEnumerator<Uri> GetEnumerator()
    {
        return _uriList.GetEnumerator();
    }


    IEnumerator IEnumerable.GetEnumerator()
    {
        return _uriList.GetEnumerator();
    }


    int IList<Uri>.IndexOf(Uri item)
    {
        return _uriList.IndexOf(item);
    }

    void IList<Uri>.Insert(int index, Uri item)
    {
        if (_uriList.Contains(item)) throw new ArgumentException(SR.CustomDictionaryItemAlreadyExists, nameof(item));

        ValidateUri(item);
        _uriList.Insert(index, item);

        Speller?.OnDictionaryUriAdded(item);
    }

    void IList<Uri>.RemoveAt(int index)
    {
        var uri = _uriList[index];
        _uriList.RemoveAt(index);

        Speller?.OnDictionaryUriRemoved(uri);
    }

    Uri IList<Uri>.this[int index]
    {
        get => _uriList[index];
        set
        {
            ValidateUri(value);
            var oldUri = _uriList[index];
            Speller?.OnDictionaryUriRemoved(oldUri);
            _uriList[index] = value;
            Speller?.OnDictionaryUriAdded(value);
        }
    }


    void ICollection<Uri>.Add(Uri item)
    {
        ValidateUri(item);
        if (!_uriList.Contains(item)) _uriList.Add(item);

        Speller?.OnDictionaryUriAdded(item);
    }

    void ICollection<Uri>.Clear()
    {
        _uriList.Clear();
        Speller?.OnDictionaryUriCollectionCleared();
    }

    bool ICollection<Uri>.Contains(Uri item)
    {
        return _uriList.Contains(item);
    }

    void ICollection<Uri>.CopyTo(Uri[] array, int arrayIndex)
    {
        _uriList.CopyTo(array, arrayIndex);
    }

    int ICollection<Uri>.Count => _uriList.Count;

    bool ICollection<Uri>.IsReadOnly => ((ICollection<Uri>)_uriList).IsReadOnly;

    bool ICollection<Uri>.Remove(Uri item)
    {
        var removed = _uriList.Remove(item);
        if (removed && Speller != null) Speller.OnDictionaryUriRemoved(item);
        return removed;
    }


    private static void ValidateUri(Uri item)
    {
        if (item == null) throw new ArgumentException(SR.CustomDictionaryNullItem);
        if (item.IsAbsoluteUri)
            if (!(item.IsUnc || item.IsFile || PackUriHelper.IsPackUri(item)))
                throw new NotSupportedException(SR.CustomDictionarySourcesUnsupportedURI);
    }
}