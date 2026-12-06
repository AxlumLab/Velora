// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//     TextAnchor represents a set of TextSegments that are part of an annotation's
//     attached anchor.  The TextSegments do not overlap and are ordered.  
//
//     We cannot use TextRange for this purpose because we need to represent sets of
//     TextSegments that are not valid TextRanges (such as non-rectangular regions of
//     a table).
//

using System.Collections.ObjectModel;
using System.Text;
using System.Windows.Documents;
using MS.Internal;

namespace System.Windows.Annotations;

public sealed class TextAnchor
{
    //
    // Code used to trim text segments for alternative display of sticky note anchors.
    // 
    //private static TextSegment Trim(TextSegment segment)
    //{
    //    ITextPointer cursor = segment.Start.CreatePointer();
    //    ITextPointer segmentStart = null;

    //    TextPointerContext nextContext = cursor.GetPointerContext(LogicalDirection.Forward);
    //    while ((cursor.CompareTo(segment.End) < 0) &&
    //        (nextContext != TextPointerContext.Text) &&
    //        (nextContext != TextPointerContext.EmbeddedElement))
    //    {
    //        // Simply skip all other opening tags
    //        cursor.MoveToNextContextPosition(LogicalDirection.Forward);
    //        nextContext = cursor.GetPointerContext(LogicalDirection.Forward);
    //    }

    //    while (cursor.CompareTo(segment.End) >= 0)
    //        return TextSegment.Null;

    //    segmentStart = cursor;
    //    cursor = segment.End.CreatePointer();

    //    nextContext = cursor.GetPointerContext(LogicalDirection.Backward);
    //    while ((cursor.CompareTo(segmentStart) > 0) &&
    //        (nextContext != TextPointerContext.Text) &&
    //        (nextContext != TextPointerContext.EmbeddedElement))
    //    {
    //        cursor.MoveToNextContextPosition(LogicalDirection.Backward);
    //        nextContext = cursor.GetPointerContext(LogicalDirection.Backward);
    //    }

    //    return segmentStart.CompareTo(cursor) < 0 ? new TextSegment(segmentStart, cursor) : TextSegment.Null;
    //}
    //


    // List of text segments for this anchor
    private readonly List<TextSegment> _segments = new(1);


    internal TextAnchor()
    {
    }

    internal TextAnchor(TextAnchor anchor)
    {
        Invariant.Assert(anchor != null, "Anchor to clone is null.");

        foreach (var segment in anchor.TextSegments) _segments.Add(new TextSegment(segment.Start, segment.End));
    }


    public ContentPosition BoundingStart => Start as ContentPosition;

    public ContentPosition BoundingEnd => End as ContentPosition;


    internal ITextPointer Start => _segments.Count > 0 ? _segments[0].Start : null;

    internal ITextPointer End => _segments.Count > 0 ? _segments[^1].End : null;

    internal bool IsEmpty => _segments.Count == 1 && _segments[0].Start == _segments[0].End;

    internal string Text
    {
        get
        {
            // Buffer for building a resulting plain text
            StringBuilder textBuffer = new();

            for (var i = 0; i < _segments.Count; i++)
                textBuffer.Append(TextRangeBase.GetTextInternal(_segments[i].Start, _segments[i].End));

            return textBuffer.ToString();
        }
    }

    internal ReadOnlyCollection<TextSegment> TextSegments => _segments.AsReadOnly();

    /*
     * Code used to trim text segments for alternative display of sticky note anchors
     *
    internal TextAnchor(IList<TextSegment> segments)
    {
        if (segments == null)
            return;

        ITextPointer lastPointer = null;
        for (int i = 0; i < segments.Count; i++)
        {
            Invariant.Assert((lastPointer == null) || (lastPointer.CompareTo(segments[i].Start) <= 0), "overlapped segments found");
            TextSegment newSegment = TextAnchor.Trim(segments[i]);
            if (newSegment.IsNull)
                continue;

            _segments.Add(newSegment);
            lastPointer = newSegment.End;
        }
    }
    */


