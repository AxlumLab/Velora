// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.CompilerServices;

namespace System.Windows.Markup;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = true)]
[TypeForwardedFrom("WindowsBase, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35")]
public sealed class DependsOnAttribute : Attribute
{
    public DependsOnAttribute(string? name)
    {
        Name = name;
    }

    public override object TypeId => this;

    public string? Name { get; }
}