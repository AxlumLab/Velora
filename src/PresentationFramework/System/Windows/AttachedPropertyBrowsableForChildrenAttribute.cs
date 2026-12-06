// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows;

[AttributeUsage(AttributeTargets.Method)]
public sealed class AttachedPropertyBrowsableForChildrenAttribute : AttachedPropertyBrowsableAttribute
{
    public bool IncludeDescendants { get; set; }


    public override bool Equals(object obj)
    {
        if (obj is not AttachedPropertyBrowsableForChildrenAttribute other) return false;
        return IncludeDescendants == other.IncludeDescendants;
    }

    public override int GetHashCode()
    {
        return IncludeDescendants.GetHashCode();
    }


    internal override bool IsBrowsable(DependencyObject d, DependencyProperty dp)
    {
        ArgumentNullException.ThrowIfNull(d);
        ArgumentNullException.ThrowIfNull(dp);

        var walk = d;
        var ownerType = dp.OwnerType;

        do
        {
            walk = FrameworkElement.GetFrameworkParent(walk);

            if (walk != null && ownerType.IsInstanceOfType(walk)) return true;
        } while (IncludeDescendants && walk != null);

        return false;
    }
}