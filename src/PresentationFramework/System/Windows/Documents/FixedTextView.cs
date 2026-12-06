// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Collections.ObjectModel;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;
using System.Windows.Shapes;
using MS.Internal.Documents;

// CharacterHit

//
// Description: TextView implementation for FixedDocument.
//

namespace System.Windows.Documents;

internal sealed class FixedTextView : TextViewBase
{
    private static readonly DependencyObjectType UIElementType =
        DependencyObjectType.FromSystemTypeInternal(typeof(UIElement));


    private readonly FixedDocumentPage _docPage;
    private FixedTextPointer _end;

    // Cache for start/end
    private FixedTextPointer _start;
    private ReadOnlyCollection<TextSegment> _textSegments;

    internal FixedTextView(FixedDocumentPage docPage)
    {
        _docPage = docPage;
    }


    internal override UIElement RenderScope
    {
        get
        {
            var visual = _docPage.Visual;

            while (visual is not null and not UIElement) visual = VisualTreeHelper.GetParent(visual) as Visual;

            return visual as UIElement;
        }
    }

    internal override ITextContainer TextContainer => Container;

    internal override bool IsValid => true;


    internal override bool RendersOwnSelection => true;

    internal override ReadOnlyCollection<TextSegment> TextSegments
    {
        get
        {
            if (_textSegments == null)
            {
                List<TextSegment> list = new(1);
                list.Add(new TextSegment(Start, End, true));
                _textSegments = new ReadOnlyCollection<TextSegment>(list);
            }

            return _textSegments;
        }
    }

    internal FixedTextPointer Start
    {
        get
        {
            if (_start == null)
            {
                var flowStart = Container.FixedTextBuilder.GetPageStartFlowPosition(PageIndex);
                _start = new FixedTextPointer(false, LogicalDirection.Forward, flowStart);
            }

            return _start;
        }
    }

    internal FixedTextPointer End
    {
        get
        {
            if (_end == null)
            {
                var flowEnd = Container.FixedTextBuilder.GetPageEndFlowPosition(PageIndex);
                _end = new FixedTextPointer(false, LogicalDirection.Backward, flowEnd);
            }

            return _end;
        }
    }


    private FixedTextContainer Container => _docPage.TextContainer;


    // The visual node that is root of this TextView's visual tree
    private Visual VisualRoot => _docPage.Visual;

    // The FixedPage that provides content for this view
    private FixedPage FixedPage => _docPage.FixedPage;

    //
    private int PageIndex => _docPage.PageIndex;

    private bool IsContainerStart => Start.CompareTo(TextContainer.Start) == 0;

    private bool IsContainerEnd => End.CompareTo(TextContainer.End) == 0;


    internal override ITextPointer GetTextPositionFromPoint(Point point, bool snapToText)
    {
        //Return ITextPointer to the end of this view in this special case
        if (point.Y == double.MaxValue && point.X == double.MaxValue)
        {
            ITextPointer textPos = End;
            if (_GetFixedPosition(End, out var fixedp))
            {
                textPos = _CreateTextPointer(fixedp, LogicalDirection.Backward);
                textPos ??= End;
            }

            return textPos;
        }

        ITextPointer pos = null;

        var isHit = _HitTest(point, out var e);
        if (isHit)
        {
            if (e is Glyphs g)
            {
                pos = _CreateTextPointerFromGlyphs(g, point);
            }
            else if (e is Image im)
            {
                FixedPosition fixedp = new(FixedPage.CreateFixedNode(PageIndex, im), 0);
                pos = _CreateTextPointer(fixedp, LogicalDirection.Forward);
            }
            else if (e is Path p)
            {
                if (p.Fill is ImageBrush)
                {
                    FixedPosition fixedp = new(FixedPage.CreateFixedNode(PageIndex, p), 0);
                    pos = _CreateTextPointer(fixedp, LogicalDirection.Forward);
                }
            }
        }

        if (snapToText && pos == null)
        {
            pos = _SnapToText(point);
            Debug.Assert(pos != null);
        }


        DocumentsTrace.FixedTextOM.TextView.Trace(
            $"GetTextPositionFromPoint P{point}, STT={snapToText}, CP={(pos == null ? "null" : ((FixedTextPointer)pos).ToString())}");
        return pos;
    }

