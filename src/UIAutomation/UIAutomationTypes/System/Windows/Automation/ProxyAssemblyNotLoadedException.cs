// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Exception thrown when proxy assembly is requried but not yet loaded


//using System.Globalization;
//using System.Collections;
//using System.Runtime.InteropServices;
//using System.Diagnostics;

using System.Runtime.Serialization;

namespace System.Windows.Automation;

[Serializable]
#if INTERNAL_COMPILE
internal class ProxyAssemblyNotLoadedException : Exception
#else
public class ProxyAssemblyNotLoadedException : Exception
#endif
{
    public ProxyAssemblyNotLoadedException()
    {
    }

    public ProxyAssemblyNotLoadedException(string message) : base(message)
    {
    }

    public ProxyAssemblyNotLoadedException(string message, Exception innerException) : base(message, innerException)
    {
    }

#pragma warning disable SYSLIB0051 // Type or member is obsolete
    protected ProxyAssemblyNotLoadedException(SerializationInfo info, StreamingContext context) : base(info, context)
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