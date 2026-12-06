// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//  Creates a PackWebRequest object
//
//

#if DEBUG
#define TRACE
#endif

using System.Net;
using MS.Internal;
using MS.Internal.IO.Packaging;
// for PackageCache
// for ExceptionStringTable

namespace System.IO.Packaging;

public sealed class PackWebRequestFactory : IWebRequestCreate
{
    private static readonly PackWebRequestFactory _factorySingleton = new();

    static PackWebRequestFactory()
    {
#if DEBUG
        _traceSwitch = new BooleanSwitch("PackWebRequest", "PackWebRequest/Response and NetStream trace messages");
#endif
    }

    WebRequest IWebRequestCreate.Create(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);

        // Ensure uri is absolute - if we don't check now, the get_Scheme property will throw 
        // InvalidOperationException which would be misleading to the caller.
        if (!uri.IsAbsoluteUri)
            throw new ArgumentException(SR.UriMustBeAbsolute, nameof(uri));

        // Ensure uri is correct scheme because we can be called directly.  Case sensitive
        // is fine because Uri.Scheme contract is to return in lower case only.
        if (!string.Equals(uri.Scheme, PackUriHelper.UriSchemePack, StringComparison.Ordinal))
            throw new ArgumentException(SR.Format(SR.UriSchemeMismatch, PackUriHelper.UriSchemePack), nameof(uri));

#if DEBUG
        if (_traceSwitch.Enabled)
            Trace.TraceInformation(
                DateTime.Now.ToLongTimeString() + " " + DateTime.Now.Millisecond + " " +
                Environment.CurrentManagedThreadId + ": " +
                "PackWebRequestFactory - responding to uri: " + uri);
#endif
        // only inspect cache if part name is present because cache only contains an object, not
        // the stream it was derived from
        var packageUri = PackUriHelper.GetPackageUri(uri);
        var partUri = PackUriHelper.GetPartUri(uri);

        if (partUri != null)
        {
            // Note: we look at PreloadedPackages first before we examine the PackageStore
            //  This is to make sure that an app cannot override any predefine packages

            // match cached object by authority component only - ignore the local path (part name)
            // inspect local package cache and default to that if possible

            // All predefined packages such as a package activated by DocumentApplication,
            //  ResourceContainer, and SiteOfOriginContainer are placed in PreloadedPackages
            var c = PreloadedPackages.GetPackage(packageUri, out var cachedPackageIsThreadSafe);

            // If we don't find anything in the preloaded packages, look into the PackageStore
            var cachedPackageIsFromPublicStore = false;
            if (c == null)
            {
                cachedPackageIsThreadSafe = false; // always assume PackageStore packages are not thread-safe
                cachedPackageIsFromPublicStore = true;

                // Try to get a package from the package store
                c = PackageStore.GetPackage(packageUri);
            }

            // do we have a package?
            if (c != null)
            {
#if DEBUG
                if (_traceSwitch.Enabled)
                    Trace.TraceInformation(
                        DateTime.Now.ToLongTimeString() + " " + DateTime.Now.Millisecond + " " +
                        Environment.CurrentManagedThreadId + ": " +
                        "PackWebRequestFactory - cache hit - returning CachedPackWebRequest");
#endif
                // use the cached object
                return new PackWebRequest(uri, packageUri, partUri, c,
                    cachedPackageIsFromPublicStore, cachedPackageIsThreadSafe);
            }
        }

#if DEBUG
        if (_traceSwitch.Enabled)
            Trace.TraceInformation(
                DateTime.Now.ToLongTimeString() + " " + DateTime.Now.Millisecond + " " +
                Environment.CurrentManagedThreadId + ": " +
                "PackWebRequestFactory - spawning regular PackWebRequest");
#endif
        return new PackWebRequest(uri, packageUri, partUri);
    }


    // CreateWebRequest: Explicitly calls Create on PackWebRequest if uri is pack scheme
    // Ideally we would want to use RegisterPrefix and WebRequest.Create.
    // However, these two functions regress 700k working set in System.dll and System.xml.dll
    //  which is mostly for logging and config.
    // This helper function provides a way to bypass the regression
    internal static WebRequest CreateWebRequest(Uri uri)
    {
        if (string.Equals(uri.Scheme, PackUriHelper.UriSchemePack, StringComparison.Ordinal))
            return ((IWebRequestCreate)_factorySingleton).Create(uri);

        return WpfWebRequestHelper.CreateRequest(uri);
    }

#if DEBUG
    internal static bool TraceSwitchEnabled
    {
        get => _traceSwitch.Enabled;

        set => _traceSwitch.Enabled = value;
    }

    internal static BooleanSwitch _traceSwitch;
#endif
}