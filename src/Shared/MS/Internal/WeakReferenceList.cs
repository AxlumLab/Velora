// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;

namespace MS.Internal;

internal class WeakReferenceList : CopyOnWriteList, IEnumerable
{
    public WeakReferenceList() : base(null)
    {
    }

    public WeakReferenceList(object syncRoot) : base(syncRoot)
    {
    }

    public int Count
    {
        get
        {
            var count = 0;
            lock (SyncRoot)
            {
                count = LiveList.Count;
            }

            return count;
        }
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    public WeakReferenceListEnumerator GetEnumerator()
    {
        return new WeakReferenceListEnumerator(List);
    }

    public bool Contains(object item)
    {
        Debug.Assert(null != item, "WeakReferenceList.Contains() should not be passed null.");
        lock (SyncRoot)
        {
            var index = FindWeakReference(item);

            // If the object is already on the list then
            // return true
            if (index >= 0)
                return true;

            return false;
        }
    }

    public override bool Add(object obj)
    {
        Debug.Assert(null != obj, "WeakReferenceList.Add() should not be passed null.");
        return Add(obj, false /*skipFind*/);
    }

    //Will insert a new WeakREference into the list.
    //The object bein inserted MUST be unique as there is no check for it.
    public bool Add(object obj, bool skipFind)
    {
        Debug.Assert(null != obj, "WeakReferenceList.Add() should not be passed null.");
        lock (SyncRoot)
        {
            if (skipFind)
            {
                // before growing the list, purge it of dead entries.
                // The expense of purging amortizes to O(1) per entry, because
                // the the list doubles its capacity when it grows.
                if (LiveList.Count == LiveList.Capacity) Purge();
            }
            else if (FindWeakReference(obj) >= 0)
            {
                return false;
            }

            return Internal_Add(new WeakReference(obj));
        }
    }

    public override bool Remove(object obj)
    {
        Debug.Assert(null != obj, "WeakReferenceList.Remove() should not be passed null.");
        lock (SyncRoot)
        {
            var index = FindWeakReference(obj);

            // If the object is not on the list then
            // we are done.  (return false)
            if (index < 0)
                return false;

            return RemoveAt(index);
        }
    }

    public bool Insert(int index, object obj)
    {
        Debug.Assert(null != obj, "WeakReferenceList.Add() should not be passed null.");
        lock (SyncRoot)
        {
            var existingIndex = FindWeakReference(obj);

            // If the object is already on the list then
            // we are done.  (return false)
            if (existingIndex >= 0)
                return false;

            return Internal_Insert(index, new WeakReference(obj));
        }
    }

    private int FindWeakReference(object obj)
    {
        // syncRoot Lock MUST be held by the caller.
        // Search the LiveList looking for the object, also remove any
        // dead references we find.
        //
        // We use the "LiveList" to avoid snapping a Clone everytime we
        // Change something.
        // To do this correctly you need to understand how the base class
        // virtualizes the Copy On Write.
        var foundDeadReferences = true; // so that the while loop runs the first time
        var foundItem = -1;

        while (foundDeadReferences)
        {
            foundDeadReferences = false;
            var list = LiveList;

            for (var i = 0; i < list.Count; i++)
            {
                var weakRef = (WeakReference)list[i];
                if (weakRef.IsAlive)
                {
                    if (obj == weakRef.Target)
                    {
                        foundItem = i;
                        break;
                    }
                }
                else
                {
                    foundDeadReferences = true;
                }
            }

            if (foundDeadReferences)
                // if there were dead references, take this opportunity
                // to clean up _all_ the dead references.  After doing this,
                // the foundItem index is no longer valid, so we just
                // compute it again.
                // Most of the time we expect no dead references, so the while
                // loop runs once and the for loop walks the list once.
                // Occasionally there will be dead references - the while loop
                // runs twice and the for loop walks the list twice.  Purge
                // also walks the list once, for a total of three times.
                Purge();
        }

        return foundItem;
    }

    // purge the list of dead references
    // caller is expected to lock the SyncRoot
    private void Purge()
    {
        var list = LiveList;
        int destIndex;
        var n = list.Count;

        // skip over valid entries at the beginning of the list
        for (destIndex = 0; destIndex < n; ++destIndex)
        {
            var wr = (WeakReference)list[destIndex];
            if (!wr.IsAlive)
                break;
        }

        // there may be nothing to purge
        if (destIndex >= n)
            return;

        // but if there is, check for copy-on-write
        DoCopyOnWriteCheck();
        list = LiveList;

        // move remaining valid entries toward the beginning, into one
        // contiguous block
        for (var i = destIndex + 1; i < n; ++i)
        {
            var wr = (WeakReference)list[i];
            if (wr.IsAlive) list[destIndex++] = list[i];
        }

        // remove the remaining entries and shrink the list
        if (destIndex < n)
        {
            list.RemoveRange(destIndex, n - destIndex);

            // shrink the list if it would be less than half full otherwise.
            // This is more liberal than List<T>.TrimExcess(), because we're
            // probably in the situation where additions to the list are common.
            var newCapacity = destIndex << 1;
            if (newCapacity < list.Capacity) list.Capacity = newCapacity;
        }
    }
}