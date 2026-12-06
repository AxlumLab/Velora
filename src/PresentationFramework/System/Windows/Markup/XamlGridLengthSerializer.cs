// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//   XamlSerializer used to persist GridLength structures in Baml
//

using System.Globalization;
using System.IO;
using MS.Internal;

#if PBTCOMPILER
namespace MS.Internal.Markup
#else
namespace System.Windows.Markup;
#endif

internal class XamlGridLengthSerializer : XamlSerializer
{
    //  Note: keep this array in sync with the GridUnitType enum
    private static readonly string[] UnitStrings = ["auto", "px", "*"];

    private XamlGridLengthSerializer()
    {
    }


    //
    //  Format of serialized data:
    //  first byte   other bytes      format
    //  0AAAAAAA     none             Amount [0 - 127] in AAAAAAA, Pixel GridUnitType
    //  100XXUUU     one byte         Amount in byte [0 - 255], GridUnitType in UUU
    //  110XXUUU     two bytes        Amount in int16 , GridUnitType in UUU
    //  101XXUUU     four bytes       Amount in int32 , GridUnitType in UUU
    //  111XXUUU     eight bytes      Amount in double, GridUnitType in UUU
    //
    public override bool ConvertStringToCustomBinary(
        BinaryWriter writer, // Writer into the baml stream
        string stringValue) // String to convert
    {
        ArgumentNullException.ThrowIfNull(writer);

        FromString(stringValue, TypeConverterHelper.InvariantEnglishUS,
            out var value, out var gridUnitType);

        var unitAndFlags = (byte)gridUnitType;
        var intAmount = (int)value;

        if (intAmount == value)
        {
            //
            //  0 - 127 and Pixel
            //
            if (intAmount <= 127
                && intAmount >= 0
                && gridUnitType == GridUnitType.Pixel)
            {
                writer.Write((byte)intAmount);
            }
            //
            //  unsigned byte
            //
            else if (intAmount is <= 255
                     and >= 0)
            {
                writer.Write((byte)(0x80 | unitAndFlags));
                writer.Write((byte)intAmount);
            }
            //
            //  signed short integer
            //
            else if (intAmount is <= 32767
                     and >= -32768)
            {
                writer.Write((byte)(0xC0 | unitAndFlags));
                writer.Write((short)intAmount);
            }
            //
            //  signed integer
            //
            else
            {
                writer.Write((byte)(0xA0 | unitAndFlags));
                writer.Write(intAmount);
            }
        }
        //
        //  double
        //
        else
        {
            writer.Write((byte)(0xE0 | unitAndFlags));
            writer.Write(value);
        }

        return true;
    }

    public override object ConvertCustomBinaryToObject(
        BinaryReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);

        GridUnitType unitType;
        double unitValue;
        var unitAndFlags = reader.ReadByte();

        if ((unitAndFlags & 0x80) == 0)
        {
            unitType = GridUnitType.Pixel;
            unitValue = unitAndFlags;
        }
        else
        {
            unitType = (GridUnitType)(unitAndFlags & 0x1F);
            var flags = (byte)(unitAndFlags & 0xE0);

            if (flags == 0x80)
                unitValue = reader.ReadByte();
            else if (flags == 0xC0)
                unitValue = reader.ReadInt16();
            else if (flags == 0xA0)
                unitValue = reader.ReadInt32();
            else
                unitValue = reader.ReadDouble();
        }

        return new GridLength(unitValue, unitType);
    }


    // Parse a GridLength from a string given the CultureInfo.
    internal static void FromString(
        string s,
        CultureInfo cultureInfo,
        out double value,
        out GridUnitType unit)
    {
        var valueSpan = s.AsSpan().Trim();

        value = 0.0;
        unit = GridUnitType.Pixel;

        int i;
        var strLenUnit = 0;
        var unitFactor = 1.0;

        //  this is where we would handle trailing whitespace on the input string.
        //  peel [unit] off the end of the string
        i = 0;

        if (valueSpan.Equals(UnitStrings[i], StringComparison.OrdinalIgnoreCase))
        {
            strLenUnit = UnitStrings[i].Length;
            unit = (GridUnitType)i;
        }
        else
        {
            for (i = 1; i < UnitStrings.Length; ++i)
                //  Note: this is NOT a culture specific comparison.
                //  this is by design: we want the same unit string table to work across all cultures.
                if (valueSpan.EndsWith(UnitStrings[i], StringComparison.OrdinalIgnoreCase))
                {
                    strLenUnit = UnitStrings[i].Length;
                    unit = (GridUnitType)i;
                    break;
                }
        }

        //  we couldn't match a real unit from GridUnitTypes.
        //  try again with a converter-only unit (a pixel equivalent).
        if (i >= UnitStrings.Length)
            if (PixelUnit.TryParsePixelPerInch(valueSpan, out var pixelUnit)
                || PixelUnit.TryParsePixelPerCentimeter(valueSpan, out pixelUnit)
                || PixelUnit.TryParsePixelPerPoint(valueSpan, out pixelUnit))
            {
                strLenUnit = pixelUnit.Name.Length;
                unitFactor = pixelUnit.Factor;
            }

        //  this is where we would handle leading whitespace on the input string.
        //  this is also where we would handle whitespace between [value] and [unit].
        //  check if we don't have a [value].  This is acceptable for certain UnitTypes.
        if (valueSpan.Length == strLenUnit
            && unit is GridUnitType.Auto or GridUnitType.Star)
        {
            value = 1;
        }
        //  we have a value to parse.
        else
        {
            Debug.Assert(unit == GridUnitType.Pixel
                         || DoubleUtil.AreClose(unitFactor, 1.0));

            var valueString = valueSpan[..^strLenUnit];
            value = double.Parse(valueString, cultureInfo) * unitFactor;
        }
    }
}