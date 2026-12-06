// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//  Contents:  Complex implementation of TextLine

using System.Collections;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;

namespace MS.Internal.TextFormatting;

internal partial struct TextMetrics : ITextMetrics
{
    internal class FullTextLine : TextLine
    {
        private readonly TextFormattingMode
            _textFormattingMode; // The TextFormattingMode of the line (Ideal or Display).

        private TextCollapsedRange _collapsedRange; // line-end collapsed range
        private FormattedTextSymbols _collapsingSymbol; // line-end collapsing symbol
        private int _depthQueryMax; // maximum depth of reversals used in querying

        private ArrayList _lsrunsMainText; // list of lsrun of main text
        private ArrayList _lsrunsMarkerText; // list of lsrun of marker text
        private TextMetrics _metrics; // Text metrics
        private Overhang _overhang; // overhang metrics
        private IntPtr _ploc; // actual LS context
        private IntPtr _ploline; // actual LS line

        private SpanVector _plsrunVector; // plsrun span vector indexed by lscp
        private StatusFlags _statusFlags; // status flags of the line
        private int _textMinWidthAtTrailing; // smallest text width excluding trailing whitespaces

        internal FullTextLine(
            FormatSettings settings,
            int cpFirst,
            int lineLength,
            int paragraphWidth,
            LineFlags lineFlags
        )
            : this(settings.TextFormattingMode, settings.Pap.Justify, settings.TextSource.PixelsPerDip)
        {
            if ((lineFlags & LineFlags.KeepState) != 0
                || settings.Pap.AlwaysCollapsible)
                _statusFlags |= StatusFlags.KeepState;

            var finiteFormatWidth = settings.GetFiniteFormatWidth(paragraphWidth);

            var fullText = FullTextState.Create(settings, cpFirst, finiteFormatWidth);

            // formatting the line
            FormatLine(
                fullText,
                cpFirst,
                lineLength,
                fullText.FormatWidth,
                finiteFormatWidth,
                paragraphWidth,
                lineFlags,
                null // collapsingSymbol
            );
        }


        private FullTextLine(TextFormattingMode textFormattingMode, bool justify, double pixelsPerDip) : base(
            pixelsPerDip)
        {
            _textFormattingMode = textFormattingMode;
            if (justify) _statusFlags |= StatusFlags.IsJustified;
            _metrics = new TextMetrics
            {
                _pixelsPerDip = pixelsPerDip
            };
            _ploline = IntPtr.Zero;
        }


        public override int TrailingWhitespaceLength
        {
            get
            {
                // figure out number of trailing whitespaces

                if (_metrics._textWidth == _metrics._textWidthAtTrailing)
                    // LS doesnt see any trailing space (last character in a line or character before
                    // EOP is not space). We count only the length of EOP run that we count as our
                    // trailing whitespace.
                    return _metrics.NewlineLength;

                // LS sees some trailing spaces (last character in a line or character before EOP
                // is space). We calculate number of trailing spaces based on the cp following
                // the last non-trailing space recognized by LS.
                var characterHit = CharacterHitFromDistance(_metrics._textWidthAtTrailing + _metrics._textStart);
                return CpFirst + _metrics._cchLength - characterHit.FirstCharacterIndex - characterHit.TrailingLength;
            }
        }


        public override int Length => _metrics.Length;


        public override int DependentLength => _metrics.DependentLength;


        public override int NewlineLength => _metrics.NewlineLength;


        public override double Start => _metrics.Start;


        public override double Width => _metrics.Width;


        public override double WidthIncludingTrailingWhitespace => _metrics.WidthIncludingTrailingWhitespace;


        public override double Height => _metrics.Height;


        public override double TextHeight => _metrics.TextHeight;


        public override double Baseline => _metrics.Baseline;


        public override double TextBaseline => _metrics.TextBaseline;


        public override double MarkerBaseline => _metrics.MarkerBaseline;


        public override double MarkerHeight => _metrics.MarkerHeight;


        public override double Extent
        {
            get
            {
                CheckBoundingBox();
                return _overhang.Extent;
            }
        }


        public override double OverhangLeading
        {
            get
            {
                CheckBoundingBox();
                return _overhang.Leading;
            }
        }


        public override double OverhangTrailing
        {
            get
            {
                CheckBoundingBox();
                return _overhang.Trailing;
            }
        }


        public override double OverhangAfter
        {
            get
            {
                CheckBoundingBox();
                return _overhang.Extent - Height - _overhang.Before;
            }
        }


        public override bool HasOverflowed => (_statusFlags & StatusFlags.HasOverflowed) != 0;


        public override bool HasCollapsed => (_statusFlags & StatusFlags.HasCollapsed) != 0;


        public override bool IsTruncated => (_statusFlags & StatusFlags.IsTruncated) != 0;


        public int CpFirst { get; private set; }

        public TextSource TextSource { get; private set; }

        internal int BaselineOffset => _metrics._baselineOffset;

        internal int ParagraphWidth { get; private set; }

        internal double MinWidth =>
            _metrics._formatter.IdealToReal(_textMinWidthAtTrailing + _metrics._textStart, PixelsPerDip);

        internal bool RightToLeft => (_statusFlags & StatusFlags.RightToLeft) != 0;

        internal TextFormatterImp Formatter => _metrics._formatter;

        internal bool IsJustified => (_statusFlags & StatusFlags.IsJustified) != 0;

        internal TextDecorationCollection TextDecorations { get; private set; }

        internal Brush DefaultTextDecorationsBrush { get; private set; }

#if DEBUG
        internal FullTextState FullTextState { get; private set; }
#endif


        ~FullTextLine()
        {
            DisposeInternal(true);
        }


        public override void Dispose()
        {
            DisposeInternal(false);
            GC.SuppressFinalize(this);
        }


        private void DisposeInternal(bool finalizing)
        {
            if (_ploline != IntPtr.Zero)
            {
                UnsafeNativeMethods.LoDisposeLine(_ploline, finalizing);

                _ploline = IntPtr.Zero;
                GC.KeepAlive(this);
            }
        }


