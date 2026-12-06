// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Threading;

public sealed class DispatcherUnhandledExceptionFilterEventArgs : DispatcherEventArgs
{
    private bool _requestCatch;

    // Initialize a new event argument.
    internal DispatcherUnhandledExceptionFilterEventArgs(Dispatcher dispatcher)
        : base(dispatcher)
    {
    }


    public Exception Exception { get; private set; }

    public bool RequestCatch
    {
        get => _requestCatch;
        set
        {
            // Only allow to be set false.
            if (!value) _requestCatch = value;
        }
    }


    internal void Initialize(Exception exception, bool requestCatch)
    {
        Debug.Assert(exception != null);
        Exception = exception;
        _requestCatch = requestCatch;
    }
}

public delegate void DispatcherUnhandledExceptionFilterEventHandler(object sender,
    DispatcherUnhandledExceptionFilterEventArgs e);