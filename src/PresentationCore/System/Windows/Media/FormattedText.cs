// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;
using System.Windows.Media.TextFormatting;
using MS.Internal;
using MS.Internal.FontCache;
using MS.Internal.TextFormatting;
using Wpf.Platform;
using Wpf.Platform.Text;

namespace System.Windows.Media;

public class FormattedText
{
    [Obsolete("Use the PixelsPerDip override", false)]
    public FormattedText(
        string textToFormat,
        CultureInfo culture,
        FlowDirection flowDirection,
        Typeface typeface,
        double emSize,
        Brush foreground) : this(
        textToFormat,
        culture,
        flowDirection,
        typeface,
        emSize,
        foreground,
        null,
        TextFormattingMode.Ideal
    )

    {
    }

    public FormattedText(
        string textToFormat,
        CultureInfo culture,
        FlowDirection flowDirection,
        Typeface typeface,
        double emSize,
        Brush foreground,
        double pixelsPerDip) : this(
        textToFormat,
        culture,
        flowDirection,
        typeface,
        emSize,
        foreground,
        null,
        TextFormattingMode.Ideal,
        pixelsPerDip
    )

    {
    }

    [Obsolete("Use the PixelsPerDip override", false)]
    public FormattedText(
        string textToFormat,
        CultureInfo culture,
        FlowDirection flowDirection,
        Typeface typeface,
        double emSize,
        Brush foreground,
        NumberSubstitution numberSubstitution) : this(
        textToFormat,
        culture,
        flowDirection,
        typeface,
        emSize,
        foreground,
        numberSubstitution,
        TextFormattingMode.Ideal
    )
    {
    }

    public FormattedText(
        string textToFormat,
        CultureInfo culture,
        FlowDirection flowDirection,
        Typeface typeface,
        double emSize,
        Brush foreground,
        NumberSubstitution numberSubstitution,
        double pixelsPerDip) : this(
        textToFormat,
        culture,
        flowDirection,
        typeface,
        emSize,
        foreground,
        numberSubstitution,
        TextFormattingMode.Ideal,
        pixelsPerDip
    )
    {
    }

    [Obsolete("Use the PixelsPerDip override", false)]
    public FormattedText(
        string textToFormat,
        CultureInfo culture,
        FlowDirection flowDirection,
        Typeface typeface,
        double emSize,
        Brush foreground,
        NumberSubstitution numberSubstitution,
        TextFormattingMode textFormattingMode)
    {
        InitFormattedText(textToFormat, culture, flowDirection, typeface, emSize, foreground, numberSubstitution,
            textFormattingMode, _pixelsPerDip);
    }

    public FormattedText(
        string textToFormat,
        CultureInfo culture,
        FlowDirection flowDirection,
        Typeface typeface,
        double emSize,
        Brush foreground,
        NumberSubstitution numberSubstitution,
        TextFormattingMode textFormattingMode,
        double pixelsPerDip)
    {
        InitFormattedText(textToFormat, culture, flowDirection, typeface, emSize, foreground, numberSubstitution,
            textFormattingMode, pixelsPerDip);
    }

    private void InitFormattedText(string textToFormat, CultureInfo culture, FlowDirection flowDirection,
        Typeface typeface,
        double emSize, Brush foreground, NumberSubstitution numberSubstitution, TextFormattingMode textFormattingMode,
        double pixelsPerDip)
    {
        ArgumentNullException.ThrowIfNull(textToFormat);

        ArgumentNullException.ThrowIfNull(typeface);

        ValidateCulture(culture);
        ValidateFlowDirection(flowDirection, "flowDirection");
        ValidateFontSize(emSize);
        _pixelsPerDip = pixelsPerDip;

        _textFormattingMode = textFormattingMode;
        Text = textToFormat;
        GenericTextRunProperties runProps = new(
            typeface,
            emSize,
            12.0f, // default hinting size
            _pixelsPerDip,
            null, // decorations
            foreground,
            null, // highlight background
            BaselineAlignment.Baseline,
            culture,
            numberSubstitution
        );
        _latestPosition = _formatRuns.SetValue(0, Text.Length, runProps, _latestPosition);

        _defaultParaProps = new GenericTextParagraphProperties(
            flowDirection,
            TextAlignment.Left,
            false,
            false,
            runProps,
            TextWrapping.WrapWithOverflow,
            0, // line height not specified
            0 // indentation not specified
        );

        InvalidateMetrics();
    }

    public string Text { get; private set; }

    public double PixelsPerDip
    {
        get => _pixelsPerDip;
        set
        {
            _pixelsPerDip = value;
            _defaultParaProps.DefaultTextRunProperties.PixelsPerDip = _pixelsPerDip;
        }
    }


