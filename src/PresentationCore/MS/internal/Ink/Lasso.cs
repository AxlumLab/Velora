// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows;
using System.Windows.Ink;

namespace MS.Internal.Ink;

internal class Lasso
{
    private const double MinDistance = 1.0;


    private Rect _bounds = Rect.Empty;

    internal Lasso()
    {
        PointsList = new List<Point>();
    }


    internal Rect Bounds
    {
        get => _bounds;
        set => _bounds = value;
    }

    internal bool IsEmpty
    {
        get
        {
            Debug.Assert(PointsList != null);
            // The value is based on the assumption that the lasso is normalized
            // i.e. it has no duplicate points or collinear sibling segments.
            return PointsList.Count < 3;
        }
    }

    internal int PointCount
    {
        get
        {
            Debug.Assert(PointsList != null);
            return PointsList.Count;
        }
    }

    internal Point this[int index]
    {
        get
        {
            Debug.Assert(PointsList != null);
            Debug.Assert(0 <= index && index < PointsList.Count);

            return PointsList[index];
        }
    }

    internal bool IsIncrementalLassoDirty { get; set; }

    protected List<Point> PointsList { get; }

    internal void AddPoints(IEnumerable<Point> points)
    {
        Debug.Assert(null != points);

        foreach (var point in points) AddPoint(point);
    }

    internal void AddPoint(Point point)
    {
        Debug.Assert(PointsList != null);
        if (!Filter(point))
            // The point is not filtered, add it to the lasso
            AddPointImpl(point);
    }

    internal bool Contains(Point point)
    {
        Debug.Assert(PointsList != null);

        if (!_bounds.Contains(point)) return false;

        var isHigher = false;
        var last = PointsList.Count;
        while (--last >= 0)
            if (!DoubleUtil.AreClose(PointsList[last].Y, point.Y))
            {
                isHigher = point.Y < PointsList[last].Y;
                break;
            }

        var isInside = false;
        var prevLassoPoint = PointsList[^1];
        for (var i = 0; i < PointsList.Count; i++)
        {
            var lassoPoint = PointsList[i];
            if (DoubleUtil.AreClose(lassoPoint.Y, point.Y))
            {
                if (DoubleUtil.AreClose(lassoPoint.X, point.X))
                {
                    isInside = true;
                    break;
                }

                if (0 != i && DoubleUtil.AreClose(prevLassoPoint.Y, point.Y) &&
                    DoubleUtil.GreaterThanOrClose(point.X, Math.Min(prevLassoPoint.X, lassoPoint.X)) &&
                    DoubleUtil.LessThanOrClose(point.X, Math.Max(prevLassoPoint.X, lassoPoint.X)))
                {
                    isInside = true;
                    break;
                }
            }
            else if (isHigher != point.Y < lassoPoint.Y)
            {
                isHigher = !isHigher;
                if (DoubleUtil.GreaterThanOrClose(point.X, Math.Max(prevLassoPoint.X, lassoPoint.X)))
                {
                    // there certainly is an intersection on the left
                    isInside = !isInside;
                }
                else if (DoubleUtil.GreaterThanOrClose(point.X, Math.Min(prevLassoPoint.X, lassoPoint.X)))
                {
                    // The X of the point lies within the x ranges for the segment.
                    // Calculate the x value of the point where the segment intersects with the line.
                    var lassoSegment = lassoPoint - prevLassoPoint;
                    Debug.Assert(lassoSegment.Y != 0);
                    var x = prevLassoPoint.X + lassoSegment.X / lassoSegment.Y * (point.Y - prevLassoPoint.Y);
                    if (DoubleUtil.GreaterThanOrClose(point.X, x)) isInside = !isInside;
                }
            }

            prevLassoPoint = lassoPoint;
        }

        return isInside;
    }

