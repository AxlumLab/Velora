// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//  
//
//
//  Description:   Collection of preloaded packages to be used with
//                  PackWebRequest.
//

using System.Collections.Specialized;
using System.IO.Packaging;

// for ExceptionStringTable

namespace MS.Internal.IO.Packaging;

internal static class PreloadedPackages
{
    // We are expect to have no more than 10 preloaded packages
    //  per AppDomain for our scenarios
    // ListDictionary is the best fit for this scenarios; otherwise we should be using
    // Hashtable. HybridDictionary already has functionality of switching between
    //  ListDictionary and Hashtable depending on the size of the collection
    private static HybridDictionary _packagePairs;
    private static readonly object _globalLock;

    static PreloadedPackages()
    {
        _globalLock = new object();
    }


    internal static Package GetPackage(Uri uri)
    {
        return GetPackage(uri, out var ignored);
    }

    internal static Package GetPackage(Uri uri, out bool threadSafe)
    {
        ValidateUriKey(uri);

        lock (_globalLock)
        {
            Package package = null;
            threadSafe = false;

            if (_packagePairs != null)
                if (_packagePairs[uri] is PackageThreadSafePair packagePair)
                {
                    package = packagePair.Package;
                    threadSafe = packagePair.ThreadSafe;
                }

            return package;
        }
    }

    internal static void AddPackage(Uri uri, Package package)
    {
        AddPackage(uri, package, false);
    }

    internal static void AddPackage(Uri uri, Package package, bool threadSafe)
    {
        ValidateUriKey(uri);

        lock (_globalLock)
        {
            _packagePairs ??= new HybridDictionary(3);

            _packagePairs.Add(uri, new PackageThreadSafePair(package, threadSafe));
        }
    }

    internal static void RemovePackage(Uri uri)
    {
        ValidateUriKey(uri);

        lock (_globalLock)
        {
            _packagePairs?.Remove(uri);
        }
    }

    // Null the instance.  Similar to Dispose, but not quite.
    internal static void Clear()
    {
        lock (_globalLock)
        {
            _packagePairs = null;
        }
    }

    private static void ValidateUriKey(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);

        if (!uri.IsAbsoluteUri) throw new ArgumentException(SR.UriMustBeAbsolute, nameof(uri));
    }


    private class PackageThreadSafePair
    {
        internal PackageThreadSafePair(Package package, bool threadSafe)
        {
            Invariant.Assert(package != null);

            Package = package;
            ThreadSafe = threadSafe;
        }

        internal Package Package { get; }

        internal bool ThreadSafe { get; }
    }
}