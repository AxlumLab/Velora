// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Threading;

public sealed class DispatcherHooks
{
    private readonly object _instanceLock = new();

    private EventHandler _dispatcherInactive;

    private DispatcherHookEventHandler _operationAborted;

    private DispatcherHookEventHandler _operationCompleted;

    private DispatcherHookEventHandler _operationPosted;

    private DispatcherHookEventHandler _operationPriorityChanged;

    private DispatcherHookEventHandler _operationStarted;

    // Only we can create these things.
    internal DispatcherHooks()
    {
    }

    public event EventHandler DispatcherInactive
    {
        add
        {
            lock (_instanceLock)
            {
                _dispatcherInactive += value;
            }
        }
        remove
        {
            lock (_instanceLock)
            {
                _dispatcherInactive -= value;
            }
        }
    }

    public event DispatcherHookEventHandler OperationPosted
    {
        add
        {
            lock (_instanceLock)
            {
                _operationPosted += value;
            }
        }
        remove
        {
            lock (_instanceLock)
            {
                _operationPosted -= value;
            }
        }
    }

    public event DispatcherHookEventHandler OperationStarted
    {
        add
        {
            lock (_instanceLock)
            {
                _operationStarted += value;
            }
        }
        remove
        {
            lock (_instanceLock)
            {
                _operationStarted -= value;
            }
        }
    }

    public event DispatcherHookEventHandler OperationCompleted
    {
        add
        {
            lock (_instanceLock)
            {
                _operationCompleted += value;
            }
        }
        remove
        {
            lock (_instanceLock)
            {
                _operationCompleted -= value;
            }
        }
    }

    public event DispatcherHookEventHandler OperationPriorityChanged
    {
        add
        {
            lock (_instanceLock)
            {
                _operationPriorityChanged += value;
            }
        }
        remove
        {
            lock (_instanceLock)
            {
                _operationPriorityChanged -= value;
            }
        }
    }

    public event DispatcherHookEventHandler OperationAborted
    {
        add
        {
            lock (_instanceLock)
            {
                _operationAborted += value;
            }
        }
        remove
        {
            lock (_instanceLock)
            {
                _operationAborted -= value;
            }
        }
    }

    internal void RaiseDispatcherInactive(Dispatcher dispatcher)
    {
        var dispatcherInactive = _dispatcherInactive;
        if (dispatcherInactive != null) dispatcherInactive(dispatcher, EventArgs.Empty);
    }

    internal void RaiseOperationPosted(Dispatcher dispatcher, DispatcherOperation operation)
    {
        var operationPosted = _operationPosted;

        if (operationPosted != null) operationPosted(dispatcher, new DispatcherHookEventArgs(operation));
    }

    internal void RaiseOperationStarted(Dispatcher dispatcher, DispatcherOperation operation)
    {
        var operationStarted = _operationStarted;

        if (operationStarted != null) operationStarted(dispatcher, new DispatcherHookEventArgs(operation));
    }

    internal void RaiseOperationCompleted(Dispatcher dispatcher, DispatcherOperation operation)
    {
        var operationCompleted = _operationCompleted;

        if (operationCompleted != null) operationCompleted(dispatcher, new DispatcherHookEventArgs(operation));
    }

    internal void RaiseOperationPriorityChanged(Dispatcher dispatcher, DispatcherOperation operation)
    {
        var operationPriorityChanged = _operationPriorityChanged;

        if (operationPriorityChanged != null)
            operationPriorityChanged(dispatcher, new DispatcherHookEventArgs(operation));
    }

    internal void RaiseOperationAborted(Dispatcher dispatcher, DispatcherOperation operation)
    {
        var operationAborted = _operationAborted;

        if (operationAborted != null) operationAborted(dispatcher, new DispatcherHookEventArgs(operation));
    }
}