// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Defines the ValueUnavailableException, thrown when a value requested
//              by a validation rule is not available.
//

using System.Runtime.Serialization;

namespace System.Windows.Data;

[Serializable]
public class ValueUnavailableException : SystemException
{
    public ValueUnavailableException()
    {
    }

    public ValueUnavailableException(string message) : base(message)
    {
    }

    public ValueUnavailableException(string message, Exception innerException) : base(message, innerException)
    {
    }
#pragma warning disable SYSLIB0051 // Type or member is obsolete
    protected ValueUnavailableException(SerializationInfo info,
        StreamingContext context) : base(info, context)
    {
    }
#pragma warning restore SYSLIB0051 // Type or member is obsolete
}