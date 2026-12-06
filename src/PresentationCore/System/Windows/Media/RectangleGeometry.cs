// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//                                             

using System.Windows.Media.Composition;
using MS.Internal;

namespace System.Windows.Media;

public sealed partial class RectangleGeometry : Geometry
{
    // Squared
    private const uint c_squaredSegmentCount = 4;
    private const uint c_squaredPointCount = 5;


    // Rouneded
    private static readonly uint c_roundedSegmentCount = 8;
    private static readonly uint c_roundedPointCount = 17;

    private static readonly byte smoothBezier = (byte)MILCoreSegFlags.SegTypeBezier |
                                                (byte)MILCoreSegFlags.SegIsCurved |
                                                (byte)MILCoreSegFlags.SegSmoothJoin;

    private static readonly byte smoothLine = (byte)MILCoreSegFlags.SegTypeLine | (byte)MILCoreSegFlags.SegSmoothJoin;

    public RectangleGeometry()
    {
    }

    public RectangleGeometry(Rect rect)
    {
        Rect = rect;
    }

    public RectangleGeometry(Rect rect,
        double radiusX,
        double radiusY) : this(rect)
    {
        RadiusX = radiusX;
        RadiusY = radiusY;
    }

    public RectangleGeometry(
        Rect rect,
        double radiusX,
        double radiusY,
        Transform transform) : this(rect, radiusX, radiusY)
    {
        Transform = transform;
    }


    public override Rect Bounds
    {
        get
        {
            ReadPreamble();

            Rect boundsRect;

            var currentRect = Rect;
            var transform = Transform;

            if (currentRect.IsEmpty)
            {
                boundsRect = Rect.Empty;
            }
            else if (transform == null || transform.IsIdentity)
            {
                boundsRect = currentRect;
            }
            else
            {
                var radiusX = RadiusX;
                var radiusY = RadiusY;

                if (radiusX == 0 && radiusY == 0)
                {
                    boundsRect = currentRect;
                    transform.TransformRect(ref boundsRect);
                }
                else
                {
                    //
                    // Transformed rounded rectangles are more tricky. 
                    //
                    // If at sometime in the
                    // future this code gets excerised enough, we can
                    // handle the general case in managed code. Until then,
                    // it's easier to let unmanaged code do the work for us.
                    //


                    Transform.GetTransformValue(transform, out var geometryMatrix);

                    boundsRect = GetBoundsHelper(
                        null,
                        Matrix.Identity,
                        currentRect,
                        radiusX,
                        radiusY,
                        geometryMatrix,
                        StandardFlatteningTolerance,
                        ToleranceType.Absolute);
                }
            }

            return boundsRect;
        }
    }

    private static ReadOnlySpan<byte> RoundedPathTypes => new byte[]
    {
        (byte)MILCoreSegFlags.SegTypeBezier |
        (byte)MILCoreSegFlags.SegIsCurved |
        (byte)MILCoreSegFlags.SegSmoothJoin |
        (byte)MILCoreSegFlags.SegClosed,
        smoothLine,
        smoothBezier,
        smoothLine,
        smoothBezier,
        smoothLine,
        smoothBezier,
        smoothLine
    };

    private static ReadOnlySpan<byte> SquaredPathTypes =>
    [
        (byte)MILCoreSegFlags.SegTypeLine | (byte)MILCoreSegFlags.SegClosed,
        (byte)MILCoreSegFlags.SegTypeLine,
        (byte)MILCoreSegFlags.SegTypeLine,
        (byte)MILCoreSegFlags.SegTypeLine
    ];

