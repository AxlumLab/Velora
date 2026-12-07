// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Typeface 
//
//

using System.Globalization;
using System.Windows.Media.TextFormatting;
using MS.Internal;
using MS.Internal.FontCache;
using MS.Internal.FontFace;
using MS.Internal.TextFormatting;
using Wpf.Platform;
using Wpf.Platform.Text;

namespace System.Windows.Media;

public class Typeface
{
    // Cached canonical values of the typeface. 
    private CachedTypeface _cachedTypeface;
    private FontStretch _stretch;

    // these _style, _weight and _stretch are only used for storing what was passed into the constructor.
    // Since FontFamily may change these values when it includes a style name implicitly,
    private FontStyle _style;
    private FontWeight _weight;


    public Typeface(
            string typefaceName
        )
        // assume face name is family name until we get face name resolved properly.
        : this(
            new FontFamily(typefaceName),
            FontStyles.Normal,
            FontWeights.Normal,
            FontStretches.Normal
        )
    {
    }


    public Typeface(
        FontFamily fontFamily,
        FontStyle style,
        FontWeight weight,
        FontStretch stretch
    )
        : this(
            fontFamily,
            style,
            weight,
            stretch,
            FontFamily.FontFamilyGlobalUI
        )
    {
    }


    public Typeface(
        FontFamily fontFamily,
        FontStyle style,
        FontWeight weight,
        FontStretch stretch,
        FontFamily fallbackFontFamily
    )
    {
        ArgumentNullException.ThrowIfNull(fontFamily);

        FontFamily = fontFamily;
        _style = style;
        _weight = weight;
        _stretch = stretch;
        FallbackFontFamily = fallbackFontFamily;
    }


    public FontFamily FontFamily { get; }


    public FontWeight Weight => _weight;


    public FontStyle Style => _style;


    public FontStretch Stretch => _stretch;

    public bool IsObliqueSimulated =>
        (CachedTypeface.TypefaceMetrics.StyleSimulations & StyleSimulations.ItalicSimulation) != 0;

    public bool IsBoldSimulated =>
        (CachedTypeface.TypefaceMetrics.StyleSimulations & StyleSimulations.BoldSimulation) != 0;


    internal FontFamily FallbackFontFamily { get; }

    public double XHeight => CachedTypeface.TypefaceMetrics.XHeight;


    public double CapsHeight => CachedTypeface.TypefaceMetrics.CapsHeight;


    public double UnderlinePosition => CachedTypeface.TypefaceMetrics.UnderlinePosition;


    public double UnderlineThickness => CachedTypeface.TypefaceMetrics.UnderlineThickness;


    public double StrikethroughPosition => CachedTypeface.TypefaceMetrics.StrikethroughPosition;


    public double StrikethroughThickness => CachedTypeface.TypefaceMetrics.StrikethroughThickness;

    public LanguageSpecificStringDictionary FaceNames => new(CachedTypeface.TypefaceMetrics.AdjustedFaceNames);

    internal bool Symbol => CachedTypeface.TypefaceMetrics.Symbol;

    internal bool NullFont => CachedTypeface.NullFont;

    internal FontStyle CanonicalStyle => CachedTypeface.CanonicalStyle;

    internal FontWeight CanonicalWeight => CachedTypeface.CanonicalWeight;

    internal FontStretch CanonicalStretch => CachedTypeface.CanonicalStretch;

    private CachedTypeface CachedTypeface
    {
        get
        {
            if (_cachedTypeface == null)
            {
                if (TypefaceMetricsCache.ReadonlyLookup(this) is not CachedTypeface cachedTypeface)
                {
                    cachedTypeface = ConstructCachedTypeface();
                    TypefaceMetricsCache.Add(this, cachedTypeface);
                }

                // For thread-safety, set the _cachedTypeface field only after we have a fully 
                // initialized CachedTypeface object.
                _cachedTypeface = cachedTypeface;
            }

            return _cachedTypeface;
        }
    }