        private void FormatLine(
            FullTextState fullText,
            int cpFirst,
            int lineLength,
            int formatWidth,
            int finiteFormatWidth,
            int paragraphWidth,
            LineFlags lineFlags,
            FormattedTextSymbols collapsingSymbol
        )
        {
            _metrics._formatter = fullText.Formatter;
            Debug.Assert(_metrics._formatter != null);

            var store = fullText.TextStore;
            var markerStore = fullText.TextMarkerStore;
            var settings = store.Settings;
            var pap = settings.Pap;

            TextDecorations = pap.TextDecorations;
            if (TextDecorations != null)
            {
                if (TextDecorations.Count != 0)
                    DefaultTextDecorationsBrush = pap.DefaultTextDecorationsBrush;
                else
                    TextDecorations = null;
            }

            // acquiring LS context
            var context = _metrics._formatter.AcquireContext(fullText, IntPtr.Zero);

            LsLInfo plslineInfo = new();
            LsLineWidths lineWidths = new();

            fullText.SetTabs(context);

            var lscpLineLength = 0; // line length in LSCP
            if (lineLength > 0)
                // line length is previously known (e.g. during optimal paragraph formatting),
                // prefetch lsruns up to the specified line length.
                lscpLineLength = PrefetchLSRuns(store, cpFirst, lineLength);

            var lserr = context.CreateLine(
                cpFirst,
                lscpLineLength,
                formatWidth,
                lineFlags,
                IntPtr.Zero, // single-line formatting does not require break record
                out var ploline,
                out plslineInfo,
                out _depthQueryMax,
                out lineWidths
            );

            // Did we exceed the LineServices maximum line width?
            if (lserr == LsErr.TooLongParagraph)
            {
                // Determine where to insert a fake line break. FullTextState.CpMeasured
                // is a reasonable estimate since we know the nominal widths up to that
                // point fit within the margin.
                var cpLimit = fullText.CpMeasured;
                var subtract = 1;

                for (;;)
                {
                    // The line must contain at least one character position.
                    if (cpLimit < 1) cpLimit = 1;

                    store.InsertFakeLineBreak(cpLimit);

                    lserr = context.CreateLine(
                        cpFirst,
                        lscpLineLength,
                        formatWidth,
                        lineFlags,
                        IntPtr.Zero, // single-line formatting does not require break record
                        out ploline,
                        out plslineInfo,
                        out _depthQueryMax,
                        out lineWidths
                    );

                    if (lserr != LsErr.TooLongParagraph || cpLimit == 1)
                        // We're done or can't chop off any more text.
                        break;

                    // Chop off more text and try again. Double the amount of
                    // text we chop off each time so we retry too many times.
                    cpLimit = fullText.CpMeasured - subtract;
                    subtract *= 2;
                }
            }

            _ploline = ploline;

            // get the exception in context before it is released
            var callbackException = context.CallbackException;

            // release the context
            context.Release();

            if (lserr != LsErr.None)
            {
                GC.SuppressFinalize(this);
                if (callbackException != null)
                    // rethrow exception thrown in callbacks
                    throw WrapException(callbackException);

                // throw with LS error codes
                TextFormatterContext.ThrowExceptionFromLsError(SR.Format(SR.CreateLineFailure, lserr), lserr);
            }

            // keep context alive at least till here
            GC.KeepAlive(context);

            unsafe
            {
                // construct text metrics for the line
                _metrics.Compute(
                    fullText,
                    cpFirst,
                    paragraphWidth,
                    collapsingSymbol,
                    ref lineWidths,
                    &plslineInfo
                );
            }

            // keep record for min width as we may be formatting min/max
            _textMinWidthAtTrailing = lineWidths.upMinStartTrailing - _metrics._textStart;

            if (collapsingSymbol != null)
            {
                _collapsingSymbol = collapsingSymbol;
                _textMinWidthAtTrailing += TextFormatterImp.RealToIdeal(collapsingSymbol.Width);
            }
            else
            {
                // overflow detection for potential collapsible line
                if (_metrics._textStart + _metrics._textWidthAtTrailing > finiteFormatWidth)
                {
                    var hasOverflowed = true;
                    if (_textFormattingMode == TextFormattingMode.Display)
                    {
                        // apply display-mode rounding before checking for overflow
                        var realWidth = Width;
                        var realFormatWidth = _metrics._formatter.IdealToReal(finiteFormatWidth, PixelsPerDip);
                        hasOverflowed = TextFormatterImp.CompareReal(realWidth, realFormatWidth, PixelsPerDip,
                            _textFormattingMode) > 0;
                    }

                    if (hasOverflowed)
                    {
                        // line has overflowed
                        _statusFlags |= StatusFlags.HasOverflowed;

                        // let's keep the full text state around. We'll need it later for collapsing
                        FullTextState = fullText;
                    }
                }
            }

            if (fullText != null
                && (fullText.KeepState
                    || (_statusFlags & StatusFlags.KeepState) != 0
                )
               )
                // the state of full text is to be kept after formatting is done
                FullTextState = fullText;

            // retain all line properties for interactive operations
            _ploc = context.Ploc;
            CpFirst = cpFirst;
            ParagraphWidth = paragraphWidth;

            if (pap.RightToLeft)
                _statusFlags |= StatusFlags.RightToLeft;

            if (plslineInfo.fForcedBreak != 0)
                _statusFlags |= StatusFlags.IsTruncated;

            // retain the state of plsruns
            _plsrunVector = store.PlsrunVector;
            _lsrunsMainText = store.LsrunList;

            if (markerStore != null)
                _lsrunsMarkerText = markerStore.LsrunList;

            // we store the text source in the line in case drawing code calls
            // the TextSource to find out the text effect index.
            // Note: Remove this when we remove text effect index callback.
            TextSource = settings.TextSource;
        }


        private static Exception WrapException(Exception caughtException)
        {
            // We're going to try to create a new exception of the same type as caughtException.
            var t = caughtException.GetType();

            // Make sure the type is public to avoid MethodAccessException in partial trust.
            if (t.IsPublic)
            {
                // Look for a public instance constructor with signature ctor(Exception)
                var constructor = t.GetConstructor(
                    [typeof(Exception)]
                );
                if (constructor != null)
                    return (Exception)constructor.Invoke(
                        [caughtException]
                    );

                // Look for a public instance constructor with signature ctor(string,Exception)
                constructor = t.GetConstructor(
                    [typeof(string), typeof(Exception)]
                );
                if (constructor != null)
                    return (Exception)constructor.Invoke(
                        [caughtException.Message, caughtException]
                    );
            }

            // We couldn't find an appropriate constructor so fall back to returning the original
            // exception object. We don't want to wrap the exception in some arbitrary exception type
            // because the client may have thrown the exception and may want to catch it higher up
            // the stack.
            //
            // The disadvantage of throwing the same object again is the original stack is lost. This
            // makes debugging harder (partially mitigated by the stack trace string available via
            // the Data property -- but only in full dumps), and means Watson errors will be bucketized
            // only based on the current stack, i.e., FormatLine. Hopefully this case will be rare.
            //
            return caughtException;
        }


        private void AppendCollapsingSymbol(
            FormattedTextSymbols symbol
        )
        {
            Debug.Assert(_collapsingSymbol == null && symbol != null);

            _collapsingSymbol = symbol;
            var symbolIdealWidth = TextFormatterImp.RealToIdeal(symbol.Width);
            _metrics.AppendCollapsingSymbolWidth(symbolIdealWidth);
            _textMinWidthAtTrailing += symbolIdealWidth;
        }


        private int PrefetchLSRuns(
            TextStore store,
            int cpFirst,
            int lineLength
        )
        {
            Debug.Assert(lineLength > 0);

            LSRun lsrun;
            var prefetchLength = 0;
            var lscpLineLength = 0;

            var lastSpanLength = 0;
            var lastRunLength = 0;

            do
            {
                lsrun = store.FetchLSRun(
                    cpFirst + lscpLineLength,
                    _textFormattingMode,
                    false,
                    out var plsrun,
                    out var lsrunOffset,
                    out var lsrunLength
                );

                if (lineLength == prefetchLength && lsrun.Type == Plsrun.Reverse) break;

                lastSpanLength = lsrunLength;
                lastRunLength = lsrun.Length;

                lscpLineLength += lastSpanLength;
                prefetchLength += lastRunLength;
            } while (!TextStore.IsNewline(lsrun.Type)
                     && lineLength >= prefetchLength
                    );

            // calibrate the LSCP length to the LSCP equivalence of the last CP of the line

            if (prefetchLength == lineLength || lastSpanLength == lastRunLength)
                return lscpLineLength - prefetchLength + lineLength;

            Invariant.Assert(prefetchLength - lineLength == lastRunLength);
            return lscpLineLength - lastSpanLength;
        }


        public override void Draw(
            DrawingContext drawingContext,
            Point origin,
            InvertAxes inversion
        )
        {
            ArgumentNullException.ThrowIfNull(drawingContext);

            if ((_statusFlags & StatusFlags.IsDisposed) != 0)
                throw new ObjectDisposedException(SR.TextLineHasBeenDisposed);

            var antiInversion = TextFormatterImp.CreateAntiInversionTransform(
                inversion,
                _metrics._formatter.IdealToReal(ParagraphWidth, PixelsPerDip),
                _metrics._formatter.IdealToReal(_metrics._height, PixelsPerDip)
            );

            if (antiInversion == null)
            {
                DrawTextLine(drawingContext, origin, null);
            }
            else
            {
                // Apply anti-inversion transform to correct the visual
                drawingContext.PushTransform(antiInversion);
                try
                {
                    DrawTextLine(drawingContext, origin, antiInversion);
                }
                finally
                {
                    drawingContext.Pop();
                }
            }
        }

        private void DrawTextLine(
            DrawingContext drawingContext,
            Point origin,
            MatrixTransform antiInversion
        )
        {
            var boundingBox = Rect.Empty;

            if (_ploline != IntPtr.Zero)
            {
                TextFormatterContext context;
                var lserr = LsErr.None;
                LSRECT rect = new(0, 0, _metrics._textWidthAtTrailing, _metrics._height);

                // DrawingState needs to be properly disposed after performing actual drawing operations.
                using (DrawingState drawingState = new(drawingContext, origin, antiInversion, this))
                {
                    context = _metrics._formatter.AcquireContext(
                        drawingState,
                        _ploc
                    );

                    // set the collector and send the line to LS to draw

                    context.EmptyBoundingBox();

                    // LS line reference origin
                    LSPOINT lsRefOrigin = new(0, _metrics._baselineOffset);

                    lserr = UnsafeNativeMethods.LoDisplayLine(
                        _ploline,
                        ref lsRefOrigin,
                        1, // 0 - opaque, 1 - transparent
                        ref rect
                    );
                }

                boundingBox = context.BoundingBox;

                // get the exception in context before it is released
                var callbackException = context.CallbackException;

                context.Release();

                if (lserr != LsErr.None)
                {
                    if (callbackException != null)
                        // rethrow exception thrown in callbacks
                        throw callbackException;

                    // throw with LS error codes
                    TextFormatterContext.ThrowExceptionFromLsError(SR.Format(SR.CreateLineFailure, lserr), lserr);
                }

                // keep context alive at least til here
                GC.KeepAlive(context);
            }

            if (_collapsingSymbol != null)
            {
                // draw collapsing symbol if any
                Point vectorToOrigin = new();
                if (antiInversion != null)
                {
                    vectorToOrigin = origin;
                    origin.X = origin.Y = 0;
                }

                boundingBox.Union(DrawCollapsingSymbol(drawingContext, origin, vectorToOrigin));
            }

            BuildOverhang(origin, boundingBox);
            _statusFlags |= StatusFlags.BoundingBoxComputed;
        }


