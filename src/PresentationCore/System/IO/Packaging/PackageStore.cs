// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//  
//
//
//  Description:   Collection of packages to be used with PackWebRequest.
//

using System.Collections.Specialized;
using System.Windows.Navigation;

// for ExceptionStringTable

namespace System.IO.Packaging;

// Note: we purposely didn't make this class a dictionary to limit the access
//  to the packages in the store
//
public static class PackageStore
{
    // We expect to have no more than 10 packages in the store
    //  per AppDomain for our scenarios
    // ListDictionary is the best fit for this scenarios; otherwise we should be using
    // Hashtable. HybridDictionary already has functionality of switching between
    //  ListDictionary and Hashtable depending on the size of the collection
    private static HybridDictionary _packages;
    private static readonly object _globalLock;

    static PackageStore()
    {
        _globalLock = new object();
    }


    // 
    public static Package GetPackage(Uri uri)
    {
        ValidatePackageUri(uri);

        lock (_globalLock)
        {
            Package package = null;

            if (_packages != null && _packages.Contains(uri)) package = (Package)_packages[uri];

            return package;
        }
    }

    public static void AddPackage(Uri uri, Package package)
    {
        ValidatePackageUri(uri);

        // There are well-known package types that are only for internal use (for resource loading)
        //  (i.e. ResourceContainer - "application://" and SiteOriginContainer - "siteoforigin://"
        // Adding packages with such key uri will have no effect on PackWebRequest since
        //  they cannot be overriden. So, calling this method with such key Uris should be prevented 
        //  However, uri.Equal cannot be used here since the key Uris are used as a pack Uri form and
        //  only PackUriHelper.ComparePackUri can do the proper comparison of pack Uris.

        var packUri = PackUriHelper.Create(uri);

        if (PackUriHelper.ComparePackUri(packUri, BaseUriHelper.PackAppBaseUri) == 0 ||
            PackUriHelper.ComparePackUri(packUri, BaseUriHelper.SiteOfOriginBaseUri) == 0)
            throw new ArgumentException(SR.NotAllowedPackageUri, nameof(uri));

        ArgumentNullException.ThrowIfNull(package);

        lock (_globalLock)
        {
            _packages ??= new HybridDictionary(2);

            if (_packages.Contains(uri)) throw new InvalidOperationException(SR.PackageAlreadyExists);

            _packages.Add(uri, package);
        }
    }

    public static void RemovePackage(Uri uri)
    {
        ValidatePackageUri(uri);

        lock (_globalLock)
        {
            // If the key doesn't exist, it is no op
            _packages?.Remove(uri);
        }
    }


    private static void ValidatePackageUri(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);

        if (!uri.IsAbsoluteUri) throw new ArgumentException(SR.UriMustBeAbsolute, nameof(uri));
    }
}