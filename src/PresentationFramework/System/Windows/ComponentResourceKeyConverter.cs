// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using System.ComponentModel;
using System.Globalization;

namespace System.Windows.Markup;

public class ComponentResourceKeyConverter : ExpressionConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
    {
        ArgumentNullException.ThrowIfNull(sourceType);

        return base.CanConvertFrom(context, sourceType);
    }

    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        // Validate Input Arguments
        ArgumentNullException.ThrowIfNull(destinationType);

        return base.CanConvertTo(context, destinationType);
    }

    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        return base.ConvertFrom(context, culture, value);
    }

    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value,
        Type destinationType)
    {
        // Validate Input Arguments
        if (value is not ComponentResourceKey key)
            throw new ArgumentException(SR.Format(SR.MustBeOfType, "value", "ComponentResourceKey"));
        ArgumentNullException.ThrowIfNull(destinationType);
        return base.CanConvertTo(context, destinationType);
    }
}