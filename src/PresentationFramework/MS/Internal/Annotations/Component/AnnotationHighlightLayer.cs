// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: HighlightLayer for annotations. It handles highlights
// and StickyNote anchors as well.
//

using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;
using MS.Internal.Annotations.Anchoring;

namespace MS.Internal.Annotations.Component;

// Highlight rendering for the Annotation highlight and sticky note anchor.
internal class AnnotationHighlightLayer : HighlightLayer
{
    private readonly List<HighlightSegment> _segments;


    internal AnnotationHighlightLayer()
    {
        _segments = new List<HighlightSegment>();
    }


    internal override Type OwnerType => typeof(HighlightComponent);


    private bool IsFixedContainer { get; set; }


    internal void AddRange(IHighlightRange highlightRange)
    {
        Invariant.Assert(highlightRange != null, "the owner is null");
        var start = highlightRange.Range.Start;
        var end = highlightRange.Range.End;
        //check input data
        Debug.Assert(start != null, "start pointer is null");
        Debug.Assert(end != null, "end pointer is null");
        Debug.Assert(start.CompareTo(end) <= 0, "end pointer before start");

        if (start.CompareTo(end) == 0)
            //it is a 0 length highlight - do not render it
            return;

        if (_segments.Count == 0)
        {
            //set container type
            object textContainer = start.TextContainer;
            IsFixedContainer = textContainer is FixedTextContainer or DocumentSequenceTextContainer;
        }


        ProcessOverlapingSegments(highlightRange, out var invalidateStart, out var invalidateEnd);

        //fire event - do it only for fixed to avoid disposing of the page in flow. Needs to be changed in V2.
        if (Changed != null && IsFixedContainer)
            Changed(this, new AnnotationHighlightChangedEventArgs(invalidateStart, invalidateEnd));
    }

    internal void RemoveRange(IHighlightRange highlightRange)
    {
        Debug.Assert(highlightRange != null, "null range data");

        //if range is 0 length do nothing
        if (highlightRange.Range.Start.CompareTo(highlightRange.Range.End) == 0)
            return;

        GetSpannedSegments(highlightRange.Range.Start, highlightRange.Range.End, out var startSeg, out var endSeg);

        //get invalidate start and end point
        var invalidateStart = _segments[startSeg].Segment.Start;
        var invalidateEnd = _segments[endSeg].Segment.End;
        for (var i = startSeg; i <= endSeg;)
        {
            var highlightSegment = _segments[i];
            var count = highlightSegment.RemoveOwner(highlightRange);
            if (count == 0)
            {
                _segments.Remove(highlightSegment);
                endSeg--;
            }
            else
            {
                i++;
            }
        }

        //TBD:Should do something against fragmentation

        //fire event - do it only for fixed to avoid disposing of the page in flow. Needs to be changed in V2.
        if (Changed != null && IsFixedContainer)
            Changed(this, new AnnotationHighlightChangedEventArgs(invalidateStart, invalidateEnd));
    }

    internal void ModifiedRange(IHighlightRange highlightRange)
    {
        Invariant.Assert(highlightRange != null, "null range data");

        //if range is 0 length do nothing
        if (highlightRange.Range.Start.CompareTo(highlightRange.Range.End) == 0)
            return;

        GetSpannedSegments(highlightRange.Range.Start, highlightRange.Range.End, out var startSeg, out var endSeg);

        //update colors
        for (var seg = startSeg; seg < endSeg; seg++)
            //the owners have not changed so this will only update the colors
            _segments[seg].UpdateOwners();

        //get invalidate start and end point
        var invalidateStart = _segments[startSeg].Segment.Start;
        var invalidateEnd = _segments[endSeg].Segment.End;

        //fire event - do it only for fixed to avoid disposing of the page in flow. Needs to be changed in V2.
        if (Changed != null && IsFixedContainer)
            Changed(this, new AnnotationHighlightChangedEventArgs(invalidateStart, invalidateEnd));
    }