    internal bool Contains(ITextPointer textPointer)
    {
        ArgumentNullException.ThrowIfNull(textPointer);

        if (textPointer.TextContainer != Start.TextContainer)
            throw new ArgumentException(SR.Format(SR.NotInAssociatedTree, "textPointer"));

        // Correct position normalization on range boundary so that
        // our test would not depend on what side of formatting tags
        // pointer is located.
        if (textPointer.CompareTo(Start) < 0)
            textPointer = textPointer.GetInsertionPosition(LogicalDirection.Forward);
        else if (textPointer.CompareTo(End) > 0)
            textPointer = textPointer.GetInsertionPosition(LogicalDirection.Backward);

        // Check if at least one segment contains this position.
        for (var i = 0; i < _segments.Count; i++)
            if (_segments[i].Contains(textPointer))
                return true;

        return false;
    }

    internal void AddTextSegment(ITextPointer start, ITextPointer end)
    {
        Invariant.Assert(start != null, "Non-null start required to create segment.");
        Invariant.Assert(end != null, "Non-null end required to create segment.");

        var newSegment = CreateNormalizedSegment(start, end);

        InsertSegment(newSegment);
    }

    public override int GetHashCode()
    {
        return base.GetHashCode();
    }

    public override bool Equals(object obj)
    {
        if (obj is not TextAnchor other)
            return false;

        if (other._segments.Count != _segments.Count)
            return false;

        for (var i = 0; i < _segments.Count; i++)
            if (_segments[i].Start.CompareTo(other._segments[i].Start) != 0 ||
                _segments[i].End.CompareTo(other._segments[i].End) != 0)
                return false;

        return true;
    }

    internal bool IsOverlapping(ICollection<TextSegment> textSegments)
    {
        Invariant.Assert(textSegments != null, "TextSegments must not be null.");

        textSegments = SortTextSegments(textSegments, false);

        TextSegment ourSegment, theirSegment;

        IEnumerator<TextSegment> ourEnumerator = _segments.GetEnumerator();
        var theirEnumerator = textSegments.GetEnumerator();
        var moreOurs = ourEnumerator.MoveNext();
        var moreTheirs = theirEnumerator.MoveNext();

        while (moreOurs && moreTheirs)
        {
            ourSegment = ourEnumerator.Current;
            theirSegment = theirEnumerator.Current;

            //special case for 0 length segments
            if (theirSegment.Start.CompareTo(theirSegment.End) == 0)
            {
                // Check boundaries. If theirSegment is at the beginning/end of ourSegment
                // we check the LogicalDirection. Thus we can handle end of lines, end of pages,
                // bidiractional texts (arabic etc)

                // If their segment is at the start of ourSegment
                // We have overlapping if the direction of theirSegment.Start is toward ourSegment
                if (ourSegment.Start.CompareTo(theirSegment.Start) == 0 &&
                    theirSegment.Start.LogicalDirection == LogicalDirection.Forward)
                    return true;

                // If their segment is at the end of ourSegment
                // We have overlapping if the direction of theirSegment.End is toward ourSegment
                if (ourSegment.End.CompareTo(theirSegment.End) == 0 &&
                    theirSegment.End.LogicalDirection == LogicalDirection.Backward)
                    return true;
            }

            // our segment is after their segment, so try the next of their segments
            if (ourSegment.Start.CompareTo(theirSegment.End) >= 0)
            {
                moreTheirs = theirEnumerator.MoveNext(); // point to the next of their segments
                continue;
            }

            // our segment is before their segment so try next of our segments
            if (ourSegment.End.CompareTo(theirSegment.Start) <= 0)
            {
                moreOurs = ourEnumerator.MoveNext(); // point to the next of our segments
                continue;
            }

            // at this point we know for sure that there is some overlap
            return true;
        }

        // no overlaps found
        return false;
    }

    internal static TextAnchor ExclusiveUnion(TextAnchor anchor, TextAnchor otherAnchor)
    {
        Invariant.Assert(anchor != null, "anchor must not be null.");
        Invariant.Assert(otherAnchor != null, "otherAnchor must not be null.");

        foreach (var segment in otherAnchor.TextSegments) anchor.InsertSegment(segment);

        return anchor;
    }

