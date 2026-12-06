// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Light-weight implementation of TextLine
//
//

using System.Collections;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;

namespace MS.Internal.TextFormatting;

internal class SimpleTextLine : TextLine
{
    // This offset is not snapped to pixels in Display mode.
    // The reason we use this variable is to achieve similar
    // results to those obtained from full shaping.
    // In computing the baseline origin, the full shaping
    // path rounds the sum of the offsets.
    // Thus we need to keep track of the unrounded offset using
    // this variable.
    private readonly double _baselineOffset; // offset to baseline
    private readonly int _cpFirst; // line first cp
    private readonly int _cpLength; // all characters
    private readonly int _cpLengthEOT; // newline characters
    private readonly double _height; // line height
    private readonly int _idealOffsetUnRounded; // unrounded offset to the first character in ideal units.
    private readonly double _offset; // offset to the first character
    private readonly double _paragraphWidth; // paragraph width
    private readonly SimpleRun[] _runs; // contained runs

    private readonly FormatSettings
        _settings; // formatting settings (only kept in an overflowed line for collapsing purpose only)

    private readonly int _trailing; // trailing spaces
    private readonly double _width; // whole width
    private readonly double _widthAtTrailing; // width excluding trailing space
    private Rect _boundingBox; // line bounding rectangle
    private StatusFlags _statusFlags; // status flags


    public SimpleTextLine(
        FormatSettings settings,
        int cpFirst,
        int paragraphWidth,
        ArrayList runs,
        ref int trailing,
        ref int trailingSpaceWidth,
        double pixelsPerDip
    ) : base(pixelsPerDip)
    {
        // Compute line metrics
        var count = 0;

        _settings = settings;

        double realAscent = 0;
        double realDescent = 0;
        double realHeight = 0;

        var pap = settings.Pap;
        var formatter = settings.Formatter;

        var idealWidth = 0;
        while (count < runs.Count)
        {
            var run = (SimpleRun)runs[count];

            if (run.Length > 0)
            {
                if (run.EOT)
                {
                    // EOT run has no effect on height, it is part of trailing spaces
                    trailing += run.Length;
                    _cpLengthEOT += run.Length;
                }
                else
                {
                    realHeight = Math.Max(realHeight, run.Height);
                    realAscent = Math.Max(realAscent, run.Baseline);
                    realDescent = Math.Max(realDescent, run.Height - run.Baseline);
                }

                _cpLength += run.Length;
                idealWidth += run.IdealWidth;
            }

            count++;
        }

        // Roundtrip run baseline and height to take its precision back to the specified formatting resolution.
        //
        // We have to do this to guarantee sameness of line alignment metrics produced by fast and full path.
        // This is critical for TextBlock/TextFlow. They rely on the fact that line created during Measure must
        // yield the same metrics as one created during Render, while there is no guarantee that the paragraph
        // properties of that same line remains the same in both timings e.g. Measure may not specify
        // justification (which results in us formatting the line in fast path), while Render might
        // (which results in us formatting that same line in full path).

        _baselineOffset = formatter.IdealToReal(TextFormatterImp.RealToIdeal(realAscent), PixelsPerDip);

        if (realAscent + realDescent == realHeight)
            _height = formatter.IdealToReal(TextFormatterImp.RealToIdeal(realHeight), PixelsPerDip);
        else
            _height = formatter.IdealToReal(
                TextFormatterImp.RealToIdeal(realAscent) + TextFormatterImp.RealToIdeal(realDescent), PixelsPerDip);

        if (_height <= 0)
        {
            //  line is empty (containing only EOP)
            //  we need to work out the line height

            // It needs to be exactly the same as in full path.
            _height = formatter.IdealToReal(
                (int)Math.Round(pap.DefaultTypeface.LineSpacing(pap.EmSize, Constants.DefaultIdealToReal, PixelsPerDip,
                    _settings.TextFormattingMode)), PixelsPerDip);
            _baselineOffset =
                formatter.IdealToReal(
                    (int)Math.Round(pap.DefaultTypeface.Baseline(pap.EmSize, Constants.DefaultIdealToReal, PixelsPerDip,
                        _settings.TextFormattingMode)), PixelsPerDip);
        }

        // Initialize the array of runs and set the TrimTrailingUnderline flag
        // for runs that contain trailing spaces at the end of the line.
        _runs = new SimpleRun[count];
        for (int i = count - 1, t = trailing; i >= 0; --i)
        {
            var run = (SimpleRun)runs[i];

            if (t > 0)
            {
                run.TrimTrailingUnderline = true;
                t -= run.Length;
            }

            _runs[i] = run;
        }

        _cpFirst = cpFirst;
        _trailing = trailing;

        var idealWidthAtTrailing = idealWidth - trailingSpaceWidth;

        if (pap.Align != TextAlignment.Left)
            switch (pap.Align)
            {
                case TextAlignment.Right:
                    _idealOffsetUnRounded = paragraphWidth - idealWidthAtTrailing;
                    _offset = formatter.IdealToReal(_idealOffsetUnRounded, PixelsPerDip);
                    break;
                case TextAlignment.Center:
                    // exactly consistent with FullTextLine
                    _idealOffsetUnRounded = (int)Math.Round((paragraphWidth - idealWidthAtTrailing) * 0.5);
                    _offset = formatter.IdealToReal(_idealOffsetUnRounded, PixelsPerDip);
                    break;
            }

        // converting all the ideal values to real values
        _width = formatter.IdealToReal(idealWidth, PixelsPerDip);
        _widthAtTrailing = formatter.IdealToReal(idealWidthAtTrailing, PixelsPerDip);
        _paragraphWidth = formatter.IdealToReal(paragraphWidth, PixelsPerDip);

        // paragraphWidth == 0 means format width is unlimited and hence not overflowable.
        // we keep paragraphWidth for alignment calculation
        if (paragraphWidth > 0 && _widthAtTrailing > _paragraphWidth) _statusFlags |= StatusFlags.HasOverflowed;
    }

