// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//      Contains EventArg types raised to communicate resolution of a StaticResource reference.

namespace System.Windows.Diagnostics;

public class StaticResourceResolvedEventArgs : EventArgs
{
    internal StaticResourceResolvedEventArgs(
        object targetObject,
        object targetProperty,
        ResourceDictionary rd,
        object key)
    {
        TargetObject = targetObject;
        TargetProperty = targetProperty;
        ResourceDictionary = rd;
        ResourceKey = key;
    }

    public object TargetObject { get; private set; }
    public object TargetProperty { get; private set; }
    public ResourceDictionary ResourceDictionary { get; private set; }
    public object ResourceKey { get; private set; }
}