// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//  Synopsis: Implements class Parsers for internal use of type converters

using System.ComponentModel;
using System.Windows.Media;

namespace MS.Internal;

internal static partial class Parsers
{
    private const int s_zeroChar = '0';
    private const int s_aLower = 'a';
    private const int s_aUpper = 'A';

    internal const string s_ContextColor = "ContextColor ";
    internal const string s_ContextColorNoSpace = "ContextColor";

    private static int ParseHexChar(char c)
    {
        var intChar = (int)c;

        if (intChar is >= s_zeroChar and <= s_zeroChar + 9) return intChar - s_zeroChar;

        if (intChar is >= s_aLower and <= s_aLower + 5) return intChar - s_aLower + 10;

        if (intChar is >= s_aUpper and <= s_aUpper + 5) return intChar - s_aUpper + 10;
        throw new FormatException(SR.Parsers_IllegalToken);
    }

    private static Color ParseHexColor(string trimmedColor)
    {
        int a, r, g, b;
        a = 255;

        if (trimmedColor.Length > 7)
        {
            a = ParseHexChar(trimmedColor[1]) * 16 + ParseHexChar(trimmedColor[2]);
            r = ParseHexChar(trimmedColor[3]) * 16 + ParseHexChar(trimmedColor[4]);
            g = ParseHexChar(trimmedColor[5]) * 16 + ParseHexChar(trimmedColor[6]);
            b = ParseHexChar(trimmedColor[7]) * 16 + ParseHexChar(trimmedColor[8]);
        }
        else if (trimmedColor.Length > 5)
        {
            r = ParseHexChar(trimmedColor[1]) * 16 + ParseHexChar(trimmedColor[2]);
            g = ParseHexChar(trimmedColor[3]) * 16 + ParseHexChar(trimmedColor[4]);
            b = ParseHexChar(trimmedColor[5]) * 16 + ParseHexChar(trimmedColor[6]);
        }
        else if (trimmedColor.Length > 4)
        {
            a = ParseHexChar(trimmedColor[1]);
            a += a * 16;
            r = ParseHexChar(trimmedColor[2]);
            r += r * 16;
            g = ParseHexChar(trimmedColor[3]);
            g += g * 16;
            b = ParseHexChar(trimmedColor[4]);
            b += b * 16;
        }
        else
        {
            r = ParseHexChar(trimmedColor[1]);
            r += r * 16;
            g = ParseHexChar(trimmedColor[2]);
            g += g * 16;
            b = ParseHexChar(trimmedColor[3]);
            b += b * 16;
        }

        return Color.FromArgb((byte)a, (byte)r, (byte)g, (byte)b);
    }

    private static Color ParseContextColor(string trimmedColor, IFormatProvider formatProvider,
        ITypeDescriptorContext context)
    {
        if (!trimmedColor.StartsWith(s_ContextColor, StringComparison.OrdinalIgnoreCase))
            throw new FormatException(SR.Parsers_IllegalToken);

        var tokens = trimmedColor[s_ContextColor.Length..];
        tokens = tokens.Trim();
        var preSplit = tokens.Split(' ');
        if (preSplit.Length < 2) throw new FormatException(SR.Parsers_IllegalToken);

        tokens = tokens[preSplit[0].Length..];

        TokenizerHelper th = new(tokens, formatProvider);
        var split = tokens.Split([',', ' '], StringSplitOptions.RemoveEmptyEntries);
        var numTokens = split.Length;

        var alpha = Convert.ToSingle(th.NextTokenRequired(), formatProvider);

        var values = new float[numTokens - 1];

        for (var i = 0; i < numTokens - 1; i++) values[i] = Convert.ToSingle(th.NextTokenRequired(), formatProvider);

        var profileString = preSplit[0];

        var uriHolder = TypeConverterHelper.GetUriFromUriContext(context, profileString);

        Uri profileUri;

        if (uriHolder.BaseUri != null)
            profileUri = new Uri(uriHolder.BaseUri, uriHolder.OriginalUri);
        else
            profileUri = uriHolder.OriginalUri;

        var result = Color.FromAValues(alpha, values, profileUri);

        // If the number of color values found does not match the number of channels in the profile, we must throw
        if (result.ColorContext.NumChannels != values.Length) throw new FormatException(SR.Parsers_IllegalToken);

        return result;
    }

