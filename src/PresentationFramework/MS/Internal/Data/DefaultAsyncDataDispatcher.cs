// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Default async scheduler for data operations.
//

using System.Collections;
using System.Threading;
using System;
using SR = System.Windows.SR;

namespace MS.Internal.Data;

internal class DefaultAsyncDataDispatcher : IAsyncDataDispatcher
{
    private readonly ArrayList _list = new();

    void IAsyncDataDispatcher.AddRequest(AsyncDataRequest request)
    {
        lock (_list.SyncRoot)
        {
            _list.Add(request);
        }

        ThreadPool.QueueUserWorkItem(ProcessRequest, request);
    }

    void IAsyncDataDispatcher.CancelAllRequests()
    {
        lock (_list.SyncRoot)
        {
            for (var i = 0; i < _list.Count; ++i)
            {
                var request = (AsyncDataRequest)_list[i];
                request.Cancel();
            }

            _list.Clear();
        }
    }


    // Run a single request.  This method gets scheduled on a worker thread
    // from the process ThreadPool.
    private void ProcessRequest(object o)
    {
        var request = (AsyncDataRequest)o;

        // PreSharp complains about catching NullReference (and other) exceptions.
        // In this case, these are precisely the ones we want to catch the most,
        // so that a failure on a worker thread doesn't affect the main thread.

        // run the request - this may take a while
        try
        {
            request.Complete(request.DoWork());
        }

        // Catch all exceptions.  There is no app code on the stack,
        // so the exception isn't actionable by the app.
        // Yet we don't want to crash the app.
        catch (Exception ex)
        {
            if (CriticalExceptions.IsCriticalApplicationException(ex))
                throw;

            request.Fail(ex);
        }
        catch // non CLS compliant exception
        {
            request.Fail(
                new InvalidOperationException(SR.Format(SR.NonCLSException, "processing an async data request")));
        }

        // remove the request from the list
        lock (_list.SyncRoot)
        {
            _list.Remove(request);
        }
    }
}