    internal override Rect GetRawRectangleFromTextPosition(ITextPointer position, out Transform transform)
    {
#if DEBUG
        DocumentsTrace.FixedTextOM.TextView.Trace(
            $"GetRectFromTextPosition {(FixedTextPointer)position}, {position.LogicalDirection}");
#endif

        var ftp = Container.VerifyPosition(position);
        FixedPosition fixedp;

        // need a default caret size, otherwise infinite corners cause text editor and MultiPageTextView problems.
        // Initialize transform to Identity. This function always returns Identity transform.
        Rect designRect = new(0, 0, 0, 10);
        transform = Transform.Identity;

        Debug.Assert(ftp != null);
        if (ftp.FlowPosition.IsBoundary)
        {
            if (!_GetFirstFixedPosition(ftp, out fixedp)) return designRect;
        }

        else if (!_GetFixedPosition(ftp, out fixedp))
        {
            //
            // This is the start/end element, we need to find out the next element and return the next element
            // start offset/height.
            //
            if (position.GetPointerContext(LogicalDirection.Forward) != TextPointerContext.None)
            {
                var psNext = position.CreatePointer(1);
                var ftpNext = Container.VerifyPosition(psNext);
                if (!_GetFixedPosition(ftpNext, out fixedp)) return designRect;
            }
            else
            {
                return designRect;
            }
        }

        if (fixedp.Page != PageIndex) return designRect;

        var element = FixedPage.GetElement(fixedp.Node);
        if (element is Glyphs g)
        {
            designRect = _GetGlyphRunDesignRect(g, fixedp.Offset, fixedp.Offset);
            // need to do transform
            var tran = g.TransformToAncestor(FixedPage);
            designRect = _GetTransformedCaretRect(tran, designRect.TopLeft, designRect.Height);
        }
        else if (element is Image image)
        {
            var tran = image.TransformToAncestor(FixedPage);
            Point offset = new(0, 0);
            if (fixedp.Offset > 0) offset.X += image.ActualWidth;
            designRect = _GetTransformedCaretRect(tran, offset, image.ActualHeight);
        }
        else if (element is Path path)
        {
            var tran = path.TransformToAncestor(FixedPage);
            var bounds = path.Data.Bounds;
            var offset = bounds.TopLeft;
            if (fixedp.Offset > 0) offset.X += bounds.Width;
            designRect = _GetTransformedCaretRect(tran, offset, bounds.Height);
        }

        return designRect;
    }

    internal override Geometry GetTightBoundingGeometryFromTextPositions(ITextPointer startPosition,
        ITextPointer endPosition)
    {
        PathGeometry boundingGeometry = new();
        Debug.Assert(startPosition != null && Contains(startPosition));
        Debug.Assert(endPosition != null && Contains(endPosition));
        Dictionary<FixedPage, ArrayList> highlights = new();
        var startftp = Container.VerifyPosition(startPosition);
        var endftp = Container.VerifyPosition(endPosition);

        Container.GetMultiHighlights(startftp, endftp, highlights, FixedHighlightType.TextSelection, null, null);


        highlights.TryGetValue(FixedPage, out var highlightList);

        if (highlightList != null)
            foreach (FixedHighlight fh in highlightList)
            {
                if (fh.HighlightType == FixedHighlightType.None) continue;

                var backgroundRect = fh.ComputeDesignRect();

                if (backgroundRect == Rect.Empty) continue;

                var transform = fh.Element.TransformToAncestor(FixedPage);

                var t = transform.AffineTransform;
                t ??= Transform.Identity;

                var g = fh.Glyphs;

                if (fh.Element.Clip != null)
                {
                    var clipRect = fh.Element.Clip.Bounds;
                    backgroundRect.Intersect(clipRect);
                }

                Geometry thisGeometry = new RectangleGeometry(backgroundRect)
                {
                    Transform = t
                };

                backgroundRect = transform.TransformBounds(backgroundRect);

                boundingGeometry.AddGeometry(thisGeometry);
            }

        return boundingGeometry;
    }

