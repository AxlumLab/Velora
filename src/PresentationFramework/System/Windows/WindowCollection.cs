// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description:
//          WindowCollection can be used to interate over all the windows 
//          that have been opened in the current application.
// 

using System.Collections;

namespace System.Windows;

//CONSIDER: Should this be a sealed class?
public sealed class WindowCollection : ICollection
{
    private readonly ArrayList _list;

    public WindowCollection()
    {
        _list = new ArrayList(1);
    }

    internal WindowCollection(int count)
    {
        Debug.Assert(count >= 0, "count must not be less than zero");
        _list = new ArrayList(count);
    }

    public Window this[int index] => _list[index] as Window;

    public IEnumerator GetEnumerator()
    {
        return _list.GetEnumerator();
    }

    void ICollection.CopyTo(Array array, int index)
    {
        _list.CopyTo(array, index);
    }

    public int Count => _list.Count;

    public bool IsSynchronized => _list.IsSynchronized;

    public object SyncRoot => _list.SyncRoot;

    public void CopyTo(Window[] array, int index)
    {
        _list.CopyTo(array, index);
    }

    internal WindowCollection Clone()
    {
        WindowCollection clone;
        lock (_list.SyncRoot)
        {
            clone = new WindowCollection(_list.Count);
            for (var i = 0; i < _list.Count; i++) clone._list.Add(_list[i]);
        }

        return clone;
    }

    internal void Remove(Window win)
    {
        lock (_list.SyncRoot)
        {
            _list.Remove(win);
        }
    }

    internal void RemoveAt(int index)
    {
        lock (_list.SyncRoot)
        {
            _list.Remove(index);
        }
    }

    internal int Add(Window win)
    {
        lock (_list.SyncRoot)
        {
            return _list.Add(win);
        }
    }

    internal bool HasItem(Window win)
    {
        lock (_list.SyncRoot)
        {
            for (var i = 0; i < _list.Count; i++)
                if (_list[i] == win)
                    return true;
        }

        return false;
    }
}