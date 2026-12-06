// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows;

public sealed class MediaScriptCommandRoutedEventArgs : RoutedEventArgs
{
    internal
        MediaScriptCommandRoutedEventArgs(
            RoutedEvent routedEvent,
            object sender,
            string parameterType,
            string parameterValue
        ) : base(routedEvent, sender)
    {
        ArgumentNullException.ThrowIfNull(parameterType);

        ArgumentNullException.ThrowIfNull(parameterValue);

        ParameterType = parameterType;
        ParameterValue = parameterValue;
    }

    public string ParameterType { get; }

    public string ParameterValue { get; }
}

// namespace System.Windows