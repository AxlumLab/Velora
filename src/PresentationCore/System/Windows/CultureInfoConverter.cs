// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: Contains the CultureInfoIetfLanguageTagConverter: TypeConverter for the CultureInfo class.
//
//

using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;

namespace System.Windows;

public class CultureInfoIetfLanguageTagConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext typeDescriptorContext, Type sourceType)
    {
        // We can only handle strings.
        return sourceType == typeof(string);
    }

    public override bool CanConvertTo(ITypeDescriptorContext typeDescriptorContext, Type destinationType)
    {
        // We can convert to an InstanceDescriptor or to a string.
        return destinationType == typeof(InstanceDescriptor) ||
               destinationType == typeof(string);
    }

    public override object ConvertFrom(ITypeDescriptorContext typeDescriptorContext,
        CultureInfo cultureInfo,
        object source)
    {
        if (source is string cultureName) return CultureInfo.GetCultureInfoByIetfLanguageTag(cultureName);

        throw GetConvertFromException(source);
    }

    public override object ConvertTo(ITypeDescriptorContext typeDescriptorContext,
        CultureInfo cultureInfo,
        object value,
        Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);

        if (value is CultureInfo culture)
        {
            if (destinationType == typeof(string)) return culture.IetfLanguageTag;

            if (destinationType == typeof(InstanceDescriptor))
            {
                var method = typeof(CultureInfo).GetMethod(
                    "GetCultureInfo",
                    BindingFlags.Static | BindingFlags.InvokeMethod | BindingFlags.Public,
                    null, // use default binder
                    [typeof(string)],
                    null // default binder doesn't use parameter modifiers
                );

                return new InstanceDescriptor(method, new object[] { culture.Name });
            }
        }

        throw GetConvertToException(value, destinationType);
    }
}