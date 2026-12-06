// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: The PhysicalFontFamily class
//
//

using System.Globalization;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;
using MS.Internal.Text.TextInterface;
using MS.Internal.TextFormatting;
using FontFamily = MS.Internal.Text.TextInterface.FontFamily;
using FontStretch = System.Windows.FontStretch;
using FontStyle = System.Windows.FontStyle;
using FontWeight = System.Windows.FontWeight;

namespace MS.Internal.FontFace;

internal sealed class PhysicalFontFamily : IFontFamily
{
    private readonly FontFamily _family;
    private IDictionary<XmlLanguage, string> _familyNames;

    internal PhysicalFontFamily(FontFamily family)
    {
        Invariant.Assert(family != null);
        _family = family;
    }


    ITypefaceMetrics IFontFamily.GetTypefaceMetrics(
        FontStyle style,
        FontWeight weight,
        FontStretch stretch
    )
    {
        return GetGlyphTypeface(style, weight, stretch);
    }


    IDeviceFont IFontFamily.GetDeviceFont(FontStyle style, FontWeight weight, FontStretch stretch)
    {
        return null;
    }


    IDictionary<XmlLanguage, string> IFontFamily.Names
    {
        get
        {
            _familyNames ??= ConvertDictionary(_family.FamilyNames);
            return _familyNames;
        }
    }


    double IFontFamily.Baseline(double emSize, double toReal, double pixelsPerDip,
        TextFormattingMode textFormattingMode)
    {
        if (textFormattingMode == TextFormattingMode.Ideal) return emSize * _family.Metrics.Baseline;

        var realEmSize = emSize * toReal;
        return TextFormatterImp.RoundDipForDisplayMode(
            _family.DisplayMetrics((float)realEmSize, checked((float)pixelsPerDip)).Baseline * realEmSize,
            pixelsPerDip) / toReal;
    }

    double IFontFamily.BaselineDesign => ((IFontFamily)this).Baseline(1, 1, 1, TextFormattingMode.Ideal);


    double IFontFamily.LineSpacingDesign => ((IFontFamily)this).LineSpacing(1, 1, 1, TextFormattingMode.Ideal);


    double IFontFamily.LineSpacing(double emSize, double toReal, double pixelsPerDip,
        TextFormattingMode textFormattingMode)
    {
        if (textFormattingMode == TextFormattingMode.Ideal) return emSize * _family.Metrics.LineSpacing;

        var realEmSize = emSize * toReal;
        return TextFormatterImp.RoundDipForDisplayMode(
            _family.DisplayMetrics((float)realEmSize, checked((float)pixelsPerDip)).LineSpacing * realEmSize,
            pixelsPerDip) / toReal;
    }

    ICollection<Typeface> IFontFamily.GetTypefaces(FontFamilyIdentifier familyIdentifier)
    {
        return new TypefaceCollection(new System.Windows.Media.FontFamily(familyIdentifier), _family);
    }


    bool IFontFamily.GetMapTargetFamilyNameAndScale(
        CharacterBufferRange unicodeString,
        CultureInfo culture,
        CultureInfo digitCulture,
        double defaultSizeInEm,
        out int cchAdvance,
        out string targetFamilyName,
        out double scaleInEm
    )
    {
        cchAdvance = unicodeString.Length;
        targetFamilyName = null;
        scaleInEm = defaultSizeInEm;
        return false;
    }

