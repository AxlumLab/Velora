// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Media;
using MS.Internal;
using MS.Internal.Ink;

namespace System.Windows.Ink;

public partial class StrokeCollection : Collection<Stroke>, INotifyPropertyChanged, INotifyCollectionChanged
{
    public Rect GetBounds()
    {
        var bounds = Rect.Empty;
        foreach (var stroke in this)
            // Presharp gives a warning when get methods might deref a null.  It's complaining
            // here that 'stroke'' could be null, but StrokeCollection never allows nulls to be added
            // so this is not possible
            bounds.Union(stroke.GetBounds());
        return bounds;
    }

    // ISSUE-2004/12/13-XIAOTU: In M8.2, the following two tap-hit APIs return the top-hit stroke,
    // giving preference to non-highlighter strokes. We have decided not to treat highlighter and
    // non-highlighter differently and only return the top-hit stroke. But there are two remaining
    // open-issues on this:
    //  1. Do we need to make these two APIs virtual, so user can treat highlighter differently if they
    //     want to?
    //  2. Since we are only returning the top-hit stroke, should we use Stroke as the return type?
    //

    public StrokeCollection HitTest(Point point)
    {
        return PointHitTest(point, new RectangleStylusShape(1f, 1f));
    }

    public StrokeCollection HitTest(Point point, double diameter)
    {
        if (double.IsNaN(diameter) || diameter < DrawingAttributes.MinWidth || diameter > DrawingAttributes.MaxWidth)
            throw new ArgumentOutOfRangeException(nameof(diameter), SR.InvalidDiameter);
        return PointHitTest(point, new EllipseStylusShape(diameter, diameter));
    }

    public StrokeCollection HitTest(IEnumerable<Point> lassoPoints, int percentageWithinLasso)
    {
        // Check the input parameters
        ArgumentNullException.ThrowIfNull(lassoPoints);
        if (percentageWithinLasso is < 0 or > 100) throw new ArgumentOutOfRangeException(nameof(percentageWithinLasso));

        if (IEnumerablePointHelper.GetCount(lassoPoints) < 3) return new StrokeCollection();

        Lasso lasso = new SingleLoopLasso();
        lasso.AddPoints(lassoPoints);

        // Enumerate through the strokes and collect those captured by the lasso.
        StrokeCollection lassoedStrokes = new();
        foreach (var stroke in this)
            if (percentageWithinLasso == 0)
            {
                lassoedStrokes.Add(stroke);
            }
            else
            {
                StrokeInfo strokeInfo = null;
                try
                {
                    strokeInfo = new StrokeInfo(stroke);

                    var stylusPoints = strokeInfo.StylusPoints;
                    var target = strokeInfo.TotalWeight * percentageWithinLasso / 100.0f - Stroke.PercentageTolerance;

                    for (var i = 0; i < stylusPoints.Count; i++)
                        if (lasso.Contains((Point)stylusPoints[i]))
                        {
                            target -= strokeInfo.GetPointWeight(i);
                            if (DoubleUtil.LessThanOrClose(target, 0f))
                            {
                                lassoedStrokes.Add(stroke);
                                break;
                            }
                        }
                }
                finally
                {
                    //detach from event handlers, or else we leak.
                    strokeInfo?.Detach();
                }
            }

        // Return the resulting collection
        return lassoedStrokes;
    }


    public StrokeCollection HitTest(Rect bounds, int percentageWithinBounds)
    {
        // Check the input parameters
        if (percentageWithinBounds is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(percentageWithinBounds));
        if (bounds.IsEmpty) return new StrokeCollection();

        // Enumerate thru the strokes collect those found within the rectangle.
        StrokeCollection hits = new();
        foreach (var stroke in this)
            // Presharp gives a warning when get methods might deref a null.  It's complaining
            // here that 'stroke'' could be null, but StrokeCollection never allows nulls to be added
            // so this is not possible
            if (stroke.HitTest(bounds, percentageWithinBounds))
                hits.Add(stroke);

        return hits;
    }


    public StrokeCollection HitTest(IEnumerable<Point> path, StylusShape stylusShape)
    {
        // Check the input parameters
        ArgumentNullException.ThrowIfNull(stylusShape);
        ArgumentNullException.ThrowIfNull(path);
        if (IEnumerablePointHelper.GetCount(path) == 0) return new StrokeCollection();

        // validate input
        ErasingStroke erasingStroke = new(stylusShape, path);
        var erasingBounds = erasingStroke.Bounds;
        if (erasingBounds.IsEmpty) return new StrokeCollection();
        StrokeCollection hits = new();
        foreach (var stroke in this)
            // Presharp gives a warning when get methods might deref a null.  It's complaining
            // here that 'stroke'' could be null, but StrokeCollection never allows nulls to be added
            // so this is not possible
            if (erasingBounds.IntersectsWith(stroke.GetBounds()) &&
                erasingStroke.HitTest(StrokeNodeIterator.GetIterator(stroke, stroke.DrawingAttributes)))
                hits.Add(stroke);

        return hits;
    }

