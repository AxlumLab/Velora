// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#if DEBUG
#define TRACE
#endif
//
//
// Description:
// Downloader for downloading resources from the Internet in byte ranges using .NET
//  web requests. This class is used by ByteWrapper (unmanaged code) to make additional
//  web requests other than through WININET

using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Cache;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;
using MS.Internal.AppModel;
// For Win32Exception
// For RequestCachePolicy
// For Marshal
// For Mutex

namespace MS.Internal.IO.Packaging;

internal class ByteRangeDownloader : IDisposable
{
    private const int WriteBufferSize = 4096; // Buffer size for writing out to the temp file
    private const int TimeOut = 5000;
    private const int Offset_Index = 0;
    private const int Length_Index = 1;

    private const string ByteRangeUnit = "BYTES ";

    private const string ContentRangeHeader = "Content-Range";

    //  the requested bytes are available
    private readonly Mutex
        _fileMutex; // object controlling synchronization on the temp file - if this is null, we own the stream

    private readonly object _syncObject = new();

    private byte[] _buffer; // Buffer used for writing out the downloaded bytes to temp file

    private ArrayList _byteRangesAvailable = new(2); // byte ranges that are downloaded
    private int[,] _byteRangesInProgress;
    private RequestCachePolicy _cachePolicy;
    private CookieContainer _cookieContainer = new(1);
    private ICredentials _credentials;
    private bool _disposed;
    private bool _erroredOut;
    private Exception _erroredOutException;

    private SafeWaitHandle _eventHandle; // event handle which needs to be raised to inform the caller that


    private bool _firstRequestMade;

    private IWebProxy _proxy;

    private Uri _requestedUri; // url to be downloaded
    private ArrayList _requestsOnWait; // List of byte ranges requested need to be processed
    private Stream _tempFileStream; // stream to write to

    private HttpWebRequest _webRequest;


    internal ByteRangeDownloader(Uri requestedUri, string tempFileName, SafeWaitHandle eventHandle)
        : this(requestedUri, eventHandle)
    {
        ArgumentNullException.ThrowIfNull(tempFileName);

        if (tempFileName.Length <= 0) throw new ArgumentException(SR.InvalidTempFileName, nameof(tempFileName));

        _tempFileStream = File.Open(tempFileName, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite);
    }

    internal ByteRangeDownloader(Uri requestedUri, Stream tempStream, SafeWaitHandle eventHandle, Mutex fileMutex)
        : this(requestedUri, eventHandle)
    {
        Debug.Assert(fileMutex != null, "FileMutex must be a valid mutex");
        Debug.Assert(tempStream != null, "ByteRangeDownloader requires a stream to write to");
        _tempFileStream = tempStream;
        _fileMutex = fileMutex;
    }

    private ByteRangeDownloader(Uri requestedUri, SafeWaitHandle eventHandle)
    {
        ArgumentNullException.ThrowIfNull(requestedUri);

        // Ensure uri is correct scheme (http or https) Do case-sensitive comparison since Uri.Scheme contract is to return in lower case only.
        if (!string.Equals(requestedUri.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal) &&
            !string.Equals(requestedUri.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal))
            throw new ArgumentException(SR.InvalidScheme, nameof(requestedUri));

        ArgumentNullException.ThrowIfNull(eventHandle);

        if (eventHandle.IsInvalid || eventHandle.IsClosed)
            throw new ArgumentException(SR.InvalidEventHandle, nameof(eventHandle));

        _requestedUri = requestedUri;
        _eventHandle = eventHandle;
    }


    internal IWebProxy Proxy
    {
        set
        {
            CheckDisposed();
            ArgumentNullException.ThrowIfNull(value);

            if (!_firstRequestMade)
                _proxy = value;
            else // Once first request is made it cannot change
                throw new InvalidOperationException(SR.RequestAlreadyStarted);
        }
    }

    internal ICredentials Credentials
    {
        set
        {
            CheckDisposed();
            _credentials = value;
        }
    }

