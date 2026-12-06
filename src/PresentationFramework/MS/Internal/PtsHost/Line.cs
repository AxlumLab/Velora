// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Globalization;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;
using MS.Internal.Documents;
using MS.Internal.PtsHost.UnsafeNativeMethods;
using MS.Internal.Text;

namespace MS.Internal.PtsHost;

internal sealed class Line : LineBase
{
    private readonly int _cpPara;


    private readonly TextFormatterHost _host;

    private readonly TextAlignment _textAlignment;

    private int _dcp;

    private FormattingContext _formattingContext;

    private double _indent;

    private TextLine _line;

    private bool _mirror;

    private IList<TextSpan<TextRun>> _runs;

    private double _trackWidth = double.NaN;

    private double _wrappingWidth;


    internal Line(TextFormatterHost host, TextParaClient paraClient, int cpPara) : base(paraClient)
    {
        _host = host;
        _cpPara = cpPara;
        _textAlignment = (TextAlignment)TextParagraph.Element.GetValue(Block.TextAlignmentProperty);
        _indent = 0.0;
    }


    internal int Start => TextDpi.ToTextDpi(_line.Start) + TextDpi.ToTextDpi(_indent) + CalculateUOffsetShift();

    internal int Width
    {
        get
        {
            int width;
            if (IsWidthAdjusted)
                width = TextDpi.ToTextDpi(_line.WidthIncludingTrailingWhitespace) - TextDpi.ToTextDpi(_indent);
            else
                width = TextDpi.ToTextDpi(_line.Width) - TextDpi.ToTextDpi(_indent);
            Invariant.Assert(width >= 0, "Line width cannot be negative");
            return width;
        }
    }

    internal int Height => TextDpi.ToTextDpi(_line.Height);

    internal int Baseline => TextDpi.ToTextDpi(_line.Baseline);

    internal bool EndOfParagraph
    {
        get
        {
            // If there are no Newline characters, it is not the end of paragraph.
            if (_line.NewlineLength == 0) return false;
            // Since there are Newline characters in the line, do more expensive and
            // accurate check.
            return _runs[_runs.Count - 1].Value is ParagraphBreakRun;
        }
    }

    internal int SafeLength => _line.Length;

    internal int ActualLength => _line.Length - (EndOfParagraph ? _syntheticCharacterLength : 0);

    internal int ContentLength => _line.Length - _line.NewlineLength;

    internal int DependantLength => _line.DependentLength;

    internal bool IsTruncated => _line.IsTruncated;

    internal PTS.FSFLRES FormattingResult
    {
        get
        {
            var formatResult = PTS.FSFLRES.fsflrOutOfSpace;
            // If there are no Newline characters, we run out of space.
            if (_line.NewlineLength == 0) return formatResult;
            // Since there are Newline characters in the line, do more expensive and
            // accurate check.
            var run = _runs[_runs.Count - 1].Value;
            if (run is ParagraphBreakRun)
                formatResult = ((ParagraphBreakRun)run).BreakReason;
            else if (run is LineBreakRun) formatResult = ((LineBreakRun)run).BreakReason;
            return formatResult;
        }
    }


    private bool HasLineBreak => _line.NewlineLength > 0;

    private bool IsUOffsetAdjusted =>
        (_textAlignment == TextAlignment.Right || _textAlignment == TextAlignment.Center) && IsWidthAdjusted;

    private bool IsWidthAdjusted
    {
        get
        {
            var adjusted = false;

            // Trailing spaces rendered only around hard breaks
            if (HasLineBreak || EndOfParagraph)
                // Lines with ellipsis are not shifted because ellipsis would not appear after trailing spaces
                if (!ShowEllipses)
                    adjusted = true;

            return adjusted;
        }
    }

    private bool ShowEllipses
    {
        get
        {
            if (TextParagraph.Properties.TextTrimming == TextTrimming.None) return false;
            if (_line.HasOverflowed) return true;
            return false;
        }
    }

    private TextParagraph TextParagraph => _paraClient.Paragraph as TextParagraph;

