// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows;

namespace MS.Internal.Ink;

internal readonly struct ContourSegment
{
    internal ContourSegment(Point begin, Point end)
    {
        Begin = begin;
        Vector = DoubleUtil.AreClose(begin, end) ? new Vector(0, 0) : end - begin;
        Radius = new Vector(0, 0);
    }

    internal ContourSegment(Point begin, Point end, Point center)
    {
        Begin = begin;
        Vector = end - begin;
        Radius = center - begin;
    }

    internal bool IsArc => Radius.X != 0 || Radius.Y != 0;

    internal Point Begin { get; }

    internal Point End => Begin + Vector;

    internal Vector Vector { get; }

    internal Vector Radius { get; }
}