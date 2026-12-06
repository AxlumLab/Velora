// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: 3D point implementation. 
//
//              See spec at http://avalon/medialayer/Specifications/Avalon3D%20API%20Spec.mht 
//
//

namespace System.Windows.Media.Media3D;

public partial struct Point3D
{
    public Point3D(double x, double y, double z)
    {
        _x = x;
        _y = y;
        _z = z;
    }


    public void Offset(double offsetX, double offsetY, double offsetZ)
    {
        _x += offsetX;
        _y += offsetY;
        _z += offsetZ;
    }

    public static Point3D operator +(Point3D point, Vector3D vector)
    {
        return new Point3D(point._x + vector._x,
            point._y + vector._y,
            point._z + vector._z);
    }

    public static Point3D Add(Point3D point, Vector3D vector)
    {
        return new Point3D(point._x + vector._x,
            point._y + vector._y,
            point._z + vector._z);
    }

    public static Point3D operator -(Point3D point, Vector3D vector)
    {
        return new Point3D(point._x - vector._x,
            point._y - vector._y,
            point._z - vector._z);
    }

    public static Point3D Subtract(Point3D point, Vector3D vector)
    {
        return new Point3D(point._x - vector._x,
            point._y - vector._y,
            point._z - vector._z);
    }

    public static Vector3D operator -(Point3D point1, Point3D point2)
    {
        return new Vector3D(point1._x - point2._x,
            point1._y - point2._y,
            point1._z - point2._z);
    }

    public static Vector3D Subtract(Point3D point1, Point3D point2)
    {
        Vector3D v = new();
        Subtract(ref point1, ref point2, out v);
        return v;
    }

    internal static void Subtract(ref Point3D p1, ref Point3D p2, out Vector3D result)
    {
        result._x = p1._x - p2._x;
        result._y = p1._y - p2._y;
        result._z = p1._z - p2._z;
    }

    public static Point3D operator *(Point3D point, Matrix3D matrix)
    {
        return matrix.Transform(point);
    }

    public static Point3D Multiply(Point3D point, Matrix3D matrix)
    {
        return matrix.Transform(point);
    }

    public static explicit operator Vector3D(Point3D point)
    {
        return new Vector3D(point._x, point._y, point._z);
    }

    public static explicit operator Point4D(Point3D point)
    {
        return new Point4D(point._x, point._y, point._z, 1.0);
    }
}