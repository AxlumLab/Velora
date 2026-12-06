// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Threading;

public sealed class DispatcherUnhandledExceptionEventArgs : DispatcherEventArgs
{
    private bool _handled;

    // Initialize a new event argument.
    internal DispatcherUnhandledExceptionEventArgs(Dispatcher dispatcher)
        : base(dispatcher)
    {
    }


    public Exception Exception { get; private set; }

    public bool Handled
    {
        get => _handled;
        set
        {
            // Only allow to be set true.
            if (value) _handled = value;
        }
    }


    internal void Initialize(Exception exception, bool handled)
    {
        Debug.Assert(exception != null);
        Exception = exception;
        _handled = handled;
    }
}

public delegate void DispatcherUnhandledExceptionEventHandler(object sender, DispatcherUnhandledExceptionEventArgs e);