    internal void ActivateRange(IHighlightRange highlightRange, bool activate)
    {
        Invariant.Assert(highlightRange != null, "null range data");

        //if range is 0 length do nothing
        if (highlightRange.Range.Start.CompareTo(highlightRange.Range.End) == 0)
            return;

        GetSpannedSegments(highlightRange.Range.Start, highlightRange.Range.End, out var startSeg, out var endSeg);

        //get invalidate start and end point
        var invalidateStart = _segments[startSeg].Segment.Start;
        var invalidateEnd = _segments[endSeg].Segment.End;

        //set them as active
        for (var i = startSeg; i <= endSeg; i++)
            if (activate)
                _segments[i].AddActiveOwner(highlightRange);
            else
                _segments[i].RemoveActiveOwner(highlightRange);

        //fire event - do it only for fixed to avoid disposing of the page in flow. Needs to be changed in V2.
        if (Changed != null && IsFixedContainer)
            Changed(this, new AnnotationHighlightChangedEventArgs(invalidateStart, invalidateEnd));
    }

    internal override object GetHighlightValue(StaticTextPointer textPosition, LogicalDirection direction)
    {
        var value = DependencyProperty.UnsetValue;
        HighlightSegment highlightSegment = null;

        for (var i = 0; i < _segments.Count; i++)
        {
            highlightSegment = _segments[i];
            if (highlightSegment.Segment.Start.CompareTo(textPosition) > 0 ||
                (highlightSegment.Segment.Start.CompareTo(textPosition) == 0 && direction == LogicalDirection.Backward))
                // the point is outside highlights
                break;

            if (highlightSegment.Segment.End.CompareTo(textPosition) > 0 ||
                (highlightSegment.Segment.End.CompareTo(textPosition) == 0 && direction == LogicalDirection.Backward))
            {
                value = highlightSegment;
                break;
            }
        }

        return value;
    }

    // Returns true if the indicated content has scoping highlights.
    internal override bool IsContentHighlighted(StaticTextPointer staticTextPosition, LogicalDirection direction)
    {
        return GetHighlightValue(staticTextPosition, direction) != DependencyProperty.UnsetValue;
    }

    // Returns the position of the next highlight start or end in an
    // indicated direction, or null if there is no such position.
    internal override StaticTextPointer GetNextChangePosition(StaticTextPointer textPosition,
        LogicalDirection direction)
    {
        ITextPointer dynamicPosition;

        if (direction == LogicalDirection.Forward)
            dynamicPosition = GetNextForwardPosition(textPosition);
        else
            dynamicPosition = GetNextBackwardPosition(textPosition);

        return dynamicPosition == null ? StaticTextPointer.Null : dynamicPosition.CreateStaticPointer();
    }


    // Event raised when a highlight range is inserted, removed, moved, or
    // has a local property value change.
    internal override event HighlightChangedEventHandler Changed;


