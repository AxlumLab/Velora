// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;

namespace System.Windows;

public sealed class FontStyleConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext td, Type t)
    {
        if (t == typeof(string)) return true;

        return false;
    }

    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        if (destinationType == typeof(InstanceDescriptor) || destinationType == typeof(string)) return true;

        return base.CanConvertTo(context, destinationType);
    }

    public override object ConvertFrom(ITypeDescriptorContext td, CultureInfo ci, object value)
    {
        if (null == value) throw GetConvertFromException(value);


        if (value is not string s)
            throw new ArgumentException(SR.Format(SR.General_BadType, "ConvertFrom"), nameof(value));

        FontStyle fontStyle = new();
        if (!FontStyles.FontStyleStringToKnownStyle(s, ci, ref fontStyle))
            throw new FormatException(SR.Parsers_IllegalToken);

        return fontStyle;
    }

    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value,
        Type destinationType)
    {
        if (destinationType != null && value is FontStyle)
        {
            if (destinationType == typeof(InstanceDescriptor))
            {
                var ci = typeof(FontStyle).GetConstructor([typeof(int)]);
                var c = ((FontStyle)value).GetStyleForInternalConstruction();
                return new InstanceDescriptor(ci, new object[] { c });
            }

            if (destinationType == typeof(string))
            {
                var c = (FontStyle)value;
                return ((IFormattable)c).ToString(null, culture);
            }
        }

        // Pass unhandled cases to base class (which will throw exceptions for null value or destinationType.)
        return base.ConvertTo(context, culture, value, destinationType);
    }
}