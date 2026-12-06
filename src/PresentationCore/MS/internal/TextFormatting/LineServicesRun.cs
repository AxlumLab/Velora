// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;
using MS.Internal.Text.TextInterface;

namespace MS.Internal.TextFormatting;

internal sealed class LSRun
{
    private const ushort FeatureNotEnabled = 0xffff;
    private readonly TextRunInfo _runInfo; // TextRun Info of the text
    private readonly IList<TextEffect> _textEffects; // TextEffects that should be applied for this run
    private CharacterBufferRange _charBufferRange; // character buffer range


    internal LSRun(
        TextRunInfo runInfo,
        IList<TextEffect> textEffects,
        Plsrun type,
        int offsetToFirstCp,
        int textRunLength,
        int emSize,
        ushort charFlags,
        CharacterBufferRange charBufferRange,
        TextShapeableSymbols shapeable,
        double realToIdeal,
        byte bidiLevel
    ) :
        this(
            runInfo,
            textEffects,
            type,
            offsetToFirstCp,
            textRunLength,
            emSize,
            charFlags,
            charBufferRange,
            shapeable != null ? (int)Math.Round(shapeable.Baseline * realToIdeal) : 0,
            shapeable != null ? (int)Math.Round(shapeable.Height * realToIdeal) : 0,
            shapeable,
            bidiLevel
        )
    {
    }


    private LSRun(
        TextRunInfo runInfo,
        IList<TextEffect> textEffects,
        Plsrun type,
        int offsetToFirstCp,
        int textRunLength,
        int emSize,
        ushort charFlags,
        CharacterBufferRange charBufferRange,
        int baselineOffset,
        int height,
        TextShapeableSymbols shapeable,
        byte bidiLevel
    )
    {
        _runInfo = runInfo;
        Type = type;
        OffsetToFirstCp = offsetToFirstCp;
        Length = textRunLength;
        EmSize = emSize;
        CharacterAttributeFlags = charFlags;
        _charBufferRange = charBufferRange;
        BaselineOffset = baselineOffset;
        Height = height;
        BidiLevel = bidiLevel;
        Shapeable = shapeable;
        _textEffects = textEffects;
    }


    internal LSRun(
        Plsrun type,
        IntPtr controlChar
    ) :
        this(
            null, // text run info
            type,
            controlChar,
            0, // textRunLength
            -1, // offsetToFirstChar
            0
        )
    {
    }


    internal LSRun(
        TextRunInfo runInfo,
        Plsrun type,
        IntPtr controlChar,
        int textRunLength,
        int offsetToFirstCp,
        byte bidiLevel
    )
    {
        unsafe
        {
            _runInfo = runInfo;
            Type = type;
            _charBufferRange = new CharacterBufferRange((char*)controlChar, 1);
            Length = textRunLength;
            OffsetToFirstCp = offsetToFirstCp;
            BidiLevel = bidiLevel;
        }
    }


    internal bool IsHitTestable => Type == Plsrun.Text;

    internal bool IsVisible => Type is Plsrun.Text or Plsrun.InlineObject;

    internal bool IsNewline => Type is Plsrun.LineBreak or Plsrun.ParaBreak;

    internal bool NeedsCaretInfo => Shapeable != null && Shapeable.NeedsCaretInfo;


    internal bool HasExtendedCharacter => Shapeable != null && Shapeable.HasExtendedCharacter;

    internal byte BidiLevel { get; }

    internal bool IsSymbol => Shapeable is TextShapeableCharacters shapeable && shapeable.IsSymbol;

    internal int OffsetToFirstCp { get; }

    internal int Length { get; private set; }

    internal TextModifierScope TextModifierScope => _runInfo.TextModifierScope;

    internal Plsrun Type { get; }

    internal ushort CharacterAttributeFlags { get; }

    internal CharacterBuffer CharacterBuffer => _charBufferRange.CharacterBuffer;

    internal int StringLength => _charBufferRange.Length;

    internal int OffsetToFirstChar => _charBufferRange.OffsetToFirstChar;

    internal TextRun TextRun => _runInfo.TextRun;

    internal TextShapeableSymbols Shapeable { get; }

    internal int BaselineOffset { get; set; }

    internal int Height { get; set; }

    internal int Descent => Height - BaselineOffset;

