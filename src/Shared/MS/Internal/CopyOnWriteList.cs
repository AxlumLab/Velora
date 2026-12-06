// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;

namespace MS.Internal;

internal class CopyOnWriteList
{
    private ArrayList _readonlyWrapper;

    public CopyOnWriteList() : this(null)
    {
    }

    public CopyOnWriteList(object syncRoot)
    {
        syncRoot ??= new object();
        SyncRoot = syncRoot;
    }

    public ArrayList List
    {
        get
        {
            ArrayList tempList;

            lock (SyncRoot)
            {
                if (null == _readonlyWrapper)
                    _readonlyWrapper = ArrayList.ReadOnly(LiveList);
                tempList = _readonlyWrapper;
            }

            return tempList;
        }
    }

    protected object SyncRoot { get; }

    protected ArrayList LiveList { get; private set; } = new();

    public virtual bool Add(object obj)
    {
        Debug.Assert(null != obj, "CopyOnWriteList.Add() should not be passed null.");
        lock (SyncRoot)
        {
            var index = Find(obj);

            if (index >= 0)
                return false;

            return Internal_Add(obj);
        }
    }

    public virtual bool Remove(object obj)
    {
        Debug.Assert(null != obj, "CopyOnWriteList.Remove() should not be passed null.");
        lock (SyncRoot)
        {
            var index = Find(obj);

            // If the object is not on the list then
            // we are done.  (return false)
            if (index < 0)
                return false;

            return RemoveAt(index);
        }
    }

    protected bool Internal_Add(object obj)
    {
        DoCopyOnWriteCheck();
        LiveList.Add(obj);
        return true;
    }

    protected bool Internal_Insert(int index, object obj)
    {
        DoCopyOnWriteCheck();
        LiveList.Insert(index, obj);
        return true;
    }

    private int Find(object obj)
    {
        // syncRoot Lock MUST be held by the caller.
        for (var i = 0; i < LiveList.Count; i++)
            if (obj == LiveList[i])
                return i;

        return -1;
    }

    protected bool RemoveAt(int index)
    {
        // syncRoot Lock MUST be held by the caller.
        if (index < 0 || index >= LiveList.Count)
            return false;

        DoCopyOnWriteCheck();
        LiveList.RemoveAt(index);
        return true;
    }

    protected void DoCopyOnWriteCheck()
    {
        // syncRoot Lock MUST be held by the caller.
        // If we have exposed (given out) a readonly reference to this
        // version of the list, then clone a new internal copy and cut
        // the old version free.
        if (null != _readonlyWrapper)
        {
            LiveList = (ArrayList)LiveList.Clone();
            _readonlyWrapper = null;
        }
    }
}