    internal override ITextPointer GetPositionAtNextLine(ITextPointer position, double suggestedX, int count,
        out double newSuggestedX, out int linesMoved)
    {
        newSuggestedX = suggestedX;
        linesMoved = 0;
#if DEBUG
        DocumentsTrace.FixedTextOM.TextView.Trace(
            $"FixedTextView.MoveToLine {(FixedTextPointer)position}, {position.LogicalDirection}, {suggestedX}, {count}");
#endif

        var edge = position.LogicalDirection;
        var scanDir = LogicalDirection.Forward;
        var pos = position;

        var ftp = Container.VerifyPosition(position);
        FixedTextPointer nav = new(true, edge, (FlowPosition)ftp.FlowPosition.Clone());

        //Skip any formatting tags
        _SkipFormattingTags(nav);
        var gotFixedPosition = false;
        if (count == 0
            || ((gotFixedPosition = _GetFixedPosition(nav, out var fixedp))
                && fixedp.Page != PageIndex)
           )
            //Invalid text position, so do nothing. PS #963924
            return position;

        if (count < 0)
        {
            count = -count;
            scanDir = LogicalDirection.Backward;
        }

        if (!gotFixedPosition)
        {
            // move to next insertion position in direction, provided we're in this view
            if (Contains(position))
            {
                nav = new FixedTextPointer(true, scanDir, (FlowPosition)ftp.FlowPosition.Clone());
                ((ITextPointer)nav).MoveToInsertionPosition(scanDir);
                ((ITextPointer)nav).MoveToNextInsertionPosition(scanDir);
                if (Contains(nav))
                {
                    // make sure we haven't changed pages
                    linesMoved = scanDir == LogicalDirection.Forward ? 1 : -1;
                    return nav;
                }
            }

            return position;
        }

        if (double.IsNaN(suggestedX)) suggestedX = 0;

        while (count > linesMoved)
        {
            if (!_GetNextLineGlyphs(ref fixedp, ref edge, suggestedX, scanDir))
                break;
            linesMoved++;
        }

        if (linesMoved == 0)
        {
            pos = position.CreatePointer();
            return pos;
        }

        if (scanDir == LogicalDirection.Backward) linesMoved = -linesMoved;

        pos = _CreateTextPointer(fixedp, edge);
        Debug.Assert(pos != null);

        if (pos.CompareTo(position) == 0) linesMoved = 0;

        return pos;
    }

    internal override bool IsAtCaretUnitBoundary(ITextPointer position)
    {
        var ftp = Container.VerifyPosition(position);

        if (_GetFixedPosition(ftp, out var fixedp))
        {
            var element = FixedPage.GetElement(fixedp.Node);
            if (element is Glyphs g)
            {
                var characterCount = g.UnicodeString == null ? 0 : g.UnicodeString.Length;
                if (fixedp.Offset == characterCount)
                    //end of line -- allow caret
                    return true;

                var run = g.MeasurementGlyphRun;
                return run.CaretStops == null || run.CaretStops[fixedp.Offset];
            }

            if (element is Image or Path)
                //support caret before and after image
                return true;

            // No text position should be on any other type of element
            Debug.Assert(false);
        }

        return false;
    }

    internal override ITextPointer GetNextCaretUnitPosition(ITextPointer position, LogicalDirection direction)
    {
        var ftp = Container.VerifyPosition(position);

        if (_GetFixedPosition(ftp, out var fixedp))
        {
            var element = FixedPage.GetElement(fixedp.Node);
            if (element is Glyphs g)
            {
                var run = g.ToGlyphRun();

                var characterCount = run.Characters == null ? 0 : run.Characters.Count;
                var start = fixedp.Offset == characterCount
                    ? new CharacterHit(fixedp.Offset - 1, 1)
                    : new CharacterHit(fixedp.Offset, 0);
                var next = direction == LogicalDirection.Forward
                    ? run.GetNextCaretCharacterHit(start)
                    : run.GetPreviousCaretCharacterHit(start);

                if (!start.Equals(next))
                {
                    var edge = LogicalDirection.Forward;
                    if (next.TrailingLength > 0) edge = LogicalDirection.Backward;

                    var index = next.FirstCharacterIndex + next.TrailingLength;

                    return _CreateTextPointer(new FixedPosition(fixedp.Node, index), edge);
                }
            }
        }

        //default behavior is to simply move textpointer
        var pointer = position.CreatePointer();
        pointer.MoveToNextInsertionPosition(direction);
        return pointer;
    }

