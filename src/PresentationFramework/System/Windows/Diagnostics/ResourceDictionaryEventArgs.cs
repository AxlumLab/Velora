// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//      Contains EventArg types raised to communicate ResourceDictionary loaded
//      and unloaded events.

namespace System.Windows.Diagnostics;

public class ResourceDictionaryLoadedEventArgs : EventArgs
{
    internal ResourceDictionaryLoadedEventArgs(ResourceDictionaryInfo resourceDictionaryInfo)
    {
        ResourceDictionaryInfo = resourceDictionaryInfo;
    }

    public ResourceDictionaryInfo ResourceDictionaryInfo { get; private set; }
}

public class ResourceDictionaryUnloadedEventArgs : EventArgs
{
    internal ResourceDictionaryUnloadedEventArgs(ResourceDictionaryInfo resourceDictionaryInfo)
    {
        ResourceDictionaryInfo = resourceDictionaryInfo;
    }

    public ResourceDictionaryInfo ResourceDictionaryInfo { get; private set; }
}