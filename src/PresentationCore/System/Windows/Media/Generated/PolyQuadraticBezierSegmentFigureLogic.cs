// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
// 
// This file was generated from the codegen template located at:
//     wpf\src\Graphics\codegen\mcg\generators\PolySegmentTemplate.cs
//
// Please see MilCodeGen.html for more information.
//

namespace System.Windows.Media;

public sealed partial class PolyQuadraticBezierSegment : PathSegment
{
    public PolyQuadraticBezierSegment()
    {
    }

    public PolyQuadraticBezierSegment(IEnumerable<Point> points, bool isStroked)
    {
        ArgumentNullException.ThrowIfNull(points);

        Points = new PointCollection(points);
        IsStroked = isStroked;
    }

    internal PolyQuadraticBezierSegment(IEnumerable<Point> points, bool isStroked, bool isSmoothJoin)
    {
        ArgumentNullException.ThrowIfNull(points);

        Points = new PointCollection(points);
        IsStroked = isStroked;
        IsSmoothJoin = isSmoothJoin;
    }


    internal override void AddToFigure(
        Matrix matrix, // The transformation matrix
        PathFigure figure, // The figure to add to
        ref Point current) // Out: Segment endpoint, not transformed
    {
        var points = Points;

        if (points != null && points.Count >= 2)
        {
            if (matrix.IsIdentity)
            {
                figure.Segments.Add(this);
            }
            else
            {
                PointCollection copy = new();
                Point pt = new();
                var count = points.Count;

                for (var i = 0; i < count; i++)
                {
                    pt = points.Internal_GetItem(i);
                    pt *= matrix;
                    copy.Add(pt);
                }

                figure.Segments.Add(new PolyQuadraticBezierSegment(copy, IsStroked, IsSmoothJoin));
            }

            current = points.Internal_GetItem(points.Count - 1);
        }
    }

    internal override bool IsEmpty()
    {
        return Points == null || Points.Count < 2;
    }

    internal override bool IsCurved()
    {
        return !IsEmpty();
    }

    internal override void SerializeData(StreamGeometryContext ctx)
    {
        ctx.PolyQuadraticBezierTo(Points, IsStroked, IsSmoothJoin);
    }
}