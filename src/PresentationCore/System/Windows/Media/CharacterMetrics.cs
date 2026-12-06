// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Globalization;
using StringBuilder = System.Text.StringBuilder;
using CompositeFontParser = MS.Internal.FontFace.CompositeFontParser;
using Constants = MS.Internal.TextFormatting.Constants;

namespace System.Windows.Media;

public class CharacterMetrics
{
    private const int NumFields = (int)FieldIndex.BottomSideBearing + 1;
    private const int NumRequiredFields = (int)FieldIndex.BlackBoxHeight + 1;

    private const int HashMultiplier = 101;

    public CharacterMetrics()
    {
    }

    public CharacterMetrics(string metrics)
    {
        ArgumentNullException.ThrowIfNull(metrics);
        Metrics = metrics;
    }

    public string Metrics
    {
        get
        {
            StringBuilder s = new();

            // The following fields are required.
            s.Append(BlackBoxWidth.ToString(Markup.TypeConverterHelper.InvariantEnglishUS));
            s.Append(',');
            s.Append(BlackBoxHeight.ToString(Markup.TypeConverterHelper.InvariantEnglishUS));

            // Index of the last field we added to the string; this tells us how many commas to
            // insert before the next optional field we add.
            var lastIndex = (int)FieldIndex.BlackBoxHeight;

            // The following fields are optional, but must be in ascending order of field index.
            AppendField(Baseline, FieldIndex.Baseline, ref lastIndex, s);
            AppendField(LeftSideBearing, FieldIndex.LeftSideBearing, ref lastIndex, s);
            AppendField(RightSideBearing, FieldIndex.RightSideBearing, ref lastIndex, s);
            AppendField(TopSideBearing, FieldIndex.TopSideBearing, ref lastIndex, s);
            AppendField(BottomSideBearing, FieldIndex.BottomSideBearing, ref lastIndex, s);

            return s.ToString();
        }

        set
        {
            var metrics = ParseMetrics(value);

            // Validate all the values before we assign to any field.
            CompositeFontParser.VerifyNonNegativeMultiplierOfEm(nameof(BlackBoxWidth),
                ref metrics[(int)FieldIndex.BlackBoxWidth]);
            CompositeFontParser.VerifyNonNegativeMultiplierOfEm(nameof(BlackBoxHeight),
                ref metrics[(int)FieldIndex.BlackBoxHeight]);
            CompositeFontParser.VerifyMultiplierOfEm(nameof(Baseline), ref metrics[(int)FieldIndex.Baseline]);
            CompositeFontParser.VerifyMultiplierOfEm(nameof(LeftSideBearing),
                ref metrics[(int)FieldIndex.LeftSideBearing]);
            CompositeFontParser.VerifyMultiplierOfEm(nameof(RightSideBearing),
                ref metrics[(int)FieldIndex.RightSideBearing]);
            CompositeFontParser.VerifyMultiplierOfEm(nameof(TopSideBearing),
                ref metrics[(int)FieldIndex.TopSideBearing]);
            CompositeFontParser.VerifyMultiplierOfEm(nameof(BottomSideBearing),
                ref metrics[(int)FieldIndex.BottomSideBearing]);

            var horizontalAdvance = metrics[(int)FieldIndex.BlackBoxWidth]
                                    + metrics[(int)FieldIndex.LeftSideBearing]
                                    + metrics[(int)FieldIndex.RightSideBearing];
            if (horizontalAdvance < 0)
                throw new ArgumentException(SR.CharacterMetrics_NegativeHorizontalAdvance);

            var verticalAdvance = metrics[(int)FieldIndex.BlackBoxHeight]
                                  + metrics[(int)FieldIndex.TopSideBearing]
                                  + metrics[(int)FieldIndex.BottomSideBearing];
            if (verticalAdvance < 0)
                throw new ArgumentException(SR.CharacterMetrics_NegativeVerticalAdvance);

            // Set all the properties.
            BlackBoxWidth = metrics[(int)FieldIndex.BlackBoxWidth];
            BlackBoxHeight = metrics[(int)FieldIndex.BlackBoxHeight];
            Baseline = metrics[(int)FieldIndex.Baseline];
            LeftSideBearing = metrics[(int)FieldIndex.LeftSideBearing];
            RightSideBearing = metrics[(int)FieldIndex.RightSideBearing];
            TopSideBearing = metrics[(int)FieldIndex.TopSideBearing];
            BottomSideBearing = metrics[(int)FieldIndex.BottomSideBearing];
        }
    }


