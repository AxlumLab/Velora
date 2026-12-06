// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using MS.Internal.Documents;
using TypeConverterHelper = System.Windows.Markup.TypeConverterHelper;

//
// Description:
//      FixedPageStructure represents deduced information (such as boundary,
//      geometry,layout, semantic, etc.) after a fixed page is analyzed.
//

namespace System.Windows.Documents;

internal sealed class FixedPageStructure
{
    private FixedNode _fixedEnd;

    // Fixed Order Boundary
    private FixedNode _fixedStart;

    // Flow Order Boundary

    // Baseline sorted line results
    private FixedLineResult[] _lineResults;

    internal FixedPageStructure(int pageIndex)
    {
        Debug.Assert(pageIndex >= 0);
        PageIndex = pageIndex;

        // Initialize to virtual
        FlowStart = new FlowNode(FixedFlowMap.FlowOrderVirtualScopeId, FlowNodeType.Virtual, pageIndex);
        FlowEnd = FlowStart;

        //
        _fixedStart = FixedNode.Create(pageIndex, 1, FixedFlowMap.FixedOrderStartVisual, -1, null);
        _fixedEnd = FixedNode.Create(pageIndex, 1, FixedFlowMap.FixedOrderEndVisual, -1, null);
    }


    internal FixedNode[] LastLine
    {
        get
        {
            if (_lineResults.Length > 0) return _lineResults[^1].Nodes;
            return null;
        }
    }

    internal FixedNode[] FirstLine
    {
        get
        {
            if (_lineResults.Length > 0) return _lineResults[0].Nodes;
            return null;
        }
    }


    internal int PageIndex { get; }

    internal bool Loaded => FlowStart != null && FlowStart.Type != FlowNodeType.Virtual;

    internal FlowNode FlowStart { get; private set; }

    internal FlowNode FlowEnd { get; private set; }

    internal FixedSOMPage FixedSOMPage { get; set; }

    internal FixedDSBuilder FixedDSBuilder { get; set; }

    internal FixedSOMPageConstructor PageConstructor { get; set; }


#if DEBUG
    public override string ToString()
    {
        return $"Pg{PageIndex}- ";
    }
#endif


    internal void SetupLineResults(FixedLineResult[] lineResults)
    {
        _lineResults = lineResults;
#if DEBUG
        DocumentsTrace.FixedTextOM.Builder.Trace("----LineResults Begin Dump-----\r\n");
        foreach (var lineResult in _lineResults)
        {
            Debug.Assert(lineResult != null);
            DocumentsTrace.FixedTextOM.Builder.Trace($"{lineResult}\r\n");
        }

        DocumentsTrace.FixedTextOM.Builder.Trace("----LineResults End Dump-----\r\n");
#endif
    }

    // count: desired as input, remaining as output
    // if input count == 0, return current line range.
    // Return true if it can get some line range
    internal FixedNode[] GetNextLine(int line, bool forward, ref int count)
    {
        Debug.Assert(_lineResults != null);

        if (forward)
            while (line < _lineResults.Length - 1 && count > 0)
            {
                line++;
                count--;
            }
        else
            while (line > 0 && count > 0)
            {
                line--;
                count--;
            }

        if (count <= 0)
        {
            line = Math.Max(0, Math.Min(line, _lineResults.Length - 1));
            return _lineResults[line].Nodes;
        }

        return null;
    }


    //
    internal FixedNode[] FindSnapToLine(Point pt)
    {
        Debug.Assert(_lineResults != null);
        FixedLineResult closestLine = null;
        FixedLineResult closestManhattan = null;
        var minVerDistance = double.MaxValue;
        var minHorDistance = double.MaxValue;
        var minManhattan = double.MaxValue;
        foreach (var lineResult in _lineResults)
        {
            var absVerDistance = Math.Max(0,
                pt.Y > lineResult.LayoutBox.Y ? pt.Y - lineResult.LayoutBox.Bottom : lineResult.LayoutBox.Y - pt.Y);
            var absHorDistance = Math.Max(0,
                pt.X > lineResult.LayoutBox.X ? pt.X - lineResult.LayoutBox.Right : lineResult.LayoutBox.X - pt.X);
            if (absVerDistance == 0 && absHorDistance == 0) return lineResult.Nodes;

            //Update the closest line information. We need this if we can't find a close line below the point
            if (absVerDistance < minVerDistance ||
                (absVerDistance == minVerDistance && absHorDistance < minHorDistance))
            {
                minVerDistance = absVerDistance;
                minHorDistance = absHorDistance;
                closestLine = lineResult;
            }

            //Update closest manhattan.  We decide which metric to choose later.
            var manhattan = 5 * absVerDistance + absHorDistance;
            //Consider removing second condition, or perhaps come up with an exponential weighting for vertical.
            if (manhattan < minManhattan && absVerDistance < lineResult.LayoutBox.Height)
            {
                minManhattan = manhattan;
                closestManhattan = lineResult;
            }
        }
        //We couldn't find the next line below. Return the closest line in this case

        if (closestLine != null)
        {
            if (closestManhattan != null && (closestManhattan.LayoutBox.Left > closestLine.LayoutBox.Right ||
                                             closestLine.LayoutBox.Left > closestManhattan.LayoutBox.Right))
                // they don't overlap, so go with closer one
                return closestManhattan.Nodes;

            // no manhattan, or they overlap/are in same column

            return closestLine.Nodes;
        }

        return null;
    }

