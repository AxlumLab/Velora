// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: 4D point implementation. 
//
//              See spec at http://avalon/medialayer/Specifications/Avalon3D%20API%20Spec.mht 
//
//

namespace System.Windows.Media.Media3D;

public partial struct Point4D
{
    public Point4D(double x, double y, double z, double w)
    {
        _x = x;
        _y = y;
        _z = z;
        _w = w;
    }


    public void Offset(double deltaX, double deltaY, double deltaZ, double deltaW)
    {
        _x += deltaX;
        _y += deltaY;
        _z += deltaZ;
        _w += deltaW;
    }

    public static Point4D operator +(Point4D point1, Point4D point2)
    {
        return new Point4D(point1._x + point2._x,
            point1._y + point2._y,
            point1._z + point2._z,
            point1._w + point2._w);
    }

    public static Point4D Add(Point4D point1, Point4D point2)
    {
        return new Point4D(point1._x + point2._x,
            point1._y + point2._y,
            point1._z + point2._z,
            point1._w + point2._w);
    }

    public static Point4D operator -(Point4D point1, Point4D point2)
    {
        return new Point4D(point1._x - point2._x,
            point1._y - point2._y,
            point1._z - point2._z,
            point1._w - point2._w);
    }

    public static Point4D Subtract(Point4D point1, Point4D point2)
    {
        return new Point4D(point1._x - point2._x,
            point1._y - point2._y,
            point1._z - point2._z,
            point1._w - point2._w);
    }

    public static Point4D operator *(Point4D point, Matrix3D matrix)
    {
        return matrix.Transform(point);
    }

    public static Point4D Multiply(Point4D point, Matrix3D matrix)
    {
        return matrix.Transform(point);
    }
}