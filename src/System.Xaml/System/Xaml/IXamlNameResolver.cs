// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

namespace System.Xaml;

public interface IXamlNameResolver
{
    bool IsFixupTokenAvailable { get; }

    object Resolve(string name);

    object Resolve(string name, out bool isFullyInitialized);

    object GetFixupToken(IEnumerable<string> names);

    object GetFixupToken(IEnumerable<string> names, bool canAssignDirectly);

    IEnumerable<KeyValuePair<string, object>> GetAllNamesAndValuesInScope();

    event EventHandler OnNameScopeInitializationComplete;
}