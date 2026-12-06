// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//  WebRequest class to handle pack-specific URI's


#if DEBUG
#define TRACE
#endif

using System.Net;
using System.Net.Cache;
using System.Windows.Navigation;
using MS.Internal;
using MS.Internal.IO.Packaging;
// for RequestCachePolicy
// for PackageCacheEntry
// for SR exception strings

namespace System.IO.Packaging;

public sealed class PackWebRequest : WebRequest
{
    // statics
    private static readonly RequestCachePolicy _defaultCachePolicy = new(RequestCacheLevel.CacheIfAvailable);

    // These are "cached" inner Uri's taken from the available application: and SiteOfOrigin: Uri's.  
    // They are kept in statics to eliminate overhead of reparsing them on every request.
    // We are essentially extracting the "application://" out of "pack://application:,,"
    private static Uri _siteOfOriginUri = PackUriHelper.GetPackageUri(BaseUriHelper.SiteOfOriginBaseUri);
    private static Uri _appBaseUri = PackUriHelper.GetPackageUri(BaseUriHelper.PackAppBaseUri);
    private readonly Package _cacheEntry; // non-null if we found this in a cache
    private readonly bool _cachedPackageIsThreadSafe; // pass to WebResponse so it can safely return streams
    private readonly Uri _innerUri; // inner uri extracted from the pack uri
    private readonly Uri _partName; // name of PackagePart (if any) - null for full-container references
    private readonly bool _respectCachePolicy; // do we throw if cache policy conflicts?

    private RequestCachePolicy _cachePolicy; // outer cache-policy
    private WebRequest _webRequest; // our "real" webrequest counterpart - may be a PseudoWebRequest

    internal PackWebRequest(Uri uri, Uri packageUri, Uri partUri)
        : this(uri, packageUri, partUri, null, false, false)
    {
    }

#pragma warning disable SYSLIB0014
    internal PackWebRequest(Uri uri, Uri packageUri, Uri partUri, Package cacheEntry,
        bool respectCachePolicy, bool cachedPackageIsThreadSafe)
    {
        Debug.Assert(uri != null, "PackWebRequest uri cannot be null");
        Debug.Assert(packageUri != null, "packageUri cannot be null");

        // keep these
        RequestUri = uri;
        _innerUri = packageUri;
        _partName = partUri;
        _cacheEntry = cacheEntry;
        _respectCachePolicy = respectCachePolicy;
        _cachedPackageIsThreadSafe = cachedPackageIsThreadSafe;
        _cachePolicy = _defaultCachePolicy; // always use default and then let them change it

#if DEBUG
        if (PackWebRequestFactory._traceSwitch.Enabled && cacheEntry != null)
            Trace.TraceInformation(
                DateTime.Now.ToLongTimeString() + " " + DateTime.Now.Millisecond + " " +
                Environment.CurrentManagedThreadId + ": " +
                "PackWebRequest - working from Package Cache");
#endif
    }
#pragma warning restore SYSLIB0014


    public override RequestCachePolicy CachePolicy
    {
        get => _cachePolicy;
        set
        {
            if (value == null)
            {
                _cachePolicy = _defaultCachePolicy;
            }
            else
            {
                switch (value.Level)
                {
                    case RequestCacheLevel.BypassCache: break;
                    case RequestCacheLevel.CacheOnly: break;
                    case RequestCacheLevel.CacheIfAvailable: break;
                    default:
                        throw new WebException(SR.PackWebRequestCachePolicyIllegal);
                }

                _cachePolicy = value;
            }
        }
    }

    public override string ConnectionGroupName
    {
        get => GetRequest().ConnectionGroupName;
        set => GetRequest().ConnectionGroupName = value;
    }


    public override long ContentLength
    {
        get => GetRequest().ContentLength;
        set => throw
            // we don't upload so no reason to support this
            new NotSupportedException();
    }


    public override string ContentType
    {
        get
        {
            var contentType = GetRequest().ContentType;
            if (contentType == null)
                return contentType;
            //We call the ContentType constructor to validate the grammar for
            //content type string.
            return new ContentType(contentType).ToString();
        }
        set =>
            // this property can indicate to the server what content type we prefer
            GetRequest().ContentType = value;
    }


    public override ICredentials Credentials
    {
        get => GetRequest().Credentials;
        set => GetRequest().Credentials = value;
    }


    public override WebHeaderCollection Headers
    {
        get => GetRequest().Headers;
        set => GetRequest().Headers = value;
    }

    public override string Method
    {
        get => GetRequest().Method;
        set => GetRequest().Method = value;
    }


    public override bool PreAuthenticate
    {
        get => GetRequest().PreAuthenticate;
        set => GetRequest().PreAuthenticate = value;
    }


    public override IWebProxy Proxy
    {
        get => GetRequest().Proxy;
        set => GetRequest().Proxy = value;
    }


    public override Uri RequestUri { get; }

    public override int Timeout
    {
        get => GetRequest().Timeout;
        set
        {
            if (value != Threading.Timeout.Infinite)
                // negative time that is not -1 (infinite) is an error case
                ArgumentOutOfRangeException.ThrowIfNegative(value);

            GetRequest().Timeout = value;
        }
    }

    public override bool UseDefaultCredentials
    {
        get => GetRequest().UseDefaultCredentials;
        set => GetRequest().UseDefaultCredentials = value;
    }