    public double BlackBoxWidth { get; private set; }

    public double BlackBoxHeight { get; private set; }

    public double Baseline { get; private set; }

    public double LeftSideBearing { get; private set; }

    public double RightSideBearing { get; private set; }

    public double TopSideBearing { get; private set; }

    public double BottomSideBearing { get; private set; }

    private static void AppendField(double value, FieldIndex fieldIndex, ref int lastIndex, StringBuilder s)
    {
        if (value != 0)
        {
            s.Append(',', (int)fieldIndex - lastIndex);
            lastIndex = (int)fieldIndex;
            s.Append(value.ToString(Markup.TypeConverterHelper.InvariantEnglishUS));
        }
    }

    private static double[] ParseMetrics(string s)
    {
        var metrics = new double[NumFields];

        int i = 0, fieldIndex = 0;
        for (;;)
        {
            // Let i be first non-whitespace character or end-of-string.
            while (i < s.Length && s[i] == ' ')
                ++i;

            // Let j be delimiter or end-of-string.
            var j = i;
            while (j < s.Length && s[j] != ',')
                ++j;

            // Let k be end-of-field without trailing whitespace.
            var k = j;
            while (k > i && s[k - 1] == ' ')
                --k;

            if (k > i)
            {
                // Non-empty field; convert it to double.
                var field = s.AsSpan(i, k - i);
                if (!double.TryParse(
                        field,
                        NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                        Markup.TypeConverterHelper.InvariantEnglishUS,
                        out metrics[fieldIndex]
                    ))
                    throw new ArgumentException(SR.Format(SR.CannotConvertStringToType, field.ToString(), "double"));
            }
            else if (fieldIndex < NumRequiredFields)
            {
                // Empty field; make sure it's an optional one.
                throw new ArgumentException(SR.CharacterMetrics_MissingRequiredField);
            }

            ++fieldIndex;

            if (j < s.Length)
            {
                // There's a comma so check if we've exceeded the number of fields.
                if (fieldIndex == NumFields)
                    throw new ArgumentException(SR.CharacterMetrics_TooManyFields);

                // Initialize character index for next iteration.
                i = j + 1;
            }
            else
            {
                // No more fields; check if we have all required fields.
                if (fieldIndex < NumRequiredFields)
                    throw new ArgumentException(SR.CharacterMetrics_MissingRequiredField);

                break;
            }
        }

        return metrics;
    }


    public override bool Equals(object obj)
    {
        return obj is CharacterMetrics other &&
               other.BlackBoxWidth == BlackBoxWidth &&
               other.BlackBoxHeight == BlackBoxHeight &&
               other.LeftSideBearing == LeftSideBearing &&
               other.RightSideBearing == RightSideBearing &&
               other.TopSideBearing == TopSideBearing &&
               other.BottomSideBearing == BottomSideBearing;
    }

    public override int GetHashCode()
    {
        var hash = (int)(BlackBoxWidth * Constants.DefaultRealToIdeal);
        hash = hash * HashMultiplier + (int)(BlackBoxHeight * Constants.DefaultRealToIdeal);
        hash = hash * HashMultiplier + (int)(Baseline * Constants.DefaultRealToIdeal);
        hash = hash * HashMultiplier + (int)(LeftSideBearing * Constants.DefaultRealToIdeal);
        hash = hash * HashMultiplier + (int)(RightSideBearing * Constants.DefaultRealToIdeal);
        hash = hash * HashMultiplier + (int)(TopSideBearing * Constants.DefaultRealToIdeal);
        hash = hash * HashMultiplier + (int)(BottomSideBearing * Constants.DefaultRealToIdeal);
        return hash;
    }

    private enum FieldIndex
    {
        BlackBoxWidth,
        BlackBoxHeight,
        Baseline,
        LeftSideBearing,
        RightSideBearing,
        TopSideBearing,
        BottomSideBearing
    }
}