// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: TextLine wrapper used by TextBoxView.
//

using System.Globalization;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;
using MS.Internal;
using MS.Internal.Text;

namespace System.Windows.Controls;

internal class TextBoxLine : TextSource, IDisposable
{
    private const int _syntheticCharacterLength = 1;


    private readonly TextBoxView _owner;

    private int _dcp;

    private TextLine _line;

    private LineProperties _lineProperties;

    private double _paragraphWidth;

    private TextProperties _spellerErrorProperties;


    internal TextBoxLine(TextBoxView owner)
    {
        _owner = owner;
        PixelsPerDip = _owner.GetDpi().PixelsPerDip;
    }


    internal double Width
    {
        get
        {
            if (IsWidthAdjusted)
                // Trailing spaces add to width
                return _line.WidthIncludingTrailingWhitespace;

            return _line.Width;
        }
    }

    internal double Height => _line.Height;

    internal bool EndOfParagraph
    {
        get
        {
            // If there are no Newline characters, it is not the end of paragraph.
            if (_line.NewlineLength == 0) return false;
            // Since there are Newline characters in the line, do more expensive and
            // accurate check.
            var runs = _line.GetTextRunSpans();
            return runs[runs.Count - 1].Value is TextEndOfParagraph;
        }
    }

    internal int Length => _line.Length - (EndOfParagraph ? 1 : 0);

    internal int ContentLength => _line.Length - _line.NewlineLength;

    internal bool HasLineBreak => _line.NewlineLength > 0;


    private bool IsXOffsetAdjusted =>
        (_lineProperties.TextAlignmentInternal == TextAlignment.Right ||
         _lineProperties.TextAlignmentInternal == TextAlignment.Center) && IsWidthAdjusted;

    private bool IsWidthAdjusted =>
        // Trailing spaces rendered only around hard breaks
        HasLineBreak || EndOfParagraph;


    public void Dispose()
    {
        // Dispose text line
        _line?.Dispose();
        _line = null;
        GC.SuppressFinalize(this);
    }

    public override TextRun GetTextRun(int dcp)
    {
        TextRun run = null;
        var position = _owner.Host.TextContainer.CreateStaticPointerAtOffset(dcp);

        switch (position.GetPointerContext(LogicalDirection.Forward))
        {
            case TextPointerContext.Text:
                run = HandleText(position);
                break;

            case TextPointerContext.None:
                run = new TextEndOfParagraph(_syntheticCharacterLength);
                break;

            case TextPointerContext.ElementStart:
            case TextPointerContext.ElementEnd:
            case TextPointerContext.EmbeddedElement:
            default:
                Invariant.Assert(false, "Unsupported position type.");
                break;
        }

        Invariant.Assert(run != null, "TextRun has not been created.");
        Invariant.Assert(run.Length > 0, "TextRun has to have positive length.");
        run.Properties?.PixelsPerDip = PixelsPerDip;

        return run;
    }

