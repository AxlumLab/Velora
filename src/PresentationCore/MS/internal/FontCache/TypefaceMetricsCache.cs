// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description: TypefaceMetricsCache
//
//

using System.Collections;

namespace MS.Internal.FontCache;

internal static class TypefaceMetricsCache
{
    private const int MaxCacheCapacity = 64; // Maximum cache capacity

    private static Hashtable _hashTable = new(MaxCacheCapacity);
    private static readonly object _lock = new();

    internal static object ReadonlyLookup(object key)
    {
        return _hashTable[key];
    }

    internal static void Add(object key, object value)
    {
        // Hashtable allows for one writer and multiple reader at the same time. So we don't have
        // read-write confict. In heavy threading environment, the worst is adding 
        // the same value more than once. 
        lock (_lock)
        {
            if (_hashTable.Count >= MaxCacheCapacity)
                // when cache is full, we just renew the cache.
                _hashTable = new Hashtable(MaxCacheCapacity);

            _hashTable[key] = value;
        }
    }
}