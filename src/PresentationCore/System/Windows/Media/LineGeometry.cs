// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//                                             

using System.Windows.Media.Composition;

namespace System.Windows.Media;

public sealed partial class LineGeometry : Geometry
{
    private const uint c_segmentCount = 1;
    private const uint c_pointCount = 2;

    public LineGeometry()
    {
    }

    public LineGeometry(Point startPoint, Point endPoint)
    {
        StartPoint = startPoint;
        EndPoint = endPoint;
    }

    public LineGeometry(
        Point startPoint,
        Point endPoint,
        Transform transform) : this(startPoint, endPoint)
    {
        Transform = transform;
    }


    public override Rect Bounds
    {
        get
        {
            ReadPreamble();

            Rect rect = new(StartPoint, EndPoint);

            var transform = Transform;

            if (transform != null && !transform.IsIdentity) transform.TransformRect(ref rect);

            return rect;
        }
    }

    private static ReadOnlySpan<byte> LineTypes => [(byte)MILCoreSegFlags.SegTypeLine];

    internal override Rect GetBoundsInternal(Pen pen, Matrix worldMatrix, double tolerance, ToleranceType type)
    {
        Transform.GetTransformValue(Transform, out var geometryMatrix);

        return GetBoundsHelper(
            pen,
            worldMatrix,
            StartPoint,
            EndPoint,
            geometryMatrix,
            tolerance,
            type);
    }

    internal static Rect GetBoundsHelper(Pen pen, Matrix worldMatrix, Point pt1, Point pt2,
        Matrix geometryMatrix, double tolerance, ToleranceType type)
    {
        if (pen == null && worldMatrix.IsIdentity && geometryMatrix.IsIdentity) return new Rect(pt1, pt2);

        unsafe
        {
            var pPoints = stackalloc Point[2];
            pPoints[0] = pt1;
            pPoints[1] = pt2;

            fixed (byte* pTypes = LineTypes) //Merely retrieves the pointer to static PE data, no actual pinning occurs
            {
                return GetBoundsHelper(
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

    internal override bool ContainsInternal(Pen pen, Point hitPoint, double tolerance, ToleranceType type)
    {
        unsafe
        {
            var pPoints = stackalloc Point[2];
            pPoints[0] = StartPoint;
            pPoints[1] = EndPoint;

            fixed (byte* pTypes = LineTypes) //Merely retrieves the pointer to static PE data, no actual pinning occurs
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
        return false;
    }

    public override double GetArea(double tolerance, ToleranceType type)
    {
        return 0.0;
    }

    private static uint GetPointCount()
    {
        return c_pointCount;
    }

    private static uint GetSegmentCount()
    {
        return c_segmentCount;
    }

    internal override PathGeometry GetAsPathGeometry()
    {
        PathStreamGeometryContext ctx = new(FillRule.EvenOdd, Transform);
        PathGeometry.ParsePathGeometryData(GetPathGeometryData(), ctx);

        return ctx.GetPathGeometry();
    }

    internal override PathFigureCollection GetTransformedFigureCollection(Transform transform)
    {
        // This is lossy for consistency with other GetPathFigureCollection() implementations
        // however this limitation doesn't otherwise need to exist for LineGeometry.

        var startPoint = StartPoint;
        var endPoint = EndPoint;

        // Apply internal transform
        var internalTransform = Transform;

        if (internalTransform != null && !internalTransform.IsIdentity)
        {
            var matrix = internalTransform.Value;

            startPoint *= matrix;
            endPoint *= matrix;
        }

        // Apply external transform
        if (transform != null && !transform.IsIdentity)
        {
            var matrix = transform.Value;

            startPoint *= matrix;
            endPoint *= matrix;
        }

        PathFigureCollection collection = new();
        collection.Add(
            new PathFigure(
                startPoint,
                new PathSegment[] { new LineSegment(endPoint, true) },
                false // ==> not closed
            )
        );

        return collection;
    }

    internal override PathGeometryData GetPathGeometryData()
    {
        if (IsObviouslyEmpty()) return GetEmptyPathGeometryData();

        PathGeometryData data = new()
        {
            FillRule = FillRule.EvenOdd,
            Matrix = CompositionResourceManager.TransformToMilMatrix3x2D(Transform)
        };

        ByteStreamGeometryContext ctx = new();

        ctx.BeginFigure(StartPoint, true, false);
        ctx.LineTo(EndPoint, true, false);

        ctx.Close();
        data.SerializedData = ctx.GetData();

        return data;
    }
}