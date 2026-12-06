// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//   TypeConverter for a resource value expression
//
//

using System.ComponentModel;
using System.Globalization;

namespace System.Windows.Markup;

public class ResourceReferenceExpressionConverter : ExpressionConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
    {
        return base.CanConvertFrom(context, sourceType);
    }

    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        // Validate Input Arguments
        ArgumentNullException.ThrowIfNull(destinationType);

        //MarkupExtention
        if (destinationType == typeof(MarkupExtension))
            return true;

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
        if (value is not ResourceReferenceExpression expr)
            throw new ArgumentException(SR.Format(SR.MustBeOfType, "value", "ResourceReferenceExpression"));
        ArgumentNullException.ThrowIfNull(destinationType);

        // MarkupExtension
        if (destinationType == typeof(MarkupExtension)) return new DynamicResourceExtension(expr.ResourceKey);

        return base.ConvertTo(context, culture, value, destinationType);
    }
}