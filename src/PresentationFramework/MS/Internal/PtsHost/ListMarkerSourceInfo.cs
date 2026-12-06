// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Information about list markers for different types of list. 
// NOTE: This logic depends on the logic used in MS.Internal.TextFormatting.TextMarkerSource.cs 
// This file must always be kept up to date with changes in TextMarkerSource
//

using System.Text;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using MS.Internal.Text;
// List
// FormattedText and Brush

// StringBuilder

namespace MS.Internal.PtsHost;

internal sealed class ListMarkerSourceInfo
{
    // Const values for marker conversion
    private static readonly char NumberSuffix = '.';
    private static readonly string DecimalNumerics = "0123456789";
    private static readonly string LowerLatinNumerics = "abcdefghijklmnopqrstuvwxyz";
    private static readonly string UpperLatinNumerics = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
    private static readonly string LargestRomanMarkerUpper = "MMMDCCCLXXXVIII";
    private static readonly string LargestRomanMarkerLower = "mmmdccclxxxviii";

    private static readonly string[][] RomanNumerics =
    [
        ["m??", "cdm", "xlc", "ivx"],
        ["M??", "CDM", "XLC", "IVX"]
    ];

    private ListMarkerSourceInfo()
    {
    }

    private static ReadOnlySpan<int> RomanNumericSizeIncrements => [1, 2, 3, 8, 18, 28, 38, 88, 188, 288, 388, 888];

    internal static Thickness CalculatePadding(List list, double lineHeight, double pixelsPerDip)
    {
        var formattedMarker = GetFormattedMarker(list, pixelsPerDip);
        var leftPadding = formattedMarker.Width + 1.5 * lineHeight;
        leftPadding = ((int)(leftPadding / lineHeight) + 1) * lineHeight;
        return new Thickness(leftPadding, 0, 0, 0);
    }

    private static FormattedText GetFormattedMarker(List list, double pixelsPerDip)
    {
        var markerString = "";
        FormattedText formattedMarker;

        if (IsKnownSymbolMarkerStyle(list.MarkerStyle))
        {
            switch (list.MarkerStyle)
            {
                case TextMarkerStyle.Disc:
                    markerString = "\x9f";
                    break;

                case TextMarkerStyle.Circle:
                    markerString = "\xa1";
                    break;

                case TextMarkerStyle.Square:
                    markerString = "\x71";
                    break;

                case TextMarkerStyle.Box:
                    markerString = "\xa7";
                    break;
            }

            // Create new formatted text with typeface using a symbol font, e.g. Wingdings
            var typeface = DynamicPropertyReader.GetModifiedTypeface(list, new FontFamily("Wingdings"));

            formattedMarker = new FormattedText(markerString, DynamicPropertyReader.GetCultureInfo(list),
                list.FlowDirection,
                typeface, list.FontSize, list.Foreground, pixelsPerDip);
        }
        else if (IsKnownIndexMarkerStyle(list.MarkerStyle))
        {
            // Assume at least one element will be added and format accordingly
            var startIndex = list.StartIndex;
            Invariant.Assert(startIndex > 0);
            var size = list.ListItems.Count;
            int highestIndex;
            if (int.MaxValue - size < startIndex)
                // Highest index will exceed max value of int. Clamp to int.MaxValue
                highestIndex = int.MaxValue;
            else
                highestIndex = size == 0 ? startIndex : startIndex + size - 1;
            switch (list.MarkerStyle)
            {
                case TextMarkerStyle.Decimal:
                    markerString = ConvertNumberToString(highestIndex, false, DecimalNumerics);
                    break;

                case TextMarkerStyle.LowerLatin:
                    markerString = ConvertNumberToString(highestIndex, true, LowerLatinNumerics);
                    break;

                case TextMarkerStyle.UpperLatin:
                    markerString = ConvertNumberToString(highestIndex, true, UpperLatinNumerics);
                    break;

                case TextMarkerStyle.LowerRoman:
                    markerString = GetStringForLargestRomanMarker(startIndex, highestIndex, false);
                    break;

                case TextMarkerStyle.UpperRoman:
                    markerString = GetStringForLargestRomanMarker(startIndex, highestIndex, true);
                    break;
            }

            // Create new formatted text using List defaulls                
            formattedMarker = new FormattedText(markerString, DynamicPropertyReader.GetCultureInfo(list),
                list.FlowDirection,
                DynamicPropertyReader.GetTypeface(list), list.FontSize, list.Foreground, pixelsPerDip);
        }
        else
        {
            // Assume a disc
            markerString = "\x9f";
            // Create new formatted text with typeface using a symbol font, e.g. Wingdings
            var typeface = DynamicPropertyReader.GetModifiedTypeface(list, new FontFamily("Wingdings"));

            formattedMarker = new FormattedText(markerString, DynamicPropertyReader.GetCultureInfo(list),
                list.FlowDirection,
                typeface, list.FontSize, list.Foreground, pixelsPerDip);
        }

        return formattedMarker;
    }

