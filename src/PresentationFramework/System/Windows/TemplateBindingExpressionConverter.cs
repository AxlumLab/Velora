// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
*
*  Class for serializing a TemplateBindingExpression.
*
*
\***************************************************************************/

using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;

namespace System.Windows;

public class TemplateBindingExpressionConverter : TypeConverter
{
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        if (destinationType == typeof(MarkupExtension)) return true;
        return base.CanConvertTo(context, destinationType);
    }

    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value,
        Type destinationType)
    {
        if (destinationType == typeof(MarkupExtension))
        {
            if (value is not TemplateBindingExpression templateBindingExpression)
                throw new ArgumentException(SR.Format(SR.MustBeOfType, "value", "TemplateBindingExpression"));
            return templateBindingExpression.TemplateBindingExtension;
        }

        return base.ConvertTo(context, culture, value, destinationType);
    }
}