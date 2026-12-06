// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
// Description: TextView implementation for TextBlock. 
//

using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace MS.Internal.Documents;

internal class TextParagraphView : TextViewBase
{
    private readonly TextBlock _owner;

    private readonly ITextContainer _textContainer;

    private ReadOnlyCollection<LineResult> _lines;


    internal TextParagraphView(TextBlock owner, ITextContainer textContainer)
    {
        _owner = owner;
        _textContainer = textContainer;
    }


    internal override UIElement RenderScope => _owner;

    internal override ITextContainer TextContainer => _textContainer;

    internal override bool IsValid => _owner.IsLayoutDataValid;

    internal override ReadOnlyCollection<TextSegment> TextSegments
    {
        get
        {
            List<TextSegment> segments = new(1);
            segments.Add(new TextSegment(_textContainer.Start, _textContainer.End, true));
            return new ReadOnlyCollection<TextSegment>(segments);
        }
    }

    internal ReadOnlyCollection<LineResult> Lines
    {
        get
        {
            _lines ??= _owner.GetLineResults();
            return _lines;
        }
    }


    internal override ITextPointer GetTextPositionFromPoint(Point point, bool snapToText)
    {
        ITextPointer position;

        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);

        // Retrieve position from line array.
        position = GetTextPositionFromPoint(Lines, point, snapToText);

        Invariant.Assert(position == null || position.HasValidLayout);
        return position;
    }

    internal override Rect GetRawRectangleFromTextPosition(ITextPointer position, out Transform transform)
    {
        // Set transform to identity
        transform = Transform.Identity;

        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);
        ArgumentNullException.ThrowIfNull(position);
        ValidationHelper.VerifyPosition(_textContainer, position, nameof(position));

        return _owner.GetRectangleFromTextPosition(position);
    }

    internal override Geometry GetTightBoundingGeometryFromTextPositions(ITextPointer startPosition,
        ITextPointer endPosition)
    {
#if TEXTPANELLAYOUTDEBUG
        TextPanelDebug.StartTimer("TextView.GetTightBoundingGeometryFromTextPositions", TextPanelDebug.Category.TextView);
#endif
        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);
        ArgumentNullException.ThrowIfNull(startPosition);
        ArgumentNullException.ThrowIfNull(endPosition);
        ValidationHelper.VerifyPosition(_textContainer, startPosition, nameof(startPosition));
        ValidationHelper.VerifyDirection(startPosition.LogicalDirection, "startPosition.LogicalDirection");
        ValidationHelper.VerifyPosition(_textContainer, endPosition, nameof(endPosition));

        var geometry = _owner.GetTightBoundingGeometryFromTextPositions(startPosition, endPosition);
#if TEXTPANELLAYOUTDEBUG
        TextPanelDebug.StopTimer("TextView.GetTightBoundingGeometryFromTextPositions", TextPanelDebug.Category.TextView);
