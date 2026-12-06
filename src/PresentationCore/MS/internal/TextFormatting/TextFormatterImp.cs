// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Media;
using System.Windows.Media.TextFormatting;
using MS.Internal.FontCache;
using MS.Internal.Shaping;
using MS.Internal.Text.TextInterface;
using MS.Utility;

namespace MS.Internal.TextFormatting;

internal sealed class TextFormatterImp : TextFormatter
{
    private FrugalStructList<TextFormatterContext> _contextList; // LS context free list
    private readonly bool _multipleContextProhibited; // prohibit multiple contexts within the same formatter
    private GlyphingCache _glyphingCache; // Glyphing cache for font linking process
    private TextAnalyzer _textAnalyzer; // TextAnalyzer used for shaping process

    private const int MaxGlyphingCacheCapacity = 16;

    internal TextFormatterImp(TextFormattingMode textFormattingMode)
        : this(null, textFormattingMode)
    {
    }

    internal TextFormatterImp() : this(null, TextFormattingMode.Ideal)
    {
    }

    internal TextFormatterImp(TextFormatterContext soleContext, TextFormattingMode textFormattingMode)
    {
        TextFormattingMode = textFormattingMode;

        if (soleContext != null)
            _contextList.Add(soleContext);

        _multipleContextProhibited = _contextList.Count != 0;
    }


    ~TextFormatterImp()
    {
        CleanupInternal();
    }


    public override void Dispose()
    {
        CleanupInternal();
        base.Dispose();
        GC.SuppressFinalize(this);
    }


    private void CleanupInternal()
    {
        for (var i = 0; i < _contextList.Count; i++) _contextList[i].Destroy();
        _contextList.Clear();
    }


    public override TextLine FormatLine(
        TextSource textSource,
        int firstCharIndex,
        double paragraphWidth,
        TextParagraphProperties paragraphProperties,
        TextLineBreak previousLineBreak
    )
    {
        return FormatLineInternal(
            textSource,
            firstCharIndex,
            0, // lineLength
            paragraphWidth,
            paragraphProperties,
            previousLineBreak,
            new TextRunCache() // local cache, only live within this call
        );
    }


    public override TextLine FormatLine(
        TextSource textSource,
        int firstCharIndex,
        double paragraphWidth,
        TextParagraphProperties paragraphProperties,
        TextLineBreak previousLineBreak,
        TextRunCache textRunCache
    )
    {
        return FormatLineInternal(
            textSource,
            firstCharIndex,
            0, // lineLength
            paragraphWidth,
            paragraphProperties,
            previousLineBreak,
            textRunCache
        );
    }


#if OPTIMALBREAK_API
    public override TextLine RecreateLine(
#else
    internal override TextLine RecreateLine(
#endif
        TextSource textSource,
        int firstCharIndex,
        int lineLength,
        double paragraphWidth,
        TextParagraphProperties paragraphProperties,
        TextLineBreak previousLineBreak,
        TextRunCache textRunCache
    )
    {
        return FormatLineInternal(
            textSource,
            firstCharIndex,
            lineLength,
            paragraphWidth,
            paragraphProperties,
            previousLineBreak,
            textRunCache
        );
    }


    private TextLine FormatLineInternal(
        TextSource textSource,
        int firstCharIndex,
        int lineLength,
        double paragraphWidth,
        TextParagraphProperties paragraphProperties,
        TextLineBreak previousLineBreak,
        TextRunCache textRunCache
    )
    {
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordText, EventTrace.Level.Verbose,
            EventTrace.Event.WClientStringBegin, "TextFormatterImp.FormatLineInternal Start");

        // prepare formatting settings
        var settings = PrepareFormatSettings(
            textSource,
            firstCharIndex,
            paragraphWidth,
            paragraphProperties,
            previousLineBreak,
            textRunCache,
            lineLength != 0, // Do optimal break if break is given
            true, // isSingleLineFormatting
            TextFormattingMode
        );

        TextLine textLine = null;

        if (!settings.Pap.AlwaysCollapsible
            && previousLineBreak == null
            && lineLength <= 0
           )
            // simple text line.
            textLine = SimpleTextLine.Create(
                settings,
                firstCharIndex,
                RealToIdealFloor(paragraphWidth),
                textSource.PixelsPerDip
            );

        // content is complex, creating complex line
        textLine ??= new TextMetrics.FullTextLine(
            settings,
            firstCharIndex,
            lineLength,
            RealToIdealFloor(paragraphWidth),
            LineFlags.None
        );

        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordText, EventTrace.Level.Verbose,
            EventTrace.Event.WClientStringEnd, "TextFormatterImp.FormatLineInternal End");

