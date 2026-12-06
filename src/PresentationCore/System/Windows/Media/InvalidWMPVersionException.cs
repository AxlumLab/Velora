// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.Serialization;

namespace System.Windows.Media;

[Serializable]
public class InvalidWmpVersionException : SystemException
{
    public InvalidWmpVersionException()
    {
    }

    public InvalidWmpVersionException(string message) : base(message)
    {
    }


#pragma warning disable SYSLIB0051 // Type or member is obsolete
    protected InvalidWmpVersionException(SerializationInfo info, StreamingContext context) : base(info, context)
    {
    }
#pragma warning restore SYSLIB0051 // Type or member is obsolete

    public InvalidWmpVersionException(string message, Exception innerException) : base(message, innerException)
    {
    }
}