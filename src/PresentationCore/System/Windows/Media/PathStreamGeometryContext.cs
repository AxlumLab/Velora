// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This class is used by the StreamGeometry class to generate an inlined,
// flattened geometry stream.
//

namespace System.Windows.Media;

internal class PathStreamGeometryContext : CapacityStreamGeometryContext
{
    private static readonly FillRule s_defaultFillRule;

    private static readonly bool s_defaultValueForPathFigureIsClosed;
    private static readonly bool s_defaultValueForPathFigureIsFilled;
    private static readonly Point s_defaultValueForPathFigureStartPoint;

    // This code assumes that sub-classes of PathSegment don't override the default value for these properties
    private static readonly bool s_defaultValueForPathSegmentIsStroked;
    private static readonly bool s_defaultValueForPathSegmentIsSmoothJoin;

    private static readonly bool s_defaultValueForArcSegmentIsLargeArc;
    private static readonly SweepDirection s_defaultValueForArcSegmentSweepDirection;
    private static readonly double s_defaultValueForArcSegmentRotationAngle;


    private readonly PathGeometry _pathGeometry;
    private PathFigure _currentFigure;
    private bool _currentIsClosed;
    private bool _currentSegmentIsSmoothJoin;
    private bool _currentSegmentIsStroked;
    private PointCollection _currentSegmentPoints;

    private MIL_SEGMENT_TYPE _currentSegmentType;
    private PathFigureCollection _figures;
    private PathSegmentCollection _segments;

    static PathStreamGeometryContext()
    {
        // We grab the default values for these properties so that we can avoid setting 
        // properties to their default values (as this will require that we reserve 
        // storage for these values).

        s_defaultFillRule = (FillRule)PathGeometry.FillRuleProperty.GetDefaultValue(typeof(PathGeometry));

        s_defaultValueForPathFigureIsClosed = (bool)PathFigure.IsClosedProperty.GetDefaultValue(typeof(PathFigure));
        s_defaultValueForPathFigureIsFilled = (bool)PathFigure.IsFilledProperty.GetDefaultValue(typeof(PathFigure));
        s_defaultValueForPathFigureStartPoint =
            (Point)PathFigure.StartPointProperty.GetDefaultValue(typeof(PathFigure));

        // This code assumes that sub-classes of PathSegment don't override the default value for these properties
        s_defaultValueForPathSegmentIsStroked =
            (bool)PathSegment.IsStrokedProperty.GetDefaultValue(typeof(PathSegment));
        s_defaultValueForPathSegmentIsSmoothJoin =
            (bool)PathSegment.IsSmoothJoinProperty.GetDefaultValue(typeof(PathSegment));

        s_defaultValueForArcSegmentIsLargeArc = (bool)ArcSegment.IsLargeArcProperty.GetDefaultValue(typeof(ArcSegment));
        s_defaultValueForArcSegmentSweepDirection =
            (SweepDirection)ArcSegment.SweepDirectionProperty.GetDefaultValue(typeof(ArcSegment));
        s_defaultValueForArcSegmentRotationAngle =
            (double)ArcSegment.RotationAngleProperty.GetDefaultValue(typeof(ArcSegment));
    }

    internal PathStreamGeometryContext()
    {
        _pathGeometry = new PathGeometry();
    }

    internal PathStreamGeometryContext(FillRule fillRule,
        Transform transform)
    {
        _pathGeometry = new PathGeometry();

        if (fillRule != s_defaultFillRule) _pathGeometry.FillRule = fillRule;

        if (transform != null && !transform.IsIdentity) _pathGeometry.Transform = transform.Clone();
    }

    internal override void SetFigureCount(int figureCount)
    {
        Debug.Assert(_figures == null, "It is illegal to call SetFigureCount multiple times or after BeginFigure.");
        Debug.Assert(figureCount > 0);

        _figures = new PathFigureCollection(figureCount);
        _pathGeometry.Figures = _figures;
    }

    internal override void SetSegmentCount(int segmentCount)
    {
        Debug.Assert(_figures != null, "It is illegal to call SetSegmentCount before BeginFigure.");
        Debug.Assert(_currentFigure != null, "It is illegal to call SetSegmentCount before BeginFigure.");
        Debug.Assert(_segments == null,
            "It is illegal to call SetSegmentCount multiple times per BeginFigure or after a *To method.");
        Debug.Assert(segmentCount > 0);

        _segments = new PathSegmentCollection(segmentCount);
        _currentFigure.Segments = _segments;
    }