    internal StrokeIntersection[] HitTest(StrokeNodeIterator iterator)
    {
        Debug.Assert(PointsList != null);
        Debug.Assert(iterator != null);

        if (PointsList.Count < 3)
            //
            // it takes at least 3 points to create a lasso
            //
            return [];

        //
        // We're about to perform hit testing with a lasso.
        // To do so we need to iterate through each StrokeNode.
        // As we do, we calculate the bounding rect between it
        // and the previous StrokeNode and store this in 'currentStrokeSegmentBounds'
        //
        // Next, we check to see if that StrokeNode pair's bounding box intersects
        // with the bounding box of the Lasso points.  If not, we continue iterating through
        // StrokeNode pairs.
        //
        // If it does, we do a more granular hit test by pairing points in the Lasso, getting
        // their bounding box and seeing if that bounding box intersects our current StrokeNode
        // pair
        //

        Point lastNodePosition = new();
        var lassoLastPoint = PointsList[^1];
        var currentStrokeSegmentBounds = Rect.Empty;

        // Initilize the current crossing to be an empty one
        var currentCrossing = LassoCrossing.EmptyCrossing;

        // Creat a list to hold all the crossings
        List<LassoCrossing> crossingList = new();
        for (var i = 0; i < iterator.Count; i++)
        {
            var strokeNode = iterator[i];
            var nodeBounds = strokeNode.GetBounds();
            currentStrokeSegmentBounds.Union(nodeBounds);

            // Skip the node if it's outside of the lasso's bounds
            if (currentStrokeSegmentBounds.IntersectsWith(_bounds))
            {
                // currentStrokeSegmentBounds, made up of the bounding box of
                // this StrokeNode unioned with the last StrokeNode,
                // intersects the lasso bounding box.
                //
                // Now we need to iterate through the lasso points and find out where they cross
                //
                var lastPoint = lassoLastPoint;
                foreach (var point in PointsList)
                {
                    //
                    // calculate a segment of the lasso from the last point
                    // to the current point
                    //
                    Rect lassoSegmentBounds = new(lastPoint, point);

                    //
                    // see if this lasso segment intersects with the current stroke segment
                    //
                    if (!currentStrokeSegmentBounds.IntersectsWith(lassoSegmentBounds))
                    {
                        lastPoint = point;
                        continue;
                    }

                    //
                    // the lasso segment DOES intersect with the current stroke segment
                    // find out precisely where
                    //
                    var strokeFIndices = strokeNode.CutTest(lastPoint, point);

                    lastPoint = point;
                    if (strokeFIndices.IsEmpty)
                        // current lasso segment does not hit the stroke segment, continue with the next lasso point
                        continue;

                    // Create a potentially new crossing for the current hit testing result.
                    LassoCrossing potentialNewCrossing = new(strokeFIndices, strokeNode);

                    // Try to merge with the current crossing. If the merge is succussful (return true), the new crossing is actually
                    // continueing the current crossing, so do not start a new crossing. Otherwise, start a new one and add the existing
                    // one to the list.
                    if (!currentCrossing.Merge(potentialNewCrossing))
                    {
                        // start a new crossing and add the existing on to the list
                        crossingList.Add(currentCrossing);
                        currentCrossing = potentialNewCrossing;
                    }
                }
            }

            // Continue with the next node
            currentStrokeSegmentBounds = nodeBounds;
            lastNodePosition = strokeNode.Position;
        }


        // Adding the last crossing to the list, if valid
        if (!currentCrossing.IsEmpty) crossingList.Add(currentCrossing);

        // Handle the special case of no intersection at all
        if (crossingList.Count == 0)
        {
            // the stroke was either completely inside the lasso
            // or outside the lasso
            if (Contains(lastNodePosition))
            {
                StrokeIntersection[] strokeIntersections = [StrokeIntersection.Full];
                return strokeIntersections;
            }

            return [];
        }

        // It is still possible that the current crossing list is not sorted or overlapping.
        // Sort the list and merge the overlapping ones.
        SortAndMerge(ref crossingList);

        // Produce the hit test results and store them in a list
        List<StrokeIntersection> strokeIntersectionList = new();
        ProduceHitTestResults(crossingList, strokeIntersectionList);

        return [.. strokeIntersectionList];
    }

    private static void SortAndMerge(ref List<LassoCrossing> crossingList)
    {
        // Sort the crossings based on the BeginFIndex values
        crossingList.Sort();

        List<LassoCrossing> mergedList = new();
        var mcrossing = LassoCrossing.EmptyCrossing;
        foreach (var crossing in crossingList)
        {
            Debug.Assert(!crossing.IsEmpty && crossing.StartNode.IsValid && crossing.EndNode.IsValid);
            if (!mcrossing.Merge(crossing))
            {
                Debug.Assert(!mcrossing.IsEmpty && mcrossing.StartNode.IsValid && mcrossing.EndNode.IsValid);
                mergedList.Add(mcrossing);
                mcrossing = crossing;
            }
        }

        if (!mcrossing.IsEmpty)
        {
            Debug.Assert(!mcrossing.IsEmpty && mcrossing.StartNode.IsValid && mcrossing.EndNode.IsValid);
            mergedList.Add(mcrossing);
        }

        crossingList = mergedList;
    }


