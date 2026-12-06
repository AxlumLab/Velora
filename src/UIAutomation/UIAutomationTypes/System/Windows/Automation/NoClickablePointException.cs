// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Exception indicating that a clickable point could not be found

using System.Runtime.Serialization;

namespace System.Windows.Automation;

[Serializable]
#if INTERNAL_COMPILE
internal class NoClickablePointException : Exception
#else
public class NoClickablePointException : Exception
#endif
{
    public NoClickablePointException()
    {
    }

    public NoClickablePointException(string message) : base(message)
    {
    }

    public NoClickablePointException(string message, Exception innerException) : base(message, innerException)
    {
    }

#pragma warning disable SYSLIB0051 // Type or member is obsolete
    protected NoClickablePointException(SerializationInfo info, StreamingContext context) : base(info, context)
    {
    }
#pragma warning restore SYSLIB0051 // Type or member is obsolete

#pragma warning disable CS0672 // Member overrides obsolete member
#pragma warning disable SYSLIB0051 // Type or member is obsolete
    public override void GetObjectData(SerializationInfo info, StreamingContext context)
    {
        base.GetObjectData(info, context);
    }
#pragma warning restore SYSLIB0051 // Type or member is obsolete
#pragma warning restore CS0672 // Member overrides obsolete member
}