    internal override bool AreClose(Geometry geometry)
    {
        if (geometry is RectangleGeometry rectGeometry2)
        {
            var rectGeometry1 = this;
            var rect1 = rectGeometry1.Rect;
            var rect2 = rectGeometry2.Rect;

            return DoubleUtil.AreClose(rect1.X, rect2.X) &&
                   DoubleUtil.AreClose(rect1.Y, rect2.Y) &&
                   DoubleUtil.AreClose(rect1.Width, rect2.Width) &&
                   DoubleUtil.AreClose(rect1.Height, rect2.Height) &&
                   DoubleUtil.AreClose(rectGeometry1.RadiusX, rectGeometry2.RadiusX) &&
                   DoubleUtil.AreClose(rectGeometry1.RadiusY, rectGeometry2.RadiusY) &&
                   rectGeometry1.Transform == rectGeometry2.Transform &&
                   rectGeometry1.IsFrozen == rectGeometry2.IsFrozen;
        }

        return base.AreClose(geometry);
    }

    internal override Rect GetBoundsInternal(Pen pen, Matrix worldMatrix, double tolerance, ToleranceType type)
    {
        Transform.GetTransformValue(Transform, out var geometryMatrix);

        return GetBoundsHelper(
            pen,
            worldMatrix,
            Rect,
            RadiusX,
            RadiusY,
            geometryMatrix,
            tolerance,
            type);
    }

    internal static Rect GetBoundsHelper(Pen pen, Matrix worldMatrix, Rect rect, double radiusX, double radiusY,
        Matrix geometryMatrix, double tolerance, ToleranceType type)
    {
        Rect boundingRect;

        if (rect.IsEmpty)
        {
            boundingRect = Rect.Empty;
        }
        else if ((pen == null || pen.DoesNotContainGaps) &&
                 geometryMatrix.IsIdentity && worldMatrix.IsIdentity)
        {
            var strokeThickness = 0.0;

            boundingRect = rect;

            if (Pen.ContributesToBounds(pen))
            {
                strokeThickness = Math.Abs(pen.Thickness);

                boundingRect.X -= 0.5 * strokeThickness;
                boundingRect.Y -= 0.5 * strokeThickness;
                boundingRect.Width += strokeThickness;
                boundingRect.Height += strokeThickness;
            }
        }
        else
        {
            unsafe
            {
                GetCounts(rect, radiusX, radiusY, out var pointCount, out var segmentCount);

                // We've checked that rect isn't empty above
                Invariant.Assert(pointCount != 0);

                var pPoints = stackalloc Point[(int)pointCount];
                GetPointList(pPoints, pointCount, rect, radiusX, radiusY);

                fixed (byte* pTypes =
                           GetTypeList(rect, radiusX,
                               radiusY)) //Merely retrieves the pointer to static PE data, no actual pinning occurs
                {
                    boundingRect = GetBoundsHelper(
                        pen,
                        &worldMatrix,
                        pPoints,
                        pTypes,
                        pointCount,
                        segmentCount,
                        &geometryMatrix,
                        tolerance,
                        type,
                        false); // skip hollows - meaningless here, this is never a hollow
                }
            }
        }

        return boundingRect;
    }

    internal override bool ContainsInternal(Pen pen, Point hitPoint, double tolerance, ToleranceType type)
    {
        if (IsEmpty()) return false;

        var radiusX = RadiusX;
        var radiusY = RadiusY;
        var rect = Rect;

        var pointCount = GetPointCount(rect, radiusX, radiusY);
        var segmentCount = GetSegmentCount(rect, radiusX, radiusY);

        unsafe
        {
            var pPoints = stackalloc Point[(int)pointCount];
            GetPointList(pPoints, pointCount, rect, radiusX, radiusY);

            fixed (byte* pTypes =
                       GetTypeList(rect, radiusX,
                           radiusY)) //Merely retrieves the pointer to static PE data, no actual pinning occurs
            {
                return ContainsInternal(
                    pen,
                    hitPoint,
                    tolerance,
                    type,
                    pPoints,
                    pointCount,
                    pTypes,
                    segmentCount);
            }
        }
    }