        return textLine;
    }


    public override MinMaxParagraphWidth FormatMinMaxParagraphWidth(
        TextSource textSource,
        int firstCharIndex,
        TextParagraphProperties paragraphProperties
    )
    {
        return FormatMinMaxParagraphWidth(
            textSource,
            firstCharIndex,
            paragraphProperties,
            new TextRunCache() // local cache, only live within this call
        );
    }


    public override MinMaxParagraphWidth FormatMinMaxParagraphWidth(
        TextSource textSource,
        int firstCharIndex,
        TextParagraphProperties paragraphProperties,
        TextRunCache textRunCache
    )
    {
        // prepare formatting settings
        var settings = PrepareFormatSettings(
            textSource,
            firstCharIndex,
            0, // infinite paragraphWidth
            paragraphProperties,
            null, // always format the whole paragraph - no previousLineBreak
            textRunCache,
            false, // optimalBreak
            true, // isSingleLineFormatting
            TextFormattingMode
        );

        // create specialized line specifically for min/max calculation
        TextMetrics.FullTextLine line = new(
            settings,
            firstCharIndex,
            0, // lineLength
            0, // paragraph width has no significant meaning in min/max calculation
            LineFlags.KeepState | LineFlags.MinMax
        );

        // line width in this case is the width of a line when the entire paragraph is laid out
        // as a single long line.
        MinMaxParagraphWidth minMax = new(line.MinWidth, line.Width);
        line.Dispose();
        return minMax;
    }

    internal TextFormattingMode TextFormattingMode { get; }

