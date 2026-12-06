// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Media;

namespace System.Windows;

public partial struct Vector
{
    public Vector(double x, double y)
    {
        _x = x;
        _y = y;
    }


    public double Length => Math.Sqrt(_x * _x + _y * _y);

    public double LengthSquared => _x * _x + _y * _y;

    public void Normalize()
    {
        // Avoid overflow
        this /= Math.Max(Math.Abs(_x), Math.Abs(_y));
        this /= Length;
    }

    public static double CrossProduct(Vector vector1, Vector vector2)
    {
        return vector1._x * vector2._y - vector1._y * vector2._x;
    }

    public static double AngleBetween(Vector vector1, Vector vector2)
    {
        var sin = vector1._x * vector2._y - vector2._x * vector1._y;
        var cos = vector1._x * vector2._x + vector1._y * vector2._y;

        return Math.Atan2(sin, cos) * (180 / Math.PI);
    }


    public static Vector operator -(Vector vector)
    {
        return new Vector(-vector._x, -vector._y);
    }

    public void Negate()
    {
        _x = -_x;
        _y = -_y;
    }

    public static Vector operator +(Vector vector1, Vector vector2)
    {
        return new Vector(vector1._x + vector2._x,
            vector1._y + vector2._y);
    }

    public static Vector Add(Vector vector1, Vector vector2)
    {
        return new Vector(vector1._x + vector2._x,
            vector1._y + vector2._y);
    }

    public static Vector operator -(Vector vector1, Vector vector2)
    {
        return new Vector(vector1._x - vector2._x,
            vector1._y - vector2._y);
    }

    public static Vector Subtract(Vector vector1, Vector vector2)
    {
        return new Vector(vector1._x - vector2._x,
            vector1._y - vector2._y);
    }

    public static Point operator +(Vector vector, Point point)
    {
        return new Point(point._x + vector._x, point._y + vector._y);
    }

    public static Point Add(Vector vector, Point point)
    {
        return new Point(point._x + vector._x, point._y + vector._y);
    }

    public static Vector operator *(Vector vector, double scalar)
    {
        return new Vector(vector._x * scalar,
            vector._y * scalar);
    }

    public static Vector Multiply(Vector vector, double scalar)
    {
        return new Vector(vector._x * scalar,
            vector._y * scalar);
    }

    public static Vector operator *(double scalar, Vector vector)
    {
        return new Vector(vector._x * scalar,
            vector._y * scalar);
    }

    public static Vector Multiply(double scalar, Vector vector)
    {
        return new Vector(vector._x * scalar,
            vector._y * scalar);
    }

    public static Vector operator /(Vector vector, double scalar)
    {
        return vector * (1.0 / scalar);
    }

    public static Vector Divide(Vector vector, double scalar)
    {
        return vector * (1.0 / scalar);
    }

    public static Vector operator *(Vector vector, Matrix matrix)
    {
        return matrix.Transform(vector);
    }

    public static Vector Multiply(Vector vector, Matrix matrix)
    {
        return matrix.Transform(vector);
    }

    public static double operator *(Vector vector1, Vector vector2)
    {
        return vector1._x * vector2._x + vector1._y * vector2._y;
    }

    public static double Multiply(Vector vector1, Vector vector2)
    {
        return vector1._x * vector2._x + vector1._y * vector2._y;
    }

    public static double Determinant(Vector vector1, Vector vector2)
    {
        return vector1._x * vector2._y - vector1._y * vector2._x;
    }

    public static explicit operator Size(Vector vector)
    {
        return new Size(Math.Abs(vector._x), Math.Abs(vector._y));
    }

    public static explicit operator Point(Vector vector)
    {
        return new Point(vector._x, vector._y);
    }
}