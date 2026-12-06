// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: 3D vector implementation. 
//
//              See spec at http://avalon/medialayer/Specifications/Avalon3D%20API%20Spec.mht 
//

using MS.Internal.Media3D;

namespace System.Windows.Media.Media3D;

public partial struct Vector3D
{
    public Vector3D(double x, double y, double z)
    {
        _x = x;
        _y = y;
        _z = z;
    }


    public double Length => Math.Sqrt(_x * _x + _y * _y + _z * _z);

    public double LengthSquared => _x * _x + _y * _y + _z * _z;

    public void Normalize()
    {
        // Computation of length can overflow easily because it
        // first computes squared length, so we first divide by
        // the largest coefficient.
        var m = Math.Abs(_x);
        var absy = Math.Abs(_y);
        var absz = Math.Abs(_z);
        if (absy > m) m = absy;
        if (absz > m) m = absz;

        _x /= m;
        _y /= m;
        _z /= m;

        var length = Math.Sqrt(_x * _x + _y * _y + _z * _z);
        this /= length;
    }

    public static double AngleBetween(Vector3D vector1, Vector3D vector2)
    {
        vector1.Normalize();
        vector2.Normalize();

        var ratio = DotProduct(vector1, vector2);

        // The "straight forward" method of acos(u.v) has large precision
        // issues when the dot product is near +/-1.  This is due to the
        // steep slope of the acos function as we approach +/- 1.  Slight
        // precision errors in the dot product calculation cause large
        // variation in the output value.
        //
        //        |                   |
        //         \__                |
        //            ---___          |
        //                  ---___    |
        //                        ---_|_
        //                            | ---___
        //                            |       ---___
        //                            |             ---__
        //                            |                  \
        //                            |                   |
        //       -|-------------------+-------------------|-
        //       -1                   0                   1
        //
        //                         acos(x)
        //
        // To avoid this we use an alternative method which finds the
        // angle bisector by (u-v)/2:
        //
        //                            _>
        //                       u  _-  \ (u-v)/2
        //                        _-  __-v
        //                      _=__--      
        //                    .=----------->
        //                            v
        //
        // Because u and v and unit vectors, (u-v)/2 forms a right angle
        // with the angle bisector.  The hypotenuse is 1, therefore
        // 2*asin(|u-v|/2) gives us the angle between u and v.
        //
        // The largest possible value of |u-v| occurs with perpendicular
        // vectors and is sqrt(2)/2 which is well away from extreme slope
        // at +/-1.
        //

        double theta;

        if (ratio < 0)
            theta = Math.PI - 2.0 * Math.Asin((-vector1 - vector2).Length / 2.0);
        else
            theta = 2.0 * Math.Asin((vector1 - vector2).Length / 2.0);

        return M3DUtil.RadiansToDegrees(theta);
    }

    public static Vector3D operator -(Vector3D vector)
    {
        return new Vector3D(-vector._x, -vector._y, -vector._z);
    }

    public void Negate()
    {
        _x = -_x;
        _y = -_y;
        _z = -_z;
    }

    public static Vector3D operator +(Vector3D vector1, Vector3D vector2)
    {
        return new Vector3D(vector1._x + vector2._x,
            vector1._y + vector2._y,
            vector1._z + vector2._z);
    }

    public static Vector3D Add(Vector3D vector1, Vector3D vector2)
    {
        return new Vector3D(vector1._x + vector2._x,
            vector1._y + vector2._y,
            vector1._z + vector2._z);
    }

    public static Vector3D operator -(Vector3D vector1, Vector3D vector2)
    {
        return new Vector3D(vector1._x - vector2._x,
            vector1._y - vector2._y,
            vector1._z - vector2._z);
    }

    public static Vector3D Subtract(Vector3D vector1, Vector3D vector2)
    {
        return new Vector3D(vector1._x - vector2._x,
            vector1._y - vector2._y,
            vector1._z - vector2._z);
    }

    public static Point3D operator +(Vector3D vector, Point3D point)
    {
        return new Point3D(vector._x + point._x,
            vector._y + point._y,
            vector._z + point._z);
    }

    public static Point3D Add(Vector3D vector, Point3D point)
    {
        return new Point3D(vector._x + point._x,
            vector._y + point._y,
            vector._z + point._z);
    }

    public static Point3D operator -(Vector3D vector, Point3D point)
    {
        return new Point3D(vector._x - point._x,
            vector._y - point._y,
            vector._z - point._z);
    }

    public static Point3D Subtract(Vector3D vector, Point3D point)
    {
        return new Point3D(vector._x - point._x,
            vector._y - point._y,
            vector._z - point._z);
    }

    public static Vector3D operator *(Vector3D vector, double scalar)
    {
        return new Vector3D(vector._x * scalar,
            vector._y * scalar,
            vector._z * scalar);
    }

    public static Vector3D Multiply(Vector3D vector, double scalar)
    {
        return new Vector3D(vector._x * scalar,
            vector._y * scalar,
            vector._z * scalar);
    }

    public static Vector3D operator *(double scalar, Vector3D vector)
    {
        return new Vector3D(vector._x * scalar,
            vector._y * scalar,
            vector._z * scalar);
    }

    public static Vector3D Multiply(double scalar, Vector3D vector)
    {
        return new Vector3D(vector._x * scalar,
            vector._y * scalar,
            vector._z * scalar);
    }

    public static Vector3D operator /(Vector3D vector, double scalar)
    {
        return vector * (1.0 / scalar);
    }

    public static Vector3D Divide(Vector3D vector, double scalar)
    {
        return vector * (1.0 / scalar);
    }

    public static Vector3D operator *(Vector3D vector, Matrix3D matrix)
    {
        return matrix.Transform(vector);
    }

    public static Vector3D Multiply(Vector3D vector, Matrix3D matrix)
    {
        return matrix.Transform(vector);
    }

    public static double DotProduct(Vector3D vector1, Vector3D vector2)
    {
        return DotProduct(ref vector1, ref vector2);
    }

    internal static double DotProduct(ref Vector3D vector1, ref Vector3D vector2)
    {
        return vector1._x * vector2._x +
               vector1._y * vector2._y +
               vector1._z * vector2._z;
    }

    public static Vector3D CrossProduct(Vector3D vector1, Vector3D vector2)
    {
        CrossProduct(ref vector1, ref vector2, out var result);
        return result;
    }

    internal static void CrossProduct(ref Vector3D vector1, ref Vector3D vector2, out Vector3D result)
    {
        result._x = vector1._y * vector2._z - vector1._z * vector2._y;
        result._y = vector1._z * vector2._x - vector1._x * vector2._z;
        result._z = vector1._x * vector2._y - vector1._y * vector2._x;
    }

    public static explicit operator Point3D(Vector3D vector)
    {
        return new Point3D(vector._x, vector._y, vector._z);
    }

    public static explicit operator Size3D(Vector3D vector)
    {
        return new Size3D(Math.Abs(vector._x), Math.Abs(vector._y), Math.Abs(vector._z));
    }
}