    private bool IsCachedPackage => _cacheEntry != null;

    private bool IsPreloadedPackage =>
        // _respectCachePolicy is only false for packages retrieved from PreloadedPackages
        _cacheEntry != null && !_respectCachePolicy;

    public override Stream GetRequestStream()
    {
        throw new NotSupportedException();
    }

    public override WebResponse GetResponse()
    {
        var cachedPackageAvailable = IsCachedPackage;

        // if there is no cached package or it is from the public PackageStore, we must respect CachePolicy
        if (!cachedPackageAvailable || (cachedPackageAvailable && _respectCachePolicy))
        {
            // inspect and act on CachePolicy
            var policy = _cachePolicy.Level;
            if (policy == RequestCacheLevel.Default)
                policy = _defaultCachePolicy.Level;

            switch (policy)
            {
                case RequestCacheLevel.BypassCache:
                {
                    // ignore cache entry
                    cachedPackageAvailable = false;
                }
                    break;

                case RequestCacheLevel.CacheOnly:
                {
                    // only use cached value
                    if (!cachedPackageAvailable)
                        throw new WebException(SR.ResourceNotFoundUnderCacheOnlyPolicy);
                }
                    break;

                case RequestCacheLevel.CacheIfAvailable:
                {
                    // use cached value if possible - we need take no explicit action here
                }
                    break;

                default:
                {
                    throw new WebException(SR.PackWebRequestCachePolicyIllegal);
                }
            }
        }

        if (cachedPackageAvailable)
        {
#if DEBUG
            if (PackWebRequestFactory._traceSwitch.Enabled)
                Trace.TraceInformation(
                    DateTime.Now.ToLongTimeString() + " " + DateTime.Now.Millisecond + " " +
                    Environment.CurrentManagedThreadId + ": " +
                    "PackWebRequest - Getting response from Package Cache");
#endif
            return new PackWebResponse(RequestUri, _innerUri, _partName, _cacheEntry, _cachedPackageIsThreadSafe);
        }

        // only return a real WebRequest instance - throw on a PseudoWebRequest
        var request = GetRequest(false);
        if (_webRequest is null or PseudoWebRequest)
            throw new InvalidOperationException(SR.SchemaInvalidForTransport);

#if DEBUG
        if (PackWebRequestFactory._traceSwitch.Enabled)
            Trace.TraceInformation(
                DateTime.Now.ToLongTimeString() + " " + DateTime.Now.Millisecond + " " +
                Environment.CurrentManagedThreadId + ": " +
                "PackWebRequest - Getting new response");
#endif
        // Create a new response for every call
        return new PackWebResponse(RequestUri, _innerUri, _partName, request);
    }


    public WebRequest GetInnerRequest()
    {
        var request = GetRequest(false);
        if (request is null or PseudoWebRequest)
            return null;

        return request;
    }

    private WebRequest GetRequest()
    {
        return GetRequest(true);
    }

    private WebRequest GetRequest(bool allowPseudoRequest)
    {
        if (_webRequest == null)
        {
            // Don't even attempt to create if we know it will fail.  This does not eliminate all failure cases
            // but most and is very common so let's save an expensive exception.
            // We still create a webRequest if possible even if we have a potential cacheEntry 
            // because the caller may still specify BypassCache policy before calling GetResponse() that will force us to hit the server.
            if (!IsPreloadedPackage)
                // Need inner request so we can get/set properties or create a real WebResponse.
                // Note: WebRequest.Create throws NotSupportedException for schemes that it does not recognize.
                // We need to be open-ended in our support of schemes, so we need to always try to create.
                // If WebRequest throws NotSupportedException then we catch and ignore if the WebRequest can be
                // satisfied from the cache.  If the cache entry is missing then we simply re-throw because the request
                // cannot possibly succeed.
                try
                {
                    _webRequest = WpfWebRequestHelper.CreateRequest(_innerUri);

                    // special optimization for ftp - Passive mode won't return lengths on ISA servers
                    var ftpWebRequest = _webRequest as FtpWebRequest;
                    ftpWebRequest?.UsePassive = false; // default but allow override
                }
                catch (NotSupportedException)
                {
                    // If the inner Uri does not match any cache entry then we throw.
                    if (!IsCachedPackage)
                        throw;
                }

            // Just return null if caller cannot accept a PseudoWebRequest
            if (_webRequest == null && allowPseudoRequest)
                // We get here if the caller can accept a PseudoWebRequest (based on argument to the function)
                // and one of these two cases is true:
                // 1. We have a package from the PreloadedPackages collection
                // 2. If WebRequest.Create() failed and we have a cached package
                // In either case, we create a pseudo request to house property values.
                // In case 1, we know there will never be a cache bypass (we ignore cache policy for PreloadedPackages)
                // In case 2, the caller is using a schema that we cannot use for transport (not on of ftp, http, file, etc)
                // and we will silently accept and ignore their property modifications/queries.  
                // Note that if they change the cache policy to BypassCache they will get an exception when they call
                // GetResponse().  If they leave cache policy intact, and call GetResponse()
                // they will get data from the cached package.
                _webRequest = new PseudoWebRequest(RequestUri, _innerUri, _partName, _cacheEntry);
        }

        return _webRequest;
    }
}