    public bool TryGetGlyphTypeface(out GlyphTypeface glyphTypeface)
    {
#if WPF_XPLAT
        if (WpfPlatform.IsInitialized)
        {
            glyphTypeface = VeloraResolveGlyphTypeface();
            return glyphTypeface != null;
        }
#endif
        glyphTypeface = CachedTypeface.TypefaceMetrics as GlyphTypeface;
        return glyphTypeface != null;
    }

    internal double Baseline(double emSize, double toReal, double pixelsPerDip, TextFormattingMode textFormattingMode)
    {
        return CachedTypeface.FirstFontFamily.Baseline(emSize, toReal, pixelsPerDip, textFormattingMode);
    }

    internal double LineSpacing(double emSize, double toReal, double pixelsPerDip,
        TextFormattingMode textFormattingMode)
    {
        return CachedTypeface.FirstFontFamily.LineSpacing(emSize, toReal, pixelsPerDip, textFormattingMode);
    }

    // Tries to get a GlyphTypeface based on the Typeface properties. The 
    // return value can be null. However, if CheckFastPathNominalGlyphs
    // returns true, then one can expect this function to return a valid
    // GlyphTypeface that maps all the specified text.
    internal GlyphTypeface TryGetGlyphTypeface()
    {
#if WPF_XPLAT
        if (WpfPlatform.IsInitialized) return VeloraResolveGlyphTypeface();
#endif
        return CachedTypeface.TypefaceMetrics as GlyphTypeface;
    }