        private Rect DrawCollapsingSymbol(
            DrawingContext drawingContext,
            Point lineOrigin,
            Point vectorToLineOrigin
        )
        {
            var symbolIdealWidth = TextFormatterImp.RealToIdeal(_collapsingSymbol.Width);

            var symbolOrigin = LSRun.UVToXY(
                lineOrigin,
                vectorToLineOrigin,
                LSLineUToParagraphU(_metrics._textStart + _metrics._textWidthAtTrailing - symbolIdealWidth),
                _metrics._baselineOffset,
                this
            );

            return _collapsingSymbol.Draw(drawingContext, symbolOrigin);
        }


        private void CheckBoundingBox()
        {
            if ((_statusFlags & StatusFlags.BoundingBoxComputed) == 0) DrawTextLine(null, new Point(0, 0), null);
            Debug.Assert((_statusFlags & StatusFlags.BoundingBoxComputed) != 0);
        }


        public override TextLine Collapse(
            params TextCollapsingProperties[] collapsingPropertiesList
        )
        {
            if ((_statusFlags & StatusFlags.IsDisposed) != 0)
                throw new ObjectDisposedException(SR.TextLineHasBeenDisposed);

            if (!HasOverflowed
                && (_statusFlags & StatusFlags.KeepState) == 0)
                // Attempt to collapse a non-overflowed line results in the original line returned
                return this;

            if (collapsingPropertiesList == null || collapsingPropertiesList.Length == 0)
                throw new ArgumentNullException(nameof(collapsingPropertiesList));

            var collapsingProp = collapsingPropertiesList[0];
            var constraintWidth = collapsingProp.Width;

            if (TextFormatterImp.CompareReal(constraintWidth, Width, PixelsPerDip, _textFormattingMode) > 0)
                // constraining width is greater than original line width, no collapsing neeeded.
                return this;

            FormattedTextSymbols symbol = null;

            if (collapsingProp.Symbol != null)
            {
                // create formatted collapsing symbol
                symbol = new FormattedTextSymbols(
                    _metrics._formatter.GlyphingCache,
                    collapsingProp.Symbol,
                    RightToLeft,
                    TextFormatterImp.ToIdeal,
                    (float)PixelsPerDip,
                    _textFormattingMode,
                    false
                );
                constraintWidth -= symbol.Width;
            }

            Debug.Assert(FullTextState != null);

            FullTextLine line = new(_textFormattingMode, IsJustified, PixelsPerDip);

            // collapsing preserves original line metrics
            Debug.Assert(_metrics._height > 0);
            line._metrics._formatter = _metrics._formatter;
            line._metrics._height = _metrics._height;
            line._metrics._baselineOffset = _metrics._baselineOffset;

            if (constraintWidth > 0)
            {
                // format main text line with constraint width

                var finiteFormatWidth = FullTextState.TextStore.Settings.GetFiniteFormatWidth(
                    TextFormatterImp.RealToIdeal(constraintWidth)
                );

                var forceWrap = FullTextState.ForceWrap;
                FullTextState.ForceWrap = true;

                if ((_statusFlags & StatusFlags.KeepState) != 0)
                    // inherit this flag so the collapsed line retains full text state too.
                    line._statusFlags |= StatusFlags.KeepState;

                line.FormatLine(
                    FullTextState,
                    CpFirst,
                    0, // no line length limit
                    finiteFormatWidth,
                    finiteFormatWidth,
                    ParagraphWidth, // collapsed line is still bound to the original paragraph width
                    collapsingProp.Style == TextCollapsingStyle.TrailingCharacter
                        ? LineFlags.BreakAlways
                        : LineFlags.None,
                    symbol
                );

                FullTextState.ForceWrap = forceWrap;

                line._metrics._cchDepend = 0; // no dependency
            }
            else if (symbol != null)
            {
                line.AppendCollapsingSymbol(symbol);
            }

            if (line._metrics._cchLength < Length)
            {
                line._collapsedRange = new TextCollapsedRange(
                    CpFirst + line._metrics._cchLength,
                    Length - line._metrics._cchLength,
                    Width - line.Width
                );

                // collapsed line has the original length
                line._metrics._cchLength = Length;
            }

            // mark the indication flags signify collapsing
            line._statusFlags |= StatusFlags.HasCollapsed;
            line._statusFlags &= ~StatusFlags.HasOverflowed;

            return line;
        }


        public override IList<TextCollapsedRange> GetTextCollapsedRanges()
        {
            if ((_statusFlags & StatusFlags.IsDisposed) != 0)
                throw new ObjectDisposedException(SR.TextLineHasBeenDisposed);

            if (_collapsedRange == null)
                return null;

            Debug.Assert(HasCollapsed);
            return new[] { _collapsedRange };
        }


        public override CharacterHit GetCharacterHitFromDistance(
            double distance
        )
        {
            if ((_statusFlags & StatusFlags.IsDisposed) != 0)
                throw new ObjectDisposedException(SR.TextLineHasBeenDisposed);

            return CharacterHitFromDistance(ParagraphUToLSLineU(TextFormatterImp.RealToIdeal(distance)));
        }


        private CharacterHit CharacterHitFromDistance(int hitTestDistance)
        {
            // assuming the first cp of the line
            CharacterHit characterHit = new(CpFirst, 0);

            if (_ploline == IntPtr.Zero)
                // Returning the first cp for the empty line
                return characterHit;

            if (HasCollapsed
                && _collapsedRange != null
                && _collapsingSymbol != null
               )
            {
                var lineEndDistance = _metrics._textStart + _metrics._textWidthAtTrailing;
                var rangeWidth = TextFormatterImp.RealToIdeal(_collapsingSymbol.Width);

                if (hitTestDistance >= lineEndDistance - rangeWidth)
                {
                    if (lineEndDistance - hitTestDistance < rangeWidth / 2)
                        // The hit-test distance is within the trailing edge of the collapsed range,
                        // return the character hit at the beginning of the range.
                        return new CharacterHit(_collapsedRange.TextSourceCharacterIndex, _collapsedRange.Length);

                    // The hit-test distance is within the leading edge of the collapsed range,
                    // return the character hit at the beginning of the range.
                    return new CharacterHit(_collapsedRange.TextSourceCharacterIndex, 0);
                }
            }

            var sublineInfo = new LsQSubInfo[_depthQueryMax];

            QueryLinePointPcp(
                new Point(hitTestDistance, 0),
                sublineInfo,
                out var actualSublineCount,
                out var lsTextCell
            );

            if (actualSublineCount > 0 && lsTextCell.dupCell > 0)
            {
                // the last subline contains the run that owns the querying lscp
                var lsrun = GetRun((Plsrun)sublineInfo[actualSublineCount - 1].plsrun);

                // Assuming caret stops at every codepoint.
                //
                // LsTextCell.lscpEndCell is the index to the last lscp still in the cell.
                // The number of LSCP within the text cell is equal to the number of CP.
                var caretStopCount = lsTextCell.lscpEndCell + 1 - lsTextCell.lscpStartCell;

                var codepointsToNextCaretStop = lsrun.IsHitTestable ? 1 : lsrun.Length;

                if (lsrun.IsHitTestable
                    && (lsrun.HasExtendedCharacter
                        || lsrun.NeedsCaretInfo)
                   )
                {
                    // A hit-testable run with caret stops at every cluster boundaries,
                    // e.g. run with combining mark, with extended characters or complex scripts such as Thai
                    codepointsToNextCaretStop = caretStopCount;
                    caretStopCount = 1;
                }

                // All the UV coordinate in subline are in main direction. If the last subline where
                // we hittest runs in the opposite direction, the logical advance from text cell start cp
                // will be negative value.
                var direction = sublineInfo[actualSublineCount - 1].lstflowSubLine == sublineInfo[0].lstflowSubLine
                    ? 1
                    : -1;
                hitTestDistance = (hitTestDistance - lsTextCell.pointUvStartCell.x) * direction;

                Invariant.Assert(caretStopCount > 0);
                var wholeAdvance = lsTextCell.dupCell / caretStopCount;
                var remainingAdvance = lsTextCell.dupCell % caretStopCount;

                for (var i = 0; i < caretStopCount; i++)
                {
                    var caretAdvance = wholeAdvance;
                    if (remainingAdvance > 0)
                    {
                        caretAdvance++;
                        remainingAdvance--;
                    }

                    if (hitTestDistance <= caretAdvance)
                    {
                        if (hitTestDistance > caretAdvance / 2)
                            // hittest at the trailing edge of the current caret stop
                            return new CharacterHit(GetExternalCp(lsTextCell.lscpStartCell) + i,
                                codepointsToNextCaretStop);

                        // hittest at the leading edge of the current caret stop
                        return new CharacterHit(GetExternalCp(lsTextCell.lscpStartCell) + i, 0);
                    }

                    hitTestDistance -= caretAdvance;
                }

                // hittest beyond the last caret stop, return the trailing edge of the last caret stop
                return new CharacterHit(GetExternalCp(lsTextCell.lscpStartCell) + caretStopCount - 1,
                    codepointsToNextCaretStop);
            }

            return characterHit;
        }


