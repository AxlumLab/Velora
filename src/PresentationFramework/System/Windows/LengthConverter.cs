// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: Contains the LengthConverter: TypeConverter for the Length class.
//
//

using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Runtime.CompilerServices;
using MS.Internal;

namespace System.Windows;

public class LengthConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext typeDescriptorContext, Type sourceType)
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

    public override bool CanConvertTo(ITypeDescriptorContext typeDescriptorContext, Type destinationType)
    {
        // We can convert to an InstanceDescriptor or to a string.
        if (destinationType == typeof(InstanceDescriptor) ||
            destinationType == typeof(string))
            return true;

        return false;
    }

    public override object ConvertFrom(ITypeDescriptorContext typeDescriptorContext,
        CultureInfo cultureInfo,
        object source)
    {
        if (source != null)
        {
            if (source is string) return FromString((string)source, cultureInfo);

            return Convert.ToDouble(source, cultureInfo);
        }

        throw GetConvertFromException(source);
    }

    public override object ConvertTo(ITypeDescriptorContext typeDescriptorContext,
        CultureInfo cultureInfo,
        object value,
        Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);

        if (value is not null
            and double)
        {
            var l = (double)value;
            if (destinationType == typeof(string))
            {
                if (double.IsNaN(l))
                    return "Auto";
                return Convert.ToString(l, cultureInfo);
            }

            if (destinationType == typeof(InstanceDescriptor))
            {
                var ci = typeof(double).GetConstructor([typeof(double)]);
                return new InstanceDescriptor(ci, new object[] { l });
            }
        }

        throw GetConvertToException(value, destinationType);
    }


    internal static void FormatLengthAsString(double value, ref DefaultInterpolatedStringHandler handler)
    {
        if (double.IsNaN(value))
            handler.AppendLiteral("Auto");
        else
            handler.AppendFormatted(value);
    }

    // Parse a Length from a string given the CultureInfo.
    // Formats: 
    //"[value][unit]"
    //   [value] is a double
    //   [unit] is a string specifying the unit, like 'in' or 'px', or nothing (means pixels)
    // NOTE - This code is called from FontSizeConverter, so changes will affect both.
    internal static double FromString(string s, CultureInfo cultureInfo)
    {
        var valueSpan = s.AsSpan().Trim();
        var unitFactor = 1.0;

        //Auto is represented and Double.NaN
        //properties that do not want Auto and NaN to be in their ligit values,
        //should disallow NaN in validation callbacks (same goes for negative values)
        if (valueSpan.Equals("auto", StringComparison.OrdinalIgnoreCase))
            return double.NaN;

        if (PixelUnit.TryParsePixel(valueSpan, out var pixelUnit)
            || PixelUnit.TryParsePixelPerInch(valueSpan, out pixelUnit)
            || PixelUnit.TryParsePixelPerCentimeter(valueSpan, out pixelUnit)
            || PixelUnit.TryParsePixelPerPoint(valueSpan, out pixelUnit))
        {
            valueSpan = valueSpan[..^pixelUnit.Name.Length];
            unitFactor = pixelUnit.Factor;
        }

        if (valueSpan.IsEmpty)
            return 0;

        return ParseDouble(valueSpan, cultureInfo) * unitFactor;
    }

    private static double ParseDouble(ReadOnlySpan<char> span, CultureInfo cultureInfo)
    {
        // FormatException errors thrown by double.Parse are pretty uninformative.
        // Throw a more meaningful error in this case that tells that we were attempting
        // to create a Length instance from a string.  This addresses windows bug 968884
        try
        {
            return double.Parse(span, cultureInfo);
        }
        catch (FormatException)
        {
            throw new FormatException(SR.Format(SR.LengthFormatError, span.ToString()));
        }
    }
}