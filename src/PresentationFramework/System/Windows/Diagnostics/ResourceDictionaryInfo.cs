// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Reflection;

namespace System.Windows.Diagnostics;

[DebuggerDisplay("Assembly = {Assembly?.GetName()?.Name}, ResourceDictionary SourceUri = {SourceUri?.AbsoluteUri}")]
public class ResourceDictionaryInfo
{
    internal ResourceDictionaryInfo(
        Assembly assembly,
        Assembly resourceDictionaryAssembly,
        ResourceDictionary resourceDictionary,
        Uri sourceUri)
    {
        Assembly = assembly;
        ResourceDictionaryAssembly = resourceDictionaryAssembly;
        ResourceDictionary = resourceDictionary;
        SourceUri = sourceUri;
    }

    public Assembly Assembly { get; private set; }

    public Assembly ResourceDictionaryAssembly { get; private set; }

    public ResourceDictionary ResourceDictionary { get; private set; }

    public Uri SourceUri { get; private set; }
}