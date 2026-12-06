// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//   XamlSerializer used to persist FigureLength structures in Baml
//

using System.Globalization;
using System.IO;
using MS.Internal;

#if PBTCOMPILER
namespace MS.Internal.Markup
#else
namespace System.Windows.Markup;
#endif

internal class XamlFigureLengthSerializer : XamlSerializer
{
    //  Note: keep this array in sync with the FigureUnitType enum
    private static readonly FigureUnitTypeStringConvert[] UnitStrings =
    [
        new("auto", FigureUnitType.Auto),
        new("px", FigureUnitType.Pixel),
        new("column", FigureUnitType.Column),
        new("columns", FigureUnitType.Column),
        new("content", FigureUnitType.Content),
        new("page", FigureUnitType.Page)
    ];

    private XamlFigureLengthSerializer()
    {
    }


    //
    //  Format of serialized data:
    //  first byte   other bytes      format
    //  0AAAAAAA     none             Amount [0 - 127] in AAAAAAA, Pixel FigureUnitType
    //  100XXUUU     one byte         Amount in byte [0 - 255], FigureUnitType in UUU
    //  110XXUUU     two bytes        Amount in int16 , FigureUnitType in UUU
    //  101XXUUU     four bytes       Amount in int32 , FigureUnitType in UUU
    //  111XXUUU     eight bytes      Amount in double, FigureUnitType in UUU
    //
    public override bool ConvertStringToCustomBinary(
        BinaryWriter writer, // Writer into the baml stream
        string stringValue) // String to convert
    {
        ArgumentNullException.ThrowIfNull(writer);

        FromString(stringValue, TypeConverterHelper.InvariantEnglishUS,
            out var value, out var figureUnitType);

        var unitAndFlags = (byte)figureUnitType;
        var intAmount = (int)value;

        if (intAmount == value)
        {
            //
            //  0 - 127 and Pixel
            //
            if (intAmount <= 127
                && intAmount >= 0
                && figureUnitType == FigureUnitType.Pixel)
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

        FigureUnitType unitType;
        double unitValue;
        var unitAndFlags = reader.ReadByte();

        if ((unitAndFlags & 0x80) == 0)
        {
            unitType = FigureUnitType.Pixel;
            unitValue = unitAndFlags;
        }
        else
        {
            unitType = (FigureUnitType)(unitAndFlags & 0x1F);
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

        return new FigureLength(unitValue, unitType);
    }


    // Parse a FigureLength from a string given the CultureInfo.
    internal static void FromString(
        string s,
        CultureInfo cultureInfo,
        out double value,
        out FigureUnitType unit)
    {
        var valueSpan = s.AsSpan().Trim();

        value = 0.0;
        unit = FigureUnitType.Pixel;

        int i;
        var strLenUnit = 0;
        var unitFactor = 1.0;

        //  this is where we would handle trailing whitespace on the input string.
        //  peel [unit] off the end of the string
        i = 0;

        if (valueSpan.Equals(UnitStrings[i].Name, StringComparison.OrdinalIgnoreCase))
        {
            strLenUnit = UnitStrings[i].Name.Length;
            unit = UnitStrings[i].UnitType;
        }
        else
        {
            for (i = 1; i < UnitStrings.Length; ++i)
                //  Note: this is NOT a culture specific comparison.
                //  this is by design: we want the same unit string table to work across all cultures.
                if (valueSpan.EndsWith(UnitStrings[i].Name, StringComparison.OrdinalIgnoreCase))
                {
                    strLenUnit = UnitStrings[i].Name.Length;
                    unit = UnitStrings[i].UnitType;
                    break;
                }
        }

        //  we couldn't match a real unit from FigureUnitTypes.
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
        if (valueSpan.Length == strLenUnit && unit != FigureUnitType.Pixel)

        {
            value = 1;
        }
        //  we have a value to parse.
        else
        {
            Debug.Assert(unit == FigureUnitType.Pixel
                         || DoubleUtil.AreClose(unitFactor, 1.0));

            var valueString = valueSpan[..^strLenUnit];
            value = double.Parse(valueString, cultureInfo) * unitFactor;
        }
    }


    private struct FigureUnitTypeStringConvert
    {
        internal FigureUnitTypeStringConvert(string name, FigureUnitType unitType)
        {
            Name = name;
            UnitType = unitType;
        }

        internal readonly string Name;
        internal readonly FigureUnitType UnitType;
    }
}