    public override void Dispose()
    {
        Debug.Assert(_line != null, "Line has been already disposed.");
        try
        {
            _line?.Dispose();
        }
        finally
        {
            _line = null;
            _runs = null;
            _hasFigures = false;
            _hasFloaters = false;
            base.Dispose();
        }
    }


    internal void GetDvrSuppressibleBottomSpace(
        out int dvrSuppressible)
    {
        dvrSuppressible = Math.Max(0, TextDpi.ToTextDpi(_line.OverhangAfter));
    }

    internal void GetDurFigureAnchor(
        FigureParagraph paraFigure,
        uint fswdir,
        out int dur)
    {
        var cpFigure = TextContainerHelper.GetCPFromElement(_paraClient.Paragraph.StructuralCache.TextContainer,
            paraFigure.Element, ElementEdge.BeforeStart);
        var dcpFigure = cpFigure - _cpPara;
        var distance = _line.GetDistanceFromCharacterHit(new CharacterHit(dcpFigure, 0));
        dur = TextDpi.ToTextDpi(distance);
    }


    internal override TextRun GetTextRun(int dcp)
    {
        TextRun run = null;
        ITextContainer textContainer = _paraClient.Paragraph.StructuralCache.TextContainer;
        var position = textContainer.CreateStaticPointerAtOffset(_cpPara + dcp);

        switch (position.GetPointerContext(LogicalDirection.Forward))
        {
            case TextPointerContext.Text:
                run = HandleText(position);
                break;

            case TextPointerContext.ElementStart:
                run = HandleElementStartEdge(position);
                break;

            case TextPointerContext.ElementEnd:
                run = HandleElementEndEdge(position);
                break;

            case TextPointerContext.EmbeddedElement:
                run = HandleEmbeddedObject(dcp, position);
                break;

            case TextPointerContext.None:
                run = new ParagraphBreakRun(_syntheticCharacterLength, PTS.FSFLRES.fsflrEndOfParagraph);
                break;
        }

        Invariant.Assert(run != null, "TextRun has not been created.");
        Invariant.Assert(run.Length > 0, "TextRun has to have positive length.");
        return run;
    }