    private void ProcessOverlapingSegments(IHighlightRange highlightRange, out ITextPointer invalidateStart,
        out ITextPointer invalidateEnd)
    {
        Debug.Assert(highlightRange != null, " null highlight range");
        var rangeSegments = highlightRange.Range.TextSegments;
        Debug.Assert(rangeSegments != null && rangeSegments.Count > 0, "invalid rangeSegments");


        invalidateStart = null;
        invalidateEnd = null;
        var ind = 0;
        var rangeEnumerator = rangeSegments.GetEnumerator();
        var rangeSegment = rangeEnumerator.MoveNext() ? rangeEnumerator.Current : TextSegment.Null;
        while (ind < _segments.Count && !rangeSegment.IsNull)
        {
            var highlightSegment = _segments[ind];
            Debug.Assert(highlightSegment != null, "null highlight segment");

            if (highlightSegment.Segment.Start.CompareTo(rangeSegment.Start) <= 0)
            {
                if (highlightSegment.Segment.End.CompareTo(rangeSegment.Start) > 0)
                {
                    //split highlightSegment
                    //the split method is smart enough to take care of edge cases - point on start/end of the
                    //segment, points outside the segment etc
                    var res = highlightSegment.Split(rangeSegment.Start, rangeSegment.End, highlightRange);

                    //if the result does not contain the original segment we need to clear the owners
                    if (!res.Contains(highlightSegment))
                        highlightSegment.ClearOwners();

                    _segments.Remove(highlightSegment);
                    _segments.InsertRange(ind, res);
                    ind = ind + res.Count - 1;

                    //check if we need to move to next range segment
                    if (rangeSegment.End.CompareTo(highlightSegment.Segment.End) <= 0)
                    {
                        //get next one
                        var next = rangeEnumerator.MoveNext();
                        Debug.Assert(rangeEnumerator.Current.IsNull || !next ||
                                     rangeSegment.End.CompareTo(rangeEnumerator.Current.Start) <= 0,
                            "overlapped range segments");
                        rangeSegment = next ? rangeEnumerator.Current : TextSegment.Null;
                    }
                    else
                    {
                        //get the piece that is left
                        rangeSegment = new TextSegment(highlightSegment.Segment.End, rangeSegment.End);
                    }

                    //set invalidateStart if needed
                    invalidateStart ??= highlightSegment.Segment.Start;
                }
                else
                {
                    //move to next highlightsegment
                    ind++;
                }
            }
            else
            {
                //set invalidateStart if needed
                invalidateStart ??= rangeSegment.Start;

                if (rangeSegment.End.CompareTo(highlightSegment.Segment.Start) > 0)
                {
                    //add the piece before the highlight segment
                    HighlightSegment temp = new(rangeSegment.Start, highlightSegment.Segment.Start, highlightRange);
                    _segments.Insert(ind++, temp);

                    //now our current segment is the rest of the range segment
                    rangeSegment = new TextSegment(highlightSegment.Segment.Start, rangeSegment.End);
                }
                else
                {
                    //just insert this range segment - it does not cover any highlight segnments. Increment ind
                    //so it points to the same highlight segment
                    _segments.Insert(ind++, new HighlightSegment(rangeSegment.Start, rangeSegment.End, highlightRange));
                    //get next range segment
                    rangeSegment = rangeEnumerator.MoveNext() ? rangeEnumerator.Current : TextSegment.Null;
                }
            }
        }

        //
        if (!rangeSegment.IsNull)
        {
            invalidateStart ??= rangeSegment.Start;
            _segments.Insert(ind++, new HighlightSegment(rangeSegment.Start, rangeSegment.End, highlightRange));
        }

        //check if there are more rangeSegments
        while (rangeEnumerator.MoveNext())
            _segments.Insert(ind++,
                new HighlightSegment(rangeEnumerator.Current.Start, rangeEnumerator.Current.End, highlightRange));

        //set invalidateEnd
        if (invalidateStart != null)
        {
            if (ind == _segments.Count) ind--;
            invalidateEnd = _segments[ind].Segment.End;
        }
    }

    private ITextPointer GetNextForwardPosition(StaticTextPointer pos)
    {
        for (var i = 0; i < _segments.Count; i++)
        {
            var highlightSegment = _segments[i];
            if (pos.CompareTo(highlightSegment.Segment.Start) >= 0)
            {
                if (pos.CompareTo(highlightSegment.Segment.End) < 0)
                    return highlightSegment.Segment.End;
            }
            else
            {
                return highlightSegment.Segment.Start;
            }
        }

        return null;
    }