    internal static TextAnchor TrimToRelativeComplement(TextAnchor anchor, ICollection<TextSegment> textSegments)
    {
        Invariant.Assert(anchor != null, "Anchor must not be null.");
        Invariant.Assert(textSegments != null, "TextSegments must not be null.");

        textSegments = SortTextSegments(textSegments, true);

        var enumerator = textSegments.GetEnumerator();
        var hasMore = enumerator.MoveNext();
        var currentIndex = 0;
        TextSegment current;
        var otherSegment = TextSegment.Null;
        while (currentIndex < anchor._segments.Count && hasMore)
        {
            Invariant.Assert(
                otherSegment.Equals(TextSegment.Null) || otherSegment.Equals(enumerator.Current) ||
                otherSegment.End.CompareTo(enumerator.Current.Start) <= 0,
                "TextSegments are overlapping or not ordered.");

            current = anchor._segments[currentIndex];
            otherSegment = enumerator.Current;

            // Current segment is after other segment, no overlap
            // Also, done with the other segment, move to the next one
            if (current.Start.CompareTo(otherSegment.End) >= 0)
            {
                hasMore = enumerator.MoveNext();
                continue; // No increment, still processing the current segment
            }

            // Current segment starts after other segment starts and ...
            if (current.Start.CompareTo(otherSegment.Start) >= 0)
            {
                // ends before other segment ends, complete overlap, remove the segment
                if (current.End.CompareTo(otherSegment.End) <= 0)
                {
                    anchor._segments.RemoveAt(currentIndex);
                    continue; // No increment, happens implicitly because of the removal
                }

                // ends after other segment, first portion of current overlaps, 
                // create new segment from end of other segment to end of current
                anchor._segments[currentIndex] = CreateNormalizedSegment(otherSegment.End, current.End);
                // Done with the other segment, move to the next one
                hasMore = enumerator.MoveNext();
                continue; // No increment, need to process just created segment
            }
            // Current segment starts before other segment starts and ...

            // ends after it starts, first portion of current does not overlap,
            // create new segment for that portion
            if (current.End.CompareTo(otherSegment.Start) > 0)
            {
                anchor._segments[currentIndex] = CreateNormalizedSegment(current.Start, otherSegment.Start);
                // If there's any portion of current after other segment, create a new segment for that which
                // will be the next one processed
                if (current.End.CompareTo(otherSegment.End) > 0)
                {
                    // Overlap ends before current segment's end, we create a new segment with the remainder of current segment
                    anchor._segments.Insert(currentIndex + 1, CreateNormalizedSegment(otherSegment.End, current.End));
                    // Done with the other segment, move to the next one
                    hasMore = enumerator.MoveNext();
                }
            }
            // ends before it starts, current is completely before other, no overlap, do nothing

            currentIndex++;
        }

        if (anchor._segments.Count > 0)
            return anchor;
        return null;
    }

    internal static TextAnchor TrimToIntersectionWith(TextAnchor anchor, ICollection<TextSegment> textSegments)
    {
        Invariant.Assert(anchor != null, "Anchor must not be null.");
        Invariant.Assert(textSegments != null, "TextSegments must not be null.");

        textSegments = SortTextSegments(textSegments, true);
        TextSegment currentSegment, otherSegment = TextSegment.Null;

        var current = 0;
        var enumerator = textSegments.GetEnumerator();
        var hasMore = enumerator.MoveNext();

        while (current < anchor._segments.Count && hasMore)
        {
            Invariant.Assert(
                otherSegment.Equals(TextSegment.Null) || otherSegment.Equals(enumerator.Current) ||
                otherSegment.End.CompareTo(enumerator.Current.Start) <= 0,
                "TextSegments are overlapping or not ordered.");

            currentSegment = anchor._segments[current];
            otherSegment = enumerator.Current;

            // Current segment is after other segment, so try the next other segment
            if (currentSegment.Start.CompareTo(otherSegment.End) >= 0)
            {
                hasMore = enumerator.MoveNext(); // point to the next other
                continue; // Do not increment, we are still on the same current
            }

            // Current segment is before other segment, no overlap so remove it and continue
            if (currentSegment.End.CompareTo(otherSegment.Start) <= 0)
            {
                anchor._segments.RemoveAt(current);
                continue; // Do not increment, it happens implicitly because of the remove
            }

            //
            // We know from here down that there is some overlap.
            //

            // Current starts before the other segment and ends after other segment begins, the first portion of current segment doesn't overlap so we remove it
            if (currentSegment.Start.CompareTo(otherSegment.Start) < 0)
            {
                anchor._segments[current] = CreateNormalizedSegment(otherSegment.Start, currentSegment.End);
                continue; // Do not increment, we need to look at this just created segment
            }
            // Current segment begins in the middle of other segment...

            // and ends after other segment does, we split current into the portion that is overlapping and the remainder
            if (currentSegment.End.CompareTo(otherSegment.End) > 0)
            {
                anchor._segments[current] = CreateNormalizedSegment(currentSegment.Start, otherSegment.End);
                // This segment will be the first one looked at next
                anchor._segments.Insert(current + 1, CreateNormalizedSegment(otherSegment.End, currentSegment.End));
                hasMore = enumerator.MoveNext();
            }
            // and ends at the same place as other segment, its completely overlapping, we move on to the next other
            else if (currentSegment.End.CompareTo(otherSegment.End) == 0)
            {
                hasMore = enumerator.MoveNext();
            }
            // and ends within other segment, its completely overlapping, but we aren't done with other so we just continue

            current++;
        }

        // If we finished and there are no more other segments, then any remaining segments
        // in our list must not overlap, so we remove them.
        if (!hasMore && current < anchor._segments.Count)
            anchor._segments.RemoveRange(current, anchor._segments.Count - current);

        if (anchor._segments.Count == 0)
            return null;
        return anchor;
    }