    private static Color ParseScRgbColor(string trimmedColor, IFormatProvider formatProvider)
    {
        if (!trimmedColor.StartsWith("sc#", StringComparison.Ordinal))
            throw new FormatException(SR.Parsers_IllegalToken);

        var tokens = trimmedColor[3..];

        // The tokenizer helper will tokenize a list based on the IFormatProvider.
        TokenizerHelper th = new(tokens, formatProvider);
        var values = new float[4];

        for (var i = 0; i < 3; i++) values[i] = Convert.ToSingle(th.NextTokenRequired(), formatProvider);

        if (th.NextToken())
        {
            values[3] = Convert.ToSingle(th.GetCurrentToken(), formatProvider);

            // We should be out of tokens at this point
            if (th.NextToken()) throw new FormatException(SR.Parsers_IllegalToken);

            return Color.FromScRgb(values[0], values[1], values[2], values[3]);
        }

        return Color.FromScRgb(1.0f, values[0], values[1], values[2]);
    }

    internal static Color ParseColor(string color, IFormatProvider formatProvider)
    {
        return ParseColor(color, formatProvider, null);
    }

    internal static Color ParseColor(string color, IFormatProvider formatProvider, ITypeDescriptorContext context)
    {
        var trimmedColor = KnownColors.MatchColor(color, out var isPossibleKnowColor, out var isNumericColor,
            out var isContextColor, out var isScRgbColor);

        if (!isPossibleKnowColor &&
            !isNumericColor &&
            !isScRgbColor &&
            !isContextColor)
            throw new FormatException(SR.Parsers_IllegalToken);

        //Is it a number?
        if (isNumericColor) return ParseHexColor(trimmedColor);

        if (isContextColor) return ParseContextColor(trimmedColor, formatProvider, context);

        if (isScRgbColor) return ParseScRgbColor(trimmedColor, formatProvider);

        var kc = KnownColors.ColorStringToKnownColor(trimmedColor);

        if (kc == KnownColor.UnknownColor) throw new FormatException(SR.Parsers_IllegalToken);

        return Color.FromUInt32((uint)kc);
    }

    internal static Brush ParseBrush(string brush, IFormatProvider formatProvider, ITypeDescriptorContext context)
    {
        var trimmedColor = KnownColors.MatchColor(brush, out var isPossibleKnownColor, out var isNumericColor,
            out var isContextColor, out var isScRgbColor);

        if (trimmedColor.Length == 0) throw new FormatException(SR.Parser_Empty);

        // Note that because trimmedColor is exactly brush.Trim() we don't have to worry about
        // extra tokens as we do with TokenizerHelper.  If we return one of the solid color
        // brushes then the ParseColor routine (or ColorStringToKnownColor) matched the entire
        // input.
        if (isNumericColor) return new SolidColorBrush(ParseHexColor(trimmedColor));

        if (isContextColor) return new SolidColorBrush(ParseContextColor(trimmedColor, formatProvider, context));

        if (isScRgbColor) return new SolidColorBrush(ParseScRgbColor(trimmedColor, formatProvider));

        if (isPossibleKnownColor)
        {
            var scp = KnownColors.ColorStringToKnownBrush(trimmedColor);

            if (scp != null) return scp;
        }

        // If it's not a color, so the content is illegal.
        throw new FormatException(SR.Parsers_IllegalToken);
    }


    internal static Transform ParseTransform(
        string transformString,
        IFormatProvider formatProvider)
    {
        var matrix = Matrix.Parse(transformString);

        return new MatrixTransform(matrix);
    }

    internal static PathFigureCollection ParsePathFigureCollection(
        string pathString,
        IFormatProvider formatProvider)
    {
        PathStreamGeometryContext context = new();

        AbbreviatedGeometryParser parser = new();

        parser.ParseToGeometryContext(context, pathString, 0);

        var pathGeometry = context.GetPathGeometry();

        return pathGeometry.Figures;
    }
}