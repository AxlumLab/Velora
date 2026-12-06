// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Composite font family
//
//

using System.Globalization;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;
using MS.Internal.FontFace;
using MS.Internal.TextFormatting;
// for XmlLanguage
using FontFamily = System.Windows.Media.FontFamily;

namespace MS.Internal.Shaping;

internal sealed class CompositeFontFamily : IFontFamily
{
    private readonly CompositeFontInfo _fontInfo;

    private IFontFamily _firstFontFamily;


    internal CompositeFontFamily()
        : this(new CompositeFontInfo())
    {
    }


    internal CompositeFontFamily(CompositeFontInfo fontInfo)
    {
        _fontInfo = fontInfo;
    }


    internal CompositeFontFamily(
        string friendlyName
    ) :
        this(
            friendlyName,
            null // firstFontFamily
        )
    {
    }


    internal CompositeFontFamily(
        string friendlyName,
        IFontFamily firstFontFamily
    ) :
        this()
    {
        FamilyMaps.Add(
            new FontFamilyMap(
                0, FontFamilyMap.LastUnicodeScalar,
                null, // any language
                friendlyName,
                1 // scaleInEm
            )
        );


        _firstFontFamily = firstFontFamily;
    }


    internal LanguageSpecificStringDictionary FamilyNames => _fontInfo.FamilyNames;

    internal FamilyTypefaceCollection FamilyTypefaces => _fontInfo.GetFamilyTypefaceList();

    internal FontFamilyMapCollection FamilyMaps => _fontInfo.FamilyMaps;


    IDictionary<XmlLanguage, string> IFontFamily.Names => _fontInfo.FamilyNames;

    public double Baseline(double emSize, double toReal, double pixelsPerDip, TextFormattingMode textFormattingMode)
    {
        if (textFormattingMode == TextFormattingMode.Ideal) return ((IFontFamily)this).BaselineDesign * emSize;

        // If the composite font has a pre specified Baseline then we respect it in calculating the 
        // baseline but we round it since Compatible metrics are pixel aligned.
        if (_fontInfo.Baseline != 0) return Math.Round(_fontInfo.Baseline * emSize);
        // If the composite font has no specifed Baseline then we get the compatible font metrics of the
        // first fontfamily in the composite font.
        return GetFirstFontFamily().Baseline(emSize, toReal, pixelsPerDip, textFormattingMode);
    }

    public double LineSpacing(double emSize, double toReal, double pixelsPerDip, TextFormattingMode textFormattingMode)
    {
        if (textFormattingMode == TextFormattingMode.Ideal) return ((IFontFamily)this).LineSpacingDesign * emSize;

        // If the composite font has a pre specified LineSpacing then we respect it in calculating the 
        // linespacing but we round it since Compatible metrics are pixel aligned.
        if (_fontInfo.LineSpacing != 0) return Math.Round(_fontInfo.LineSpacing * emSize);
        // If the composite font has no specifed LineSpacing then we get the compatible font metrics of the
        // first fontfamily in the composite font.
        return GetFirstFontFamily().LineSpacing(emSize, toReal, pixelsPerDip, textFormattingMode);
    }

    double IFontFamily.BaselineDesign
    {
        get
        {
            if (_fontInfo.Baseline == 0) _fontInfo.Baseline = GetFirstFontFamily().BaselineDesign;
            return _fontInfo.Baseline;
        }
    }


    double IFontFamily.LineSpacingDesign
    {
        get
        {
            if (_fontInfo.LineSpacing == 0) _fontInfo.LineSpacing = GetFirstFontFamily().LineSpacingDesign;
            return _fontInfo.LineSpacing;
        }
    }

    ITypefaceMetrics IFontFamily.GetTypefaceMetrics(
        FontStyle style,
        FontWeight weight,
        FontStretch stretch
    )
    {
        if (_fontInfo.FamilyTypefaces == null &&
            _fontInfo.FamilyMaps.Count == 1 &&
            _fontInfo.FamilyMaps[0].IsSimpleFamilyMap)
            // Typical e.g. "MyFont, sans-serif"
            return GetFirstFontFamily().GetTypefaceMetrics(style, weight, stretch);

        return FindTypefaceMetrics(style, weight, stretch);
    }


    IDeviceFont IFontFamily.GetDeviceFont(FontStyle style, FontWeight weight, FontStretch stretch)
    {
        var bestFace = FindExactFamilyTypeface(style, weight, stretch);

        if (bestFace != null && bestFace.DeviceFontName != null)
            return bestFace;
        return null;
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
        Invariant.Assert(unicodeString.CharacterBuffer != null && unicodeString.Length > 0);
        Invariant.Assert(culture != null);

        // Get the family map. This will find the first family map that matches
        // the specified culture, an ancestor neutral culture, or "any" culture.
        var familyMap = GetTargetFamilyMap(
            unicodeString,
            culture,
            digitCulture,
            out cchAdvance
        );

        // Return the values for the matching FontFamilyMap. If there is none this is
        // FontFamilyMap.Default which has Target == null and Scale == 1.0.
        targetFamilyName = familyMap.Target;
        scaleInEm = familyMap.Scale;

        return true;
    }

