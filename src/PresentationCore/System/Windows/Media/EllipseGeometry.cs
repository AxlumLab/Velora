// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Media.Composition;
using MS.Internal;

namespace System.Windows.Media;

public sealed partial class EllipseGeometry : Geometry
{
    // Approximating a 1/4 circle with a Bezier curve                _
    internal const double c_arcAsBezier = 0.5522847498307933984; // =( \/2 - 1)*4/3

    private const uint c_segmentCount = 4;
    private const uint c_pointCount = 13;

    private const byte c_smoothBezier = (byte)MILCoreSegFlags.SegTypeBezier |
                                        (byte)MILCoreSegFlags.SegIsCurved |
                                        (byte)MILCoreSegFlags.SegSmoothJoin;

    public EllipseGeometry()
    {
    }

    public EllipseGeometry(Rect rect)
    {
        if (rect.IsEmpty) throw new ArgumentException(SR.Format(SR.Rect_Empty, "rect"));

        RadiusX = (rect.Right - rect.X) * (1.0 / 2.0);
        RadiusY = (rect.Bottom - rect.Y) * (1.0 / 2.0);
        Center = new Point(rect.X + RadiusX, rect.Y + RadiusY);
    }

    public EllipseGeometry(
        Point center,
        double radiusX,
        double radiusY)
    {
        Center = center;
        RadiusX = radiusX;
        RadiusY = radiusY;
    }

    public EllipseGeometry(
        Point center,
        double radiusX,
        double radiusY,
        Transform transform) : this(center, radiusX, radiusY)
    {
        Transform = transform;
    }


    public override Rect Bounds
    {
        get
        {
            ReadPreamble();

            Rect boundsRect;

            var transform = Transform;

            if (transform == null || transform.IsIdentity)
            {
                var currentCenter = Center;
                var currentRadiusX = RadiusX;
                var currentRadiusY = RadiusY;

                boundsRect = new Rect(
                    currentCenter.X - Math.Abs(currentRadiusX),
                    currentCenter.Y - Math.Abs(currentRadiusY),
                    2.0 * Math.Abs(currentRadiusX),
                    2.0 * Math.Abs(currentRadiusY));
            }
            else
            {
                //
                // If at sometime in the
                // future this code gets exercised enough, we can
                // handle the general case in managed code. Until then,
                // it's easier to let unmanaged code do the work for us.
                //


                Transform.GetTransformValue(transform, out var geometryMatrix);

                boundsRect = GetBoundsHelper(
                    null,
                    Matrix.Identity,
                    Center,
                    RadiusX,
                    RadiusY,
                    geometryMatrix,
                    StandardFlatteningTolerance,
                    ToleranceType.Absolute);
            }

            return boundsRect;
        }
    }

    private static ReadOnlySpan<byte> RoundedPathTypes =>
    [
        (byte)MILCoreSegFlags.SegTypeBezier |
        (byte)MILCoreSegFlags.SegIsCurved |
        (byte)MILCoreSegFlags.SegSmoothJoin |
        (byte)MILCoreSegFlags.SegClosed,
        c_smoothBezier,
        c_smoothBezier,
        c_smoothBezier
    ];

    internal override Rect GetBoundsInternal(Pen pen, Matrix matrix, double tolerance, ToleranceType type)
    {
        Transform.GetTransformValue(Transform, out var geometryMatrix);

        return GetBoundsHelper(
            pen,
            matrix,
            Center,
            RadiusX,
            RadiusY,
            geometryMatrix,
            tolerance,
            type);
    }

    internal static Rect GetBoundsHelper(Pen pen, Matrix worldMatrix, Point center, double radiusX, double radiusY,
        Matrix geometryMatrix, double tolerance, ToleranceType type)
    {
        Rect rect;

        if ((pen == null || pen.DoesNotContainGaps) &&
            worldMatrix.IsIdentity && geometryMatrix.IsIdentity)
        {
            var strokeThickness = 0.0;

            if (Pen.ContributesToBounds(pen)) strokeThickness = Math.Abs(pen.Thickness);

            rect = new Rect(
                center.X - Math.Abs(radiusX) - 0.5 * strokeThickness,
                center.Y - Math.Abs(radiusY) - 0.5 * strokeThickness,
                2.0 * Math.Abs(radiusX) + strokeThickness,
                2.0 * Math.Abs(radiusY) + strokeThickness);
        }
        else
        {
            unsafe
            {
                var pPoints = stackalloc Point[(int)c_pointCount];
                GetPointList(pPoints, c_pointCount, center, radiusX, radiusY);

                fixed (byte* pTypes =
                           RoundedPathTypes) //Merely retrieves the pointer to static PE data, no actual pinning occurs
                {
                    rect = GetBoundsHelper(
                        pen,
                        &worldMatrix,
                        pPoints,
                        pTypes,
                        c_pointCount,
                        c_segmentCount,
                        &geometryMatrix,
                        tolerance,
                        type,
                        false); // skip hollows - meaningless here, this is never a hollow
                }
            }
        }

        return rect;
    }

