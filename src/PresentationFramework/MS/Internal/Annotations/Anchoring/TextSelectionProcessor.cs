// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//     TextSelectionProcessor uses TextAnchors to represent portions
//     of text that are anchors.  It produces locator parts that
//     represent these TextAnchors and can generate TextAnchors from
//     the locator parts.
//     Spec: Anchoring Namespace Spec.doc
//

using System.Globalization;
using System.Windows;
using System.Windows.Annotations;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Xml;

namespace MS.Internal.Annotations.Anchoring;

internal sealed class TextSelectionProcessor : SelectionProcessor
{
    // Name of segment attribute
    internal const string SegmentAttribute = "Segment";

    // Name of segment attribute
    internal const string CountAttribute = "Count";

    // Name added to a LocatorPart with value "true" to mean
    // the LocatorPart matches for any overlapping LocatorPart
    internal const string IncludeOverlaps = "IncludeOverlaps";

    // Potential separators for values in segment name/value pairs
    internal const char Separator = ',';

    // Name of locator part element
    internal static readonly XmlQualifiedName CharacterRangeElementName =
        new("CharacterRange", AnnotationXmlConstants.Namespaces.BaseSchemaNamespace);


    // ContentLocatorPart types understood by this processor
    private static readonly XmlQualifiedName[] LocatorPartTypeNames =
    [
        CharacterRangeElementName
    ];

    // Controls whether or not resolving clamps text anchors to
    // the visible portion of a TextContainer
    private bool _clamping = true;

    // Optional DPV - used in printing case when there is no viewer available
    private DocumentPageView _targetPage;


    internal bool Clamping
    {
        set => _clamping = value;
    }

    public override bool MergeSelections(object anchor1, object anchor2, out object newAnchor)
    {
        return TextSelectionHelper.MergeSelections(anchor1, anchor2, out newAnchor);
    }


    public override IList<DependencyObject> GetSelectedNodes(object selection)
    {
        return TextSelectionHelper.GetSelectedNodes(selection);
    }

    public override UIElement GetParent(object selection)
    {
        return TextSelectionHelper.GetParent(selection);
    }


    public override Point GetAnchorPoint(object selection)
    {
        return TextSelectionHelper.GetAnchorPoint(selection);
    }


    public override IList<ContentLocatorPart>
        GenerateLocatorParts(object selection, DependencyObject startNode)
    {
        ArgumentNullException.ThrowIfNull(startNode);
        ArgumentNullException.ThrowIfNull(selection);


        TextSelectionHelper.CheckSelection(selection, out var start, out var end, out var textSegments);
        if (start is not TextPointer)
            throw new ArgumentException(SR.WrongSelectionType, nameof(selection));


        // If we can't get the start/end of the node then we can't generate a locator part
        if (!GetNodesStartAndEnd(startNode, out var elementStart, out var elementEnd))
            return null;

        if (elementStart.CompareTo(end) > 0)
            throw new ArgumentException(SR.InvalidStartNodeForTextSelection, nameof(startNode));

        if (elementEnd.CompareTo(start) < 0)
            throw new ArgumentException(SR.InvalidStartNodeForTextSelection, nameof(startNode));

        ContentLocatorPart part = new(CharacterRangeElementName);

        var startOffset = 0;
        var endOffset = 0;
        for (var i = 0; i < textSegments.Count; i++)
        {
            GetTextSegmentValues(textSegments[i], elementStart, elementEnd, out startOffset, out endOffset);

            part.NameValuePairs.Add(SegmentAttribute + i.ToString(NumberFormatInfo.InvariantInfo),
                startOffset.ToString(NumberFormatInfo.InvariantInfo) + Separator +
                endOffset.ToString(NumberFormatInfo.InvariantInfo));
        }

        part.NameValuePairs.Add(CountAttribute, textSegments.Count.ToString(NumberFormatInfo.InvariantInfo));

        List<ContentLocatorPart> res = new(1);

        res.Add(part);

        return res;
    }