    private static ICollection<TextSegment> SortTextSegments(ICollection<TextSegment> textSegments,
        bool excludeZeroLength)
    {
        Invariant.Assert(textSegments != null, "TextSegments must not be null.");

        List<TextSegment> orderedList = new(textSegments.Count);
        orderedList.AddRange(textSegments);

        if (excludeZeroLength)
            //remove 0 length segments - work around for a bug in MultiPageTextView
            for (var i = orderedList.Count - 1; i >= 0; i--)
            {
                var segment = orderedList[i];
                if (segment.Start.CompareTo(segment.End) >= 0)
                    //remove that one
                    orderedList.Remove(segment);
            }

        // If there are 0 or 1 segments, no need to sort, just return the original collection
        if (orderedList.Count > 1) orderedList.Sort(new TextSegmentComparer());

        return orderedList;
    }


    private void InsertSegment(TextSegment newSegment)
    {
        var i = 0;
        for (; i < _segments.Count; i++)
            if (newSegment.Start.CompareTo(_segments[i].Start) < 0)
                break;

        // Make sure it starts after the one its being put behind
        if (i > 0 && newSegment.Start.CompareTo(_segments[i - 1].End) < 0)
            throw new InvalidOperationException(SR.TextSegmentsMustNotOverlap);

        // Make sure it ends before the one its being put ahead of
        if (i < _segments.Count && newSegment.End.CompareTo(_segments[i].Start) > 0)
            throw new InvalidOperationException(SR.TextSegmentsMustNotOverlap);

        _segments.Insert(i, newSegment);
    }

    private static TextSegment CreateNormalizedSegment(ITextPointer start, ITextPointer end)
    {
        // Normalize the segment
        if (start.CompareTo(end) == 0)
        {
            // When the range is empty we must keep it that way during normalization
            if (!TextPointerBase.IsAtInsertionPosition(start, start.LogicalDirection))
            {
                start = start.GetInsertionPosition(start.LogicalDirection);
                end = start;
            }
        }
        else
        {
            if (!TextPointerBase.IsAtInsertionPosition(start, start.LogicalDirection))
                start = start.GetInsertionPosition(LogicalDirection.Forward);
            if (!TextPointerBase.IsAtInsertionPosition(end, start.LogicalDirection))
                end = end.GetInsertionPosition(LogicalDirection.Backward);

            // Collapse range in case of overlapped normalization result
            if (start.CompareTo(end) >= 0)
            {
                // The range is effectuvely empty, so collapse it to single pointer instance
                if (start.LogicalDirection == LogicalDirection.Backward)
                    // Choose a position normalized backward,
                    start = end.GetFrozenPointer(LogicalDirection.Backward);
                // NOTE that otherwise we will use start position,
                // which is oriented and normalizd Forward
                end = start;
            }
        }

        return new TextSegment(start, end);
    }


    private class TextSegmentComparer : IComparer<TextSegment>
    {
        public int Compare(TextSegment x, TextSegment y)
        {
            if (x.Equals(TextSegment.Null))
            {
                // Both are null
                if (y.Equals(TextSegment.Null))
                    return 0;
                // x is null but y is not
                return -1;
            }

            // x is not null but y is
            if (y.Equals(TextSegment.Null))
                return 1;
            var retVal = x.Start.CompareTo(y.Start);
            // If starts are different, return their comparison
            if (retVal != 0)
                return retVal;
            // Otherwise return the comparison of the ends
            return x.End.CompareTo(y.End);
        }
    }
}