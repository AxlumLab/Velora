// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Markup;
using System.Windows.Media.Animation;

namespace System.Windows.Media;

[ContentProperty("Segments")]
[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public sealed partial class PathFigure : Animatable, IFormattable
{
    public PathFigure()
    {
    }

    public PathFigure(Point start, IEnumerable<PathSegment> segments, bool closed)
    {
        StartPoint = start;
        var mySegments = Segments;

        ArgumentNullException.ThrowIfNull(segments);

        foreach (var item in segments) mySegments.Add(item);

        IsClosed = closed;
    }

    string IFormattable.ToString(string format, IFormatProvider provider)
    {
        ReadPreamble();
        // Delegate to the internal method which implements all ToString calls.
        return ConvertToString(format, provider);
    }


    public PathFigure GetFlattenedPathFigure(double tolerance, ToleranceType type)
    {
        PathGeometry geometry = new();
        geometry.Figures.Add(this);

        var flattenedGeometry = geometry.GetFlattenedPathGeometry(tolerance, type);

        var count = flattenedGeometry.Figures.Count;

        if (count == 0) return new PathFigure();

        if (count == 1) return flattenedGeometry.Figures[0];

        throw new InvalidOperationException(SR.PathGeometry_InternalReadBackError);
    }


    public PathFigure GetFlattenedPathFigure()
    {
        return GetFlattenedPathFigure(Geometry.StandardFlatteningTolerance, ToleranceType.Absolute);
    }


    public bool MayHaveCurves()
    {
        var segments = Segments;

        if (segments == null) return false;

        var count = segments.Count;

        for (var i = 0; i < count; i++)
            if (segments.Internal_GetItem(i).IsCurved())
                return true;

        return false;
    }

    internal PathFigure GetTransformedCopy(Matrix matrix)
    {
        var segments = Segments;

        PathFigure result = new();
        var current = StartPoint;
        result.StartPoint = current * matrix;

        if (segments != null)
        {
            var count = segments.Count;
            for (var i = 0; i < count; i++) segments.Internal_GetItem(i).AddToFigure(matrix, result, ref current);
        }

        result.IsClosed = IsClosed;
        result.IsFilled = IsFilled;

        return result;
    }

    public override string ToString()
    {
        ReadPreamble();
        // Delegate to the internal method which implements all ToString calls.
        return ConvertToString(null, null);
    }

    public string ToString(IFormatProvider provider)
    {
        ReadPreamble();
        // Delegate to the internal method which implements all ToString calls.
        return ConvertToString(null, provider);
    }

    internal bool CanSerializeToString()
    {
        var segments = Segments;
        return IsFilled == c_IsFilled && (segments == null || segments.CanSerializeToString());
    }

    internal string ConvertToString(string format, IFormatProvider provider)
    {
        var segments = Segments;
        return "M" +
               ((IFormattable)StartPoint).ToString(format, provider) +
               (segments != null ? segments.ConvertToString(format, provider) : "") +
               (IsClosed ? "z" : "");
    }

    internal void SerializeData(StreamGeometryContext ctx)
    {
        ctx.BeginFigure(StartPoint, IsFilled, IsClosed);

        var segments = Segments;

        var pathSegmentCount = segments == null ? 0 : segments.Count;

        for (var i = 0; i < pathSegmentCount; i++) segments.Internal_GetItem(i).SerializeData(ctx);
    }
}