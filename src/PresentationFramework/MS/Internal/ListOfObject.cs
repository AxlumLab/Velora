// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;

namespace MS.Internal;

// This class is useful in situations where you have an IList that you need
// to expose as a generic collection: IList<object>.   It simply wraps the
// given IList.

internal class ListOfObject : IList<object>
{
    private readonly IList _list;

    internal ListOfObject(IList list)
    {
        ArgumentNullException.ThrowIfNull(list);
        _list = list;
    }


    int IList<object>.IndexOf(object item)
    {
        return _list.IndexOf(item);
    }

    void IList<object>.Insert(int index, object item)
    {
        throw new NotImplementedException();
    }

    void IList<object>.RemoveAt(int index)
    {
        throw new NotImplementedException();
    }

    object IList<object>.this[int index]
    {
        get => _list[index];
        set => throw new NotImplementedException();
    }


    void ICollection<object>.Add(object item)
    {
        throw new NotImplementedException();
    }

    void ICollection<object>.Clear()
    {
        throw new NotImplementedException();
    }

    bool ICollection<object>.Contains(object item)
    {
        return _list.Contains(item);
    }

    void ICollection<object>.CopyTo(object[] array, int arrayIndex)
    {
        _list.CopyTo(array, arrayIndex);
    }

    int ICollection<object>.Count => _list.Count;

    bool ICollection<object>.IsReadOnly => true;

    bool ICollection<object>.Remove(object item)
    {
        throw new NotImplementedException();
    }


    IEnumerator<object> IEnumerable<object>.GetEnumerator()
    {
        return new ObjectEnumerator(_list);
    }


    IEnumerator IEnumerable.GetEnumerator()
    {
        return ((IEnumerable<object>)this).GetEnumerator();
    }


    private class ObjectEnumerator : IEnumerator<object>
    {
        private IEnumerator _ie;

        public ObjectEnumerator(IList list)
        {
            _ie = list.GetEnumerator();
        }


        object IEnumerator<object>.Current => _ie.Current;


        void IDisposable.Dispose()
        {
            _ie = null;
        }


        object IEnumerator.Current => _ie.Current;

        bool IEnumerator.MoveNext()
        {
            return _ie.MoveNext();
        }

        void IEnumerator.Reset()
        {
            _ie.Reset();
        }
    }
}