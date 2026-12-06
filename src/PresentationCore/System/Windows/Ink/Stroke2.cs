// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//#define DEBUG_RENDERING_FEEDBACK

using System.ComponentModel;
using System.Windows.Media;
using MS.Internal;
using MS.Internal.Ink;

// Primary root namespace for TabletPC/Ink/Handwriting/Recognition in .NET

namespace System.Windows.Ink;

public partial class Stroke : INotifyPropertyChanged
{
    private const double HollowLineSize = 1.0f;

    private const string DrawingAttributesName = "DrawingAttributes";
    private const string StylusPointsName = "StylusPoints";


    internal const double PercentageTolerance = 0.0001d;


    internal double TapHitPointSize = 1.0;
    internal double TapHitRotation = 0;
    private Rect _cachedBounds = Rect.Empty;


    private Geometry _cachedGeometry;
    private bool _cloneStylusPoints = true;
    private bool _delayRaiseInvalidated;
    private bool _drawAsHollow;
    private bool _isSelected;

    // The private PropertyChanged event
    private PropertyChangedEventHandler _propertyChanged;


    internal bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (value != _isSelected)
            {
                _isSelected = value;

                // Raise Invalidated event. This will cause Renderer to repaint and call back DrawCore
                OnInvalidated(EventArgs.Empty);
            }
        }
    }


    public virtual Rect GetBounds()
    {
        if (_cachedBounds.IsEmpty)
        {
            var iterator = StrokeNodeIterator.GetIterator(this, DrawingAttributes);
            for (var i = 0; i < iterator.Count; i++)
            {
                var strokeNode = iterator[i];
                _cachedBounds.Union(strokeNode.GetBounds());
            }
        }

        return _cachedBounds;
    }

    public void Draw(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        //our code never calls this public API so we can assume that opacity
        //has not been set up

        //call our public Draw method with the strokes.DA
        Draw(context, DrawingAttributes);
    }


    public void Draw(DrawingContext drawingContext, DrawingAttributes drawingAttributes)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);

        ArgumentNullException.ThrowIfNull(drawingAttributes);

        //             context.VerifyAccess();

        //our code never calls this public API so we can assume that opacity
        //has not been set up

        if (drawingAttributes.IsHighlighter)
        {
            drawingContext.PushOpacity(StrokeRenderer.HighlighterOpacity);
            try
            {
                DrawInternal(drawingContext, StrokeRenderer.GetHighlighterAttributes(this, DrawingAttributes), false);
            }
            finally
            {
                drawingContext.Pop();
            }
        }
        else
        {
            DrawInternal(drawingContext, drawingAttributes, false);
        }
    }


    public StrokeCollection GetClipResult(Rect bounds)
    {
        return GetClipResult(new Point[4] { bounds.TopLeft, bounds.TopRight, bounds.BottomRight, bounds.BottomLeft });
    }


    public StrokeCollection GetClipResult(IEnumerable<Point> lassoPoints)
    {
        // Check the input parameters
        ArgumentNullException.ThrowIfNull(lassoPoints);

        if (IEnumerablePointHelper.GetCount(lassoPoints) == 0) throw new ArgumentException(SR.EmptyArray);

        Lasso lasso = new SingleLoopLasso();
        lasso.AddPoints(lassoPoints);
        return Clip(HitTest(lasso));
    }


    public StrokeCollection GetEraseResult(Rect bounds)
    {
        return GetEraseResult(new Point[4] { bounds.TopLeft, bounds.TopRight, bounds.BottomRight, bounds.BottomLeft });
    }

    public StrokeCollection GetEraseResult(IEnumerable<Point> lassoPoints)
    {
        // Check the input parameters
        ArgumentNullException.ThrowIfNull(lassoPoints);

        if (IEnumerablePointHelper.GetCount(lassoPoints) == 0) throw new ArgumentException(SR.EmptyArray);

        Lasso lasso = new SingleLoopLasso();
        lasso.AddPoints(lassoPoints);
        return Erase(HitTest(lasso));
    }

    public StrokeCollection GetEraseResult(IEnumerable<Point> eraserPath, StylusShape eraserShape)
    {
        // Check the input parameters
        ArgumentNullException.ThrowIfNull(eraserShape);
        ArgumentNullException.ThrowIfNull(eraserPath);

        return Erase(EraseTest(eraserPath, eraserShape));
    }


    public bool HitTest(Point point)
    {
        return HitTest(new[] { point }, new EllipseStylusShape(TapHitPointSize, TapHitPointSize, TapHitRotation));
    }

    public bool HitTest(Point point, double diameter)
    {
        if (double.IsNaN(diameter) || diameter < DrawingAttributes.MinWidth || diameter > DrawingAttributes.MaxWidth)
            throw new ArgumentOutOfRangeException(nameof(diameter), SR.InvalidDiameter);
        return HitTest(new[] { point }, new EllipseStylusShape(diameter, diameter, TapHitRotation));
    }

    public bool HitTest(Rect bounds, int percentageWithinBounds)
    {
        if (percentageWithinBounds is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(percentageWithinBounds));

        if (percentageWithinBounds == 0) return true;

        StrokeInfo strokeInfo = null;
        try
        {
            strokeInfo = new StrokeInfo(this);

            var stylusPoints = strokeInfo.StylusPoints;
            var target = strokeInfo.TotalWeight * percentageWithinBounds / 100.0f - PercentageTolerance;

            for (var i = 0; i < stylusPoints.Count; i++)
                if (bounds.Contains((Point)stylusPoints[i]))
                {
                    target -= strokeInfo.GetPointWeight(i);
                    if (DoubleUtil.LessThanOrClose(target, 0d)) return true;
                }

            return false;
        }
        finally
        {
            //detach from event handlers, or else we leak.
            strokeInfo?.Detach();
        }
    }

    public bool HitTest(IEnumerable<Point> lassoPoints, int percentageWithinLasso)
    {
        ArgumentNullException.ThrowIfNull(lassoPoints);

        if (percentageWithinLasso is < 0 or > 100) throw new ArgumentOutOfRangeException(nameof(percentageWithinLasso));

        if (percentageWithinLasso == 0) return true;


        StrokeInfo strokeInfo = null;
        try
        {
            strokeInfo = new StrokeInfo(this);

            var stylusPoints = strokeInfo.StylusPoints;
            var target = strokeInfo.TotalWeight * percentageWithinLasso / 100.0f - PercentageTolerance;

            Lasso lasso = new SingleLoopLasso();
            lasso.AddPoints(lassoPoints);

            for (var i = 0; i < stylusPoints.Count; i++)
                if (lasso.Contains((Point)stylusPoints[i]))
                {
                    target -= strokeInfo.GetPointWeight(i);
                    if (DoubleUtil.LessThan(target, 0f)) return true;
                }

            return false;
        }
        finally
        {
            //detach from event handlers, or else we leak.
            strokeInfo?.Detach();
        }
    }

    public bool HitTest(IEnumerable<Point> path, StylusShape stylusShape)
    {
        // Check the input parameters
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(stylusShape);

        if (IEnumerablePointHelper.GetCount(path) == 0) return false;

        ErasingStroke erasingStroke = new(stylusShape);
        erasingStroke.MoveTo(path);

        var erasingBounds = erasingStroke.Bounds;

        if (erasingBounds.IsEmpty) return false;

        if (erasingBounds.IntersectsWith(GetBounds()))
            return erasingStroke.HitTest(StrokeNodeIterator.GetIterator(this, DrawingAttributes));

        return false;
    }


    protected virtual void DrawCore(DrawingContext drawingContext, DrawingAttributes drawingAttributes)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);

        ArgumentNullException.ThrowIfNull(drawingAttributes);

        if (_drawAsHollow)
        {
            // Draw as hollow. Our profiler result shows that the two-pass-rendering approach is about 5 times
            // faster that using GetOutlinePathGeometry.
            // also, the minimum display size for selected ink is our default width / height

            var selectedDA = drawingAttributes.Clone();
            selectedDA.Height = Math.Max(selectedDA.Height, DrawingAttributes.DefaultHeight);
            selectedDA.Width = Math.Max(selectedDA.Width, DrawingAttributes.DefaultWidth);
            CalcHollowTransforms(selectedDA, out var innerTransform, out var outerTransform);

            // First pass drawing. Use drawingAttributes.Color to create a solid color brush. The stroke will be drawn as
            // 1 avalon-unit higher and wider (HollowLineSize = 1.0f)
            selectedDA.StylusTipTransform = outerTransform;
            SolidColorBrush brush = new(drawingAttributes.Color);
            brush.Freeze();
            drawingContext.DrawGeometry(brush, null, GetGeometry(selectedDA));

            //Second pass drawing with a white color brush. The stroke will be drawn as
            // 1 avalon-unit shorter and narrower (HollowLineSize = 1.0f) if the actual-width/height (considering StylusTipTransform)
            // is larger than HollowLineSize. Otherwise the same size stroke is drawn.
            selectedDA.StylusTipTransform = innerTransform;
            drawingContext.DrawGeometry(Brushes.White, null, GetGeometry(selectedDA));
        }
        else
        {
#if DEBUG_RENDERING_FEEDBACK
            //render debug feedback?
            Guid guid = new Guid("52053C24-CBDD-4547-AAA1-DEFEBF7FD1E1");
            if (this.ContainsPropertyData(guid))
            {
                double thickness = (double)this.GetPropertyData(guid);

                //first, draw the outline of the stroke
                drawingContext.DrawGeometry(null,
                                            new Pen(Brushes.Black, thickness),
                                            GetGeometry());

                Geometry g2;
                Rect b2;
                //next, overlay the connecting quad points
                StrokeRenderer.CalcGeometryAndBounds(StrokeNodeIterator.GetIterator(this, drawingAttributes),
                                                     drawingAttributes,
                                                     drawingContext, thickness, true,
                                                     true, //calc bounds
                                                     out g2,
                                                     out b2);
                
            }
            else
            {
#endif
            SolidColorBrush brush = new(drawingAttributes.Color);
            brush.Freeze();
            drawingContext.DrawGeometry(brush, null, GetGeometry(drawingAttributes));
#if DEBUG_RENDERING_FEEDBACK
            }
#endif
        }
    }

    public Geometry GetGeometry()
    {
        return GetGeometry(DrawingAttributes);
    }

    public Geometry GetGeometry(DrawingAttributes drawingAttributes)
    {
        ArgumentNullException.ThrowIfNull(drawingAttributes);

        var geometricallyEqual = DrawingAttributes.GeometricallyEqual(drawingAttributes, DrawingAttributes);

        // need to recalculate the PathGeometry if the DA passed in is "geometrically" different from
        // this DA, or if the cached PathGeometry is dirty.
        if (!geometricallyEqual || (geometricallyEqual && null == _cachedGeometry))
        {
            //Recalculate _pathGeometry;
            var iterator = StrokeNodeIterator.GetIterator(this, drawingAttributes);
            StrokeRenderer.CalcGeometryAndBounds(iterator,
                drawingAttributes,
#if DEBUG_RENDERING_FEEDBACK
                                                 null, 0d, false,
#endif
                true, //calc bounds
                out var geometry,
                out var bounds);

            // return the calculated value directly. We cannot cache the result since the DA passed in
            // is "geometrically" different from this.DrawingAttributes.
            if (!geometricallyEqual) return geometry;

            // Cache the value and set _isPathGeometryDirty to false;
            SetGeometry(geometry);
            SetBounds(bounds);

            return geometry;
        }

        // return a ref to our _cachedGeometry
        Debug.Assert(_cachedGeometry != null && _cachedGeometry.IsFrozen);
        return _cachedGeometry;
    }


    internal void DrawInternal(DrawingContext dc, DrawingAttributes DrawingAttributes, bool drawAsHollow)
    {
        if (drawAsHollow)
        {
            // The Stroke.DrawCore may be overriden in the 3rd party code.
            // The out-side code could throw exception. We use try/finally block to protect our status.
            try
            {
                _drawAsHollow = true; // temporarily set the flag to be true
                DrawCore(dc, DrawingAttributes);
            }
            finally
            {
                _drawAsHollow = false; // reset _drawAsHollow
            }
        }
        else
        {
            // IsSelected can be true or false, but _drawAsHollow must be false
            Debug.Assert(!_drawAsHollow);
            DrawCore(dc, DrawingAttributes);
        }
    }

    internal void SetGeometry(Geometry geometry)
    {
        Debug.Assert(geometry != null);
        _cachedGeometry = geometry;
    }

    internal void SetBounds(Rect newBounds)
    {
        Debug.Assert(!newBounds.IsEmpty);
        _cachedBounds = newBounds;
    }

    internal StrokeIntersection[] EraseTest(IEnumerable<Point> path, StylusShape shape)
    {
        Debug.Assert(shape != null);
        Debug.Assert(path != null);
        if (IEnumerablePointHelper.GetCount(path) == 0) return [];

        ErasingStroke erasingStroke = new(shape, path);
        List<StrokeIntersection> intersections = new();
        erasingStroke.EraseTest(StrokeNodeIterator.GetIterator(this, DrawingAttributes), intersections);
        return [.. intersections];
    }

    internal StrokeIntersection[] HitTest(Lasso lasso)
    {
        // Check the input parameters
        Debug.Assert(lasso != null);
        if (lasso.IsEmpty) return [];

        // The following will check whether all the points are within the lasso.
        // If yes, return the whole stroke as being hit.
        if (!lasso.Bounds.IntersectsWith(GetBounds())) return [];
        return lasso.HitTest(StrokeNodeIterator.GetIterator(this, DrawingAttributes));
    }


    internal StrokeCollection Erase(StrokeIntersection[] cutAt)
    {
        Debug.Assert(cutAt != null);

        // Nothing needs to be erased
        if (cutAt.Length == 0)
        {
            StrokeCollection strokes = new();
            strokes.Add(Clone()); //clip and erase always return clones for this condition
            return strokes;
        }

        // Two assertions are deferred to the private erase function to avoid duplicate code.
        // 1. AssertSortedNoOverlap
        // 2. Check whether the insegments are out of range with the packets
        var hitSegments = StrokeIntersection.GetHitSegments(cutAt);
        return Erase(hitSegments);
    }

    internal StrokeCollection Clip(StrokeIntersection[] cutAt)
    {
        Debug.Assert(cutAt != null);

        // Nothing is inside
        if (cutAt.Length == 0) return new StrokeCollection();


        // Get the "in-segments"
        var inSegments = StrokeIntersection.GetInSegments(cutAt);

        // For special case like cutAt is {BF, AL, BF, 0.67}, the inSegments are empty
        if (inSegments.Length == 0) return new StrokeCollection();

        // Two other validations are deferred to the private clip function to avoid duplicate code.
        // 1. ValidateSortedNoOverlap
        // 2. Check whether the insegments are out of range with the packets
        return Clip(inSegments);
    }


    private static void CalcHollowTransforms(DrawingAttributes originalDa, out Matrix innerTransform,
        out Matrix outerTransform)
    {
        Debug.Assert(DoubleUtil.IsZero(originalDa.StylusTipTransform.OffsetX) &&
                     DoubleUtil.IsZero(originalDa.StylusTipTransform.OffsetY));

        innerTransform = outerTransform = Matrix.Identity;
        var w = originalDa.StylusTipTransform.Transform(new Point(originalDa.Width, 0));
        var h = originalDa.StylusTipTransform.Transform(new Point(0, originalDa.Height));

        // the newWidth and newHeight are the actual width/height of the stylus shape considering StylusTipTransform.
        // The assumption is TylusTipTransform has no translation component.
        var newWidth = Math.Sqrt(w.X * w.X + w.Y * w.Y);
        var newHeight = Math.Sqrt(h.X * h.X + h.Y * h.Y);

        var xTransform = DoubleUtil.GreaterThan(newWidth, HollowLineSize)
            ? (newWidth - HollowLineSize) / newWidth
            : 1.0f;
        var yTransform = DoubleUtil.GreaterThan(newHeight, HollowLineSize)
            ? (newHeight - HollowLineSize) / newHeight
            : 1.0f;

        innerTransform.Scale(xTransform, yTransform);
        innerTransform *= originalDa.StylusTipTransform;

        outerTransform.Scale((newWidth + HollowLineSize) / newWidth,
            (newHeight + HollowLineSize) / newHeight);
        outerTransform *= originalDa.StylusTipTransform;
    }
}