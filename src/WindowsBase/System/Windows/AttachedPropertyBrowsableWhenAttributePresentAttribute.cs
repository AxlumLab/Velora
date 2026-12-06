// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;

namespace System.Windows;

[AttributeUsage(AttributeTargets.Method)]
public sealed class AttachedPropertyBrowsableWhenAttributePresentAttribute : AttachedPropertyBrowsableAttribute
{
    public AttachedPropertyBrowsableWhenAttributePresentAttribute(Type attributeType)
    {
        ArgumentNullException.ThrowIfNull(attributeType);

        AttributeType = attributeType;
    }


    public Type AttributeType { get; }


    public override bool Equals(object obj)
    {
        if (obj is not AttachedPropertyBrowsableWhenAttributePresentAttribute other)
            return false;
        return AttributeType == other.AttributeType;
    }

    public override int GetHashCode()
    {
        return AttributeType.GetHashCode();
    }


    internal override bool IsBrowsable(DependencyObject d, DependencyProperty dp)
    {
        ArgumentNullException.ThrowIfNull(d);
        ArgumentNullException.ThrowIfNull(dp);

        var a = TypeDescriptor.GetAttributes(d)[AttributeType];
        return a != null && !a.IsDefaultAttribute();
    }
}