    public override double GetArea(double tolerance, ToleranceType type)
    {
        ReadPreamble();

        if (IsEmpty()) return 0.0;

        var radiusX = RadiusX;
        var radiusY = RadiusY;
        var rect = Rect;

        // Get the area of the bounding rectangle
        var area = Math.Abs(rect.Width * rect.Height);

        // correct it for the rounded corners
        area -= Math.Abs(radiusX * radiusY) * (4.0 - Math.PI);

        // Adjust to internal transformation
        var transform = Transform;
        if (!transform.IsIdentity) area *= Math.Abs(transform.Value.Determinant);

        return area;
    }

    internal override PathFigureCollection GetTransformedFigureCollection(Transform transform)
    {
        if (IsEmpty()) return null;

        // Combine the transform argument with the internal transform
        var matrix = GetCombinedMatrix(transform);

        var radiusX = RadiusX;
        var radiusY = RadiusY;
        var rect = Rect;

        if (IsRounded(radiusX, radiusY))
        {
            var points = GetPointList(rect, radiusX, radiusY);

            // Transform if applicable.
            if (!matrix.IsIdentity)
                for (var i = 0; i < points.Length; i++)
                    points[i] *= matrix;

            PathFigureCollection collection = new();
            collection.Add(
                new PathFigure(
                    points[0],
                    new PathSegment[]
                    {
                        new BezierSegment(points[1], points[2], points[3], true, true),
                        new LineSegment(points[4], true, true),
                        new BezierSegment(points[5], points[6], points[7], true, true),
                        new LineSegment(points[8], true, true),
                        new BezierSegment(points[9], points[10], points[11], true, true),
                        new LineSegment(points[12], true, true),
                        new BezierSegment(points[13], points[14], points[15], true, true)
                    },
                    true // closed
                )
            );

            return collection;
        }
        else
        {
            PathFigureCollection collection = new();
            collection.Add(
                new PathFigure(
                    rect.TopLeft * matrix,
                    new PathSegment[]
                    {
                        new PolyLineSegment(
                            new[]
                            {
                                rect.TopRight * matrix,
                                rect.BottomRight * matrix,
                                rect.BottomLeft * matrix
                            },
                            true)
                    },
                    true // closed
                )
            );

            return collection;
        }
    }

    internal static bool IsRounded(double radiusX, double radiusY)
    {
        return radiusX != 0.0 && radiusY != 0.0;
    }

    internal bool IsRounded()
    {
        return RadiusX != 0.0
               && RadiusY != 0.0;
    }

    internal override PathGeometry GetAsPathGeometry()
    {
        PathStreamGeometryContext ctx = new(FillRule.EvenOdd, Transform);
        PathGeometry.ParsePathGeometryData(GetPathGeometryData(), ctx);

        return ctx.GetPathGeometry();
    }

    internal override PathGeometryData GetPathGeometryData()
    {
        if (IsObviouslyEmpty()) return GetEmptyPathGeometryData();

        PathGeometryData data = new()
        {
            FillRule = FillRule.EvenOdd,
            Matrix = CompositionResourceManager.TransformToMilMatrix3x2D(Transform)
        };

        var radiusX = RadiusX;
        var radiusY = RadiusY;
        var rect = Rect;

        ByteStreamGeometryContext ctx = new();

        if (IsRounded(radiusX, radiusY))
        {
            var points = GetPointList(rect, radiusX, radiusY);

            ctx.BeginFigure(points[0], true, true);
            ctx.BezierTo(points[1], points[2], points[3], true, false);
            ctx.LineTo(points[4], true, false);
            ctx.BezierTo(points[5], points[6], points[7], true, false);
            ctx.LineTo(points[8], true, false);
            ctx.BezierTo(points[9], points[10], points[11], true, false);
            ctx.LineTo(points[12], true, false);
            ctx.BezierTo(points[13], points[14], points[15], true, false);
        }
        else
        {
            ctx.BeginFigure(rect.TopLeft, true, true);
            ctx.LineTo(rect.TopRight, true, false);
            ctx.LineTo(rect.BottomRight, true, false);
            ctx.LineTo(rect.BottomLeft, true, false);
        }

        ctx.Close();
        data.SerializedData = ctx.GetData();

        return data;
    }

