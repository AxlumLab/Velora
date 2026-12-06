// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Xml;
using MS.Internal.Documents;
using MS.Utility;
// UIElementCollection
using Path = System.Windows.Shapes.Path;

//
// Description:
//      FixedTextBuilder contains heuristics to map fixed document elements
//      into stream of flow text
//

namespace System.Windows.Documents;

internal sealed class FixedTextBuilder
{
    internal const char FLOWORDER_SEPARATOR = ' ';


    // A list of CultureInfo that are always adjacent
    internal static CultureInfo[] AdjacentLanguage =
    [
        new("zh-HANS"), // Chinese Simplified
        new("zh-HANT"), // Chinese Traditional
        new("zh-HK"), // Chinese Hong Kong SAR
        new("zh-MO"), // Chinese Macao SAR
        new("zh-CN"), // Chinese China
        new("zh-SG"), // Chinese Singapore
        new("zh-TW"), // Chinese `Taiwan
        new("ja-JP"), // Japanese
        new("ko-KR"), // Korean
        new("th-TH") // Thai
    ];

    private static bool[] _cTable =
    [
        true, //0x5BF   //Combining marks table
        false, true, true, false, // 0x5C0 - 3
        true, true, false, true, //0x5C4
        true, true, //0x6D6 - 7
        true, true, true, true, //0x6D8 - B
        true, false, false, true, //C - F
        true, true, true, true, //0x6E0 - 3
        true, false, false, true, //0x6E4 - 7
        true, false, true, true, //0x6E8 - B
        true, true //C, D
    ];


    private int _nextScopeId; // Next FlowNode ScopeId
    private List<FixedPageStructure> _pageStructures; // contain all FixedPageStructure for each page.


    internal FixedTextBuilder(FixedTextContainer container)
    {
        FixedTextContainer = container;
        _Init();
    }


    // obtained via Unicode 3.0 book: C0 Controls and Basic Latin.
    //    0x002D/0x00AD and their related characters.
    //
    // NOTE it is okay to not getting accurate list as long as
    // we deal with common cases since this is used in heuristic
    // algorithm!
    internal static ReadOnlySpan<char> HyphenSet =>
    [
        '\x002D', // Hyphen-Minus
        '\x2010', // Hyphen
        '\x2011', // Non-breaking Hyphen
        '\x2012', // Figure-dash
        '\x2013', // En-dash
        '\x2212', // Minus Sign
        '\x00AD' // Soft-Hyphen
    ];


    internal FixedFlowMap FixedFlowMap { get; private set; }
#if DEBUG
    internal FixedTextContainer FixedTextContainer { get; }
#endif


    internal static bool AlwaysAdjacent(CultureInfo ci)
    {
        foreach (var cultureInfo in AdjacentLanguage)
            if (ci.Equals(cultureInfo))
                return true;

        return false;
    }

    internal static bool IsHyphen(char target)
    {
        return HyphenSet.Contains(target);
    }

    // Space that was used in the heuristic algorithm.
    internal static bool IsSpace(char target)
    {
        // Only the regular space character is considered
        // space.
        return target == '\x0020';
    }


    // Add virtual FlowNode to represent the page
    internal void AddVirtualPage()
    {
#if DEBUG
        DocumentsTrace.FixedTextOM.Builder.Trace($"AppendVirtualPage {_pageStructures.Count}");
#endif
        FixedPageStructure pageStructure = new(_pageStructures.Count);
#if DEBUG
        pageStructure.FixedTextBuilder = this;
#endif
        _pageStructures.Add(pageStructure);

        // Insert the virtural FlowNode into the Flow Order.
        FixedFlowMap.FlowOrderInsertBefore(FixedFlowMap.FlowEndEdge, pageStructure.FlowStart);
    }


    // Making sure a page is devirtualized
    // All function that takes FixedNode as parameter and asks for FlowPosition
    // related content should call this functions first!!!
    internal bool EnsureTextOMForPage(int pageIndex)
    {
        Debug.Assert(!_IsBoundaryPage(pageIndex));
        var pageStructure = _pageStructures[pageIndex];
        if (!pageStructure.Loaded)
        {
            EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordXPS, EventTrace.Event.WClientDRXEnsureOMBegin);
            try
            {
                var page = FixedTextContainer.FixedDocument.SyncGetPage(pageIndex, false);

                if (page == null)
                    return false;

                var pageSize = FixedTextContainer.FixedDocument.ComputePageSize(page);

                page.Measure(pageSize);
                page.Arrange(new Rect(new Point(0, 0), pageSize));

                Debug.Assert(page != null);
                Debug.Assert(page.IsInitialized);

                var constructSOM = true;
                var sf = page.GetPageStructure();
                if (sf != null)
                {
                    constructSOM = false;
                    FixedDSBuilder fb = new(page, sf);
                    pageStructure.FixedDSBuilder = fb;
                }

                if (constructSOM)
                {
                    FixedSOMPageConstructor pageConstructor = new(page, pageIndex);
                    pageStructure.PageConstructor = pageConstructor;
                    pageStructure.FixedSOMPage = pageConstructor.FixedSOMPage;
                }

                DocumentsTrace.FixedTextOM.Builder.Trace("_EnsureTextOMForPage Loading...");
                _CreateFixedMappingAndElementForPage(pageStructure, page, constructSOM);

#if DEBUG
                //
                // Note: this debug verification is expensive. I have moved this code from FixedFlowMap.cs
                // to reduce the rate is is called. Now it is called after each page is constructed and might
                // still have effect on long documents and scrolling in page per stream case.
                //
                //FixedFlowMap.DebugVerifyMapping(true);
#endif
            }
            finally
            {
                EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordXPS, EventTrace.Event.WClientDRXEnsureOMEnd);
            }

            return true;
        }

#if DEBUG
        var fixedPage = FixedTextContainer.FixedDocument.SyncGetPage(pageIndex, false);
        fixedPage.FixedPageStructure = pageStructure;
