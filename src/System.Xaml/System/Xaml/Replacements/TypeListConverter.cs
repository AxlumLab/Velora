// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

using System.ComponentModel;
using System.Globalization;

namespace System.Xaml.Replacements;

internal class TypeListConverter : TypeConverter
{
    private static readonly TypeTypeConverter s_typeTypeConverter = new();

    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
    {
        return sourceType == typeof(string);
    }

    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        if (context is not null && value is string typeList)
        {
            var tl = StringHelpers.SplitTypeList(typeList);
            var types = new Type[tl.Length];
            for (var i = 0; i < tl.Length; i++)
                types[i] = (Type)s_typeTypeConverter.ConvertFrom(context, TypeConverterHelper.InvariantEnglishUS,
                    tl[i]);

            return types;
        }

        return base.ConvertFrom(context, culture, value);
    }
}

internal static class StringHelpers
{
    public static string[] SplitTypeList(string typeList)
    {
        return [];
    }
}