    private ITextPointer GetNextBackwardPosition(StaticTextPointer pos)
    {
        for (var i = _segments.Count - 1; i >= 0; i--)
        {
            var highlightSegment = _segments[i];
            if (pos.CompareTo(highlightSegment.Segment.End) <= 0)
            {
                if (pos.CompareTo(highlightSegment.Segment.Start) > 0)
                    return highlightSegment.Segment.Start;
            }
            else
            {
                return highlightSegment.Segment.End;
            }
        }

        return null;
    }

    private void GetSpannedSegments(ITextPointer start, ITextPointer end, out int startSeg, out int endSeg)
    {
        startSeg = -1;
        endSeg = -1;
        //add it to Highlight segments
        for (var i = 0; i < _segments.Count; i++)
        {
            var highlightSegment = _segments[i];
            if (highlightSegment.Segment.Start.CompareTo(start) == 0)
                startSeg = i;
            if (highlightSegment.Segment.End.CompareTo(end) == 0)
            {
                endSeg = i;
                break;
            }
        }

        if (startSeg < 0 || endSeg < 0 || startSeg > endSeg)
            Debug.Fail("Mismatched segment data");
    }


    // Argument for the Changed event, encapsulates a highlight change.
    private sealed class AnnotationHighlightChangedEventArgs : HighlightChangedEventArgs
    {
        // Collection of changed content ranges.
        private readonly ReadOnlyCollection<TextSegment> _ranges;

        // Constructor.
        internal AnnotationHighlightChangedEventArgs(ITextPointer start, ITextPointer end)
        {
            TextSegment[] rangeArray = [new(start, end)];

            _ranges = new ReadOnlyCollection<TextSegment>(rangeArray);
        }

        // Collection of changed content ranges.
        internal override IList<TextSegment> Ranges => _ranges;

        // Type identifying the owner of the changed layer.
        internal override Type OwnerType => typeof(HighlightComponent);
    }

    internal sealed class HighlightSegment : Shape
    {
        private readonly List<IHighlightRange> _activeOwners = new();
        private readonly List<TextSegment> _contentSegments = new(1);
        private readonly List<IHighlightRange> _owners;
        private IHighlightRange _cachedTopOwner;
        private bool _isFixedContainer;


        private TextSegment _segment;


        internal HighlightSegment(ITextPointer start, ITextPointer end, IHighlightRange owner)
        {
            List<IHighlightRange> list = new(1);
            list.Add(owner);
            Init(start, end, list);
            _owners = list;
            UpdateOwners();
        }

        internal HighlightSegment(ITextPointer start, ITextPointer end, IList<IHighlightRange> owners)
        {
            Init(start, end, owners);
            //make a copy of the owners
            _owners = new List<IHighlightRange>(owners.Count);
            _owners.AddRange(owners);
            UpdateOwners();
        }


        protected override Geometry DefiningGeometry
        {
            get
            {
                //on fixed document the highlights are drawn in a different way
                if (_isFixedContainer)
                    return Geometry.Empty;

                Debug.Assert(TopOwner != null, "invalid TopOwner");
                var parentView =
                    TextSelectionHelper.GetDocumentPageTextView(
                        TopOwner.Range.Start.CreatePointer(LogicalDirection.Forward));
                Debug.Assert(parentView != null, "geometry parent text view not found");
                GeometryGroup geometry = new();

                if (TopOwner.HighlightContent)
                    foreach (var segment in _contentSegments)
                        GetSegmentGeometry(geometry, segment, parentView);
                else
                    GetSegmentGeometry(geometry, _segment, parentView);

                //reset render transformation of the TopOwner
                var uie = TopOwner as UIElement;
                uie?.RenderTransform = Transform.Identity;

                return geometry;
            }
        }


        internal TextSegment Segment => _segment;

        internal IHighlightRange TopOwner
        {
            get
            {
                if (_activeOwners.Count != 0)
                    return _activeOwners[0];
                //TBD implement Z order
                return _owners.Count > 0 ? _owners[0] : null;
            }
        }