    internal bool CheckFastPathNominalGlyphs(
        CharacterBufferRange charBufferRange,
        double emSize,
        float pixelsPerDip,
        double scalingFactor,
        double widthMax,
        bool keepAWord,
        bool numberSubstitution,
        CultureInfo cultureInfo,
        TextFormattingMode textFormattingMode,
        bool isSideways,
        bool breakOnTabs,
        out int stringLengthFit
    )
    {
        stringLengthFit = 0;

        if (CachedTypeface.NullFont) return false;

        var glyphTypeface = TryGetGlyphTypeface();

        if (glyphTypeface == null) return false;

        double totalWidth = 0;
        var i = 0;

        var blankGlyph = glyphTypeface.BlankGlyphIndex;
        var glyph = blankGlyph;

        var charFlagsMask = numberSubstitution
            ? (ushort)(CharacterAttributeFlags.CharacterComplex | CharacterAttributeFlags.CharacterDigit)
            : (ushort)CharacterAttributeFlags.CharacterComplex;
        ushort charFlags = 0;
        var charFastTextCheck =
            (ushort)(CharacterAttributeFlags.CharacterFastText | CharacterAttributeFlags.CharacterIdeo);

        var symbolTypeface = glyphTypeface.Symbol;
        if (symbolTypeface)
            // we don't care what code points are present if it's a non-Unicode font such as Symbol or Wingdings;
            // the code points don't have any standardized meanings, and we always want to bypass shaping
            charFlagsMask = 0;

        var ignoreWidths = widthMax == double.MaxValue;
        var glyphIndices = BufferCache.GetUShorts(charBufferRange.Length);
        var glyphMetrics = ignoreWidths ? null : BufferCache.GetGlyphMetrics(charBufferRange.Length);

        glyphTypeface.GetGlyphMetricsOptimized(charBufferRange,
            emSize,
            pixelsPerDip,
            glyphIndices,
            glyphMetrics,
            textFormattingMode,
            isSideways
        );

        var designToEm = emSize / glyphTypeface.DesignEmHeight;

        //
        // This block will advance until one of:
        // 1. The end of the charBufferRange is reached
        // 2. The charFlags have some of the charFlagsMask values
        // 3. The glyph is BlankGlyph (space)
        // 4. Glyph index is 0 (unless symbol font)
        //
        // At this point totalWidth includes all of the widths including the stop character (which fits above)
        // i indexes the next character (not included in the width)
        //
        if (keepAWord)
            do
            {
                var ch = charBufferRange[i++];
                if (ch == TextStore.CharLineFeed || ch == TextStore.CharCarriageReturn ||
                    (breakOnTabs && ch == TextStore.CharTab))
                {
                    --i;
                    break;
                }

                var charClass = (int)Classification.GetUnicodeClassUTF16(ch);
                charFlags = Classification.CharAttributeOf(charClass).Flags;
                charFastTextCheck &= charFlags;

                glyph = glyphIndices[i - 1];
                if (!ignoreWidths)
                    totalWidth += TextFormatterImp.RoundDip(glyphMetrics[i - 1].AdvanceWidth * designToEm, pixelsPerDip,
                        textFormattingMode) * scalingFactor;
            } while (
                i < charBufferRange.Length
                && (charFlags & charFlagsMask) == 0
                && (glyph != 0 || symbolTypeface)
                && glyph != blankGlyph
            );
        // i is now at a character immediately following a leading blank
        //
        // This block will advance until one of:
        // 1. The end of the charBufferRange is reached
        // 2. The charFlags have some of the charFlagsMask values
        // 3. Glyph index is 0 (unless symbol font)
        // 4. totalWidth > widthMax
        //

        while (
            i < charBufferRange.Length
            && (ignoreWidths || totalWidth <= widthMax)
            && (charFlags & charFlagsMask) == 0
            && (glyph != 0 || symbolTypeface)
        )
        {
            var ch = charBufferRange[i++];
            if (ch == TextStore.CharLineFeed || ch == TextStore.CharCarriageReturn ||
                (breakOnTabs && ch == TextStore.CharTab))
            {
                --i;
                break;
            }

            var charClass = (int)Classification.GetUnicodeClassUTF16(ch);
            charFlags = Classification.CharAttributeOf(charClass).Flags;
            charFastTextCheck &= charFlags;

            glyph = glyphIndices[i - 1];
            if (!ignoreWidths)
                totalWidth += TextFormatterImp.RoundDip(glyphMetrics[i - 1].AdvanceWidth * designToEm, pixelsPerDip,
                    textFormattingMode) * scalingFactor;
        }

        BufferCache.ReleaseUShorts(glyphIndices);
        glyphIndices = null;
        BufferCache.ReleaseGlyphMetrics(glyphMetrics);
        glyphMetrics = null;

        if (symbolTypeface)
        {
            // always optimize for non-Unicode font as we don't support shaping or typographic features;
            // we also don't fall back from non-Unicode fonts so we don't care if there are missing glyphs
            stringLengthFit = i;
            return true;
        }

        if (glyph == 0)
            // character is not supported by the font
            return false;

        if ((charFlags & charFlagsMask) != 0)
        {
            // complex character encountered, exclude it
            Debug.Assert(i > 0);

            if (--i <= 0)
                // first char is complex, fail the call
                return false;
        }

        stringLengthFit = i;
#if WPF_XPLAT
        var typography = glyphTypeface.FontFaceLayoutInfo?.TypographyAvailabilities ?? TypographyAvailabilities.None;
#else
        TypographyAvailabilities typography = glyphTypeface.FontFaceLayoutInfo.TypographyAvailabilities;
#endif

        if ((charFastTextCheck & (byte)CharacterAttributeFlags.CharacterFastText) != 0)
        {
            // all input code points are Fast Text
            if ((typography &
                 (TypographyAvailabilities.FastTextTypographyAvailable
                  | TypographyAvailabilities.FastTextMajorLanguageLocalizedFormAvailable
                 )
                ) != 0
               )
                // Considered too risky to optimize. It is either because the font
                // has required features or the font has 'locl' lookup for major languages.
                return false;

            if ((typography & TypographyAvailabilities.FastTextExtraLanguageLocalizedFormAvailable) != 0)
                // The font has 'locl' lookup for FastText code points for non major languages.
                // Check whether the input is major langauge. If it is, we are still good to optimize.
                return MajorLanguages.Contains(cultureInfo);

            // No FastText flags are present, safe to optimize
            return true;
        }

        if ((charFastTextCheck & (byte)CharacterAttributeFlags.CharacterIdeo) != 0)
            // The input are all ideographs, check the IdeoTypographyAvailable bit. It is safe if
            // the bit is not set.
            return (typography & TypographyAvailabilities.IdeoTypographyAvailable) == 0;

        // for all the rest of the cases, just check whether there is any required typography
        // present at all. If none exists, it is optimizable. We might under-optimize here but
        // it will be non-major languages.
        return (typography & TypographyAvailabilities.Available) == 0;
    }