    // _family.FamilyNames is of type LocalizedStrings which does not support editing (Adding, Replacing, and Clearing)
    // IFontFamily.Names is passed to a LanguageSpecificStringDictionary which is exposed publicly and allows editing
    // operations. Thus to convert from IDictionary<CultureInfo, string> to IDictionary<XmlLanguage, string> we had
    // 2 approaches:
    //          - Copying the elements into a new IDictionary<XmlLanguage, string>
    //          - Implement a new class that wraps the IDictionary<CultureInfo, string> and allow
    //            editing operations
    // The second approach will eventually copy elements into a new structure that allows editing when
    // an editing operation is performed. Since this dictionary is not expected to hold a huge number of elements
    // we chose to do the copying upfront and not lazily and hence use the first approach.
    //
    private static IDictionary<XmlLanguage, string> ConvertDictionary(IDictionary<CultureInfo, string> dictionary)
    {
        Dictionary<XmlLanguage, string> convertedDictionary = new();
        foreach (var pair in dictionary)
        {
            // DevDiv.1153238 : In Windows 10, the dictionary argument to this method may contain two different entries
            // for the same language if two fonts in the same font family report two different localized family names.
            // We check for this case, and only add the first one we encounter into convertedDictionary.
            var language = XmlLanguage.GetLanguage(pair.Key.Name);
            if (!convertedDictionary.ContainsKey(language)) convertedDictionary.Add(language, pair.Value);
        }

        return convertedDictionary;
    }


    internal GlyphTypeface GetGlyphTypeface(
        FontStyle style,
        FontWeight weight,
        FontStretch stretch
    )
    {
        var bestMatch = _family.GetFirstMatchingFont((Text.TextInterface.FontWeight)weight.ToOpenTypeWeight(),
            (Text.TextInterface.FontStretch)stretch.ToOpenTypeStretch(),
            (Text.TextInterface.FontStyle)style.GetStyleForInternalConstruction());
        Debug.Assert(bestMatch != null);
        return new GlyphTypeface(bestMatch);
    }

    internal GlyphTypeface MapGlyphTypeface(
        FontStyle style,
        FontWeight weight,
        FontStretch stretch,
        CharacterBufferRange charString,
        CultureInfo digitCulture,
        ref int advance,
        ref int nextValid
    )
    {
        var smallestInvalid = charString.Length;

        // Add all the cached font faces to a priority queue.
        MatchingStyle targetStyle = new(style, weight, stretch);

        LegacyPriorityQueue<MatchingFace> queue = new(
            checked((int)_family.Count),
            new MatchingFaceComparer(targetStyle));

        foreach (var face in _family) queue.Push(new MatchingFace(face));

        // Remember the best style match.
        Font bestStyleTypeface = null;

        // Iterate in priority order.
        for (; queue.Count != 0; queue.Pop())
        {
            var invalid = 0;
            var font = queue.Top.FontFace;
            var valid = MapCharacters(font, charString, digitCulture, ref invalid);
            if (valid > 0)
            {
                if (smallestInvalid > 0 && smallestInvalid < valid)
                {
                    // advance only to smallestInvalid because there's a better match after that
                    advance = smallestInvalid;
                    nextValid = 0;
                }
                else
                {
                    advance = valid;
                    nextValid = invalid;
                }

                return new GlyphTypeface(font);
            }

            if (invalid < smallestInvalid)
                // keep track of the current shortest length of invalid characters,
                smallestInvalid = invalid;

            bestStyleTypeface ??= font;
        }

        // no face can map the specified character string,
        // fall back to the closest style match
        advance = 0;
        nextValid = smallestInvalid;
        Debug.Assert(bestStyleTypeface != null);
        return new GlyphTypeface(bestStyleTypeface);
    }


