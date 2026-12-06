// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.CompilerServices;

namespace System.Windows.Markup;

[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
[TypeForwardedFrom("WindowsBase, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35")]
public sealed class XmlnsPrefixAttribute : Attribute
{
    public XmlnsPrefixAttribute(string xmlNamespace, string prefix)
    {
        XmlNamespace = xmlNamespace ?? throw new ArgumentNullException(nameof(xmlNamespace));
        Prefix = prefix ?? throw new ArgumentNullException(nameof(prefix));
    }

    public string XmlNamespace { get; }

    public string Prefix { get; }
}