        private Brush OwnerColor
        {
            get
            {
                if (_activeOwners.Count != 0)
                    return new SolidColorBrush(_activeOwners[0].SelectedBackground);
                //TBD implement Z order
                return _owners.Count > 0 ? new SolidColorBrush(_owners[0].Background) : null;
            }
        }

        private void Init(ITextPointer start, ITextPointer end, IList<IHighlightRange> owners)
        {
            Debug.Assert(start != null, "start pointer is null");
            Debug.Assert(end != null, "end pointer is null");
            Debug.Assert(owners != null, "null owners list");
            Debug.Assert(owners.Count > 0, "empty owners list");
            for (var i = 0; i < owners.Count; i++)
                Debug.Assert(owners[i] != null, "null owner");

            _segment = new TextSegment(start, end);
            IsHitTestVisible = false;
            object textContainer = start.TextContainer;
            _isFixedContainer = textContainer is FixedTextContainer or DocumentSequenceTextContainer;

            //check for tables, figures and floaters and extract the content
            GetContent();
        }


        internal void AddOwner(IHighlightRange owner)
        {
            //Find the right place in the list according to TimeStamp and the priority
            //Note: - currently we care only about priority
            for (var i = 0; i < _owners.Count; i++)
                if (_owners[i].Priority < owner.Priority)
                {
                    _owners.Insert(i, owner);
                    UpdateOwners();
                    return;
                }

            //every body has higher priority - add this at the end
            _owners.Add(owner);
            UpdateOwners();
        }

        internal int RemoveOwner(IHighlightRange owner)
        {
            if (_owners.Contains(owner))
            {
                if (_activeOwners.Contains(owner))
                    _activeOwners.Remove(owner);
                _owners.Remove(owner);
                UpdateOwners();
            }

            return _owners.Count;
        }

        internal void AddActiveOwner(IHighlightRange owner)
        {
            //this must be a valid owner
            if (_owners.Contains(owner))
            {
                _activeOwners.Add(owner);
                UpdateOwners();
            }
        }

        private void AddActiveOwners(List<IHighlightRange> owners)
        {
            _activeOwners.AddRange(owners);
            UpdateOwners();
        }

        internal void RemoveActiveOwner(IHighlightRange owner)
        {
            if (_activeOwners.Contains(owner))
            {
                _activeOwners.Remove(owner);
                UpdateOwners();
            }
        }

        internal void ClearOwners()
        {
            _owners.Clear();
            _activeOwners.Clear();
            UpdateOwners();
        }

        internal IList<HighlightSegment> Split(ITextPointer ps, LogicalDirection side)
        {
            IList<HighlightSegment> res = null;
            if (ps.CompareTo(_segment.Start) == 0 || ps.CompareTo(_segment.End) == 0)
            {
                if ((ps.CompareTo(_segment.Start) == 0 && side == LogicalDirection.Forward) ||
                    (ps.CompareTo(_segment.End) == 0 && side == LogicalDirection.Backward))
                {
                    res = new List<HighlightSegment>(1);
                    res.Add(this);
                }
            }
            else if (_segment.Contains(ps))
            {
                res = new List<HighlightSegment>(2);
                res.Add(new HighlightSegment(_segment.Start, ps, _owners));
                res.Add(new HighlightSegment(ps, _segment.End, _owners));
                res[0].AddActiveOwners(_activeOwners);
                res[1].AddActiveOwners(_activeOwners);
            }

            return res;
        }