    internal TextRunProperties RunProp => _runInfo.Properties;

    internal CultureInfo TextCulture => CultureMapper.GetSpecificCulture(RunProp?.CultureInfo);

    internal int EmSize { get; }

    internal int BaselineMoveOffset { get; private set; }


    internal void Truncate(int newLength)
    {
        _charBufferRange = new CharacterBufferRange(
            _charBufferRange.CharacterBufferReference,
            newLength
        );

        Length = newLength;
    }


    internal Rect DrawGlyphRun(
        DrawingContext drawingContext,
        Brush foregroundBrush,
        GlyphRun glyphRun
    )
    {
        Debug.Assert(Shapeable != null);

        var inkBoundingBox = glyphRun.ComputeInkBoundingBox();

        if (!inkBoundingBox.IsEmpty)
        {
            // glyph run's ink bounding box is relative to its origin
            inkBoundingBox.X += glyphRun.BaselineOrigin.X;
            inkBoundingBox.Y += glyphRun.BaselineOrigin.Y;
        }

        if (drawingContext != null)
        {
            var pushCount = 0; // the number of push we do
            try
            {
                if (_textEffects != null)
                    // we need to push in the same order as they are set
                    for (var i = 0; i < _textEffects.Count; i++)
                    {
                        // get the text effect by its index
                        var textEffect = _textEffects[i];

                        if (textEffect.Transform != null && textEffect.Transform != Transform.Identity)
                        {
                            drawingContext.PushTransform(textEffect.Transform);
                            pushCount++;
                        }

                        if (textEffect.Clip != null)
                        {
                            drawingContext.PushClip(textEffect.Clip);
                            pushCount++;
                        }

                        if (textEffect.Foreground != null)
                            // remember the out-most non-null brush
                            // this brush will be used to draw the glyph run
                            foregroundBrush = textEffect.Foreground;
                    }

                Shapeable.Draw(drawingContext, foregroundBrush, glyphRun);
            }
            finally
            {
                for (var i = 0; i < pushCount; i++) drawingContext.Pop();
            }
        }

        return inkBoundingBox;
    }


    internal static Point UVToXY(
        Point origin,
        Point vectorToOrigin,
        double u,
        double v,
        TextMetrics.FullTextLine line
    )
    {
        Point xy;
        origin.Y += vectorToOrigin.Y;

        if (line.RightToLeft)
            xy = new Point(
                line.Formatter.IdealToReal(line.ParagraphWidth, line.PixelsPerDip) - vectorToOrigin.X - u + origin.X,
                v + origin.Y);
        else
            xy = new Point(u + vectorToOrigin.X + origin.X, v + origin.Y);

        return xy;
    }


    internal static Point UVToXY(
        Point origin,
        Point vectorToOrigin,
        int u,
        int v,
        TextMetrics.FullTextLine line
    )
    {
        Point xy;
        origin.Y += vectorToOrigin.Y;

        if (line.RightToLeft)
            xy = new Point(
                line.Formatter.IdealToReal(line.ParagraphWidth - u, line.PixelsPerDip) - vectorToOrigin.X + origin.X,
                line.Formatter.IdealToReal(v, line.PixelsPerDip) + origin.Y);
        else
            xy = new Point(line.Formatter.IdealToReal(u, line.PixelsPerDip) + vectorToOrigin.X + origin.X,
                line.Formatter.IdealToReal(v, line.PixelsPerDip) + origin.Y);

        return xy;
    }

    internal static void UVToNominalXY(
        Point origin,
        Point vectorToOrigin,
        int u,
        int v,
        TextMetrics.FullTextLine line,
        out int nominalX,
        out int nominalY
    )
    {
        origin.Y += vectorToOrigin.Y;

        if (line.RightToLeft)
            nominalX = line.ParagraphWidth - u + TextFormatterImp.RealToIdeal(-vectorToOrigin.X + origin.X);
        else
            nominalX = u + TextFormatterImp.RealToIdeal(vectorToOrigin.X + origin.X);

        nominalY = v + TextFormatterImp.RealToIdeal(origin.Y);
    }