        public override double GetDistanceFromCharacterHit(
            CharacterHit characterHit
        )
        {
            if ((_statusFlags & StatusFlags.IsDisposed) != 0)
                throw new ObjectDisposedException(SR.TextLineHasBeenDisposed);

            TextFormatterImp.VerifyCaretCharacterHit(characterHit, CpFirst, _metrics._cchLength);

            return _metrics._formatter.IdealToReal(LSLineUToParagraphU(DistanceFromCharacterHit(characterHit)),
                PixelsPerDip);
        }


        private int DistanceFromCharacterHit(CharacterHit characterHit)
        {
            var hitTestDistance = 0;

            if (_ploline == IntPtr.Zero)
                // Returning start of the line for empty line
                return hitTestDistance;

            if (characterHit.FirstCharacterIndex >= CpFirst + _metrics._cchLength)
                // Returning line width for character hit beyond the last caret stop
                return _metrics._textStart + _metrics._textWidthAtTrailing;

            if (HasCollapsed
                && _collapsedRange != null
                && characterHit.FirstCharacterIndex >= _collapsedRange.TextSourceCharacterIndex
               )
            {
                // The current character hit is beyond the beginning of the collapsed range
                var lineEndDistance = _metrics._textStart + _metrics._textWidthAtTrailing;

                if (characterHit.FirstCharacterIndex >=
                    _collapsedRange.TextSourceCharacterIndex + _collapsedRange.Length
                    || characterHit.TrailingLength != 0
                    || _collapsingSymbol == null
                   )
                    // The current character hit either hits outside,
                    // or it's at the trailing edge of the collapsed range
                    return lineEndDistance;

                return lineEndDistance - TextFormatterImp.RealToIdeal(_collapsingSymbol.Width);
            }

            var sublineInfo = new LsQSubInfo[_depthQueryMax];

            var lscpCurrent = GetInternalCp(characterHit.FirstCharacterIndex);

            QueryLineCpPpoint(
                lscpCurrent,
                sublineInfo,
                out var actualSublineCount,
                out var lsTextCell
            );

            if (actualSublineCount > 0)
                return lsTextCell.pointUvStartCell.x + GetDistanceInsideTextCell(
                    lscpCurrent,
                    characterHit.TrailingLength != 0,
                    sublineInfo,
                    actualSublineCount,
                    ref lsTextCell
                );

            return hitTestDistance;
        }


        private int GetDistanceInsideTextCell(
            int lscpCurrent,
            bool isTrailing,
            LsQSubInfo[] sublineInfo,
            int actualSublineCount,
            ref LsTextCell lsTextCell
        )
        {
            var distanceInCell = 0;

            // All the UV coordinate in subline are in main direction. If the last subline where
            // we hittest runs in the opposite direction, the logical advance from text cell start cp
            // will be negative value.
            var direction = sublineInfo[actualSublineCount - 1].lstflowSubLine == sublineInfo[0].lstflowSubLine
                ? 1
                : -1;

            // LsTextCell.lscpEndCell is the index to the last lscp still in the cell.
            // The number of LSCP within the text cell is equal to the number of CP.
            //
            // Assuming caret stops at every codepoint in the run.
            var caretStopCount = lsTextCell.lscpEndCell + 1 - lsTextCell.lscpStartCell;
            var codepointsFromStartCell = lscpCurrent - lsTextCell.lscpStartCell;

            // the last subline contains the run that owns the querying lscp
            var lsrun = GetRun((Plsrun)sublineInfo[actualSublineCount - 1].plsrun);

            if (lsrun.IsHitTestable
                && (lsrun.HasExtendedCharacter
                    || lsrun.NeedsCaretInfo)
               )
                // A hit-testable run with caret stops at every cluster boundaries,
                // e.g. run with combining mark, with extended characters or complex scripts such as Thai
                caretStopCount = 1;

            Invariant.Assert(caretStopCount > 0);
            var wholeAdvance = lsTextCell.dupCell / caretStopCount;
            var remainingAdvance = lsTextCell.dupCell % caretStopCount;

            for (var i = 1; i <= caretStopCount; i++)
            {
                var caretAdvance = wholeAdvance;
                if (remainingAdvance > 0)
                {
                    caretAdvance++;
                    remainingAdvance--;
                }

                if (codepointsFromStartCell < i)
                {
                    if (isTrailing)
                        // hit-test at the trailing edge of the current caret stop, include the current caret advance
                        return (distanceInCell + caretAdvance) * direction;

                    // hit-test at the leading edge of the current caret stop, return the accumulated distance
                    return distanceInCell * direction;
                }

                distanceInCell += caretAdvance;
            }

            // hit-test beyond the last caret stop, return the total accumated distance up to the trailing edge of the last caret stop.
            return distanceInCell * direction;
        }


        public override CharacterHit GetNextCaretCharacterHit(
            CharacterHit characterHit
        )
        {
            if ((_statusFlags & StatusFlags.IsDisposed) != 0)
                throw new ObjectDisposedException(SR.TextLineHasBeenDisposed);

            TextFormatterImp.VerifyCaretCharacterHit(characterHit, CpFirst, _metrics._cchLength);

            if (_ploline == IntPtr.Zero) return characterHit;


            var found = GetNextOrPreviousCaretStop(
                characterHit.FirstCharacterIndex,
                CaretDirection.Forward,
                out var caretStopIndex,
                out var offsetToNextCaretStopIndex
            );

            if (!found)
                // The current index is beyond the last caret stop.
                return characterHit;

            if (caretStopIndex <= characterHit.FirstCharacterIndex && characterHit.TrailingLength != 0)
            {
                // We treat trailing length of the current character hit as a flag on the way in.
                // A non-zero value indicates that it is on the trailing edge of the current
                // caret stop. At this point, the current caret stop fully encloses the input index,
                // and the input is at the trailing edge. In this case, we move it to the trailing
                // edge of the next caret stop.
                found = GetNextOrPreviousCaretStop(
                    caretStopIndex + offsetToNextCaretStopIndex,
                    CaretDirection.Forward,
                    out caretStopIndex,
                    out offsetToNextCaretStopIndex
                );

                if (!found)
                    // This current index is beyond the last caret stop
                    return characterHit;

                return new CharacterHit(caretStopIndex, offsetToNextCaretStopIndex);
            }

            // If the current character hit is at the leading edge,
            // move it to trailing edge of the current caret stop.
            return new CharacterHit(caretStopIndex, offsetToNextCaretStopIndex);
        }


        public override CharacterHit GetPreviousCaretCharacterHit(
            CharacterHit characterHit
        )
        {
            return GetPreviousCaretCharacterHitByBehavior(characterHit, CaretDirection.Backward);
        }


        public override CharacterHit GetBackspaceCaretCharacterHit(
            CharacterHit characterHit
        )
        {
            return GetPreviousCaretCharacterHitByBehavior(characterHit, CaretDirection.Backspace);
        }


