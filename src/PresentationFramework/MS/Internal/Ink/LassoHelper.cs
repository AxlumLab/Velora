// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows;
using System.Windows.Media;

namespace MS.Internal.Ink;

internal class LassoHelper
{
    // some of these are probably not in sync
    // with the spec (which is not available at this moment), and also might
    // need to be different for the high contrast mode.
    public const double MinDistanceSquared = 49.0;
    private const double DotRadius = 2.5;
    private const double DotCircumferenceThickness = 0.5;
    private const double ConnectLineThickness = 0.75;
    private const double ConnectLineOpacity = 0.75;
    private static readonly Color DotColor = Colors.Orange; //FromArgb(1, 0.89f, 0.3607f, 0.1843f);
    private static readonly Color DotCircumferenceColor = Colors.White;
    private Rect _boundingBox;
    private Brush _brush;

    // Visuals, geometry builders and drawing stuff
    private DrawingVisual _containerVisual;
    private int _count;
    private Point _firstLassoPoint;

    //Pen                 _linePen = null;

    //
    private bool _isActivated;

    // Entire lasso. Collected to hit test InkCanvas' subelements after stylus up.
    private List<Point> _lasso;
    private Point _lastLassoPoint;
    private Pen _pen;


    public Visual Visual
    {
        get
        {
            EnsureVisual();
            return _containerVisual;
        }
    }

    public Point[] AddPoints(List<Point> points)
    {
        ArgumentNullException.ThrowIfNull(points);

        // Lazy initialization.
        EnsureReady();

        List<Point> justAdded = new();
        var count = points.Count;
        for (var i = 0; i < count; i++)
        {
            var point = points[i];

            if (0 == _count)
            {
                AddLassoPoint(point);

                justAdded.Add(point);
                _lasso.Add(point);
                _boundingBox.Union(point);

                _firstLassoPoint = point;
                _lastLassoPoint = point;
                _count++;
            }
            else
            {
                var last2next = point - _lastLassoPoint;
                var distanceSquared = last2next.LengthSquared;

                // Avoid using Sqrt when the distance is equal to the step.
                if (DoubleUtil.AreClose(MinDistanceSquared, distanceSquared))
                {
                    AddLassoPoint(point);
                    justAdded.Add(point);
                    _lasso.Add(point);
                    _boundingBox.Union(point);

                    _lastLassoPoint = point;
                    _count++;
                }
                else if (MinDistanceSquared < distanceSquared)
                {
                    var step = Math.Sqrt(MinDistanceSquared / distanceSquared);
                    var last = _lastLassoPoint;
                    for (var findex = step; findex < 1.0f; findex += step)
                    {
                        var lassoPoint = last + last2next * findex;
                        AddLassoPoint(lassoPoint);
                        justAdded.Add(lassoPoint);
                        _lasso.Add(lassoPoint);
                        _boundingBox.Union(lassoPoint);

                        _lastLassoPoint = lassoPoint;
                        _count++;
                    }
                }
            }
        }

        // still working on perf here.
        // Draw a line between the last point and the first one.
        //if (_count > 1)
        //{
        //    DrawingContext dc = _containerVisual.RenderOpen();
        //    dc.DrawLine(_linePen, _firstLassoPoint, _lastLassoPoint);
        //    dc.Close();
        //}

        return [.. justAdded];
    }

    private void AddLassoPoint(Point lassoPoint)
    {
        DrawingVisual dv = new();
        DrawingContext dc = null;
        try
        {
            dc = dv.RenderOpen();
            dc.DrawEllipse(_brush, _pen, lassoPoint, DotRadius, DotRadius);
        }
        finally
        {
            dc?.Close();
        }

        // Add the new visual to the container.
        _containerVisual.Children.Add(dv);
    }


    public bool ArePointsInLasso(ReadOnlySpan<Point> points, int percentIntersect)
    {
        Debug.Assert(percentIntersect is >= 0 and <= 100);

        // Find out how many of the points need to be inside the lasso to satisfy the percentIntersect.
        var marginCount = points.Length * percentIntersect / 100;

        if (0 == marginCount || 50 <= points.Length * percentIntersect % 100) marginCount++;

        // Check if any point on the stroke is within the lasso or not.
        // This is done by checking all segments on the left side of the point.
        // If the no of such segments is odd then the point is within the lasso otherwise not.
        var countPointsInLasso = 0;

        foreach (var point in points)
            if (Contains(point))
            {
                countPointsInLasso++;
                if (countPointsInLasso == marginCount)
                    break;
            }

        return countPointsInLasso == marginCount;
    }

    private bool Contains(Point point)
    {
        if (!_boundingBox.Contains(point)) return false;

        var isHigher = false;
        var last = _lasso.Count;

        while (--last >= 0)
            if (!DoubleUtil.AreClose(_lasso[last].Y, point.Y))
            {
                isHigher = point.Y < _lasso[last].Y;
                break;
            }

        bool isInside = false, isOnClosingSegment = false;
        var prevLassoPoint = _lasso[^1];

        for (var i = 0; i < _lasso.Count; i++)
        {
            var lassoPoint = _lasso[i];

            if (DoubleUtil.AreClose(lassoPoint.Y, point.Y))
            {
                if (DoubleUtil.AreClose(lassoPoint.X, point.X))
                {
                    isInside = true;
                    break;
                }

                if (0 != i && DoubleUtil.AreClose(prevLassoPoint.Y, point.Y)
                           && DoubleUtil.GreaterThanOrClose(point.X, Math.Min(prevLassoPoint.X, lassoPoint.X))
                           && DoubleUtil.LessThanOrClose(point.X, Math.Max(prevLassoPoint.X, lassoPoint.X)))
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

                    // The closing segment is the only exclusive one. Special case it.
                    if (0 == i && DoubleUtil.AreClose(point.X, Math.Max(prevLassoPoint.X, lassoPoint.X)))
                        isOnClosingSegment = true;
                }
                else if (DoubleUtil.GreaterThanOrClose(point.X, Math.Min(prevLassoPoint.X, lassoPoint.X)))
                {
                    // The X of the point lies within the x ranges for the segment.
                    // Calculate the x value of the point where the segment intersects with the line.
                    var lassoSegment = lassoPoint - prevLassoPoint;
                    var x = prevLassoPoint.X + lassoSegment.X / lassoSegment.Y * (point.Y - prevLassoPoint.Y);

                    if (DoubleUtil.GreaterThanOrClose(point.X, x))
                    {
                        isInside = !isInside;
                        if (0 == i && DoubleUtil.AreClose(point.X, x)) isOnClosingSegment = true;
                    }
                }
            }

            prevLassoPoint = lassoPoint;
        }

        return isInside ? !isOnClosingSegment : false;
    }

    private void EnsureVisual()
    {
        if (null == _containerVisual) _containerVisual = new DrawingVisual();
    }

    private void EnsureReady()
    {
        if (!_isActivated)
        {
            _isActivated = true;

            EnsureVisual();

            _brush = new SolidColorBrush(DotColor);
            _brush.Freeze();

            //_linePen = new Pen(new SolidColorBrush(Colors.DarkGray), ConnectLineThickness);
            //_linePen.Brush.Opacity = ConnectLineOpacity;
            //_linePen.LineJoin = PenLineJoin.Round;

            _pen = new Pen(new SolidColorBrush(DotCircumferenceColor), DotCircumferenceThickness)
            {
                LineJoin = PenLineJoin.Round
            };
            _pen.Freeze();

            _lasso = new List<Point>(100);
            _boundingBox = Rect.Empty;

            _count = 0;
        }
    }
}