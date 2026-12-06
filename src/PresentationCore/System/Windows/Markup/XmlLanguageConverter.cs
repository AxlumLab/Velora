// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: Contains the XmlLanuageConverter: TypeConverter for the CultureInfo class.
//
//

using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;

namespace System.Windows.Markup;

public class XmlLanguageConverter : TypeConverter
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
        if (source is string ietfLanguageTag) return XmlLanguage.GetLanguage(ietfLanguageTag);

        throw GetConvertFromException(source);
    }

    public override object ConvertTo(ITypeDescriptorContext typeDescriptorContext,
        CultureInfo cultureInfo,
        object value,
        Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);

        if (value is XmlLanguage xmlLanguage)
        {
            if (destinationType == typeof(string)) return xmlLanguage.IetfLanguageTag;

            if (destinationType == typeof(InstanceDescriptor))
            {
                var method = typeof(XmlLanguage).GetMethod(
                    "GetLanguage",
                    BindingFlags.Static | BindingFlags.InvokeMethod | BindingFlags.Public,
                    null, // use default binder
                    [typeof(string)],
                    null // default binder doesn't use parameter modifiers
                );

                return new InstanceDescriptor(method, new object[] { xmlLanguage.IetfLanguageTag });
            }
        }

        throw GetConvertToException(value, destinationType);
    }
}