    public void Clip(IEnumerable<Point> lassoPoints)
    {
        // Check the input parameters
        ArgumentNullException.ThrowIfNull(lassoPoints);

        var length = IEnumerablePointHelper.GetCount(lassoPoints);
        if (length == 0) throw new ArgumentException(SR.EmptyArray);

        if (length < 3)
        {
            //
            // if you're clipping with a point or a line with 
            // two points, it doesn't matter where the line is or if it
            // intersects any of the strokes, the point or line has no region
            // so technically everything in the strokecollection
            // should be removed
            //
            Clear(); //raises the appropriate events
            return;
        }

        Lasso lasso = new SingleLoopLasso();
        lasso.AddPoints(lassoPoints);

        for (var i = 0; i < Count; i++)
        {
            var stroke = this[i];
            var clipResult = stroke.Clip(stroke.HitTest(lasso));
            UpdateStrokeCollection(stroke, clipResult, ref i);
        }
    }

    public void Clip(Rect bounds)
    {
        if (!bounds.IsEmpty)
            Clip(new Point[4] { bounds.TopLeft, bounds.TopRight, bounds.BottomRight, bounds.BottomLeft });
    }

    public void Erase(IEnumerable<Point> lassoPoints)
    {
        // Check the input parameters
        ArgumentNullException.ThrowIfNull(lassoPoints);
        var length = IEnumerablePointHelper.GetCount(lassoPoints);
        if (length == 0) throw new ArgumentException(SR.EmptyArray);

        if (length < 3) return;

        Lasso lasso = new SingleLoopLasso();
        lasso.AddPoints(lassoPoints);
        for (var i = 0; i < Count; i++)
        {
            var stroke = this[i];

            var eraseResult = stroke.Erase(stroke.HitTest(lasso));
            UpdateStrokeCollection(stroke, eraseResult, ref i);
        }
    }


    public void Erase(Rect bounds)
    {
        if (!bounds.IsEmpty)
            Erase(new Point[4] { bounds.TopLeft, bounds.TopRight, bounds.BottomRight, bounds.BottomLeft });
    }


    public void Erase(IEnumerable<Point> eraserPath, StylusShape eraserShape)
    {
        // Check the input parameters
        if (eraserShape == null) throw new ArgumentNullException(SR.SCEraseShape);
        if (eraserPath == null) throw new ArgumentNullException(SR.SCErasePath);
        if (IEnumerablePointHelper.GetCount(eraserPath) == 0) return;

        ErasingStroke erasingStroke = new(eraserShape, eraserPath);
        for (var i = 0; i < Count; i++)
        {
            var stroke = this[i];

            List<StrokeIntersection> intersections = new();
            erasingStroke.EraseTest(StrokeNodeIterator.GetIterator(stroke, stroke.DrawingAttributes), intersections);
            var eraseResult = stroke.Erase([.. intersections]);

            UpdateStrokeCollection(stroke, eraseResult, ref i);
        }
    }

    public void Draw(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        //The verification of UI context affinity is done in Stroke.Draw()

        List<Stroke> solidStrokes = new();
        Dictionary<Color, List<Stroke>> highLighters = new();

        for (var i = 0; i < Count; i++)
        {
            var stroke = this[i];
            if (stroke.DrawingAttributes.IsHighlighter)
            {
                // It's very important to override the Alpha value so that Colors of the same RGB vale
                // but different Alpha would be in the same list.
                var color = StrokeRenderer.GetHighlighterColor(stroke.DrawingAttributes.Color);
                if (!highLighters.TryGetValue(color, out var strokes))
                {
                    strokes = new List<Stroke>();
                    highLighters.Add(color, strokes);
                }

                strokes.Add(stroke);
            }
            else
            {
                solidStrokes.Add(stroke);
            }
        }

        foreach (var strokes in highLighters.Values)
        {
            context.PushOpacity(StrokeRenderer.HighlighterOpacity);
            try
            {
                foreach (var stroke in strokes)
                    stroke.DrawInternal(context,
                        StrokeRenderer.GetHighlighterAttributes(stroke, stroke.DrawingAttributes),
                        false);
            }
            finally
            {
                context.Pop();
            }
        }

        foreach (var stroke in solidStrokes) stroke.DrawInternal(context, stroke.DrawingAttributes, false);
    }


    public IncrementalStrokeHitTester GetIncrementalStrokeHitTester(StylusShape eraserShape)
    {
        ArgumentNullException.ThrowIfNull(eraserShape);
        return new IncrementalStrokeHitTester(this, eraserShape);
    }


    public IncrementalLassoHitTester GetIncrementalLassoHitTester(int percentageWithinLasso)
    {
        if (percentageWithinLasso is < 0 or > 100) throw new ArgumentOutOfRangeException(nameof(percentageWithinLasso));
        return new IncrementalLassoHitTester(this, percentageWithinLasso);
    }

    private StrokeCollection PointHitTest(Point point, StylusShape shape)
    {
        // Create the collection to return
        StrokeCollection hits = new();
        for (var i = 0; i < Count; i++)
        {
            var stroke = this[i];
            if (stroke.HitTest(new[] { point }, shape)) hits.Add(stroke);
        }

        return hits;
    }

    private void UpdateStrokeCollection(Stroke original, StrokeCollection toReplace, ref int index)
    {
        Debug.Assert(original != null && toReplace != null);
        Debug.Assert(index >= 0 && index < Count);
        if (toReplace.Count == 0)
        {
            Remove(original);
            index--;
        }
        else if (!(toReplace.Count == 1 && toReplace[0] == original))
        {
            Replace(original, toReplace);

            // Update the current index
            index += toReplace.Count - 1;
        }
    }
}