        private CharacterHit GetPreviousCaretCharacterHitByBehavior(
            CharacterHit characterHit,
            CaretDirection direction
        )
        {
            Debug.Assert(direction is CaretDirection.Backward or CaretDirection.Backspace);

            if ((_statusFlags & StatusFlags.IsDisposed) != 0)
                throw new ObjectDisposedException(SR.TextLineHasBeenDisposed);

            TextFormatterImp.VerifyCaretCharacterHit(characterHit, CpFirst, _metrics._cchLength);

            if (_ploline == IntPtr.Zero) return characterHit;

            if (characterHit.FirstCharacterIndex == CpFirst
                && characterHit.TrailingLength == 0)
                // We are already at the beginning of the line
                return characterHit;


            var found = GetNextOrPreviousCaretStop(
                characterHit.FirstCharacterIndex,
                direction,
                out var caretStopIndex,
                out var offsetToNextCaretStopIndex
            );

            if (!found)
                // The current index is before the 1st caret stop.
                return characterHit;

            if (offsetToNextCaretStopIndex != 0
                && characterHit.TrailingLength == 0
                && caretStopIndex != CpFirst
                && caretStopIndex >= characterHit.FirstCharacterIndex
               )
            {
                // If the current character hit is at the leading edge and it is not at the first caret stop,
                // move it to leading edge of the previous caret stop. At this point, the current character stop
                // fully encloses the input index and the input is at the leading edge.
                found = GetNextOrPreviousCaretStop(
                    caretStopIndex - 1, // position at the character immediately preceding the current caret stop
                    direction,
                    out caretStopIndex,
                    out offsetToNextCaretStopIndex
                );

                if (!found)
                    // The current index is before the 1st caret stop.
                    return characterHit;
            }

            // The current chracter hit is either beyond the last caret stop,
            // or it's at the trailing edge of the current caret stop,
            // or the current index is at the leading edge of the first caret stop.
            //
            // In such cases, move to the leading edge of the closest caret stop.
            return new CharacterHit(caretStopIndex, 0);
        }


        private bool GetNextOrPreviousCaretStop(
            int currentIndex,
            CaretDirection direction,
            out int caretStopIndex,
            out int offsetToNextCaretStopIndex
        )
        {
            caretStopIndex = currentIndex;
            offsetToNextCaretStopIndex = 0;

            if (HasCollapsed
                && _collapsedRange != null
                && currentIndex >= _collapsedRange.TextSourceCharacterIndex
               )
            {
                // current index is within collapsed range,
                caretStopIndex = _collapsedRange.TextSourceCharacterIndex;

                if (currentIndex < _collapsedRange.TextSourceCharacterIndex + _collapsedRange.Length)
                    offsetToNextCaretStopIndex = _collapsedRange.Length;

                return true;
            }

            var sublineInfo = new LsQSubInfo[_depthQueryMax];
            LsTextCell lsTextCell = new();

            var lscpVisisble = GetInternalCp(currentIndex);
            var found = FindNextOrPreviousVisibleCp(lscpVisisble, direction, out lscpVisisble);

            if (!found) return false; // there is no caret stop anymore in the given direction.


            QueryLineCpPpoint(
                lscpVisisble,
                sublineInfo,
                out var actualSublineCount,
                out lsTextCell
            );

            // Locate the current caret stop
            caretStopIndex = GetExternalCp(lsTextCell.lscpStartCell);

            if (actualSublineCount > 0
                && lscpVisisble >= lsTextCell.lscpStartCell
                && lscpVisisble <= lsTextCell.lscpEndCell
               )
            {
                // the last subline contains the run that owns the querying lscp
                var lsrun = GetRun((Plsrun)sublineInfo[actualSublineCount - 1].plsrun);

                if (lsrun.IsHitTestable)
                {
                    if (lsrun.HasExtendedCharacter
                        || (direction != CaretDirection.Backspace && lsrun.NeedsCaretInfo)
                       )
                    {
                        // LsTextCell.lscpEndCell is the index to the last lscp still in the cell.
                        // The number of LSCP within the text cell is equal to the number of CP.
                        offsetToNextCaretStopIndex = lsTextCell.lscpEndCell + 1 - lsTextCell.lscpStartCell;
                    }
                    else
                    {
                        // caret stops before every codepoint
                        caretStopIndex = GetExternalCp(lscpVisisble);
                        offsetToNextCaretStopIndex = 1;
                    }
                }
                else
                {
                    // run is not hit-testable, caret navigation is not allowed in the run,
                    // the next caret stop is therefore either at the end of the run or the end of the line whichever reached first.
                    offsetToNextCaretStopIndex = Math.Min(Length,
                        lsrun.Length - caretStopIndex + lsrun.OffsetToFirstCp + CpFirst);
                }
            }

            return true;
        }

        private bool FindNextOrPreviousVisibleCp(
            int lscp,
            CaretDirection direction,
            out int lscpVisisble
        )
        {
            lscpVisisble = lscp;

            SpanRider plsrunSpanRider = new(_plsrunVector);

            if (direction == CaretDirection.Forward)
            {
                while (lscpVisisble < _metrics._lscpLim)
                {
                    plsrunSpanRider.At(lscpVisisble - CpFirst);
                    var run = GetRun((Plsrun)plsrunSpanRider.CurrentElement);

                    // When scanning forward, only trailine edges of visiable content are navigable.
                    if (run.IsVisible) return true;

                    lscpVisisble += plsrunSpanRider.Length; // move to start of next span
                }
            }
            else
            {
                Debug.Assert(direction is CaretDirection.Backward or CaretDirection.Backspace);

                // lscpCurrent can be right after the end of the line, we snap it back to be at the end of the line.
                lscpVisisble = Math.Min(lscpVisisble, _metrics._lscpLim - 1);
                while (lscpVisisble >= CpFirst)
                {
                    plsrunSpanRider.At(lscpVisisble - CpFirst);
                    var run = GetRun((Plsrun)plsrunSpanRider.CurrentElement);

                    // When scanning backward, visiable content has caret stop at its leading edge.
                    if (run.IsVisible) return true;

                    // When scanning backward, the newline sequence has caret stop at its leading edge.
                    if (run.IsNewline)
                    {
                        // set navigable cp at the start of newline sequence.
                        lscpVisisble = CpFirst + plsrunSpanRider.CurrentSpanStart;
                        return true;
                    }

                    lscpVisisble = CpFirst + plsrunSpanRider.CurrentSpanStart - 1; // move to the end of previous span
                }
            }

            lscpVisisble = lscp;
            return false;
        }

        private TextBounds[] CreateDegenerateBounds()
        {
            return
            [
                new TextBounds(
                    new Rect(0, 0, 0, Height),
                    RightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight,
                    null // runBounds
                )
            ];
        }


        private TextBounds CreateCollapsingSymbolBounds()
        {
            Debug.Assert(_collapsingSymbol != null);

            return new TextBounds(
                new Rect(Start + Width - _collapsingSymbol.Width, 0, _collapsingSymbol.Width, Height),
                RightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight,
                null
            );
        }


