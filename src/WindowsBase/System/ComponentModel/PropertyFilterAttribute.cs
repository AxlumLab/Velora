// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.ComponentModel;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Method)]
public sealed class PropertyFilterAttribute : Attribute
{
    public static readonly PropertyFilterAttribute Default = new(PropertyFilterOptions.All);


    public PropertyFilterAttribute(PropertyFilterOptions filter)
    {
        Filter = filter;
    }


    public PropertyFilterOptions Filter { get; }


    public override bool Equals(object value)
    {
        if (value is PropertyFilterAttribute a && a.Filter.Equals(Filter)) return true;

        return false;
    }

    public override int GetHashCode()
    {
        return Filter.GetHashCode();
    }

    public override bool Match(object value)
    {
        if (value is not PropertyFilterAttribute a)
            return false;
        return (Filter & a.Filter) == Filter;
    }
}