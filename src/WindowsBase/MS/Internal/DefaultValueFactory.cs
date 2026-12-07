// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows;

namespace MS.Internal;

internal abstract class DefaultValueFactory
{
    internal abstract object DefaultValue { get; }

    internal abstract object CreateDefaultValue(DependencyObject owner, DependencyProperty property);
}