    public override int Length => _cpLength;


    public override int TrailingWhitespaceLength => _trailing;


    public override int DependentLength => 0;


    public override int NewlineLength => _cpLengthEOT;


    public override double Start => _offset;


    public override double Width => _widthAtTrailing;


    public override double WidthIncludingTrailingWhitespace => _width;


    public override double Height => _height;


    public override double TextHeight =>
        // simple path assumes no client-specified line height, i.e., TextParagraphProperties.LineHeight <= 0
        _height;


    public override double Extent
    {
        get
        {
            CheckBoundingBox();
            return _boundingBox.Bottom - _boundingBox.Top;
        }
    }


    public override double Baseline => _baselineOffset;


    public override double TextBaseline =>
        // simple path assumes no client-specified line height, i.e., TextParagraphProperties.LineHeight <= 0
        _baselineOffset;


    public override double MarkerBaseline => Baseline;


    public override double MarkerHeight => Height;


    public override double OverhangLeading
    {
        get
        {
            CheckBoundingBox();
            return _boundingBox.Left - Start;
        }
    }


    public override double OverhangTrailing
    {
        get
        {
            CheckBoundingBox();
            return Start + Width - _boundingBox.Right;
        }
    }


    public override double OverhangAfter
    {
        get
        {
            CheckBoundingBox();
            return _boundingBox.Bottom - Height;
        }
    }


    public override bool HasOverflowed => (_statusFlags & StatusFlags.HasOverflowed) != 0;


    public override bool HasCollapsed =>
        // A collapsed line is never implemented as simple text line
        false;


    public static TextLine Create(
        FormatSettings settings,
        int cpFirst,
        int paragraphWidth,
        double pixelsPerDip
    )
    {
        var pap = settings.Pap;

        if (pap.RightToLeft
            || pap.Justify
            || (pap.FirstLineInParagraph
                && pap.TextMarkerProperties != null)
            || settings.TextIndent != 0
            || pap.ParagraphIndent != 0
            || pap.LineHeight > 0
            || pap.AlwaysCollapsible
            || (pap.TextDecorations != null && pap.TextDecorations.Count != 0)
           )
            // unsupported paragraph properties
            return null;

        var cp = cpFirst;
        var nonHiddenLength = 0; // length of non-hidden runs seen so far

        // paragraphWidth == 0 means the format width is unlimited.
        var widthLeft = pap.Wrap && paragraphWidth > 0 ? paragraphWidth : int.MaxValue;
        var idealRunOffsetUnRounded = 0;

        SimpleRun prev = null;

        var run = SimpleRun.Create(
            settings,
            cp,
            cpFirst,
            widthLeft,
            paragraphWidth,
            idealRunOffsetUnRounded,
            pixelsPerDip
        );


        if (run == null)
            // fail to create run e.g. complex content encountered
            return null;

        if (!run.EOT && run.IdealWidth <= widthLeft)
        {
            // create next run
            cp += run.Length;
            widthLeft -= run.IdealWidth;
            idealRunOffsetUnRounded += run.IdealWidth;
            prev = run;

            run = SimpleRun.Create(
                settings,
                cp,
                cpFirst,
                widthLeft,
                paragraphWidth,
                idealRunOffsetUnRounded,
                pixelsPerDip
            );

            if (run == null) return null;
        }


        var trailing = 0;
        ArrayList runs = new(2);

        if (prev != null) AddRun(runs, prev, ref nonHiddenLength);

        do
        {
            if (!run.EOT && run.IdealWidth > widthLeft)
                // linebreaking required, even simple text requires classification-based linebreaking,
                // we'll now let LS handle this line.
                return null;

            AddRun(runs, run, ref nonHiddenLength);

            // As a security mitigation, we impose a limit on the length of a single line
            // (see comments for TextStore.MaxCharactersPerLine) - only non-hidden
            // runs count against this limit.   If the line exceeds the limit,
            // use FullTextLine instead of SimpleTextLine - this assures consistency
            // in cases such as collapsing a line.
            if (nonHiddenLength >= TextStore.MaxCharactersPerLine) return null;

            prev = run;
            cp += run.Length;
            widthLeft -= run.IdealWidth;
            idealRunOffsetUnRounded += run.IdealWidth;

            if (run.EOT)
                // we're done
                break;

            run = SimpleRun.Create(
                settings,
                cp,
                cpFirst,
                widthLeft,
                paragraphWidth,
                idealRunOffsetUnRounded,
                pixelsPerDip
            );

            if (run == null
                || (run.Underline != null
                    && prev != null
                    && prev.Underline != null
                    && !prev.IsUnderlineCompatible(run))
               )
                // fail to create run or
                // runs cannot support averaging underline
                return null;
        } while (true);

        var trailingSpaceWidth = 0;

        CollectTrailingSpaces(
            runs,
            settings.Formatter,
            ref trailing,
            ref trailingSpaceWidth
        );

        // create a simple line
        return new SimpleTextLine(
            settings,
            cpFirst,
            paragraphWidth,
            runs,
            ref trailing,
            ref trailingSpaceWidth,
            pixelsPerDip
        );
    }


    public override void Dispose()
    {
    }


    private static void CollectTrailingSpaces(
        ArrayList runs,
        TextFormatterImp formatter,
        ref int trailing,
        ref int trailingSpaceWidth
    )
    {
        var left = runs != null ? runs.Count : 0;

        SimpleRun run = null;
        var continueCollecting = true;

        while (left > 0 && continueCollecting)
        {
            run = (SimpleRun)runs[--left];

            continueCollecting = run.CollectTrailingSpaces(
                formatter,
                ref trailing,
                ref trailingSpaceWidth
            );
        }
    }


