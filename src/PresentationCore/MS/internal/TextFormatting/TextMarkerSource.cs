// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Generated content for marker symbol
//
//


using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;

namespace MS.Internal.TextFormatting;

internal sealed class TextMarkerSource : TextSource
{
    private const char NumberSuffix = '.';

    private const string DecimalNumerics = "0123456789";
    private const string LowerLatinNumerics = "abcdefghijklmnopqrstuvwxyz";
    private const string UpperLatinNumerics = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";

    private static readonly string[][] RomanNumerics =
    [
        ["m??", "cdm", "xlc", "ivx"],
        ["M??", "CDM", "XLC", "IVX"]
    ];

    private readonly char[] _characterArray;
    private readonly TextParagraphProperties _textParagraphProperties;
    private readonly TextRunProperties _textRunProperties;

    internal TextMarkerSource(
        TextParagraphProperties textParagraphProperties,
        TextMarkerStyle markerStyle,
        int autoNumberingIndex
    )
    {
        Debug.Assert(markerStyle != TextMarkerStyle.None);

        _textParagraphProperties = textParagraphProperties;
        var defaultRunProperties = _textParagraphProperties.DefaultTextRunProperties;
        PixelsPerDip = defaultRunProperties.PixelsPerDip;
        string symbolString = null;

        if (IsKnownSymbolMarkerStyle(markerStyle))
        {
            switch (markerStyle)
            {
                case TextMarkerStyle.Disc:
                    symbolString = "\x9f"; break;

                case TextMarkerStyle.Circle:
                    symbolString = "\xa1"; break;

                case TextMarkerStyle.Square:
                    symbolString = "\x71"; break;

                case TextMarkerStyle.Box:
                    symbolString = "\xa7"; break;
            }

            var defaultTypeface = defaultRunProperties.Typeface;

            // recreate a new marker run properties based on symbol typeface e.g. Wingding
            _textRunProperties = new GenericTextRunProperties(
                new Typeface(
                    new FontFamily("Wingdings"),
                    defaultTypeface.Style,
                    defaultTypeface.Weight,
                    defaultTypeface.Stretch
                ),
                defaultRunProperties.FontRenderingEmSize,
                defaultRunProperties.FontHintingEmSize,
                PixelsPerDip,
                defaultRunProperties.TextDecorations,
                defaultRunProperties.ForegroundBrush,
                defaultRunProperties.BackgroundBrush,
                defaultRunProperties.BaselineAlignment,
                CultureMapper.GetSpecificCulture(defaultRunProperties.CultureInfo),
                null // default number substitution for culture
            );
        }
        else if (IsKnownIndexMarkerStyle(markerStyle))
        {
            // Internal client code should have already validated this.
            Debug.Assert(autoNumberingIndex > 0);

            _textRunProperties = defaultRunProperties;

            var counter = autoNumberingIndex;

            switch (markerStyle)
            {
                case TextMarkerStyle.Decimal:
                    _characterArray = ConvertNumberToString(counter, false, DecimalNumerics);
                    break;

                case TextMarkerStyle.LowerLatin:
                    _characterArray = ConvertNumberToString(counter, true, LowerLatinNumerics);
                    break;

                case TextMarkerStyle.UpperLatin:
                    _characterArray = ConvertNumberToString(counter, true, UpperLatinNumerics);
                    break;

                case TextMarkerStyle.LowerRoman:
                    symbolString = ConvertNumberToRomanString(counter, false);
                    break;

                case TextMarkerStyle.UpperRoman:
                    symbolString = ConvertNumberToRomanString(counter, true);
                    break;
            }
        }
        else
        {
            Debug.Fail("Invalid marker style");
        }

        if (symbolString != null) _characterArray = symbolString.ToCharArray();

        Debug.Assert(_characterArray != null);
    }


    public override TextRun GetTextRun(
        int textSourceCharacterIndex
    )
    {
        if (textSourceCharacterIndex < _characterArray.Length)
        {
            _textRunProperties.PixelsPerDip = PixelsPerDip;
            return new TextCharacters(
                _characterArray,
                textSourceCharacterIndex,
                _characterArray.Length - textSourceCharacterIndex,
                _textRunProperties
            );
        }

        // Because LS ignores the character for TextEndOfLine characters in marker,
        // We must return TextEndOfParagraph to termine fetching.              
        return new TextEndOfParagraph(1);
    }