    private bool SegmentWithinLasso(StrokeNode strokeNode, double fIndex)
    {
        bool currentSegmentWithinLasso;
        if (DoubleUtil.AreClose(fIndex, StrokeFIndices.BeforeFirst))
            // This should check against the very first stroke node
            currentSegmentWithinLasso = Contains(strokeNode.GetPointAt(0f));
        else if (DoubleUtil.AreClose(fIndex, StrokeFIndices.AfterLast))
            // This should check against the last stroke node
            currentSegmentWithinLasso = Contains(strokeNode.Position);
        else
            currentSegmentWithinLasso = Contains(strokeNode.GetPointAt(fIndex));

        return currentSegmentWithinLasso;
    }

    private void ProduceHitTestResults(
        List<LassoCrossing> crossingList, List<StrokeIntersection> strokeIntersections)
    {
        var previousSegmentInsideLasso = false;
        for (var x = 0; x <= crossingList.Count; x++)
        {
            var currentSegmentWithinLasso = false;
            var canMerge = true;
            StrokeIntersection si = new();
            if (x == 0)
            {
                si.HitBegin = StrokeFIndices.BeforeFirst;
                si.InBegin = StrokeFIndices.BeforeFirst;
            }
            else
            {
                si.InBegin = crossingList[x - 1].FIndices.EndFIndex;
                si.HitBegin = crossingList[x - 1].FIndices.BeginFIndex;
                currentSegmentWithinLasso = SegmentWithinLasso(crossingList[x - 1].EndNode, si.InBegin);
            }

            if (x == crossingList.Count)
            {
                // For a special case when the last intersection is something like (1.2, AL).
                // As a result the last InSegment should be empty.
                if (DoubleUtil.AreClose(si.InBegin, StrokeFIndices.AfterLast))
                    si.InEnd = StrokeFIndices.BeforeFirst;
                else
                    si.InEnd = StrokeFIndices.AfterLast;
                si.HitEnd = StrokeFIndices.AfterLast;
            }
            else
            {
                si.InEnd = crossingList[x].FIndices.BeginFIndex;

                // For a speical case when the first intersection is something like (BF, 0.67).
                // As a result the first InSegment should be empty
                if (DoubleUtil.AreClose(si.InEnd, StrokeFIndices.BeforeFirst))
                {
                    Debug.Assert(DoubleUtil.AreClose(si.InBegin, StrokeFIndices.BeforeFirst));
                    si.InBegin = StrokeFIndices.AfterLast;
                }

                si.HitEnd = crossingList[x].FIndices.EndFIndex;
                currentSegmentWithinLasso = SegmentWithinLasso(crossingList[x].StartNode, si.InEnd);

                // If both the start and end position of the current crossing is
                // outside the lasso, the crossing is a hit-only intersection, i.e., the in-segment is empty.
                if (!currentSegmentWithinLasso && !SegmentWithinLasso(crossingList[x].EndNode, si.HitEnd))
                {
                    currentSegmentWithinLasso = true;
                    si.HitBegin = crossingList[x].FIndices.BeginFIndex;
                    si.InBegin = StrokeFIndices.AfterLast;
                    si.InEnd = StrokeFIndices.BeforeFirst;
                    canMerge = false;
                }
            }

            if (currentSegmentWithinLasso)
            {
                if (x > 0 && previousSegmentInsideLasso && canMerge)
                {
                    // we need to consolidate with the previous segment
                    var previousIntersection = strokeIntersections[^1];

                    // For example: previousIntersection = [BF, AL, BF, 0.0027], si = [BF, 0.0027, 0.049, 0.063]
                    if (previousIntersection.InSegment.IsEmpty) previousIntersection.InBegin = si.InBegin;
                    previousIntersection.InEnd = si.InEnd;
                    previousIntersection.HitEnd = si.HitEnd;
                    strokeIntersections[^1] = previousIntersection;
                }
                else
                {
                    strokeIntersections.Add(si);
                }

                if (DoubleUtil.AreClose(si.HitEnd, StrokeFIndices.AfterLast))
                    // The strokeIntersections already cover the end of the stroke. No need to continue.
                    return;
            }

            previousSegmentInsideLasso = currentSegmentWithinLasso;
        }
    }

    protected virtual bool Filter(Point point)
    {
        // First point should not be filtered
        if (0 == PointsList.Count) return false;
        // ISSUE-2004/06/14-vsmirnov - If the new segment is collinear with the last one,
        // don't add the point but modify the last point instead.
        var lastPoint = PointsList[^1];
        var vector = point - lastPoint;

        // The point will be filtered out, i.e. not added to the list, if the distance to the previous point is
        // within the tolerance
        return Math.Abs(vector.X) < MinDistance && Math.Abs(vector.Y) < MinDistance;
    }