    private static void AddRun(
        ArrayList runs,
        SimpleRun run,
        ref int nonHiddenLength
    )
    {
        if (run.Length > 0)
        {
            // dont add 0-length run
            runs.Add(run);

            if (!run.Ghost) nonHiddenLength += run.Length;
        }
    }


    private double DistanceFromCp(int currentIndex)
    {
        Invariant.Assert(currentIndex >= _cpFirst);

        var idealAdvance = 0;
        var dcp = currentIndex - _cpFirst;

        foreach (var run in _runs)
        {
            idealAdvance += run.DistanceFromDcp(dcp);

            if (dcp <= run.Length) break;

            dcp -= run.Length;
        }

        return _settings.Formatter.IdealToReal(idealAdvance + _idealOffsetUnRounded, PixelsPerDip);
    }


    public override void Draw(
        DrawingContext drawingContext,
        Point origin,
        InvertAxes inversion
    )
    {
        ArgumentNullException.ThrowIfNull(drawingContext);

        var antiInversion = TextFormatterImp.CreateAntiInversionTransform(
            inversion,
            _paragraphWidth,
            _height
        );

        if (antiInversion == null)
        {
            DrawTextLine(drawingContext, origin);
        }
        else
        {
            // Apply anti-inversion transform to correct the visual
            drawingContext.PushTransform(antiInversion);
            try
            {
                DrawTextLine(drawingContext, origin);
            }
            finally
            {
                drawingContext.Pop();
            }
        }
    }


    public override TextLine Collapse(
        params TextCollapsingProperties[] collapsingPropertiesList
    )
    {
        if (!HasOverflowed)
            return this;

        Invariant.Assert(_settings != null);

        // instantiate a collapsible full text line, collapse it and return the collapsed line
        TextMetrics.FullTextLine textLine = new(
            _settings,
            _cpFirst,
            0, // lineLength
            TextFormatterImp.RealToIdeal(_paragraphWidth),
            LineFlags.None
        );

        // When in TextFormattingMode.Display the math processing performed by SimpleTextLine 
        // involves some rounding operations because of which the decision to collapse the text may 
        // not be unanimous amongst SimpleTextLine and FullTextLine. There are several watson 
        // crash reports that are testament to this theory. Hence we 
        // now allow the case where FullTextLine concludes that it doesnt need to collapse the 
        // text even though SimpleTextLine thought it should.

        if (textLine.HasOverflowed)
        {
            var collapsedTextLine = textLine.Collapse(collapsingPropertiesList);
            if (collapsedTextLine != textLine)
                // if collapsed line is genuinely new,
                // Dispose its maker as we no longer need it around, dispose it explicitly
                // to reduce unnecessary finalization of this intermediate line.
                textLine.Dispose();
            return collapsedTextLine;
        }

        return textLine;
    }


    private void CheckBoundingBox()
    {
        if ((_statusFlags & StatusFlags.BoundingBoxComputed) == 0) DrawTextLine(null, new Point(0, 0));
        Debug.Assert((_statusFlags & StatusFlags.BoundingBoxComputed) != 0);
    }


    private void DrawTextLine(
        DrawingContext drawingContext,
        Point origin
    )
    {
        if (_runs.Length <= 0)
        {
            _boundingBox = Rect.Empty;
            _statusFlags |= StatusFlags.BoundingBoxComputed;
            return;
        }

        var idealXRelativeToOrigin = _idealOffsetUnRounded;
        var y = origin.Y + Baseline;

        drawingContext?.PushGuidelineY1(y);

        var boundingBox = Rect.Empty;

        try
        {
            foreach (var run in _runs)
            {
                boundingBox.Union(
                    run.Draw(
                        drawingContext,
                        _settings.Formatter.IdealToReal(idealXRelativeToOrigin, PixelsPerDip) + origin.X,
                        y,
                        false
                    )
                );

                idealXRelativeToOrigin += run.IdealWidth;
            }
        }
        finally
        {
            drawingContext?.Pop();
        }

        if (boundingBox.IsEmpty)
        {
            boundingBox = new Rect(Start, 0, 0, 0);
        }
        else
        {
            boundingBox.X -= origin.X;
            boundingBox.Y -= origin.Y;
        }

        _boundingBox = boundingBox;
        _statusFlags |= StatusFlags.BoundingBoxComputed;
    }


    public override CharacterHit GetCharacterHitFromDistance(
        double distance
    )
    {
        var idealAdvance = TextFormatterImp.RealToIdeal(distance) - _idealOffsetUnRounded;
        var first = _cpFirst;

        if (idealAdvance < 0)
            // hit happens before the line, return the first position
            return new CharacterHit(_cpFirst, 0);

        // process hit that happens within the line
        SimpleRun run = null;
        CharacterHit runIndex = new();

        for (var i = 0; i < _runs.Length; i++)
        {
            run = _runs[i];

            if (!run.EOT)
            {
                // move forward to start of next non-EOT run
                first += runIndex.TrailingLength;
                runIndex = run.DcpFromDistance(idealAdvance);
                first += runIndex.FirstCharacterIndex;
            }

            if (idealAdvance <= run.IdealWidth) break;

            idealAdvance -= run.IdealWidth;
        }

        return new CharacterHit(first, runIndex.TrailingLength);
    }


    public override double GetDistanceFromCharacterHit(
        CharacterHit characterHit
    )
    {
        TextFormatterImp.VerifyCaretCharacterHit(characterHit, _cpFirst, _cpLength);
        return DistanceFromCp(characterHit.FirstCharacterIndex + (characterHit.TrailingLength != 0 ? 1 : 0));
    }


