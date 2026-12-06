// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.IO;
using System.Threading;
using System.Windows.Threading;

//
// Description:
//      Implements the PageContentAsyncResult
//

namespace System.Windows.Documents;

internal sealed class PageContentAsyncResult : IAsyncResult
{
    private readonly Uri _baseUri;
    private readonly AsyncCallback _callback;
    private readonly FixedPage _child;
    private readonly Uri _source;
    private Dispatcher _dispatcher;
    private DispatcherOperation _dispatcherOperation;
    private GetPageStatus _getpageStatus;
    private Stream _pendingStream;
    private FixedPage _result;

    internal PageContentAsyncResult(AsyncCallback callback, object state, Dispatcher dispatcher, Uri baseUri,
        Uri source, FixedPage child)
    {
        _dispatcher = dispatcher;
        IsCompleted = false;
        CompletedSynchronously = false;
        _callback = callback;
        AsyncState = state;
        _getpageStatus = GetPageStatus.Loading;
        _child = child;
        _baseUri = baseUri;
        Debug.Assert(source == null || source.IsAbsoluteUri);
        _source = source;
    }


    internal Exception Exception { get; private set; }

    internal bool IsCancelled => _getpageStatus == GetPageStatus.Cancelled;

    internal DispatcherOperation DispatcherOperation
    {
        set => _dispatcherOperation = value;
    }

    internal FixedPage Result => _result;


    public object AsyncState { get; }

    public WaitHandle AsyncWaitHandle
    {
        get
        {
            Debug.Assert(false);
            return null;
        }
    }

    public bool CompletedSynchronously { get; private set; }

    public bool IsCompleted { get; private set; }


    internal object Dispatch(object arg)
    {
        if (Exception != null)
            // force finish if there was any exception
            _getpageStatus = GetPageStatus.Finished;
        switch (_getpageStatus)
        {
            case GetPageStatus.Loading:
                try
                {
                    if (_child != null)
                    {
                        CompletedSynchronously = true;
                        _result = _child;
                        _getpageStatus = GetPageStatus.Finished;
                        goto case GetPageStatus.Finished;
                    }

                    //
                    // Note if _source == null, exception will 
                    // be thrown.
                    //
                    PageContent._LoadPageImpl(_baseUri, _source, out _result, out var responseStream);

                    if (_result == null || _result.IsInitialized)
                    {
                        responseStream.Close();
                    }
                    else
                    {
                        _pendingStream = responseStream;
                        _result.Initialized += _OnPaserFinished;
                    }

                    _getpageStatus = GetPageStatus.Finished;
                }

                catch (ApplicationException e)
                {
                    Exception = e;
                }
                catch (FileFormatException e)
                {
                    Exception = e;
                }

                goto case GetPageStatus.Finished;

            case GetPageStatus.Cancelled:
                // do nothing
                goto case GetPageStatus.Finished;

            case GetPageStatus.Finished:
                IsCompleted = true;
                if (_callback != null) _callback(this);
                break;
        }

        return null;
    }

    internal void Cancel()
    {
        _getpageStatus = GetPageStatus.Cancelled;
        // Need to cancel loader
    }

    internal void Wait()
    {
        _dispatcherOperation.Wait();
    }


    private void _OnPaserFinished(object sender, EventArgs args)
    {
        _pendingStream?.Close();
        _pendingStream = null;
    }

    internal enum GetPageStatus
    {
        Loading,
        Cancelled,
        Finished
    }
}