// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Globalization;
// for TypeConverter

// for CultureInfo

namespace System.Windows.Markup;

public sealed class TemplateKeyConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
    {
        return false;
    }

    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        return false;
    }

    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object source)
    {
        throw GetConvertFromException(source);
    }

    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value,
        Type destinationType)
    {
        throw GetConvertToException(value, destinationType);
    }
}