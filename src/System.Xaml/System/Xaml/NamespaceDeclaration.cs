// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

namespace System.Xaml;

[DebuggerDisplay("Prefix={Prefix} Namespace={Namespace}")]
public class NamespaceDeclaration
{
    public NamespaceDeclaration(string ns, string prefix)
    {
        this.Namespace = ns;
        this.Prefix = prefix;
    }

    public string Prefix { get; }

    public string Namespace { get; }
}