    internal static Rect RectUV(
        Point origin,
        LSPOINT topLeft,
        LSPOINT bottomRight,
        TextMetrics.FullTextLine line
    )
    {
        var dx = topLeft.x - bottomRight.x;
        if (dx is 1 or -1)
            // in certain situation LS can be off by 1
            bottomRight.x = topLeft.x;

        Rect rect = new(
            new Point(line.Formatter.IdealToReal(topLeft.x, line.PixelsPerDip),
                line.Formatter.IdealToReal(topLeft.y, line.PixelsPerDip)),
            new Point(line.Formatter.IdealToReal(bottomRight.x, line.PixelsPerDip),
                line.Formatter.IdealToReal(bottomRight.y, line.PixelsPerDip))
        );

        if (DoubleUtil.AreClose(rect.TopLeft.X, rect.BottomRight.X)) rect.Width = 0;

        if (DoubleUtil.AreClose(rect.TopLeft.Y, rect.BottomRight.Y)) rect.Height = 0;

        return rect;
    }

    internal void Move(int baselineMoveOffset)
    {
        BaselineMoveOffset += baselineMoveOffset;
    }

    private static DWriteFontFeature[] CreateDWriteFontFeatures(TextRunTypographyProperties textRunTypographyProperties)
    {
        if (textRunTypographyProperties != null)
        {
            if (textRunTypographyProperties.CachedFeatureSet != null)
                return textRunTypographyProperties.CachedFeatureSet;

            List<DWriteFontFeature> fontFeatures = new((int)CustomOpenTypeFeatures.Count);

            if (textRunTypographyProperties.CapitalSpacing)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.CapitalSpacing, 1));
            if (textRunTypographyProperties.CaseSensitiveForms)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.CaseSensitiveForms, 1));
            if (textRunTypographyProperties.ContextualAlternates)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.ContextualAlternates, 1));
            if (textRunTypographyProperties.ContextualLigatures)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.ContextualLigatures, 1));
            if (textRunTypographyProperties.DiscretionaryLigatures)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.DiscretionaryLigatures, 1));
            if (textRunTypographyProperties.HistoricalForms)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.HistoricalForms, 1));
            if (textRunTypographyProperties.HistoricalLigatures)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.HistoricalLigatures, 1));
            if (textRunTypographyProperties.Kerning)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.Kerning, 1));
            if (textRunTypographyProperties.MathematicalGreek)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.MathematicalGreek, 1));
            if (textRunTypographyProperties.SlashedZero)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.SlashedZero, 1));
            if (textRunTypographyProperties.StandardLigatures)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.StandardLigatures, 1));
            if (textRunTypographyProperties.StylisticSet1)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.StylisticSet1, 1));
            if (textRunTypographyProperties.StylisticSet10)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.StylisticSet10, 1));
            if (textRunTypographyProperties.StylisticSet11)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.StylisticSet11, 1));
            if (textRunTypographyProperties.StylisticSet12)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.StylisticSet12, 1));
            if (textRunTypographyProperties.StylisticSet13)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.StylisticSet13, 1));
            if (textRunTypographyProperties.StylisticSet14)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.StylisticSet14, 1));
            if (textRunTypographyProperties.StylisticSet15)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.StylisticSet15, 1));
            if (textRunTypographyProperties.StylisticSet16)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.StylisticSet16, 1));
            if (textRunTypographyProperties.StylisticSet17)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.StylisticSet17, 1));
            if (textRunTypographyProperties.StylisticSet18)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.StylisticSet18, 1));
            if (textRunTypographyProperties.StylisticSet19)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.StylisticSet19, 1));
            if (textRunTypographyProperties.StylisticSet2)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.StylisticSet2, 1));
            if (textRunTypographyProperties.StylisticSet20)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.StylisticSet20, 1));
            if (textRunTypographyProperties.StylisticSet3)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.StylisticSet3, 1));
            if (textRunTypographyProperties.StylisticSet4)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.StylisticSet4, 1));
            if (textRunTypographyProperties.StylisticSet5)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.StylisticSet5, 1));
            if (textRunTypographyProperties.StylisticSet6)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.StylisticSet6, 1));
            if (textRunTypographyProperties.StylisticSet7)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.StylisticSet7, 1));
            if (textRunTypographyProperties.StylisticSet8)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.StylisticSet8, 1));
            if (textRunTypographyProperties.StylisticSet9)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.StylisticSet9, 1));
            if (textRunTypographyProperties.EastAsianExpertForms)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.ExpertForms, 1));

            if (textRunTypographyProperties.AnnotationAlternates > 0)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.AlternateAnnotationForms,
                    checked((uint)textRunTypographyProperties.AnnotationAlternates)));
            if (textRunTypographyProperties.ContextualSwashes > 0)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.ContextualSwash,
                    checked((uint)textRunTypographyProperties.ContextualSwashes)));
            if (textRunTypographyProperties.StylisticAlternates > 0)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.StylisticAlternates,
                    checked((uint)textRunTypographyProperties.StylisticAlternates)));
            if (textRunTypographyProperties.StandardSwashes > 0)
                fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.Swash,
                    checked((uint)textRunTypographyProperties.StandardSwashes)));

            switch (textRunTypographyProperties.Capitals)
            {
                case FontCapitals.AllPetiteCaps:
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.PetiteCapitals, 1));
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.PetiteCapitalsFromCapitals, 1));
                    break;
                case FontCapitals.AllSmallCaps:
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.SmallCapitals, 1));
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.SmallCapitalsFromCapitals, 1));
                    break;
                case FontCapitals.PetiteCaps:
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.PetiteCapitals, 1));
                    break;
                case FontCapitals.SmallCaps:
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.SmallCapitals, 1));
                    break;
                case FontCapitals.Titling:
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.Titling, 1));
                    break;
                case FontCapitals.Unicase:
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.Unicase, 1));
                    break;
            }

            switch (textRunTypographyProperties.EastAsianLanguage)
            {
                case FontEastAsianLanguage.Simplified:
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.SimplifiedForms, 1));
                    break;
                case FontEastAsianLanguage.Traditional:
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.TraditionalForms, 1));
                    break;
                case FontEastAsianLanguage.TraditionalNames:
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.TraditionalNameForms, 1));
                    break;
                case FontEastAsianLanguage.NlcKanji:
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.NLCKanjiForms, 1));
                    break;
                case FontEastAsianLanguage.HojoKanji:
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.HojoKanjiForms, 1));
                    break;
                case FontEastAsianLanguage.Jis78:
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.JIS78Forms, 1));
                    break;
                case FontEastAsianLanguage.Jis83:
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.JIS83Forms, 1));
                    break;
                case FontEastAsianLanguage.Jis90:
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.JIS90Forms, 1));
                    break;
                case FontEastAsianLanguage.Jis04:
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.JIS04Forms, 1));
                    break;
            }

            switch (textRunTypographyProperties.Fraction)
            {
                case FontFraction.Stacked:
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.AlternativeFractions, 1));
                    break;
                case FontFraction.Slashed:
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.Fractions, 1));
                    break;
            }

            switch (textRunTypographyProperties.NumeralAlignment)
            {
                case FontNumeralAlignment.Proportional:
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.ProportionalFigures, 1));
                    break;
                case FontNumeralAlignment.Tabular:
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.TabularFigures, 1));
                    break;
            }

            switch (textRunTypographyProperties.NumeralStyle)
            {
                case FontNumeralStyle.Lining:
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.LiningFigures, 1));
                    break;
                case FontNumeralStyle.OldStyle:
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.OldStyleFigures, 1));
                    break;
            }

            switch (textRunTypographyProperties.Variants)
            {
                case FontVariants.Inferior:
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.ScientificInferiors, 1));
                    break;
                case FontVariants.Ordinal:
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.Ordinals, 1));
                    break;
                case FontVariants.Ruby:
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.RubyNotationForms, 1));
                    break;
                case FontVariants.Subscript:
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.Subscript, 1));
                    break;
                case FontVariants.Superscript:
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.Superscript, 1));
                    break;
            }

            switch (textRunTypographyProperties.EastAsianWidths)
            {
                case FontEastAsianWidths.Proportional:
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.ProportionalWidths, 1));
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.ProportionalAlternateWidth, 1));
                    break;
                case FontEastAsianWidths.Full:
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.FullWidth, 1));
                    break;
                case FontEastAsianWidths.Half:
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.HalfWidth, 1));
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.AlternateHalfWidth, 1));
                    break;
                case FontEastAsianWidths.Third:
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.ThirdWidths, 1));
                    break;
                case FontEastAsianWidths.Quarter:
                    fontFeatures.Add(new DWriteFontFeature(DWriteFontFeatureTag.QuarterWidths, 1));
                    break;
            }

            textRunTypographyProperties.CachedFeatureSet = [.. fontFeatures];
            return textRunTypographyProperties.CachedFeatureSet;
        }

        return null;
    }

    internal static unsafe void CompileFeatureSet(
        LSRun[] lsruns,
        int* pcchRuns,
        uint totalLength,
        out DWriteFontFeature[][] fontFeatures,
        out uint[] fontFeatureRanges
    )
    {
        Debug.Assert(lsruns != null && lsruns.Length > 0 && lsruns[0] != null);

        //
        //  Quick check for null properties
        //  Run properties should be all null or all not null
        //   
        if (lsruns[0].RunProp.TypographyProperties == null)
        {
            for (var i = 1; i < lsruns.Length; i++)
                if (lsruns[i].RunProp.TypographyProperties != null)
                    throw new ArgumentException(SR.CompileFeatureSet_InvalidTypographyProperties);

            fontFeatures = null;
            fontFeatureRanges = null;
            return;
        }
        //End of quick check. We will process custom features now.


        fontFeatures = new DWriteFontFeature[lsruns.Length][];
        fontFeatureRanges = new uint[lsruns.Length];

        for (var i = 0; i < lsruns.Length; i++)
        {
            var properties = lsruns[i].RunProp.TypographyProperties;
            fontFeatures[i] = CreateDWriteFontFeatures(properties);
            fontFeatureRanges[i] = checked((uint)pcchRuns[i]);
        }
    }

    internal static void CompileFeatureSet(
        TextRunTypographyProperties textRunTypographyProperties,
        uint totalLength,
        out DWriteFontFeature[][] fontFeatures,
        out uint[] fontFeatureRanges
    )
    {
        //
        //  Quick check for null properties
        //  Run properties should be all null or all not null
        //   
        if (textRunTypographyProperties == null)
        {
            fontFeatures = null;
            fontFeatureRanges = null;
        }
        else
        {
            // End of quick check. We will process custom features now.

            fontFeatures = new DWriteFontFeature[1][];
            fontFeatureRanges = new uint[1];
            fontFeatures[0] = CreateDWriteFontFeatures(textRunTypographyProperties);
            fontFeatureRanges[0] = totalLength;
        }
    }


    private enum CustomOpenTypeFeatures
    {
        AlternativeFractions,
        PetiteCapitalsFromCapitals,
        SmallCapitalsFromCapitals,
        ContextualAlternates,
        CaseSensitiveForms,
        ContextualLigatures,
        CapitalSpacing,
        ContextualSwash,
        CursivePositioning,
        DiscretionaryLigatures,
        ExpertForms,
        Fractions,
        FullWidth,
        HalfForms,
        HalantForms,
        AlternateHalfWidth,
        HistoricalForms,
        HorizontalKanaAlternates,
        HistoricalLigatures,
        HojoKanjiForms,
        HalfWidth,
        JIS78Forms,
        JIS83Forms,
        JIS90Forms,
        JIS04Forms,
        Kerning,
        StandardLigatures,
        LiningFigures,
        MathematicalGreek,
        AlternateAnnotationForms,
        NLCKanjiForms,
        OldStyleFigures,
        Ordinals,
        ProportionalAlternateWidth,
        PetiteCapitals,
        ProportionalFigures,
        ProportionalWidths,
        QuarterWidths,
        RubyNotationForms,
        StylisticAlternates,
        ScientificInferiors,
        SmallCapitals,
        SimplifiedForms,
        StylisticSet1,
        StylisticSet2,
        StylisticSet3,
        StylisticSet4,
        StylisticSet5,
        StylisticSet6,
        StylisticSet7,
        StylisticSet8,
        StylisticSet9,
        StylisticSet10,
        StylisticSet11,
        StylisticSet12,
        StylisticSet13,
        StylisticSet14,
        StylisticSet15,
        StylisticSet16,
        StylisticSet17,
        StylisticSet18,
        StylisticSet19,
        StylisticSet20,
        Subscript,
        Superscript,
        Swash,
        Titling,
        TraditionalNameForms,
        TabularFigures,
        TraditionalForms,
        ThirdWidths,
        Unicase,
        SlashedZero,
        Count
    }
}