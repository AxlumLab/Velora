// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using MS.Internal;

namespace System.Windows.Media;

public sealed class ColorConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext td, Type t)
    {
        if (t == typeof(string)) return true;

        return false;
    }

    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        if (destinationType == typeof(InstanceDescriptor)) return true;

        return base.CanConvertTo(context, destinationType);
    }

    public new static object ConvertFromString(string value)
    {
        if (null == value) return null;

        return Parsers.ParseColor(value, null);
    }

    public override object ConvertFrom(ITypeDescriptorContext td, CultureInfo ci, object value)
    {
        if (null == value) throw GetConvertFromException(value);


        if (value is not string s)
            throw new ArgumentException(SR.Format(SR.General_BadType, "ConvertFrom"), nameof(value));

        return Parsers.ParseColor(value as string, ci, td);
    }

    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value,
        Type destinationType)
    {
        if (destinationType != null && value is Color)
        {
            if (destinationType == typeof(InstanceDescriptor))
            {
                var mi = typeof(Color).GetMethod("FromArgb", [typeof(byte), typeof(byte), typeof(byte), typeof(byte)]);
                var c = (Color)value;
                return new InstanceDescriptor(mi, new object[] { c.A, c.R, c.G, c.B });
            }

            if (destinationType == typeof(string))
            {
                var c = (Color)value;
                return c.ToString(culture);
            }
        }

        // Pass unhandled cases to base class (which will throw exceptions for null value or destinationType.)
        return base.ConvertTo(context, culture, value, destinationType);
    }
}