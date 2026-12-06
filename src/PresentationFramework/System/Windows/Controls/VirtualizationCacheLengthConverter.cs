// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Virtualization cache length converter implementation
//

using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using MS.Internal;

namespace System.Windows.Controls;

public class VirtualizationCacheLengthConverter : TypeConverter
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

            //  conversion from numeric type
            var value = Convert.ToDouble(source, cultureInfo);
            return new VirtualizationCacheLength(value);
        }

        throw GetConvertFromException(source);
    }

    public override object ConvertTo(ITypeDescriptorContext typeDescriptorContext, CultureInfo cultureInfo,
        object value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);

        if (value is not null
            and VirtualizationCacheLength)
        {
            var gl = (VirtualizationCacheLength)value;

            if (destinationType == typeof(string)) return ToString(gl, cultureInfo);

            if (destinationType == typeof(InstanceDescriptor))
            {
                var ci = typeof(VirtualizationCacheLength).GetConstructor([
                    typeof(double), typeof(VirtualizationCacheLengthUnit)
                ]);
                return new InstanceDescriptor(ci, new object[] { gl.CacheBeforeViewport, gl.CacheAfterViewport });
            }
        }

        throw GetConvertToException(value, destinationType);
    }


    internal static string ToString(VirtualizationCacheLength cacheLength, CultureInfo cultureInfo)
    {
        var listSeparator = TokenizerHelper.GetNumericListSeparator(cultureInfo);

        return string.Create(cultureInfo, stackalloc char[128],
            $"{cacheLength.CacheBeforeViewport}{listSeparator}{cacheLength.CacheAfterViewport}");
    }

    internal static VirtualizationCacheLength FromString(string s, CultureInfo cultureInfo)
    {
        TokenizerHelper th = new(s, cultureInfo);
        var lengths = new double[2];
        var i = 0;

        // Peel off each double in the delimited list.
        while (th.NextToken())
        {
            if (i >= 2)
            {
                i = 3; // Set i to a bad value.
                break;
            }

            lengths[i] = double.Parse(th.GetCurrentToken(), cultureInfo);
            i++;
        }

        // We have a reasonable interpreation for one value (all four edges), two values (horizontal, vertical),
        // and four values (left, top, right, bottom).
        return i switch
        {
            1 => new VirtualizationCacheLength(lengths[0]),
            2 => new VirtualizationCacheLength(lengths[0], lengths[1]), // Should allowInfinity be false ??? (Rob)
            _ => throw new FormatException(SR.Format(SR.InvalidStringVirtualizationCacheLength, s))
        };
    }
}