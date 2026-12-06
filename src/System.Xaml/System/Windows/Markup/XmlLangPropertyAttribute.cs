// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.CompilerServices;

namespace System.Windows.Markup;

// [XmlLangProperty("Language")]
//     public class ExampleFrameworkElement
//
//   Means that when the parser sees:
//
//     <ExampleFrameworkElement xml:lang="en-US">
//
//   The parser will set the "Language" property with the value "en-US".
[AttributeUsage(AttributeTargets.Class)]
[TypeForwardedFrom("WindowsBase, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35")]
public sealed class XmlLangPropertyAttribute : Attribute
{
    public XmlLangPropertyAttribute(string? name)
    {
        Name = name;
    }

    public string? Name { get; }
}