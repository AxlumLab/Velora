// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

using MS.Internal;

namespace System.Windows.Media;

public sealed partial class BezierSegment : PathSegment
{
    public BezierSegment()
    {
    }

    public BezierSegment(Point point1, Point point2, Point point3, bool isStroked)
    {
        Point1 = point1;
        Point2 = point2;
        Point3 = point3;
        IsStroked = isStroked;
    }

    // Internal constructor supporting smooth joins between segments
    internal BezierSegment(Point point1, Point point2, Point point3, bool isStroked, bool isSmoothJoin)
    {
        Point1 = point1;
        Point2 = point2;
        Point3 = point3;
        IsStroked = isStroked;
        IsSmoothJoin = isSmoothJoin;
    }

    internal override void AddToFigure(
        Matrix matrix, // The transformation matrid
        PathFigure figure, // The figure to add to
        ref Point current) // Out: Segment endpoint, not transformed
    {
        current = Point3;

        if (matrix.IsIdentity)
        {
            figure.Segments.Add(this);
        }
        else
        {
            var pt1 = Point1;
            pt1 *= matrix;

            var pt2 = Point2;
            pt2 *= matrix;

            var pt3 = current;
            pt3 *= matrix;
            figure.Segments.Add(new BezierSegment(pt1, pt2, pt3, IsStroked, IsSmoothJoin));
        }
    }


    internal override void SerializeData(StreamGeometryContext ctx)
    {
        ctx.BezierTo(Point1, Point2, Point3, IsStroked, IsSmoothJoin);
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
            "C{1:" + format + "}{0}{2:" + format + "}{0}{3:" + format + "}",
            separator,
            Point1,
            Point2,
            Point3
        );
    }
}