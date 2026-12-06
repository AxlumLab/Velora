// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows;

internal sealed class DependencySource
{
    public DependencySource(DependencyObject d, DependencyProperty dp)
    {
        DependencyObject = d;
        DependencyProperty = dp;
    }

    public DependencyObject DependencyObject { get; }

    public DependencyProperty DependencyProperty { get; }
}