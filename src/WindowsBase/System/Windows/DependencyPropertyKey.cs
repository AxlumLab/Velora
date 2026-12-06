// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows;

public sealed class DependencyPropertyKey
{
    internal DependencyPropertyKey(DependencyProperty dp)
    {
        DependencyProperty = dp;
    }

    public DependencyProperty DependencyProperty { get; private set; }

    public void OverrideMetadata(Type forType, PropertyMetadata typeMetadata)
    {
        if (DependencyProperty == null) throw new InvalidOperationException();

        DependencyProperty.OverrideMetadata(forType, typeMetadata, this);
    }

    // This is not a property setter because we can't have a public
    //  property getter and a internal property setter on the same property.
    internal void SetDependencyProperty(DependencyProperty dp)
    {
        Debug.Assert(DependencyProperty == null,
            "This should only be used when we need a placeholder and have a temporary value of null. It should not be used to change this property.");
        DependencyProperty = dp;
    }
}