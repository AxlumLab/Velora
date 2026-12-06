// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: Converter for FontSize to Double
//

using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;

// for CultureInfo

namespace System.Windows;

//  Used by Parser to parse BoxUnits from markup. 
public class FontSizeConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
    {
        return sourceType == typeof(string)
               || sourceType == typeof(int)
               || sourceType == typeof(float)
               || sourceType == typeof(double);
    }

    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        if (destinationType == typeof(InstanceDescriptor)) return true;

        return base.CanConvertTo(context, destinationType);
    }

    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        if (value == null) throw GetConvertFromException(value);

        // NB: The culture passed from Avalon parser should always be the invariant culture.
        //     Do we care about usage in other circumstances?

        if (value is string text)
        {
            FromString(text, culture,
                out var amount);
            return amount;
        }

        if (value is int or float or double) return (double)value;

        // Can't convert, wrong type
        return null;
    }

    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value,
        Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);

        var fs = (double)value;

        if (destinationType == typeof(string)) return fs.ToString(culture);

        if (destinationType == typeof(int)) return (int)fs;

        if (destinationType == typeof(float)) return (float)fs;

        if (destinationType == typeof(double)) return fs;

        return base.ConvertTo(context, culture, value, destinationType);
    }


    internal static void FromString(
        string text,
        CultureInfo culture,
        out double amount)
    {
        amount = LengthConverter.FromString(text, culture);
    }
}