    internal void SetFlowBoundary(FlowNode flowStart, FlowNode flowEnd)
    {
        Debug.Assert(flowStart != null && flowStart.Type != FlowNodeType.Virtual);
        Debug.Assert(flowEnd != null && flowEnd.Type != FlowNodeType.Virtual);
        FlowStart = flowStart;
        FlowEnd = flowEnd;
    }


    public void ConstructFixedSOMPage(List<FixedNode> fixedNodes)
    {
        Debug.Assert(PageConstructor != null);
        PageConstructor.ConstructPageStructure(fixedNodes);
    }


#if DEBUG
    private void DrawRectOutline(DrawingContext dc, Pen pen, Rect rect)
    {
        Debug.Assert(!rect.IsEmpty);
        dc.DrawLine(pen, rect.TopLeft, rect.TopRight);
        dc.DrawLine(pen, rect.TopRight, rect.BottomRight);
        dc.DrawLine(pen, rect.BottomRight, rect.BottomLeft);
        dc.DrawLine(pen, rect.BottomLeft, rect.TopLeft);
    }

    internal void RenderLayoutBox(DrawingContext dc)
    {
        Pen pen = new(Brushes.Blue, 1);
        Rect rect;
        for (var line = 0; line < _lineResults.Length; line++)
        {
            rect = _lineResults[line].LayoutBox;
            if (!rect.IsEmpty) DrawRectOutline(dc, pen, rect);
        }
    }


    private Point CreateFromLastTextPoint(Point p)
    {
        // those is always in the left margin area
        Point newp = new(1, p.Y + 10);
        return newp;
    }