    public override CharacterHit GetNextCaretCharacterHit(
        CharacterHit characterHit
    )
    {
        TextFormatterImp.VerifyCaretCharacterHit(characterHit, _cpFirst, _cpLength);

        int nextVisisbleCp;
        bool navigableCpFound;
        if (characterHit.TrailingLength == 0)
        {
            navigableCpFound = FindNextVisibleCp(characterHit.FirstCharacterIndex, out nextVisisbleCp);
            if (navigableCpFound)
                // Move from leading to trailing edge
                return new CharacterHit(nextVisisbleCp, 1);
        }

        navigableCpFound = FindNextVisibleCp(characterHit.FirstCharacterIndex + 1, out nextVisisbleCp);
        if (navigableCpFound)
            // Move from trailing edge of current character to trailing edge of next
            return new CharacterHit(nextVisisbleCp, 1);

        // Can't move, we're after the last character
        return characterHit;
    }


    public override CharacterHit GetPreviousCaretCharacterHit(
        CharacterHit characterHit
    )
    {
        TextFormatterImp.VerifyCaretCharacterHit(characterHit, _cpFirst, _cpLength);
        int previousVisisbleCp;
        bool navigableCpFound;

        var cpHit = characterHit.FirstCharacterIndex;
        var trailingHit = characterHit.TrailingLength != 0;

        // Input can be right after the end of the current line. Snap it to be at the end of the line.
        if (cpHit >= _cpFirst + _cpLength)
        {
            cpHit = _cpFirst + _cpLength - 1;
            trailingHit = true;
        }

        if (trailingHit)
        {
            navigableCpFound = FindPreviousVisibleCp(cpHit, out previousVisisbleCp);
            if (navigableCpFound)
                // Move from trailing to leading edge
                return new CharacterHit(previousVisisbleCp, 0);
        }

        navigableCpFound = FindPreviousVisibleCp(cpHit - 1, out previousVisisbleCp);
        if (navigableCpFound)
            // Move from leading edge of current character to leading edge of previous
            return new CharacterHit(previousVisisbleCp, 0);

        // Can't move, we're before the first character
        return characterHit;
    }


    public override CharacterHit GetBackspaceCaretCharacterHit(
        CharacterHit characterHit
    )
    {
        // same operation as move-to-previous
        return GetPreviousCaretCharacterHit(characterHit);
    }


    public override IList<TextBounds> GetTextBounds(
        int firstTextSourceCharacterIndex,
        int textLength
    )
    {
        ArgumentOutOfRangeException.ThrowIfZero(textLength);

        if (textLength < 0)
        {
            firstTextSourceCharacterIndex += textLength;
            textLength = -textLength;
        }

        if (firstTextSourceCharacterIndex < _cpFirst)
        {
            textLength += firstTextSourceCharacterIndex - _cpFirst;
            firstTextSourceCharacterIndex = _cpFirst;
        }

        if (firstTextSourceCharacterIndex + textLength > _cpFirst + _cpLength)
            textLength = _cpFirst + _cpLength - firstTextSourceCharacterIndex;


        var x1 = GetDistanceFromCharacterHit(
            new CharacterHit(firstTextSourceCharacterIndex, 0)
        );

        var x2 = GetDistanceFromCharacterHit(
            new CharacterHit(firstTextSourceCharacterIndex + textLength, 0)
        );

        IList<TextRunBounds> boundsList = null;
        var dcp = firstTextSourceCharacterIndex - _cpFirst;
        var ich = 0;

        boundsList = new List<TextRunBounds>(2);

        foreach (var run in _runs)
        {
            if (!run.EOT
                && !run.Ghost
                && ich + run.Length > dcp)
            {
                if (ich >= dcp + textLength)
                    break;

                var first = Math.Max(ich, dcp) + _cpFirst;
                var afterLast = Math.Min(ich + run.Length, dcp + textLength) + _cpFirst;

                boundsList.Add(
                    new TextRunBounds(
                        new Rect(
                            new Point(
                                DistanceFromCp(first),
                                _baselineOffset - run.Baseline
                            ),
                            new Point(
                                DistanceFromCp(afterLast),
                                _baselineOffset - run.Baseline + run.Height
                            )
                        ),
                        first,
                        afterLast,
                        run.TextRun
                    )
                );
            }

            ich += run.Length;
        }

        return new TextBounds[]
        {
            new(
                new Rect(
                    x1,
                    0,
                    x2 - x1,
                    _height
                ),
                FlowDirection.LeftToRight,
                boundsList == null || boundsList.Count == 0 ? null : boundsList
            )
        };
    }


    public override IList<TextSpan<TextRun>> GetTextRunSpans()
    {
        var textRunSpans = new TextSpan<TextRun>[_runs.Length];

        for (var i = 0; i < _runs.Length; i++)
            textRunSpans[i] = new TextSpan<TextRun>(_runs[i].Length, _runs[i].TextRun);

        return textRunSpans;
    }

    public override IEnumerable<IndexedGlyphRun> GetIndexedGlyphRuns()
    {
        List<IndexedGlyphRun> indexedGlyphRuns = new(_runs.Length);

        // create each GlyphRun at Point(0, 0)
        Point start = new(0, 0);
        var currentCp = _cpFirst;

        foreach (var run in _runs)
        {
            if (run.Length > 0 && !run.Ghost)
            {
                IList<double> displayGlyphAdvances;

                if (_settings.TextFormattingMode == TextFormattingMode.Ideal)
                {
                    displayGlyphAdvances = new ThousandthOfEmRealDoubles(run.EmSize, run.NominalAdvances.Length);
                    for (var i = 0; i < displayGlyphAdvances.Count; i++)
                        // convert ideal glyph advance width to real width for displaying
                        displayGlyphAdvances[i] = _settings.Formatter.IdealToReal(run.NominalAdvances[i], PixelsPerDip);
                }
                else
                {
                    displayGlyphAdvances = new List<double>(run.NominalAdvances.Length);
                    for (var i = 0; i < run.NominalAdvances.Length; i++)
                        // convert ideal glyph advance width to real width for displaying
                        displayGlyphAdvances.Add(_settings.Formatter.IdealToReal(run.NominalAdvances[i], PixelsPerDip));
                }


                var glyphTypeface = run.Typeface.TryGetGlyphTypeface();
                Invariant.Assert(glyphTypeface != null);

                // this simple run has GlyphRun
                var glyphRun = glyphTypeface.ComputeUnshapedGlyphRun(
                    start,
                    new CharacterBufferRange(run.CharBufferReference, run.Length),
                    displayGlyphAdvances,
                    run.EmSize,
                    (float)PixelsPerDip,
                    run.TextRun.Properties.FontHintingEmSize,
                    run.Typeface.NullFont,
                    CultureMapper.GetSpecificCulture(run.TextRun.Properties.CultureInfo),
                    null, // device font name
                    _settings.TextFormattingMode
                );

                if (glyphRun != null)
                    indexedGlyphRuns.Add(
                        new IndexedGlyphRun(
                            currentCp,
                            run.Length,
                            glyphRun
                        )
                    );
            }

            currentCp += run.Length;
        }

        return indexedGlyphRuns;
    }


