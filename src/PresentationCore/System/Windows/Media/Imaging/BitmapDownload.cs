// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.ComponentModel;
using System.IO;
using System.Net;
using System.Net.Cache;
using System.Text;
using System.Threading;
using System.Windows.Threading;
using Microsoft.Win32.SafeHandles;
using MS.Internal;
using MS.Win32;

namespace System.Windows.Media.Imaging;

internal class QueueEntry
{
    internal long contentLength;
    internal string contentType;
    internal List<WeakReference> decoders;
    internal Stream inputStream;
    internal Uri inputUri;
    internal int lastPercent;
    internal Stream outputStream;
    internal byte[] readBuffer;
    internal string streamPath;
    internal WebRequest webRequest;
}

internal static class BitmapDownload
{
    private const int READ_SIZE = 1024;


    internal static AutoResetEvent _waitEvent = new(false);

    internal static Queue _workQueue;

    internal static Hashtable _uriTable;

    internal static AsyncCallback _readCallback;

    internal static AsyncCallback _responseCallback;

    private static readonly Thread _thread;

    private static readonly object _syncLock;

    static BitmapDownload()
    {
        _waitEvent = new AutoResetEvent(false);

        _workQueue = Queue.Synchronized(new Queue());

        _uriTable = Hashtable.Synchronized(new Hashtable());

        _readCallback = ReadCallback;

        _responseCallback = ResponseCallback;

        _thread = new Thread(DownloadThreadProc);

        _syncLock = new object();
    }

    internal static void BeginDownload(
        BitmapDecoder decoder,
        Uri uri,
        RequestCachePolicy uriCachePolicy,
        Stream stream
    )
    {
        if (uri != null && uri.IsAbsoluteUri)
        {
            var xpsOrigin = decoder != null ? decoder._xpsPackageOrigin : XpsLoadingContext.ActivePackageUri;

            // Security: When loading XPS content, block image URIs that escape
            // the current package to prevent SSRF. Check before any side effects
            // (thread start, temp file creation, URI table insertion).
            // Uses the decoder's stored origin to handle deferred loading on
            // the dedicated download thread where AsyncLocal doesn't flow.
            if (!XpsLoadingContext.IsUriAllowedAgainstPackage(xpsOrigin, uri))
                throw new FileFormatException(SR.Resource_XpsPackageBoundaryViolation);
        }

        lock (_syncLock)
        {
            if (!_thread.IsAlive)
            {
                _thread.IsBackground = true;
                _thread.Start();
            }
        }

        QueueEntry entry;

        // If there is already a download for this uri, just add the decoder to the list
        if (uri != null)
            lock (_syncLock)
            {
                if (_uriTable[uri] != null)
                {
                    entry = (QueueEntry)_uriTable[uri];
                    entry.decoders.Add(new WeakReference(decoder));

                    return;
                }
            }

        entry = new QueueEntry
        {
            decoders = new List<WeakReference>()
        };

        lock (_syncLock)
        {
            entry.decoders.Add(new WeakReference(decoder));
        }

        entry.inputUri = uri;
        entry.inputStream = stream;

        var cacheFolder = WinInet.InternetCacheFolder.LocalPath;
        var passed = false;

        // Get the file path 
        StringBuilder tmpFileName = new(NativeMethods.MAX_PATH);
        UnsafeNativeMethods.GetTempFileName(cacheFolder, "WPF", 0, tmpFileName);

        try
        {
            var pathToUse = tmpFileName.ToString();
            SafeFileHandle fileHandle = UnsafeNativeMethods.CreateFile(
                pathToUse,
                NativeMethods.GENERIC_READ | NativeMethods.GENERIC_WRITE,
                0,
                null,
                NativeMethods.CREATE_ALWAYS,
                NativeMethods.FILE_ATTRIBUTE_TEMPORARY | NativeMethods.FILE_FLAG_DELETE_ON_CLOSE,
                IntPtr.Zero
            );

            if (fileHandle.IsInvalid) throw new Win32Exception();

            entry.outputStream = new FileStream(fileHandle, FileAccess.ReadWrite);
            entry.streamPath = pathToUse;
            passed = true;
        }
        catch (Exception e)
        {
            if (CriticalExceptions.IsCriticalException(e)) throw;
        }

        if (!passed) throw new IOException(SR.Image_CannotCreateTempFile);

        entry.readBuffer = new byte[READ_SIZE];
        entry.contentLength = -1;
        entry.contentType = string.Empty;
        entry.lastPercent = 0;

        // Add the entry to the table if we know the uri
        if (uri != null)
            lock (_syncLock)
            {
                _uriTable[uri] = entry;
            }

        if (stream == null)
        {
            entry.webRequest = WpfWebRequestHelper.CreateRequest(uri);
            if (uriCachePolicy != null) entry.webRequest.CachePolicy = uriCachePolicy;

            entry.webRequest.BeginGetResponse(_responseCallback, entry);
        }
        else
        {
            _workQueue.Enqueue(entry);
            // Signal
            _waitEvent.Set();
        }
    }

