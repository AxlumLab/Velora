// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: Grid length converter implementation
//
//              See spec at http://avalon/layout/Specs/Star%20LengthUnit.mht
//
//

using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Windows.Markup;
using MS.Internal;

namespace System.Windows;

public class GridLengthConverter : TypeConverter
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

            //  conversion from numeric type
            double value;
            GridUnitType type;

            value = Convert.ToDouble(source, cultureInfo);

            if (double.IsNaN(value))
            {
                //  this allows for conversion from Width / Height = "Auto" 
                value = 1.0;
                type = GridUnitType.Auto;
            }
            else
            {
                type = GridUnitType.Pixel;
            }

            return new GridLength(value, type);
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
            and GridLength)
        {
            var gl = (GridLength)value;

            if (destinationType == typeof(string)) return ToString(gl, cultureInfo);

            if (destinationType == typeof(InstanceDescriptor))
            {
                var ci = typeof(GridLength).GetConstructor([typeof(double), typeof(GridUnitType)]);
                return new InstanceDescriptor(ci, new object[] { gl.Value, gl.GridUnitType });
            }
        }

        throw GetConvertToException(value, destinationType);
    }


    internal static string ToString(GridLength gl, CultureInfo cultureInfo)
    {
        return gl.GridUnitType switch
        {
            //  for Auto print out "Auto". value is always "1.0"
            GridUnitType.Auto => "Auto",
            //  Star has one special case when value is "1.0".
            //  in this case drop value part and print only "Star"
            GridUnitType.Star => DoubleUtil.IsOne(gl.Value)
                ? "*"
                : $"{Convert.ToString(gl.Value, cultureInfo)}*",
            //  for Pixel print out the numeric value. "px" can be omitted.
            _ => Convert.ToString(gl.Value, cultureInfo)
        };
    }

    internal static GridLength FromString(string s, CultureInfo cultureInfo)
    {
        XamlGridLengthSerializer.FromString(s, cultureInfo,
            out var value, out var unit);

        return new GridLength(value, unit);
    }
}