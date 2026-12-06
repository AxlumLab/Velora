// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System.Windows;

[Experimental("WPF0001")]
public class ThemeModeConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext typeDescriptorContext, Type sourceType)
    {
        return Type.GetTypeCode(sourceType) == TypeCode.String;
    }

    public override bool CanConvertTo(ITypeDescriptorContext typeDescriptorContext, Type destinationType)
    {
        // We can convert to an InstanceDescriptor or to a string.
        return destinationType == typeof(InstanceDescriptor) || destinationType == typeof(string);
    }

    public override object ConvertFrom(ITypeDescriptorContext typeDescriptorContext,
        CultureInfo cultureInfo,
        object source)
    {
        if (source != null) return new ThemeMode(source.ToString());

        throw GetConvertFromException(source);
    }

    public override object ConvertTo(ITypeDescriptorContext typeDescriptorContext,
        CultureInfo cultureInfo,
        object value,
        Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);

        if (value is ThemeMode themeMode)
        {
            if (destinationType == typeof(string)) return themeMode.Value;

            if (destinationType == typeof(InstanceDescriptor))
            {
                var ci = typeof(ThemeMode).GetConstructor([typeof(string)]);
                return new InstanceDescriptor(ci, new[] { value });
            }
        }

        throw GetConvertToException(value, destinationType);
    }
}