#endif
        return false;
    }


    // This could return null if FixedNode is an artificial boundary node
    internal FixedPage GetFixedPage(FixedNode node)
    {
        var doc = FixedTextContainer.FixedDocument;
        return doc.SyncGetPageWithCheck(node.Page);
    }

    // This could return null if FixedNode is an artificial boundary node
    internal Glyphs GetGlyphsElement(FixedNode node)
    {
        var page = GetFixedPage(node);
        if (page != null) return page.GetGlyphsElement(node);
        return null;
    }


    // Given a fixed node, find its next/previous line
    // count:
    //      in   # of lines desired
    //      out  # of lines remaining
    // Return null if no next line
    internal FixedNode[] GetNextLine(FixedNode currentNode, bool forward, ref int count)
    {
        if (_IsBoundaryPage(currentNode.Page)) return null;

        EnsureTextOMForPage(currentNode.Page);
        var ps = _pageStructures[currentNode.Page];

        if (_IsStartVisual(currentNode[1]))
        {
            var firstLine = ps.FirstLine;
            if (firstLine == null) return null;
            currentNode = firstLine[0];
            count--;
        }
        else if (_IsEndVisual(currentNode[1]))
        {
            var lastLine = ps.LastLine;
            if (lastLine == null) return null;
            currentNode = lastLine[0];
            count--;
        }


        if (FixedFlowMap.MappingGetFixedSOMElement(currentNode, 0) is not FixedSOMTextRun run) return null;

        var lineIndex = run.LineIndex;

        return ps.GetNextLine(lineIndex, forward, ref count);
    }


    // Given a fixed node
    // Return null is cannot get line
    internal FixedNode[] GetLine(int pageIndex, Point pt)
    {
        EnsureTextOMForPage(pageIndex);
        return _pageStructures[pageIndex].FindSnapToLine(pt);
    }

    // Find first line on page
    internal FixedNode[] GetFirstLine(int pageIndex)
    {
        EnsureTextOMForPage(pageIndex);
        return _pageStructures[pageIndex].FirstLine;
    }


    // Find out flow offset given fixed position
    internal FlowPosition CreateFlowPosition(FixedPosition fixedPosition)
    {
        // make sure page has been loaded
        EnsureTextOMForPage(fixedPosition.Page);

        var element = FixedFlowMap.MappingGetFixedSOMElement(fixedPosition.Node, fixedPosition.Offset);
        if (element != null)
        {
            var flow = element.FlowNode;
            var fixedOffset = fixedPosition.Offset;
            if (element is FixedSOMTextRun run && run.IsReversed)
                fixedOffset = run.EndIndex - run.StartIndex - fixedOffset;
            var offset = element.OffsetInFlowNode + fixedOffset - element.StartIndex;
            return new FlowPosition(FixedTextContainer, flow, offset);
        }

        return null;
    }


    internal FlowPosition GetPageStartFlowPosition(int pageIndex)
    {
        EnsureTextOMForPage(pageIndex);

        var fn = _pageStructures[pageIndex].FlowStart;
        // Remove this assert once we start supporting element across page bounary
        Debug.Assert(fn.Type == FlowNodeType.Start);
        return new FlowPosition(FixedTextContainer, fn, 0);
    }


    internal FlowPosition GetPageEndFlowPosition(int pageIndex)
    {
        EnsureTextOMForPage(pageIndex);

        // Remove this assert once we start supporting element across page bounary
        var fn = _pageStructures[pageIndex].FlowEnd;
        return new FlowPosition(FixedTextContainer, fn, 1);
    }


    // This function can handle flow nodes that are mapped to fixed nodes (Object or Run type) and start and end nodes
    internal bool GetFixedPosition(FlowPosition position, LogicalDirection textdir, out FixedPosition fixedp)
    {
        // Currently broken on empty page and on start/end flow nodes!
        // Init out parameter
        fixedp = new FixedPosition(FixedFlowMap.FixedStartEdge, 0);


        position.GetFlowNode(textdir, out var flow, out var flowOffset);
        var fixes = flow.FixedSOMElements;
        if (fixes == null) return false;

        int loIndex = 0, hiIndex = fixes.Length - 1;
        while (hiIndex > loIndex)
        {
            var index = (hiIndex + loIndex + 1) >> 1; // middle, round up -- guarantee hiIndex >= index > loIndex
            if (fixes[index].OffsetInFlowNode > flowOffset)
                hiIndex = index - 1;
            else
                loIndex = index;
        }

        var element = fixes[loIndex];
        FixedSOMTextRun run;

        if (loIndex > 0 &&
            textdir == LogicalDirection.Backward &&
            element.OffsetInFlowNode == flowOffset)
        {
            //check if we should really be in the prior element
            var last = fixes[loIndex - 1];
            var offsetInLast = flowOffset - last.OffsetInFlowNode + last.StartIndex;

            if (offsetInLast == last.EndIndex)
            {
                run = last as FixedSOMTextRun;
                if (run != null && run.IsReversed) offsetInLast = run.EndIndex - run.StartIndex - offsetInLast;
                fixedp = new FixedPosition(last.FixedNode, offsetInLast);
                return true;
            }
        }

        run = element as FixedSOMTextRun;
        var fixedOffset = flowOffset - element.OffsetInFlowNode + element.StartIndex;
        if (run != null && run.IsReversed) fixedOffset = run.EndIndex - run.StartIndex - fixedOffset;
        fixedp = new FixedPosition(element.FixedNode, fixedOffset);
        return true;
    }


    // Find out fixed node given flow positions
    internal bool GetFixedNodesForFlowRange(FlowPosition pStart,
        FlowPosition pEnd,
        out FixedSOMElement[] somElements,
        out int firstElementStart,
        out int lastElementEnd)
    {
        Debug.Assert(pStart.CompareTo(pEnd) < 0);
        somElements = null;
        firstElementStart = 0;
        lastElementEnd = 0;

        var charStart = 0;
        var charEnd = -1;


        pStart.GetFlowNodes(pEnd, out var flowNodes, out var offsetStart, out var offsetEnd);
        if (flowNodes.Length <= 0) return false;

        ArrayList ar = new();
        var flowStart = flowNodes[0];
        var flowEnd = flowNodes[^1];

        foreach (var flowScan in flowNodes)
        {
            var skipBefore = 0;
            var stopAt = int.MaxValue;
            if (flowScan == flowStart) skipBefore = offsetStart;

            if (flowScan == flowEnd) stopAt = offsetEnd;

            if (flowScan.Type == FlowNodeType.Object)
            {
                var fixes = flowScan.FixedSOMElements;
                Debug.Assert(fixes.Length == 1);
                ar.Add(fixes[0]);
            }

            if (flowScan.Type == FlowNodeType.Run)
            {
                var fixes = flowScan.FixedSOMElements;
                foreach (var element in fixes)
                {
                    var startIndex = element.OffsetInFlowNode;
                    if (startIndex >= stopAt) break;

                    var endIndex = startIndex + element.EndIndex - element.StartIndex;
                    if (endIndex <= skipBefore) continue;

                    ar.Add(element);

                    if (skipBefore >= startIndex && flowScan == flowStart)
                        charStart = element.StartIndex + skipBefore - startIndex;

                    if (stopAt <= endIndex && flowScan == flowEnd)
                    {
                        charEnd = element.StartIndex + stopAt - startIndex;
                        break;
                    }

                    if (stopAt == endIndex + 1)
                        charEnd = element.EndIndex; //in case this ends at beginning of next node
                }
            } //endofifrun
        } //endofforeach FlowNode

        // This array could be empty! (Maybe...)  Broken if it is.
        somElements = (FixedSOMElement[])ar.ToArray(typeof(FixedSOMElement));
        if (somElements.Length == 0) return false;

        if (flowStart.Type == FlowNodeType.Object)
            // Image
            firstElementStart = offsetStart;
        else
            firstElementStart = charStart;
        if (flowEnd.Type == FlowNodeType.Object)
            lastElementEnd = offsetEnd;
        else
            lastElementEnd = charEnd;

        return true;
    }


    // Helper function to retrieve text from FixedNodes that are mapped
    // to a flow run represented by a FlowPosition.
    internal string GetFlowText(FlowNode flowNode)
    {
        Debug.Assert(flowNode.Type == FlowNodeType.Run);

        StringBuilder sb = new();
        var fixes = flowNode.FixedSOMElements;
        Debug.Assert(flowNode.Type == FlowNodeType.Run);
        Debug.Assert(fixes != null);

        foreach (FixedSOMTextRun element in fixes) sb.Append(element.Text);
        return sb.ToString();
    }

    internal static bool MostlyRTL(string s)
    {
        var RTL = 0;
        var LTR = 0;
        foreach (var c in s)
            if (_IsRTL(c))
                RTL++;
            else if (c != ' ') LTR++;

        return RTL > 0 && (LTR == 0 || RTL / LTR >= 2);
    }

    //Decides whether two lines specified by line heights and a vertical distance between them is considered on the same line
    //verticalDistance needs to be passed as top of line2 - top of line 1
    internal static bool IsSameLine(double verticalDistance, double fontSize1, double fontSize2)
    {
        // According to spec for rubber band selection, to adjacent Glyphs are on same line if they have 50% overlap
        var smallSize = fontSize1 < fontSize2 ? fontSize1 : fontSize2;
        var overlap = verticalDistance > 0 ? fontSize1 - verticalDistance : fontSize2 + verticalDistance;
        return overlap / smallSize > .5;
    }

    // Design Note (ZhenbinX - 2004/11/15) - Heuristic to test if two FixedSOMTextRun adjacent
    // in geometry for the purpose of adding additional separator into non-adjacent runs.
    // This algorithm bias toward NOT adding separator. The reason is artifically breaking
    // a word is more annoying than missing a space between words.
    //
    // The following steps are applied in order:
    // 1. If the two TextRun belong to two different languages, they are not
    //    adjacent. (A separator is needed)
    // 2. If the TextRun belongs to a language that does not use space as separator,
    //    they are always adjacent. (Need additional input about Bidi and complext
    //    script here. Currently NOT adjacent).
    // 3. If the two TextRuns belong to two different lines, they are NOT adjacent
    //    unless the end of the previous GlyphRun is HYPHEN.
    // 3. For TextRuns on the same line:
    //    a. If the last character of the previous run is SPACE, they are adjacent.
    //    b. If they are in different Bidi embedding level, they are NOT adjacent.
    //    c. If the distance between their InkBoundingBox is greater than 1/4 of
    //       the BoundingBox of the preceeding GlyphRun, they are NOT adjacent.
    //       (This can be tweaked to use step function in the future!).
    // All others are adjacent Glyphs!
    //
    internal static bool IsNonContiguous(CultureInfo ciPrev,
        CultureInfo ciCurrent,
        bool isSidewaysPrev,
        bool isSidewaysCurrent,
        string strPrev,
        string strCurrent,
        GlyphComparison comparison)

    {
        if (ciPrev != ciCurrent) return true;
        if (AlwaysAdjacent(ciPrev)) return false;


        if (isSidewaysPrev != isSidewaysCurrent) return true; // not adjacent

        if (strPrev.Length == 0 || strCurrent.Length == 0) return false; // adjacent

        if (!isSidewaysPrev)
        {
            // Horizontal Lines
            var textLength = strPrev.Length;
            var lastChar = strPrev[textLength - 1];

            if (IsSpace(lastChar)) return false; // adjacent

            if (comparison is GlyphComparison.DifferentLine or
                GlyphComparison.Unknown)
            {
                // Different Line
                if (!IsHyphen(lastChar)) return true; // non adjacent
            }
            else
            {
                return comparison != GlyphComparison.Adjacent;
            }
        }

        return false; // Default is adjacent
    }


    private void _Init()
    {
        // Initialize Id
        _nextScopeId = FixedFlowMap.FlowOrderScopeIdStart;

        // Create empty mapping
        FixedFlowMap = new FixedFlowMap();

        //
        _pageStructures = new List<FixedPageStructure>();
    }

    // Heuristics
    //
    // Design Note (ZhenbinX):
    //      Page boundary is artificially represented by a pair
    //      of FixedNodes. Start of Page uses int.MinValue as
    //      its glyphs index, while End of Page uses int.MaxValue
    //      as its glyphs index.  All users of FixedNode needs
    //      to be aware of such articifical index and special case
    //      so that the "fake" glyphs indice are not used to access
    //      children.  One should always use FixedPage.GetGlyphs
    //      instead of using FixedPage's logical children collection
    //      directly, and should always check for possible null return.
    //
    //      The page boundaries, however, are mapped to a FlowNodeType.Run
    //      instead of any other FlowNodeType.  This is to be
    //      consistent with the general principal that non-run type
    //      FlowNode has no corresponding FixedNode.
    //
    //      Each FlowNode, if it is of type FlowNodeType.Run, contains
    //      a cookie that is the run length.

    // Helper function for efficient creation of FixedNode used during pre-order walking.
    // current index is @ childIndex
    // depending on nesting level, the prefix can be hold at
    //      1. no prefix (level1)
    //      2. level1Index
    //      3. pathPrefix.
    //
    private FixedNode _NewFixedNode(int pageIndex, int nestingLevel, int level1Index, int[] pathPrefix, int childIndex)
    {
        if (nestingLevel == 1) return FixedNode.Create(pageIndex, nestingLevel, childIndex, -1, null);

        if (nestingLevel == 2) return FixedNode.Create(pageIndex, nestingLevel, level1Index, childIndex, null);

        // For deeply nested path, we need to append current childIndex to a pathPrefix
        // to form the entire childPath.
        Debug.Assert(pathPrefix != null);
        var newPath = new int[pathPrefix.Length + 1];
        pathPrefix.CopyTo(newPath, 0);
        newPath[^1] = childIndex;
        return FixedNode.Create(pageIndex, nestingLevel, -1, -1, newPath);
    }


    // Helper function to get Paths with ImageBrushes
    private bool _IsImage(object o)
    {
        if (o is Path p) return p.Fill is ImageBrush && p.Data != null;
        return o is Image;
    }


    private bool _IsNonContiguous(FixedSOMTextRun prevRun, FixedSOMTextRun currentRun, GlyphComparison comparison)
    {
        Debug.Assert(prevRun != null);
        Debug.Assert(currentRun != null);

        if (prevRun.FixedNode == currentRun.FixedNode) return currentRun.StartIndex != prevRun.EndIndex;

        return IsNonContiguous(prevRun.CultureInfo,
            currentRun.CultureInfo,
            prevRun.IsSideways,
            currentRun.IsSideways,
            prevRun.Text,
            currentRun.Text,
            comparison);
    }

    private GlyphComparison _CompareGlyphs(Glyphs glyph1, Glyphs glyph2)
    {
        var comparison = GlyphComparison.DifferentLine;
        if (glyph1 == glyph2)
        {
            comparison = GlyphComparison.SameLine;
        }
        else if (glyph1 != null && glyph2 != null)
        {
            var run1 = glyph1.ToGlyphRun();
            var run2 = glyph2.ToGlyphRun();
            if (run1 != null && run2 != null)
            {
                var box1 = run1.ComputeAlignmentBox();
                box1.Offset(glyph1.OriginX, glyph1.OriginY);
                var box2 = run2.ComputeAlignmentBox();
                box2.Offset(glyph2.OriginX, glyph2.OriginY);

                var LTR1 = (glyph1.BidiLevel & 1) == 0;
                var LTR2 = (glyph2.BidiLevel & 1) == 0;

                var transform = glyph2.TransformToVisual(glyph1);
                var prevPt = LTR1 ? box1.TopRight : box1.TopLeft;
                var currentPt = LTR2 ? box2.TopLeft : box2.TopRight;
                transform?.TryTransform(currentPt, out currentPt);

                if (IsSameLine(currentPt.Y - prevPt.Y, box1.Height, box2.Height))
                {
                    comparison = GlyphComparison.SameLine;
                    if (LTR1 == LTR2)
                    {
                        var xDistance = Math.Abs(currentPt.X - prevPt.X);
                        var maxHeight = Math.Max(box1.Height, box2.Height);

                        if (xDistance / maxHeight < .05) comparison = GlyphComparison.Adjacent;
                    }
                }
            }
        }

        return comparison;
    }

    // Apply heuristics
    // Create FlowNode structure
    // Create Fixed to Flow mapping
    // Create FixedElement
    private void _CreateFixedMappingAndElementForPage(FixedPageStructure pageStructure, FixedPage page,
        bool constructSOM)
    {
        List<FixedNode> fixedNodes = new();
        _GetFixedNodes(pageStructure,
            page.Children,
            1,
            -1,
            null,
            constructSOM,
            fixedNodes,
            Matrix.Identity);

        FlowModelBuilder flowBuilder = new(this, pageStructure, page);
        flowBuilder.FindHyperlinkPaths(page);

        if (constructSOM)
        {
            pageStructure.FixedSOMPage.MarkupOrder = fixedNodes;
            pageStructure.ConstructFixedSOMPage(fixedNodes);


            _CreateFlowNodes(pageStructure.FixedSOMPage, flowBuilder);
            pageStructure.PageConstructor = null;
        }
        else
        {
            pageStructure.FixedDSBuilder.ConstructFlowNodes(flowBuilder, fixedNodes);
        }

        flowBuilder.FinishMapping();

#if DEBUG
        pageStructure.FixedNodes = fixedNodes;
        //flowBuilder.DumpToFile("FlowDump_Page_" + pageStructure.PageIndex.ToString() + ".xml");
#endif
    }

    private void _GetFixedNodes(
        FixedPageStructure pageStructure,
        IEnumerable oneLevel,
        int nestingLevel, // the level of nesting
        int level1Index, // if nesting level == 2, this is leve1 1 index
        int[] pathPrefix, // if nesting level > 2, this is used to represent prefix, otherwise it is null
        bool constructLines,
        List<FixedNode> fixedNodes, // start empty, nodes will be added to this list
        Matrix transform
    )
    {
        var pageIndex = pageStructure.PageIndex;

        DocumentsTrace.FixedTextOM.Builder.Trace($"_FlowOrderAnalysis P{pageIndex}-L[{pageIndex}]");

        var currentScopeId = _NewScopeId();

        // Create per run fixed nodes
        IFrameworkInputElement namedNode;

        var childIndex = 0;
        var elements = oneLevel.GetEnumerator();
        while (elements.MoveNext())
        {
            if (!constructLines)
            {
                namedNode = elements.Current as IFrameworkInputElement;
                if (namedNode != null && namedNode.Name != null && namedNode.Name.Length != 0)
                    pageStructure.FixedDSBuilder.BuildNameHashTable(namedNode.Name,
                        elements.Current as UIElement,
                        fixedNodes.Count);
            }

            if (_IsImage(elements.Current) ||
                (elements.Current is Glyphs && (elements.Current as Glyphs).MeasurementGlyphRun != null))
            {
                fixedNodes.Add(
                    _NewFixedNode(pageIndex, nestingLevel, level1Index, pathPrefix, childIndex)
                );
                // GlyphRuns are non contiguous due to Image
            }
            else if (constructLines && elements.Current is Path)
            {
                pageStructure.PageConstructor.ProcessPath(elements.Current as Path, transform);
            }
            else if (elements.Current is Canvas)
            {
                var localTransform = Transform.Identity;

                // Drill down to next level
                IEnumerable children;

                var canvas = elements.Current as Canvas;

                children = canvas.Children;
                localTransform = canvas.RenderTransform;

                localTransform ??= Transform.Identity;

                if (children != null)
                {
                    int[] newPathPrefix = null;
                    if (nestingLevel >= 2)
                    {
                        // anything more than two level deep, we need to use path array
                        if (nestingLevel == 2)
                        {
                            Debug.Assert(pathPrefix == null);
                            Debug.Assert(level1Index >= 0);
                            newPathPrefix = new int[2];
                            newPathPrefix[0] = level1Index;
                        }
                        else
                        {
                            newPathPrefix = new int[pathPrefix.Length + 1];
                            pathPrefix.CopyTo(newPathPrefix, 0);
                        }

                        // Append the childIndex to newPathPrefix.
                        Debug.Assert(newPathPrefix != null);
                        newPathPrefix[^1] = childIndex;
                    }
#if DEBUG
                    else
                    {
                        Debug.Assert(pathPrefix == null && newPathPrefix == null);
                    }
#endif
                    _GetFixedNodes(
                        pageStructure,
                        children,
                        nestingLevel + 1, // go to next nesting level
                        nestingLevel == 1 ? childIndex : -1, // use this index if we are going from 1 to 2
                        newPathPrefix, // otherwise use this path prefix
                        constructLines,
                        fixedNodes,
                        localTransform.Value * transform
                    );
                } //endofElementIsCanvas
            }

            childIndex++;
        }
    }

    private void _CreateFlowNodes(FixedSOMPage somPage, FlowModelBuilder flowBuilder)
    {
        flowBuilder.AddStartNode(FixedElement.ElementType.Section);
        somPage.SetRTFProperties(flowBuilder.FixedElement);

        foreach (FixedSOMContainer container in somPage.SemanticBoxes) _CreateFlowNodes(container, flowBuilder);

        //Add the remaining hyperlinks at the end of the page
        flowBuilder.AddLeftoverHyperlinks();

        flowBuilder.AddEndNode();
    }


    //We will need to have a special case for an empty page
    private void _CreateFlowNodes(FixedSOMContainer node, FlowModelBuilder flowBuilder)
    {
        var elementsForNode = node.ElementTypes;
        foreach (var type in elementsForNode)
        {
            flowBuilder.AddStartNode(type);
            node.SetRTFProperties(flowBuilder.FixedElement);
        }


        var children = node.SemanticBoxes;

        foreach (var box in children)
            if (box is FixedSOMElement)
                flowBuilder.AddElement((FixedSOMElement)box);
            else if (box is FixedSOMContainer)
                _CreateFlowNodes((FixedSOMContainer)box, flowBuilder);
            else
                Debug.Assert(false);

        foreach (var type in elementsForNode) flowBuilder.AddEndNode();
    }


    private bool _IsStartVisual(int visualIndex)
    {
        return visualIndex == FixedFlowMap.FixedOrderStartVisual;
    }

    private bool _IsEndVisual(int visualIndex)
    {
        return visualIndex == FixedFlowMap.FixedOrderEndVisual;
    }

    private bool _IsBoundaryPage(int pageIndex)
    {
        return pageIndex is FixedFlowMap.FixedOrderStartPage
            or FixedFlowMap.FixedOrderEndPage;
    }

    // Advance the scope ID -- called when a new flow scope is needed.
    // the scope ID is used to identify the flow scope in flow order.
    //
    // For instance:
    //  <Start Id=1> <TextRun Id=1> <Image Id=2> <TextRun Id=1> <TextRun Id=1> <End Id=1>
    // All Id =1 consists of one scope while Id=2 opens a new scope (in this case a nested scope).
    //
    private int _NewScopeId()
    {
        return _nextScopeId++;
    }


    private static bool _IsRTL(char c)
    {
        /*return (c > 0x590 && c < 0x780) ||
            (c >= 0xFB1D && c <= 0xFDFD) ||
            (c >= 0xFE70 && c <= 0xFEFC);*/
        return c is >= (char)0x5D0 and <= (char)0x60B or
            (char)0x60D or
            >= (char)0x61B and <= (char)0x64A or
            >= (char)0x66D and <= (char)0x6D5 and not (char)0x670 or
            (char)0x6DD or (char)0x6E5 or (char)0x6E6 or
            (char)0x6EE or (char)0x6EF or
            >= (char)0x6FA and <= (char)0x70D or
            (char)0x710 or >= (char)0x712 and <= (char)0x72F or
            >= (char)0x74D and <= (char)0x7A5 or (char)0x7B1 or
            (char)0xFB1D or >= (char)0xFB1F and <= (char)0xFD3D and not (char)0xFB29 or
            >= (char)0xFD50 and <= (char)0xFDFC or >= (char)0xFE70 and <= (char)0xFEFC;
    }


    internal sealed class FlowModelBuilder
    {
        private readonly FixedTextBuilder _builder;
        private readonly FixedTextContainer _container;
        private readonly Stack _endNodes;
        private readonly Stack _fixedElements;
        private readonly List<FixedNode> _fixedNodes;
        private readonly FixedPage _fixedPage;
        private readonly List<FlowNode> _flowNodes;
        private readonly List<FixedLineResult> _lineResults;
        private readonly LogicalHyperlinkContainer _logicalHyperlinkContainer;
        private readonly FixedFlowMap _mapping;
        private readonly List<FixedNode> _nodesInLine;

        private readonly int _pageIndex;
        private readonly FixedPageStructure _pageStructure;
        private readonly List<FixedSOMTextRun> _textRuns;
        private Uri _currentNavUri;
        private FixedSOMTextRun _currentRun;
        private Glyphs _lastGlyphs;
        private Rect _lineLayoutBox;

        public FlowModelBuilder(FixedTextBuilder builder, FixedPageStructure pageStructure, FixedPage page)
        {
            _builder = builder;
            _container = builder.FixedTextContainer;
            _pageIndex = pageStructure.PageIndex;
            _textRuns = new List<FixedSOMTextRun>();
            _flowNodes = new List<FlowNode>();
            _fixedNodes = new List<FixedNode>();
            _nodesInLine = new List<FixedNode>();
            _lineResults = new List<FixedLineResult>();
            _endNodes = new Stack();
            _fixedElements = new Stack();
            _mapping = builder.FixedFlowMap;
            _pageStructure = pageStructure;
            FixedElement = _container.ContainerElement;
            _lineLayoutBox = Rect.Empty;
            _logicalHyperlinkContainer = new LogicalHyperlinkContainer();
            _fixedPage = page;
#if DEBUG
            _dumpDoc = new XmlDocument();
            _currentDumpNode = _dumpDoc.CreateElement("FlowModel");
            _dumpDoc.AppendChild(_currentDumpNode);
#endif
        }

        public FixedElement FixedElement { get; private set; }


        public void FindHyperlinkPaths(FrameworkElement elem)
        {
            //we are only interested in hyperlinks created by putting Path on top of a Gyphs element

            Debug.Assert(elem is FixedPage or Canvas);
            var children = LogicalTreeHelper.GetChildren(elem);

            foreach (UIElement child in children)
            {
                if (child is Canvas canvas) FindHyperlinkPaths(canvas);

                if (child is not Path || ((Path)child).Fill is ImageBrush)
                    // ignore these, these are content
                    continue;

                var navUri = FixedPage.GetNavigateUri(child);

                if (navUri != null && ((Path)child).Data != null)
                {
                    var geom = ((Path)child).Data;
                    if (child.TransformToAncestor(_fixedPage) is Transform trans && !trans.Value.IsIdentity)
                    {
                        geom = PathGeometry.CreateFromGeometry(geom);
                        geom.Transform = trans;
                    }

                    _logicalHyperlinkContainer.AddLogicalHyperlink(navUri, geom, child);
                }
            }
        }

        public void AddLeftoverHyperlinks()
        {
            foreach (var hyperlink in _logicalHyperlinkContainer)
                if (!hyperlink.Used)
                {
                    _AddStartNode(FixedElement.ElementType.Paragraph);
                    _AddStartNode(FixedElement.ElementType.Hyperlink);
                    FixedElement.SetValue(Hyperlink.NavigateUriProperty, hyperlink.Uri);
                    FixedElement.SetValue(FixedElement.HelpTextProperty,
                        (string)hyperlink.UIElement.GetValue(AutomationProperties.HelpTextProperty));
                    FixedElement.SetValue(FixedElement.NameProperty,
                        (string)hyperlink.UIElement.GetValue(AutomationProperties.NameProperty));
                    _AddEndNode();
                    _AddEndNode();
                }
        }

        //Use this for start tags
        public void AddStartNode(FixedElement.ElementType type)
        {
            _FinishTextRun(true);
            _FinishHyperlink();
            _AddStartNode(type);
        }

        public void AddEndNode()
        {
            _FinishTextRun(false);
            _FinishHyperlink();
            _AddEndNode();
        }

        //Use this for images and text runs -- generates necessary flow nodes
        public void AddElement(FixedSOMElement element)
        {
            var page = _builder.GetFixedPage(element.FixedNode);
            var navUri = _logicalHyperlinkContainer.GetUri(element, page, out var shadowHyperlink);
            if (element is FixedSOMTextRun)
            {
                // Will add code to get font info for rich copy here
                var run = element as FixedSOMTextRun;
                var createNewRun = _currentRun == null || !run.HasSameRichProperties(_currentRun)
                                                       || navUri != _currentNavUri || (navUri != null &&
                                                           navUri.ToString() != _currentNavUri.ToString());

                if (createNewRun)
                {
                    if (_currentRun != null)
                    {
                        //Close existing inline tag
                        var parent = run.FixedBlock;

                        var lastRun = _textRuns[^1];

                        var currentRunGlyph = _builder.GetGlyphsElement(lastRun.FixedNode);
                        var glyphs = _builder.GetGlyphsElement(run.FixedNode);

                        var comparison = _builder._CompareGlyphs(currentRunGlyph, glyphs);

                        var addSpace = false;
                        if (_builder._IsNonContiguous(lastRun, run, comparison)) addSpace = true;

                        _FinishTextRun(addSpace);
                    }

                    _SetHyperlink(navUri, run.FixedNode, shadowHyperlink);
                    //Open new Run tag and set RTF props

                    _AddStartNode(FixedElement.ElementType.Run);
                    run.SetRTFProperties(FixedElement);
                    _currentRun = run;
                }

                _textRuns.Add((FixedSOMTextRun)element);
                if (_fixedNodes.Count == 0 || _fixedNodes[^1] != element.FixedNode) _fixedNodes.Add(element.FixedNode);
            }
            else if (element is FixedSOMImage image)
            {
                _FinishTextRun(true);
                _SetHyperlink(navUri, image.FixedNode, shadowHyperlink);

                _AddStartNode(FixedElement.ElementType.InlineUIContainer);

                FlowNode flowImageNode = new(_NewScopeId(), FlowNodeType.Object, null);
                // Create a new FixedElement to represent this new node.
                _container.OnNewFlowElement(FixedElement,
                    FixedElement.ElementType.Object,
                    new FlowPosition(_container, flowImageNode, 0),
                    new FlowPosition(_container, flowImageNode, 1),
                    image.Source,
                    _pageIndex
                );


                _flowNodes.Add(flowImageNode);

                // Do fixed/flow mapping for image
                element.FlowNode = flowImageNode;
                flowImageNode.FixedSOMElements = [element];
                _mapping.AddFixedElement(element);
                // Do we need this?
                _fixedNodes.Add(element.FixedNode);

                //copy automation properties
                var fElement = (FixedElement)flowImageNode.Cookie;
                fElement.SetValue(FixedElement.NameProperty, image.Name);
                fElement.SetValue(FixedElement.HelpTextProperty, image.HelpText);

                _AddEndNode();
            }
            else
            {
                Debug.Assert(false);
            }
        }

        public void FinishMapping()
        {
            _FinishLine();
            _mapping.MappingReplace(_pageStructure.FlowStart, _flowNodes);
            _pageStructure.SetFlowBoundary(_flowNodes[0], _flowNodes[^1]);
            _pageStructure.SetupLineResults([.. _lineResults]);
        }

        private void _AddStartNode(FixedElement.ElementType type)
        {
            FlowNode startNode = new(_NewScopeId(), FlowNodeType.Start, _pageIndex);
            FlowNode endNode = new(_NewScopeId(), FlowNodeType.End, _pageIndex);
            // add fixed element
            _container.OnNewFlowElement(FixedElement, //_container.ContainerElement,
                type,
                new FlowPosition(_container, startNode, 1),
                new FlowPosition(_container, endNode, 0),
                null,
                _pageIndex
            );
            // Create fixed element
            _fixedElements.Push(FixedElement);
            FixedElement = (FixedElement)startNode.Cookie;
            _flowNodes.Add(startNode);
            _endNodes.Push(endNode);
#if DEBUG
            DumpFlowNode(startNode);
#endif
        }

        private void _AddEndNode()
        {
            _flowNodes.Add((FlowNode)_endNodes.Pop());
            FixedElement = (FixedElement)_fixedElements.Pop();
#if DEBUG
            _currentDumpNode = (XmlElement)_currentDumpNode.ParentNode;
#endif
        }

        private void _FinishTextRun(bool addSpace)
        {
            if (_textRuns.Count > 0)
            {
                var textRunLength = 0;
                FixedSOMTextRun run = null;
                for (var i = 0; i < _textRuns.Count; i++)
                {
                    run = _textRuns[i];
                    var glyphs = _builder.GetGlyphsElement(run.FixedNode);
                    var comparison = _builder._CompareGlyphs(_lastGlyphs, glyphs);

                    if (comparison == GlyphComparison.DifferentLine) _FinishLine();

                    _lastGlyphs = glyphs;

                    _lineLayoutBox.Union(run.BoundingRect);
                    run.LineIndex = _lineResults.Count;
                    if (_nodesInLine.Count == 0 || _nodesInLine[^1] != run.FixedNode) _nodesInLine.Add(run.FixedNode);

                    textRunLength += run.EndIndex - run.StartIndex;
                    Debug.Assert(run.EndIndex - run.StartIndex == run.Text.Length);

                    if (i > 0 && _builder._IsNonContiguous(_textRuns[i - 1], run, comparison))
                    {
                        _textRuns[i - 1].Text = $"{_textRuns[i - 1].Text} ";
                        textRunLength++;
                    }
                }

                if (addSpace && run.Text.Length > 0 && !run.Text.EndsWith(" ", StringComparison.Ordinal) &&
                    !IsHyphen(run.Text[^1]))
                {
                    run.Text = $"{run.Text} ";
                    textRunLength++;
                }

                if (textRunLength != 0)
                {
                    FlowNode flowNodeRun = new(_NewScopeId(), FlowNodeType.Run, textRunLength)
                    {
                        // Add list of text runs to flow node
                        FixedSOMElements = _textRuns.ToArray()
                    };

                    var offset = 0;

                    foreach (var textRun in _textRuns)
                    {
                        textRun.FlowNode = flowNodeRun;
                        textRun.OffsetInFlowNode = offset;
                        _mapping.AddFixedElement(textRun);

                        offset += textRun.Text.Length;
                    }

                    //Debug.Assert(offset == textRunLength);

                    _flowNodes.Add(flowNodeRun);
#if DEBUG
                    DumpFlowNode(flowNodeRun);
#endif

                    // clear the list
                    _textRuns.Clear();
                }
            }

            //Close the inline tag if any
            if (_currentRun != null)
            {
                _AddEndNode();
                _currentRun = null;
            }
        }

        private void _FinishHyperlink()
        {
            if (_currentNavUri != null)
            {
                _AddEndNode(); // </Hyperlink>
                _currentNavUri = null;
            }
        }

        private void _SetHyperlink(Uri navUri, FixedNode node, UIElement shadowHyperlink)
        {
            if (navUri != _currentNavUri || (navUri != null && navUri.ToString() != _currentNavUri.ToString()))
            {
                if (_currentNavUri != null) _AddEndNode(); // </Hyperlink>

                if (navUri != null)
                {
                    _AddStartNode(FixedElement.ElementType.Hyperlink);
                    FixedElement.SetValue(Hyperlink.NavigateUriProperty, navUri);
                    var uiElement = _fixedPage.GetElement(node) as UIElement;
                    Debug.Assert(uiElement != null);
                    if (uiElement != null)
                    {
                        FixedElement.SetValue(FixedElement.HelpTextProperty,
                            (string)uiElement.GetValue(AutomationProperties.HelpTextProperty));
                        FixedElement.SetValue(FixedElement.NameProperty,
                            (string)uiElement.GetValue(AutomationProperties.NameProperty));
                        if (shadowHyperlink != null) _logicalHyperlinkContainer.MarkAsUsed(shadowHyperlink);
                    }
                }

                _currentNavUri = navUri;
            }
        }

        private void _FinishLine()
        {
            if (_nodesInLine.Count > 0)
            {
                FixedLineResult newLineResult = new([.. _nodesInLine], _lineLayoutBox);
                Debug.Assert(newLineResult != null);

                _lineResults.Add(newLineResult);

                _nodesInLine.Clear();
                _lineLayoutBox = Rect.Empty;
            }
        }

        private int _NewScopeId()
        {
            return _builder._nextScopeId++;
        }

        private sealed class LogicalHyperlink
        {
            public LogicalHyperlink(Uri uri, Geometry geom, UIElement uiElement)
            {
                UIElement = uiElement;
                Uri = uri;
                Geometry = geom;
                BoundingRect = geom.Bounds; //Get bounding rect
                Used = false;
            }

            public Uri Uri { get; }

            public Geometry Geometry { get; }

            public Rect BoundingRect { get; }

            public UIElement UIElement { get; }

            public bool Used { get; set; }
        }

        private sealed class LogicalHyperlinkContainer : IEnumerable<LogicalHyperlink>
        {
            private readonly List<LogicalHyperlink> _hyperlinks;

            public LogicalHyperlinkContainer()
            {
                _hyperlinks = new List<LogicalHyperlink>();
            }

            IEnumerator<LogicalHyperlink> IEnumerable<LogicalHyperlink>.GetEnumerator()
            {
                return _hyperlinks.GetEnumerator();
            }

            IEnumerator IEnumerable.GetEnumerator()
            {
                return _hyperlinks.GetEnumerator();
            }

            public void AddLogicalHyperlink(Uri uri, Geometry geometry, UIElement uiElement)
            {
                LogicalHyperlink hyperlink = new(uri, geometry, uiElement);
                _hyperlinks.Add(hyperlink);
            }

            //Returns a Uri that is associated with a SOMElement if there is one
            //Also returns the actual UIElement as an output variable if a Path with NavigateUri
            //is used to make this SOMElement look like an actual hyperlink
            public Uri GetUri(FixedSOMElement element, FixedPage p, out UIElement shadowElement)
            {
                shadowElement = null;
                if (p.GetElement(element.FixedNode) is not UIElement e)
                {
                    Debug.Assert(false);
                    return null;
                }

                LogicalHyperlink logicalHyperlink = null;
                var relUri = FixedPage.GetNavigateUri(e);
                if (relUri == null && _hyperlinks.Count > 0)
                {
                    var t = e.TransformToAncestor(p) as Transform;
                    Geometry g;
                    if (e is Glyphs)
                    {
                        var run = ((Glyphs)e).ToGlyphRun();
                        var designRect = run.ComputeAlignmentBox();
                        designRect.Offset(run.BaselineOrigin.X, run.BaselineOrigin.Y);

                        g = new RectangleGeometry(designRect);
                    }
                    else if (e is Path)
                    {
                        g = ((Path)e).Data;
                    }
                    else
                    {
                        Debug.Assert(e is Image);
                        var im = (Image)e;
                        g = new RectangleGeometry(new Rect(0, 0, im.Width, im.Height));
                    }

                    logicalHyperlink = _GetHyperlinkFromGeometry(g, t);
                    if (logicalHyperlink != null)
                    {
                        relUri = logicalHyperlink.Uri;
                        shadowElement = logicalHyperlink.UIElement;
                    }
                }

                if (relUri == null) return null;

                return FixedPage.GetLinkUri(p, relUri);
            }


            //Marks the hyperlink associated with a specific UIElement as "used"
            public void MarkAsUsed(UIElement uiElement)
            {
                for (var i = 0; i < _hyperlinks.Count; i++)
                {
                    var hyperlink = _hyperlinks[i];
                    if (hyperlink.UIElement == uiElement)
                    {
                        hyperlink.Used = true;
                        break;
                    }
                }
            }

            private LogicalHyperlink _GetHyperlinkFromGeometry(Geometry geom, Transform t)
            {
                var g = geom;

                if (t != null && !t.Value.IsIdentity)
                {
                    g = PathGeometry.CreateFromGeometry(geom);
                    g.Transform = t;
                }

                var minArea = g.GetArea() * .99;
                var r = g.Bounds;

                for (var i = 0; i < _hyperlinks.Count; i++)
                    // do fast rect overlap before doing more expensive geometric comparison
                    if (r.IntersectsWith(_hyperlinks[i].BoundingRect))
                    {
                        Geometry combined = Geometry.Combine(g, _hyperlinks[i].Geometry, GeometryCombineMode.Intersect,
                            Transform.Identity);
                        if (combined.GetArea() > minArea) return _hyperlinks[i];
                    }

                return null;
            }
        }

#if DEBUG
        public void DumpToFile(string file)
        {
            //_dumpDoc.Save(file);
            StringWriter writer = new();
            _dumpDoc.Save(writer);
        }

        private void DumpFlowNode(FlowNode node)
        {
            if (node.Cookie is FixedElement element)
            {
                var newDumpNode = _dumpDoc.CreateElement(element.Type.Name);
                newDumpNode.SetAttribute("id", node.ScopeId.ToString());
                _currentDumpNode.AppendChild(newDumpNode);
                _currentDumpNode = newDumpNode;
            }
            else
            {
                //Run
                var nodeLength = (int)node.Cookie;
                _currentDumpNode.SetAttribute("Cookie", nodeLength.ToString());
                var somElems = node.FixedSOMElements;
                if (somElems != null)
                {
                    StringBuilder strBuilder = new();
                    foreach (var somElem in somElems)
                        if (somElem is FixedSOMTextRun run)
                            strBuilder.Append(run.Text);

                    _currentDumpNode.InnerText = strBuilder.ToString();
                }
            }
        }
#endif
#if DEBUG
        private readonly XmlDocument _dumpDoc;
        private XmlElement _currentDumpNode;
#endif
    }


    internal enum GlyphComparison
    {
        DifferentLine,
        SameLine,
        Adjacent, //also on same line
        Unknown
    }
}