#endif
        return geometry;
    }

    internal override ITextPointer GetPositionAtNextLine(ITextPointer position, double suggestedX, int count,
        out double newSuggestedX, out int linesMoved)
    {
        ITextPointer positionOut;

        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);
        ArgumentNullException.ThrowIfNull(position);
        ValidationHelper.VerifyPosition(_textContainer, position, nameof(position));

        // TextBlock element does not support columns, hence suggestedX does not change
        // with line movement.
        // Initialy set linesMoved to 0;
        newSuggestedX = suggestedX;
        linesMoved = 0;

        if (count == 0) return position;

        var lines = Lines;
        Debug.Assert(lines != null && lines.Count > 0);

        // Get index of the line that contains position.
        var lineIndex = GetLineFromPosition(lines, position);
        if (!(lineIndex >= 0 && lineIndex < lines.Count))
        {
            Debug.Assert(false);
            throw new ArgumentOutOfRangeException(nameof(position));
        }

        // Advance line index by count.
        var oldLineIndex = lineIndex;
        lineIndex = Math.Max(0, lineIndex + count);
        lineIndex = Math.Min(lines.Count - 1, lineIndex);
        linesMoved = lineIndex - oldLineIndex;

        // Get position at suggested X. 
        // If line has not been moved, return the same position. 
        // If suggested X is not provided, use the first position in the line.
        if (linesMoved == 0)
            positionOut = position;
        else if (!double.IsNaN(suggestedX))
            positionOut = lines[lineIndex].GetTextPositionFromDistance(suggestedX);
        else
            positionOut = lines[lineIndex].StartPosition.CreatePointer(LogicalDirection.Forward);

        Invariant.Assert(positionOut == null || positionOut.HasValidLayout);
        return positionOut;
    }

    internal override bool IsAtCaretUnitBoundary(ITextPointer position)
    {
        // Verify valid layout, position and direction
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);
        ValidationHelper.VerifyPosition(_textContainer, position, nameof(position));

        // No special cases for this, the only special case is handled in TextBlock
        var lineIndex = GetLineFromPosition(Lines, position);
        var dcp = Lines[lineIndex].StartPositionCP;

        return _owner.IsAtCaretUnitBoundary(position, dcp, lineIndex);
    }

    internal override ITextPointer GetNextCaretUnitPosition(ITextPointer position, LogicalDirection direction)
    {
        // Verify valid layout, position and direction
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);
        ValidationHelper.VerifyPosition(_textContainer, position, nameof(position));

        // Get line index for position, and offset 
        var lineIndex = GetLineFromPosition(Lines, position);
        var dcp = Lines[lineIndex].StartPositionCP;

        var positionOut = _owner.GetNextCaretUnitPosition(position, direction, dcp, lineIndex);

        Invariant.Assert(positionOut == null || positionOut.HasValidLayout);

        return positionOut;
    }

    internal override ITextPointer GetBackspaceCaretUnitPosition(ITextPointer position)
    {
        // Verify valid layout, position and direction
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);
        ValidationHelper.VerifyPosition(_textContainer, position, nameof(position));

        // Get line index for position, and offset 
        var lineIndex = GetLineFromPosition(Lines, position);
        var dcp = Lines[lineIndex].StartPositionCP;

        var positionOut = _owner.GetBackspaceCaretUnitPosition(position, dcp, lineIndex);

        Invariant.Assert(positionOut == null || positionOut.HasValidLayout);

        return positionOut;
    }

    internal override TextSegment GetLineRange(ITextPointer position)
    {
        ReadOnlyCollection<LineResult> lines;
        int lineIndex;

        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);
        ArgumentNullException.ThrowIfNull(position);
        ValidationHelper.VerifyPosition(_textContainer, position, nameof(position));

        lines = Lines;
        Debug.Assert(lines != null && lines.Count > 0);

        // Get index of the line that contains position.
        lineIndex = GetLineFromPosition(lines, position);
        Debug.Assert(lineIndex >= 0 && lineIndex < lines.Count);

        return new TextSegment(lines[lineIndex].StartPosition, lines[lineIndex].GetContentEndPosition(), true);
    }

    internal override bool Contains(ITextPointer position)
    {
        // Verify that layout information is valid. Cannot continue if not valid.
        ArgumentNullException.ThrowIfNull(position);
        ValidationHelper.VerifyPosition(_textContainer, position, nameof(position));
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);

        // TextParagraphView has a single view that covers all its contents,
        // and there is no background layou mechanism for TextParagraphView,
        // so all positions considered contained in it.
        return true;
    }

    internal override bool Validate()
    {
        _owner.UpdateLayout();
        return IsValid;
    }

    internal static ITextPointer GetTextPositionFromPoint(ReadOnlyCollection<LineResult> lines, Point point,
        bool snapToText)
    {
        int lineIndex;
        ITextPointer orientedPosition;

        Debug.Assert(lines != null && lines.Count > 0, "Line array is empty.");

        // Figure out which line is the closest to the input pixel position.
        lineIndex = GetLineFromPoint(lines, point, snapToText);
        Debug.Assert(lineIndex < lines.Count);

        // If no line is hit, return null oriented text position.
        // Otherwise hittest line content.
        if (lineIndex < 0)
            orientedPosition = null;
        else
            // Get position from distance.
            orientedPosition = lines[lineIndex].GetTextPositionFromDistance(point.X);

        return orientedPosition;
    }

    internal static int GetLineFromPosition(ReadOnlyCollection<LineResult> lines, ITextPointer position)
    {
        var lineIndex = -1;
        var indexStart = 0;
        var indexEnd = lines.Count - 1;

        // Needs to be calculated this way (and not from start of text tree) 
        // to ensure we're comparing the right dcps (cell boundaries reset cps from results)
        var dcp = lines[0].StartPosition.GetOffsetToPosition(position) + lines[0].StartPositionCP;

        // Check if the position is within line array range. If not, return closest line.
        if (dcp < lines[0].StartPositionCP ||
            dcp > lines[^1].EndPositionCP)
            return dcp < lines[0].StartPositionCP ? 0 : lines.Count - 1;

        // Search for line that contains specified position.
        // Use binary search.
        lineIndex = 0;
        while (indexStart < indexEnd)
        {
            // Get index of the next line for the search process.
            if (indexEnd - indexStart < 2)
                lineIndex = lineIndex == indexStart ? indexEnd : indexStart;
            else
                lineIndex = indexStart + (indexEnd - indexStart) / 2;
            // Check if the line is found and reduce searching range if necessary.
            if (dcp < lines[lineIndex].StartPositionCP)
            {
                indexEnd = lineIndex;
            }
            else if (dcp > lines[lineIndex].EndPositionCP)
            {
                indexStart = lineIndex;
            }
            else
            {
                if (dcp == lines[lineIndex].EndPositionCP)
                {
                    if (position.LogicalDirection == LogicalDirection.Forward && lineIndex != lines.Count - 1)
                        ++lineIndex;
                }
                else if (dcp == lines[lineIndex].StartPositionCP)
                {
                    if (position.LogicalDirection == LogicalDirection.Backward && lineIndex != 0) --lineIndex;
                }

                break;
            }
        }
#if DEBUG
        Debug.Assert(dcp >= lines[lineIndex].StartPositionCP);
        Debug.Assert(dcp < lines[lineIndex].EndPositionCP ||
                     (dcp == lines[lineIndex].EndPositionCP &&
                      (position.LogicalDirection == LogicalDirection.Backward ||
                       (position.LogicalDirection == LogicalDirection.Forward && lineIndex == lines.Count - 1))));
#endif
        return lineIndex;
    }

    internal void OnUpdated()
    {
        OnUpdated(EventArgs.Empty);
    }

    internal void Invalidate()
    {
        _lines = null;
    }


    internal static int GetLineFromPoint(ReadOnlyCollection<LineResult> lines, Point point, bool snapToText)
    {
        Debug.Assert(lines != null && lines.Count > 0);

        bool foundHit;

        // Figure out which line is the closest vertically to the input pixel position.
        // Assume fixed line height to find a starting point for search.
        // If the first pick is not accurate, do linear search.
        foundHit = GetVerticalLineFromPoint(lines, point, snapToText, out var lineIndex);

        // It is possible to have successive lines with the same 
        // vertical offset. It may happen when a line of text is split
        // because of figure/floater.
        // Figure out which line is the closest horizontally to the input pixel position.
        if (foundHit) foundHit = GetHorizontalLineFromPoint(lines, point, snapToText, ref lineIndex);

        return foundHit ? lineIndex : -1;
    }

    private static bool GetVerticalLineFromPoint(ReadOnlyCollection<LineResult> lines, Point point, bool snapToText,
        out int lineIndex)
    {
        Debug.Assert(lines != null && lines.Count > 0);

        var foundHit = false;
        double approximatedLineHeight;

        // Figure out which line is the closest vertically to the input pixel position.
        // Assume fixed line height to find a starting point for search.
        // If the first pick is not accurate, do linear search.
        approximatedLineHeight = lines[0].LayoutBox.Height;
        lineIndex = Math.Max(Math.Min((int)(point.Y / approximatedLineHeight), lines.Count - 1), 0);
        while (!foundHit)
        {
            var lineBox = lines[lineIndex].LayoutBox;

            if (point.Y < lineBox.Y)
            {
                // Go to the previous line, if this is not the first one.
                if (lineIndex > 0)
                {
                    --lineIndex;
                }
                else
                {
                    // This is the first line.
                    foundHit = snapToText;
                    break;
                }
            }
            else if (point.Y > lineBox.Y + lineBox.Height)
            {
                // Go to the next line, if this is not the last one.
                // But if the point belongs to the gap between lines, 
                // consider the closest line.
                if (lineIndex < lines.Count - 1)
                {
                    var nextLineBox = lines[lineIndex + 1].LayoutBox;
                    if (point.Y < nextLineBox.Y)
                    {
                        // Point is in the gap between lines. Use the closest line.
                        var gap = nextLineBox.Y - (lineBox.Y + lineBox.Height);
                        if (point.Y > lineBox.Y + lineBox.Height + gap / 2) ++lineIndex;
                        foundHit = snapToText;
                        break;
                    }

                    ++lineIndex;
                }
                else
                {
                    // This is the last line.
                    foundHit = snapToText;
                    break;
                }
            }
            else
            {
                // The current line has been hit.
                // But in the case of line overlapping, consider the closest line.
                Rect siblingLineBox;
                double siblingOverhang;

                // Check the previous line overhang.
                siblingOverhang = 0;
                if (lineIndex > 0)
                {
                    siblingLineBox = lines[lineIndex - 1].LayoutBox;
                    siblingOverhang = lineBox.Y - (siblingLineBox.Y + siblingLineBox.Height);
                }

                if (siblingOverhang < 0)
                {
                    // The current line overlaps with the previous line.
                    // Use the closest one.
                    if (point.Y < lineBox.Y - siblingOverhang / 2) --lineIndex;
                }
                else
                {
                    // Check the next line overhang.
                    siblingOverhang = 0;
                    if (lineIndex < lines.Count - 1)
                    {
                        siblingLineBox = lines[lineIndex + 1].LayoutBox;
                        siblingOverhang = siblingLineBox.Y - (lineBox.Y + lineBox.Height);
                    }

                    if (siblingOverhang < 0)
                        // The current line overlaps with the next line.
                        // Use the closest one.
                        if (point.Y > lineBox.Y + lineBox.Height + siblingOverhang / 2)
                            ++lineIndex;
                }

                foundHit = true;
                break;
            }
        }

        return foundHit;
    }

    private static bool GetHorizontalLineFromPoint(ReadOnlyCollection<LineResult> lines, Point point, bool snapToText,
        ref int lineIndex)
    {
        Debug.Assert(lines != null && lines.Count > 0);

        var foundHit = false;
        var lookForSiblings = true;

        // It is possible to have successive lines with the same 
        // vertical offset. It may happen when a line of text is split
        // because of figure/floater.
        // Figure out which line is the closest horizontally to the input pixel position.
        while (lookForSiblings)
        {
            var lineBox = lines[lineIndex].LayoutBox;
            Rect siblingLineBox;
            double siblingGap;

            // Check sibling lines.
            if (point.X < lineBox.X && lineIndex > 0)
            {
                // Check if the previous line starts at the same vertical position.
                siblingLineBox = lines[lineIndex - 1].LayoutBox;
                if (DoubleUtil.AreClose(siblingLineBox.Y, lineBox.Y))
                {
                    if (point.X <= siblingLineBox.X + siblingLineBox.Width)
                    {
                        --lineIndex;
                    }
                    else
                    {
                        siblingGap = Math.Max(lineBox.X - (siblingLineBox.X + siblingLineBox.Width), 0);
                        if (point.X < lineBox.X - siblingGap / 2) --lineIndex;
                        foundHit = snapToText;
                        lookForSiblings = false;
                        break;
                    }
                }
                else
                {
                    foundHit = snapToText;
                    lookForSiblings = false;
                    break;
                }
            }
            else if (point.X > lineBox.X + lineBox.Width && lineIndex < lines.Count - 1)
            {
                // Check if the next line starts at the same vertical position.
                siblingLineBox = lines[lineIndex + 1].LayoutBox;
                if (DoubleUtil.AreClose(siblingLineBox.Y, lineBox.Y))
                {
                    if (point.X >= siblingLineBox.X)
                    {
                        ++lineIndex;
                    }
                    else
                    {
                        siblingGap = Math.Max(siblingLineBox.X - (lineBox.X + lineBox.Width), 0);
                        if (point.X > siblingLineBox.X - siblingGap / 2) ++lineIndex;
                        foundHit = snapToText;
                        lookForSiblings = false;
                        break;
                    }
                }
                else
                {
                    foundHit = snapToText;
                    lookForSiblings = false;
                    break;
                }
            }
            else
            {
                foundHit = snapToText || (point.X >= lineBox.X && point.X <= lineBox.X + lineBox.Width);
                lookForSiblings = false;
                break;
            }
        }

        return foundHit;
    }
}