    internal override ITextPointer GetBackspaceCaretUnitPosition(ITextPointer position)
    {
        throw new NotImplementedException();
    }

    internal override TextSegment GetLineRange(ITextPointer position)
    {
#if DEBUG
        DocumentsTrace.FixedTextOM.TextView.Trace(
            $"GetLineRange {(FixedTextPointer)position}, {position.LogicalDirection}");
#endif
        var ftp = Container.VerifyPosition(position);
        if (!_GetFixedPosition(ftp, out var fixedp)) return new TextSegment(position, position, true);

        var count = 0;
        var fixedNodes = Container.FixedTextBuilder.GetNextLine(fixedp.Node, true, ref count);

        // This will happen in the case of images
        fixedNodes ??= [fixedp.Node];

        var lastNode = fixedNodes[^1];
        var element = FixedPage.GetElement(lastNode);

        var lastIndex = 1;
        if (element is Glyphs) lastIndex = ((Glyphs)element).UnicodeString.Length;

        var begin = _CreateTextPointer(new FixedPosition(fixedNodes[0], 0), LogicalDirection.Forward);
        var end = _CreateTextPointer(new FixedPosition(lastNode, lastIndex), LogicalDirection.Backward);

        if (begin.CompareTo(end) > 0)
        {
            var temp = begin;
            begin = end;
            end = temp;
        }

        return new TextSegment(begin, end, true);
    }

    internal override bool Contains(ITextPointer position)
    {
        var tp = Container.VerifyPosition(position);

        return (tp.CompareTo(Start) > 0 && tp.CompareTo(End) < 0) ||
               (tp.CompareTo(Start) == 0 && (tp.LogicalDirection == LogicalDirection.Forward || IsContainerStart)) ||
               (tp.CompareTo(End) == 0 && (tp.LogicalDirection == LogicalDirection.Backward || IsContainerEnd));
    }

    internal override bool Validate()
    {
        // Always valid. Do nothing.
        return true;
    }


    // hit testing to find the inner most UIElement that was hit
    // as well as the containing fixed page.
    private bool _HitTest(Point pt, out UIElement e)
    {
        e = null;

        var result = VisualTreeHelper.HitTest(FixedPage, pt);
        var v = result?.VisualHit;

        while (v != null)
        {
            var t = v.DependencyObjectType;
            if (t == UIElementType || t.IsSubclassOf(UIElementType))
            {
                e = (UIElement)v;

                return true;
            }

            v = VisualTreeHelper.GetParent(v);
        }

        return false;
    }

    private void _GlyphRunHitTest(Glyphs g, double xoffset, out int charIndex, out LogicalDirection edge)
    {
        charIndex = 0;
        edge = LogicalDirection.Forward;

        var run = g.ToGlyphRun();

        double distance;
        if ((run.BidiLevel & 1) != 0)
            distance = run.BaselineOrigin.X - xoffset;
        else
            distance = xoffset - run.BaselineOrigin.X;

        var hit = run.GetCaretCharacterHitFromDistance(distance, out var isInside);

        charIndex = hit.FirstCharacterIndex + hit.TrailingLength;
        edge = hit.TrailingLength > 0 ? LogicalDirection.Backward : LogicalDirection.Forward;
    }