    protected virtual void AddPointImpl(Point point)
    {
        PointsList.Add(point);
        _bounds.Union(point);
    }


    private struct LassoCrossing : IComparable
    {
        internal StrokeFIndices FIndices;
        internal StrokeNode StartNode;
        internal StrokeNode EndNode;

        public LassoCrossing(StrokeFIndices newFIndices, StrokeNode strokeNode)
        {
            Debug.Assert(!newFIndices.IsEmpty);
            Debug.Assert(strokeNode.IsValid);
            FIndices = newFIndices;
            StartNode = EndNode = strokeNode;
        }

        public override string ToString()
        {
            return FIndices.ToString();
        }

        public static LassoCrossing EmptyCrossing
        {
            get
            {
                LassoCrossing crossing = new()
                {
                    FIndices = StrokeFIndices.Empty
                };
                return crossing;
            }
        }

        public bool IsEmpty => FIndices.IsEmpty;

        public int CompareTo(object obj)
        {
            Debug.Assert(obj is LassoCrossing);
            var crossing = (LassoCrossing)obj;
            if (crossing.IsEmpty && IsEmpty) return 0;

            if (crossing.IsEmpty) return 1;

            if (IsEmpty) return -1;

            return FIndices.CompareTo(crossing.FIndices);
        }

        public bool Merge(LassoCrossing crossing)
        {
            if (crossing.IsEmpty) return false;

            if (FIndices.IsEmpty && !crossing.IsEmpty)
            {
                FIndices = crossing.FIndices;
                StartNode = crossing.StartNode;
                EndNode = crossing.EndNode;
                return true;
            }

            if (DoubleUtil.GreaterThanOrClose(crossing.FIndices.EndFIndex, FIndices.BeginFIndex) &&
                DoubleUtil.GreaterThanOrClose(FIndices.EndFIndex, crossing.FIndices.BeginFIndex))
            {
                if (DoubleUtil.LessThan(crossing.FIndices.BeginFIndex, FIndices.BeginFIndex))
                {
                    FIndices.BeginFIndex = crossing.FIndices.BeginFIndex;
                    StartNode = crossing.StartNode;
                }

                if (DoubleUtil.GreaterThan(crossing.FIndices.EndFIndex, FIndices.EndFIndex))
                {
                    FIndices.EndFIndex = crossing.FIndices.EndFIndex;
                    EndNode = crossing.EndNode;
                }

                return true;
            }

            return false;
        }
    }
}

internal class SingleLoopLasso : Lasso
{
    private static readonly double NoIntersection = StrokeFIndices.BeforeFirst;

    private bool _hasLoop;
    private Rect _prevBounds = Rect.Empty;

    protected override bool Filter(Point point)
    {
        var points = PointsList;

        // First point should not be filtered
        if (0 == points.Count)
            // Just add the new point to the lasso
            return false;

        // Don't add this point if the lasso already has a loop; or
        // if it's filtered by base class's filter.
        if (_hasLoop || base.Filter(point))
            // Don't add this point to the lasso.
            return true;

        double intersection = 0f;

        // Now check whether the line lastPoint->point intersect with the
        // existing lasso.

        if (GetIntersectionWithExistingLasso(point, ref intersection))
        {
            Debug.Assert(intersection >= 0 && intersection <= points.Count - 2);

            if (intersection == points.Count - 2) return true;

            // Adding the new point will form a loop
            var i = (int)intersection;

            if (!DoubleUtil.AreClose(i, intersection))
            {
                // Move points[i] to the intersection position
                Point intersectionPoint = new(0, 0)
                {
                    X = points[i].X + (intersection - i) * (points[i + 1].X - points[i].X),
                    Y = points[i].Y + (intersection - i) * (points[i + 1].Y - points[i].Y)
                };
                points[i] = intersectionPoint;
                IsIncrementalLassoDirty = true;
            }

            // Since the lasso has a self loop and the loop starts at points[i], points[0] to
            // points[i-1] should be removed
            if (i > 0)
            {
                points.RemoveRange(0, i); // Remove points[0] to points[i-1]
                IsIncrementalLassoDirty = true;
            }

            if (IsIncrementalLassoDirty)
            {
                // Update the bounds
                var bounds = Rect.Empty;
                for (var j = 0; j < points.Count; j++) bounds.Union(points[j]);
                Bounds = bounds;
            }

            // The lasso has a self_loop, any more points will be neglected.
            _hasLoop = true;

            // Don't add this point to the lasso.
            return true;
        }

        // Just add the new point to the lasso
        return false;
    }

