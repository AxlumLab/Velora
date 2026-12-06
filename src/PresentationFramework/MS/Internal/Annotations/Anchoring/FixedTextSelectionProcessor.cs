// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//     FixedTextSelectionProcessor uses TextAnchors to represent portions
//     of text that are anchors. It produces FixedTextRange locator parts that are designed
//     specifically for use inside the DocumentViewer control. This locator part contains the
//     page number and the start and end points of the text selection.
//     FixedTextSelectionProcessor converts the text selection to FixedTextRange
//
//     Spec: Anchoring to text in paginated docs.doc
//

using System.Globalization;
using System.Windows;
using System.Windows.Annotations;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Xml;

namespace MS.Internal.Annotations.Anchoring;

internal class FixedTextSelectionProcessor : SelectionProcessor
{
    // Name of locator part element
    private static readonly XmlQualifiedName FixedTextElementName =
        new("FixedTextRange", AnnotationXmlConstants.Namespaces.BaseSchemaNamespace);

    // ContentLocatorPart types understood by this processor
    private static readonly XmlQualifiedName[] LocatorPartTypeNames =
    [
        FixedTextElementName
    ];

    public override bool MergeSelections(object anchor1, object anchor2, out object newAnchor)
    {
        return TextSelectionHelper.MergeSelections(anchor1, anchor2, out newAnchor);
    }


    public override IList<DependencyObject> GetSelectedNodes(object selection)
    {
        var textSegments = CheckSelection(selection);

        IList<DependencyObject> pageEl = new List<DependencyObject>();

        Point start;
        Point end;
        foreach (var segment in textSegments)
        {
            var startPage = int.MinValue;
            var startPointer = segment.Start.CreatePointer(LogicalDirection.Forward);
            TextSelectionHelper.GetPointerPage(startPointer, out startPage);
            start = TextSelectionHelper.GetPointForPointer(startPointer);
            if (startPage == int.MinValue)
                throw new ArgumentException(SR.Format(SR.SelectionDoesNotResolveToAPage, "start"), nameof(selection));

            var endPage = int.MinValue;
            var endPointer = segment.End.CreatePointer(LogicalDirection.Backward);
            TextSelectionHelper.GetPointerPage(endPointer, out endPage);
            end = TextSelectionHelper.GetPointForPointer(endPointer);
            if (endPage == int.MinValue)
                throw new ArgumentException(SR.Format(SR.SelectionDoesNotResolveToAPage, "end"), nameof(selection));

            var firstPage = pageEl.Count;
            var numOfPages = endPage - startPage;

            Debug.Assert(numOfPages >= 0, "start page number is bigger than the end page number");

            // If the first page of this segment already has an FPP, then use that one for an additional segment
            var i = 0;

            if (pageEl.Count > 0 && ((FixedPageProxy)pageEl[pageEl.Count - 1]).Page == startPage)
            {
                firstPage--; // use the existing one from the list as the first
                i++; // make 1 fewer FPPs
            }

            for (; i <= numOfPages; i++)
                pageEl.Add(new FixedPageProxy(segment.Start.TextContainer.Parent, startPage + i));

            // If entire segment is on one page set both start/end on that page
            if (numOfPages == 0)
            {
                ((FixedPageProxy)pageEl[firstPage]).Segments.Add(new PointSegment(start, end));
            }
            else
            {
                // otherwise set start on the first page and end on the last page
                ((FixedPageProxy)pageEl[firstPage]).Segments.Add(new PointSegment(start, PointSegment.NotAPoint));
                ((FixedPageProxy)pageEl[firstPage + numOfPages]).Segments.Add(new PointSegment(PointSegment.NotAPoint,
                    end));
            }
        }

        return pageEl;
    }

    public override UIElement GetParent(object selection)
    {
        CheckAnchor(selection);
        return TextSelectionHelper.GetParent(selection);
    }


    public override Point GetAnchorPoint(object selection)
    {
        CheckAnchor(selection);
        return TextSelectionHelper.GetAnchorPoint(selection);
    }

