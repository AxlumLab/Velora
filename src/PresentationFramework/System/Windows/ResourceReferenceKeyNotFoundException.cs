// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//   A resource could not be found
//
// 

using System.Runtime.Serialization;

namespace System.Windows;

[Serializable]
public class ResourceReferenceKeyNotFoundException : InvalidOperationException
{
    public ResourceReferenceKeyNotFoundException()
    {
        Key = null;
    }

    public ResourceReferenceKeyNotFoundException(string message, object resourceKey)
        : base(message)
    {
        Key = resourceKey;
    }
#pragma warning disable SYSLIB0051 // Type or member is obsolete
    protected ResourceReferenceKeyNotFoundException(SerializationInfo info, StreamingContext context) : base(info,
        context)
    {
        Key = info.GetValue("Key", typeof(object));
    }
#pragma warning restore SYSLIB0051 // Type or member is obsolete
    public object Key { get; }


#pragma warning disable CS0672 // Member overrides obsolete member
#pragma warning disable SYSLIB0051 // Type or member is obsolete
    public override void GetObjectData(SerializationInfo info, StreamingContext context)
    {
        base.GetObjectData(info, context);
        info.AddValue("Key", Key);
    }
#pragma warning restore SYSLIB0051 // Type or member is obsolete
#pragma warning restore CS0672 // Member overrides obsolete member
}