// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.CompilerServices;

namespace System.Windows.Markup;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
[TypeForwardedFrom("WindowsBase, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35")]
public sealed class ContentWrapperAttribute : Attribute
{
    public ContentWrapperAttribute(Type? contentWrapper)
    {
        ContentWrapper = contentWrapper;
    }

    public Type? ContentWrapper { get; }

    public override object TypeId => this;

    public override bool Equals(object? obj)
    {
        return
            obj is ContentWrapperAttribute other &&
            ContentWrapper == other.ContentWrapper;
    }

    public override int GetHashCode()
    {
        return ContentWrapper?.GetHashCode() ?? 0;
    }
}