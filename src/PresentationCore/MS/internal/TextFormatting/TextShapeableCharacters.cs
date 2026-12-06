// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Implementation of text shapeable symbols for characters
//
//  Spec:      Text Formatting API.doc
//
//


using System.Windows.Markup;
using MS.Internal;
using MS.Internal.FontCache;
using MS.Internal.Shaping;
using MS.Internal.Text.TextInterface;
using MS.Internal.TextFormatting;
// for XmlLanguage

namespace System.Windows.Media.TextFormatting;

internal sealed class TextShapeableCharacters : TextShapeableSymbols
{
    internal const ushort DefaultMaxClusterSize = 8;
    private const ushort IndicMaxClusterSize = 15;
    private readonly bool _isSideways;
    private readonly bool _nullShape;
    private readonly ShapeTypeface _shapeTypeface;
    private readonly TextFormattingMode _textFormattingMode;

    private CharacterBufferRange _characterBufferRange;


    internal TextShapeableCharacters(
        CharacterBufferRange characterRange,
        TextRunProperties properties,
        double emSize,
        ItemProps textItem,
        ShapeTypeface shapeTypeface,
        bool nullShape,
        TextFormattingMode textFormattingMode,
        bool isSideways
    )
    {
        _isSideways = isSideways;
        _textFormattingMode = textFormattingMode;
        _characterBufferRange = characterRange;
        Properties = properties;
        EmSize = emSize;
        ItemProps = textItem;
        _shapeTypeface = shapeTypeface;
        _nullShape = nullShape;
    }


    public override CharacterBufferReference CharacterBufferReference => _characterBufferRange.CharacterBufferReference;


    public override int Length => _characterBufferRange.Length;


    public override TextRunProperties Properties { get; }

    internal override double EmSize { get; }

    internal override ItemProps ItemProps { get; }

    internal override bool NeedsMaxClusterSize
    {
        get
        {
            //  We will need to pass a max cluster size to LS if:
            //  1) the script is not Latin (hence more likely to formed into ligature)
            //  2) or the run contains combining mark or extended characters
            if (!ItemProps.IsLatin ||
                ItemProps.HasCombiningMark ||
                ItemProps.HasExtendedCharacter
               )
                return true;

            return false;
        }
    }


    internal override bool IsShapingRequired =>
        _shapeTypeface != null // Can't use shaping without a shape typeface
        && (_shapeTypeface.DeviceFont == null // Can't use shaping when rendering with a device font
            || ItemProps.DigitCulture != null) //   -- unless substituting digits
        && !IsSymbol; // Can't use shaping for symbol (non-Unicode) fonts


    internal override bool NeedsCaretInfo =>
        ItemProps.HasCombiningMark
        || ItemProps.NeedsCaretInfo;


    internal override bool HasExtendedCharacter => ItemProps.HasExtendedCharacter;


    internal override double Height => Properties.Typeface.LineSpacing(Properties.FontRenderingEmSize, 1,
        Properties.PixelsPerDip, _textFormattingMode);


    internal override double Baseline => Properties.Typeface.Baseline(Properties.FontRenderingEmSize, 1,
        Properties.PixelsPerDip, _textFormattingMode);


    internal override double UnderlinePosition => Properties.Typeface.UnderlinePosition;


    internal override double UnderlineThickness => Properties.Typeface.UnderlineThickness;


    internal override double StrikethroughPosition => Properties.Typeface.StrikethroughPosition;


    internal override double StrikethroughThickness => Properties.Typeface.StrikethroughThickness;


    internal bool IsSymbol
    {
        get
        {
            if (_shapeTypeface != null)
                return _shapeTypeface.GlyphTypeface.Symbol;

            return Properties.Typeface.Symbol;
        }
    }

    internal override GlyphTypeface GlyphTypeFace
    {
        get
        {
            if (_shapeTypeface != null)
                return _shapeTypeface.GlyphTypeface;

            return Properties.Typeface.TryGetGlyphTypeface();
        }
    }