    public override TextLineBreak GetTextLineBreak()
    {
        // No line break implemented in simple text
        return null;
    }


    public override IList<TextCollapsedRange> GetTextCollapsedRanges()
    {
        // A collapsed line is never implemented as simple text line
        Invariant.Assert(!HasCollapsed);
        return null;
    }

    private bool FindNextVisibleCp(int cp, out int cpVisible)
    {
        cpVisible = cp;
        if (cp >= _cpFirst + _cpLength) return false; // Cannot go forward anymore

        GetRunIndexAtCp(cp, out var runIndex, out var cpRunStart);

        while (runIndex < _runs.Length)
        {
            // When navigating forward, only the trailing edge of visible content is
            // navigable.
            if (_runs[runIndex].IsVisible && !_runs[runIndex].EOT)
            {
                cpVisible = Math.Max(cpRunStart, cp);
                return true;
            }

            cpRunStart += _runs[runIndex++].Length;
        }

        return false;
    }

    private bool FindPreviousVisibleCp(int cp, out int cpVisible)
    {
        cpVisible = cp;
        if (cp < _cpFirst) return false; // Cannot go backward anymore.

        // Position the cpRunEnd at the end of the span that contains the given cp
        GetRunIndexAtCp(cp, out var runIndex, out var cpRunEnd);
        cpRunEnd += _runs[runIndex].Length - 1;

        while (runIndex >= 0)
        {
            // Visible content has caret stops at its leading edge.
            if (_runs[runIndex].IsVisible && !_runs[runIndex].EOT)
            {
                cpVisible = Math.Min(cpRunEnd, cp);
                return true;
            }

            // Newline sequence has caret stops at its leading edge.
            if (_runs[runIndex].EOT)
            {
                // Get the cp index at the beginning of the newline sequence.
                cpVisible = cpRunEnd - _runs[runIndex].Length + 1;
                return true;
            }

            cpRunEnd -= _runs[runIndex--].Length;
        }

        return false;
    }

    private void GetRunIndexAtCp(
        int cp,
        out int runIndex,
        out int cpRunStart
    )
    {
        Invariant.Assert(cp >= _cpFirst && cp < _cpFirst + _cpLength);
        cpRunStart = _cpFirst;
        runIndex = 0;

        // Find the span that contains the given cp
        while (runIndex < _runs.Length && cpRunStart + _runs[runIndex].Length <= cp)
            cpRunStart += _runs[runIndex++].Length;
    }


    [Flags]
    private enum StatusFlags
    {
        None = 0,
        BoundingBoxComputed = 0x00000001, // bounding box has been computed
        HasOverflowed = 0x00000002 // line width overflows paragraph width
    }
}

internal sealed class SimpleRun
{
    private readonly double _pixelsPerDip;

    private readonly TextFormatterImp _textFormatterImp;
    public CharacterBufferReference CharBufferReference; // character buffer reference

    public int
        IdealWidth; // Ideal width of the line. Use ideal width to be consistent with FullTextLine in linebreaking

    public int Length; // CP length
    public int[] NominalAdvances; // nominal glyph advance widths in ideal units
    public Flags RunFlags; // run flags
    public TextRun TextRun; // text run
    public TextDecoration Underline; // only support single underline

    internal SimpleRun(TextFormatterImp textFormatterImp, double pixelsPerDip)
    {
        _textFormatterImp = textFormatterImp;
        _pixelsPerDip = pixelsPerDip;
    }


    private SimpleRun(
        int length,
        TextRun textRun,
        Flags flags,
        TextFormatterImp textFormatterImp,
        double pixelsPerDip
    )
    {
        Length = length;
        TextRun = textRun;
        RunFlags = flags;
        _textFormatterImp = textFormatterImp;
        _pixelsPerDip = pixelsPerDip;
    }

    internal bool EOT => (RunFlags & Flags.EOT) != 0;

    internal bool Ghost => (RunFlags & Flags.Ghost) != 0;

    internal bool Tab => (RunFlags & Flags.Tab) != 0;

    internal bool TrimTrailingUnderline
    {
        get => (RunFlags & Flags.TrimTrailingUnderline) != 0;
        set
        {
            if (value)
                RunFlags |= Flags.TrimTrailingUnderline;
            else
                RunFlags &= ~Flags.TrimTrailingUnderline;
        }
    }

    internal double Baseline
    {
        get
        {
            if (Ghost || EOT)
                return 0;

            return TextRun.Properties.Typeface.Baseline(TextRun.Properties.FontRenderingEmSize, 1, _pixelsPerDip,
                _textFormatterImp.TextFormattingMode);
        }
    }

    internal double Height
    {
        get
        {
            if (Ghost || EOT)
                return 0;

            return TextRun.Properties.Typeface.LineSpacing(TextRun.Properties.FontRenderingEmSize, 1, _pixelsPerDip,
                _textFormatterImp.TextFormattingMode);
        }
    }

    internal Typeface Typeface => TextRun.Properties.Typeface;

    internal double EmSize => TextRun.Properties.FontRenderingEmSize;