    private static void ValidateCulture(CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);
    }

    private static void ValidateFontSize(double emSize)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(emSize);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(emSize, MaxFontEmSize);
        ArgumentOutOfRangeException.ThrowIfEqual(emSize, double.NaN);
    }

    private static void ValidateFlowDirection(FlowDirection flowDirection, string parameterName)
    {
        if ((int)flowDirection is < 0 or > (int)FlowDirection.RightToLeft)
            throw new InvalidEnumArgumentException(parameterName, (int)flowDirection, typeof(FlowDirection));
    }

    private int ValidateRange(int startIndex, int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(startIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(startIndex, Text.Length);

        var limit = startIndex + count;

        if (count < 0 || limit < startIndex || limit > Text.Length)
            throw new ArgumentOutOfRangeException(nameof(count));

        return limit;
    }

    private void InvalidateMetrics()
    {
        _metrics = null;
        _minWidth = double.MinValue;
    }

    public void SetForegroundBrush(Brush foregroundBrush)
    {
        SetForegroundBrush(foregroundBrush, 0, Text.Length);
    }

    public void SetForegroundBrush(Brush foregroundBrush, int startIndex, int count)
    {
        var limit = ValidateRange(startIndex, count);
        for (var i = startIndex; i < limit;)
        {
            SpanRider formatRider = new(_formatRuns, _latestPosition, i);
            i = Math.Min(limit, i + formatRider.Length);

            // Presharp warns that runProps is not validated, but it can never be null 
            // because the rider is already checked to be in range
            var runProps = formatRider.CurrentElement as GenericTextRunProperties;

            Invariant.Assert(runProps != null);

            if (runProps.ForegroundBrush == foregroundBrush)
                continue;

            GenericTextRunProperties newProps = new(
                runProps.Typeface,
                runProps.FontRenderingEmSize,
                runProps.FontHintingEmSize,
                _pixelsPerDip,
                runProps.TextDecorations,
                foregroundBrush,
                runProps.BackgroundBrush,
                runProps.BaselineAlignment,
                runProps.CultureInfo,
                runProps.NumberSubstitution
            );

            _latestPosition = _formatRuns.SetValue(formatRider.CurrentPosition, i - formatRider.CurrentPosition,
                newProps, formatRider.SpanPosition);
        }
    }

    public void SetFontFamily(string fontFamily)
    {
        SetFontFamily(fontFamily, 0, Text.Length);
    }

    public void SetFontFamily(string fontFamily, int startIndex, int count)
    {
        ArgumentNullException.ThrowIfNull(fontFamily);

        SetFontFamily(new FontFamily(fontFamily), startIndex, count);
    }

    public void SetFontFamily(FontFamily fontFamily)
    {
        SetFontFamily(fontFamily, 0, Text.Length);
    }

    public void SetFontFamily(FontFamily fontFamily, int startIndex, int count)
    {
        ArgumentNullException.ThrowIfNull(fontFamily);

        var limit = ValidateRange(startIndex, count);
        for (var i = startIndex; i < limit;)
        {
            SpanRider formatRider = new(_formatRuns, _latestPosition, i);
            i = Math.Min(limit, i + formatRider.Length);

            // Presharp warns that runProps is not validated, but it can never be null 
            // because the rider is already checked to be in range
            var runProps = formatRider.CurrentElement as GenericTextRunProperties;

            Invariant.Assert(runProps != null);

            var oldTypeface = runProps.Typeface;
            if (fontFamily.Equals(oldTypeface.FontFamily))
                continue;

            GenericTextRunProperties newProps = new(
                new Typeface(fontFamily, oldTypeface.Style, oldTypeface.Weight, oldTypeface.Stretch),
                runProps.FontRenderingEmSize,
                runProps.FontHintingEmSize,
                _pixelsPerDip,
                runProps.TextDecorations,
                runProps.ForegroundBrush,
                runProps.BackgroundBrush,
                runProps.BaselineAlignment,
                runProps.CultureInfo,
                runProps.NumberSubstitution
            );

            _latestPosition = _formatRuns.SetValue(formatRider.CurrentPosition, i - formatRider.CurrentPosition,
                newProps, formatRider.SpanPosition);
            InvalidateMetrics();
        }
    }


    public void SetFontSize(double emSize)
    {
        SetFontSize(emSize, 0, Text.Length);
    }

    public void SetFontSize(double emSize, int startIndex, int count)
    {
        ValidateFontSize(emSize);

        var limit = ValidateRange(startIndex, count);
        for (var i = startIndex; i < limit;)
        {
            SpanRider formatRider = new(_formatRuns, _latestPosition, i);
            i = Math.Min(limit, i + formatRider.Length);

            // Presharp warns that runProps is not validated, but it can never be null 
            // because the rider is already checked to be in range
            var runProps = formatRider.CurrentElement as GenericTextRunProperties;

            Invariant.Assert(runProps != null);

            if (runProps.FontRenderingEmSize == emSize)
                continue;

            GenericTextRunProperties newProps = new(
                runProps.Typeface,
                emSize,
                runProps.FontHintingEmSize,
                _pixelsPerDip,
                runProps.TextDecorations,
                runProps.ForegroundBrush,
                runProps.BackgroundBrush,
                runProps.BaselineAlignment,
                runProps.CultureInfo,
                runProps.NumberSubstitution
            );
            _latestPosition = _formatRuns.SetValue(formatRider.CurrentPosition, i - formatRider.CurrentPosition,
                newProps, formatRider.SpanPosition);

            InvalidateMetrics();
        }
    }

    public void SetCulture(CultureInfo culture)
    {
        SetCulture(culture, 0, Text.Length);
    }

    public void SetCulture(CultureInfo culture, int startIndex, int count)
    {
        ValidateCulture(culture);

        var limit = ValidateRange(startIndex, count);
        for (var i = startIndex; i < limit;)
        {
            SpanRider formatRider = new(_formatRuns, _latestPosition, i);
            i = Math.Min(limit, i + formatRider.Length);

            // Presharp warns that runProps is not validated, but it can never be null 
            // because the rider is already checked to be in range
            var runProps = formatRider.CurrentElement as GenericTextRunProperties;

            Invariant.Assert(runProps != null);

            if (runProps.CultureInfo.Equals(culture))
                continue;

            GenericTextRunProperties newProps = new(
                runProps.Typeface,
                runProps.FontRenderingEmSize,
                runProps.FontHintingEmSize,
                _pixelsPerDip,
                runProps.TextDecorations,
                runProps.ForegroundBrush,
                runProps.BackgroundBrush,
                runProps.BaselineAlignment,
                culture,
                runProps.NumberSubstitution
            );

            _latestPosition = _formatRuns.SetValue(formatRider.CurrentPosition, i - formatRider.CurrentPosition,
                newProps, formatRider.SpanPosition);
            InvalidateMetrics();
        }
    }

    public void SetNumberSubstitution(
        NumberSubstitution numberSubstitution
    )
    {
        SetNumberSubstitution(numberSubstitution, 0, Text.Length);
    }

    public void SetNumberSubstitution(
        NumberSubstitution numberSubstitution,
        int startIndex,
        int count
    )
    {
        var limit = ValidateRange(startIndex, count);
        for (var i = startIndex; i < limit;)
        {
            SpanRider formatRider = new(_formatRuns, _latestPosition, i);
            i = Math.Min(limit, i + formatRider.Length);

            // Presharp warns that runProps is not validated, but it can never be null 
            // because the rider is already checked to be in range
            var runProps = formatRider.CurrentElement as GenericTextRunProperties;

            Invariant.Assert(runProps != null);

            if (numberSubstitution != null)
            {
                if (numberSubstitution.Equals(runProps.NumberSubstitution))
                    continue;
            }
            else
            {
                if (runProps.NumberSubstitution == null)
                    continue;
            }

            GenericTextRunProperties newProps = new(
                runProps.Typeface,
                runProps.FontRenderingEmSize,
                runProps.FontHintingEmSize,
                _pixelsPerDip,
                runProps.TextDecorations,
                runProps.ForegroundBrush,
                runProps.BackgroundBrush,
                runProps.BaselineAlignment,
                runProps.CultureInfo,
                numberSubstitution
            );

            _latestPosition = _formatRuns.SetValue(formatRider.CurrentPosition, i - formatRider.CurrentPosition,
                newProps, formatRider.SpanPosition);
            InvalidateMetrics();
        }
    }

    public void SetFontWeight(FontWeight weight)
    {
        SetFontWeight(weight, 0, Text.Length);
    }

    public void SetFontWeight(FontWeight weight, int startIndex, int count)
    {
        var limit = ValidateRange(startIndex, count);
        for (var i = startIndex; i < limit;)
        {
            SpanRider formatRider = new(_formatRuns, _latestPosition, i);
            i = Math.Min(limit, i + formatRider.Length);

            // Presharp warns that runProps is not validated, but it can never be null 
            // because the rider is already checked to be in range
            var runProps = formatRider.CurrentElement as GenericTextRunProperties;

            Invariant.Assert(runProps != null);

            var oldTypeface = runProps.Typeface;
            if (oldTypeface.Weight == weight)
                continue;

            GenericTextRunProperties newProps = new(
                new Typeface(oldTypeface.FontFamily, oldTypeface.Style, weight, oldTypeface.Stretch),
                runProps.FontRenderingEmSize,
                runProps.FontHintingEmSize,
                _pixelsPerDip,
                runProps.TextDecorations,
                runProps.ForegroundBrush,
                runProps.BackgroundBrush,
                runProps.BaselineAlignment,
                runProps.CultureInfo,
                runProps.NumberSubstitution
            );
            _latestPosition = _formatRuns.SetValue(formatRider.CurrentPosition, i - formatRider.CurrentPosition,
                newProps, formatRider.SpanPosition);
            InvalidateMetrics();
        }
    }

    public void SetFontStyle(FontStyle style)
    {
        SetFontStyle(style, 0, Text.Length);
    }

    public void SetFontStyle(FontStyle style, int startIndex, int count)
    {
        var limit = ValidateRange(startIndex, count);
        for (var i = startIndex; i < limit;)
        {
            SpanRider formatRider = new(_formatRuns, _latestPosition, i);
            i = Math.Min(limit, i + formatRider.Length);

            // Presharp warns that runProps is not validated, but it can never be null 
            // because the rider is already checked to be in range
            var runProps = formatRider.CurrentElement as GenericTextRunProperties;

            Invariant.Assert(runProps != null);

            var oldTypeface = runProps.Typeface;
            if (oldTypeface.Style == style)
                continue;

            GenericTextRunProperties newProps = new(
                new Typeface(oldTypeface.FontFamily, style, oldTypeface.Weight, oldTypeface.Stretch),
                runProps.FontRenderingEmSize,
                runProps.FontHintingEmSize,
                _pixelsPerDip,
                runProps.TextDecorations,
                runProps.ForegroundBrush,
                runProps.BackgroundBrush,
                runProps.BaselineAlignment,
                runProps.CultureInfo,
                runProps.NumberSubstitution
            );

            _latestPosition = _formatRuns.SetValue(formatRider.CurrentPosition, i - formatRider.CurrentPosition,
                newProps, formatRider.SpanPosition);
            InvalidateMetrics(); // invalidate cached metrics
        }
    }

    public void SetFontStretch(FontStretch stretch)
    {
        SetFontStretch(stretch, 0, Text.Length);
    }

    public void SetFontStretch(FontStretch stretch, int startIndex, int count)
    {
        var limit = ValidateRange(startIndex, count);
        for (var i = startIndex; i < limit;)
        {
            SpanRider formatRider = new(_formatRuns, _latestPosition, i);
            i = Math.Min(limit, i + formatRider.Length);

            // Presharp warns that runProps is not validated, but it can never be null 
            // because the rider is already checked to be in range
            var runProps = formatRider.CurrentElement as GenericTextRunProperties;

            Invariant.Assert(runProps != null);

            var oldTypeface = runProps.Typeface;
            if (oldTypeface.Stretch == stretch)
                continue;

            GenericTextRunProperties newProps = new(
                new Typeface(oldTypeface.FontFamily, oldTypeface.Style, oldTypeface.Weight, stretch),
                runProps.FontRenderingEmSize,
                runProps.FontHintingEmSize,
                _pixelsPerDip,
                runProps.TextDecorations,
                runProps.ForegroundBrush,
                runProps.BackgroundBrush,
                runProps.BaselineAlignment,
                runProps.CultureInfo,
                runProps.NumberSubstitution
            );
            _latestPosition = _formatRuns.SetValue(formatRider.CurrentPosition, i - formatRider.CurrentPosition,
                newProps, formatRider.SpanPosition);

            InvalidateMetrics();
        }
    }

    public void SetFontTypeface(Typeface typeface)
    {
        SetFontTypeface(typeface, 0, Text.Length);
    }

    public void SetFontTypeface(Typeface typeface, int startIndex, int count)
    {
        var limit = ValidateRange(startIndex, count);
        for (var i = startIndex; i < limit;)
        {
            SpanRider formatRider = new(_formatRuns, _latestPosition, i);
            i = Math.Min(limit, i + formatRider.Length);

            // Presharp warns that runProps is not validated, but it can never be null 
            // because the rider is already checked to be in range
            var runProps = formatRider.CurrentElement as GenericTextRunProperties;

            Invariant.Assert(runProps != null);

            if (runProps.Typeface == typeface)
                continue;

            GenericTextRunProperties newProps = new(
                typeface,
                runProps.FontRenderingEmSize,
                runProps.FontHintingEmSize,
                _pixelsPerDip,
                runProps.TextDecorations,
                runProps.ForegroundBrush,
                runProps.BackgroundBrush,
                runProps.BaselineAlignment,
                runProps.CultureInfo,
                runProps.NumberSubstitution
            );

            _latestPosition = _formatRuns.SetValue(formatRider.CurrentPosition, i - formatRider.CurrentPosition,
                newProps, formatRider.SpanPosition);
            InvalidateMetrics();
        }
    }

    public void SetTextDecorations(TextDecorationCollection textDecorations)
    {
        SetTextDecorations(textDecorations, 0, Text.Length);
    }

    public void SetTextDecorations(TextDecorationCollection textDecorations, int startIndex, int count)
    {
        var limit = ValidateRange(startIndex, count);
        for (var i = startIndex; i < limit;)
        {
            SpanRider formatRider = new(_formatRuns, _latestPosition, i);
            i = Math.Min(limit, i + formatRider.Length);

            // Presharp warns that runProps is not validated, but it can never be null 
            // because the rider is already checked to be in range
            var runProps = formatRider.CurrentElement as GenericTextRunProperties;

            Invariant.Assert(runProps != null);

            if (runProps.TextDecorations == textDecorations)
                continue;

            GenericTextRunProperties newProps = new(
                runProps.Typeface,
                runProps.FontRenderingEmSize,
                runProps.FontHintingEmSize,
                _pixelsPerDip,
                textDecorations,
                runProps.ForegroundBrush,
                runProps.BackgroundBrush,
                runProps.BaselineAlignment,
                runProps.CultureInfo,
                runProps.NumberSubstitution
            );

            _latestPosition = _formatRuns.SetValue(formatRider.CurrentPosition, i - formatRider.CurrentPosition,
                newProps, formatRider.SpanPosition);
        }
    }


    private struct LineEnumerator : IEnumerator, IDisposable
    {
        private int _lineCount;
        private double _totalHeight;
        private TextLine _nextLine;
        private readonly TextFormatter _formatter;
        private readonly FormattedText _that;

        // these are needed because _currentLine can be disposed before the next MoveNext() call
        private double _previousHeight;

        // line break before _currentLine, needed in case we have to reformat it with collapsing symbol
        private TextLineBreak _previousLineBreak;

        internal LineEnumerator(FormattedText text)
        {
            _previousHeight = 0;
            Length = 0;
            _previousLineBreak = null;

            Position = 0;
            _lineCount = 0;
            _totalHeight = 0;
            Current = null;
            _nextLine = null;
            _formatter = TextFormatter.FromCurrentDispatcher(text._textFormattingMode);
            _that = text;
            _that._textSourceImpl ??= new TextSourceImplementation(_that);
        }

        public void Dispose()
        {
            Current?.Dispose();
            Current = null;
            _nextLine?.Dispose();
            _nextLine = null;
        }

        internal int Position { get; private set; }

        internal int Length { get; private set; }

        public TextLine Current { get; private set; }

        object IEnumerator.Current => Current;

        internal double CurrentParagraphWidth => MaxLineLength(_lineCount);

        private double MaxLineLength(int line)
        {
            if (_that._maxTextWidths == null)
                return _that._maxTextWidth;
            return _that._maxTextWidths[Math.Min(line, _that._maxTextWidths.Length - 1)];
        }

        public bool MoveNext()
        {
            if (Current == null)
            {
                // this is the first line
                if (_that.Text.Length == 0)
                    return false;

                Current = FormatLine(
                    _that._textSourceImpl,
                    Position,
                    MaxLineLength(_lineCount),
                    _that._defaultParaProps,
                    null // no previous line break
                );

                // check if this line fits the text height
                if (_totalHeight + Current.Height > _that._maxTextHeight)
                {
                    Current.Dispose();
                    Current = null;
                    return false;
                }

                Debug.Assert(_nextLine == null);
            }
            else
            {
                // there is no next line or it didn't fit
                // either way we're finished
                if (_nextLine == null)
                    return false;

                _totalHeight += _previousHeight;
                Position += Length;
                ++_lineCount;

                Current = _nextLine;
                _nextLine = null;
            }

            var currentLineBreak = Current.GetTextLineBreak();

            // this line is guaranteed to fit the text height
            Debug.Assert(_totalHeight + Current.Height <= _that._maxTextHeight);

            // now, check if the next line fits, we need to do this on this iteration
            // because we might need to add ellipsis to the current line
            // as a result of the next line measurement

            // maybe there is no next line at all
            if (Position + Current.Length < _that.Text.Length)
            {
                bool nextLineFits;

                if (_lineCount + 1 >= _that._maxLineCount)
                {
                    nextLineFits = false;
                }
                else
                {
                    _nextLine = FormatLine(
                        _that._textSourceImpl,
                        Position + Current.Length,
                        MaxLineLength(_lineCount + 1),
                        _that._defaultParaProps,
                        currentLineBreak
                    );
                    nextLineFits = _totalHeight + Current.Height + _nextLine.Height <= _that._maxTextHeight;
                }

                if (!nextLineFits)
                {
                    // next line doesn't fit
                    _nextLine?.Dispose();
                    _nextLine = null;

                    if (_that._trimming != TextTrimming.None && !Current.HasCollapsed)
                    {
                        // recreate the current line with ellipsis added
                        // Note: Paragraph ellipsis is not supported today. We'll workaround
                        // it here by faking a non-wrap text on finite column width.
                        var currentWrap = _that._defaultParaProps.TextWrapping;
                        _that._defaultParaProps.SetTextWrapping(TextWrapping.NoWrap);

                        currentLineBreak?.Dispose();

                        Current.Dispose();
                        Current = FormatLine(
                            _that._textSourceImpl,
                            Position,
                            MaxLineLength(_lineCount),
                            _that._defaultParaProps,
                            _previousLineBreak
                        );

                        currentLineBreak = Current.GetTextLineBreak();
                        _that._defaultParaProps.SetTextWrapping(currentWrap);
                    }
                }
            }

            _previousHeight = Current.Height;
            Length = Current.Length;

            _previousLineBreak?.Dispose();

            _previousLineBreak = currentLineBreak;

            return true;
        }


        private TextLine FormatLine(TextSource textSource, int textSourcePosition, double maxLineLength,
            TextParagraphProperties paraProps, TextLineBreak lineBreak)
        {
            var line = _formatter.FormatLine(
                textSource,
                textSourcePosition,
                maxLineLength,
                paraProps,
                lineBreak
            );

            if (_that._trimming != TextTrimming.None && line.HasOverflowed && line.Length > 0)
            {
                // what I really need here is the last displayed text run of the line
                // textSourcePosition + line.Length - 1 works except the end of paragraph case,
                // where line length includes the fake paragraph break run
                Debug.Assert(_that.Text.Length > 0 && textSourcePosition + line.Length <= _that.Text.Length + 1);

                SpanRider thatFormatRider = new(
                    _that._formatRuns,
                    _that._latestPosition,
                    Math.Min(textSourcePosition + line.Length - 1, _that.Text.Length - 1)
                );

                var lastRunProps = thatFormatRider.CurrentElement as GenericTextRunProperties;

                TextCollapsingProperties trailingEllipsis;

                if (_that._trimming == TextTrimming.CharacterEllipsis)
                {
                    trailingEllipsis = new TextTrailingCharacterEllipsis(maxLineLength, lastRunProps);
                }
                else
                {
                    Debug.Assert(_that._trimming == TextTrimming.WordEllipsis);
                    trailingEllipsis = new TextTrailingWordEllipsis(maxLineLength, lastRunProps);
                }

                var collapsedLine = line.Collapse(trailingEllipsis);

                if (collapsedLine != line)
                {
                    line.Dispose();
                    line = collapsedLine;
                }
            }

            return line;
        }


        public void Reset()
        {
            Position = 0;
            _lineCount = 0;
            _totalHeight = 0;
            Current = null;
            _nextLine = null;
        }
    }

    private LineEnumerator GetEnumerator()
    {
        return new LineEnumerator(this);
    }
#if NEVER
    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
#endif

    private void AdvanceLineOrigin(ref Point lineOrigin, TextLine currentLine)
    {
        var height = currentLine.Height;
        // advance line origin according to the flow direction
        switch (_defaultParaProps.FlowDirection)
        {
            case FlowDirection.LeftToRight:
            case FlowDirection.RightToLeft:
                lineOrigin.Y += height;
                break;
        }
    }


    private class CachedMetrics
    {
        public double Baseline;

        // vertical bounding box metrics
        public double Extent;

        // vertical
        public double Height;
        public double OverhangAfter;

        // horizontal bounding box metrics
        public double OverhangLeading;
        public double OverhangTrailing;

        // horizontal
        public double Width;
        public double WidthIncludingTrailingWhitespace;
    }

    public FlowDirection FlowDirection
    {
        get => _defaultParaProps.FlowDirection;
        set
        {
            ValidateFlowDirection(value, "value");
            _defaultParaProps.SetFlowDirection(value);
            InvalidateMetrics();
        }
    }

    public TextAlignment TextAlignment
    {
        get => _defaultParaProps.TextAlignment;
        set
        {
            _defaultParaProps.SetTextAlignment(value);
            InvalidateMetrics();
        }
    }

    public double LineHeight
    {
        get => _defaultParaProps.LineHeight;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);

            _defaultParaProps.SetLineHeight(value);
            InvalidateMetrics();
        }
    }

    public double MaxTextWidth
    {
        get => _maxTextWidth;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            _maxTextWidth = value;
            InvalidateMetrics();
        }
    }

    public void SetMaxTextWidths(double[] maxTextWidths)
    {
        if (maxTextWidths == null || maxTextWidths.Length <= 0)
            throw new ArgumentNullException(nameof(maxTextWidths));
        _maxTextWidths = maxTextWidths;
        InvalidateMetrics();
    }

    public double[] GetMaxTextWidths()
    {
        return _maxTextWidths == null ? null : (double[])_maxTextWidths.Clone();
    }

    public double MaxTextHeight
    {
        get => _maxTextHeight;
        set
        {
            if (value <= 0)
                throw new ArgumentOutOfRangeException(nameof(value),
                    SR.Format(SR.PropertyMustBeGreaterThanZero, "MaxTextHeight"));

            if (double.IsNaN(value))
                throw new ArgumentOutOfRangeException(nameof(value),
                    SR.Format(SR.PropertyValueCannotBeNaN, "MaxTextHeight"));

            _maxTextHeight = value;
            InvalidateMetrics();
        }
    }

    public int MaxLineCount
    {
        get => _maxLineCount;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
            _maxLineCount = value;
            InvalidateMetrics();
        }
    }


    public TextTrimming Trimming
    {
        get => _trimming;
        set
        {
            if ((int)value is < 0 or > (int)TextTrimming.WordEllipsis)
                throw new InvalidEnumArgumentException("value", (int)value, typeof(TextTrimming));

            _trimming = value;
            if (_trimming == TextTrimming.None)
                // if trimming is disabled, enforce emergency wrap
                _defaultParaProps.SetTextWrapping(TextWrapping.Wrap);
            else
                _defaultParaProps.SetTextWrapping(TextWrapping.WrapWithOverflow);

            InvalidateMetrics();
        }
    }


    private CachedMetrics Metrics
    {
        get
        {
            if (_metrics == null)
            {
#if WPF_XPLAT
                _metrics = VeloraDrawAndCalculateMetrics(null, new Point(), false);
#else
                // We need to obtain the metrics. DON'T compute black box metrics here because
                // they probably won't be needed and computing them requires GlyphRun creation. 
                // In the common case where a client measures and then draws, we'll format twice 
                // but create GlyphRuns only during drawing.

                _metrics = DrawAndCalculateMetrics(
                    null,           // drawing context
                    new Point(),    // drawing offset
                    false);         // don't calculate black box metrics
#endif
            }

            return _metrics;
        }
    }


    private CachedMetrics BlackBoxMetrics
    {
        get
        {
            if (_metrics == null || double.IsNaN(_metrics.Extent))
            {
#if WPF_XPLAT
                _metrics = VeloraDrawAndCalculateMetrics(null, new Point(), true);
#else
                // We need to obtain the metrics, including black box metrics.

                _metrics = DrawAndCalculateMetrics(
                    null,           // drawing context
                    new Point(),    // drawing offset
                    true);          // calculate black box metrics
#endif
            }

            return _metrics;
        }
    }


    public double Height => Metrics.Height;

    public double Extent => BlackBoxMetrics.Extent;

    public double Baseline => Metrics.Baseline;

    public double OverhangAfter => BlackBoxMetrics.OverhangAfter;

    public double OverhangLeading => BlackBoxMetrics.OverhangLeading;

    public double OverhangTrailing => BlackBoxMetrics.OverhangTrailing;

    public double Width => Metrics.Width;

    public double WidthIncludingTrailingWhitespace => Metrics.WidthIncludingTrailingWhitespace;

    public double MinWidth
    {
        get
        {
            if (_minWidth != double.MinValue)
                return _minWidth;

            _textSourceImpl ??= new TextSourceImplementation(this);

            _minWidth = TextFormatter.FromCurrentDispatcher(_textFormattingMode).FormatMinMaxParagraphWidth(
                _textSourceImpl,
                0, // textSourceCharacterIndex
                _defaultParaProps
            ).MinWidth;

            return _minWidth;
        }
    }


    public Geometry BuildHighlightGeometry(Point origin)
    {
        return BuildHighlightGeometry(origin, 0, Text.Length);
    }

    public Geometry BuildGeometry(Point origin)
    {
        GeometryGroup accumulatedGeometry = null;
        var lineOrigin = origin;

        DrawingGroup drawing = new();
        var ctx = drawing.Open();

        // we can't use foreach because it requires GetEnumerator and associated classes to be public
        // foreach (TextLine currentLine in this)

        using (var enumerator = GetEnumerator())
        {
            while (enumerator.MoveNext())
            {
                using var currentLine = enumerator.Current;
                currentLine.Draw(ctx, lineOrigin, InvertAxes.None);
                AdvanceLineOrigin(ref lineOrigin, currentLine);
            }
        }

        ctx.Close();

        //  recursively go down the DrawingGroup to build up the geometry
        CombineGeometryRecursive(drawing, ref accumulatedGeometry);

        // Make sure to always return Geometry.Empty from public methods for empty geometries.
        if (accumulatedGeometry == null || accumulatedGeometry.IsEmpty())
            return Geometry.Empty;
        return accumulatedGeometry;
    }

    public Geometry BuildHighlightGeometry(Point origin, int startIndex, int count)
    {
        ValidateRange(startIndex, count);

        PathGeometry accumulatedBounds = null;
        using (var enumerator = GetEnumerator())
        {
            var lineOrigin = origin;

            while (enumerator.MoveNext())
            {
                using var currentLine = enumerator.Current;
                var x0 = Math.Max(enumerator.Position, startIndex);
                var x1 = Math.Min(enumerator.Position + enumerator.Length, startIndex + count);

                // check if this line is intersects with the specified character range
                if (x0 < x1)
                {
                    var highlightBounds = currentLine.GetTextBounds(
                        x0,
                        x1 - x0
                    );

                    if (highlightBounds != null)
                        foreach (var bound in highlightBounds)
                        {
                            var rect = bound.Rectangle;

                            if (FlowDirection == FlowDirection.RightToLeft)
                                // Convert logical units (which extend leftward from the right edge
                                // of the paragraph) to physical units.
                                //
                                // Note that since rect is in logical units, rect.Right corresponds to 
                                // the visual *left* edge of the rectangle in the RTL case. Specifically,
                                // is the distance leftward from the right edge of the formatting rectangle
                                // whose width is the paragraph width passed to FormatLine.
                                //
                                rect.X = enumerator.CurrentParagraphWidth - rect.Right;

                            rect.X += lineOrigin.X;
                            rect.Y += lineOrigin.Y;

                            RectangleGeometry rectangleGeometry = new(rect);
                            if (accumulatedBounds == null)
                                accumulatedBounds = rectangleGeometry.GetAsPathGeometry();
                            else
                                accumulatedBounds = Geometry.Combine(accumulatedBounds, rectangleGeometry,
                                    GeometryCombineMode.Union, null);
                        }
                }

                AdvanceLineOrigin(ref lineOrigin, currentLine);
            }
        }

        if (accumulatedBounds == null || accumulatedBounds.IsEmpty())
            return null;

        return accumulatedBounds;
    }


    internal void Draw(
        DrawingContext dc,
        Point origin
    )
    {
#if WPF_XPLAT
        _metrics = VeloraDrawAndCalculateMetrics(dc, origin, true);
#else
        Point lineOrigin = origin;

        if (_metrics != null && !double.IsNaN(_metrics.Extent))
        {
            // we can't use foreach because it requires GetEnumerator and associated classes to be public
            // foreach (TextLine currentLine in this)

            using (LineEnumerator enumerator = GetEnumerator())
            {
                while (enumerator.MoveNext())
                {
                    using (TextLine currentLine = enumerator.Current)
                    {
                        currentLine.Draw(dc, lineOrigin, InvertAxes.None);
                        AdvanceLineOrigin(ref lineOrigin, currentLine);
                    }
                }
            }
        }
        else
        {
            // Calculate metrics as we draw to avoid formatting again if we need metrics later; we compute
            // black box metrics too because these are already known as a side-effect of drawing

            _metrics = DrawAndCalculateMetrics(dc, origin, true);
        }
#endif
    }