    public override IList<ContentLocatorPart>
        GenerateLocatorParts(object selection, DependencyObject startNode)
    {
        ArgumentNullException.ThrowIfNull(startNode);
        ArgumentNullException.ThrowIfNull(selection);

        CheckSelection(selection);


        if (startNode is not FixedPageProxy fp)
            throw new ArgumentException(SR.StartNodeMustBeFixedPageProxy, nameof(startNode));

        ContentLocatorPart part = new(FixedTextElementName);
        if (fp.Segments.Count == 0)
        {
            part.NameValuePairs.Add(TextSelectionProcessor.CountAttribute, 1.ToString(NumberFormatInfo.InvariantInfo));
            part.NameValuePairs.Add(
                TextSelectionProcessor.SegmentAttribute + 0.ToString(NumberFormatInfo.InvariantInfo), ",,,");
        }
        else
        {
            part.NameValuePairs.Add(TextSelectionProcessor.CountAttribute,
                fp.Segments.Count.ToString(NumberFormatInfo.InvariantInfo));

            for (var i = 0; i < fp.Segments.Count; i++)
            {
                var value = "";
                if (!double.IsNaN(fp.Segments[i].Start.X))
                    value += fp.Segments[i].Start.X.ToString(NumberFormatInfo.InvariantInfo) +
                             TextSelectionProcessor.Separator +
                             fp.Segments[i].Start.Y.ToString(NumberFormatInfo.InvariantInfo);
                else
                    value += TextSelectionProcessor.Separator;
                value += TextSelectionProcessor.Separator;
                if (!double.IsNaN(fp.Segments[i].End.X))
                    value += fp.Segments[i].End.X.ToString(NumberFormatInfo.InvariantInfo) +
                             TextSelectionProcessor.Separator +
                             fp.Segments[i].End.Y.ToString(NumberFormatInfo.InvariantInfo);
                else
                    value += TextSelectionProcessor.Separator;

                part.NameValuePairs.Add(
                    TextSelectionProcessor.SegmentAttribute + i.ToString(NumberFormatInfo.InvariantInfo), value);
            }
        }

        List<ContentLocatorPart> res = new(1);
        res.Add(part);
        return res;
    }

    public override object ResolveLocatorPart(ContentLocatorPart locatorPart, DependencyObject startNode,
        out AttachmentLevel attachmentLevel)
    {
        ArgumentNullException.ThrowIfNull(startNode);

        DocumentPage docPage = null;

        if (startNode is FixedPage page)
        {
            docPage = GetDocumentPage(page);
        }
        else
        {
            // If we were passed a DPV because we are walking the visual tree,
            // extract the DocumentPage from it;  its TextView will be used to
            // turn coordinates into text positions
            if (startNode is DocumentPageView dpv)
            {
                docPage = dpv.DocumentPage as FixedDocumentPage;
                docPage ??= dpv.DocumentPage as FixedDocumentSequenceDocumentPage;
            }
        }

        if (docPage == null)
            throw new ArgumentException(SR.StartNodeMustBeDocumentPageViewOrFixedPage, nameof(startNode));

        ArgumentNullException.ThrowIfNull(locatorPart);

        attachmentLevel = AttachmentLevel.Unresolved;

        var tv = (ITextView)((IServiceProvider)docPage).GetService(typeof(ITextView));
        Debug.Assert(tv != null);

        var ts = tv.TextSegments;

        //check first if a TextRange can be generated
        if (ts == null || ts.Count <= 0)
            return null;

        TextAnchor resolvedAnchor = new();

        if (docPage != null)
        {
            var stringCount = locatorPart.NameValuePairs["Count"];
            if (stringCount == null)
                throw new ArgumentException(SR.Format(SR.InvalidLocatorPart, TextSelectionProcessor.CountAttribute));
            var count = int.Parse(stringCount, NumberFormatInfo.InvariantInfo);

            for (var i = 0; i < count; i++)
            {
                // First we extract the start and end Point from the locator part.
                GetLocatorPartSegmentValues(locatorPart, i, out var start, out var end);

                //calulate start ITextPointer
                ITextPointer segStart;
                if (double.IsNaN(start.X) || double.IsNaN(start.Y))
                    //get start of the page
                    segStart = FindStartVisibleTextPointer(docPage);
                else
                    //convert Point to TextPointer
                    segStart = tv.GetTextPositionFromPoint(start, true);

                if (segStart == null)
                    //selStart can be null if there are no insertion points on this page
                    continue;

                //calulate end ITextPointer
                ITextPointer segEnd;
                if (double.IsNaN(end.X) || double.IsNaN(end.Y))
                    segEnd = FindEndVisibleTextPointer(docPage);
                else
                    //convert Point to TextPointer
                    segEnd = tv.GetTextPositionFromPoint(end, true);

                //end TP can not be null when start is not
                Invariant.Assert(segEnd != null, "end TP is null when start TP is not");

                attachmentLevel = AttachmentLevel.Full; // Not always true right?
                resolvedAnchor.AddTextSegment(segStart, segEnd);
            }
        }

        if (resolvedAnchor.TextSegments.Count > 0)
            return resolvedAnchor;
        return null;
    }

