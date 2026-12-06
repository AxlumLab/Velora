// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//#define POINTS_FILTER_TRACE

using System.Windows;
using System.Windows.Ink;

namespace MS.Internal.Ink;

internal class ErasingStroke
{
    internal ErasingStroke(StylusShape erasingShape)
    {
        Debug.Assert(erasingShape != null);
        _nodeIterator = new StrokeNodeIterator(erasingShape);
    }

    internal ErasingStroke(StylusShape erasingShape, IEnumerable<Point> path)
        : this(erasingShape)
    {
        MoveTo(path);
    }


    internal void MoveTo(IEnumerable<Point> path)
    {
        Debug.Assert(path != null && IEnumerablePointHelper.GetCount(path) != 0);
        var points = IEnumerablePointHelper.GetPointArray(path);

        if (_erasingStrokeNodes == null)
            _erasingStrokeNodes = new List<StrokeNode>(points.Length);
        else
            _erasingStrokeNodes.Clear();


        _bounds = Rect.Empty;
        _nodeIterator = _nodeIterator.GetIteratorForNextSegment(points.Length > 1 ? FilterPoints(points) : points);
        for (var i = 0; i < _nodeIterator.Count; i++)
        {
            var strokeNode = _nodeIterator[i];
            _bounds.Union(strokeNode.GetBoundsConnected());
            _erasingStrokeNodes.Add(strokeNode);
        }
#if POINTS_FILTER_TRACE
        _totalPointsAdded += path.Length;
        System.Diagnostics.Debug.WriteLine(String.Format("Total Points added: {0} screened: {1} collinear screened: {2}", _totalPointsAdded, _totalPointsScreened, _collinearPointsScreened));
#endif
    }

    internal Rect Bounds => _bounds;

    internal bool HitTest(StrokeNodeIterator iterator)
    {
        Debug.Assert(iterator != null);

        if (_erasingStrokeNodes == null || _erasingStrokeNodes.Count == 0) return false;

        var inkSegmentBounds = Rect.Empty;
        for (var i = 0; i < iterator.Count; i++)
        {
            var inkStrokeNode = iterator[i];
            var inkNodeBounds = inkStrokeNode.GetBounds();
            inkSegmentBounds.Union(inkNodeBounds);

            if (inkSegmentBounds.IntersectsWith(_bounds))
                // can be optimized (using pre-computed bounds
                // of parts of the erasing stroke)
                foreach (var erasingStrokeNode in _erasingStrokeNodes)
                    if (inkSegmentBounds.IntersectsWith(erasingStrokeNode.GetBoundsConnected())
                        && erasingStrokeNode.HitTest(inkStrokeNode))
                        return true;
        }

        return false;
    }

