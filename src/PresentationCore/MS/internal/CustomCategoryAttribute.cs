// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using System.ComponentModel;

namespace MS.Internal;

internal sealed class CustomCategoryAttribute : CategoryAttribute
{
    internal CustomCategoryAttribute()
    {
    }

    internal CustomCategoryAttribute(string category) : base(category)
    {
    }

    protected override string GetLocalizedString(string value)
    {
        string s = SR.GetResourceString(value);
        if (s != null) return s;

        return value;
    }
}