    internal void GetCharacterNominalWidthsAndIdealWidth(
        CharacterBufferRange charBufferRange,
        double emSize,
        float pixelsPerDip,
        double toIdeal,
        TextFormattingMode textFormattingMode,
        bool isSideways,
        out int[] nominalWidths
    )
    {
        GetCharacterNominalWidthsAndIdealWidth(
            charBufferRange,
            emSize,
            pixelsPerDip,
            toIdeal,
            textFormattingMode,
            isSideways,
            out nominalWidths,
            out var idealWidth
        );
    }

    internal void GetCharacterNominalWidthsAndIdealWidth(
        CharacterBufferRange charBufferRange,
        double emSize,
        float pixelsPerDip,
        double toIdeal,
        TextFormattingMode textFormattingMode,
        bool isSideways,
        out int[] nominalWidths,
        out int idealWidth
    )
    {
        // This function should only be called if CheckFastPathNominalGlyphs has
        // returned true so we can assume the ITypefaceMetrics is a GlyphTypeface.
        var glyphTypeface = TryGetGlyphTypeface();
        Invariant.Assert(glyphTypeface != null);

        var glyphMetrics = BufferCache.GetGlyphMetrics(charBufferRange.Length);

        glyphTypeface.GetGlyphMetricsOptimized(charBufferRange,
            emSize,
            pixelsPerDip,
            textFormattingMode,
            isSideways,
            glyphMetrics);

        nominalWidths = new int[charBufferRange.Length];
        idealWidth = 0;

        if (TextFormattingMode.Display == textFormattingMode)
        {
            var designToEm = emSize / glyphTypeface.DesignEmHeight;
            for (var i = 0; i < charBufferRange.Length; i++)
            {
                nominalWidths[i] =
                    (int)Math.Round(
                        TextFormatterImp.RoundDipForDisplayMode(glyphMetrics[i].AdvanceWidth * designToEm,
                            pixelsPerDip) * toIdeal);
                idealWidth += nominalWidths[i];
            }
        }
        else
        {
            var designToEm = emSize * toIdeal / glyphTypeface.DesignEmHeight;
            for (var i = 0; i < charBufferRange.Length; i++)
            {
                nominalWidths[i] = (int)Math.Round(glyphMetrics[i].AdvanceWidth * designToEm);
                idealWidth += nominalWidths[i];
            }
        }

        BufferCache.ReleaseGlyphMetrics(glyphMetrics);
    }

    public override int GetHashCode()
    {
        var hash = FontFamily.GetHashCode();

        if (FallbackFontFamily != null)
            hash = HashFn.HashMultiply(hash) + FallbackFontFamily.GetHashCode();

        hash = HashFn.HashMultiply(hash) + _style.GetHashCode();
        hash = HashFn.HashMultiply(hash) + _weight.GetHashCode();
        hash = HashFn.HashMultiply(hash) + _stretch.GetHashCode();
        return HashFn.HashScramble(hash);
    }