    internal bool IsVisible => TextRun is TextCharacters;


    public static SimpleRun Create(
        FormatSettings settings,
        int cp,
        int cpFirst,
        int widthLeft,
        int widthMax,
        int idealRunOffsetUnRounded,
        double pixelsPerDip
    )
    {
        var charBufferRange = settings.FetchTextRun(
            cp,
            cpFirst,
            out var textRun,
            out var runLength
        );

        return Create(
            settings,
            charBufferRange,
            textRun,
            cp,
            cpFirst,
            runLength,
            widthLeft,
            idealRunOffsetUnRounded,
            pixelsPerDip
        );
    }


    public static SimpleRun Create(
        FormatSettings settings,
        CharacterBufferRange charString,
        TextRun textRun,
        int cp,
        int cpFirst,
        int runLength,
        int widthLeft,
        int idealRunOffsetUnRounded,
        double pixelsPerDip
    )
    {
        SimpleRun run = null;

        if (textRun is TextCharacters)
        {
            if (textRun.Properties.BaselineAlignment != BaselineAlignment.Baseline
                || (textRun.Properties.TextEffects != null && textRun.Properties.TextEffects.Count != 0)
               )
                // fast path does not handle the following conditions
                //  o  non-default baseline alignment
                //  o  text drawing effect
                return null;

            var textDecorations = textRun.Properties.TextDecorations;

            if (textDecorations != null
                && textDecorations.Count != 0
                && !textDecorations.ValueEquals(TextDecorations.Underline))
                // we only support a single underline
                return null;

            settings.DigitState.SetTextRunProperties(textRun.Properties);
            if (settings.DigitState.RequiresNumberSubstitution)
                // don't support number substitution in fast path
                return null;

            var canProcessTabsInSimpleShapingPath = CanProcessTabsInSimpleShapingPath(
                settings.Pap,
                settings.Formatter.TextFormattingMode
            );

            if (charString[0] == TextStore.CharCarriageReturn)
            {
                // CR in the middle of text stream treated as explicit paragraph break
                // simple hard line break
                runLength = 1;
                if (charString.Length > 1 && charString[1] == TextStore.CharLineFeed)
                {
                    runLength = 2;
                }
                // This path handles the case where the backing store breaks the text run in between
                // a Carriage Return and a Line Feed. So we fetch the next run to check whether the next
                // character is a line feed.
                else if (charString.Length == 1)
                {
                    // Prefetch to check for line feed.
                    var newBufferRange = settings.FetchTextRun(
                        cp + 1,
                        cpFirst,
                        out var newRun,
                        out var newRunLength
                    );

                    if (newBufferRange.Length > 0 && newBufferRange[0] == TextStore.CharLineFeed)
                    {
                        // Merge the 2 runs.
                        var lengthOfRun = 2;
                        var characterArray = new char[lengthOfRun];
                        characterArray[0] = TextStore.CharCarriageReturn;
                        characterArray[1] = TextStore.CharLineFeed;
                        TextRun mergedTextRun = new TextCharacters(characterArray, 0, lengthOfRun, textRun.Properties);
                        return new SimpleRun(lengthOfRun, mergedTextRun, Flags.EOT | Flags.Ghost, settings.Formatter,
                            pixelsPerDip);
                    }
                }

                return new SimpleRun(runLength, textRun, Flags.EOT | Flags.Ghost, settings.Formatter, pixelsPerDip);
            }

            if (charString[0] == TextStore.CharLineFeed)
            {
                // LF in the middle of text stream treated as explicit paragraph break
                // simple hard line break
                runLength = 1;
                return new SimpleRun(runLength, textRun, Flags.EOT | Flags.Ghost, settings.Formatter, pixelsPerDip);
            }

            if (canProcessTabsInSimpleShapingPath && charString[0] == TextStore.CharTab)
                return CreateSimpleRunForTab(settings,
                    textRun,
                    idealRunOffsetUnRounded,
                    pixelsPerDip);

            // attempt to create a simple run for text
            run = CreateSimpleTextRun(
                charString,
                textRun,
                settings.Formatter,
                widthLeft,
                settings.Pap.EmergencyWrap,
                canProcessTabsInSimpleShapingPath,
                pixelsPerDip
            );

            if (run == null)
                // fail to create simple text run, the run content is too complex
                return null;

            // Check for underline condition
            if (textDecorations != null && textDecorations.Count == 1) run.Underline = textDecorations[0];
        }
        else if (textRun is TextEndOfLine)
        {
            run = new SimpleRun(runLength, textRun, Flags.EOT | Flags.Ghost, settings.Formatter, pixelsPerDip);
        }
        else if (textRun is TextHidden)
        {
            // hidden run
            run = new SimpleRun(runLength, textRun, Flags.Ghost, settings.Formatter, pixelsPerDip);
        }

        return run;
    }

