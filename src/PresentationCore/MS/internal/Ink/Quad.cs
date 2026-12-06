// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows;

namespace MS.Internal.Ink;

internal struct Quad
{
    internal static Quad Empty { get; } = new(new Point(0, 0), new Point(0, 0), new Point(0, 0), new Point(0, 0));

    internal Quad(Point a, Point b, Point c, Point d)
    {
        A = a;
        B = b;
        C = c;
        D = d;
    }

    internal Point A { get; set; }

    internal Point B { get; set; }

    internal Point C { get; set; }

    internal Point D { get; set; }

    // Returns quad's vertex by index where A is of the index 0, B - is 1, etc
    internal Point this[int index]
    {
        get
        {
            return index switch
            {
                0 => A,
                1 => B,
                2 => C,
                3 => D,
                _ => throw new IndexOutOfRangeException("index")
            };
        }
    }

    internal bool IsEmpty => A == B && C == D;

    internal void GetPoints(List<Point> pointBuffer)
    {
        pointBuffer.Add(A);
        pointBuffer.Add(B);
        pointBuffer.Add(C);
        pointBuffer.Add(D);
    }

    internal Rect Bounds => IsEmpty ? Rect.Empty : Rect.Union(new Rect(A, B), new Rect(C, D));
}