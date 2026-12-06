// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Threading;

public sealed class DispatcherHookEventArgs : EventArgs
{
    public DispatcherHookEventArgs(DispatcherOperation operation)
    {
        Operation = operation;
    }

    public Dispatcher Dispatcher => Operation?.Dispatcher;

    public DispatcherOperation Operation { get; }
}

public delegate void DispatcherHookEventHandler(object sender, DispatcherHookEventArgs e);