    private Point[] GetPointList(Rect rect, double radiusX, double radiusY)
    {
        var pointCount = GetPointCount(rect, radiusX, radiusY);
        var points = new Point[pointCount];

        unsafe
        {
            fixed (Point* pPoints = points)
            {
                GetPointList(pPoints, pointCount, rect, radiusX, radiusY);
            }
        }

        return points;
    }

    private static unsafe void GetPointList(Point* points, uint pointsCount, Rect rect, double radiusX, double radiusY)
    {
        if (IsRounded(radiusX, radiusY))
        {
            // It is a rounded rectangle
            Invariant.Assert(pointsCount >= c_roundedPointCount);

            radiusX = Math.Min(rect.Width * (1.0 / 2.0), Math.Abs(radiusX));
            radiusY = Math.Min(rect.Height * (1.0 / 2.0), Math.Abs(radiusY));

            var bezierX = (1.0 - EllipseGeometry.c_arcAsBezier) * radiusX;
            var bezierY = (1.0 - EllipseGeometry.c_arcAsBezier) * radiusY;

            points[1].X = points[0].X = points[15].X = points[14].X = rect.X;
            points[2].X = points[13].X = rect.X + bezierX;
            points[3].X = points[12].X = rect.X + radiusX;
            points[4].X = points[11].X = rect.Right - radiusX;
            points[5].X = points[10].X = rect.Right - bezierX;
            points[6].X = points[7].X = points[8].X = points[9].X = rect.Right;

            points[2].Y = points[3].Y = points[4].Y = points[5].Y = rect.Y;
            points[1].Y = points[6].Y = rect.Y + bezierY;
            points[0].Y = points[7].Y = rect.Y + radiusY;
            points[15].Y = points[8].Y = rect.Bottom - radiusY;
            points[14].Y = points[9].Y = rect.Bottom - bezierY;
            points[13].Y = points[12].Y = points[11].Y = points[10].Y = rect.Bottom;

            points[16] = points[0];
        }
        else
        {
            // The rectangle is not rounded
            Invariant.Assert(pointsCount >= c_squaredPointCount);

            points[0].X = points[3].X = points[4].X = rect.X;
            points[1].X = points[2].X = rect.Right;

            points[0].Y = points[1].Y = points[4].Y = rect.Y;
            points[2].Y = points[3].Y = rect.Bottom;
        }
    }

    private static ReadOnlySpan<byte> GetTypeList(Rect rect, double radiusX, double radiusY)
    {
        if (rect.IsEmpty) return null;

        if (IsRounded(radiusX, radiusY)) return RoundedPathTypes;

        return SquaredPathTypes;
    }

    private uint GetPointCount(Rect rect, double radiusX, double radiusY)
    {
        if (rect.IsEmpty) return 0;

        if (IsRounded(radiusX, radiusY)) return c_roundedPointCount;

        return c_squaredPointCount;
    }

    private uint GetSegmentCount(Rect rect, double radiusX, double radiusY)
    {
        if (rect.IsEmpty) return 0;

        if (IsRounded(radiusX, radiusY)) return c_roundedSegmentCount;

        return c_squaredSegmentCount;
    }

    private static void GetCounts(Rect rect, double radiusX, double radiusY, out uint pointCount, out uint segmentCount)
    {
        if (rect.IsEmpty)
        {
            pointCount = 0;
            segmentCount = 0;
        }
        else if (IsRounded(radiusX, radiusY))
        {
            // The rectangle is rounded
            pointCount = c_roundedPointCount;
            segmentCount = c_roundedSegmentCount;
        }
        else
        {
            pointCount = c_squaredPointCount;
            segmentCount = c_squaredSegmentCount;
        }
    }


    public override bool IsEmpty()
    {
        return Rect.IsEmpty;
    }

    public override bool MayHaveCurves()
    {
        return IsRounded();
    }
}