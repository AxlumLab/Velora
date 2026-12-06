// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//      Contains EventArg types raised to communicate BindingFailed events.

using System.Windows.Data;

namespace System.Windows.Diagnostics;

public class BindingFailedEventArgs : EventArgs
{
    internal BindingFailedEventArgs(TraceEventType eventType, int code, string message, BindingExpressionBase binding,
        params object[] parameters)
    {
        EventType = eventType;
        Code = code;
        Message = message ?? string.Empty;
        Binding = binding;
        Parameters = parameters ?? [];
    }

    public TraceEventType EventType { get; }

    public int Code { get; }

    public string Message { get; }

    public BindingExpressionBase Binding { get; }

    public object[] Parameters { get; }
}