    public override object ResolveLocatorPart(ContentLocatorPart locatorPart, DependencyObject startNode,
        out AttachmentLevel attachmentLevel)
    {
        ArgumentNullException.ThrowIfNull(startNode);
        ArgumentNullException.ThrowIfNull(locatorPart);

        if (CharacterRangeElementName != locatorPart.PartType)
            throw new ArgumentException(
                SR.Format(SR.IncorrectLocatorPartType, $"{locatorPart.PartType.Namespace}:{locatorPart.PartType.Name}"),
                nameof(locatorPart));

        // First we extract the offset and length of the
        // text range from the locator part.
        var startOffset = 0;
        var endOffset = 0;

        var stringCount = locatorPart.NameValuePairs[CountAttribute];
        if (stringCount == null)
            throw new ArgumentException(SR.Format(SR.InvalidLocatorPart, CountAttribute));
        var count = int.Parse(stringCount, NumberFormatInfo.InvariantInfo);

        TextAnchor anchor = new();

        attachmentLevel = AttachmentLevel.Unresolved;

        for (var i = 0; i < count; i++)
        {
            GetLocatorPartSegmentValues(locatorPart, i, out startOffset, out endOffset);

            // Now we grab the TextRange so we can create a selection.
            // TextBox doesn't expose its internal TextRange so we use
            // its API for creating and getting the selection.
            // If we can't get the start/end of the node then we can't resolve the locator part
            if (!GetNodesStartAndEnd(startNode, out var elementStart, out var elementEnd))
                return null;

            // If the offset is not withing the element's text range we return null
            var textRangeLength = elementStart.GetOffsetToPosition(elementEnd);
            if (startOffset > textRangeLength)
                return null;

            var start = elementStart
                .CreatePointer(startOffset); // new TextPointer((TextPointer)elementStart, startOffset);

            var end = textRangeLength <= endOffset
                ? elementEnd.CreatePointer()
                : //new TextPointer((TextPointer)elementEnd) :
                elementStart.CreatePointer(endOffset); // new TextPointer((TextPointer)elementStart, endOffset);

            //we do not process 0 length selection
            if (start.CompareTo(end) >= 0)
                return null;

            anchor.AddTextSegment(start, end);
        }

        //we do not support 0 or negative length selection
        if (anchor.IsEmpty) throw new ArgumentException(SR.IncorrectAnchorLength, nameof(locatorPart));

        attachmentLevel = AttachmentLevel.Full;

        if (_clamping)
        {
            var currentStart = anchor.Start;
            var currentEnd = anchor.End;
            IServiceProvider serviceProvider = null;
            ITextView textView = null;

            if (_targetPage != null)
            {
                serviceProvider = _targetPage;
            }
            else
            {
                var content = currentStart.TextContainer.Parent as FlowDocument;
                serviceProvider = PathNode.GetParent(content) as IServiceProvider;
            }

            Invariant.Assert(serviceProvider != null, "No ServiceProvider found to get TextView from.");
            textView = serviceProvider.GetService(typeof(ITextView)) as ITextView;
            Invariant.Assert(textView != null, "Null TextView provided by ServiceProvider.");

            anchor = TextAnchor.TrimToIntersectionWith(anchor, textView.TextSegments);

            if (anchor == null)
            {
                attachmentLevel = AttachmentLevel.Unresolved;
            }
            else
            {
                if (anchor.Start.CompareTo(currentStart) != 0) attachmentLevel &= ~AttachmentLevel.StartPortion;
                if (anchor.End.CompareTo(currentEnd) != 0) attachmentLevel &= ~AttachmentLevel.EndPortion;
            }
        }

        return anchor;
    }

    public override XmlQualifiedName[] GetLocatorPartTypes()
    {
        return (XmlQualifiedName[])LocatorPartTypeNames.Clone();
    }


    internal static void GetMaxMinLocatorPartValues(ContentLocatorPart locatorPart, out int startOffset,
        out int endOffset)
    {
        ArgumentNullException.ThrowIfNull(locatorPart);

        var stringCount = locatorPart.NameValuePairs[CountAttribute];
        if (stringCount == null)
            throw new ArgumentException(SR.Format(SR.InvalidLocatorPart, CountAttribute));
        var count = int.Parse(stringCount, NumberFormatInfo.InvariantInfo);

        startOffset = int.MaxValue;
        endOffset = 0;

        for (var i = 0; i < count; i++)
        {
            GetLocatorPartSegmentValues(locatorPart, i, out var segStart, out var segEnd);

            if (segStart < startOffset)
                startOffset = segStart;

            if (segEnd > endOffset)
                endOffset = segEnd;
        }
    }

    internal void SetTargetDocumentPageView(DocumentPageView target)
    {
        Debug.Assert(target != null);
        _targetPage = target;
    }


    private static void GetLocatorPartSegmentValues(ContentLocatorPart locatorPart, int segmentNumber,
        out int startOffset, out int endOffset)
    {
        if (segmentNumber < 0)
            throw new ArgumentException(nameof(segmentNumber));

        var segmentString = locatorPart
            .NameValuePairs[SegmentAttribute + segmentNumber.ToString(NumberFormatInfo.InvariantInfo)].AsSpan();

        Span<Range> splitRegions = stackalloc Range[3];
        if (segmentString.Split(splitRegions, Separator) != 2)
            throw new ArgumentException(SR.Format(SR.InvalidLocatorPart,
                SegmentAttribute + segmentNumber.ToString(NumberFormatInfo.InvariantInfo)));

        startOffset = int.Parse(segmentString[splitRegions[0]], NumberFormatInfo.InvariantInfo);
        endOffset = int.Parse(segmentString[splitRegions[1]], NumberFormatInfo.InvariantInfo);
    }

    private ITextContainer GetTextContainer(DependencyObject startNode)
    {
        Debug.Assert(startNode != null);

        ITextContainer textContainer = null;
        if (startNode is IServiceProvider serviceProvider)
            textContainer = serviceProvider.GetService(typeof(ITextContainer)) as ITextContainer;

        if (textContainer == null)
            // Special case for TextBox which doesn't implement IServiceProvider
            if (startNode is TextBoxBase textBox)
                textContainer = textBox.TextContainer;

        return textContainer;
    }

    private bool GetNodesStartAndEnd(DependencyObject startNode, out ITextPointer start, out ITextPointer end)
    {
        start = null;
        end = null;

        var textContainer = GetTextContainer(startNode);
        if (textContainer != null)
        {
            start = textContainer.Start;
            end = textContainer.End;
        }
        else
        {
            // Special case for TextElement which doesn't expose its TextContainer
            if (startNode is TextElement textElement)
            {
                start = textElement.ContentStart;
                end = textElement.ContentEnd;
            }
            else
            {
                return false;
            }
        }

        return true;
    }


    private void GetTextSegmentValues(TextSegment segment, ITextPointer elementStart, ITextPointer elementEnd,
        out int startOffset, out int endOffset)
    {
        startOffset = 0;
        endOffset = 0;

        if (elementStart.CompareTo(segment.Start) >= 0)
            // segment starts before the start of the element
            startOffset = 0;
        else
            startOffset = elementStart.GetOffsetToPosition(segment.Start);

        if (elementEnd.CompareTo(segment.End) >= 0)
            endOffset = elementStart.GetOffsetToPosition(segment.End);
        else
            // segment ends after the end of the element
            endOffset = elementStart.GetOffsetToPosition(elementEnd);
    }
}