    internal override ushort MaxClusterSize
    {
        get
        {
            if (ItemProps.IsIndic) return IndicMaxClusterSize;

            return DefaultMaxClusterSize;
        }
    }


    internal override GlyphRun ComputeShapedGlyphRun(
        Point origin,
        char[] characterString,
        ushort[] clusterMap,
        ushort[] glyphIndices,
        IList<double> glyphAdvances,
        IList<Point> glyphOffsets,
        bool rightToLeft,
        bool sideways
    )
    {
        Invariant.Assert(_shapeTypeface != null);
        Invariant.Assert(glyphIndices != null);
        // Device fonts are only used through the LS non-glyphed code path. Only when a DigitCulture is set
        // will a potential device font be ignored and come through shaping.
        Invariant.Assert(_shapeTypeface.DeviceFont == null || ItemProps.DigitCulture != null);

        bool[] caretStops = null;

        if (clusterMap != null
            && (HasExtendedCharacter || NeedsCaretInfo)
           )
        {
            caretStops = new bool[clusterMap.Length + 1];

            // caret stops at cluster boundaries, the first and the last entries are always set
            caretStops[0] = true;
            caretStops[clusterMap.Length] = true;

            var lastGlyph = clusterMap[0];

            for (var i = 1; i < clusterMap.Length; i++)
            {
                var glyph = clusterMap[i];

                if (glyph != lastGlyph)
                {
                    caretStops[i] = true;
                    lastGlyph = glyph;
                }
            }
        }

        return GlyphRun.TryCreate(
            _shapeTypeface.GlyphTypeface,
            rightToLeft ? 1 : 0,
            sideways,
            EmSize,
            (float)Properties.PixelsPerDip,
            glyphIndices,
            origin,
            glyphAdvances,
            glyphOffsets,
            characterString,
            null,
            clusterMap,
            caretStops,
            XmlLanguage.GetLanguage(CultureMapper.GetSpecificCulture(Properties.CultureInfo).IetfLanguageTag),
            _textFormattingMode
        );
    }

    private GlyphTypeface GetGlyphTypeface(out bool nullFont)
    {
        GlyphTypeface glyphTypeface;

        if (_shapeTypeface == null)
        {
            // We're in the optimized path where the GlyphTypeface depends only
            // on the Typeface, not on the particular input characters.
            var typeface = Properties.Typeface;

            // Get the GlyphTypeface.
            glyphTypeface = typeface.TryGetGlyphTypeface();

            // If Typeface does not specify *any* valid font family, then we use
            // the GlyphTypeface for Arial but only to display missing glyphs.
            nullFont = typeface.NullFont;
        }
        else
        {
            // Font linking has mapped the input to a specific GlyphTypeface.
            glyphTypeface = _shapeTypeface.GlyphTypeface;

            // If font linking could not find *any* physical font family, then we
            // use the GlyphTypeface for Arial but only to display missing glyphs.
            nullFont = _nullShape;
        }

        Invariant.Assert(glyphTypeface != null);
        return glyphTypeface;
    }

    internal override GlyphRun ComputeUnshapedGlyphRun(
        Point origin,
        char[] characterString,
        IList<double> characterAdvances
    )
    {
        var glyphTypeface = GetGlyphTypeface(out var nullFont);
        Invariant.Assert(glyphTypeface != null);

        return glyphTypeface.ComputeUnshapedGlyphRun(
            origin,
            new CharacterBufferRange(
                characterString,
                0, // offsetToFirstChar
                characterString.Length
            ),
            characterAdvances,
            EmSize,
            (float)Properties.PixelsPerDip,
            Properties.FontHintingEmSize,
            nullFont,
            CultureMapper.GetSpecificCulture(Properties.CultureInfo),
            _shapeTypeface == null || _shapeTypeface.DeviceFont == null ? null : _shapeTypeface.DeviceFont.Name,
            _textFormattingMode
        );
    }


