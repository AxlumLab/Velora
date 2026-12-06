// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Media;

namespace System.Windows;

public partial struct Point
{
    public Point(double x, double y)
    {
        _x = x;
        _y = y;
    }


    public void Offset(double offsetX, double offsetY)
    {
        _x += offsetX;
        _y += offsetY;
    }

    public static Point operator +(Point point, Vector vector)
    {
        return new Point(point._x + vector._x, point._y + vector._y);
    }

    public static Point Add(Point point, Vector vector)
    {
        return new Point(point._x + vector._x, point._y + vector._y);
    }

    public static Point operator -(Point point, Vector vector)
    {
        return new Point(point._x - vector._x, point._y - vector._y);
    }

    public static Point Subtract(Point point, Vector vector)
    {
        return new Point(point._x - vector._x, point._y - vector._y);
    }

    public static Vector operator -(Point point1, Point point2)
    {
        return new Vector(point1._x - point2._x, point1._y - point2._y);
    }

    public static Vector Subtract(Point point1, Point point2)
    {
        return new Vector(point1._x - point2._x, point1._y - point2._y);
    }

    public static Point operator *(Point point, Matrix matrix)
    {
        return matrix.Transform(point);
    }

    public static Point Multiply(Point point, Matrix matrix)
    {
        return matrix.Transform(point);
    }

    public static explicit operator Size(Point point)
    {
        return new Size(Math.Abs(point._x), Math.Abs(point._y));
    }

    public static explicit operator Vector(Point point)
    {
        return new Vector(point._x, point._y);
    }
}