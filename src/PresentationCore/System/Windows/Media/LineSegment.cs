// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

namespace System.Windows.Media;

public sealed partial class LineSegment : PathSegment
{
    public LineSegment()
    {
    }

    public LineSegment(Point point, bool isStroked)
    {
        Point = point;
        IsStroked = isStroked;
    }

    // Internal constructor supporting smooth joins between segments
    internal LineSegment(Point point, bool isStroked, bool isSmoothJoin)
    {
        Point = point;
        IsStroked = isStroked;
        IsSmoothJoin = isSmoothJoin;
    }


    internal override void AddToFigure(
        Matrix matrix, // The transformation matrid
        PathFigure figure, // The figure to add to
        ref Point current) // Out: Segment endpoint, not transformed
    {
        current = Point;

        if (matrix.IsIdentity)
        {
            figure.Segments.Add(this);
        }
        else
        {
            var pt = current;
            pt *= matrix;
            figure.Segments.Add(new LineSegment(pt, IsStroked, IsSmoothJoin));
        }
    }

    internal override void SerializeData(StreamGeometryContext ctx)
    {
        ctx.LineTo(Point, IsStroked, IsSmoothJoin);
    }

    internal override bool IsCurved()
    {
        return false;
    }

    internal override string ConvertToString(string format, IFormatProvider provider)
    {
        return "L" + ((IFormattable)Point).ToString(format, provider);
    }
}