    internal override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int dcp)
    {
        // Parameter validation
        Invariant.Assert(dcp >= 0);

        var nonTextLength = 0;
        var precedingText = CharacterBufferRange.Empty;
        CultureInfo culture = null;

        if (dcp > 0)
        {
            // Create TextPointer at dcp, and pointer at paragraph start to compare
            var startPosition =
                TextContainerHelper.GetTextPointerFromCP(_paraClient.Paragraph.StructuralCache.TextContainer, _cpPara,
                    LogicalDirection.Forward);
            var position = TextContainerHelper.GetTextPointerFromCP(_paraClient.Paragraph.StructuralCache.TextContainer,
                _cpPara + dcp, LogicalDirection.Forward);

            // Move backward until we find a position at the end of a text run, or reach start of TextContainer
            while (position.GetPointerContext(LogicalDirection.Backward) != TextPointerContext.Text &&
                   position.CompareTo(startPosition) != 0)
            {
                position.MoveByOffset(-1);
                nonTextLength++;
            }


            // Return text in run. If it is at start of TextContainer this will return an empty string
            var precedingTextString = position.GetTextInRun(LogicalDirection.Backward);
            precedingText = new CharacterBufferRange(precedingTextString, 0, precedingTextString.Length);

            var pointer = position.CreateStaticPointer();
            var element = pointer.Parent ?? _paraClient.Paragraph.Element;
            culture = DynamicPropertyReader.GetCultureInfo(element);
        }

        return new TextSpan<CultureSpecificCharacterBufferRange>(
            nonTextLength + precedingText.Length,
            new CultureSpecificCharacterBufferRange(culture, precedingText)
        );
    }

    internal override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int dcp)
    {
        return _cpPara + dcp;
    }


    internal void Format(FormattingContext ctx, int dcp, int width, int trackWidth, TextParagraphProperties lineProps,
        TextLineBreak textLineBreak)
    {
        // Set formatting context
        _formattingContext = ctx;
        _dcp = dcp;
        _host.Context = this;
        _wrappingWidth = TextDpi.FromTextDpi(width);
        _trackWidth = TextDpi.FromTextDpi(trackWidth);
        _mirror = lineProps.FlowDirection == FlowDirection.RightToLeft;
        _indent = lineProps.Indent;

        try
        {
            // Create line object
            if (ctx.LineFormatLengthTarget == -1)
                _line = _host.TextFormatter.FormatLine(_host, dcp, _wrappingWidth, lineProps, textLineBreak,
                    ctx.TextRunCache);
            else
                _line = _host.TextFormatter.RecreateLine(_host, dcp, ctx.LineFormatLengthTarget, _wrappingWidth,
                    lineProps, textLineBreak, ctx.TextRunCache);
            _runs = _line.GetTextRunSpans();
            Invariant.Assert(_runs != null, "Cannot retrieve runs collection.");

            // Submit inline objects (only in measure mode)
            if (_formattingContext.MeasureMode)
            {
                List<InlineObject> inlineObjects = new(1);
                var dcpRun = _dcp;
                // Enumerate through all runs in the current line and retrieve 
                // all inline objects.
                // If there are any figures / floaters, store this information for later use.
                foreach (var textSpan in _runs)
                {
                    var run = textSpan.Value;
                    if (run is InlineObjectRun)
                    {
                        inlineObjects.Add(new InlineObject(dcpRun, ((InlineObjectRun)run).UIElementIsland,
                            (TextParagraph)_paraClient.Paragraph));
                    }
                    else if (run is FloatingRun)
                    {
                        if (((FloatingRun)run).Figure)
                            _hasFigures = true;
                        else
                            _hasFloaters = true;
                    }

                    // Do not use TextRun.Length, because it gives total length of the run.
                    // So, if the run is broken between lines, it gives incorrect value.
                    // Use length of the TextSpan instead, which gives the correct length here.
                    dcpRun += textSpan.Length;
                }

                // Submit inline objects to the paragraph cache
                if (inlineObjects.Count == 0) inlineObjects = null;
                TextParagraph.SubmitInlineObjects(dcp, dcp + ActualLength, inlineObjects);
            }
        }
        finally
        {
            // Clear formatting context
            _host.Context = null;
        }
    }

    internal Size MeasureChild(InlineObjectRun inlineObject)
    {
        // Measure inline object only during measure pass. Otherwise
        // use cached data.
        Size desiredSize;
        if (_formattingContext.MeasureMode)
        {
            Debug.Assert(!double.IsNaN(_trackWidth), "Track width must be set for measure pass.");

            // Always measure at infinity for bottomless, consistent constraint.
            var pageHeight = _paraClient.Paragraph.StructuralCache.CurrentFormatContext.DocumentPageSize.Height;
            if (!_paraClient.Paragraph.StructuralCache.CurrentFormatContext.FinitePage)
                pageHeight = double.PositiveInfinity;

            desiredSize = inlineObject.UIElementIsland.DoLayout(new Size(_trackWidth, pageHeight), true, true);
        }
        else
        {
            desiredSize = inlineObject.UIElementIsland.Root.DesiredSize;
        }

        return desiredSize;
    }

    internal ContainerVisual CreateVisual()
    {
        LineVisual visual = new();

        // Set up the text source for rendering callback
        _host.Context = this;

        try
        {
            // Handle text trimming.
            var runs = _runs;
            var line = _line;
            if (_line.HasOverflowed && TextParagraph.Properties.TextTrimming != TextTrimming.None)
            {
                line = _line.Collapse(GetCollapsingProps(_wrappingWidth, TextParagraph.Properties));
                Invariant.Assert(line.HasCollapsed, "Line has not been collapsed");
                runs = line.GetTextRunSpans();
            }

            // Add visuals for all embedded elements.
            if (HasInlineObjects())
            {
                var visualChildren = visual.Children;

                // Get flow direction of the paragraph element.
                var paragraphElement = _paraClient.Paragraph.Element;
                var paragraphFlowDirection =
                    (FlowDirection)paragraphElement.GetValue(FrameworkElement.FlowDirectionProperty);

                // Before text rendering, add all visuals for inline objects.
                var dcpRun = _dcp;
                // Enumerate through all runs in the current line and connect visuals for all inline objects. 
                foreach (var textSpan in runs)
                {
                    var run = textSpan.Value;
                    if (run is InlineObjectRun inlineObject)
                    {
                        var rect = GetBoundsFromPosition(dcpRun, run.Length, out var flowDirection);
                        Debug.Assert(DoubleUtil.GreaterThanOrClose(rect.Width, 0), "Negative inline object's width.");

                        // Disconnect visual from its old parent, if necessary.
                        if (VisualTreeHelper.GetParent(inlineObject.UIElementIsland) is Visual currentParent)
                        {
                            var parent = currentParent as ContainerVisual;
                            Invariant.Assert(parent != null, "Parent should always derives from ContainerVisual.");
                            parent.Children.Remove(inlineObject.UIElementIsland);
                        }

                        if (!line.HasCollapsed ||
                            rect.Left + inlineObject.UIElementIsland.Root.DesiredSize.Width < line.Width)
                        {
                            // Check parent's FlowDirection to determine if mirroring is needed
                            if (inlineObject.UIElementIsland.Root is FrameworkElement)
                            {
                                var parent = ((FrameworkElement)inlineObject.UIElementIsland.Root).Parent;
                                var parentFlowDirection =
                                    (FlowDirection)parent.GetValue(FrameworkElement.FlowDirectionProperty);
                                PtsHelper.UpdateMirroringTransform(paragraphFlowDirection, parentFlowDirection,
                                    inlineObject.UIElementIsland, rect.Width);
                            }

                            visualChildren.Add(inlineObject.UIElementIsland);
                            inlineObject.UIElementIsland.Offset = new Vector(rect.Left, rect.Top);
                        }
                    }

                    // Do not use TextRun.Length, because it gives total length of the run.
                    // So, if the run is broken between lines, it gives incorrect value.
                    // Use length of the TextSpan instead, which gives the correct length here.
                    dcpRun += textSpan.Length;
                }
            }

            // Calculate shift in line offset to render trailing spaces or avoid clipping text
            var delta = TextDpi.FromTextDpi(CalculateUOffsetShift());
            var ctx = visual.Open();
            line.Draw(ctx, new Point(delta, 0), _mirror ? InvertAxes.Horizontal : InvertAxes.None);
            ctx.Close();

            visual.WidthIncludingTrailingWhitespace = line.WidthIncludingTrailingWhitespace - _indent;
        }
        finally
        {
            _host.Context = null; // clear the context
        }

        return visual;
    }

    internal Rect GetBoundsFromTextPosition(int textPosition, out FlowDirection flowDirection)
    {
        return GetBoundsFromPosition(textPosition, 1, out flowDirection);
    }

    internal List<Rect> GetRangeBounds(int cp, int cch, double xOffset, double yOffset)
    {
        List<Rect> rectangles = new();

        // Calculate shift in line offset to render trailing spaces or avoid clipping text
        var delta = TextDpi.FromTextDpi(CalculateUOffsetShift());
        var newUOffset = xOffset + delta;
        IList<TextBounds> textBounds;
        if (_line.HasOverflowed && TextParagraph.Properties.TextTrimming != TextTrimming.None)
        {
            // Verify that offset shift is 0 for this case. We should never shift offsets when ellipses are
            // rendered.
            Invariant.Assert(DoubleUtil.AreClose(delta, 0));
            var line = _line.Collapse(GetCollapsingProps(_wrappingWidth, TextParagraph.Properties));
            Invariant.Assert(line.HasCollapsed, "Line has not been collapsed");
            textBounds = line.GetTextBounds(cp, cch);
        }
        else
        {
            textBounds = _line.GetTextBounds(cp, cch);
        }

        Invariant.Assert(textBounds.Count > 0);

        for (var boundIndex = 0; boundIndex < textBounds.Count; boundIndex++)
        {
            var rect = textBounds[boundIndex].Rectangle;
            rect.X += newUOffset;
            rect.Y += yOffset;
            rectangles.Add(rect);
        }

        return rectangles;
    }

    internal TextLineBreak GetTextLineBreak()
    {
        if (_line == null) return null;

        return _line.GetTextLineBreak();
    }


    internal CharacterHit GetTextPositionFromDistance(int urDistance)
    {
        // Calculate shift in line offset to render trailing spaces or avoid clipping text
        var delta = CalculateUOffsetShift();
        if (_line.HasOverflowed && TextParagraph.Properties.TextTrimming != TextTrimming.None)
        {
            var line = _line.Collapse(GetCollapsingProps(_wrappingWidth, TextParagraph.Properties));
            Invariant.Assert(delta == 0);
            Invariant.Assert(line.HasCollapsed, "Line has not been collapsed");
            return line.GetCharacterHitFromDistance(TextDpi.FromTextDpi(urDistance));
        }

        return _line.GetCharacterHitFromDistance(TextDpi.FromTextDpi(urDistance - delta));
    }

    internal IInputElement InputHitTest(int urOffset)
    {
        DependencyObject element = null;
        TextPointer position;
        var type = TextPointerContext.None;
        CharacterHit charIndex;
        int cp, delta;

        // Calculate shift in line offset to render trailing spaces or avoid clipping text
        delta = CalculateUOffsetShift();
        if (_line.HasOverflowed && TextParagraph.Properties.TextTrimming != TextTrimming.None)
        {
            // We should not shift offset in this case
            Invariant.Assert(delta == 0);
            var line = _line.Collapse(GetCollapsingProps(_wrappingWidth, TextParagraph.Properties));
            Invariant.Assert(line.HasCollapsed, "Line has not been collapsed");

            // Get TextPointer from specified distance.
            charIndex = line.GetCharacterHitFromDistance(TextDpi.FromTextDpi(urOffset));
        }
        else
        {
            // Get TextPointer from specified distance.
            charIndex = _line.GetCharacterHitFromDistance(TextDpi.FromTextDpi(urOffset - delta));
        }

        cp = _paraClient.Paragraph.ParagraphStartCharacterPosition + charIndex.FirstCharacterIndex +
             charIndex.TrailingLength;
        position = TextContainerHelper.GetTextPointerFromCP(_paraClient.Paragraph.StructuralCache.TextContainer, cp,
            LogicalDirection.Forward) as TextPointer;

        if (position != null)
        {
            // If start of character, look forward. Otherwise, look backward.
            type = position.GetPointerContext(charIndex.TrailingLength == 0
                ? LogicalDirection.Forward
                : LogicalDirection.Backward);

            // Get element only for Text & Start/End element, for all other positions
            // return null (it means that the line owner has been hit).
            if (type is TextPointerContext.Text or TextPointerContext.ElementEnd)
                element = position.Parent;
            else if (type == TextPointerContext.ElementStart)
                element = position.GetAdjacentElementFromOuterPosition(LogicalDirection.Forward);
        }

        return element as IInputElement;
    }

    internal int GetEllipsesLength()
    {
        // There are no ellipses, if:
        // * there is no overflow in the line
        // * text trimming is turned off
        if (!_line.HasOverflowed) return 0;
        if (TextParagraph.Properties.TextTrimming == TextTrimming.None) return 0;

        // Create collapsed text line to get length of collapsed content.
        var collapsedLine = _line.Collapse(GetCollapsingProps(_wrappingWidth, TextParagraph.Properties));
        Invariant.Assert(collapsedLine.HasCollapsed, "Line has not been collapsed");
        var collapsedRanges = collapsedLine.GetTextCollapsedRanges();
        if (collapsedRanges != null)
        {
            Invariant.Assert(collapsedRanges.Count == 1, "Multiple collapsed ranges are not supported.");
            var collapsedRange = collapsedRanges[0];
            return collapsedRange.Length;
        }

        return 0;
    }

    internal void GetGlyphRuns(List<GlyphRun> glyphRuns, int dcpStart, int dcpEnd)
    {
        // NOTE: Following logic is only temporary workaround for lack
        //       of appropriate API that should be exposed by TextLine.

        var dcp = dcpStart - _dcp;
        var cch = dcpEnd - dcpStart;
        Debug.Assert(dcp >= 0 && dcp + cch <= _line.Length);

        var spans = _line.GetTextRunSpans();

        DrawingGroup drawing = new();
        var ctx = drawing.Open();

        // Calculate shift in line offset to render trailing spaces or avoid clipping text
        var delta = TextDpi.FromTextDpi(CalculateUOffsetShift());

        _line.Draw(ctx, new Point(delta, 0), InvertAxes.None);
        ctx.Close();

        // Copy glyph runs into separate array (for backward navigation).
        // And count number of chracters in the glyph runs collection.
        var cchGlyphRuns = 0;
        List<GlyphRun> glyphRunsCollection = new(4);

        AddGlyphRunRecursive(drawing, glyphRunsCollection, ref cchGlyphRuns);

        Debug.Assert(cchGlyphRuns > 0 && glyphRunsCollection.Count > 0);
        // Count number of characters in text runs.
        var cchTextSpans = 0;
        foreach (var textSpan in spans)
            if (textSpan.Value is TextCharacters)
                cchTextSpans += textSpan.Length;

        // If number of characters in glyph runs is greater than number of characters
        // in text runs, it means that there is bullet at the beginning of the line
        // or hyphen at the end of the line.
        // For now hyphen case is ignored.
        // Remove those glyph runs from our colleciton.
        while (cchGlyphRuns > cchTextSpans)
        {
            var glyphRun = glyphRunsCollection[0];
            cchGlyphRuns -= glyphRun.Characters == null ? 0 : glyphRun.Characters.Count;
            glyphRunsCollection.RemoveAt(0);
        }

        var curDcp = 0;
        var runIndex = 0;
        foreach (var span in spans)
        {
            if (span.Value is TextCharacters)
            {
                var cchRunsInSpan = 0;
                while (cchRunsInSpan < span.Length)
                {
                    Invariant.Assert(runIndex < glyphRunsCollection.Count);
                    var run = glyphRunsCollection[runIndex];
                    var characterCount = run.Characters == null ? 0 : run.Characters.Count;
                    if (dcp < curDcp + characterCount && dcp + cch > curDcp) glyphRuns.Add(run);
                    cchRunsInSpan += characterCount;
                    ++runIndex;
                }

                Invariant.Assert(cchRunsInSpan == span.Length);

                // No need to continue, if dcpEnd has been reached.
                if (dcp + cch <= curDcp + span.Length)
                    break;
            }

            curDcp += span.Length;
        }
    }

    internal CharacterHit GetNextCaretCharacterHit(CharacterHit index)
    {
        return _line.GetNextCaretCharacterHit(index);
    }

    internal CharacterHit GetPreviousCaretCharacterHit(CharacterHit index)
    {
        return _line.GetPreviousCaretCharacterHit(index);
    }

    internal CharacterHit GetBackspaceCaretCharacterHit(CharacterHit index)
    {
        return _line.GetBackspaceCaretCharacterHit(index);
    }

    internal bool IsAtCaretCharacterHit(CharacterHit charHit)
    {
        return _line.IsAtCaretCharacterHit(charHit, _dcp);
    }


    private bool HasInlineObjects()
    {
        var hasInlineObjects = false;

        foreach (var textSpan in _runs)
            if (textSpan.Value is InlineObjectRun)
            {
                hasInlineObjects = true;
                break;
            }

        return hasInlineObjects;
    }

    private Rect GetBoundsFromPosition(int cp, int cch, out FlowDirection flowDirection)
    {
        Rect rect;
        // Calculate shift in line offset to render trailing spaces or avoid clipping text
        var delta = TextDpi.FromTextDpi(CalculateUOffsetShift());
        IList<TextBounds> textBounds;

        if (_line.HasOverflowed && TextParagraph.Properties.TextTrimming != TextTrimming.None)
        {
            // We should not shift offset in this case
            Invariant.Assert(DoubleUtil.AreClose(delta, 0));
            var line = _line.Collapse(GetCollapsingProps(_wrappingWidth, TextParagraph.Properties));
            Invariant.Assert(line.HasCollapsed, "Line has not been collapsed");
            textBounds = line.GetTextBounds(cp, cch);
        }
        else
        {
            textBounds = _line.GetTextBounds(cp, cch);
        }

        Invariant.Assert(textBounds != null && textBounds.Count == 1,
            "Expecting exactly one TextBounds for a single text position.");
        var runBounds = textBounds[0].TextRunBounds;
        if (runBounds != null)
        {
            Debug.Assert(runBounds.Count == 1, "Expecting exactly one TextRunBounds for a single text position.");
            rect = runBounds[0].Rectangle;
        }
        else
        {
            rect = textBounds[0].Rectangle;
        }

        flowDirection = textBounds[0].FlowDirection;
        rect.X += delta;
        return rect;
    }

    private TextCollapsingProperties GetCollapsingProps(double wrappingWidth, LineProperties paraProperties)
    {
        Invariant.Assert(paraProperties.TextTrimming != TextTrimming.None, "Text trimming must be enabled.");
        TextCollapsingProperties collapsingProps;
        if (paraProperties.TextTrimming == TextTrimming.CharacterEllipsis)
            collapsingProps = new TextTrailingCharacterEllipsis(wrappingWidth, paraProperties.DefaultTextRunProperties);
        else
            collapsingProps = new TextTrailingWordEllipsis(wrappingWidth, paraProperties.DefaultTextRunProperties);

        return collapsingProps;
    }

    private static void AddGlyphRunRecursive(Drawing drawing, List<GlyphRun> glyphRunsCollection, ref int cchGlyphRuns)
    {
        if (drawing is DrawingGroup group)
        {
            foreach (var child in group.Children) AddGlyphRunRecursive(child, glyphRunsCollection, ref cchGlyphRuns);
        }
        else
        {
            if (drawing is GlyphRunDrawing glyphRunDrawing)
            {
                // Add a glyph run
                var glyphRun = glyphRunDrawing.GlyphRun;
                if (glyphRun != null)
                {
                    cchGlyphRuns += glyphRun.Characters == null ? 0 : glyphRun.Characters.Count;
                    glyphRunsCollection.Add(glyphRun);
                }
            }
        }
    }

    internal int CalculateUOffsetShift()
    {
        int width;
        var trailingSpacesDelta = 0;

        // Calculate amount by which to to move line back if trailing spaces are rendered
        if (IsUOffsetAdjusted)
        {
            width = TextDpi.ToTextDpi(_line.WidthIncludingTrailingWhitespace);
            trailingSpacesDelta = TextDpi.ToTextDpi(_line.Width) - width;
            Invariant.Assert(trailingSpacesDelta <= 0);
        }
        else
        {
            width = TextDpi.ToTextDpi(_line.Width);
            trailingSpacesDelta = 0;
        }

        // Calculate amount to shift line forward in case we are clipping the front of the line. 
        // If line is showing ellipsis do not perform this check since we should not be clipping the front
        // of the line anyway
        var widthDelta = 0;
        if ((_textAlignment == TextAlignment.Center || _textAlignment == TextAlignment.Right) && !ShowEllipses)
        {
            if (width > TextDpi.ToTextDpi(_wrappingWidth))
                widthDelta = width - TextDpi.ToTextDpi(_wrappingWidth);
            else
                widthDelta = 0;
        }

        int totalShift;
        if (_textAlignment == TextAlignment.Center)
            // Divide shift by two to center line
            totalShift = (widthDelta + trailingSpacesDelta) / 2;
        else
            totalShift = widthDelta + trailingSpacesDelta;
        return totalShift;
    }


    internal class FormattingContext
    {
        internal bool ClearOnLeft;
        internal bool ClearOnRight;
        internal int LineFormatLengthTarget;
        internal bool MeasureMode;

        internal TextRunCache TextRunCache;

        internal FormattingContext(bool measureMode, bool clearOnLeft, bool clearOnRight, TextRunCache textRunCache)
        {
            MeasureMode = measureMode;
            ClearOnLeft = clearOnLeft;
            ClearOnRight = clearOnRight;
            TextRunCache = textRunCache;
            LineFormatLengthTarget = -1;
        }
    }
}