// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.CompilerServices;

namespace System.Windows.Threading;

public struct DispatcherPriorityAwaiter : INotifyCompletion
{
    internal DispatcherPriorityAwaiter(Dispatcher dispatcher, DispatcherPriority priority)
    {
        _dispatcher = dispatcher;
        _priority = priority;
    }

    public bool IsCompleted => false;

    public void GetResult()
    {
    }

    public void OnCompleted(Action continuation)
    {
        if (_dispatcher == null) throw new InvalidOperationException(SR.DispatcherPriorityAwaiterInvalid);

        _dispatcher.InvokeAsync(continuation, _priority);
    }

    private readonly Dispatcher _dispatcher;
    private readonly DispatcherPriority _priority;
}