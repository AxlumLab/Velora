// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows;

public sealed class ExceptionRoutedEventArgs : RoutedEventArgs
{
    internal
        ExceptionRoutedEventArgs(
            RoutedEvent routedEvent,
            object sender,
            Exception errorException
        ) : base(routedEvent, sender)
    {
        ArgumentNullException.ThrowIfNull(errorException);

        ErrorException = errorException;
    }

    public Exception ErrorException { get; }
}

// namespace System.Windows