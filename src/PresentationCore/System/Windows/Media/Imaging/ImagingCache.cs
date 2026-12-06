// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using System.Collections;

namespace System.Windows.Media.Imaging;

internal static class ImagingCache
{
    private static readonly Hashtable _imageCache = new();

    private static readonly Hashtable _decoderCache = new();

    private static readonly int MAX_CACHE_SIZE = 300;

    internal static void AddToImageCache(Uri uri, object obj)
    {
        AddToCache(uri, obj, _imageCache);
    }

    internal static void RemoveFromImageCache(Uri uri)
    {
        RemoveFromCache(uri, _imageCache);
    }

    internal static object CheckImageCache(Uri uri)
    {
        return CheckCache(uri, _imageCache);
    }

    internal static void AddToDecoderCache(Uri uri, object obj)
    {
        AddToCache(uri, obj, _decoderCache);
    }

    internal static void RemoveFromDecoderCache(Uri uri)
    {
        RemoveFromCache(uri, _decoderCache);
    }

    internal static object CheckDecoderCache(Uri uri)
    {
        return CheckCache(uri, _decoderCache);
    }

    private static void AddToCache(Uri uri, object obj, Hashtable table)
    {
        lock (table)
        {
            // if entry is already there, exit
            if (table.Contains(uri)) return;

            // if the table has reached the max size, try to see if we can reduce its size
            if (table.Count == MAX_CACHE_SIZE)
            {
                ArrayList al = new();
                foreach (DictionaryEntry de in table)
                    // if the value is a WeakReference that has been GC'd, remove it
                    if (de.Value is WeakReference weakRef && weakRef.Target == null)
                        al.Add(de.Key);

                foreach (var o in al) table.Remove(o);
            }

            // if table is still maxed out, exit
            if (table.Count == MAX_CACHE_SIZE) return;

            // add it
            table[uri] = obj;
        }
    }

    private static void RemoveFromCache(Uri uri, Hashtable table)
    {
        lock (table)
        {
            // if entry is there, remove it
            if (table.Contains(uri)) table.Remove(uri);
        }
    }

    private static object CheckCache(Uri uri, Hashtable table)
    {
        lock (table)
        {
            return table[uri];
        }
    }
}