    protected override void AddPointImpl(Point point)
    {
        _prevBounds = Bounds;
        base.AddPointImpl(point);
    }

    private bool GetIntersectionWithExistingLasso(Point point, ref double bIndex)
    {
        var points = PointsList;
        var count = points.Count;

        Rect newRect = new(points[count - 1], point);

        if (!_prevBounds.IntersectsWith(newRect))
            // The point is not contained in the bound of the existing lasso, no intersection.
            return false;

        for (var i = 0; i < count - 2; i++)
        {
            Rect currRect = new(points[i], points[i + 1]);
            if (!currRect.IntersectsWith(newRect)) continue;

            var s = FindIntersection(
                points[count - 1] - points[i],
                point - points[i],
                new Vector(0, 0),
                points[i + 1] - points[i]);

            if (s is >= 0 and <= 1)
            {
                // Intersection found, adjust the fIndex
                bIndex = i + s;
                return true;
            }
        }

        // No intersection
        return false;
    }


    private static double FindIntersection(Vector hitBegin, Vector hitEnd, Vector orgBegin, Vector orgEnd)
    {
        Debug.Assert(hitEnd != hitBegin && orgBegin != orgEnd);

        // Source: http://isc.faqs.org/faqs/graphics/algorithms-faq/
        // Subject 1.03: How do I find intersections of 2 2D line segments?
        //
        // Let A,B,C,D be 2-space position vectors.  Then the directed line
        // segments AB & CD are given by:
        //
        // AB=A+r(B-A), r in [0,1]
        // CD=C+s(D-C), s in [0,1]
        //
        // If AB & CD intersect, then
        //
        // A+r(B-A)=C+s(D-C), or  Ax+r(Bx-Ax)=Cx+s(Dx-Cx)
        // Ay+r(By-Ay)=Cy+s(Dy-Cy)  for some r,s in [0,1]
        //
        // Solving the above for r and s yields
        //
        //      (Ay-Cy)(Dx-Cx)-(Ax-Cx)(Dy-Cy)
        //  r = -----------------------------  (eqn 1)
        //      (Bx-Ax)(Dy-Cy)-(By-Ay)(Dx-Cx)
        //
        //      (Ay-Cy)(Bx-Ax)-(Ax-Cx)(By-Ay)
        //  s = -----------------------------  (eqn 2)
        //      (Bx-Ax)(Dy-Cy)-(By-Ay)(Dx-Cx)
        //
        // Let P be the position vector of the intersection point, then
        //
        //  P=A+r(B-A) or Px=Ax+r(Bx-Ax) and Py=Ay+r(By-Ay)
        //
        // By examining the values of r & s, you can also determine some
        // other limiting conditions:
        //  If 0 <= r <= 1 && 0 <= s <= 1, intersection exists
        //  r < 0 or r > 1 or s < 0 or s > 1 line segments do not intersect
        //  If the denominator in eqn 1 is zero, AB & CD are parallel
        //  If the numerator in eqn 1 is also zero, AB & CD are collinear.
        //  If they are collinear, then the segments may be projected to the x-
        //  or y-axis, and overlap of the projected intervals checked.
        //
        // If the intersection point of the 2 lines are needed (lines in this
        // context mean infinite lines) regardless whether the two line
        // segments intersect, then
        //  If r > 1, P is located on extension of AB
        //  If r < 0, P is located on extension of BA
        //  If s > 1, P is located on extension of CD
        //  If s < 0, P is located on extension of DC
        // Also note that the denominators of eqn 1 & 2 are identical.
        //
        // References:
        // [O'Rourke (C)] pp. 249-51
        // [Gems III] pp. 199-202 "Faster Line Segment Intersection,"

        // Calculate the vectors.
        var AB = orgEnd - orgBegin; // B - A
        var CA = orgBegin - hitBegin; // A - C
        var CD = hitEnd - hitBegin; // D - C
        var det = Vector.Determinant(AB, CD);

        if (DoubleUtil.IsZero(det))
            // The segments are parallel. no intersection
            return NoIntersection;

        var r = AdjustFIndex(Vector.Determinant(AB, CA) / det);

        if (r is >= 0 and <= 1)
        {
            // The line defined AB does cross the segment CD.
            var s = AdjustFIndex(Vector.Determinant(CD, CA) / det);
            if (s is >= 0 and <= 1)
                // The crossing point is on the segment AB as well.
                // Intersection found.
                return s;
        }

        // No intersection found
        return NoIntersection;
    }

    internal static double AdjustFIndex(double findex)
    {
        return DoubleUtil.IsZero(findex) ? 0 : DoubleUtil.IsOne(findex) ? 1 : findex;
    }
}