    public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int dcp)
    {
        var precedingText = CharacterBufferRange.Empty;
        CultureInfo culture = null;

        if (dcp > 0)
        {
            // Create TextPointer at dcp 
            var position = _owner.Host.TextContainer.CreatePointerAtOffset(dcp, LogicalDirection.Backward);

            // Return text in run. If it is at start of TextContainer this will return an empty string.
            // Typically the caller requires just the preceding character.  Worst case is the entire
            // preceding sentence, which we approximate with a 128 char limit.
            var runLength = Math.Min(128, position.GetTextRunLength(LogicalDirection.Backward));
            var text = new char[runLength];
            position.GetTextInRun(LogicalDirection.Backward, text, 0, runLength);

            precedingText = new CharacterBufferRange(text, 0, runLength);
            culture = DynamicPropertyReader.GetCultureInfo((Control)_owner.Host);
        }

        return new TextSpan<CultureSpecificCharacterBufferRange>(
            precedingText.Length, new CultureSpecificCharacterBufferRange(culture, precedingText));
    }

    public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex)
    {
        return textSourceCharacterIndex;
    }


    internal void Format(int dcp, double formatWidth, double paragraphWidth, LineProperties lineProperties,
        TextRunCache textRunCache, TextFormatter formatter)
    {
        _lineProperties = lineProperties;
        _dcp = dcp;
        _paragraphWidth = paragraphWidth;

        // We must ignore TextAlignment here since formatWidth does not
        // necessarilly equal paragraphWidth.  We'll adjust on later calls.
        lineProperties.IgnoreTextAlignment = lineProperties.TextAlignment != TextAlignment.Justify;
        try
        {
            _line = formatter.FormatLine(this, dcp, formatWidth, lineProperties, null, textRunCache);
        }
        finally
        {
            lineProperties.IgnoreTextAlignment = false;
        }
    }

    internal TextBoxLineDrawingVisual CreateVisual(Geometry selectionGeometry)
    {
        TextBoxLineDrawingVisual visual = new();

        // Calculate shift in line offset to render trailing spaces or avoid clipping text.
        var delta = CalculateXOffsetShift();
        var ctx = visual.RenderOpen();

        if (selectionGeometry != null)
        {
            var uiScope = _owner?.Host?.TextContainer?.TextSelection?.TextEditor?.UiScope;

            if (uiScope != null)
                if (uiScope.GetValue(TextBoxBase.SelectionBrushProperty) is Brush selectionBrush)
                {
                    var selectionBrushOpacity = (double)uiScope.GetValue(TextBoxBase.SelectionOpacityProperty);

                    ctx.PushOpacity(selectionBrushOpacity);

                    // We use a Pen created from the brush used for the selection with a default thickness.
                    // This fixes issues where the geometries for the independent selection do not overlap
                    // and gaps can be seen to the background of the control between selection geometries.
                    ctx.DrawGeometry(selectionBrush, new Pen { Brush = selectionBrush }, selectionGeometry);

                    ctx.Pop();
                }
        }

        _line.Draw(ctx, new Point(delta, 0),
            _lineProperties.FlowDirection == FlowDirection.RightToLeft ? InvertAxes.Horizontal : InvertAxes.None);
        ctx.Close();

        return visual;
    }

    internal Rect GetBoundsFromTextPosition(int characterIndex, out FlowDirection flowDirection)
    {
        return GetBoundsFromPosition(characterIndex, 1, out flowDirection);
    }

    internal List<Rect> GetRangeBounds(int cp, int cch, double xOffset, double yOffset)
    {
        List<Rect> rectangles = new();

        // Adjust x offset for trailing spaces
        var delta = CalculateXOffsetShift();
        var adjustedXOffset = xOffset + delta;

        var textBounds = _line.GetTextBounds(cp, cch);
        Invariant.Assert(textBounds.Count > 0);

        for (var boundIndex = 0; boundIndex < textBounds.Count; boundIndex++)
        {
            var rect = textBounds[boundIndex].Rectangle;
            rect.X += adjustedXOffset;
            rect.Y += yOffset;
            rectangles.Add(rect);
        }

        return rectangles;
    }

    internal CharacterHit GetTextPositionFromDistance(double distance)
    {
        // Adjust distance to account for a line shift due to rendering of trailing spaces
        var delta = CalculateXOffsetShift();
        return _line.GetCharacterHitFromDistance(distance - delta);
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


    private TextRun HandleText(StaticTextPointer position)
    {
        // Calculate the end of the run by finding either:
        //      a) the next intersection of highlight ranges, or
        //      b) the natural end of this textrun
        var endOfRunPosition =
            _owner.Host.TextContainer.Highlights.GetNextPropertyChangePosition(position, LogicalDirection.Forward);

        // Clamp the text run at an arbitrary limit, so we don't make
        // an unbounded allocation.
        if (position.GetOffsetToPosition(endOfRunPosition) > 4096) endOfRunPosition = position.CreatePointer(4096);

        var highlights = position.TextContainer.Highlights;

        // Factor in any speller error squiggles on the run.
        var highlightDecorations =
            highlights.GetHighlightValue(position, LogicalDirection.Forward, typeof(SpellerHighlightLayer)) as
                TextDecorationCollection;

        var properties = _lineProperties.DefaultTextRunProperties;

        if (highlightDecorations != null)
        {
            _spellerErrorProperties ??= new TextProperties((TextProperties)properties, highlightDecorations);
            properties = _spellerErrorProperties;
        }

        var textEditor = position.TextContainer.TextSelection?.TextEditor;


        // Apply selection highlighting if needed
        if (textEditor?.TextView?.RendersOwnSelection == true
            && highlights.GetHighlightValue(position, LogicalDirection.Forward, typeof(TextSelection)) !=
            DependencyProperty.UnsetValue)
        {
            // We need to create a new TextProperties instance here since we are going to change the Foreground and Background.
            var selectionProps = new TextProperties((TextProperties)properties, highlightDecorations);

            // The UiScope that owns this line should be the source for text/highlight properties
            var uiScope = textEditor?.UiScope;

            if (uiScope != null)
            {
                // Background should not be drawn since the selection is drawn below us
                selectionProps.SetBackgroundBrush(null);


                if (uiScope.GetValue(TextBoxBase.SelectionTextBrushProperty) is Brush selectionTextBrush)
                    selectionProps.SetForegroundBrush(selectionTextBrush);
            }

            properties = selectionProps;
        }

        // Get character buffer for the text run.
        var textBuffer = new char[position.GetOffsetToPosition(endOfRunPosition)];

        // Copy characters from text run into buffer. Since we are dealing with plain text content, 
        // we expect to get all the characters from position to endOfRunPosition.
        var charactersCopied = position.GetTextInRun(LogicalDirection.Forward, textBuffer, 0, textBuffer.Length);
        Invariant.Assert(charactersCopied == textBuffer.Length);

        // Create text run, using characters copied as length
        return new TextCharacters(textBuffer, 0, charactersCopied, properties);
    }

    private Rect GetBoundsFromPosition(int cp, int cch, out FlowDirection flowDirection)
    {
        Rect rect;

        // Adjust x offset for trailing spaces
        var delta = CalculateXOffsetShift();
        var textBounds = _line.GetTextBounds(cp, cch);
        Invariant.Assert(textBounds != null && textBounds.Count == 1,
            "Expecting exactly one TextBounds for a single text position.");

        var runBounds = textBounds[0].TextRunBounds;
        if (runBounds != null)
        {
            Invariant.Assert(runBounds.Count == 1, "Expecting exactly one TextRunBounds for a single text position.");
            rect = runBounds[0].Rectangle;
        }
        else
        {
            rect = textBounds[0].Rectangle;
        }

        rect.X += delta;
        flowDirection = textBounds[0].FlowDirection;
        return rect;
    }

    private double CalculateXOffsetShift()
    {
        double xOffset = 0;

        if (_lineProperties.TextAlignmentInternal == TextAlignment.Right)
            xOffset = _paragraphWidth - _line.Width;
        else if (_lineProperties.TextAlignmentInternal == TextAlignment.Center)
            xOffset = (_paragraphWidth - _line.Width) / 2;

        if (IsXOffsetAdjusted)
        {
            if (_lineProperties.TextAlignmentInternal == TextAlignment.Center)
                // Return trailing spaces length divided by two so line remains centered.
                xOffset += (_line.Width - _line.WidthIncludingTrailingWhitespace) / 2;
            else
                xOffset += _line.Width - _line.WidthIncludingTrailingWhitespace;
        }

        return xOffset;
    }
}