    private ITextPointer _SnapToText(Point point)
    {
        ITextPointer itp = null;
        var fixedNodes = Container.FixedTextBuilder.GetLine(PageIndex, point);
        if (fixedNodes != null && fixedNodes.Length > 0)
        {
            var closestDistance = double.MaxValue;
            double xoffset = 0;
            Glyphs closestGlyphs = null;
            var closestNode = fixedNodes[0];

            foreach (var node in fixedNodes)
            {
                var startGlyphs = FixedPage.GetGlyphsElement(node);
                var tranToGlyphs = FixedPage.TransformToDescendant(startGlyphs);
                var transformedPt = point;
                tranToGlyphs?.TryTransform(transformedPt, out transformedPt);

                var run = startGlyphs.ToGlyphRun();
                var alignmentRect = run.ComputeAlignmentBox();
                alignmentRect.Offset(startGlyphs.OriginX, startGlyphs.OriginY);

                var horizontalDistance = Math.Max(0,
                    transformedPt.X > alignmentRect.X
                        ? transformedPt.X - alignmentRect.Right
                        : alignmentRect.X - transformedPt.X);
                var verticalDistance = Math.Max(0,
                    transformedPt.Y > alignmentRect.Y
                        ? transformedPt.Y - alignmentRect.Bottom
                        : alignmentRect.Y - transformedPt.Y);
                var manhattanDistance = horizontalDistance + verticalDistance;

                if (closestGlyphs == null || manhattanDistance < closestDistance)
                {
                    closestDistance = manhattanDistance;
                    closestGlyphs = startGlyphs;
                    closestNode = node;
                    xoffset = transformedPt.X;
                }
            }

            _GlyphRunHitTest(closestGlyphs, xoffset, out var index, out var dir);

            FixedPosition fixedp = new(closestNode, index);
            itp = _CreateTextPointer(fixedp, dir);
            Debug.Assert(itp != null);
        }
        else
        {
            //
            // That condition is only possible when there is no line in the page
            //
            if (point.Y < FixedPage.Height / 2)
            {
                itp = ((ITextPointer)Start).CreatePointer(LogicalDirection.Forward);
                itp.MoveToInsertionPosition(LogicalDirection.Forward);
            }
            else
            {
                itp = ((ITextPointer)End).CreatePointer(LogicalDirection.Backward);
                itp.MoveToInsertionPosition(LogicalDirection.Backward);
            }
        }

        return itp;
    }


    // If return false, nothing has been modified, which implies out of page boundary
    // The input of suggestedX is in the VisualRoot's cooridnate system
    private bool _GetNextLineGlyphs(ref FixedPosition fixedp, ref LogicalDirection edge, double suggestedX,
        LogicalDirection scanDir)
    {
        var count = 1;
        var pageIndex = fixedp.Page;
        var moved = false;
        var fixedNodes =
            Container.FixedTextBuilder.GetNextLine(fixedp.Node, scanDir == LogicalDirection.Forward, ref count);

        if (fixedNodes != null && fixedNodes.Length > 0)
        {
            var page = Container.FixedDocument.SyncGetPage(pageIndex, false);
            // This line contains multiple Glyhs. Scan backward
            // util we hit the first one whose OriginX is smaller
            // then suggestedX;
            if (double.IsInfinity(suggestedX)) suggestedX = 0;
            Point topOfPage = new(suggestedX, 0);
            Point secondPoint = new(suggestedX, 1000);

            var hitNode = fixedNodes[0];
            Glyphs hitGlyphs = null;
            var closestDistance = double.MaxValue;
            double xoffset = 0;

            for (var i = fixedNodes.Length - 1; i >= 0; i--)
            {
                var node = fixedNodes[i];
                var g = page.GetGlyphsElement(node);
                if (g != null)
                {
                    var transform = page.TransformToDescendant(g);
                    var pt1 = topOfPage;
                    var pt2 = secondPoint;
                    if (transform != null)
                    {
                        transform.TryTransform(pt1, out pt1);
                        transform.TryTransform(pt2, out pt2);
                    }

                    var invSlope = (pt2.X - pt1.X) / (pt2.Y - pt1.Y);
                    double xoff, distance;

                    var run = g.ToGlyphRun();
                    var box = run.ComputeAlignmentBox();
                    box.Offset(g.OriginX, g.OriginY);

                    if (invSlope is > 1000 or < -1000)
                    {
                        // special case for vertical text
                        xoff = 0;
                        distance = pt1.Y > box.Y ? pt1.Y - box.Bottom : box.Y - pt1.Y;
                    }
                    else
                    {
                        var centerY = (box.Top + box.Bottom) / 2;
                        xoff = pt1.X + invSlope * (centerY - pt1.Y);
                        distance = xoff > box.X ? xoff - box.Right : box.X - xoff;
                    }

                    if (distance < closestDistance)
                    {
                        closestDistance = distance;
                        xoffset = xoff;
                        hitNode = node;
                        hitGlyphs = g;

                        if (distance <= 0) break;
                    }
                }
            }

            Debug.Assert(hitGlyphs != null);

            _GlyphRunHitTest(hitGlyphs, xoffset, out var charIdx, out edge);

            fixedp = new FixedPosition(hitNode, charIdx);
            moved = true;
        }

        return moved;
    }