    internal override void Draw(
        DrawingContext drawingContext,
        Brush foregroundBrush,
        GlyphRun glyphRun
    )
    {
        ArgumentNullException.ThrowIfNull(drawingContext);

        glyphRun.EmitBackground(drawingContext, Properties.BackgroundBrush);

        drawingContext.DrawGlyphRun(
            foregroundBrush ?? Properties.ForegroundBrush,
            glyphRun
        );
    }

    internal override unsafe void GetAdvanceWidthsUnshaped(
        char* characterString,
        int characterLength,
        double scalingFactor,
        int* advanceWidthsUnshaped
    )
    {
        if (!IsShapingRequired)
        {
            if (_shapeTypeface != null
                && _shapeTypeface.DeviceFont != null)
            {
                // Use device font to compute advance widths
                _shapeTypeface.DeviceFont.GetAdvanceWidths(
                    characterString,
                    characterLength,
                    EmSize * scalingFactor,
                    advanceWidthsUnshaped
                );
            }
            else
            {
                var glyphTypeface = GetGlyphTypeface(out var nullFont);
                Invariant.Assert(glyphTypeface != null);

                glyphTypeface.GetAdvanceWidthsUnshaped(
                    characterString,
                    characterLength,
                    EmSize,
                    (float)Properties.PixelsPerDip,
                    scalingFactor,
                    advanceWidthsUnshaped,
                    nullFont,
                    _textFormattingMode,
                    _isSideways
                );
            }
        }
        else
        {
            var glyphTypeface = _shapeTypeface.GlyphTypeface;

            Invariant.Assert(glyphTypeface != null);
            Invariant.Assert(characterLength > 0);

            CharacterBufferRange newBuffer = new(characterString, characterLength);
            var glyphMetrics = BufferCache.GetGlyphMetrics(characterLength);

            glyphTypeface.GetGlyphMetricsOptimized(newBuffer,
                EmSize,
                (float)Properties.PixelsPerDip,
                _textFormattingMode,
                _isSideways,
                glyphMetrics
            );

            if (_textFormattingMode == TextFormattingMode.Display &&
                TextFormatterContext.IsSpecialCharacter(*characterString))
            {
                // If the run starts with a special character (in
                // the LineServices sense), we apply display-mode rounding now,
                // as we won't get another chance.   This assumes that the characters
                // in a run are either all special or all non-special;  that assumption
                // is valid in the current LS implementation.
                var designToEm = EmSize / glyphTypeface.DesignEmHeight;
                var pixelsPerDip = Properties.PixelsPerDip;

                for (var i = 0; i < characterLength; i++)
                    advanceWidthsUnshaped[i] =
                        (int)Math.Round(
                            TextFormatterImp.RoundDipForDisplayMode(glyphMetrics[i].AdvanceWidth * designToEm,
                                pixelsPerDip) * scalingFactor);
            }
            else
            {
                // For the normal case, rounding is applied later on when LS
                // invokes the callback GetGlyphPositions, so that adjustments
                // due to justification and shaping are taken into account.
                var designToEm = EmSize * scalingFactor / glyphTypeface.DesignEmHeight;

                for (var i = 0; i < characterLength; i++)
                    advanceWidthsUnshaped[i] = (int)Math.Round(glyphMetrics[i].AdvanceWidth * designToEm);
            }


            BufferCache.ReleaseGlyphMetrics(glyphMetrics);
        }
    }

    internal override bool CanShapeTogether(
        TextShapeableSymbols shapeable
    )
    {
        if (shapeable is not TextShapeableCharacters charShape)
            return false;

        return
            _shapeTypeface.Equals(charShape._shapeTypeface)
            // Extended characters need to be shaped by surrogate shaper. They cannot be shaped together with non-exteneded characters.
            && ItemProps.HasExtendedCharacter == charShape.ItemProps.HasExtendedCharacter
            && EmSize == charShape.EmSize
            && (
                Properties.CultureInfo == null
                    ? charShape.Properties.CultureInfo == null
                    : Properties.CultureInfo.Equals(charShape.Properties.CultureInfo)
            )
            && _nullShape == charShape._nullShape
            && ItemProps.CanShapeTogether(charShape.ItemProps);
    }
}