#if WPF_XPLAT
    private CachedMetrics VeloraDrawAndCalculateMetrics(DrawingContext dc, Point origin, bool getBlackBoxMetrics)
    {
        var metrics = new CachedMetrics();
        if (string.IsNullOrEmpty(Text))
        {
            metrics.Extent = getBlackBoxMetrics ? 0 : double.NaN;
            return metrics;
        }

        SpanRider rider = new(_formatRuns, _latestPosition, 0);
        var runProps = rider.CurrentElement as GenericTextRunProperties;
        var typeface = runProps?.Typeface ?? new Typeface("sans-serif");
        var emSize = runProps != null && runProps.FontRenderingEmSize > 0 ? runProps.FontRenderingEmSize : 12.0;
        var foreground = runProps?.ForegroundBrush;

        var glyphTypeface = typeface.VeloraResolveGlyphTypeface();
        var faceId = glyphTypeface?.VeloraFontFaceId ?? default;
        PositionedGlyph[] shaped = [];
        var ascent = emSize * 0.8;
        var lineHeight = emSize * 1.2;

        if (WpfPlatform.IsInitialized && faceId.Value != 0)
        {
            var textBackend = WpfPlatform.Current.Text;
            var fm = glyphTypeface.VeloraFontMetrics;
            if (fm.UnitsPerEm > 0)
            {
                var scale = emSize / fm.UnitsPerEm;
                var rawAscent = Math.Abs(fm.Ascent) * scale;
                var rawDescent = Math.Abs(fm.Descent) * scale;
                var rawGap = Math.Max(0, fm.LineGap) * scale;
                if (rawAscent > 0) ascent = rawAscent;
                if (rawAscent + rawDescent + rawGap > 0) lineHeight = rawAscent + rawDescent + rawGap;
            }

            shaped = textBackend.ShapeText(faceId, (float)emSize, Text.AsSpan())
                     ?? [];
        }
        else if (WpfPlatform.IsInitialized)
        {
            var textBackend = WpfPlatform.Current.Text;
            shaped = textBackend.ShapeText(faceId, (float)emSize, Text.AsSpan())
                     ?? [];
        }

        if (shaped.Length == 0)
        {
            shaped = new PositionedGlyph[Text.Length];
            var fallbackAdvance = (float)(emSize * 0.55);
            for (var i = 0; i < Text.Length; i++) shaped[i] = new PositionedGlyph(Text[i], fallbackAdvance, 0f, 0f);
            glyphTypeface ??= new GlyphTypeface(faceId,
                new FontMetrics((float)ascent, (float)(lineHeight - ascent), 0, (float)ascent, (float)(ascent * 0.6),
                    1000));
        }

        double totalWidth = 0;
        var indices = new ushort[shaped.Length];
        var advances = new double[shaped.Length];
        var offsets = new Point[shaped.Length];
        for (var i = 0; i < shaped.Length; i++)
        {
            indices[i] = (ushort)Math.Min(shaped[i].GlyphId, ushort.MaxValue);
            advances[i] = Math.Max(0, shaped[i].AdvanceX);
            offsets[i] = new Point(shaped[i].OffsetX, shaped[i].OffsetY);
            totalWidth += advances[i];
        }

        metrics.Baseline = ascent;
        metrics.Height = _defaultParaProps != null && _defaultParaProps.DefaultTextRunProperties != null &&
                         LineHeight > 0
            ? Math.Max(lineHeight, LineHeight)
            : lineHeight;
        metrics.Width = totalWidth;
        metrics.WidthIncludingTrailingWhitespace = totalWidth;
        metrics.Extent = getBlackBoxMetrics ? metrics.Height : double.NaN;

        if (dc != null && indices.Length > 0 && glyphTypeface != null)
        {
            var baselineOrigin = new Point(origin.X, origin.Y + ascent);
            var glyphRun = new GlyphRun(
                glyphTypeface,
                _defaultParaProps?.FlowDirection == FlowDirection.RightToLeft ? 1 : 0,
                false,
                emSize,
                (float)_pixelsPerDip,
                indices,
                baselineOrigin,
                advances,
                offsets,
                null,
                null,
                null,
                null,
                _defaultParaProps?.DefaultTextRunProperties?.CultureInfo != null
                    ? XmlLanguage.GetLanguage(_defaultParaProps.DefaultTextRunProperties.CultureInfo.IetfLanguageTag)
                    : null)
            {
                VeloraFontFaceId = faceId,
                VeloraPositionedGlyphs = shaped
            };

            dc.DrawGlyphRun(foreground, glyphRun);
        }

        return metrics;
    }