        public override IList<TextBounds> GetTextBounds(
            int firstTextSourceCharacterIndex,
            int textLength
        )
        {
            if ((_statusFlags & StatusFlags.IsDisposed) != 0)
                throw new ObjectDisposedException(SR.TextLineHasBeenDisposed);

            ArgumentOutOfRangeException.ThrowIfZero(textLength);

            if (textLength < 0)
            {
                firstTextSourceCharacterIndex += textLength;
                textLength = -textLength;
            }

            if (firstTextSourceCharacterIndex < CpFirst)
            {
                textLength += firstTextSourceCharacterIndex - CpFirst;
                firstTextSourceCharacterIndex = CpFirst;
            }

            if (firstTextSourceCharacterIndex > CpFirst + _metrics._cchLength - textLength)
                textLength = CpFirst + _metrics._cchLength - firstTextSourceCharacterIndex;

            if (_ploline == IntPtr.Zero) return CreateDegenerateBounds();

            Point position = new(0, 0);


            // get first cp sublines & text cell

            var firstSublines = new LsQSubInfo[_depthQueryMax];

            var lscpFirst = GetInternalCp(firstTextSourceCharacterIndex);

            QueryLineCpPpoint(
                lscpFirst,
                firstSublines,
                out var firstDepth,
                out var firstTextCell
            );

            if (firstDepth <= 0)
                // this happens for empty line (line containing only EOP)
                return CreateDegenerateBounds();


            // get last cp sublines & text cell

            var lastSublines = new LsQSubInfo[_depthQueryMax];

            var lscpEnd = GetInternalCp(firstTextSourceCharacterIndex + textLength - 1);

            QueryLineCpPpoint(
                lscpEnd,
                lastSublines,
                out var lastDepth,
                out var lastTextCell
            );

            if (lastDepth <= 0)
            {
                // This should never happen but if it does, we still cant throw here.
                // We must return something even though it's a degenerate bounds or
                // client hittesting code will just crash.
                Debug.Assert(false);
                return CreateDegenerateBounds();
            }

            // check if collapsing symbol is wholely selected
            var collapsingSymbolSelected =
                _collapsingSymbol != null
                && _collapsedRange != null
                && firstTextSourceCharacterIndex < _collapsedRange.TextSourceCharacterIndex
                && firstTextSourceCharacterIndex + textLength - _collapsedRange.TextSourceCharacterIndex >
                _collapsedRange.Length / 2;

            TextBounds[] bounds = null;
            ArrayList boundsList = null;

            // By default, if the hittested CP is visible, then we want cpFirst to hit
            // on the leading edge of the first visible cp, and cpEnd to hit on the trailing edge of the
            // last visible cp.
            var isCpFirstTrailing = false;
            var isCpEndTrailing = true;

            if (lscpFirst > firstTextCell.lscpEndCell)
                // when cpFirst is after the last visible cp, then it hits the trailing edge of that cp
                isCpFirstTrailing = true;

            if (lscpEnd < lastTextCell.lscpStartCell)
                // when cpEnd is before the first visible cp, then it hits the leading edge of that cp
                isCpEndTrailing = false;

            if (firstDepth == lastDepth && firstSublines[firstDepth - 1].lscpFirstSubLine ==
                lastSublines[lastDepth - 1].lscpFirstSubLine)
            {
                // first and last cp are within the same subline

                var count = collapsingSymbolSelected ? 2 : 1;

                bounds = new TextBounds[count];
                bounds[0] =
                    new TextBounds(
                        LSRun.RectUV(
                            position,
                            new LSPOINT(
                                LSLineUToParagraphU(
                                    GetDistanceInsideTextCell(
                                        lscpFirst,
                                        isCpFirstTrailing,
                                        firstSublines,
                                        firstDepth,
                                        ref firstTextCell
                                    ) + firstTextCell.pointUvStartCell.x
                                ),
                                0
                            ),
                            new LSPOINT(
                                LSLineUToParagraphU(
                                    GetDistanceInsideTextCell(
                                        lscpEnd,
                                        isCpEndTrailing,
                                        lastSublines,
                                        lastDepth,
                                        ref lastTextCell
                                    ) + lastTextCell.pointUvStartCell.x
                                ),
                                _metrics._height
                            ),
                            this
                        ),
                        Convert.LsTFlowToFlowDirection(firstSublines[firstDepth - 1].lstflowSubLine),
                        CalculateTextRunBounds(lscpFirst, lscpEnd + 1)
                    );

                if (count > 1) bounds[1] = CreateCollapsingSymbolBounds();
            }
            else
            {
                // first and last cp are not in the same subline.
                boundsList = new ArrayList(2);

                var lscpCurrent = lscpFirst;

                // The hittested cp can be outside of the returned sublines when it is a hidden cp.
                // We should not pass beyond the end of the returned sublines.
                var lscpEndInSubline = Math.Min(
                    lscpEnd,
                    lastSublines[lastDepth - 1].lscpFirstSubLine + lastSublines[lastDepth - 1].lsdcpSubLine - 1
                );

                var currentDistance = GetDistanceInsideTextCell(
                    lscpFirst,
                    isCpFirstTrailing,
                    firstSublines,
                    firstDepth,
                    ref firstTextCell
                ) + firstTextCell.pointUvStartCell.x;


                CollectTextBoundsToBaseLevel(
                    boundsList,
                    ref lscpCurrent,
                    ref currentDistance,
                    firstSublines,
                    firstDepth,
                    lscpEndInSubline,
                    out var baseLevelDepth
                );

                if (baseLevelDepth < lastDepth)
                    CollectTextBoundsFromBaseLevel(
                        boundsList,
                        ref lscpCurrent,
                        ref currentDistance,
                        lastSublines,
                        lastDepth,
                        baseLevelDepth
                    );

                // Collect the bounds from the start of the immediate enclosing subline of the last LSCP
                // to the hittested text cell.
                AddValidTextBounds(
                    boundsList,
                    new TextBounds(
                        LSRun.RectUV(
                            position,
                            new LSPOINT(
                                LSLineUToParagraphU(currentDistance),
                                0
                            ),
                            new LSPOINT(
                                LSLineUToParagraphU(
                                    GetDistanceInsideTextCell(
                                        lscpEnd,
                                        isCpEndTrailing,
                                        lastSublines,
                                        lastDepth,
                                        ref lastTextCell
                                    ) + lastTextCell.pointUvStartCell.x
                                ),
                                _metrics._height
                            ),
                            this
                        ),
                        Convert.LsTFlowToFlowDirection(lastSublines[lastDepth - 1].lstflowSubLine),
                        CalculateTextRunBounds(lscpCurrent, lscpEnd + 1)
                    )
                );
            }

            if (bounds == null)
            {
                Debug.Assert(boundsList != null);
                if (boundsList.Count > 0)
                {
                    if (collapsingSymbolSelected)
                        // add one more for collapsed symbol
                        AddValidTextBounds(boundsList, CreateCollapsingSymbolBounds());

                    bounds = new TextBounds[boundsList.Count];
                    for (var i = 0; i < boundsList.Count; i++) bounds[i] = (TextBounds)boundsList[i];
                }
                else
                {
                    // No non-zerowidth bounds detected, fallback to the position of first cp
                    // This can happen if hidden run is hittest'd.

                    var u = LSLineUToParagraphU(
                        GetDistanceInsideTextCell(
                            lscpFirst,
                            isCpFirstTrailing,
                            firstSublines,
                            firstDepth,
                            ref firstTextCell
                        ) + firstTextCell.pointUvStartCell.x
                    );

                    bounds =
                    [
                        new TextBounds(
                            LSRun.RectUV(
                                position,
                                new LSPOINT(u, 0),
                                new LSPOINT(u, _metrics._height),
                                this
                            ),
                            Convert.LsTFlowToFlowDirection(firstSublines[firstDepth - 1].lstflowSubLine),
                            null
                        )
                    ];
                }
            }

            return bounds;
        }

        private void CollectTextBoundsToBaseLevel(
            ArrayList boundsList,
            ref int lscpCurrent,
            ref int currentDistance,
            LsQSubInfo[] sublines,
            int sublineDepth,
            int lscpEnd,
            out int baseLevelDepth
        )
        {
            baseLevelDepth = sublineDepth;

            if (lscpEnd < sublines[sublineDepth - 1].lscpFirstSubLine + sublines[sublineDepth - 1].lsdcpSubLine)
                // The immedidate enclosing subline already contains the lscp end. It means we are already
                // at base level.
                return;

            // Collect text bounds from the current lscp to the end of the immediate enclosing subline.
            AddValidTextBounds(
                boundsList,
                new TextBounds(
                    LSRun.RectUV(
                        new Point(0, 0),
                        new LSPOINT(LSLineUToParagraphU(currentDistance), 0),
                        new LSPOINT(
                            LSLineUToParagraphU(GetEndOfSublineDistance(sublines, sublineDepth - 1)),
                            _metrics._height
                        ),
                        this
                    ),
                    Convert.LsTFlowToFlowDirection(sublines[sublineDepth - 1].lstflowSubLine),
                    CalculateTextRunBounds(lscpCurrent,
                        sublines[sublineDepth - 1].lscpFirstSubLine + sublines[sublineDepth - 1].lsdcpSubLine)
                )
            );

            // Collect text bounds from end of run to the end of subline at lower levels until we reach the
            // common level. We reach common level when the subline at that level contains the lscpEnd.
            for (baseLevelDepth = sublineDepth - 1;
                 baseLevelDepth > 0 && lscpEnd >= sublines[baseLevelDepth - 1].lscpFirstSubLine +
                 sublines[baseLevelDepth - 1].lsdcpSubLine;
                 baseLevelDepth--
                )
            {
                var sublineIndex = baseLevelDepth - 1;
                AddValidTextBounds(
                    boundsList,
                    new TextBounds(
                        LSRun.RectUV(
                            new Point(0, 0),
                            new LSPOINT(
                                LSLineUToParagraphU(GetEndOfRunDistance(sublines, sublineIndex)),
                                0
                            ),
                            new LSPOINT(
                                LSLineUToParagraphU(GetEndOfSublineDistance(sublines, sublineIndex)),
                                _metrics._height
                            ),
                            this
                        ),
                        Convert.LsTFlowToFlowDirection(sublines[sublineIndex].lstflowSubLine),
                        CalculateTextRunBounds(
                            sublines[sublineIndex].lscpFirstRun + sublines[sublineIndex].lsdcpRun,
                            sublines[sublineIndex].lscpFirstSubLine + sublines[sublineIndex].lsdcpSubLine
                        )
                    )
                );
            }

            // base level depth must be at least 1 because both cp at least share the main line.
            Invariant.Assert(baseLevelDepth >= 1);

            // Move the current LSCP and distance to the end of run on the base level subline.
            lscpCurrent = sublines[baseLevelDepth - 1].lscpFirstRun + sublines[baseLevelDepth - 1].lsdcpRun;
            currentDistance = GetEndOfRunDistance(sublines, baseLevelDepth - 1);
        }

