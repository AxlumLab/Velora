// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Threading;

internal class PriorityItem<T>
{
    public PriorityItem(T data)
    {
        Data = data;
    }

    public T Data { get; }

    public bool IsQueued => Chain != null;

    // Note: not used
    // public DispatcherPriority Priority { get { return _chain.Priority; } } // NOTE: should be Priority

    internal PriorityItem<T> SequentialPrev { get; set; }

    internal PriorityItem<T> SequentialNext { get; set; }

    internal PriorityChain<T> Chain { get; set; }

    internal PriorityItem<T> PriorityPrev { get; set; }

    internal PriorityItem<T> PriorityNext { get; set; }
}