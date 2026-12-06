// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//  WebRequest class to handle requests for pack-specific URI's that can be satisfied
//  from the PackageStore.
//
//

#if DEBUG
#define TRACE
#endif

using System.IO;
using System.IO.Packaging;
using System.Net;
using System.Net.Cache;

// for RequestCachePolicy

namespace MS.Internal.IO.Packaging;

internal class PseudoWebRequest : WebRequest
{
    private readonly Uri _innerUri; // inner uri extracted from the pack uri
    private Package _cacheEntry; // cached package

    // local copies of public members
    private string _connectionGroupName;
    private int _contentLength; // length of data to upload - should be -1
    private string _contentType; // value of [CONTENT-TYPE] in WebHeaderCollection - provided by server
    private ICredentials _credentials; // default is null
    private WebHeaderCollection _headers; // empty is default
    private string _method;
    private Uri _partName; // name of PackagePart (if any) - null for full-container references
    private bool _preAuthenticate; // default to false
    private IWebProxy _proxy;
    private int _timeout; // timeout

    private Uri _uri; // pack uri
    private bool _useDefaultCredentials; // default is false for HTTP, exception for FTP

#pragma warning disable SYSLIB0014
    internal PseudoWebRequest(Uri uri, Uri packageUri, Uri partUri, Package cacheEntry)
    {
        Debug.Assert(uri != null, "PackWebRequest uri cannot be null");
        Debug.Assert(packageUri != null, "packageUri cannot be null");
        Debug.Assert(partUri != null, "partUri cannot be null");

        // keep these
        _uri = uri;
        _innerUri = packageUri;
        _partName = partUri;
        _cacheEntry = cacheEntry;

        // set defaults
        SetDefaults();
    }
#pragma warning restore SYSLIB0014


    public override RequestCachePolicy CachePolicy
    {
        get
        {
            Invariant.Assert(false, "PackWebRequest must handle this method.");
            return null;
        }
        set => Invariant.Assert(false, "PackWebRequest must handle this method.");
    }

    public override string ConnectionGroupName
    {
        get => _connectionGroupName;
        set => _connectionGroupName = value;
    }


    public override long ContentLength
    {
        get => _contentLength;
        set => throw new NotSupportedException();
    }

    public override string ContentType
    {
        get => _contentType;
        set =>
            // null is explicitly allowed
            _contentType = value;
    }


    public override ICredentials Credentials
    {
        get => _credentials;
        set => _credentials = value;
    }


    public override WebHeaderCollection Headers
    {
        get
        {
            // lazy init
            _headers ??= new WebHeaderCollection();

            return _headers;
        }
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            _headers = value;
        }
    }


    public override string Method
    {
        get => _method;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            _method = value;
        }
    }


    public override bool PreAuthenticate
    {
        get => _preAuthenticate;
        set => _preAuthenticate = value;
    }


    public override IWebProxy Proxy
    {
        get
        {
            // lazy init
            _proxy ??= DefaultWebProxy;

            return _proxy;
        }
        set => _proxy = value;
    }

    public override int Timeout
    {
        get => _timeout;
        set
        {
            if (value != System.Threading.Timeout.Infinite)
                // negative time that is not -1 (infinite) is an error case
                ArgumentOutOfRangeException.ThrowIfNegative(value);

            _timeout = value;
        }
    }

    public override bool UseDefaultCredentials
    {
        get
        {
            // ftp throws on this
            if (IsScheme(Uri.UriSchemeFtp))
                throw new NotSupportedException();

            return _useDefaultCredentials;
        }
        set
        {
            // ftp throws on this
            if (IsScheme(Uri.UriSchemeFtp))
                throw new NotSupportedException();

            _useDefaultCredentials = value;
        }
    }

    public override Stream GetRequestStream()
    {
        throw new NotSupportedException();
    }

    public override WebResponse GetResponse()
    {
        Invariant.Assert(false, "PackWebRequest must handle this method.");
        return null;
    }


    private bool IsScheme(string schemeName)
    {
        return string.Equals(_innerUri.Scheme, schemeName, StringComparison.Ordinal);
    }

    private void SetDefaults()
    {
        // set defaults
        _connectionGroupName = string.Empty; // http default
        _contentType = null; // default
        _credentials = null; // actual default
        _headers = null; // lazy init
        _preAuthenticate = false; // http default
        _proxy = null; // lazy init

        if (IsScheme(Uri.UriSchemeHttp))
        {
            _timeout = 100000; // http default - 100s
            _method = WebRequestMethods.Http.Get; // http default
        }
        else
        {
            _timeout = System.Threading.Timeout.Infinite; // ftp default and appropriate for cached file
        }

        if (IsScheme(Uri.UriSchemeFtp))
            _method = WebRequestMethods.Ftp.DownloadFile; // ftp default

        _useDefaultCredentials = false; // http default
        _contentLength = -1; // we don't support upload
    }
}