    internal bool EraseTest(StrokeNodeIterator iterator, List<StrokeIntersection> intersections)
    {
        Debug.Assert(iterator != null);
        Debug.Assert(intersections != null);
        intersections.Clear();

        List<StrokeFIndices> eraseAt = new();

        if (_erasingStrokeNodes == null || _erasingStrokeNodes.Count == 0) return false;

        var inkSegmentBounds = Rect.Empty;
        for (var x = 0; x < iterator.Count; x++)
        {
            var inkStrokeNode = iterator[x];
            var inkNodeBounds = inkStrokeNode.GetBounds();
            inkSegmentBounds.Union(inkNodeBounds);

            if (inkSegmentBounds.IntersectsWith(_bounds))
            {
                // can be optimized (using pre-computed bounds
                // of parts of the erasing stroke)
                var index = eraseAt.Count;
                foreach (var erasingStrokeNode in _erasingStrokeNodes)
                {
                    if (!inkSegmentBounds.IntersectsWith(erasingStrokeNode.GetBoundsConnected())) continue;

                    var fragment = inkStrokeNode.CutTest(erasingStrokeNode);
                    if (fragment.IsEmpty) continue;

                    // Merge it with the other results for this ink segment
                    var inserted = false;
                    for (var i = index; i < eraseAt.Count; i++)
                    {
                        var lastFragment = eraseAt[i];
                        if (fragment.BeginFIndex < lastFragment.EndFIndex)
                        {
                            // If the fragments overlap, merge them
                            if (fragment.EndFIndex > lastFragment.BeginFIndex)
                            {
                                fragment = new StrokeFIndices(
                                    Math.Min(lastFragment.BeginFIndex, fragment.BeginFIndex),
                                    Math.Max(lastFragment.EndFIndex, fragment.EndFIndex));

                                // If the fragment doesn't go beyond lastFragment, break
                                if (fragment.EndFIndex <= lastFragment.EndFIndex || i + 1 == eraseAt.Count)
                                {
                                    inserted = true;
                                    eraseAt[i] = fragment;
                                    break;
                                }

                                eraseAt.RemoveAt(i);
                                i--;
                            }
                            // insert otherwise
                            else
                            {
                                eraseAt.Insert(i, fragment);
                                inserted = true;
                                break;
                            }
                        }
                    }

                    // If not merged nor inserted, add it to the end of the list
                    if (!inserted) eraseAt.Add(fragment);
                    // Break out if the entire ink segment is hit - {BeforeFirst, AfterLast}
                    if (eraseAt[^1].IsFull) break;
                }

                // Merge inter-segment overlapping fragments
                if (index > 0 && index < eraseAt.Count)
                {
                    var lastFragment = eraseAt[index - 1];
                    if (DoubleUtil.AreClose(lastFragment.EndFIndex, StrokeFIndices.AfterLast))
                    {
                        if (DoubleUtil.AreClose(eraseAt[index].BeginFIndex, StrokeFIndices.BeforeFirst))
                        {
                            lastFragment.EndFIndex = eraseAt[index].EndFIndex;
                            eraseAt[index - 1] = lastFragment;
                            eraseAt.RemoveAt(index);
                        }
                        else
                        {
                            lastFragment.EndFIndex = inkStrokeNode.Index;
                            eraseAt[index - 1] = lastFragment;
                        }
                    }
                }
            }

            // Start next ink segment
            inkSegmentBounds = inkNodeBounds;
        }

        if (eraseAt.Count != 0)
            foreach (var segment in eraseAt)
                intersections.Add(new StrokeIntersection(segment.BeginFIndex, StrokeFIndices.AfterLast,
                    StrokeFIndices.BeforeFirst, segment.EndFIndex));

        return eraseAt.Count != 0;
    }


    private Point[] FilterPoints(Point[] path)
    {
        Debug.Assert(path.Length > 1);
        Point back2, back1;
        int i;
        List<Point> newPath = new();
        if (_nodeIterator.Count == 0)
        {
            newPath.Add(path[0]);
            newPath.Add(path[1]);
            back2 = path[0];
            back1 = path[1];
            i = 2;
        }
        else
        {
            newPath.Add(path[0]);
            back2 = _nodeIterator[_nodeIterator.Count - 1].Position;
            back1 = path[0];
            i = 1;
        }

        while (i < path.Length)
        {
            if (DoubleUtil.AreClose(back1, path[i]))
            {
                // Filter out duplicate points
                i++;
                continue;
            }

            var begin = back2 - back1;
            var end = path[i] - back1;
            //On a line defined by begin & end,  finds the findex of the point nearest to the origin (0,0).
            var findex = StrokeNodeOperations.GetProjectionFIndex(begin, end);

            if (DoubleUtil.IsBetweenZeroAndOne(findex))
            {
                var v = begin + (end - begin) * findex;
                if (v.LengthSquared < CollinearTolerance)
                {
                    // The point back1 can be considered as on the line from back2 to the toTest StrokeNode.
                    // Modify the previous point.
                    newPath[^1] = path[i];
                    back1 = path[i];
                    i++;
#if POINTS_FILTER_TRACE
                    _collinearPointsScreened ++;
#endif
                    continue;
                }
            }

            // Add the surviving point into the list.
            newPath.Add(path[i]);
            back2 = back1;
            back1 = path[i];
            i++;
        }
#if POINTS_FILTER_TRACE
        _totalPointsScreened += path.Length - newPath.Count;
#endif
        return [.. newPath];
    }


    private StrokeNodeIterator _nodeIterator;
    private List<StrokeNode> _erasingStrokeNodes;
    private Rect _bounds = Rect.Empty;

#if POINTS_FILTER_TRACE
    private int                     _totalPointsAdded = 0;
    private int                     _totalPointsScreened = 0;
    private int                     _collinearPointsScreened = 0;
#endif

    // The collinear tolerance used in points filtering algorithm. The valie
    // should be further tuned considering trade-off of performance and accuracy.
    // In general, the larger the value, more points are filtered but less accurate.
    // For a value of 0.5, typically 70% - 80% percent of the points are filtered out.
    private const double CollinearTolerance = 0.1f;
}