    private static double _GetDistanceToCharacter(GlyphRun run, int charOffset)
    {
        int firstChar = charOffset, trailingLength = 0;

        var characterCount = run.Characters == null ? 0 : run.Characters.Count;
        if (firstChar == characterCount)
        {
            // place carat at end of previous character to make sure it works at end of line
            firstChar--;
            trailingLength = 1;
        }

        return run.GetDistanceFromCaretCharacterHit(new CharacterHit(firstChar, trailingLength));
    }

    // char index == -1 implies end of run.
    internal static Rect _GetGlyphRunDesignRect(Glyphs g, int charStart, int charEnd)
    {
        var run = g.ToGlyphRun();
        if (run == null) return Rect.Empty;

        var designRect = run.ComputeAlignmentBox();
        designRect.Offset(run.BaselineOrigin.X, run.BaselineOrigin.Y);

        var charCount = 0;
        if (run.Characters != null)
            charCount = run.Characters.Count;
        else if (g.UnicodeString != null) charCount = g.UnicodeString.Length;

        if (charStart > charCount)
        {
            //Extra space was added at the end of the run for contiguity
            Debug.Assert(charStart - charCount == 1);
            charStart = charCount;
        }
        else if (charStart < 0)
        {
            //This is a reversed run
            charStart = 0;
        }

        if (charEnd > charCount)
        {
            //Extra space was added at the end of the run for contiguity
            Debug.Assert(charEnd - charCount == 1);
            charEnd = charCount;
        }
        else if (charEnd < 0)
        {
            //This is a reversed run
            charEnd = 0;
        }


        var x1 = _GetDistanceToCharacter(run, charStart);
        var x2 = _GetDistanceToCharacter(run, charEnd);
        var width = x2 - x1;

        if ((run.BidiLevel & 1) != 0)
            // right to left
            designRect.X = run.BaselineOrigin.X - x2;
        else
            designRect.X = run.BaselineOrigin.X + x1;

        designRect.Width = width;

        return designRect;
    }

    // Creates an axis-aligned caret for possibly rotated glyphs
    private Rect _GetTransformedCaretRect(GeneralTransform transform, Point origin, double height)
    {
        var bottom = origin;
        bottom.Y += height;
        transform.TryTransform(origin, out origin);
        transform.TryTransform(bottom, out bottom);
        Rect caretRect = new(origin, bottom);
        if (caretRect.Width > 0)
        {
            // only vertical carets are supported by TextEditor
            // What to do if height == 0?
            caretRect.X += caretRect.Width / 2;
            caretRect.Width = 0;
        }

        if (caretRect.Height < 1) caretRect.Height = 1;

        return caretRect;
    }