#endif

    private CachedMetrics DrawAndCalculateMetrics(DrawingContext dc, Point drawingOffset, bool getBlackBoxMetrics)
    {
        // The calculation for FormattedText.Width and Overhangs was wrong for Right and Center alignment.
        // Thus the fix of this bug is based on the fact that FormattedText always had 0 indent and no 
        // TextMarkerProperties. These assumptions enabled us to remove TextLine.Start from the calculation 
        // of the Width. TextLine.Start caused the calculation of FormattedText to be incorrect in cases 
        // of Right and Center alignment because it took on -ve values when ParagraphWidth was 0 (which indicates infinite width). 
        // This was a result of how TextFormatter interprets TextLine.Start. In the simplest case, it computes 
        // TextLine.Start as Paragraph Width - Line Width (for Right alignment).
        // So, the following two Debug.Asserts verify that the assumptions over which the bug fix was made are still valid 
        // and not changed by adding features to FormattedText. Incase these assumptions were invalidated, the bug fix 
        // should be revised and it will possibly involve alot of changes elsewhere.
        Debug.Assert(_defaultParaProps.Indent == 0.0,
            "FormattedText was assumed to always have 0 indent. This assumption has changed and thus the calculation of Width and Overhangs should be revised.");
        Debug.Assert(_defaultParaProps.TextMarkerProperties == null,
            "FormattedText was assumed to always have no TextMarkerProperties. This assumption has changed and thus the calculation of Width and Overhangs should be revised.");
        CachedMetrics metrics = new();

        if (Text.Length == 0) return metrics;

        // we can't use foreach because it requires GetEnumerator and associated classes to be public
        // foreach (TextLine currentLine in this)

        using (var enumerator = GetEnumerator())
        {
            var first = true;

            double accBlackBoxLeft, accBlackBoxTop, accBlackBoxRight, accBlackBoxBottom;
            accBlackBoxLeft = accBlackBoxTop = double.MaxValue;
            accBlackBoxRight = accBlackBoxBottom = double.MinValue;

            Point origin = new(0, 0);

            // Holds the TextLine.Start of the longest line. Thus it will hold the minimum value 
            // of TextLine.Start among all the lines that forms the text. The overhangs (leading and trailing) 
            // are calculated with an offset as a result of the same issue with TextLine.Start. 
            // So, we compute this offset and remove it later from the values of the overhangs.
            var lineStartOfLongestLine = double.MaxValue;
            while (enumerator.MoveNext())
            {
                // enumerator will dispose the currentLine
                using var currentLine = enumerator.Current;
                // if we're drawing, do it first as this will compute black box metrics as a side-effect
                if (dc != null)
                    currentLine.Draw(
                        dc,
                        new Point(origin.X + drawingOffset.X, origin.Y + drawingOffset.Y),
                        InvertAxes.None
                    );

                if (getBlackBoxMetrics)
                {
                    var blackBoxLeft = origin.X + currentLine.Start + currentLine.OverhangLeading;
                    var blackBoxRight = origin.X + currentLine.Start + currentLine.Width - currentLine.OverhangTrailing;
                    var blackBoxBottom = origin.Y + currentLine.Height + currentLine.OverhangAfter;
                    var blackBoxTop = blackBoxBottom - currentLine.Extent;

                    accBlackBoxLeft = Math.Min(accBlackBoxLeft, blackBoxLeft);
                    accBlackBoxRight = Math.Max(accBlackBoxRight, blackBoxRight);
                    accBlackBoxBottom = Math.Max(accBlackBoxBottom, blackBoxBottom);
                    accBlackBoxTop = Math.Min(accBlackBoxTop, blackBoxTop);

                    metrics.OverhangAfter = currentLine.OverhangAfter;
                }

                metrics.Height += currentLine.Height;
                metrics.Width = Math.Max(metrics.Width, currentLine.Width);
                metrics.WidthIncludingTrailingWhitespace = Math.Max(metrics.WidthIncludingTrailingWhitespace,
                    currentLine.WidthIncludingTrailingWhitespace);
                lineStartOfLongestLine = Math.Min(lineStartOfLongestLine, currentLine.Start);

                if (first)
                {
                    metrics.Baseline = currentLine.Baseline;
                    first = false;
                }

                AdvanceLineOrigin(ref origin, currentLine);
            }

            if (getBlackBoxMetrics)
            {
                metrics.Extent = accBlackBoxBottom - accBlackBoxTop;
                metrics.OverhangLeading = accBlackBoxLeft - lineStartOfLongestLine;
                metrics.OverhangTrailing = metrics.Width - (accBlackBoxRight - lineStartOfLongestLine);
            }
            else
            {
                // indicate that black box metrics are not known
                metrics.Extent = double.NaN;
            }
        }

        return metrics;
    }


    private class TextSourceImplementation : TextSource
    {
        private readonly FormattedText _that;

        public TextSourceImplementation(FormattedText text)
        {
            _that = text;
            PixelsPerDip = _that.PixelsPerDip;
        }

        public override TextRun GetTextRun(
            int textSourceCharacterIndex
        )
        {
            if (textSourceCharacterIndex >= _that.Text.Length) return new TextEndOfParagraph(1);

            SpanRider thatFormatRider = new(
                _that._formatRuns,
                _that._latestPosition,
                textSourceCharacterIndex
            );

            TextRunProperties properties = thatFormatRider.CurrentElement as GenericTextRunProperties;
            TextCharacters textCharacters = new(_that.Text,
                textSourceCharacterIndex,
                thatFormatRider.Length,
                properties
            );
            properties.PixelsPerDip = PixelsPerDip;
            return textCharacters;
        }


        public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(
            int textSourceCharacterIndexLimit
        )
        {
            var charString = CharacterBufferRange.Empty;
            CultureInfo culture = null;

            if (textSourceCharacterIndexLimit > 0)
            {
                SpanRider thatFormatRider = new(
                    _that._formatRuns,
                    _that._latestPosition,
                    textSourceCharacterIndexLimit - 1
                );

                charString = new CharacterBufferRange(
                    new CharacterBufferReference(_that.Text, thatFormatRider.CurrentSpanStart),
                    textSourceCharacterIndexLimit - thatFormatRider.CurrentSpanStart
                );

                culture = ((TextRunProperties)thatFormatRider.CurrentElement).CultureInfo;
            }

            return new TextSpan<CultureSpecificCharacterBufferRange>(
                charString.Length,
                new CultureSpecificCharacterBufferRange(culture, charString)
            );
        }

        public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(
            int textSourceCharacterIndex
        )
        {
            throw new NotSupportedException();
        }
    }


    private void CombineGeometryRecursive(Drawing drawing, ref GeometryGroup accumulatedGeometry)
    {
        if (drawing is DrawingGroup group)
        {
            // recursively go down for DrawingGroup
            foreach (var child in group.Children) CombineGeometryRecursive(child, ref accumulatedGeometry);
        }
        else
        {
            if (drawing is GlyphRunDrawing glyphRunDrawing)
            {
                // process glyph run
                var glyphRun = glyphRunDrawing.GlyphRun;
                if (glyphRun != null)
                {
                    var glyphRunGeometry = glyphRun.BuildGeometry();

                    if (!glyphRunGeometry.IsEmpty())
                    {
                        accumulatedGeometry ??= new GeometryGroup
                        {
                            FillRule = FillRule.Nonzero
                        };
                        accumulatedGeometry.Children.Add(glyphRunGeometry);
                    }
                }
            }
            else
            {
                if (drawing is GeometryDrawing geometryDrawing)
                {
                    // process geometry (i.e. TextDecoration on the line)
                    var geometry = geometryDrawing.Geometry;

                    if (geometry != null)
                    {
                        if (geometry is LineGeometry lineGeometry)
                        {
                            // For TextDecoration drawn by DrawLine(), the geometry is a LineGeometry which has no 
                            // bounding area. So this line won't show up. Work aroud it by increase the Bounding rect 
                            // to be Pen's thickness                        

                            var bound = lineGeometry.Bounds;
                            if (bound.Height == 0)
                                bound.Height = geometryDrawing.Pen.Thickness;
                            else if (bound.Width == 0) bound.Width = geometryDrawing.Pen.Thickness;

                            // convert the line geometry into a rectangle geometry
                            // we lost line cap info here
                            geometry = new RectangleGeometry(bound);
                        }

                        accumulatedGeometry ??= new GeometryGroup
                        {
                            FillRule = FillRule.Nonzero
                        };
                        accumulatedGeometry.Children.Add(geometry);
                    }
                }
            }
        }
    }


    // properties and format runs
    private double _pixelsPerDip = Util.PixelsPerDip;
    private readonly SpanVector _formatRuns = new(null);
    private SpanPosition _latestPosition;

    private GenericTextParagraphProperties _defaultParaProps;

    private double _maxTextWidth;
    private double[] _maxTextWidths;
    private double _maxTextHeight = double.MaxValue;
    private int _maxLineCount = int.MaxValue;
    private TextTrimming _trimming = TextTrimming.WordEllipsis;

    private TextFormattingMode _textFormattingMode;

    // text source callbacks
    private TextSourceImplementation _textSourceImpl;

    // cached metrics
    private CachedMetrics _metrics;
    private double _minWidth;


    private const double MaxFontEmSize = Constants.RealInfiniteWidth / Constants.GreatestMutiplierOfEm;
}