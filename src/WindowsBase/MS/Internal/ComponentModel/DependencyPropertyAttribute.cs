// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows;

namespace MS.Internal.ComponentModel;

[AttributeUsage(AttributeTargets.Method)]
internal sealed class DependencyPropertyAttribute : Attribute
{
    internal DependencyPropertyAttribute(DependencyProperty dependencyProperty, bool isAttached)
    {
        ArgumentNullException.ThrowIfNull(dependencyProperty);

        DependencyProperty = dependencyProperty;
        IsAttached = isAttached;
    }


    public override object TypeId => typeof(DependencyPropertyAttribute);


    internal bool IsAttached { get; }

    internal DependencyProperty DependencyProperty { get; }


    public override bool Equals(object value)
    {
        if (value is DependencyPropertyAttribute da &&
            ReferenceEquals(da.DependencyProperty, DependencyProperty) &&
            da.IsAttached == IsAttached)
            return true;

        return false;
    }

    public override int GetHashCode()
    {
        return DependencyProperty.GetHashCode();
    }
}