    internal RequestCachePolicy CachePolicy
    {
        set
        {
            CheckDisposed();
            if (!_firstRequestMade)
                _cachePolicy = value;
            else // Once first request is made it cannot cahnge
                throw new InvalidOperationException(SR.RequestAlreadyStarted);
        }
    }

    internal Mutex FileMutex
    {
        get
        {
            CheckDisposed();
            return _fileMutex;
        }
    }

    internal bool ErroredOut
    {
        get
        {
            CheckDisposed();

            lock (_syncObject)
            {
                return _erroredOut;
            }
        }
    }


    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this); // not strictly necessary, but if we ever have a subclass with a finalizer, this will be more efficient
    }

    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
            lock (_syncObject)
            {
                if (!_disposed)
                    try
                    {
                        // if there is no mutex, then we own the stream and we should close it
                        if (FileMutex == null && _tempFileStream != null) _tempFileStream.Close();
                    }
                    finally
                    {
                        _requestedUri = null;
                        _byteRangesInProgress = null;
                        _requestsOnWait = null;
                        _byteRangesAvailable = null;
                        _tempFileStream = null;
                        _eventHandle = null;
                        _proxy = null;
                        _credentials = null;
                        _cachePolicy = null;
                        _disposed = true;
                    }
            }
    }


    internal int[,] GetDownloadedByteRanges()
    {
        int[,] byteRanges = null;

        // The worker thread will never call dispose nor this method; no need lock
        CheckDisposed();

        lock (_syncObject)
        {
            CheckErroredOutCondition();

            var rangeCount = _byteRangesAvailable.Count / 2;

            // The worker thread will update the bytes downloaded; need to lock
            byteRanges = new int[rangeCount, 2];
            for (var i = 0; i < rangeCount; ++i)
            {
                byteRanges[i, Offset_Index] = (int)_byteRangesAvailable[i * 2 + Offset_Index];
                byteRanges[i, Length_Index] = (int)_byteRangesAvailable[i * 2 + Length_Index];
            }

            _byteRangesAvailable.Clear();
        }

        return byteRanges;
    }

    internal void RequestByteRanges(int[,] byteRanges)
    {
        // The worker thread will never call dispose nor this method; no need to lock
        CheckDisposed();

        ArgumentNullException.ThrowIfNull(byteRanges);

        CheckTwoDimensionalByteRanges(byteRanges);

        // When multiple byte ranges are requested through one HttpWebRequest, the current HttpWebResponse
        // returns a stream with headers which has to be manually parsed. At this point, we decided to
        // make only one byte range request at a time

        // At this point, none of the callers of this class will make more than one range
        //  So, we will assert if more than one byte range request is made
        Debug.Assert(byteRanges.GetLength(0) == 1, "We don't support a request with multiple byte ranges");

        _firstRequestMade = true;

        // If there is no request in progress, start the request process; otherwise put it in the wait queue
        lock (_syncObject)
        {
            CheckErroredOutCondition();

            // _byteRangeInprogress can be cleared out from the worker thread and this method can be called
            //  from the caller thread; need to lock
            if (_byteRangesInProgress == null)
            {
                _webRequest = CreateHttpWebRequest(byteRanges);
                _byteRangesInProgress = byteRanges;
                _webRequest.BeginGetResponse(ResponseCallback, this);
            }
            else // cannot make request yet, put the request in the wait queue
            {
                // Lazy Init
                // there are currently only ever two of these (one pair)
                // so optimize
                _requestsOnWait ??= new ArrayList(2);

                for (var i = 0; i < byteRanges.GetLength(0); ++i)
                {
                    // Add requests to the wait queue
                    _requestsOnWait.Add(byteRanges[i, Offset_Index]);
                    _requestsOnWait.Add(byteRanges[i, Length_Index]);
                }
            }
        }
    }

    internal static int[,] ConvertByteRanges(int[] inByteRanges)
    {
        CheckOneDimensionalByteRanges(inByteRanges);

        var outByteRanges = new int[inByteRanges.Length / 2, 2];

        for (int i = 0, j = 0; i < inByteRanges.Length; ++i, ++j)
        {
            outByteRanges[j, Offset_Index] = inByteRanges[i];
            outByteRanges[j, Length_Index] = inByteRanges[i + 1];

            ++i;
        }

        return outByteRanges;
    }

    internal static int[] ConvertByteRanges(int[,] inByteRanges)
    {
        // Normallly we will check the input from the caller
        //  but in our scenario, the two dimensional array is always generated by ByteRangeDownloader
        //  No need to check
#if DEBUG
        CheckTwoDimensionalByteRanges(inByteRanges);
#endif

        var outByteRanges = new int[inByteRanges.Length];

        for (int i = 0, j = 0; i < inByteRanges.GetLength(0); ++i, ++j)
        {
            outByteRanges[j] = inByteRanges[i, Offset_Index];
            outByteRanges[++j] = inByteRanges[i, Length_Index];
        }

        return outByteRanges;
    }


    private void CheckDisposed()
    {
        if (_disposed) throw new ObjectDisposedException(null, SR.ByteRangeDownloaderDisposed);
    }

    private void CheckErroredOutCondition()
    {
        if (_erroredOut) throw new InvalidOperationException(SR.ByteRangeDownloaderErroredOut, _erroredOutException);
    }

    private HttpWebRequest CreateHttpWebRequest(int[,] byteRanges)
    {
        HttpWebRequest request;

        // Create the request object
        request = (HttpWebRequest)WpfWebRequestHelper.CreateRequest(_requestedUri);
        request.ProtocolVersion = HttpVersion.Version11;
        request.Method = "GET";

        // Set the Proxy to Empty one; If we don't set this to empty one, it will try to find one for us
        //  and ends up triggering JScript in another assembly. This will throw PolicyException since the JScript
        //  dll doesn't have execution right. This is a bug in CLR; supposed to be fixed later
        // Future work: Need to keep consistent HTTP stack with the WININET one (e.g. authentication, proxy, cookies)
        //            IWebProxy emptyProxy = GlobalProxySelection.GetEmptyWebProxy();
        //            request.Proxy = emptyProxy;

        request.Proxy = _proxy;

        // Security: Only attach credentials after zone-policy check when using
        // default (NTLM/Negotiate) credentials. Explicit credentials provided
        // by the caller are passed through unchanged.
        if (_credentials != null
            && ReferenceEquals(_credentials, CredentialCache.DefaultCredentials))
        {
            if (DefaultCredentialsZonePolicy.ShouldSendDefaultCredentials(_requestedUri))
                request.Credentials = _credentials;
            // else: skip — do not send default credentials to untrusted zones
        }
        else
        {
            request.Credentials = _credentials;
        }

        request.CachePolicy = _cachePolicy;

        // Add byte ranges (to header)
        for (var i = 0; i < byteRanges.GetLength(0); ++i)
            request.AddRange(byteRanges[i, Offset_Index],
                byteRanges[i, Offset_Index] + byteRanges[i, Length_Index] - 1);

        return request;
    }

    private void RaiseEvent(bool throwExceptionOnError)
    {
        if (_eventHandle != null && !_eventHandle.IsInvalid && !_eventHandle.IsClosed)
            if (Win32.UnsafeNativeMethods.SetEvent(_eventHandle) == 0)
                if (throwExceptionOnError)
                    throw new Win32Exception(Marshal.GetLastWin32Error());
    }

    private void ResponseCallback(IAsyncResult ar)
    {
        HttpWebResponse webResponse = null;

        lock (_syncObject)
        {
            try
            {
                if (_disposed) return;

                // The caller thread can dispose this class and the worker thread need to check the disposed
                //  condition; need to lock
                // If disposed, there is nothing to handle
                webResponse = (HttpWebResponse)WpfWebRequestHelper.EndGetResponse(_webRequest, ar);

                // If it is not partial content, no need to look further
                if (webResponse.StatusCode == HttpStatusCode.PartialContent)
                {
                    //
                    // Check for few conditions
                    //

                    // Get the header and make sure that it was indeed the byte range response
                    var beginOffset = _byteRangesInProgress[0, Offset_Index];
                    var endOffset = beginOffset + _byteRangesInProgress[0, Length_Index] - 1;

                    // HttpWebRequest in the current CLR does not allow multiple byte range requests.
                    // At this point, none of the callers of this class will make more than one range at a time
                    //  So, we should not receive any response with more than one range returned

                    // When multiple byte ranges requests are support in HttpWebRequest eventually,
                    // there is a question on how to handle multipart response (Content-Type=multipart/byteranges)

                    // At this point we only need to handle one byte range response (Content-Range header) only
                    // Request was successful
                    // Note: endOffset could be trimmed offset in the case where the response didn't
                    //  satisfy the entire request
                    if (CheckContentRange(webResponse.Headers, beginOffset, ref endOffset))
                    {
                        // Write out the bytes to the temp file
                        if (WriteByteRange(webResponse, beginOffset, endOffset - beginOffset + 1))
                        {
                            // The range is downloaded successfully; add it to the list
                            _byteRangesAvailable.Add(beginOffset);
                            _byteRangesAvailable.Add(endOffset - beginOffset + 1);
                        }
                        else
                        {
                            _erroredOut = true;
                        }
                    }
                    else
                    {
                        _erroredOut = true;
                        _erroredOutException = new NotSupportedException(SR.ByteRangeRequestIsNotSupported);
                    }
                }
                else
                {
                    _erroredOut = true;
                }
            }
            catch (Exception e) // catch (and re-throw) exceptions so we can inform the other thread
            {
                _erroredOut = true;
                _erroredOutException = e;

                throw;
            }
            catch // catch (and re-throw) all kinds of exceptions so we can inform the other thread
            {
                // inform other thread of error condition
                _erroredOut = true;
                _erroredOutException = null;

                throw;
            }
            finally
            {
                webResponse?.Close();

                // bytes requested are downloaded or errored out
                //  inform the caller that these ranges are available
                RaiseEvent(!_erroredOut);
            }

            // If we haven't errored out already, process the next batch
            if (!_erroredOut) ProcessWaitQueue();
        }
    }

    private bool Write(Stream s, int offset, int length)
    {
        int readBytes;

        // Process the data chunk at a time (Size of the data that can be processed one time is WriteBufferSize)
        _tempFileStream.Seek(offset, SeekOrigin.Begin);
        while (length > 0)
        {
            // Read in the data into the buffer
            readBytes = s.Read(_buffer, 0, WriteBufferSize);
            if (readBytes == 0)
                break;

            // Write it out
            _tempFileStream.Write(_buffer, 0, readBytes);
            length -= readBytes;
        }

        if (length != 0)
            return false;

        _tempFileStream.Flush();
        return true;
    }

    private bool WriteByteRange(HttpWebResponse response, int offset, int length)
    {
        var result = false;

        // Get the downloaded stream
        using (var s = response.GetResponseStream())
        {
            _buffer ??= new byte[WriteBufferSize];

            // mutex available?
            if (_fileMutex != null)
                // use it
                try
                {
                    // block until temp file is available
                    _fileMutex.WaitOne();
                    lock (PackagingUtilities.IsolatedStorageFileLock)
                    {
                        result = Write(s, offset, length);
                    }
                }
                finally
                {
                    _fileMutex.ReleaseMutex();
                }
            else
                result = Write(s, offset, length);
        }

        return result;
    }

    private void ProcessWaitQueue()
    {
        // There is other requests waiting in the queue; Process those
        if (_requestsOnWait != null && _requestsOnWait.Count > 0)
        {
            // _byteRangesInProgress is already allocated and can be reused
            _byteRangesInProgress[0, Offset_Index] = (int)_requestsOnWait[Offset_Index];
            _byteRangesInProgress[0, Length_Index] = (int)_requestsOnWait[Length_Index];
            _requestsOnWait.RemoveRange(0, 2);

            _webRequest = CreateHttpWebRequest(_byteRangesInProgress);
            _webRequest.BeginGetResponse(ResponseCallback, this);
        }
        else
        {
            // If there is nothing more to process in the wait queue, clear out
            //  _byteRangesInProgress so that subsequent byte range requests can be made
            _byteRangesInProgress = null;
        }
    }

    private static void CheckOneDimensionalByteRanges(int[] byteRanges)
    {
        // The byteRanges should never be less; perf optimization
        if (byteRanges.Length < 2 || byteRanges.Length % 2 != 0)
            throw new ArgumentException(SR.Format(SR.InvalidByteRanges, "byteRanges"));

        for (var i = 0; i < byteRanges.Length; i++)
        {
            if (byteRanges[i] < 0 || byteRanges[i + 1] <= 0)
                throw new ArgumentException(SR.Format(SR.InvalidByteRanges, "byteRanges"));
            i++;
        }
    }

    private static void CheckTwoDimensionalByteRanges(int[,] byteRanges)
    {
        if (byteRanges.GetLength(0) <= 0 || byteRanges.GetLength(1) != 2)
            throw new ArgumentException(SR.Format(SR.InvalidByteRanges, "byteRanges"));

        for (var i = 0; i < byteRanges.GetLength(0); ++i)
            if (byteRanges[i, Offset_Index] < 0 || byteRanges[i, Length_Index] <= 0)
                throw new ArgumentException(SR.Format(SR.InvalidByteRanges, "byteRanges"));
    }

    private static bool CheckContentRange(WebHeaderCollection responseHeaders, int beginOffset, ref int endOffset)
    {
        var contentRange = responseHeaders[ContentRangeHeader];

        // No Content-Range (condition #1)
        if (contentRange == null) return false;

        contentRange = contentRange.ToUpperInvariant();

        // No Content-Range (condition #1)
        if (contentRange.Length == 0
            || !contentRange.StartsWith(ByteRangeUnit, StringComparison.Ordinal))
            return false;

        // ContentRange: BYTES XXX-YYY/ZZZ
        var index = contentRange.IndexOf('-');

        if (index == -1) return false;

        // Get the first byte offset of the range (XXX)
        var firstByteOffset = int.Parse(contentRange.AsSpan(ByteRangeUnit.Length,
                index - ByteRangeUnit.Length),
            NumberStyles.None, NumberFormatInfo.InvariantInfo);

        var contentRangeSpan = contentRange.AsSpan(index + 1);
        // ContentRange: YYY/ZZZ
        index = contentRangeSpan.IndexOf('/');

        if (index == -1) return false;

        // Get the last byte offset of the range (YYY)
        var lastByteOffset = int.Parse(contentRangeSpan[..index], NumberStyles.None, NumberFormatInfo.InvariantInfo);

        // Get the instance length
        // ContentRange: ZZZ
        contentRangeSpan = contentRangeSpan[(index + 1)..];
        if (!contentRangeSpan.Equals("*", StringComparison.Ordinal))
            // Note: for firstByteOffset and lastByteOffset, we are using Int32.Parse to make sure Int32.Parse to throw
            //  if it is not an integer or the integer is bigger than Int32 since HttpWebRequest.AddRange
            //  only supports Int32
            //  Once HttpWebRequest.AddRange start supporting Int64 we should change it to Int64 and long
            int.Parse(contentRangeSpan, NumberStyles.None, NumberFormatInfo.InvariantInfo);

        // The response is considered to be successful if
        //  the last byte offset is greater than the first offset of the response
        //  and the response range satisfies some or all of the requested range
        //  However, we don't want to deal with the situation where the first byte of the response is not the beginning
        //  of the requested range
        var successful = firstByteOffset <= lastByteOffset
                         && beginOffset == firstByteOffset;

        // Check if the response didn't satisfy the end part of the requested range
        if (successful && lastByteOffset < endOffset) endOffset = lastByteOffset;

        return successful;
    }
}