    internal override void SetClosedState(bool isClosed)
    {
        Debug.Assert(_currentFigure != null);

        if (isClosed != _currentIsClosed)
        {
            _currentFigure.IsClosed = isClosed;
            _currentIsClosed = isClosed;
        }
    }

    public override void BeginFigure(Point startPoint, bool isFilled, bool isClosed)
    {
        // _currentFigure != null -> _figures != null
        Debug.Assert(_currentFigure == null || _figures != null);

        // Is this the first figure?
        if (_currentFigure == null)
            // If so, have we not yet allocated the collection?
            if (_figures == null)
            {
                // While we could always just retrieve _pathGeometry.Figures (which would auto-promote)
                // it's more efficient to create the collection ourselves and set it explicitly.
                _figures = new PathFigureCollection();
                _pathGeometry.Figures = _figures;
            }

        FinishSegment();

        // Clear the old reference to the segment collection
        _segments = null;

        _currentFigure = new PathFigure();
        _currentIsClosed = isClosed;

        if (startPoint != s_defaultValueForPathFigureStartPoint) _currentFigure.StartPoint = startPoint;

        if (isClosed != s_defaultValueForPathFigureIsClosed) _currentFigure.IsClosed = isClosed;

        if (isFilled != s_defaultValueForPathFigureIsFilled) _currentFigure.IsFilled = isFilled;

        _figures.Add(_currentFigure);

        _currentSegmentType = MIL_SEGMENT_TYPE.MilSegmentNone;
    }

    public override void LineTo(Point point, bool isStroked, bool isSmoothJoin)
    {
        PrepareToAddPoints(
            1,
            isStroked,
            isSmoothJoin,
            MIL_SEGMENT_TYPE.MilSegmentPolyLine);

        _currentSegmentPoints.Add(point);
    }

    public override void QuadraticBezierTo(Point point1, Point point2, bool isStroked, bool isSmoothJoin)
    {
        PrepareToAddPoints(
            2,
            isStroked,
            isSmoothJoin,
            MIL_SEGMENT_TYPE.MilSegmentPolyQuadraticBezier);

        _currentSegmentPoints.Add(point1);
        _currentSegmentPoints.Add(point2);
    }

    public override void BezierTo(Point point1, Point point2, Point point3, bool isStroked, bool isSmoothJoin)
    {
        PrepareToAddPoints(
            3,
            isStroked,
            isSmoothJoin,
            MIL_SEGMENT_TYPE.MilSegmentPolyBezier);

        _currentSegmentPoints.Add(point1);
        _currentSegmentPoints.Add(point2);
        _currentSegmentPoints.Add(point3);
    }

    public override void PolyLineTo(IList<Point> points, bool isStroked, bool isSmoothJoin)
    {
        GenericPolyTo(points,
            isStroked,
            isSmoothJoin,
            MIL_SEGMENT_TYPE.MilSegmentPolyLine);
    }

    public override void PolyQuadraticBezierTo(IList<Point> points, bool isStroked, bool isSmoothJoin)
    {
        GenericPolyTo(points,
            isStroked,
            isSmoothJoin,
            MIL_SEGMENT_TYPE.MilSegmentPolyQuadraticBezier);
    }

    public override void PolyBezierTo(IList<Point> points, bool isStroked, bool isSmoothJoin)
    {
        GenericPolyTo(points,
            isStroked,
            isSmoothJoin,
            MIL_SEGMENT_TYPE.MilSegmentPolyBezier);
    }

    public override void ArcTo(Point point, Size size, double rotationAngle, bool isLargeArc,
        SweepDirection sweepDirection, bool isStroked, bool isSmoothJoin)
    {
        Debug.Assert(_figures != null);
        Debug.Assert(_currentFigure != null);

        FinishSegment();

        // Is this the first segment?
        if (_segments == null)
        {
            // While we could always just retrieve _currentFigure.Segments (which would auto-promote)
            // it's more efficient to create the collection ourselves and set it explicitly.

            _segments = new PathSegmentCollection();
            _currentFigure.Segments = _segments;
        }

        ArcSegment segment = new()
        {
            Point = point,
            Size = size
        };

        if (isLargeArc != s_defaultValueForArcSegmentIsLargeArc) segment.IsLargeArc = isLargeArc;

        if (sweepDirection != s_defaultValueForArcSegmentSweepDirection) segment.SweepDirection = sweepDirection;

        if (rotationAngle != s_defaultValueForArcSegmentRotationAngle) segment.RotationAngle = rotationAngle;

        // Handle common PathSegment properties.
        if (isStroked != s_defaultValueForPathSegmentIsStroked) segment.IsStroked = isStroked;

        if (isSmoothJoin != s_defaultValueForPathSegmentIsSmoothJoin) segment.IsSmoothJoin = isSmoothJoin;

        _segments.Add(segment);

        _currentSegmentType = MIL_SEGMENT_TYPE.MilSegmentArc;
    }