#if OPTIMALBREAK_API
    public override TextParagraphCache CreateParagraphCache(
#else
    internal override TextParagraphCache CreateParagraphCache(
#endif
        TextSource textSource,
        int firstCharIndex,
        double paragraphWidth,
        TextParagraphProperties paragraphProperties,
        TextLineBreak previousLineBreak,
        TextRunCache textRunCache
    )
    {
        // prepare formatting settings
        var settings = PrepareFormatSettings(
            textSource,
            firstCharIndex,
            paragraphWidth,
            paragraphProperties,
            previousLineBreak,
            textRunCache,
            true, // optimalBreak
            false, // !isSingleLineFormatting
            TextFormattingMode
        );

        //
        // Optimal paragraph formatting session specific check
        //
        if (!settings.Pap.Wrap && settings.Pap.OptimalBreak)
            // Optimal paragraph must wrap.
            throw new ArgumentException(SR.OptimalParagraphMustWrap);

        // create paragraph content cache object
        return new TextParagraphCache(
            settings,
            firstCharIndex,
            RealToIdeal(paragraphWidth)
        );
    }


    private FormatSettings PrepareFormatSettings(
        TextSource textSource,
        int firstCharIndex,
        double paragraphWidth,
        TextParagraphProperties paragraphProperties,
        TextLineBreak previousLineBreak,
        TextRunCache textRunCache,
        bool useOptimalBreak,
        bool isSingleLineFormatting,
        TextFormattingMode textFormattingMode
    )
    {
        VerifyTextFormattingArguments(
            textSource,
            firstCharIndex,
            paragraphWidth,
            paragraphProperties,
            textRunCache
        );

        // No run cache object available, create one
        textRunCache.Imp ??= new TextRunCacheImp();

        // initialize formatting settings
        return new FormatSettings(
            this,
            textSource,
            textRunCache.Imp,
            new ParaProp(this, paragraphProperties, useOptimalBreak),
            previousLineBreak,
            isSingleLineFormatting,
            textFormattingMode,
            false
        );
    }


    private void VerifyTextFormattingArguments(
        TextSource textSource,
        int firstCharIndex,
        double paragraphWidth,
        TextParagraphProperties paragraphProperties,
        TextRunCache textRunCache
    )
    {
        ArgumentNullException.ThrowIfNull(textSource);

        ArgumentNullException.ThrowIfNull(textRunCache);

        ArgumentNullException.ThrowIfNull(paragraphProperties);

        if (paragraphProperties.DefaultTextRunProperties == null)
            throw new ArgumentNullException("paragraphProperties.DefaultTextRunProperties");

        if (paragraphProperties.DefaultTextRunProperties.Typeface == null)
            throw new ArgumentNullException("paragraphProperties.DefaultTextRunProperties.Typeface");

        ArgumentOutOfRangeException.ThrowIfEqual(paragraphWidth, double.NaN);
        ArgumentOutOfRangeException.ThrowIfNegative(paragraphWidth);
        ArgumentOutOfRangeException.ThrowIfEqual(paragraphWidth, double.PositiveInfinity);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(paragraphWidth, Constants.RealInfiniteWidth);

        var realMaxFontRenderingEmSize = Constants.RealInfiniteWidth / Constants.GreatestMutiplierOfEm;

        ArgumentOutOfRangeException.ThrowIfNegative(paragraphProperties.DefaultTextRunProperties.FontRenderingEmSize);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(paragraphProperties.DefaultTextRunProperties.FontRenderingEmSize,
            realMaxFontRenderingEmSize);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(paragraphProperties.Indent, Constants.RealInfiniteWidth);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(paragraphProperties.LineHeight, Constants.RealInfiniteWidth);
        ArgumentOutOfRangeException.ThrowIfNegative(paragraphProperties.DefaultIncrementalTab);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(paragraphProperties.DefaultIncrementalTab,
            Constants.RealInfiniteWidth);
    }


    internal static void VerifyCaretCharacterHit(
        CharacterHit characterHit,
        int cpFirst,
        int cchLength
    )
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(cpFirst, characterHit.FirstCharacterIndex);
        ArgumentOutOfRangeException.ThrowIfLessThan(cpFirst, characterHit.FirstCharacterIndex - cchLength);

        ArgumentOutOfRangeException.ThrowIfNegative(characterHit.TrailingLength, nameof(cchLength));
    }


    internal TextFormatterContext AcquireContext(
        object owner,
        IntPtr ploc
    )
    {
        Invariant.Assert(owner != null);

        TextFormatterContext context = null;

        int c;
        var contextCount = _contextList.Count;

        for (c = 0; c < contextCount; c++)
        {
            context = _contextList[c];

            if (ploc == IntPtr.Zero)
            {
                if (context.Owner == null)
                    break;
            }
            else if (ploc == context.Ploc)
            {
                // LS requires that we use the exact same context for line
                // destruction or hittesting (part of the reason is that LS
                // actually caches some run info in the context). So here
                // we use the actual PLSC as the context signature so we
                // locate the one we want.

                Debug.Assert(context.Owner == null);
                break;
            }
        }

        if (c == contextCount)
        {
            if (contextCount == 0 || !_multipleContextProhibited)
            {
                //  no free one exists, create a new one
                context = new TextFormatterContext();
                _contextList.Add(context);
            }
            else
            {
                // This instance of TextFormatter only allows a single context, reentering the
                // same TextFormatter in this case is not allowed.
                //
                // This requirement is currently enforced only during optimal break computation.
                // Client implementing nesting of optimal break content inside another must create
                // a separate TextFormatter instance for each content in different nesting level.
                throw new InvalidOperationException(SR.TextFormatterReentranceProhibited);
            }
        }

        Debug.Assert(context != null);

        context.Owner = owner;
        return context;
    }


    internal static MatrixTransform CreateAntiInversionTransform(
        InvertAxes inversion,
        double paragraphWidth,
        double lineHeight
    )
    {
        if (inversion == InvertAxes.None)
            // avoid creating unncessary pressure on GC when anti-transform is not needed.
            return null;

        double m11 = 1;
        double m22 = 1;
        double offsetX = 0;
        double offsetY = 0;

        if ((inversion & InvertAxes.Horizontal) != 0)
        {
            m11 = -m11;
            offsetX = paragraphWidth;
        }

        if ((inversion & InvertAxes.Vertical) != 0)
        {
            m22 = -m22;
            offsetY = lineHeight;
        }

        return new MatrixTransform(m11, 0, 0, m22, offsetX, offsetY);
    }

    internal static int CompareReal(double x, double y, double pixelsPerDip, TextFormattingMode mode)
    {
        var xDisplay = x;
        var yDisplay = y;

        if (mode == TextFormattingMode.Display)
        {
            xDisplay = RoundDipForDisplayMode(x, pixelsPerDip);
            yDisplay = RoundDipForDisplayMode(y, pixelsPerDip);
        }

        if (xDisplay > yDisplay) return 1;

        if (xDisplay < yDisplay) return -1;

        return 0;
    }

    internal static double RoundDip(double value, double pixelsPerDip, TextFormattingMode textFormattingMode)
    {
        if (TextFormattingMode.Display == textFormattingMode) return RoundDipForDisplayMode(value, pixelsPerDip);

        return value;
    }

    internal static double RoundDipForDisplayMode(double value, double pixelsPerDip)
    {
        return RoundDipForDisplayMode(value, pixelsPerDip, MidpointRounding.ToEven);
    }

    private static double RoundDipForDisplayMode(double value, double pixelsPerDip, MidpointRounding midpointRounding)
    {
        return Math.Round(value * pixelsPerDip, midpointRounding) / pixelsPerDip;
    }

    internal static double RoundDipForDisplayModeJustifiedText(double value, double pixelsPerDip)
    {
        return RoundDipForDisplayMode(value, pixelsPerDip, MidpointRounding.AwayFromZero);
    }

    internal static double IdealToRealWithNoRounding(double i)
    {
        return i * Constants.DefaultIdealToReal;
    }

    internal double IdealToReal(double i, double pixelsPerDip)
    {
        var value = IdealToRealWithNoRounding(i);
        if (TextFormattingMode == TextFormattingMode.Display) value = RoundDipForDisplayMode(value, pixelsPerDip);

        if (i > 0)
            // Non-zero values should not be converted to 0 accidentally through rounding, ensure that at least the min value is returned.
            value = Math.Max(value, Constants.DefaultIdealToReal);

        return value;
    }

    internal static int RealToIdeal(double i)
    {
        var value = (int)Math.Round(i * ToIdeal);
        if (i > 0)
            // Non-zero values should not be converted to 0 accidentally through rounding, ensure that at least the min value is returned.
            value = Math.Max(value, 1);
        return value;
    }

    internal static int RealToIdealFloor(double i)
    {
        var value = (int)Math.Floor(i * ToIdeal);
        if (i > 0)
            // Non-zero values should not be converted to 0 accidentally through rounding, ensure that at least the min value is returned.
            value = Math.Max(value, 1);
        return value;
    }

    internal static double ToIdeal => Constants.DefaultRealToIdeal;

    internal GlyphingCache GlyphingCache
    {
        get
        {
            _glyphingCache ??= new GlyphingCache(MaxGlyphingCacheCapacity);

            return _glyphingCache;
        }
    }

    internal TextAnalyzer TextAnalyzer
    {
        get
        {
            _textAnalyzer ??= DWriteFactory.Instance.CreateTextAnalyzer();

            return _textAnalyzer;
        }
    }
}