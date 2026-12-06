// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
// SiteOfOriginPart is an implementation of the abstract PackagePart class. It contains an override for GetStreamCore.
//


using System.IO;
using System.IO.Packaging;

namespace MS.Internal.AppModel;

internal class SiteOfOriginPart : PackagePart
{
    private readonly object _globalLock = new();


    private Uri _absoluteLocation;
    private Stream _cacheStream;
    private ContentType _contentType = Internal.ContentType.Empty;


    internal SiteOfOriginPart(Package container, Uri uri) :
        base(container, uri)
    {
    }


    protected override Stream GetStreamCore(FileMode mode, FileAccess access)
    {
#if DEBUG
        if (SiteOfOriginContainer._traceSwitch.Enabled)
            Trace.TraceInformation(
                DateTime.Now.ToLongTimeString() + " " + DateTime.Now.Millisecond + " " +
                Environment.CurrentManagedThreadId +
                ": SiteOfOriginPart: Getting stream.");
#endif
        return GetStreamAndSetContentType(false);
    }

    protected override string GetContentTypeCore()
    {
#if DEBUG
        if (SiteOfOriginContainer._traceSwitch.Enabled)
            Trace.TraceInformation(
                DateTime.Now.ToLongTimeString() + " " + DateTime.Now.Millisecond + " " +
                Environment.CurrentManagedThreadId +
                ": SiteOfOriginPart: Getting content type.");
#endif

        GetStreamAndSetContentType(true);
        return _contentType.ToString();
    }


    private Stream GetStreamAndSetContentType(bool onlyNeedContentType)
    {
        lock (_globalLock)
        {
            if (onlyNeedContentType && _contentType != Internal.ContentType.Empty)
            {
#if DEBUG
                if (SiteOfOriginContainer._traceSwitch.Enabled)
                    Trace.TraceInformation(
                        DateTime.Now.ToLongTimeString() + " " + DateTime.Now.Millisecond + " " +
                        Environment.CurrentManagedThreadId +
                        ": SiteOfOriginPart: Getting content type and using previously determined value");
#endif
                return null;
            }

            // If GetContentTypeCore is called before GetStream() 
            // then we need to retrieve the stream to get the mime type.
            // That stream is then stored as _cacheStream and returned
            // the next time GetStreamCore() is called.
            if (_cacheStream != null)
            {
#if DEBUG
                if (SiteOfOriginContainer._traceSwitch.Enabled)
                    Trace.TraceInformation(
                        DateTime.Now.ToLongTimeString() + " " + DateTime.Now.Millisecond + " " +
                        Environment.CurrentManagedThreadId +
                        "SiteOfOriginPart: Using Cached stream");
#endif
                var temp = _cacheStream;
                _cacheStream = null;
                return temp;
            }

            if (_absoluteLocation == null)
            {
#if DEBUG
                if (SiteOfOriginContainer._traceSwitch.Enabled)
                    Trace.TraceInformation(
                        DateTime.Now.ToLongTimeString() + " " + DateTime.Now.Millisecond + " " +
                        Environment.CurrentManagedThreadId +
                        ": SiteOfOriginPart: Determining absolute uri for this resource");
#endif
                var original = Uri.ToString();
                Invariant.Assert(original[0] == '/');
                var uriMinusInitialSlash = original[1..]; // trim leading '/'
                _absoluteLocation = new Uri(SiteOfOriginContainer.SiteOfOrigin, uriMinusInitialSlash);
            }

#if DEBUG
            if (SiteOfOriginContainer._traceSwitch.Enabled)
                Trace.TraceInformation(
                    DateTime.Now.ToLongTimeString() + " " + DateTime.Now.Millisecond + " " +
                    Environment.CurrentManagedThreadId +
                    ": SiteOfOriginPart: Making web request to " + _absoluteLocation);
#endif

            // For performance reasons it is better to open local files directly
            // rather than make a FileWebRequest.
            Stream responseStream;
            if (string.Equals(_absoluteLocation.Scheme, Uri.UriSchemeFile, StringComparison.OrdinalIgnoreCase))
                responseStream = HandleFileSource(onlyNeedContentType);
            else
                responseStream = HandleWebSource(onlyNeedContentType);

            return responseStream;
        }
    }

    private Stream HandleFileSource(bool onlyNeedContentType)
    {
#if DEBUG
        if (SiteOfOriginContainer._traceSwitch.Enabled)
            Trace.TraceInformation(
                DateTime.Now.ToLongTimeString() + " " + DateTime.Now.Millisecond + " " +
                Environment.CurrentManagedThreadId +
                ": Opening local file " + _absoluteLocation);
#endif
        if (_contentType == Internal.ContentType.Empty) _contentType = MimeTypeMapper.GetMimeTypeFromUri(Uri);

        if (!onlyNeedContentType) return File.OpenRead(_absoluteLocation.LocalPath);
        return null;
    }

    private Stream HandleWebSource(bool onlyNeedContentType)
    {
        var response = WpfWebRequestHelper.CreateRequestAndGetResponse(_absoluteLocation);
        var responseStream = response.GetResponseStream();

#if DEBUG
        if (SiteOfOriginContainer._traceSwitch.Enabled)
            Trace.TraceInformation(
                DateTime.Now.ToLongTimeString() + " " + DateTime.Now.Millisecond + " " +
                Environment.CurrentManagedThreadId +
                ": Successfully retrieved stream from " + _absoluteLocation);
#endif

        if (_contentType == Internal.ContentType.Empty)
        {
#if DEBUG
            if (SiteOfOriginContainer._traceSwitch.Enabled)
                Trace.TraceInformation(
                    DateTime.Now.ToLongTimeString() + " " + DateTime.Now.Millisecond + " " +
                    Environment.CurrentManagedThreadId +
                    ": SiteOfOriginPart: Setting _contentType");
#endif

            _contentType = WpfWebRequestHelper.GetContentType(response);
        }

        if (onlyNeedContentType) _cacheStream = responseStream;

        return responseStream;
    }
}