    internal void RenderFixedNode(DrawingContext dc)
    {
        //
        //Iterate through fix node to draw red dotted line
        //
        var EnglishCulture = TypeConverterHelper.InvariantEnglishUS;

        var lineCount = _lineResults.Length;
        if (lineCount == 0)
            return;

        var fixedStartPage = _lineResults[0].Start;
        var fixedEndPage = _lineResults[lineCount - 1].End;

        var fixedNodes = FixedTextBuilder.FixedFlowMap.FixedOrderGetRangeNodes(fixedStartPage, fixedEndPage);
        var fp = FixedTextBuilder.FixedTextContainer.FixedDocument.GetFixedPage(PageIndex);
        FormattedText ft;
        Point prevTextPoint = new(0, 0);
        var dpi = fp.GetDpi();
        foreach (var currentFixedNode in fixedNodes)
        {
            if (currentFixedNode.Page == FixedFlowMap.FixedOrderStartPage)
            {
                prevTextPoint.X = prevTextPoint.Y = 0;
                ft = new FormattedText("FixedOrderStartPage",
                    EnglishCulture,
                    FlowDirection.LeftToRight,
                    new Typeface("Courier New"),
                    8,
                    Brushes.DarkViolet,
                    dpi.PixelsPerDip);
                dc.DrawText(ft, prevTextPoint);
                continue;
            }

            if (currentFixedNode.Page == FixedFlowMap.FixedOrderEndPage)
            {
                prevTextPoint.X = fp.Width - 100;
                prevTextPoint.Y = fp.Height - 10;
                ft = new FormattedText("FixedOrderEndPage",
                    EnglishCulture,
                    FlowDirection.LeftToRight,
                    new Typeface("Courier New"),
                    8,
                    Brushes.DarkViolet,
                    dpi.PixelsPerDip);
                dc.DrawText(ft, prevTextPoint);
                continue;
            }

            if (currentFixedNode[1] is FixedFlowMap.FixedOrderStartVisual or
                FixedFlowMap.FixedOrderEndVisual)
            {
                prevTextPoint.X = 2;
                prevTextPoint.Y += 10;
                var outputString = currentFixedNode[1] == FixedFlowMap.FixedOrderStartVisual
                    ? "FixedOrderStartVisual"
                    : "FixedOrderEndVisual";
                ft = new FormattedText(outputString,
                    EnglishCulture,
                    FlowDirection.LeftToRight,
                    new Typeface("Courier New"),
                    8,
                    Brushes.DarkViolet,
                    dpi.PixelsPerDip);
                dc.DrawText(ft, prevTextPoint);
                continue;
            }

            var dependencyObject = fp.GetElement(currentFixedNode);

            if (dependencyObject is Image image)
            {
                var transform = image.TransformToAncestor(fp);
                // You can't use GetContentBounds inside OnRender
                Rect boundingRect = new(0, 0, image.Width, image.Height);
                var imageRect = transform.TransformBounds(boundingRect);

                if (!imageRect.IsEmpty)
                {
                    // Image might overlap, inflate the box.
                    imageRect.Inflate(1, 1);

                    Pen pen = new(Brushes.DarkMagenta, 1.5);
                    DrawRectOutline(dc, pen, imageRect);

                    prevTextPoint.X = imageRect.Right;
                    prevTextPoint.Y = imageRect.Bottom - 10;
                }
                else
                {
                    prevTextPoint.X = 2;
                    prevTextPoint.Y += 10;
                }

                ft = new FormattedText(currentFixedNode.ToString(),
                    EnglishCulture,
                    FlowDirection.LeftToRight,
                    new Typeface("Courier New"),
                    8,
                    Brushes.DarkViolet,
                    dpi.PixelsPerDip);
                dc.DrawText(ft, prevTextPoint);
                continue;
            }

            if (dependencyObject is Path path)
            {
                var transform = path.TransformToAncestor(fp);
                // You can't use GetContentBounds inside OnRender
                var boundingRect = path.Data.Bounds;
                var imageRect = transform.TransformBounds(boundingRect);

                if (!imageRect.IsEmpty)
                {
                    // Image might overlap, inflate the box.
                    imageRect.Inflate(1, 1);

                    Pen pen = new(Brushes.DarkMagenta, 1.5);
                    DrawRectOutline(dc, pen, imageRect);

                    prevTextPoint.X = imageRect.Right;
                    prevTextPoint.Y = imageRect.Bottom - 10;
                }
                else
                {
                    prevTextPoint.X = 2;
                    prevTextPoint.Y += 10;
                }

                ft = new FormattedText(currentFixedNode.ToString(),
                    EnglishCulture,
                    FlowDirection.LeftToRight,
                    new Typeface("Courier New"),
                    8,
                    Brushes.DarkViolet,
                    dpi.PixelsPerDip);
                dc.DrawText(ft, prevTextPoint);
                continue;
            }

            if (dependencyObject is Glyphs glyphs)
            {
                var run = glyphs.ToGlyphRun();
                if (run != null)
                {
                    var glyphBox = run.ComputeAlignmentBox();
                    glyphBox.Offset(glyphs.OriginX, glyphs.OriginY);
                    var transform = glyphs.TransformToAncestor(fp);
                    //
                    // Draw it using the dotted red line
                    //
                    Pen pen = new(Brushes.Red, 0.5);
                    var t = transform.AffineTransform;
                    if (t != null)
                        dc.PushTransform(t);
                    else
                        dc.PushTransform(Transform.Identity);
                    DrawRectOutline(dc, pen, glyphBox);

                    prevTextPoint.X = glyphBox.Right;
                    prevTextPoint.Y = glyphBox.Bottom;
                    transform.TryTransform(prevTextPoint, out prevTextPoint);
                    dc.Pop(); // transform
                }
                else
                {
                    prevTextPoint.X = 2;
                    prevTextPoint.Y += 10;
                }

                ft = new FormattedText(currentFixedNode.ToString(),
                    EnglishCulture,
                    FlowDirection.LeftToRight,
                    new Typeface("Courier New"),
                    8,
                    Brushes.DarkViolet,
                    dpi.PixelsPerDip);
                dc.DrawText(ft, prevTextPoint);
                continue;
            }

            //
            // For anything else, there is this code to draw ...
            //
            prevTextPoint.X = 2;
            prevTextPoint.Y += 10;
            ft = new FormattedText(currentFixedNode.ToString(),
                EnglishCulture,
                FlowDirection.LeftToRight,
                new Typeface("Courier New"),
                8,
                Brushes.DarkViolet,
                dpi.PixelsPerDip);
            dc.DrawText(ft, prevTextPoint);
        }
    }