    public override XmlQualifiedName[] GetLocatorPartTypes()
    {
        return (XmlQualifiedName[])LocatorPartTypeNames.Clone();
    }


    private DocumentPage GetDocumentPage(FixedPage page)
    {
        Invariant.Assert(page != null);

        DocumentPage docPage = null;
        if (page.Parent is PageContent content)
        {
            var document = content.Parent as FixedDocument;

            // If the document is part of a FixedDocumentSequence then we want to get the
            // FixedDocumentSequenceDocumentPage for the FixedPage (cause its TextView is
            // the one we want to use).
            if (document.Parent is FixedDocumentSequence sequence)
                docPage = sequence.GetPage(document, document.GetIndexOfPage(page));
            else
                docPage = document.GetPage(document.GetIndexOfPage(page));
        }

        return docPage;
    }

    private IList<TextSegment> CheckSelection(object selection)
    {
        ArgumentNullException.ThrowIfNull(selection);

        IList<TextSegment> textSegments = null;
        ITextPointer start = null;

        if (selection is ITextRange textRange)
        {
            start = textRange.Start;
            textSegments = textRange.TextSegments;
        }
        else
        {
            if (selection is TextAnchor anchor)
            {
                start = anchor.Start;
                textSegments = anchor.TextSegments;
            }
            else
            {
                throw new ArgumentException(SR.WrongSelectionType, $"selection: type={selection.GetType()}");
            }
        }

        if (start.TextContainer is not (FixedTextContainer or
            DocumentSequenceTextContainer))
            throw new ArgumentException(SR.WrongSelectionType, $"selection: type={selection.GetType()}");

        return textSegments;
    }

    private TextAnchor CheckAnchor(object selection)
    {
        ArgumentNullException.ThrowIfNull(selection);


        if (selection is not TextAnchor anchor || !(anchor.Start.TextContainer is FixedTextContainer ||
                                                    anchor.Start.TextContainer is DocumentSequenceTextContainer))
            throw new ArgumentException(SR.WrongSelectionType, $"selection: type={selection.GetType()}");

        return anchor;
    }

