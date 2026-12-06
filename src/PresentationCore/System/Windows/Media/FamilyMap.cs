// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Globalization;
using System.Text;
using System.Windows.Markup;
using MS.Internal.FontFace;

namespace System.Windows.Media;

public class FontFamilyMap
{
    internal const int LastUnicodeScalar = 0x10ffff;
    private static readonly Range[] _defaultRanges = [new(0, LastUnicodeScalar)];

    internal static readonly FontFamilyMap Default = new(
        0,
        LastUnicodeScalar,
        null, // any language
        null, // Target
        1.0 // Scale
    );

    private XmlLanguage _language;
    private double _scaleInEm;

    public FontFamilyMap()
        : this(
            0,
            LastUnicodeScalar,
            null, // any language
            null, // Target
            1.0 // Scale
        )
    {
    }


    internal FontFamilyMap(
        int firstChar,
        int lastChar,
        XmlLanguage language,
        string targetFamilyName,
        double scaleInEm
    )
    {
        if (firstChar == 0 && lastChar == LastUnicodeScalar)
            Ranges = _defaultRanges;
        else
            Ranges = [new Range(firstChar, lastChar)];

        _language = language;
        _scaleInEm = scaleInEm;
        Target = targetFamilyName;
    }


    [DesignerSerializationOptions(DesignerSerializationOptions.SerializeAsAttribute)]
    public string Unicode
    {
        get
        {
            StringBuilder sb = new();

            for (var i = 0; i < Ranges.Length; ++i)
            {
                if (i != 0) sb.Append(',');
                sb.AppendFormat(NumberFormatInfo.InvariantInfo, "{0:x4}-{1:x4}", Ranges[i].First, Ranges[i].Last);
            }

            return sb.ToString();
        }

        set
        {
            ArgumentNullException.ThrowIfNull(value);

            Ranges = ParseUnicodeRanges(value);
        }
    }

    [DesignerSerializationOptions(DesignerSerializationOptions.SerializeAsAttribute)]
    public string Target { get; set; }


    public double Scale
    {
        get => _scaleInEm;

        set
        {
            CompositeFontParser.VerifyPositiveMultiplierOfEm(nameof(Scale), ref value);
            _scaleInEm = value;
        }
    }


    public XmlLanguage Language
    {
        get => _language;

        set
        {
            _language = value == XmlLanguage.Empty ? null : value;
            _language = value;
        }
    }


    internal bool IsSimpleFamilyMap =>
        _language == null &&
        _scaleInEm == 1.0 &&
        Ranges == _defaultRanges;

    internal Range[] Ranges { get; private set; }


    internal static bool MatchLanguage(XmlLanguage familyMapLanguage, XmlLanguage language)
    {
        // If there is no family map langue, the family map applies to any language.
        if (familyMapLanguage == null) return true;

        if (language != null) return familyMapLanguage.RangeIncludes(language);

        return false;
    }

    internal static bool MatchCulture(XmlLanguage familyMapLanguage, CultureInfo culture)
    {
        // If there is no family map langue, the family map applies to any language.
        if (familyMapLanguage == null) return true;

        if (culture != null) return familyMapLanguage.RangeIncludes(culture);

        return false;
    }

    private static void ThrowInvalidUnicodeRange()
    {
        throw new FormatException(SR.CompositeFontInvalidUnicodeRange);
    }

    private static Range[] ParseUnicodeRanges(string unicodeRanges)
    {
        List<Range> ranges = new(3);
        var index = 0;
        while (index < unicodeRanges.Length)
        {
            if (!ParseHexNumber(unicodeRanges, ref index, out var firstNum)) ThrowInvalidUnicodeRange();

            var lastNum = firstNum;

            if (index < unicodeRanges.Length)
            {
                if (unicodeRanges[index] == '?')
                {
                    do
                    {
                        firstNum *= 16;
                        lastNum = lastNum * 16 + 0x0F;
                        index++;
                    } while (
                        index < unicodeRanges.Length &&
                        unicodeRanges[index] == '?' &&
                        lastNum <= LastUnicodeScalar);
                }
                else if (unicodeRanges[index] == '-')
                {
                    index++; // pass '-' character
                    if (!ParseHexNumber(unicodeRanges, ref index, out lastNum)) ThrowInvalidUnicodeRange();
                }
            }

            if (firstNum > lastNum ||
                lastNum > LastUnicodeScalar ||
                (index < unicodeRanges.Length && unicodeRanges[index] != ','))
                ThrowInvalidUnicodeRange();

            ranges.Add(new Range(firstNum, lastNum));

            index++; // ranges seperator comma
        }

        return [.. ranges];
    }

    internal static bool ParseHexNumber(string numString, ref int index, out int number)
    {
        while (index < numString.Length && numString[index] == ' ') index++;

        var startIndex = index;

        number = 0;

        while (index < numString.Length)
        {
            var n = (int)numString[index];
            if (n is >= '0' and <= '9')
            {
                number = number * 0x10 + (n - '0');
                index++;
            }
            else
            {
                n |= 0x20; // [A-F] --> [a-f]
                if (n is >= 'a' and <= 'f')
                {
                    number = number * 0x10 + (n - ('a' - 10));
                    index++;
                }
                else
                {
                    break;
                }
            }
        }

        var retValue = index > startIndex;

        while (index < numString.Length && numString[index] == ' ') index++;

        return retValue;
    }


    internal bool InRange(int ch)
    {
        for (var i = 0; i < Ranges.Length; i++)
        {
            var r = Ranges[i];
            if (r.InRange(ch))
                return true;
        }

        return false;
    }


    internal class Range
    {
        internal Range(
            int first,
            int last
        )
        {
            Debug.Assert(first <= last);
            First = first;
            Delta = (uint)(last - First); // used in range testing
        }

        internal int First { get; }

        internal int Last => First + (int)Delta;

        internal uint Delta { get; }

        internal bool InRange(int ch)
        {
            // clever code from Word meaning: "ch >= _first && ch <= _last",
            // this is done with one test and branch.
            return (uint)(ch - First) <= Delta;
        }
    }
}