// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: Contains the ThicknessConverter: TypeConverter for the Thickness struct.
//
//

using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Runtime.CompilerServices;
using MS.Internal;

namespace System.Windows;

public class ThicknessConverter : TypeConverter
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
        return destinationType == typeof(InstanceDescriptor) || destinationType == typeof(string);
    }

    public override object ConvertFrom(ITypeDescriptorContext typeDescriptorContext, CultureInfo cultureInfo,
        object source)
    {
        if (source is null)
            throw GetConvertFromException(source);

        if (source is string sourceString)
            return FromString(sourceString, cultureInfo);
        if (source is double sourceValue)
            return new Thickness(sourceValue);
        return new Thickness(Convert.ToDouble(source, cultureInfo));
    }

    public override object ConvertTo(ITypeDescriptorContext typeDescriptorContext, CultureInfo cultureInfo,
        object value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(destinationType);

        if (value is not Thickness thickness)
            throw new ArgumentException(SR.Format(SR.UnexpectedParameterType, value.GetType(), typeof(Thickness)),
                nameof(value));

        if (destinationType == typeof(string))
            return ToString(thickness, cultureInfo);
        if (destinationType == typeof(InstanceDescriptor))
        {
            var ci = typeof(Thickness).GetConstructor([typeof(double), typeof(double), typeof(double), typeof(double)]);
            return new InstanceDescriptor(ci,
                new object[] { thickness.Left, thickness.Top, thickness.Right, thickness.Bottom });
        }

        throw new ArgumentException(SR.Format(SR.CannotConvertType, typeof(Thickness), destinationType.FullName));
    }


    internal static string ToString(Thickness th, CultureInfo cultureInfo)
    {
        var listSeparator = TokenizerHelper.GetNumericListSeparator(cultureInfo);

        // Initial capacity [64] is an estimate based on a sum of:
        // 48 = 4x double (twelve digits is generous for the range of values likely)
        //  8 = 4x Unit Type string (approx two characters)
        //  3 = 3x separator characters
        //  1 = 1x scratch space for alignment

        DefaultInterpolatedStringHandler handler = new(0, 7, cultureInfo, stackalloc char[64]);
        LengthConverter.FormatLengthAsString(th.Left, ref handler);
        handler.AppendFormatted(listSeparator);

        LengthConverter.FormatLengthAsString(th.Top, ref handler);
        handler.AppendFormatted(listSeparator);

        LengthConverter.FormatLengthAsString(th.Right, ref handler);
        handler.AppendFormatted(listSeparator);

        LengthConverter.FormatLengthAsString(th.Bottom, ref handler);

        return handler.ToStringAndClear();
    }

    internal static Thickness FromString(string s, CultureInfo cultureInfo)
    {
        TokenizerHelper th = new(s, cultureInfo);
        Span<double> lengths = stackalloc double[4];
        var i = 0;

        // Peel off each double in the delimited list.
        while (th.NextToken())
        {
            if (i >= 4) // In case we've got more than 4 doubles, we throw
                throw new FormatException(SR.Format(SR.InvalidStringThickness, s));

            lengths[i] = LengthConverter.FromString(th.GetCurrentToken(), cultureInfo);
            i++;
        }

        // We have a reasonable interpretation for one value (all four edges),
        // two values (horizontal, vertical),
        // and four values (left, top, right, bottom).
        return i switch
        {
            1 => new Thickness(lengths[0]),
            2 => new Thickness(lengths[0], lengths[1], lengths[0], lengths[1]),
            4 => new Thickness(lengths[0], lengths[1], lengths[2], lengths[3]),
            _ => throw new FormatException(SR.Format(SR.InvalidStringThickness, s))
        };
    }
}