    internal void RenderFlowNode(DrawingContext dc)
    {
        FormattedText ft;
        FixedNode fixedNode;
        FixedSOMElement[] somElements;
        string ouptputString;
        FixedElement fixedElement;
        Random random = new();

        var EnglishCulture = TypeConverterHelper.InvariantEnglishUS;

        var fp = FixedTextBuilder.FixedTextContainer.FixedDocument.GetFixedPage(PageIndex);
        //
        //Iterate through flow node to draw Transparent Rect and draw its index
        //
        Point prevTextPoint = new(0, 0);
        var dpi = fp.GetDpi();
        for (var i = FlowStart.Fp; i <= FlowEnd.Fp; i++)
        {
            var fn = FixedTextBuilder.FixedFlowMap[i];
            switch (fn.Type)
            {
                case FlowNodeType.Boundary:
                case FlowNodeType.Virtual:
                    // this two cases won't happen.
                    Debug.Assert(false);
                    break;

                case FlowNodeType.Start:
                case FlowNodeType.End:
                {
                    fixedElement = fn.Cookie as FixedElement;
                    var typeString = fixedElement.Type.ToString();
                    var indexofDot = typeString.LastIndexOf('.');
                    ouptputString = $"{fn}-{typeString.AsSpan(indexofDot + 1)}";

                    ft = new FormattedText(ouptputString,
                        EnglishCulture,
                        FlowDirection.LeftToRight,
                        new Typeface("Courier New"),
                        8,
                        Brushes.DarkGreen,
                        dpi.PixelsPerDip);
                    // Ideally, for FlowNodeType.Start, this should find next FlowNode with physical location,
                    // and draw it around the physical location.
                    prevTextPoint = CreateFromLastTextPoint(prevTextPoint);

                    dc.DrawText(ft, prevTextPoint);
                    break;
                }

                case FlowNodeType.Noop:
                    ft = new FormattedText(fn.ToString(),
                        EnglishCulture,
                        FlowDirection.LeftToRight,
                        new Typeface("Courier New"),
                        8,
                        Brushes.DarkGreen,
                        dpi.PixelsPerDip);
                    prevTextPoint = CreateFromLastTextPoint(prevTextPoint);
                    dc.DrawText(ft, prevTextPoint);
                    break;

                case FlowNodeType.Run:
                    //
                    // Paint the region. The rect is the union of child glyphs.
                    //

                    Glyphs glyphs;
                    var flowRunBox = Rect.Empty;
                    Rect glyphBox;
                    somElements = FixedTextBuilder.FixedFlowMap.FlowNodes[fn.Fp].FixedSOMElements;

                    foreach (var currentSomeElement in somElements)
                    {
                        var currentFixedNode = currentSomeElement.FixedNode;
                        var startIndex = currentSomeElement.StartIndex;
                        var endIndex = currentSomeElement.EndIndex;

                        // same as (_IsBoundaryFixedNode(currentFixedNode))
                        if (currentFixedNode.Page == FixedFlowMap.FixedOrderStartPage ||
                            currentFixedNode.Page == FixedFlowMap.FixedOrderEndPage ||
                            currentFixedNode[1] == FixedFlowMap.FixedOrderStartVisual ||
                            currentFixedNode[1] == FixedFlowMap.FixedOrderEndVisual)
                            continue;

                        glyphs = fp.GetGlyphsElement(currentFixedNode);
                        Debug.Assert(glyphs != null);

                        glyphBox = FixedTextView._GetGlyphRunDesignRect(glyphs, startIndex, endIndex);
                        if (!glyphBox.IsEmpty)
                        {
                            var g = glyphs.TransformToAncestor(fp);

                            glyphBox = g.TransformBounds(glyphBox);
                        }

                        flowRunBox.Union(glyphBox);
                    }

                    if (flowRunBox.IsEmpty) Debug.Assert(false);
                    prevTextPoint.X = flowRunBox.Right;
                    prevTextPoint.Y = flowRunBox.Bottom - random.Next(15);

                    // Draw something the upper left corner of region.
                    ft = new FormattedText($"{fn}-{(int)fn.Cookie}-{somElements.Length}",
                        EnglishCulture,
                        FlowDirection.LeftToRight,
                        new Typeface("Courier New"),
                        8,
                        Brushes.DarkBlue,
                        dpi.PixelsPerDip);
                    dc.DrawText(ft, prevTextPoint);

                    Pen pen = new(Brushes.Blue, 2);
                    flowRunBox.Inflate(random.Next(3), random.Next(3));
                    DrawRectOutline(dc, pen, flowRunBox);
                    break;

                case FlowNodeType.Object:
                    //
                    // Find the mapping fixed node
                    //
                    somElements = FixedTextBuilder.FixedFlowMap.FlowNodes[fn.Fp].FixedSOMElements;

                    foreach (var currentSomeElement in somElements)
                    {
                        fixedNode = currentSomeElement.FixedNode;

                        var dependencyObject = fp.GetElement(fixedNode);

                        var image = dependencyObject as Image;
                        var path = dependencyObject as Path;

                        if (image != null || path != null)
                        {
                            Rect imageRect, boundingRect = Rect.Empty;
                            //
                            // Get Image bounding box.
                            //
                            var transform = ((Visual)dependencyObject).TransformToAncestor(fp);
                            // You can't use GetContentBounds inside OnRender
                            if (image != null)
                                boundingRect = new Rect(0, 0, image.Width, image.Height);
                            else
                                boundingRect = path.Data.Bounds;

                            if (!boundingRect.IsEmpty)
                            {
                                imageRect = transform.TransformBounds(boundingRect);

                                // Image might overlap, inflate the box.
                                imageRect.Inflate(3, 3);
                                dc.DrawRectangle(Brushes.CadetBlue, null, imageRect);

                                prevTextPoint.X = imageRect.Right;
                                prevTextPoint.Y = imageRect.Top;
                            }
                        }
                        else
                        {
                            //
                            // If the object is the Image type(that is not likey).
                            // Use the last Point to infer a comment area!
                            //
                            Debug.Assert(false);
                        }

                        fixedElement = fn.Cookie as FixedElement;
                        ft = new FormattedText(fn.ToString(),
                            EnglishCulture,
                            FlowDirection.LeftToRight,
                            new Typeface("Courier New"),
                            8,
                            Brushes.DarkGreen,
                            dpi.PixelsPerDip);
                        dc.DrawText(ft, prevTextPoint);
                    }

                    break;

                default:
                    Debug.Assert(false);
                    break;
            }
        }
    }