    public override void Close()
    {
        Debug.Assert(false);
    }


    internal PathGeometry GetPathGeometry()
    {
        FinishSegment();

        Debug.Assert(_currentSegmentPoints == null);

        return _pathGeometry;
    }

    private void GenericPolyTo(IList<Point> points,
        bool isStroked,
        bool isSmoothJoin,
        MIL_SEGMENT_TYPE segmentType)
    {
        Debug.Assert(points != null);

        var count = points.Count;
        PrepareToAddPoints(count, isStroked, isSmoothJoin, segmentType);

        for (var i = 0; i < count; ++i) _currentSegmentPoints.Add(points[i]);
    }

    private void PrepareToAddPoints(
        int count,
        bool isStroked,
        bool isSmoothJoin,
        MIL_SEGMENT_TYPE segmentType)
    {
        Debug.Assert(_figures != null);
        Debug.Assert(_currentFigure != null);

        Debug.Assert(count != 0);

        if (_currentSegmentType != segmentType ||
            _currentSegmentIsStroked != isStroked ||
            _currentSegmentIsSmoothJoin != isSmoothJoin)
        {
            FinishSegment();

            _currentSegmentType = segmentType;
            _currentSegmentIsStroked = isStroked;
            _currentSegmentIsSmoothJoin = isSmoothJoin;
        }

        _currentSegmentPoints ??= new PointCollection();
    }

    private void FinishSegment()
    {
        if (_currentSegmentPoints != null)
        {
            Debug.Assert(_currentFigure != null);

            var count = _currentSegmentPoints.Count;

            Debug.Assert(count > 0);

            // Is this the first segment?
            if (_segments == null)
            {
                // While we could always just retrieve _currentFigure.Segments (which would auto-promote)
                // it's more efficient to create the collection ourselves and set it explicitly.

                _segments = new PathSegmentCollection();
                _currentFigure.Segments = _segments;
            }

            PathSegment segment;

            switch (_currentSegmentType)
            {
                case MIL_SEGMENT_TYPE.MilSegmentPolyLine:
                    if (count == 1)
                    {
                        LineSegment lSegment = new()
                        {
                            Point = _currentSegmentPoints[0]
                        };
                        segment = lSegment;
                    }
                    else
                    {
                        PolyLineSegment pSegment = new()
                        {
                            Points = _currentSegmentPoints
                        };
                        segment = pSegment;
                    }

                    break;
                case MIL_SEGMENT_TYPE.MilSegmentPolyBezier:
                    if (count == 3)
                    {
                        BezierSegment bSegment = new()
                        {
                            Point1 = _currentSegmentPoints[0],
                            Point2 = _currentSegmentPoints[1],
                            Point3 = _currentSegmentPoints[2]
                        };
                        segment = bSegment;
                    }
                    else
                    {
                        Debug.Assert(count % 3 == 0);

                        PolyBezierSegment pSegment = new()
                        {
                            Points = _currentSegmentPoints
                        };
                        segment = pSegment;
                    }

                    break;
                case MIL_SEGMENT_TYPE.MilSegmentPolyQuadraticBezier:
                    if (count == 2)
                    {
                        QuadraticBezierSegment qSegment = new()
                        {
                            Point1 = _currentSegmentPoints[0],
                            Point2 = _currentSegmentPoints[1]
                        };
                        segment = qSegment;
                    }
                    else
                    {
                        Debug.Assert(count % 2 == 0);

                        PolyQuadraticBezierSegment pSegment = new()
                        {
                            Points = _currentSegmentPoints
                        };
                        segment = pSegment;
                    }

                    break;
                default:
                    segment = null;
                    Debug.Assert(false);
                    break;
            }

            // Handle common PathSegment properties.
            if (_currentSegmentIsStroked != s_defaultValueForPathSegmentIsStroked)
                segment.IsStroked = _currentSegmentIsStroked;

            if (_currentSegmentIsSmoothJoin != s_defaultValueForPathSegmentIsSmoothJoin)
                segment.IsSmoothJoin = _currentSegmentIsSmoothJoin;

            _segments.Add(segment);

            _currentSegmentPoints = null;
            _currentSegmentType = MIL_SEGMENT_TYPE.MilSegmentNone;
        }
    }
}