// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

using MS.Internal;

namespace System.Windows.Media;

public sealed partial class QuadraticBezierSegment : PathSegment
{
    public QuadraticBezierSegment()
    {
    }

    public QuadraticBezierSegment(Point point1, Point point2, bool isStroked)
    {
        Point1 = point1;
        Point2 = point2;
        IsStroked = isStroked;
    }

    internal QuadraticBezierSegment(Point point1, Point point2, bool isStroked, bool isSmoothJoin)
    {
        Point1 = point1;
        Point2 = point2;
        IsStroked = isStroked;
        IsSmoothJoin = isSmoothJoin;
    }


    internal override void AddToFigure(
        Matrix matrix, // The transformation matrid
        PathFigure figure, // The figure to add to
        ref Point current) // Out: Segment endpoint, not transformed
    {
        current = Point2;

        if (matrix.IsIdentity)
        {
            figure.Segments.Add(this);
        }
        else
        {
            var pt1 = Point1;
            pt1 *= matrix;

            var pt2 = current;
            pt2 *= matrix;
            figure.Segments.Add(new QuadraticBezierSegment(pt1, pt2, IsStroked, IsSmoothJoin));
        }
    }


    internal override void SerializeData(StreamGeometryContext ctx)
    {
        ctx.QuadraticBezierTo(Point1, Point2, IsStroked, IsSmoothJoin);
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
            "Q{1:" + format + "}{0}{2:" + format + "}",
            separator,
            Point1,
            Point2);
    }
}