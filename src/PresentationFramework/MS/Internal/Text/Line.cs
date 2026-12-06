// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: Text line formatter.
//


using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;

namespace MS.Internal.Text;

internal abstract class Line : TextSource, IDisposable
{
    protected static int _syntheticCharacterLength = 1;

    protected int _dcp;

    protected TextLine _line;

    protected bool _mirror;


    protected TextBlock _owner;

    protected bool _showParagraphEllipsis;

    protected TextAlignment _textAlignment;

    protected double _wrappingWidth;


    internal Line(TextBlock owner)
    {
        _owner = owner;
        _textAlignment = owner.TextAlignment;
        _showParagraphEllipsis = false;
        _wrappingWidth = _owner.RenderSize.Width;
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

    internal double Start
    {
        get
        {
            if (IsXOffsetAdjusted) return _line.Start + CalculateXOffsetShift();

            return _line.Start;
        }
    }

    internal double Height => _line.Height;

    internal double BaselineOffset => _line.Baseline;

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

    internal int Length => _line.Length - (EndOfParagraph ? _syntheticCharacterLength : 0);

    internal int ContentLength => _line.Length - _line.NewlineLength;


    protected bool ShowEllipsis
    {
        get
        {
            if (_owner.ParagraphProperties.TextTrimming == TextTrimming.None) return false;
            if (_line.HasOverflowed || _showParagraphEllipsis) return true;
            return false;
        }
    }

    protected bool HasLineBreak => _line.NewlineLength > 0;

    protected bool IsXOffsetAdjusted =>
        (_textAlignment == TextAlignment.Right || _textAlignment == TextAlignment.Center) && IsWidthAdjusted;

    protected bool IsWidthAdjusted
    {
        get
        {
            var adjusted = false;

            // Trailing spaces rendered only around hard breaks
            if (HasLineBreak || EndOfParagraph)
                // Lines with ellipsis are not shifted because ellipsis would not appear after trailing spaces
                if (!ShowEllipsis)
                    adjusted = true;

            return adjusted;
        }
    }


    public void Dispose()
    {
        // Dispose text line
        _line?.Dispose();
        _line = null;
        GC.SuppressFinalize(this);
    }

    internal void Format(int dcp, double width, TextParagraphProperties lineProperties, TextLineBreak textLineBreak,
        TextRunCache textRunCache, bool showParagraphEllipsis)
    {
#if TEXTPANELLAYOUTDEBUG
        TextPanelDebug.IncrementCounter("Line.Format", TextPanelDebug.Category.TextView);
#endif
        _mirror = lineProperties.FlowDirection == FlowDirection.RightToLeft;
        _dcp = dcp;
        _showParagraphEllipsis = showParagraphEllipsis;
        _wrappingWidth = width;
        _line = _owner.TextFormatter.FormatLine(this, dcp, width, lineProperties, textLineBreak, textRunCache);
    }

    internal virtual void Arrange(VisualCollection vc, Vector lineOffset)
    {
    }

    internal void Render(DrawingContext ctx, Point lineOffset)
    {
        Debug.Assert(_line != null, "Rendering line that has not been measured yet.");

        // Handle text trimming.
        var line = _line;
        if (_line.HasOverflowed && _owner.ParagraphProperties.TextTrimming != TextTrimming.None)
        {
            line = _line.Collapse(GetCollapsingProps(_wrappingWidth, _owner.ParagraphProperties));
            Debug.Assert(line.HasCollapsed, "Line has not been collapsed");
        }

        var delta = CalculateXOffsetShift();
        line.Draw(ctx, new Point(lineOffset.X + delta, lineOffset.Y),
            _mirror ? InvertAxes.Horizontal : InvertAxes.None);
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

        IList<TextBounds> textBounds;
        if (_line.HasOverflowed && _owner.ParagraphProperties.TextTrimming != TextTrimming.None)
        {
            // We should not shift offset in this case
            Invariant.Assert(DoubleUtil.AreClose(delta, 0));
            var line = _line.Collapse(GetCollapsingProps(_wrappingWidth, _owner.ParagraphProperties));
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
        if (_line.HasOverflowed && _owner.ParagraphProperties.TextTrimming != TextTrimming.None)
        {
            var line = _line.Collapse(GetCollapsingProps(_wrappingWidth, _owner.ParagraphProperties));
            Invariant.Assert(DoubleUtil.AreClose(delta, 0));
            Invariant.Assert(line.HasCollapsed, "Line has not been collapsed");
            return line.GetCharacterHitFromDistance(distance);
        }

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

    internal virtual bool HasInlineObjects()
    {
        return false;
    }

    internal virtual IInputElement InputHitTest(double offset)
    {
        return null;
    }

    internal TextLineBreak GetTextLineBreak()
    {
        if (_line == null) return null;

        return _line.GetTextLineBreak();
    }

    internal int GetEllipsesLength()
    {
        // There are no ellipses, if:
        // * there is no overflow in the line
        // * text trimming is turned off
        if (!_line.HasOverflowed) return 0;
        if (_owner.ParagraphProperties.TextTrimming == TextTrimming.None) return 0;

        // Create collapsed text line to get length of collapsed content.
        var collapsedLine = _line.Collapse(GetCollapsingProps(_wrappingWidth, _owner.ParagraphProperties));
        Debug.Assert(collapsedLine.HasCollapsed, "Line has not been collapsed");
        var collapsedRanges = collapsedLine.GetTextCollapsedRanges();
        if (collapsedRanges != null)
        {
            Debug.Assert(collapsedRanges.Count == 1, "Multiple collapsed ranges are not supported.");
            var collapsedRange = collapsedRanges[0];
            return collapsedRange.Length;
        }

        return 0;
    }


    internal double GetCollapsedWidth()
    {
        // There are no ellipses, if:
        // * there is no overflow in the line
        // * text trimming is turned off
        if (!_line.HasOverflowed) return Width;
        if (_owner.ParagraphProperties.TextTrimming == TextTrimming.None) return Width;

        // Create collapsed text line to get length of collapsed content.
        var collapsedLine = _line.Collapse(GetCollapsingProps(_wrappingWidth, _owner.ParagraphProperties));
        Debug.Assert(collapsedLine.HasCollapsed, "Line has not been collapsed");

        return collapsedLine.Width;
    }


    protected Rect GetBoundsFromPosition(int cp, int cch, out FlowDirection flowDirection)
    {
        Rect rect;

        // Adjust x offset for trailing spaces
        var delta = CalculateXOffsetShift();
        IList<TextBounds> textBounds;
        if (_line.HasOverflowed && _owner.ParagraphProperties.TextTrimming != TextTrimming.None)
        {
            // We should not shift offset in this case
            Invariant.Assert(DoubleUtil.AreClose(delta, 0));
            var line = _line.Collapse(GetCollapsingProps(_wrappingWidth, _owner.ParagraphProperties));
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

        rect.X += delta;
        flowDirection = textBounds[0].FlowDirection;
        return rect;
    }

    protected TextCollapsingProperties GetCollapsingProps(double wrappingWidth, LineProperties paraProperties)
    {
        Debug.Assert(paraProperties.TextTrimming != TextTrimming.None, "Text trimming must be enabled.");
        TextCollapsingProperties collapsingProps;
        if (paraProperties.TextTrimming == TextTrimming.CharacterEllipsis)
            collapsingProps = new TextTrailingCharacterEllipsis(wrappingWidth, paraProperties.DefaultTextRunProperties);
        else
            collapsingProps = new TextTrailingWordEllipsis(wrappingWidth, paraProperties.DefaultTextRunProperties);

        return collapsingProps;
    }

    protected double CalculateXOffsetShift()
    {
        // Assert that textblock autosize is working correctly and that moving the offset back
        // will not result in the front of the line being taken off rendered area
        if (IsXOffsetAdjusted)
        {
            if (_textAlignment == TextAlignment.Center)
                // Return trailing spaces length divided by two so line remains centered
                return (_line.Width - _line.WidthIncludingTrailingWhitespace) / 2;

            return _line.Width - _line.WidthIncludingTrailingWhitespace;
        }

        return 0.0;
    }
}