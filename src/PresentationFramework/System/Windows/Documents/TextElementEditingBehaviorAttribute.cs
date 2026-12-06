// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Documents;

[AttributeUsage(AttributeTargets.Class)]
public sealed class TextElementEditingBehaviorAttribute : Attribute
{
    public bool IsMergeable { get; set; }

    public bool IsTypographicOnly { get; set; }
}