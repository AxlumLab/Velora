// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Globalization;
using MS.Internal;

namespace System.Windows.Controls;

internal sealed class ColumnDefinitionCollectionConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext typeDescriptorContext, Type sourceType)
    {
        return sourceType == typeof(string);
    }

    public override object ConvertFrom(ITypeDescriptorContext typeDescriptorContext, CultureInfo cultureInfo,
        object value)
    {
        if (value is string input)
        {
            ColumnDefinitionCollection collection = new();

            TokenizerHelper th = new(input, cultureInfo);
            while (th.NextToken())
                collection.Add(new ColumnDefinition
                    { Width = GridLengthConverter.FromString(th.GetCurrentToken(), cultureInfo) });

            return collection;
        }

        throw GetConvertFromException(value);
    }

    public override bool CanConvertTo(ITypeDescriptorContext typeDescriptorContext, Type destinationType)
    {
        // Implementing this function can lead to potential data loss if the given ColumnDefinition contains MinWidth and MaxWidth.
        // Returning false to avoid serialization issues with the XAML object, as the default CanConvertTo method returns true when destinationType is string
        return false;
    }
}