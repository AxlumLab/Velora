// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Threading;

public struct DispatcherPriorityAwaitable
{
    internal DispatcherPriorityAwaitable(Dispatcher dispatcher, DispatcherPriority priority)
    {
        _dispatcher = dispatcher;
        _priority = priority;
    }

    public DispatcherPriorityAwaiter GetAwaiter()
    {
        return new DispatcherPriorityAwaiter(_dispatcher, _priority);
    }

    private readonly Dispatcher _dispatcher;
    private readonly DispatcherPriority _priority;
}