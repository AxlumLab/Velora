// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Threading;

internal class PriorityChain<T>
{
    public PriorityChain(DispatcherPriority priority) // NOTE: should be Priority
    {
        Priority = priority;
    }

    public DispatcherPriority Priority { get; set; } // NOTE: should be Priority

    public int Count { get; set; }

    public PriorityItem<T> Head { get; set; }

    public PriorityItem<T> Tail { get; set; }
}