    public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(
        int textSourceCharacterIndexLimit
    )
    {
        var charString = CharacterBufferRange.Empty;

        if (textSourceCharacterIndexLimit > 0)
            charString = new CharacterBufferRange(
                new CharacterBufferReference(_characterArray, 0),
                Math.Min(_characterArray.Length, textSourceCharacterIndexLimit)
            );

        return new TextSpan<CultureSpecificCharacterBufferRange>(
            textSourceCharacterIndexLimit,
            new CultureSpecificCharacterBufferRange(CultureMapper.GetSpecificCulture(_textRunProperties.CultureInfo),
                charString)
        );
    }


    public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(
        int textSourceCharacterIndex
    )
    {
        throw new NotSupportedException();
    }

    private static char[] ConvertNumberToString(int number, bool oneBased, string numericSymbols)
    {
        //  Whether zero-based or one-based numbering is used affects how we
        //  count and how we determine the maximum number of values for a
        //  given number of digits.
        //
        //  The following table illustrates how counting differs. In both
        //  cases we're using base-2 numbering (i.e., two distinct digits),
        //  but with 1-based counting each of those two digits can be a
        //  significant leading digit.
        //
        //            0-based     1-based
        //      0           0          --
        //      1           1           a
        //      2          10           b
        //      3          11          aa
        //      4         100          ab
        //      5         101          ba
        //      6         110          bb
        //      7         111         aaa
        //      8        1000         aab
        //      9        1001         aba
        //     10        1010         abb
        //     11        1011         baa
        //     12        1100         bab
        //     13        1101         bba
        //     14        1110         bbb
        //     15        1111        aaaa
        //     16       10000        aaab
        //
        //  For zero-based counting, adding a leading zero does not change
        //  the value of a number. Thus, the set of all N-digit numbers is
        //  a proper subset of the set of (N+1)-digit numbers. Thus the set
        //  of values that can be represented by N *or fewer* digits is the
        //  same as the number of combinations of exactly N digits, i.e.,
        //
        //      b ^ N
        //
        //  where b is the base of the numbering system.
        //
        //  For one-based counting, there is no zero digit. Thus, the set
        //  of N-digit numbers and the set of (N+1)-digit numbers are
        //  disjoint sets. Thus, while the number of combinations of
        //  *exactly* N digits is still b ^ N, the maximum value that
        //  can be represented by N *or fewer* digits is:
        //
        //  Max(N)
        //      where N = 1   :   b
        //      where N > 1   :   (b ^ N) + Max(N - 1)
        //
        if (oneBased)
            // Subtract 1 from 1-based numbers so we can use zero-based
            // indexing. The formula for Max(N) given above should now be
            // thought of as a limit rather than a maximum.
            --number;

        Debug.Assert(number >= 0);

        char[] result;

        var b = numericSymbols.Length;
        if (number < b)
        {
            // Optimize common case of single-digit numbers.
            result = new char[2]; // digit + suffix
            result[0] = numericSymbols[number];
            result[1] = NumberSuffix;
        }
        else
        {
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
            result = new char[digits + 1]; // digits + suffix
            result[digits] = NumberSuffix;
            for (var i = digits - 1; i >= 0; --i)
            {
                result[i] = numericSymbols[number % b];
                number = number / b - disjoint;
            }
        }

        return result;
    }

    private static string ConvertNumberToRomanString(
        int number,
        bool uppercase
    )
    {
        if (number > 3999)
            // Roman numeric string not supported
            return number.ToString(CultureInfo.InvariantCulture);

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
        string oneFiveTen
    )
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


    internal static bool IsKnownSymbolMarkerStyle(TextMarkerStyle markerStyle)
    {
        return markerStyle is TextMarkerStyle.Disc
            or TextMarkerStyle.Circle
            or TextMarkerStyle.Square
            or TextMarkerStyle.Box;
    }

    internal static bool IsKnownIndexMarkerStyle(TextMarkerStyle markerStyle)
    {
        return markerStyle is TextMarkerStyle.Decimal
            or TextMarkerStyle.LowerLatin
            or TextMarkerStyle.UpperLatin
            or TextMarkerStyle.LowerRoman
            or TextMarkerStyle.UpperRoman;
    }
}