        private void CollectTextBoundsFromBaseLevel(
            ArrayList boundsList,
            ref int lscpCurrent,
            ref int currentDistance,
            LsQSubInfo[] sublines,
            int sublineDepth,
            int baseLevelDepth
        )
        {
            // lscpCurrent is after the run end of the 1st cp. It must not be in the run of the last cp
            // because the two runs don't overlap at above base level.
            Invariant.Assert(lscpCurrent <= sublines[baseLevelDepth - 1].lscpFirstRun);

            // Collect the text bounds from the LSCP to the start of run at the base level subline.
            AddValidTextBounds(
                boundsList,
                new TextBounds(
                    LSRun.RectUV(
                        new Point(0, 0),
                        new LSPOINT(LSLineUToParagraphU(currentDistance), 0),
                        new LSPOINT(
                            LSLineUToParagraphU(sublines[baseLevelDepth - 1].pointUvStartRun.x),
                            _metrics._height
                        ),
                        this
                    ),
                    Convert.LsTFlowToFlowDirection(sublines[baseLevelDepth - 1].lstflowSubLine),
                    CalculateTextRunBounds(lscpCurrent, sublines[baseLevelDepth - 1].lscpFirstRun)
                )
            );

            // Collect text bounds from start of subline to start of run at higher level sublines until it
            // reaches the immediate enclosing subline of the last LSCP.
            for (var i = baseLevelDepth; i < sublineDepth - 1; i++)
                AddValidTextBounds(
                    boundsList,
                    new TextBounds(
                        LSRun.RectUV(
                            new Point(0, 0),
                            new LSPOINT(LSLineUToParagraphU(sublines[i].pointUvStartSubLine.x), 0),
                            new LSPOINT(
                                LSLineUToParagraphU(sublines[i].pointUvStartRun.x),
                                _metrics._height
                            ),
                            this
                        ),
                        Convert.LsTFlowToFlowDirection(sublines[i].lstflowSubLine),
                        CalculateTextRunBounds(
                            sublines[i].lscpFirstSubLine,
                            sublines[i].lscpFirstRun
                        )
                    )
                );
            ;

            // Move the current LSCP and distance to the start of the immediate enclosing subline.
            lscpCurrent = sublines[sublineDepth - 1].lscpFirstSubLine;
            currentDistance = sublines[sublineDepth - 1].pointUvStartSubLine.x;
        }

        private int GetEndOfSublineDistance(
            LsQSubInfo[] sublines,
            int index
        )
        {
            return sublines[index].pointUvStartSubLine.x +
                   (sublines[index].lstflowSubLine == sublines[0].lstflowSubLine
                       ? sublines[index].dupSubLine
                       : -sublines[index].dupSubLine
                   );
        }

        private int GetEndOfRunDistance(
            LsQSubInfo[] sublines,
            int index
        )
        {
            return sublines[index].pointUvStartRun.x +
                   (sublines[index].lstflowSubLine == sublines[0].lstflowSubLine
                       ? sublines[index].dupRun
                       : -sublines[index].dupRun
                   );
        }

        private void AddValidTextBounds(
            ArrayList boundsList,
            TextBounds bounds
        )
        {
            if (bounds.Rectangle.Width != 0 && bounds.Rectangle.Height != 0) boundsList.Add(bounds);
        }


        private IList<TextRunBounds> CalculateTextRunBounds(int lscpFirst, int lscpEnd)
        {
            if (lscpEnd <= lscpFirst)
                // It is possible that we'll get a legitimate case when lscpFirst is
                // actually greater. That's what happen when the client hittest a hidden
                // run that follows a reverse block. Since it is a hidden run, LS has
                // to yield the closest non-hidden place which may be the run preceding
                // the hidden text. 
                return null;

            var lscp = lscpFirst;
            var cchLeft = lscpEnd - lscpFirst;
            SpanRider plsrunSpanRider = new(_plsrunVector);

            Point position = new(0, 0);
            IList<TextRunBounds> boundsList = new List<TextRunBounds>(2);

            while (cchLeft > 0)
            {
                plsrunSpanRider.At(lscp - CpFirst);
                var plsrun = (Plsrun)plsrunSpanRider.CurrentElement;
                var cch = Math.Min(plsrunSpanRider.Length, cchLeft);

                if (TextStore.IsContent(plsrun))
                {
                    var lsrun = GetRun(plsrun);

                    if (lsrun.Type is Plsrun.Text
                        or Plsrun.InlineObject)
                    {
                        var cp = GetExternalCp(lscp);
                        var cchBounds = cch;

                        if (HasCollapsed
                            && _collapsedRange != null
                            && cp <= _collapsedRange.TextSourceCharacterIndex
                            && cp + cchBounds >= _collapsedRange.TextSourceCharacterIndex
                            && cp + cchBounds < _collapsedRange.TextSourceCharacterIndex + _collapsedRange.Length)
                            // Limit the run bounds to only non-collapsed text,
                            // we deal with collapsed text separately as it might have different flow direction.
                            cchBounds = _collapsedRange.TextSourceCharacterIndex - cp;

                        if (cchBounds > 0)
                        {
                            TextRunBounds bounds = new(
                                LSRun.RectUV(
                                    position,
                                    new LSPOINT(
                                        LSLineUToParagraphU(
                                            DistanceFromCharacterHit(new CharacterHit(cp, 0))
                                        ),
                                        _metrics._baselineOffset - lsrun.BaselineOffset + lsrun.BaselineMoveOffset
                                    ),
                                    new LSPOINT(
                                        LSLineUToParagraphU(
                                            DistanceFromCharacterHit(new CharacterHit(cp + cchBounds - 1, 1))
                                        ),
                                        _metrics._baselineOffset - lsrun.BaselineOffset + lsrun.BaselineMoveOffset +
                                        lsrun.Height
                                    ),
                                    this
                                ),
                                cp,
                                cp + cchBounds,
                                lsrun.TextRun
                            );
                            boundsList.Add(bounds);
                        }
                    }
                }

                cchLeft -= cch;
                lscp += cch;
            }

            return boundsList.Count > 0 ? boundsList : null;
        }


        public override IList<TextSpan<TextRun>> GetTextRunSpans()
        {
            if ((_statusFlags & StatusFlags.IsDisposed) != 0)
                throw new ObjectDisposedException(SR.TextLineHasBeenDisposed);

            if (_plsrunVector == null)
                // return empty textspan when the line doesn't contain text runs.
                return Array.Empty<TextSpan<TextRun>>();

            List<TextSpan<TextRun>> lsrunList = new(2);

            TextRun lastTextRun = null;
            var cchAcc = 0;
            var cchLeft = _metrics._cchLength;

            for (var i = 0; i < _plsrunVector.Count && cchLeft > 0; i++)
            {
                var plsrunSpan = _plsrunVector[i];

                var cch = CpCount(plsrunSpan);
                cch = Math.Min(cch, cchLeft);

                if (cch > 0)
                {
                    var textRun = GetRun((Plsrun)plsrunSpan.Element).TextRun;
                    Debug.Assert(textRun != null);

                    if (lastTextRun != null && textRun != lastTextRun)
                    {
                        Debug.Assert(cchAcc > 0);
                        lsrunList.Add(new TextSpan<TextRun>(cchAcc, lastTextRun));
                        cchAcc = 0;
                    }

                    lastTextRun = textRun;
                    cchAcc += cch;
                    cchLeft -= cch;
                }
            }

            if (lastTextRun != null)
            {
                Debug.Assert(cchAcc > 0);
                lsrunList.Add(new TextSpan<TextRun>(cchAcc, lastTextRun));
            }

            Debug.Assert(cchLeft == 0);
            return lsrunList;
        }


