// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using MS.Internal;

namespace System.Windows.Controls;

public class DataGridLengthConverter : TypeConverter
{
    private const int NumDescriptiveUnits = 3;

    private static readonly string[] _unitStrings = ["auto", "px", "sizetocells", "sizetoheader", "*"];

    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
    {
        // We can only handle strings, integral and floating types
        var tc = Type.GetTypeCode(sourceType);
        return tc switch
        {
            TypeCode.String or TypeCode.Decimal or TypeCode.Single or TypeCode.Double or TypeCode.Int16
                or TypeCode.Int32 or TypeCode.Int64 or TypeCode.UInt16 or TypeCode.UInt32 or TypeCode.UInt64
                or TypeCode.Byte => true,
            _ => false
        };
    }

    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        return destinationType == typeof(string) || destinationType == typeof(InstanceDescriptor);
    }

    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        if (value != null)
        {
            if (value is string stringSource)
                // Convert from string
                return ConvertFromString(stringSource, culture);

            // Conversion from numeric type
            DataGridLengthUnitType type;
            var doubleValue = Convert.ToDouble(value, culture);

            if (double.IsNaN(doubleValue))
            {
                // This allows for conversion from Width / Height = "Auto" 
                doubleValue = 1.0;
                type = DataGridLengthUnitType.Auto;
            }
            else
            {
                type = DataGridLengthUnitType.Pixel;
            }

            if (!double.IsInfinity(doubleValue)) return new DataGridLength(doubleValue, type);
        }

        // The default exception to throw in ConvertFrom
        throw GetConvertFromException(value);
    }

    public override object ConvertTo(
        ITypeDescriptorContext context,
        CultureInfo culture,
        object value,
        Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);

        if (value is not null and DataGridLength)
        {
            var length = (DataGridLength)value;

            if (destinationType == typeof(string)) return ConvertToString(length, culture);

            if (destinationType == typeof(InstanceDescriptor))
            {
                var ci = typeof(DataGridLength).GetConstructor([typeof(double), typeof(DataGridLengthUnitType)]);
                return new InstanceDescriptor(ci, new object[] { length.Value, length.UnitType });
            }
        }

        // The default exception to throw from ConvertTo
        throw GetConvertToException(value, destinationType);
    }

    internal static string ConvertToString(DataGridLength length, CultureInfo cultureInfo)
    {
        return length.UnitType switch
        {
            DataGridLengthUnitType.Auto or DataGridLengthUnitType.SizeToCells or DataGridLengthUnitType.SizeToHeader =>
                length.UnitType.ToString(),
            // Star has one special case when value is "1.0" in which the value can be dropped.
            DataGridLengthUnitType.Star => DoubleUtil.IsOne(length.Value)
                ? "*"
                : $"{Convert.ToString(length.Value, cultureInfo)}*",
            // Print out the numeric value. "px" can be omitted.
            _ => Convert.ToString(length.Value, cultureInfo)
        };
    }

    private static DataGridLength ConvertFromString(string s, CultureInfo cultureInfo)
    {
        var valueSpan = s.AsSpan().Trim();

        // Check if the string matches any of the descriptive unit types.
        // In these cases, there is no need to parse a value.
        for (var i = 0; i < NumDescriptiveUnits; i++)
        {
            var unitString = _unitStrings[i];
            if (valueSpan.Equals(unitString, StringComparison.OrdinalIgnoreCase))
                return new DataGridLength(1.0, (DataGridLengthUnitType)i);
        }

        var value = 0.0;
        var unit = DataGridLengthUnitType.Pixel;
        var strLenUnit = 0;
        var unitFactor = 1.0;

        // Check if the string contains a non-descriptive unit at the end.
        var numUnitStrings = _unitStrings.Length;
        for (var i = NumDescriptiveUnits; i < numUnitStrings; i++)
        {
            var unitString = _unitStrings[i];

            // Note: This is NOT a culture specific comparison.
            // This is by design: we want the same unit string table to work across all cultures.
            if (valueSpan.EndsWith(unitString, StringComparison.OrdinalIgnoreCase))
            {
                strLenUnit = unitString.Length;
                unit = (DataGridLengthUnitType)i;
                break;
            }
        }

        // Couldn't match a standard unit type, try a non-standard unit type.
        if (strLenUnit == 0)
            if (PixelUnit.TryParsePixelPerInch(valueSpan, out var pixelUnit)
                || PixelUnit.TryParsePixelPerCentimeter(valueSpan, out pixelUnit)
                || PixelUnit.TryParsePixelPerPoint(valueSpan, out pixelUnit))
            {
                strLenUnit = pixelUnit.Name.Length;
                unitFactor = pixelUnit.Factor;
            }

        // Check if there is a numerical value to parse
        if (valueSpan.Length == strLenUnit)
        {
            // There is no numerical value to parse
            if (unit == DataGridLengthUnitType.Star)
                // Star's value defaults to 1. Anyone else would be 0.
                value = 1.0;
        }
        else
        {
            // Parse a numerical value
            Debug.Assert(
                unit == DataGridLengthUnitType.Pixel || DoubleUtil.AreClose(unitFactor, 1.0),
                "unitFactor should not be other than 1.0 unless the unit type is Pixel.");

            var valueString = valueSpan[..^strLenUnit];
            value = double.Parse(valueString, cultureInfo) * unitFactor;
        }

        return new DataGridLength(value, unit);
    }
}