    ICollection<Typeface> IFontFamily.GetTypefaces(FontFamilyIdentifier familyIdentifier)
    {
        return new TypefaceCollection(new FontFamily(familyIdentifier), FamilyTypefaces);
    }

    public void SetBaseline(double value)
    {
        _fontInfo.Baseline = value;
    }

    public void SetLineSpacing(double value)
    {
        _fontInfo.LineSpacing = value;
    }


    private FontFamilyMap GetTargetFamilyMap(
        CharacterBufferRange unicodeString,
        CultureInfo culture,
        CultureInfo digitCulture,
        out int cchAdvance
    )
    {
        DigitMap digitMap = new(digitCulture);
        var familyMaps = _fontInfo.GetFamilyMapsOfLanguage(XmlLanguage.GetLanguage(culture.IetfLanguageTag));

        var sizeofChar = 0;
        var ch = 0;

        // skip all the leading joinder characters. They need to be shaped with the 
        // surrounding strong characters.
        cchAdvance = Classification.AdvanceWhile(unicodeString, ItemClass.JoinerClass);

        if (cchAdvance >= unicodeString.Length)
            // It is rare that the run only contains joiner characters.
            // If it really happens, just map them to the initial family map. 
            return _fontInfo.GetFamilyMapOfChar(
                familyMaps,
                Classification.UnicodeScalar(unicodeString, out sizeofChar)
            );

        //
        // If the run starts with combining marks, we will not be able to find base characters for them
        // within the run. These combining marks will be mapped to their best fonts as normal characters.
        //            
        ch = Classification.UnicodeScalar(
            new CharacterBufferRange(unicodeString, cchAdvance, unicodeString.Length - cchAdvance),
            out sizeofChar
        );

        var hasBaseChar = !Classification.IsCombining(ch);

        ch = digitMap[ch];
        var familyMap = _fontInfo.GetFamilyMapOfChar(familyMaps, ch);

        Invariant.Assert(familyMap != null);

        for (cchAdvance += sizeofChar; cchAdvance < unicodeString.Length; cchAdvance += sizeofChar)
        {
            ch = Classification.UnicodeScalar(
                new CharacterBufferRange(unicodeString, cchAdvance, unicodeString.Length - cchAdvance),
                out sizeofChar
            );

            if (Classification.IsJoiner(ch))
                continue; // continue to advance if current char is a joiner

            if (!Classification.IsCombining(ch))
                hasBaseChar = true;
            else if (hasBaseChar) continue; // continue to advance for combining mark with base char

            ch = digitMap[ch];

            if (_fontInfo.GetFamilyMapOfChar(familyMaps, ch) != familyMap)
                break;
        }

        return familyMap;
    }


    private IFontFamily GetFirstFontFamily()
    {
        if (_firstFontFamily == null)
        {
            if (_fontInfo.FamilyMaps.Count != 0)
                _firstFontFamily = FontFamily.FindFontFamilyFromFriendlyNameList(_fontInfo.FamilyMaps[0].Target);
            else
                _firstFontFamily = FontFamily.LookupFontFamily(FontFamily.NullFontFamilyCanonicalName);

            Invariant.Assert(_firstFontFamily != null);
        }

        return _firstFontFamily;
    }

    private ITypefaceMetrics FindTypefaceMetrics(
        FontStyle style,
        FontWeight weight,
        FontStretch stretch
    )
    {
        var bestFace = FindNearestFamilyTypeface(style, weight, stretch);

        if (bestFace == null)
            return new CompositeTypefaceMetrics();
        return bestFace;
    }


    private FamilyTypeface FindNearestFamilyTypeface(
        FontStyle style,
        FontWeight weight,
        FontStretch stretch
    )
    {
        if (_fontInfo.FamilyTypefaces == null || _fontInfo.FamilyTypefaces.Count == 0) return null;

        var bestFace = _fontInfo.FamilyTypefaces[0];
        MatchingStyle bestMatch = new(bestFace.Style, bestFace.Weight, bestFace.Stretch);
        MatchingStyle target = new(style, weight, stretch);

        for (var i = 1; i < _fontInfo.FamilyTypefaces.Count; i++)
        {
            var currentFace = _fontInfo.FamilyTypefaces[i];
            MatchingStyle currentMatch = new(currentFace.Style, currentFace.Weight, currentFace.Stretch);
            if (MatchingStyle.IsBetterMatch(target, bestMatch, ref currentMatch))
            {
                bestFace = currentFace;
                bestMatch = currentMatch;
            }
        }

        return bestFace;
    }


    private FamilyTypeface FindExactFamilyTypeface(
        FontStyle style,
        FontWeight weight,
        FontStretch stretch
    )
    {
        if (_fontInfo.FamilyTypefaces == null || _fontInfo.FamilyTypefaces.Count == 0) return null;

        MatchingStyle target = new(style, weight, stretch);

        foreach (var currentFace in _fontInfo.FamilyTypefaces)
        {
            MatchingStyle currentMatch = new(currentFace.Style, currentFace.Weight, currentFace.Stretch);
            if (currentMatch == target) return currentFace;
        }

        return null;
    }
}