    internal static void DownloadThreadProc()
    {
        var workQueue = _workQueue;
        for (;;)
        {
            _waitEvent.WaitOne();

            while (workQueue.Count != 0)
            {
                var entry = (QueueEntry)workQueue.Dequeue();

                // Catch all exceptions and marshal them to the correct thread
                try
                {
                    entry.inputStream.BeginRead(
                        entry.readBuffer,
                        0,
                        READ_SIZE,
                        _readCallback,
                        entry
                    );
                }
                catch (Exception e)
                {
                    MarshalException(entry, e);
                }
                finally
                {
                    //
                    // This method never exits, and 'entry' is _not_ scoped
                    // to the while loop, so if we don't null entry out it will
                    // be rooted while _waitEvent.WaitOne() blocks.
                    //
                    entry = null;
                }
            }
        }
    }

    private static void ResponseCallback(IAsyncResult result)
    {
        var entry = (QueueEntry)result.AsyncState;

        // Catch all exceptions and marshal them to the correct thread
        try
        {
            var response = WpfWebRequestHelper.EndGetResponse(entry.webRequest, result);
            entry.inputStream = response.GetResponseStream();
            entry.contentLength = response.ContentLength;
            entry.contentType = response.ContentType;
            entry.webRequest = null; // GC the WebRequest
            _workQueue.Enqueue(entry);

            // Signal
            _waitEvent.Set();
        }
        catch (Exception e)
        {
            MarshalException(entry, e);
        }
    }

    private static void ReadCallback(IAsyncResult result)
    {
        var entry = (QueueEntry)result.AsyncState;
        var bytesRead = 0;

        try
        {
            bytesRead = entry.inputStream.EndRead(result);
        }
        catch (Exception e)
        {
            MarshalException(entry, e);
        }

        if (bytesRead == 0)
        {
            //
            // We're done reading from the input stream.
            //
            entry.inputStream.Close();
            entry.inputStream = null;

            //
            // We're done writing to the output stream. Make sure everything
            // is written to disk.
            //
            entry.outputStream.Flush();
            entry.outputStream.Seek(0, SeekOrigin.Begin);


            lock (_syncLock)
            {
                // Fire download progress & completion event for each decoder
                foreach (var decoderReference in entry.decoders)
                    if (decoderReference.Target is LateBoundBitmapDecoder decoder)
                    {
                        //
                        // Marshal events to UI thread
                        //
                        MarshalEvents(
                            decoder,
                            decoder.ProgressCallback,
                            100
                        );

                        MarshalEvents(
                            decoder,
                            decoder.DownloadCallback,
                            entry.outputStream
                        );
                    }
            }

            // Delete entry from uri table
            if (entry.inputUri != null)
                lock (_syncLock)
                {
                    _uriTable[entry.inputUri] = null;
                }
        }
        else
        {
            entry.outputStream.Write(entry.readBuffer, 0, bytesRead);

            if (entry.contentLength > 0)
            {
                var percentComplete = (int)Math.Floor(100.0 * entry.outputStream.Length / entry.contentLength);

                // Only raise if percentage went up by ~1% (ie value changed).
                if (percentComplete != entry.lastPercent)
                {
                    // Update last value
                    entry.lastPercent = percentComplete;

                    lock (_syncLock)
                    {
                        // Fire download progress event for each decoder
                        foreach (var decoderReference in entry.decoders)
                            if (decoderReference.Target is LateBoundBitmapDecoder decoder)
                                //
                                // Marshal events to UI thread
                                //
                                MarshalEvents(
                                    decoder,
                                    decoder.ProgressCallback,
                                    percentComplete
                                );
                    }
                }
            }

            _workQueue.Enqueue(entry);
            _waitEvent.Set();
        }
    }

    private static void MarshalEvents(
        LateBoundBitmapDecoder decoder,
        DispatcherOperationCallback doc,
        object arg
    )
    {
        var dispatcher = decoder.Dispatcher;
        if (dispatcher != null)
            dispatcher.BeginInvoke(DispatcherPriority.Normal, doc, arg);
        else
            // Decoder seems to be thread free. This is probably bad
            Debug.Assert(false);
    }

    private static void MarshalException(
        QueueEntry entry,
        Exception e
    )
    {
        lock (_syncLock)
        {
            // Fire download completion event for each decoder
            foreach (var decoderReference in entry.decoders)
                if (decoderReference.Target is LateBoundBitmapDecoder decoder)
                    MarshalEvents(
                        decoder,
                        decoder.ExceptionCallback,
                        e
                    );

            if (entry.inputUri != null)
                lock (_syncLock)
                {
                    _uriTable[entry.inputUri] = null;
                }
        }
    }
}