    private static SimpleRun CreateSimpleRunForTab(
        FormatSettings settings,
        TextRun textRun,
        int idealRunOffsetUnRounded,
        double pixelsPerDip
    )
    {
        if (settings == null || textRun == null || textRun.Properties == null ||
            textRun.Properties.Typeface == null) return null;

        var glyphTypeface = textRun.Properties.Typeface.TryGetGlyphTypeface();

        // Check whether the font has the space character. If not then we have to go through
        // font fallback.
        // We are not calling CreateSimpleTextRun() because CheckFastPathNominalGlyphs()
        // can fail if a font has TypographicAvailabilities. We are simply rendering a space
        // so we don't realy care about TypographicFeatures. This is a perf optimization.
        if (glyphTypeface == null || !glyphTypeface.HasCharacter(' ')) return null;

        // The full shaping path converts tabs to spaces.
        // Note: In order to get exactly the same metrics as we did in FullTextLine (specifically ink bounding box)
        // we need to "Draw" a space in place of a Tab (previously we were just ignoring the Tab and rendering nothing)
        // which turned out to give different overhang and extent values than those returned using the full shaping path.
        // So in order to avoid vertical jiggling when a line is changed from SimpleTextLine to FullTextLine by adding/removing
        // a complex character, we need to do the same thing as the full shaping path and draw a space for each tab.
        TextRun modifedTextRun = new TextCharacters(" ", textRun.Properties);
        CharacterBufferRange characterBufferRange = new(modifedTextRun);
        SimpleRun run = new(1, modifedTextRun, Flags.Tab, settings.Formatter, pixelsPerDip)
        {
            CharBufferReference = characterBufferRange.CharacterBufferReference
        };
        run.TextRun.Properties.Typeface.GetCharacterNominalWidthsAndIdealWidth(
            characterBufferRange,
            run.EmSize,
            (float)pixelsPerDip,
            TextFormatterImp.ToIdeal,
            settings.Formatter.TextFormattingMode,
            false,
            out run.NominalAdvances
        );

        var idealIncrementalTab = TextFormatterImp.RealToIdeal(settings.Pap.DefaultIncrementalTab);

        // Here we get the next tab stop without snapping the metrics to pixels.
        // We do the pixel snapping on the final position of the tab stop (and not on the IncrementalTab)
        // to achieve the same results as those in full shaping.
        var idealNextTabStopUnRounded = (idealRunOffsetUnRounded / idealIncrementalTab + 1) * idealIncrementalTab;

        run.IdealWidth = run.NominalAdvances[0] = idealNextTabStopUnRounded - idealRunOffsetUnRounded;
        return run;
    }

    private static bool CanProcessTabsInSimpleShapingPath(
        ParaProp textParagraphProperties,
        TextFormattingMode textFormattingMode
    )
    {
        return textParagraphProperties.Tabs == null && textParagraphProperties.DefaultIncrementalTab > 0;
    }

    internal static SimpleRun CreateSimpleTextRun(
        CharacterBufferRange charBufferRange,
        TextRun textRun,
        TextFormatterImp formatter,
        int widthLeft,
        bool emergencyWrap,
        bool breakOnTabs,
        double pixelsPerDip
    )
    {
        Invariant.Assert(textRun is TextCharacters);

        SimpleRun run = new(formatter, pixelsPerDip)
        {
            CharBufferReference = charBufferRange.CharacterBufferReference,
            TextRun = textRun
        };

        if (!run.TextRun.Properties.Typeface.CheckFastPathNominalGlyphs(
                charBufferRange,
                run.EmSize,
                (float)pixelsPerDip,
                1.0,
                formatter.IdealToReal(widthLeft, pixelsPerDip),
                !emergencyWrap,
                false,
                CultureMapper.GetSpecificCulture(run.TextRun.Properties.CultureInfo),
                formatter.TextFormattingMode,
                false, //No support for isSideways
                breakOnTabs,
                out run.Length
            ))
            // Getting nominal glyphs is not supported by the font,
            // or it is but it results in low typographic quality text
            // e.g. OpenType support is not utilized.
            return null;

        run.TextRun.Properties.Typeface.GetCharacterNominalWidthsAndIdealWidth(
            new CharacterBufferRange(run.CharBufferReference, run.Length),
            run.EmSize,
            (float)pixelsPerDip,
            TextFormatterImp.ToIdeal,
            formatter.TextFormattingMode,
            false,
            out run.NominalAdvances,
            out run.IdealWidth
        );

        return run;
    }


    internal Rect Draw(
        DrawingContext drawingContext,
        double x,
        double y,
        bool visiCodePath
    )
    {
        if (Length <= 0 || Ghost) return Rect.Empty; // nothing to draw

        var foregroundBrush = TextRun.Properties.ForegroundBrush;

        if (visiCodePath && foregroundBrush is SolidColorBrush)
        {
            var color = ((SolidColorBrush)foregroundBrush).Color;
            foregroundBrush = new SolidColorBrush(Color.FromArgb(
                (byte)(color.A >> 2), // * 0.25
                color.R,
                color.G,
                color.B
            ));
        }

        Rect inkBoundingBox;

        IList<double> displayGlyphAdvances;
        if (_textFormatterImp.TextFormattingMode == TextFormattingMode.Ideal)
        {
            displayGlyphAdvances = new ThousandthOfEmRealDoubles(EmSize, NominalAdvances.Length);
            for (var i = 0; i < displayGlyphAdvances.Count; i++)
                // convert ideal glyph advance width to real width for displaying.
                displayGlyphAdvances[i] = _textFormatterImp.IdealToReal(NominalAdvances[i], _pixelsPerDip);
        }
        else
        {
            displayGlyphAdvances = new List<double>(NominalAdvances.Length);
            for (var i = 0; i < NominalAdvances.Length; i++)
                // convert ideal glyph advance width to real width for displaying.
                displayGlyphAdvances.Add(_textFormatterImp.IdealToReal(NominalAdvances[i], _pixelsPerDip));
        }

        CharacterBufferRange charBufferRange = new(CharBufferReference, Length);

        var glyphTypeface = Typeface.TryGetGlyphTypeface();
        Invariant.Assert(glyphTypeface != null);

        var glyphRun = glyphTypeface.ComputeUnshapedGlyphRun(
            new Point(x, y),
            charBufferRange,
            displayGlyphAdvances,
            EmSize,
            (float)_pixelsPerDip,
            TextRun.Properties.FontHintingEmSize,
            Typeface.NullFont,
            CultureMapper.GetSpecificCulture(TextRun.Properties.CultureInfo),
            null, // device font name
            _textFormatterImp.TextFormattingMode
        );

        if (glyphRun != null)
            inkBoundingBox = glyphRun.ComputeInkBoundingBox();
        else
            inkBoundingBox = Rect.Empty;

        if (!inkBoundingBox.IsEmpty)
        {
            // glyph run's ink bounding box is relative to its origin
            inkBoundingBox.X += glyphRun.BaselineOrigin.X;
            inkBoundingBox.Y += glyphRun.BaselineOrigin.Y;
        }

        if (drawingContext != null)
        {
            if (glyphRun != null)
            {
                glyphRun.EmitBackground(drawingContext, TextRun.Properties.BackgroundBrush);
                drawingContext.DrawGlyphRun(foregroundBrush, glyphRun);
            }


            // draw underline here
            if (Underline != null)
            {
                // Determine number of characters to underline. We don't underline trailing spaces
                // if the TrimTrailingUnderline flag is set.
                var underlineLength = Length;
                if (TrimTrailingUnderline)
                    while (underlineLength > 0 && IsSpace(charBufferRange[underlineLength - 1]))
                        --underlineLength;

                // Determine the width of the underline.
                double dxUnderline = 0;
                for (var i = 0; i < underlineLength; ++i)
                    dxUnderline += _textFormatterImp.IdealToReal(NominalAdvances[i], _pixelsPerDip);

                // We know only TextDecoration.Underline will be handled in Simple Path.
                var offset = -Typeface.UnderlinePosition * EmSize;
                var penThickness = Typeface.UnderlineThickness * EmSize;

                Point lineOrigin = new(x, y + offset);

                Rect underlineRect = new(
                    lineOrigin.X,
                    lineOrigin.Y - penThickness * 0.5,
                    dxUnderline,
                    penThickness
                );

                // Apply the pair of guidelines: one for baseline and another
                // for top edge of undelining line. Both will be snapped to pixel grid.
                // Guideline pairing algorithm detects the case when these two
                // guidelines happen to be close to one another and provides
                // synchronous snapping, so that the gap between baseline and
                // undelining line does not depend on the position of text line.
                drawingContext.PushGuidelineY2(y, lineOrigin.Y - penThickness * 0.5 - y);

                try
                {
                    drawingContext.DrawRectangle(
                        foregroundBrush,
                        null, // pen
                        underlineRect
                    );
                }
                finally
                {
                    drawingContext.Pop();
                }

                // underline pen thickness is always positive in fast path
                inkBoundingBox.Union(
                    underlineRect
                );
            }
        }

        return inkBoundingBox;
    }


