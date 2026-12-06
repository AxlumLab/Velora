// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

namespace System.Windows.Media;

public sealed class ExceptionEventArgs : EventArgs
{
    internal ExceptionEventArgs(Exception errorException)
    {
        ArgumentNullException.ThrowIfNull(errorException);

        ErrorException = errorException;
    }

    public Exception ErrorException { get; }
}

public sealed class MediaScriptCommandEventArgs : EventArgs
{
    internal
        MediaScriptCommandEventArgs(
            string parameterType,
            string parameterValue
        )
    {
        ArgumentNullException.ThrowIfNull(parameterType);

        ArgumentNullException.ThrowIfNull(parameterValue);

        ParameterType = parameterType;
        ParameterValue = parameterValue;
    }

    public string ParameterType { get; }

    public string ParameterValue { get; }
}