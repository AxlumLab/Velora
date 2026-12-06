// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Exception indicating that a clickable point could not be found

using System.Runtime.Serialization;
using MS.Internal.Automation;

namespace System.Windows.Automation;

[Serializable]
#if INTERNAL_COMPILE
internal class ElementNotAvailableException : SystemException
#else
public class ElementNotAvailableException : SystemException
#endif
{
    public ElementNotAvailableException() : base(SR.ElementNotAvailable)
    {
        HResult = UiaCoreTypesApi.UIA_E_ELEMENTNOTAVAILABLE;
    }

    public ElementNotAvailableException(string message) : base(message)
    {
        HResult = UiaCoreTypesApi.UIA_E_ELEMENTNOTAVAILABLE;
    }

    public ElementNotAvailableException(string message, Exception innerException) : base(message, innerException)
    {
        HResult = UiaCoreTypesApi.UIA_E_ELEMENTNOTAVAILABLE;
    }

    public ElementNotAvailableException(Exception innerException) : base(SR.ElementNotAvailable, innerException)
    {
        HResult = UiaCoreTypesApi.UIA_E_ELEMENTNOTAVAILABLE;
    }

#pragma warning disable SYSLIB0051 // Type or member is obsolete
    protected ElementNotAvailableException(SerializationInfo info, StreamingContext context) : base(info, context)
    {
        HResult = UiaCoreTypesApi.UIA_E_ELEMENTNOTAVAILABLE;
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