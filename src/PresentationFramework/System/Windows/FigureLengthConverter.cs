// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: Figure length converter implementation
//
//

using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Windows.Markup;

namespace System.Windows;

public class FigureLengthConverter : TypeConverter
{
    public override bool CanConvertFrom(
        ITypeDescriptorContext typeDescriptorContext,
        Type sourceType)
    {
        // We can only handle strings, integral and floating types
        var tc = Type.GetTypeCode(sourceType);
        return tc switch
        {
            TypeCode.String or TypeCode.Decimal or TypeCode.Single or TypeCode.Double or TypeCode.Int16
                or TypeCode.Int32 or TypeCode.Int64 or TypeCode.UInt16 or TypeCode.UInt32 or TypeCode.UInt64 => true,
            _ => false
        };
    }

    public override bool CanConvertTo(
        ITypeDescriptorContext typeDescriptorContext,
        Type destinationType)
    {
        return destinationType == typeof(InstanceDescriptor)
               || destinationType == typeof(string);
    }

    public override object ConvertFrom(
        ITypeDescriptorContext typeDescriptorContext,
        CultureInfo cultureInfo,
        object source)
    {
        if (source != null)
        {
            if (source is string) return FromString((string)source, cultureInfo);

            return new FigureLength(Convert.ToDouble(source, cultureInfo)); //conversion from numeric type
        }

        throw GetConvertFromException(source);
    }

    public override object ConvertTo(
        ITypeDescriptorContext typeDescriptorContext,
        CultureInfo cultureInfo,
        object value,
        Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);

        if (value is not null
            and FigureLength)
        {
            var fl = (FigureLength)value;

            if (destinationType == typeof(string)) return ToString(fl, cultureInfo);

            if (destinationType == typeof(InstanceDescriptor))
            {
                var ci = typeof(FigureLength).GetConstructor([typeof(double), typeof(FigureUnitType)]);
                return new InstanceDescriptor(ci, new object[] { fl.Value, fl.FigureUnitType });
            }
        }

        throw GetConvertToException(value, destinationType);
    }


    internal static string ToString(FigureLength fl, CultureInfo cultureInfo)
    {
        return fl.FigureUnitType switch
        {
            //  for Auto print out "Auto". value is always "1.0"
            FigureUnitType.Auto => "Auto",
            FigureUnitType.Pixel => Convert.ToString(fl.Value, cultureInfo),
            _ => $"{Convert.ToString(fl.Value, cultureInfo)} {fl.FigureUnitType}"
        };
    }

    internal static FigureLength FromString(string s, CultureInfo cultureInfo)
    {
        XamlFigureLengthSerializer.FromString(s, cultureInfo,
            out var value, out var unit);

        return new FigureLength(value, unit);
    }
}