    // Helper function to overcome the limitation in FixedTextBuilder.GetFixedPosition
    // Making sure we are asking a position that is either a Run or an EmbeddedElement.
    private bool _GetFixedPosition(FixedTextPointer ftp, out FixedPosition fixedp)
    {
        var textdir = ftp.LogicalDirection;
        var symbolType = ((ITextPointer)ftp).GetPointerContext(textdir);

        if (ftp.FlowPosition.IsBoundary || symbolType == TextPointerContext.None)
            return _GetFirstFixedPosition(ftp, out fixedp);

        if (symbolType is TextPointerContext.ElementStart or TextPointerContext.ElementEnd)
        {
            //Try to find the first valid insertion position if exists
            switch (symbolType)
            {
                case TextPointerContext.ElementStart:
                    textdir = LogicalDirection.Forward;
                    break;
                case TextPointerContext.ElementEnd:
                    textdir = LogicalDirection.Backward;
                    break;
            }

            FixedTextPointer nav = new(true, textdir, (FlowPosition)ftp.FlowPosition.Clone());

            _SkipFormattingTags(nav);

            symbolType = ((ITextPointer)nav).GetPointerContext(textdir);
            if (symbolType is not TextPointerContext.Text and not TextPointerContext.EmbeddedElement)
            {
                //Try moving to the next insertion position
                if (((ITextPointer)nav).MoveToNextInsertionPosition(textdir) &&
                    Container.GetPageNumber(nav) == PageIndex)
                    return Container.FixedTextBuilder.GetFixedPosition(nav.FlowPosition, textdir, out fixedp);

                fixedp = new FixedPosition(Container.FixedTextBuilder.FixedFlowMap.FixedStartEdge, 0);
                return false;
            }

            ftp = nav;
        }

        Debug.Assert(symbolType is TextPointerContext.Text or TextPointerContext.EmbeddedElement);
        return Container.FixedTextBuilder.GetFixedPosition(ftp.FlowPosition, textdir, out fixedp);
    }


    //Find the first valid insertion position after or before the boundary node
    private bool _GetFirstFixedPosition(FixedTextPointer ftp, out FixedPosition fixedP)
    {
        var dir = LogicalDirection.Forward;
        if (ftp.FlowPosition.FlowNode.Fp != 0)
            //End boundary
            dir = LogicalDirection.Backward;
        var flowP = (FlowPosition)ftp.FlowPosition.Clone();
        //Get the first node that comes before or after the boundary node(probably a start or end node)
        flowP.Move(dir);

        FixedTextPointer nav = new(true, dir, flowP);
        if (flowP.IsStart || flowP.IsEnd) ((ITextPointer)nav).MoveToNextInsertionPosition(dir);
        if (Container.GetPageNumber(nav) == PageIndex)
            return Container.FixedTextBuilder.GetFixedPosition(nav.FlowPosition, dir, out fixedP);

        //This position is on another page.
        fixedP = new FixedPosition(Container.FixedTextBuilder.FixedFlowMap.FixedStartEdge, 0);
        return false;
    }


    // Create a text position from description of a fixed position.
    // This is primarily called from HitTesting code
    private ITextPointer _CreateTextPointer(FixedPosition fixedPosition, LogicalDirection edge)
    {
        // Create a FlowPosition to represent this fixed position
        var flowHit = Container.FixedTextBuilder.CreateFlowPosition(fixedPosition);
        if (flowHit != null)
        {
            DocumentsTrace.FixedTextOM.TextView.Trace($"_CreatetTextPointer {fixedPosition}:{flowHit}");

            // Create a TextPointer from the flow position
            return new FixedTextPointer(true, edge, flowHit);
        }

        return null;
    }

    // Create a text position from description of a fixed position.
    // This is primarily called from HitTesting code
    private ITextPointer _CreateTextPointerFromGlyphs(Glyphs g, Point point)
    {
        var transform = VisualRoot.TransformToDescendant(g);
        transform?.TryTransform(point, out point);

        _GlyphRunHitTest(g, point.X, out var charIndex, out var edge);
        FixedPosition fixedp = new(FixedPage.CreateFixedNode(PageIndex, g), charIndex);
        return _CreateTextPointer(fixedp, edge);
    }

    private void _SkipFormattingTags(ITextPointer textPointer)
    {
        Debug.Assert(!textPointer.IsFrozen, "Can't reposition a frozen pointer!");

        var dir = textPointer.LogicalDirection;
        var increment = dir == LogicalDirection.Forward ? +1 : -1;
        while (TextSchema.IsFormattingType(textPointer.GetElementType(dir))) textPointer.MoveByOffset(increment);
    }
}