        public override IEnumerable<IndexedGlyphRun> GetIndexedGlyphRuns()
        {
            if ((_statusFlags & StatusFlags.IsDisposed) != 0)
                throw new ObjectDisposedException(SR.TextLineHasBeenDisposed);

            IEnumerable<IndexedGlyphRun> result = null;

            if (_ploline != IntPtr.Zero)
            {
                var context = _metrics._formatter.AcquireContext(
                    new DrawingState(null, new Point(0, 0), null, this),
                    _ploc
                );

                //
                // Kick off line enumeration
                //
                var lserr = LsErr.None;

                LSPOINT point = new(0, 0);
                lserr = UnsafeNativeMethods.LoEnumLine(
                    _ploline, // line
                    false, // reverse enumeration
                    false, // geometry needed
                    ref point // starting point
                );

                // result
                result = context.IndexedGlyphRuns;

                // get the exception in context before it is released
                var callbackException = context.CallbackException;

                // clear the context
                context.ClearIndexedGlyphRuns();
                context.Release();

                if (lserr != LsErr.None)
                {
                    if (callbackException != null)
                        // rethrow exception thrown in callbacks
                        throw callbackException;

                    // throw with LS error codes
                    TextFormatterContext.ThrowExceptionFromLsError(SR.Format(SR.EnumLineFailure, lserr), lserr);
                }
            }

            return result;
        }


        public override TextLineBreak GetTextLineBreak()
        {
            if ((_statusFlags & StatusFlags.IsDisposed) != 0)
                throw new ObjectDisposedException(SR.TextLineHasBeenDisposed);

            if ((_statusFlags & StatusFlags.HasCollapsed) != 0)
                // collapsed line has no line break state to transfer
                return null;

            return _metrics.GetTextLineBreak(IntPtr.Zero);
        }


        private unsafe void QueryLinePointPcp(
            Point ptQuery,
            LsQSubInfo[] subLineInfo,
            out int actualDepthQuery,
            out LsTextCell lsTextCell
        )
        {
            Debug.Assert(_ploline != IntPtr.Zero);

            var lserr = LsErr.None;
            lsTextCell = new LsTextCell();
            fixed (LsQSubInfo* plsqsubl = subLineInfo)
            {
                LSPOINT pt = new((int)ptQuery.X, (int)ptQuery.Y);
                lserr = UnsafeNativeMethods.LoQueryLinePointPcp(
                    _ploline,
                    ref pt,
                    subLineInfo.Length,
                    (IntPtr)plsqsubl,
                    out actualDepthQuery,
                    out lsTextCell
                );
            }

            if (lserr != LsErr.None)
                TextFormatterContext.ThrowExceptionFromLsError(SR.Format(SR.QueryLineFailure, lserr), lserr);

            if (lsTextCell.lscpEndCell < lsTextCell.lscpStartCell)
                // When hit-testing is done on a generated hyphen of a hyphenated word, LS can only tell
                // the start LSCP and not the end LSCP. Argurably this is LS 
                lsTextCell.lscpEndCell = lsTextCell.lscpStartCell;
        }


        private unsafe void QueryLineCpPpoint(
            int lscpQuery,
            LsQSubInfo[] subLineInfo,
            out int actualDepthQuery,
            out LsTextCell lsTextCell
        )
        {
            Debug.Assert(_ploline != IntPtr.Zero);

            var lserr = LsErr.None;

            lsTextCell = new LsTextCell();

            // Never hit LS with any LSCP beyond its last, the result is unreliable and varies between drops.
            var lscpValidQuery = lscpQuery < _metrics._lscpLim ? lscpQuery : _metrics._lscpLim - 1;

            fixed (LsQSubInfo* plsqsubl = subLineInfo)
            {
                lserr = UnsafeNativeMethods.LoQueryLineCpPpoint(
                    _ploline,
                    lscpValidQuery,
                    subLineInfo.Length,
                    (IntPtr)plsqsubl,
                    out actualDepthQuery,
                    out lsTextCell
                );
            }

            if (lserr != LsErr.None)
                TextFormatterContext.ThrowExceptionFromLsError(SR.Format(SR.QueryLineFailure, lserr), lserr);

            if (lsTextCell.lscpEndCell < lsTextCell.lscpStartCell)
                // When hit-testing is done on a generated hyphen of a hyphenated word, LS can only tell
                // the start LSCP and not the end LSCP. Argurably this is LS bug. In such situation they
                // should assume the end LSCP being the last LSCP of the line.
                //
                // However our code assumes that LS must tell both and the text cell must have size greater
                // than one codepoint. We count on that to reliably advance the caret position.
                //
                // We assume that the next caret stop in this case is always
                // the next codepoint.
                lsTextCell.lscpEndCell = lsTextCell.lscpStartCell;
        }


        internal int LSLineUToParagraphU(int u)
        {
            return u + _metrics._paragraphToText - _metrics._textStart;
        }


        internal int ParagraphUToLSLineU(int u)
        {
            return u - _metrics._paragraphToText + _metrics._textStart;
        }


        private void BuildOverhang(Point origin, Rect boundingBox)
        {
            if (boundingBox.IsEmpty)
            {
                _overhang.Leading = _overhang.Trailing = 0;
                _overhang.Before = 0;
                _overhang.Extent = 0;
            }
            else
            {
                // Move the bounding box to the coordinate relative to the line drawing origin.
                // The following computation of overhang values need to be done independent to
                // drawing origin.
                boundingBox.X -= origin.X;
                boundingBox.Y -= origin.Y;

                if (RightToLeft)
                {
                    var paragraphWidth = _metrics._formatter.IdealToReal(ParagraphWidth, PixelsPerDip);

                    _overhang.Leading = paragraphWidth - Start - boundingBox.Right;
                    _overhang.Trailing = boundingBox.Left - (paragraphWidth - Start - Width);
                }
                else
                {
                    _overhang.Leading = boundingBox.Left - Start;
                    _overhang.Trailing = Start + Width - boundingBox.Right;
                }

                _overhang.Extent = boundingBox.Bottom - boundingBox.Top;
                _overhang.Before = -boundingBox.Top;
            }
        }


        internal int GetInternalCp(int cp)
        {
            var lscp = CpFirst;
            var cpTarget = cp;
            cp = lscp;

            foreach (Span span in _plsrunVector)
            {
                var ccp = CpCount(span);

                if (ccp > 0)
                {
                    if (cp + ccp > cpTarget)
                    {
                        lscp += ccp == span.Length ? cpTarget - cp : 0;
                        break;
                    }

                    cp += ccp;
                }

                lscp += span.Length;
            }

            return lscp;
        }


        internal int GetExternalCp(int lscp)
        {
            if (lscp >= _metrics._lscpLim)
            {
                if (_collapsedRange != null)
                    return _collapsedRange.TextSourceCharacterIndex;

                return CpFirst + _metrics._cchLength;
            }

            int offsetToFirstCp;

            SpanRider plsrunSpanRider = new(_plsrunVector);

            // skip lscp until we find one with valid map
            do
            {
                plsrunSpanRider.At(lscp - CpFirst);
                offsetToFirstCp = GetRun((Plsrun)plsrunSpanRider.CurrentElement).OffsetToFirstCp;
            } while (offsetToFirstCp < 0 && ++lscp < _metrics._lscpLim);

            return offsetToFirstCp + lscp - plsrunSpanRider.CurrentSpanStart;
        }


        internal int CpCount(Span plsrunSpan)
        {
            var plsrun = (Plsrun)plsrunSpan.Element;

            plsrun = TextStore.ToIndex(plsrun);

            // Inline object, text or linebreak yields as many cp as what client specifies.
            // lsrun known only to LS e.g. reverse, yields no actual cp,
            if (plsrun >= Plsrun.FormatAnchor)
            {
                var lsrun = GetRun(plsrun);
                return lsrun.Length;
            }

            return 0;
        }


        internal LSRun GetRun(Plsrun plsrun)
        {
            var lsruns = _lsrunsMainText;

            if (TextStore.IsMarker(plsrun)) lsruns = _lsrunsMarkerText;

            plsrun = TextStore.ToIndex(plsrun);

            return (LSRun)(
                TextStore.IsContent(plsrun)
                    ? lsruns[(int)(plsrun - Plsrun.FormatAnchor)]
                    : TextStore.ControlRuns[(int)plsrun]
            );
        }

        [Flags]
        private enum StatusFlags
        {
            None = 0,
            IsDisposed = 0x00000001,
            HasOverflowed = 0x00000002,
            BoundingBoxComputed = 0x00000004,
            RightToLeft = 0x00000008,
            HasCollapsed = 0x00000010,
            KeepState = 0x00000020,
            IsTruncated = 0x00000040,

            IsJustified = 0x00000080 // Indicates whether the text alignment is set to justified
            // This flag is needed later to decide how the metrics
            // will be rounded in display mode when converted
            // from ideal to real values.
        }

        private enum CaretDirection
        {
            Forward,
            Backward,
            Backspace
        }


        private struct Overhang
        {
            internal double Leading;
            internal double Trailing;
            internal double Extent;
            internal double Before;
        }
    }
}