        internal IList<HighlightSegment> Split(ITextPointer ps1, ITextPointer ps2, IHighlightRange newOwner)
        {
            Debug.Assert(ps1 != null && ps2 != null && ps1.CompareTo(ps2) <= 0, "invalid splitting points");

            IList<HighlightSegment> res = new List<HighlightSegment>();

            if (ps1.CompareTo(ps2) == 0)
            {
                //special processing for equal splitting points
                if (_segment.Start.CompareTo(ps1) > 0 || _segment.End.CompareTo(ps1) < 0)
                    return res;

                if (_segment.Start.CompareTo(ps1) < 0) res.Add(new HighlightSegment(_segment.Start, ps1, _owners));

                //add 0-length segment
                res.Add(new HighlightSegment(ps1, ps1, _owners));

                if (_segment.End.CompareTo(ps1) > 0) res.Add(new HighlightSegment(ps1, _segment.End, _owners));

                //add active owners as well
                foreach (var seg in res) seg.AddActiveOwners(_activeOwners);
            }
            else if (_segment.Contains(ps1))
            {
                var r1 = Split(ps1, LogicalDirection.Forward);
                for (var i = 0; i < r1.Count; i++)
                    if (r1[i].Segment.Contains(ps2))
                    {
                        var r2 = r1[i].Split(ps2, LogicalDirection.Backward);
                        for (var j = 0; j < r2.Count; j++)
                            res.Add(r2[j]);

                        //check if r1[i] needs to be discarded (it can be included in the split result
                        // so we should not discard it in that case)
                        if (!r2.Contains(r1[i]))
                            r1[i].Discard();
                    }
                    else
                    {
                        res.Add(r1[i]);
                    }
            }
            else
            {
                res = Split(ps2, LogicalDirection.Backward);
            }

            if (res != null && res.Count > 0 && newOwner != null)
            {
                //add owner
                if (res.Count == 3)
                {
                    //if we have 3 segments the new owner will go to the middle one
                    res[1].AddOwner(newOwner);
                }
                else if (res[0].Segment.Start.CompareTo(ps1) == 0 ||
                         res[0].Segment.End.CompareTo(ps2) == 0)
                {
                    //if one of the splitting points is on the corresponding end of the first
                    //segment it will have the new owner
                    res[0].AddOwner(newOwner);
                }
                else
                {
                    //if we have 1 segment we should go through the else above, so they must be 2
                    Debug.Assert(res.Count == 2, "unexpected resulting segment count after split");
                    res[1].AddOwner(newOwner);
                }
            }

            return res;
        }

        internal void UpdateOwners()
        {
            if (_cachedTopOwner != TopOwner)
            {
                //remove it from the old owner children
                _cachedTopOwner?.RemoveChild(this);
                _cachedTopOwner = TopOwner;

                //add it to the new owner children
                _cachedTopOwner?.AddChild(this);
            }

            Fill = OwnerColor;
        }

        internal void Discard()
        {
            TopOwner?.RemoveChild(this);
            _activeOwners.Clear();
            _owners.Clear();
        }


        private void GetSegmentGeometry(GeometryGroup geometry, TextSegment segment, ITextView parentView)
        {
            var textViews = TextSelectionHelper.GetDocumentPageTextViews(segment);
            Debug.Assert(textViews != null, "geometry text view not found");

            foreach (var view in textViews)
            {
                var viewGeometry = GetPageGeometry(segment, view, parentView);
                if (viewGeometry != null)
                    geometry.Children.Add(viewGeometry);
            }
        }

        private Geometry GetPageGeometry(TextSegment segment, ITextView view, ITextView parentView)
        {
            Debug.Assert(view != null && parentView != null, "null text view");
            //in the initial layout update the TextViews might be invalid. This is OK
            //since there will be a second pass
            if (!view.IsValid || !parentView.IsValid)
                return null;

            //Debug.Assert((view.RenderScope != null) && (parentView.RenderScope != null), "null text view render scope");
            if (view.RenderScope == null || parentView.RenderScope == null)
                return null;

            Geometry pageGeometry = null;
            pageGeometry = view.GetTightBoundingGeometryFromTextPositions(segment.Start, segment.End);

            if (pageGeometry != null)
                if (parentView != null)
                {
                    var additionalTransform = (Transform)view.RenderScope.TransformToVisual(parentView.RenderScope);
                    if (pageGeometry.Transform != null)
                    {
                        //we need to create geometry group in this case
                        TransformGroup group = new();
                        group.Children.Add(pageGeometry.Transform);
                        group.Children.Add(additionalTransform);
                        pageGeometry.Transform = group;
                    }
                    else
                    {
                        //now set the transformation
                        pageGeometry.Transform = additionalTransform;
                    }
                }

            return pageGeometry;
        }