    public override bool Equals(object o)
    {
        if (o is not Typeface t)
            return false;

        return _style == t._style
               && _weight == t._weight
               && _stretch == t._stretch
               && FontFamily.Equals(t.FontFamily)
               && CompareFallbackFontFamily(t.FallbackFontFamily);
    }


    internal bool CompareFallbackFontFamily(FontFamily fallbackFontFamily)
    {
        if (fallbackFontFamily == null || FallbackFontFamily == null)
            return fallbackFontFamily == FallbackFontFamily;

        return FallbackFontFamily.Equals(fallbackFontFamily);
    }

    private CachedTypeface ConstructCachedTypeface()
    {
        var canonicalStyle = _style;
        var canonicalWeight = _weight;
        var canonicalStretch = _stretch;

        //
        // We always call FontFamily.FindFirstFontFamilyAndFace() method to resolve the 
        // canonical styles since the implied styles in FontFamily name will override 
        // the given styles in the Typeface. But we don't always use the IFontFamily 
        // instance returned from this method because an equal instance might already be 
        // cached. 
        //
        var sourceFontFamily = FontFamily;

        var firstFontFamily = sourceFontFamily.FindFirstFontFamilyAndFace(
            ref canonicalStyle,
            ref canonicalWeight,
            ref canonicalStretch
        );

        if (firstFontFamily == null)
        {
            if (FallbackFontFamily != null)
            {
                sourceFontFamily = FallbackFontFamily;
                firstFontFamily = sourceFontFamily.FindFirstFontFamilyAndFace(
                    ref canonicalStyle,
                    ref canonicalWeight,
                    ref canonicalStretch
                );
            }

            if (firstFontFamily == null)
            {
                sourceFontFamily = null;
                firstFontFamily = FontFamily.LookupFontFamily(FontFamily.NullFontFamilyCanonicalName);
            }
        }

        // If it's a named font, map all occurrences of the same name to one cached IFontFamily.
        if (sourceFontFamily != null && sourceFontFamily.Source != null)
        {
            // We lookup in the cache to see if there is cached IFontFamily instance of the source FontFamily. Otherwise, 
            // this IFontFamily value is added to the TypefaceMetrics cache. 

            if (TypefaceMetricsCache.ReadonlyLookup(sourceFontFamily.FamilyIdentifier) is IFontFamily cachedValue)
                firstFontFamily = cachedValue;
            else
                TypefaceMetricsCache.Add(sourceFontFamily.FamilyIdentifier, firstFontFamily);
        }

        var typefaceMetrics = firstFontFamily.GetTypefaceMetrics(canonicalStyle, canonicalWeight, canonicalStretch);

        return new CachedTypeface(
            canonicalStyle,
            canonicalWeight,
            canonicalStretch,
            firstFontFamily,
            typefaceMetrics,
            sourceFontFamily == null
        );
    }

#if WPF_XPLAT
    private GlyphTypeface _xplatGlyphTypeface;

    internal GlyphTypeface VeloraResolveGlyphTypeface()
    {
        if (_xplatGlyphTypeface != null) return _xplatGlyphTypeface;

        if (!WpfPlatform.IsInitialized) return null;

        var familyName = FontFamily?.Source;
        if (string.IsNullOrWhiteSpace(familyName)) familyName = "sans-serif";

        var styleKind = _style == FontStyles.Italic
            ? FontStyleKind.Italic
            : _style == FontStyles.Oblique
                ? FontStyleKind.Oblique
                : FontStyleKind.Normal;

        var textBackend = WpfPlatform.Current.Text;
        var faceId = textBackend.ResolveFont(new FontRequest(
            familyName,
            checked((ushort)_weight.ToOpenTypeWeight()),
            styleKind));
        var metrics = textBackend.GetFontMetrics(faceId);
        _xplatGlyphTypeface = new GlyphTypeface(faceId, metrics);
        return _xplatGlyphTypeface;
    }
#endif
}