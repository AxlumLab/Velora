// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//  Description: Impelementation of ArcSegment
//
//

using System.Windows.Media.Composition;
using MS.Internal;

namespace System.Windows.Media;

public sealed partial class ArcSegment : PathSegment
{
    public ArcSegment()
    {
    }

    public ArcSegment(
        Point point,
        Size size,
        double rotationAngle,
        bool isLargeArc,
        SweepDirection sweepDirection,
        bool isStroked)
    {
        Size = size;
        RotationAngle = rotationAngle;
        IsLargeArc = isLargeArc;
        SweepDirection = sweepDirection;
        Point = point;
        IsStroked = isStroked;
    }

    //
    //  This property
    //  1. Finds the correct initial size for the _effectiveValues store on the current DependencyObject
    //  2. This is a performance optimization
    //
    internal override int EffectiveValuesInitialSize => 6;


    internal override void AddToFigure(
        Matrix matrix, // The transformation matrid
        PathFigure figure, // The figure to add to
        ref Point current) // In: Segment start point, Out: Segment endpoint, neither transformed
    {
        var endPoint = Point;

        if (matrix.IsIdentity)
        {
            figure.Segments.Add(this);
        }
        else
        {
            // The arc segment is approximated by up to 4 Bezier segments
            unsafe
            {
                var points = stackalloc Point[12];
                var size = Size;
                var rotation = RotationAngle;
                var mat3X2 = CompositionResourceManager.MatrixToMilMatrix3x2D(ref matrix);

                MilCoreApi.MilUtility_ArcToBezier(
                    current, // =start point
                    size,
                    rotation,
                    IsLargeArc,
                    SweepDirection,
                    endPoint,
                    &mat3X2,
                    points,
                    out var count); // = number of Bezier segments

                Invariant.Assert(count <= 4);

                // To ensure no buffer overflows
                count = Math.Min(count, 4);

                var isStroked = IsStroked;
                var isSmoothJoin = IsSmoothJoin;

                // Add the segments
                if (count > 0)
                    for (var i = 0; i < count; i++)
                        figure.Segments.Add(new BezierSegment(
                            points[3 * i],
                            points[3 * i + 1],
                            points[3 * i + 2],
                            isStroked,
                            i < count - 1 || isSmoothJoin)); // Smooth join between arc pieces
                else if (count == 0) figure.Segments.Add(new LineSegment(points[0], isStroked, isSmoothJoin));
            }

            // Update the last point
            current = endPoint;
        }
    }

    internal override void SerializeData(StreamGeometryContext ctx)
    {
        ctx.ArcTo(Point, Size, RotationAngle, IsLargeArc, SweepDirection, IsStroked, IsSmoothJoin);
    }

    internal override bool IsCurved()
    {
        return true;
    }

    internal override string ConvertToString(string format, IFormatProvider provider)
    {
        // Helper to get the numeric list separator for a given culture.
        var separator = TokenizerHelper.GetNumericListSeparator(provider);
        return string.Format(provider,
            "A{1:" + format + "}{0}{2:" + format + "}{0}{3}{0}{4}{0}{5:" + format + "}",
            separator,
            Size,
            RotationAngle,
            IsLargeArc ? "1" : "0",
            SweepDirection == SweepDirection.Clockwise ? "1" : "0",
            Point);
    }

    private static object CoerceSize(DependencyObject d, object value)
    {
        if (((Size)value).IsEmpty) return new Size(0, 0);

        return value;
    }
}