    internal void RenderLines(DrawingContext dc)
    {
        for (var i = 0; i < _lineResults.Length; i++)
        {
            var lineResult = _lineResults[i];

            Pen pen = new(Brushes.Red, 1);
            var layoutBox = lineResult.LayoutBox;
            dc.DrawRectangle(null, pen, layoutBox);

            var EnglishCulture = TypeConverterHelper.InvariantEnglishUS;
            var fp = FixedTextBuilder.FixedTextContainer.FixedDocument.GetFixedPage(PageIndex);
            FormattedText ft = new(i.ToString(),
                EnglishCulture,
                FlowDirection.LeftToRight,
                new Typeface("Arial"),
                10,
                Brushes.White,
                fp.GetDpi().PixelsPerDip);
            Point labelLocation = new(layoutBox.Left - 25, (layoutBox.Bottom + layoutBox.Top) / 2 - 10);
            var geom = ft.BuildHighlightGeometry(labelLocation);
            Pen backgroundPen = new(Brushes.Black, 1);
            dc.DrawGeometry(Brushes.Black, backgroundPen, geom);
            dc.DrawText(ft, labelLocation);
        }
    }

#endif

#if DEBUG
    internal FixedTextBuilder FixedTextBuilder { get; set; }

    internal FlowNode[] FlowNodes
    {
        get
        {
            if (_flowNodes == null)
            {
                List<FlowNode> nodes = new();
                //Find the start of flow nodes
                var flowCount = FixedTextBuilder.FixedFlowMap.FlowCount;
                FlowNode flowNode = null;
                var startIdx = 0;

                if (flowCount > 0)
                    do
                    {
                        flowNode = FixedTextBuilder.FixedFlowMap.FlowNodes[startIdx++];
                        if (FlowStart == flowNode) break;
                    } while (startIdx < flowCount);

                if (startIdx < flowCount)
                    do
                    {
                        flowNode = FixedTextBuilder.FixedFlowMap.FlowNodes[startIdx++];
                        nodes.Add(flowNode);
                    } while (startIdx < flowCount && FlowEnd != flowNode);

                _flowNodes = [.. nodes];
            }

            return _flowNodes;
        }
    }

    internal List<FixedNode> FixedNodes { get; set; }
#endif

    //Determines whether a point is close enough to a line when determining snap to line

#if DEBUG
    private FlowNode[] _flowNodes; //Flow nodes for this page
#endif
}