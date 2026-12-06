// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#if PBTCOMPILER
namespace MS.Internal.Markup
#else
using System.ComponentModel;
using System.Globalization;

namespace System.Windows.Markup;
#endif

internal class DateTimeConverter2 : TypeConverter
{
#if !PBTCOMPILER
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
    {
        if (sourceType == typeof(string)) return true;

        return base.CanConvertFrom(context, sourceType);
    }

    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        if (destinationType == typeof(string)) return true;

        return base.CanConvertTo(context, destinationType);
    }

    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        return _dateTimeValueSerializer.ConvertFromString(value as string, null);
    }

    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value,
        Type destinationType)
    {
        if (destinationType != null && value is DateTime)
            return _dateTimeValueSerializer.ConvertToString(value as string, null);

        return base.ConvertTo(context, culture, value, destinationType);
    }


    private readonly DateTimeValueSerializer _dateTimeValueSerializer = new();
#endif
}