// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Extension methods used by Data Services code
//

using System.Collections;

namespace MS.Internal.Data;

internal static class DataExtensionMethods
{
    // Search for value in the slice of the list starting at index with length count,
    // using the given comparer.  The list is assumed to be sorted w.r.t. the
    // comparer.  Return the index if found, or the bit-complement
    // of the index where it would belong.
    internal static int Search(this IList list, int index, int count, object value, IComparer comparer)
    {
        if (list is ArrayList al) return al.BinarySearch(index, count, value, comparer);

        if (list is LiveShapingList lsList) return lsList.Search(index, count, value);

        // we should never get here, but the compiler doesn't know that
        Debug.Fail("Unsupported list passed to Search");
        return 0;
    }

    // convenience method for search
    internal static int Search(this IList list, object value, IComparer comparer)
    {
        return list.Search(0, list.Count, value, comparer);
    }


    // Move an item from one position to another
    internal static void Move(this IList list, int oldIndex, int newIndex)
    {
        if (list is ArrayList al)
        {
            var item = al[oldIndex];
            al.RemoveAt(oldIndex);
            al.Insert(newIndex, item);
        }
        else if (list is LiveShapingList lsList)
        {
            lsList.Move(oldIndex, newIndex);
        }
    }


    // Sort the list, according to the comparer
    internal static void Sort(this IList list, IComparer comparer)
    {
        if (list is ArrayList al)
            SortFieldComparer.SortHelper(al, comparer);
        else if (list is LiveShapingList lsList) lsList.Sort();
    }
}