    private int MapCharacters(
        Font font,
        CharacterBufferRange unicodeString,
        CultureInfo digitCulture,
        ref int nextValid
    )
    {
        DigitMap digitMap = new(digitCulture);

        var sizeofChar = 0;
        int advance;

        // skip all the leading joiner characters. They need to be shaped with the
        // surrounding strong characters.
        advance = Classification.AdvanceWhile(unicodeString, ItemClass.JoinerClass);
        if (advance >= unicodeString.Length)
            // It is rare that the run only contains joiner characters.
            // If it really happens, just return.
            return advance;

        //
        // If the run starts with combining marks, we will not be able to find base characters for them
        // within the run. These combining marks will be mapped to their best fonts as normal characters.
        //
        const int NOBASE = -1; // null char is a valid base
        var baseChar = NOBASE;

        // Determine how many characters we can advance, i.e., find the first invalid character.
        for (; advance < unicodeString.Length; advance += sizeofChar)
        {
            // Get the character and apply digit substitution, if any.
            var originalChar = Classification.UnicodeScalar(
                new CharacterBufferRange(unicodeString, advance, unicodeString.Length - advance),
                out sizeofChar
            );

            if (Classification.IsJoiner(originalChar))
                continue;

            if (!Classification.IsCombining(originalChar))
                baseChar = originalChar;
            else if (baseChar != NOBASE)
                // continue to advance for combining mark with base char (can be precomposed by shaping engine)
                // except if it is a different script (#6801)
                if (Classification.GetScript(baseChar) == Classification.GetScript(originalChar))
                    continue;

            var ch = digitMap[originalChar];

            if (font.HasCharacter(checked((uint)ch)))
                continue;

            // If ch is a substituted character, can we substitute a different character instead?
            if (ch != originalChar)
            {
                ch = DigitMap.GetFallbackCharacter(ch);
                if (ch != 0 && font.HasCharacter(checked((uint)ch)))
                    continue;
            }

            // If we fall through to here it's invalid.
            break;
        }

        // UnicodeScalar won't return a sizeofChar that exceeds the string length.
        Debug.Assert(advance <= unicodeString.Length);

        // Find the next valid character.
        if (advance < unicodeString.Length)
        {
            // UnicodeScalar won't return a sizeofChar that exceeds the string length.
            Debug.Assert(advance + sizeofChar <= unicodeString.Length);

            for (nextValid = advance + sizeofChar; nextValid < unicodeString.Length; nextValid += sizeofChar)
            {
                // Get the character.
                var originalChar = Classification.UnicodeScalar(
                    new CharacterBufferRange(unicodeString, nextValid, unicodeString.Length - nextValid),
                    out sizeofChar
                );

                // Apply digit substitution, if any.
                var ch = digitMap[originalChar];

                //
                // Combining mark should always be shaped by the same font as the base char.
                // If the physical font is invalid for the base char, it should also be invalid for the
                // following combining mark so that both characters will go onto the same fallback font.
                // - When the fallback font is physical font, the font will be valid for both characters
                //   if and only if it is valid for the base char. Otherwise, it will be invalid for both.
                // - When the fallback font is composite font, it maps the combining mark to the same font
                //   as the base char such that they will eventually be resolved to the same physical font.
                //   That means FamilyMap for the combining mark is not used when it follows a base char.
                //
                // The same goes for joiner. Note that "hasBaseChar" here indicates if there is an invalid base
                // char in front.
                if (Classification.IsJoiner(ch)
                    || (baseChar != NOBASE && Classification.IsCombining(ch) &&
                        Classification.GetScript(ch) == Classification.GetScript(baseChar))
                   )
                    continue;

                // If we have a glyph it's valid.
                if (font.HasCharacter(checked((uint)ch)))
                    break;

                // If ch is a substituted character, can we substitute a different character instead?
                if (ch != originalChar)
                {
                    ch = DigitMap.GetFallbackCharacter(ch);
                    if (ch != 0 && font.HasCharacter(checked((uint)ch)))
                        break;
                }
            }
        }

        return advance;
    }

    private struct MatchingFace
    {
        internal MatchingFace(Font face)
        {
            FontFace = face;
            MatchingStyle = new MatchingStyle(new FontStyle((int)face.Style), new FontWeight((int)face.Weight),
                new FontStretch((int)face.Stretch));
        }

        internal Font FontFace { get; }

        internal MatchingStyle MatchingStyle { get; }
    }

    private class MatchingFaceComparer : IComparer<MatchingFace>
    {
        private readonly MatchingStyle _targetStyle;

        internal MatchingFaceComparer(MatchingStyle targetStyle)
        {
            _targetStyle = targetStyle;
        }

        int IComparer<MatchingFace>.Compare(MatchingFace a, MatchingFace b)
        {
            return a.MatchingStyle.IsBetterMatch(_targetStyle, b.MatchingStyle) ? -1 : 1;
        }
    }
}