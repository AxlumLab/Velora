// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using MS.Internal;

namespace System.Windows;

public class CornerRadiusConverter : TypeConverter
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
        if (destinationType == typeof(InstanceDescriptor)
            || destinationType == typeof(string))
            return true;

        return false;
    }

    public override object ConvertFrom(ITypeDescriptorContext typeDescriptorContext, CultureInfo cultureInfo,
        object source)
    {
        if (source != null)
        {
            if (source is string) return FromString((string)source, cultureInfo);

            return new CornerRadius(Convert.ToDouble(source, cultureInfo));
        }

        throw GetConvertFromException(source);
    }

    public override object ConvertTo(ITypeDescriptorContext typeDescriptorContext, CultureInfo cultureInfo,
        object value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(value);

        ArgumentNullException.ThrowIfNull(destinationType);

        if (value is not CornerRadius)
            throw new ArgumentException(SR.Format(SR.UnexpectedParameterType, value.GetType(), typeof(CornerRadius)),
                nameof(value));

        var cr = (CornerRadius)value;
        if (destinationType == typeof(string)) return ToString(cr, cultureInfo);
        if (destinationType == typeof(InstanceDescriptor))
        {
            var ci = typeof(CornerRadius).GetConstructor([
                typeof(double), typeof(double), typeof(double), typeof(double)
            ]);
            return new InstanceDescriptor(ci, new object[] { cr.TopLeft, cr.TopRight, cr.BottomRight, cr.BottomLeft });
        }

        throw new ArgumentException(SR.Format(SR.CannotConvertType, typeof(CornerRadius), destinationType.FullName));
    }


    internal static string ToString(CornerRadius cr, CultureInfo cultureInfo)
    {
        var listSeparator = TokenizerHelper.GetNumericListSeparator(cultureInfo);

        return string.Create(cultureInfo, stackalloc char[64],
            $"{cr.TopLeft}{listSeparator}{cr.TopRight}{listSeparator}{cr.BottomRight}{listSeparator}{cr.BottomLeft}");
    }

    internal static CornerRadius FromString(string s, CultureInfo cultureInfo)
    {
        TokenizerHelper th = new(s, cultureInfo);
        var radii = new double[4];
        var i = 0;

        // Peel off each Length in the delimited list.
        while (th.NextToken())
        {
            if (i >= 4)
            {
                i = 5; // Set i to a bad value. 
                break;
            }

            radii[i] = double.Parse(th.GetCurrentToken(), cultureInfo);
            i++;
        }

        // We have a reasonable interpreation for one value (all four edges)
        // and four values (left, top, right, bottom).
        return i switch
        {
            1 => new CornerRadius(radii[0]),
            4 => new CornerRadius(radii[0], radii[1], radii[2], radii[3]),
            _ => throw new FormatException(SR.Format(SR.InvalidStringCornerRadius, s))
        };
    }
}