    private static string ConvertNumberToString(int number, bool oneBased, string numericSymbols)
    {
        if (oneBased)
            // Subtract 1 from 1-based numbers so we can use zero-based indexing
            --number;

        Invariant.Assert(number >= 0);

        var b = numericSymbols.Length;
        if (number < b)
            // Optimize common case of single-digit numbers.
            return new string(stackalloc char[2] // digit + suffix
            {
                numericSymbols[number],
                NumberSuffix
            });

        // Disjoint is 1 if and only if the set of numbers with N
        // digits and the set of numbers with (N+1) digits are
        // disjoint (see comment above). Otherwise it is zero.
        var disjoint = oneBased ? 1 : 0;

        // Count digits. We stop when the limit (i.e., 1 + the max value 
        // for the current number of digits) exceeds the specified number.
        var digits = 1;
        for (long limit = b, pow = b; number >= limit; ++digits)
        {
            // Neither of the following calculations can overflow because
            // we know both pow and limit are <= number (which is an int)
            // and b is at most 26.
            pow *= b;
            limit = pow + limit * disjoint;
        }

        // Build string in reverse order starting with suffix.
        return string.Create(digits + 1, (numericSymbols, number, b, disjoint), (result, state) => // digits + suffix
        {
            result[^1] = NumberSuffix;
            for (var i = result.Length - 2; i >= 0; --i)
            {
                state.number = Math.DivRem(state.number, state.b, out var remainder) - state.disjoint;
                result[i] = state.numericSymbols[remainder];
            }
        });
    }

    private static string GetStringForLargestRomanMarker(int startIndex, int highestIndex, bool uppercase)
    {
        var largestMarkerIndex = 0;
        if (highestIndex > 3999)
            // Roman numerals are 1-based and there is no accepted convention
            // for writing numbers larger than 3999. For anything larger than this,
            // we assume the largest value under 3999, which is 3888 or
            // MMMDCCCLXXXVIII. TextSourceMarker willnot support larger values anyway.
            return uppercase ? LargestRomanMarkerUpper : LargestRomanMarkerLower;

        largestMarkerIndex = GetIndexForLargestRomanMarker(startIndex, highestIndex);
        return ConvertNumberToRomanString(largestMarkerIndex, uppercase);
    }

    private static int GetIndexForLargestRomanMarker(int startIndex, int highestIndex)
    {
        var largestIndex = 0;

        if (startIndex == 1)
        {
            // Do quick search by looking only at size increments
            var thousands = highestIndex / 1000;
            highestIndex %= 1000;
            for (var i = 0; i < RomanNumericSizeIncrements.Length; i++)
            {
                Invariant.Assert(highestIndex >= RomanNumericSizeIncrements[i]);
                if (highestIndex == RomanNumericSizeIncrements[i])
                {
                    // This is the largest index. 
                    largestIndex = highestIndex;
                    break;
                }

                Invariant.Assert(highestIndex > RomanNumericSizeIncrements[i]);
                if (i < RomanNumericSizeIncrements.Length - 1)
                    if (highestIndex >= RomanNumericSizeIncrements[i + 1])
                        // Size does not lie within this increment range. Keep searching
                        continue;

                // Size is either larger than the largest increment value,
                // or lies between two increment values in which case we
                // take the lower one
                largestIndex = RomanNumericSizeIncrements[i];
                break;
            }

            if (thousands > 0)
                // M's will be added to largest index for extra thousands
                largestIndex = thousands * 1000 + largestIndex;
        }
        else
        {
            // Quick search will not work. Look at each index
            var largestIndexSize = 0;
            for (var i = startIndex; i <= highestIndex; i++)
            {
                // Format as roman string. It does not matter if we use upper or lowercase formatting here since 
                // we are only counting number of letters in each string. This is not strictly correct - 
                // III might be smaller than XX in some fonts - but we cannot format text each time.
                var romanString = ConvertNumberToRomanString(i, true);
                if (romanString.Length > largestIndexSize)
                {
                    largestIndex = i;
                    largestIndexSize = romanString.Length;
                }
            }
        }

        Invariant.Assert(largestIndex > 0);
        return largestIndex;
    }

    private static string ConvertNumberToRomanString(
        int number,
        bool uppercase)
    {
        Invariant.Assert(number <= 3999);

        StringBuilder builder = new();

        AddRomanNumeric(builder, number / 1000, RomanNumerics[uppercase ? 1 : 0][0]);
        number %= 1000;
        AddRomanNumeric(builder, number / 100, RomanNumerics[uppercase ? 1 : 0][1]);
        number %= 100;
        AddRomanNumeric(builder, number / 10, RomanNumerics[uppercase ? 1 : 0][2]);
        number %= 10;
        AddRomanNumeric(builder, number, RomanNumerics[uppercase ? 1 : 0][3]);

        builder.Append(NumberSuffix);
        return builder.ToString();
    }

    private static void AddRomanNumeric(
        StringBuilder builder,
        int number,
        string oneFiveTen)
    {
        Debug.Assert(number is >= 0 and <= 9);

        if (number is >= 1 and <= 9)
        {
            if (number is 4 or 9)
                builder.Append(oneFiveTen[0]);

            if (number == 9)
            {
                builder.Append(oneFiveTen[2]);
            }
            else
            {
                if (number >= 4)
                    builder.Append(oneFiveTen[1]);

                for (var i = number % 5; i is > 0 and < 4; i--)
                    builder.Append(oneFiveTen[0]);
            }
        }
    }

    private static bool IsKnownSymbolMarkerStyle(TextMarkerStyle markerStyle)
    {
        return markerStyle is TextMarkerStyle.Disc
            or TextMarkerStyle.Circle
            or TextMarkerStyle.Square
            or TextMarkerStyle.Box;
    }

    private static bool IsKnownIndexMarkerStyle(TextMarkerStyle markerStyle)
    {
        return markerStyle is TextMarkerStyle.Decimal
            or TextMarkerStyle.LowerLatin
            or TextMarkerStyle.UpperLatin
            or TextMarkerStyle.LowerRoman
            or TextMarkerStyle.UpperRoman;
    }
}