// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System.Windows.Media;

public sealed class PixelFormatConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext td, Type t)
    {
        // We can only handle string
        return t == typeof(string);
    }

    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        return destinationType == typeof(InstanceDescriptor) || destinationType == typeof(string) ||
               base.CanConvertTo(context, destinationType);
    }

    [SuppressMessage("Performance", "CA1822:Mark members as static",
        Justification = "Hiding method of TypeConverter.ConvertFromString(string)")]
    public new object ConvertFromString(string value)
    {
        return value is not null ? new PixelFormat(value) : null;
    }

    public override object ConvertFrom(ITypeDescriptorContext td, CultureInfo ci, object o)
    {
        return o is not null ? new PixelFormat(o as string) : null;
    }

    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value,
        Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);
        ArgumentNullException.ThrowIfNull(value);

        if (value is not PixelFormat pixelFormat)
            throw new ArgumentException(SR.Format(SR.General_Expected_Type, nameof(PixelFormat)));

        if (destinationType == typeof(InstanceDescriptor))
        {
            var ci = typeof(PixelFormat).GetConstructor([typeof(string)]);
            return new InstanceDescriptor(ci, new object[] { pixelFormat.ToString() });
        }

        if (destinationType == typeof(string)) return pixelFormat.ToString();

        return base.ConvertTo(context, culture, value, destinationType);
    }
}