    internal bool CollectTrailingSpaces(
        TextFormatterImp formatter,
        ref int trailing,
        ref int trailingSpaceWidth
    )
    {
        // As we are collecting trailing space cp, we also collect the trailing space width.
        // In Full text line, TrailingSpaceWidth = ToReal(Sumof(ToIdeal(glyphsWidths));
        // we do the same thing here so that trailing space width is exactly the same
        // as Full Text Line.
        if (Ghost)
        {
            if (!EOT)
            {
                trailing += Length;
                trailingSpaceWidth += IdealWidth;
            }

            return true;
        }
        // A Tab does not contribute to trailing space calculations.

        if (Tab) return false;

        var offsetToFirstChar = CharBufferReference.OffsetToFirstChar;
        var charBuffer = CharBufferReference.CharacterBuffer;
        var dcp = Length;

        if (dcp > 0 && IsSpace(charBuffer[offsetToFirstChar + dcp - 1]))
        {
            // scan backward to find the first blank following a non-blank
            while (dcp > 0 && IsSpace(charBuffer[offsetToFirstChar + dcp - 1]))
            {
                // summing the ideal value of each glyph
                trailingSpaceWidth += NominalAdvances[dcp - 1];
                dcp--;
                trailing++;
            }

            return dcp == 0;
        }

        return false;
    }

    private static bool IsSpace(char ch)
    {
        if (TextStore.IsSpace(ch))
            return true;

        var charClass = (int)Classification.GetUnicodeClassUTF16(ch);
        return Classification.CharAttributeOf(charClass).BiDi == DirectionClass.WhiteSpace;
    }


    internal bool IsUnderlineCompatible(SimpleRun nextRun)
    {
        return Typeface.Equals(nextRun.Typeface)
               && EmSize == nextRun.EmSize
               && Baseline == nextRun.Baseline;
    }


    internal int DistanceFromDcp(int dcp)
    {
        if (Ghost || Tab) return dcp <= 0 ? 0 : IdealWidth;

        if (dcp > Length) dcp = Length;

        var idealDistance = 0;

        for (var i = 0; i < dcp; i++) idealDistance += NominalAdvances[i];

        return idealDistance;
    }


    internal CharacterHit DcpFromDistance(int idealDistance)
    {
        if (Ghost) return EOT || idealDistance <= 0 ? new CharacterHit() : new CharacterHit(Length, 0);

        if (Length <= 0) return new CharacterHit();

        var dcp = 0;
        var currentIdealAdvance = 0;

        // A Tab cannot be treated as a Ghost run since Ghost runs are just skipped in hit testing while a Tab should not.
        // In case of a Tab, currentIdealAdvance = IdealWidth / Length. The division by Length
        // is for future robustness only. Today a Tab run contains only 1 tab and hence its Length is 1. However, this code
        // should not have knowledge of this info and hence we divide by Length in case in the future this implementation
        // detail changed.
        while (dcp < Length && idealDistance >= (Tab
                   ? currentIdealAdvance = IdealWidth / Length
                   : currentIdealAdvance = NominalAdvances[dcp]))
        {
            idealDistance -= currentIdealAdvance;
            dcp++;
        }

        if (dcp < Length)
            // hit occurs in this run
            return new CharacterHit(dcp, idealDistance > currentIdealAdvance / 2 ? 1 : 0);

        // hit doesn't occur in this run
        return new CharacterHit(Length - 1, 1);
    }

    [Flags]
    internal enum Flags : ushort
    {
        None = 0,
        EOT = 0x0001, // end-of-text mark
        Ghost = 0x0002, // non-existence run - only consume cp
        TrimTrailingUnderline = 0x0004, // trailing whitespace should not be underlined
        Tab = 0x0008 // run representing Tab character
    }
}