    internal override bool ContainsInternal(Pen pen, Point hitPoint, double tolerance, ToleranceType type)
    {
        unsafe
        {
            var pPoints = stackalloc Point[(int)GetPointCount()];
            GetPointList(pPoints, GetPointCount(), Center, RadiusX, RadiusY);

            fixed (byte* pTypes =
                       RoundedPathTypes) //Merely retrieves the pointer to static PE data, no actual pinning occurs
            {
                return ContainsInternal(
                    pen,
                    hitPoint,
                    tolerance,
                    type,
                    pPoints,
                    GetPointCount(),
                    pTypes,
                    GetSegmentCount());
            }
        }
    }


    public override bool IsEmpty()
    {
        return false;
    }

    public override bool MayHaveCurves()
    {
        return true;
    }

    public override double GetArea(double tolerance, ToleranceType type)
    {
        ReadPreamble();

        var area = Math.Abs(RadiusX * RadiusY) * Math.PI;

        // Adjust to internal transformation
        var transform = Transform;
        if (transform != null && !transform.IsIdentity) area *= Math.Abs(transform.Value.Determinant);

        return area;
    }


    internal override PathFigureCollection GetTransformedFigureCollection(Transform transform)
    {
        var points = GetPointList();

        // Get the combined transform argument with the internal transform
        var matrix = GetCombinedMatrix(transform);
        if (!matrix.IsIdentity)
            for (var i = 0; i < points.Length; i++)
                points[i] *= matrix;

        PathFigureCollection figureCollection = new();
        figureCollection.Add(
            new PathFigure(
                points[0],
                new PathSegment[]
                {
                    new BezierSegment(points[1], points[2], points[3], true, true),
                    new BezierSegment(points[4], points[5], points[6], true, true),
                    new BezierSegment(points[7], points[8], points[9], true, true),
                    new BezierSegment(points[10], points[11], points[12], true, true)
                },
                true
            )
        );

        return figureCollection;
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

        var points = GetPointList();

        ByteStreamGeometryContext ctx = new();

        ctx.BeginFigure(points[0], true, true);

        // i == 0, 3, 6, 9
        for (var i = 0; i < 12; i += 3) ctx.BezierTo(points[i + 1], points[i + 2], points[i + 3], true, true);

        ctx.Close();
        data.SerializedData = ctx.GetData();

        return data;
    }

    private Point[] GetPointList()
    {
        var points = new Point[GetPointCount()];

        unsafe
        {
            fixed (Point* pPoints = points)
            {
                GetPointList(pPoints, GetPointCount(), Center, RadiusX, RadiusY);
            }
        }

        return points;
    }

    private static unsafe void GetPointList(Point* points, uint pointsCount, Point center, double radiusX,
        double radiusY)
    {
        Invariant.Assert(pointsCount >= c_pointCount);

        radiusX = Math.Abs(radiusX);
        radiusY = Math.Abs(radiusY);

        // Set the X coordinates
        var mid = radiusX * c_arcAsBezier;

        points[0].X = points[1].X = points[11].X = points[12].X = center.X + radiusX;
        points[2].X = points[10].X = center.X + mid;
        points[3].X = points[9].X = center.X;
        points[4].X = points[8].X = center.X - mid;
        points[5].X = points[6].X = points[7].X = center.X - radiusX;

        // Set the Y coordinates
        mid = radiusY * c_arcAsBezier;

        points[2].Y = points[3].Y = points[4].Y = center.Y + radiusY;
        points[1].Y = points[5].Y = center.Y + mid;
        points[0].Y = points[6].Y = points[12].Y = center.Y;
        points[7].Y = points[11].Y = center.Y - mid;
        points[8].Y = points[9].Y = points[10].Y = center.Y - radiusY;
    }

    private static uint GetPointCount()
    {
        return c_pointCount;
    }

    private static uint GetSegmentCount()
    {
        return c_segmentCount;
    }
}