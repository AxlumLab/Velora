// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.Serialization;

namespace System.Windows.Controls;

[Serializable]
public class PrintDialogException : Exception
{
    public
        PrintDialogException(
        )
    {
    }

    public
        PrintDialogException(
            string message
        )
        : base(message)
    {
    }

    public
        PrintDialogException(
            string message,
            Exception innerException
        )
        : base(message, innerException)
    {
    }
#pragma warning disable SYSLIB0051 // Type or member is obsolete
    protected
        PrintDialogException(
            SerializationInfo info,
            StreamingContext context
        )
        : base(info, context)
    {
    }
#pragma warning restore SYSLIB0051 // Type or member is obsolete
}