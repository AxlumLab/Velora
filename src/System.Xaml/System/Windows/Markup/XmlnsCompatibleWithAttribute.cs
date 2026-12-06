// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.CompilerServices;

namespace System.Windows.Markup;

[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
[TypeForwardedFrom("WindowsBase, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35")]
public sealed class XmlnsCompatibleWithAttribute : Attribute
{
    public XmlnsCompatibleWithAttribute(string oldNamespace, string newNamespace)
    {
        OldNamespace = oldNamespace ?? throw new ArgumentNullException(nameof(oldNamespace));
        NewNamespace = newNamespace ?? throw new ArgumentNullException(nameof(newNamespace));
    }

    public string OldNamespace { get; }

    public string NewNamespace { get; }
}