        private void GetContent()
        {
            Debug.Assert(!_segment.IsNull, "null TextSegment");
            _contentSegments.Clear();

            var cursor = _segment.Start.CreatePointer();
            ITextPointer segmentStart = null;

            while (cursor.CompareTo(_segment.End) < 0)
            {
                var nextContext = cursor.GetPointerContext(LogicalDirection.Forward);
                if (nextContext == TextPointerContext.ElementStart)
                {
                    var elementType = cursor.GetElementType(LogicalDirection.Forward);
                    if (typeof(Run).IsAssignableFrom(elementType) ||
                        typeof(BlockUIContainer).IsAssignableFrom(elementType))
                        // Open new segment if it was not opened already
                        OpenSegment(ref segmentStart, cursor);
                    else if (typeof(Table).IsAssignableFrom(elementType) ||
                             typeof(Floater).IsAssignableFrom(elementType) ||
                             typeof(Figure).IsAssignableFrom(elementType))
                        // Start of table encountered. Add previous segment to the collection
                        CloseSegment(ref segmentStart, cursor, _segment.End);
                    cursor.MoveToNextContextPosition(LogicalDirection.Forward);

                    if (typeof(Run).IsAssignableFrom(elementType) ||
                        typeof(BlockUIContainer).IsAssignableFrom(elementType))
                        // Skip the whole element - it dos not contain Tables, Figures or Floaters
                        cursor.MoveToElementEdge(ElementEdge.AfterEnd);
                }
                else if (nextContext == TextPointerContext.ElementEnd)
                {
                    var elementType = cursor.ParentType;
                    if (typeof(TableCell).IsAssignableFrom(elementType) ||
                        typeof(Floater).IsAssignableFrom(elementType) ||
                        typeof(Figure).IsAssignableFrom(elementType))
                        // End of cell encountered. Add the previous segment to the collection
                        CloseSegment(ref segmentStart, cursor, _segment.End);

                    // Skip the closing tag
                    cursor.MoveToNextContextPosition(LogicalDirection.Forward);
                }
                else if (nextContext is TextPointerContext.Text or TextPointerContext.EmbeddedElement)
                {
                    // Open new segment if it was not opened already
                    OpenSegment(ref segmentStart, cursor);

                    // Skip the text run
                    cursor.MoveToNextContextPosition(LogicalDirection.Forward);
                }
                else
                {
                    Invariant.Assert(false, "unexpected TextPointerContext");
                }
            }

            // Close the last segment
            CloseSegment(ref segmentStart, cursor, _segment.End);
        }


        // Opens a segment for the following portion
        private void OpenSegment(ref ITextPointer segmentStart, ITextPointer cursor)
        {
            // Create normalized position for the segment start
            segmentStart ??= cursor.GetInsertionPosition(LogicalDirection.Forward);
        }


        // Adds individual segment to a collection
        private void CloseSegment(ref ITextPointer segmentStart, ITextPointer cursor, ITextPointer end)
        {
            if (segmentStart != null)
            {
                // Check for going beyond the end
                if (cursor.CompareTo(end) > 0) cursor = end;

                // Create normalized position for the segment end
                var segmentEnd = cursor.GetInsertionPosition(LogicalDirection.Backward);

                // Add segment to the collection if it is not empty
                if (segmentStart.CompareTo(segmentEnd) < 0)
                    _contentSegments.Add(new TextSegment(segmentStart, segmentEnd));

                // Close the previous segment
                segmentStart = null;
            }
        }
    }
}