    private void GetLocatorPartSegmentValues(ContentLocatorPart locatorPart, int segmentNumber, out Point start,
        out Point end)
    {
        ArgumentNullException.ThrowIfNull(locatorPart);

        if (FixedTextElementName != locatorPart.PartType)
            throw new ArgumentException(
                SR.Format(SR.IncorrectLocatorPartType, $"{locatorPart.PartType.Namespace}:{locatorPart.PartType.Name}"),
                nameof(locatorPart));

        var segmentValue =
            locatorPart.NameValuePairs[
                TextSelectionProcessor.SegmentAttribute + segmentNumber.ToString(NumberFormatInfo.InvariantInfo)];
        if (segmentValue == null)
            throw new ArgumentException(SR.Format(SR.InvalidLocatorPart,
                TextSelectionProcessor.SegmentAttribute + segmentNumber.ToString(NumberFormatInfo.InvariantInfo)));

        var segmentValueSpan = segmentValue.AsSpan();
        Span<Range> splitRegions = stackalloc Range[5];

        if (segmentValueSpan.Split(splitRegions, TextSelectionProcessor.Separator) != 4)
            throw new ArgumentException(SR.Format(SR.InvalidLocatorPart,
                TextSelectionProcessor.SegmentAttribute + segmentNumber.ToString(NumberFormatInfo.InvariantInfo)));

        start = GetPoint(segmentValueSpan[splitRegions[0]], segmentValueSpan[splitRegions[1]]);
        end = GetPoint(segmentValueSpan[splitRegions[2]], segmentValueSpan[splitRegions[3]]);
    }

    private static Point GetPoint(ReadOnlySpan<char> xValue, ReadOnlySpan<char> yValue)
    {
        Point point;
        if (!xValue.Trim().IsEmpty && !yValue.Trim().IsEmpty)
        {
            var x = double.Parse(xValue, NumberFormatInfo.InvariantInfo);
            var y = double.Parse(yValue, NumberFormatInfo.InvariantInfo);
            point = new Point(x, y);
        }
        else
        {
            point = new Point(double.NaN, double.NaN);
        }

        return point;
    }

    private static ITextPointer FindStartVisibleTextPointer(DocumentPage documentPage)
    {
        if (!GetTextViewRange(documentPage, out var start, out var end))
            return null;

        if (!start.IsAtInsertionPosition && !start.MoveToNextInsertionPosition(LogicalDirection.Forward))
            //there is no insertion point in this direction
            return null;

        //check if it is outside of the page
        if (start.CompareTo(end) > 0)
            return null;

        return start;
    }

    private static ITextPointer FindEndVisibleTextPointer(DocumentPage documentPage)
    {
        if (!GetTextViewRange(documentPage, out var start, out var end))
            return null;

        if (!end.IsAtInsertionPosition && !end.MoveToNextInsertionPosition(LogicalDirection.Backward))
            //there is no insertion point in this direction
            return null;
        //check if it is outside of the page
        if (start.CompareTo(end) > 0)
            return null;

        return end;
    }

    private static bool GetTextViewRange(DocumentPage documentPage, out ITextPointer start, out ITextPointer end)
    {
        ITextView textView;
        start = end = null;

        // Missing pages can't produce TextPointers
        Invariant.Assert(documentPage != DocumentPage.Missing);

        textView = ((IServiceProvider)documentPage).GetService(typeof(ITextView)) as ITextView;
        Invariant.Assert(textView != null, "DocumentPage didn't provide a TextView.");

        //check if there is any content
        if (textView.TextSegments == null || textView.TextSegments.Count == 0)
            return false;

        start = textView.TextSegments[0].Start.CreatePointer(LogicalDirection.Forward);
        end = textView.TextSegments[^1].End.CreatePointer(LogicalDirection.Backward);
        Debug.Assert(start != null && end != null, "null start/end TextPointer on a non empty page");
        return true;
    }


    internal sealed class FixedPageProxy : DependencyObject
    {
        public FixedPageProxy(DependencyObject parent, int page)
        {
            SetValue(PathNode.HiddenParentProperty, parent);
            Page = page;
        }

        public int Page { get; }

        public IList<PointSegment> Segments { get; } = new List<PointSegment>(1);
    }

    internal sealed class PointSegment
    {
        public static readonly Point NotAPoint = new(double.NaN, double.NaN);

        internal PointSegment(Point start, Point end)
        {
            Start = start;
            End = end;
        }

        public Point Start { get; }

        public Point End { get; }
    }
}