// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: 3D matrix implementation.
//
//              See spec at http://avalon/medialayer/Specifications/Avalon3D%20API%20Spec.mht
//
// NOTE:
//
// Structs do not have default constructors and all struct variables are initialized to
// zero on construction. For this reason, we cannot simply initialize member variables
// to identity. So we use an auxiliary variable _isNotKnownToBeIdentity. This variable
// will default to false when the struct is initialized, meaning that the matrix is not
// notIdentity (i.e. it is an identity matrix).
//
// All methods that read the _mXX fields on the diagonal (_m11, _m22, _m33, _m44) need
// to be use the IsDistinguishedIdentity property to special case this (which frequently
// turns out to be a nice optimization).

using MS.Internal;

namespace System.Windows.Media.Media3D;

public partial struct Matrix3D
{
    public Matrix3D(double m11, double m12, double m13, double m14,
        double m21, double m22, double m23, double m24,
        double m31, double m32, double m33, double m34,
        double offsetX, double offsetY, double offsetZ, double m44)
    {
        _m11 = m11;
        _m12 = m12;
        _m13 = m13;
        _m14 = m14;
        _m21 = m21;
        _m22 = m22;
        _m23 = m23;
        _m24 = m24;
        _m31 = m31;
        _m32 = m32;
        _m33 = m33;
        _m34 = m34;
        _offsetX = offsetX;
        _offsetY = offsetY;
        _offsetZ = offsetZ;
        _m44 = m44;

        // This is not known to be an identity matrix so we need
        // to change our flag from it's default value.  We use the field
        // in the ctor rather than the property because of CS0188.
        _isNotKnownToBeIdentity = true;
    }


    // Identity
    public static Matrix3D Identity { get; } = CreateIdentity();

    public void SetIdentity()
    {
        this = Identity;
    }

    public bool IsIdentity
    {
        get
        {
            if (IsDistinguishedIdentity) return true;

            // Otherwise check all elements one by one.
            if (_m11 == 1.0 && _m12 == 0.0 && _m13 == 0.0 && _m14 == 0.0 &&
                _m21 == 0.0 && _m22 == 1.0 && _m23 == 0.0 && _m24 == 0.0 &&
                _m31 == 0.0 && _m32 == 0.0 && _m33 == 1.0 && _m34 == 0.0 &&
                _offsetX == 0.0 && _offsetY == 0.0 && _offsetZ == 0.0 && _m44 == 1.0)
            {
                // If matrix is identity, cache this with the IsDistinguishedIdentity flag.
                IsDistinguishedIdentity = true;
                return true;
            }

            return false;
        }
    }


    // Math operations

    public void Prepend(Matrix3D matrix)
    {
        this = matrix * this;
    }

    public void Append(Matrix3D matrix)
    {
        this *= matrix;
    }


    public void Rotate(Quaternion quaternion)
    {
        Point3D center = new();

        this *= CreateRotationMatrix(ref quaternion, ref center);
    }

    public void RotatePrepend(Quaternion quaternion)
    {
        Point3D center = new();

        this = CreateRotationMatrix(ref quaternion, ref center) * this;
    }

    public void RotateAt(Quaternion quaternion, Point3D center)
    {
        this *= CreateRotationMatrix(ref quaternion, ref center);
    }

    public void RotateAtPrepend(Quaternion quaternion, Point3D center)
    {
        this = CreateRotationMatrix(ref quaternion, ref center) * this;
    }


    public void Scale(Vector3D scale)
    {
        if (IsDistinguishedIdentity)
        {
            SetScaleMatrix(ref scale);
        }
        else
        {
            _m11 *= scale.X;
            _m12 *= scale.Y;
            _m13 *= scale.Z;
            _m21 *= scale.X;
            _m22 *= scale.Y;
            _m23 *= scale.Z;
            _m31 *= scale.X;
            _m32 *= scale.Y;
            _m33 *= scale.Z;
            _offsetX *= scale.X;
            _offsetY *= scale.Y;
            _offsetZ *= scale.Z;
        }
    }

    public void ScalePrepend(Vector3D scale)
    {
        if (IsDistinguishedIdentity)
        {
            SetScaleMatrix(ref scale);
        }
        else
        {
            _m11 *= scale.X;
            _m12 *= scale.X;
            _m13 *= scale.X;
            _m14 *= scale.X;
            _m21 *= scale.Y;
            _m22 *= scale.Y;
            _m23 *= scale.Y;
            _m24 *= scale.Y;
            _m31 *= scale.Z;
            _m32 *= scale.Z;
            _m33 *= scale.Z;
            _m34 *= scale.Z;
        }
    }

    public void ScaleAt(Vector3D scale, Point3D center)
    {
        if (IsDistinguishedIdentity)
        {
            SetScaleMatrix(ref scale, ref center);
        }
        else
        {
            var tmp = _m14 * center.X;
            _m11 = tmp + scale.X * (_m11 - tmp);
            tmp = _m14 * center.Y;
            _m12 = tmp + scale.Y * (_m12 - tmp);
            tmp = _m14 * center.Z;
            _m13 = tmp + scale.Z * (_m13 - tmp);

            tmp = _m24 * center.X;
            _m21 = tmp + scale.X * (_m21 - tmp);
            tmp = _m24 * center.Y;
            _m22 = tmp + scale.Y * (_m22 - tmp);
            tmp = _m24 * center.Z;
            _m23 = tmp + scale.Z * (_m23 - tmp);

            tmp = _m34 * center.X;
            _m31 = tmp + scale.X * (_m31 - tmp);
            tmp = _m34 * center.Y;
            _m32 = tmp + scale.Y * (_m32 - tmp);
            tmp = _m34 * center.Z;
            _m33 = tmp + scale.Z * (_m33 - tmp);

            tmp = _m44 * center.X;
            _offsetX = tmp + scale.X * (_offsetX - tmp);
            tmp = _m44 * center.Y;
            _offsetY = tmp + scale.Y * (_offsetY - tmp);
            tmp = _m44 * center.Z;
            _offsetZ = tmp + scale.Z * (_offsetZ - tmp);
        }
    }

    public void ScaleAtPrepend(Vector3D scale, Point3D center)
    {
        if (IsDistinguishedIdentity)
        {
            SetScaleMatrix(ref scale, ref center);
        }
        else
        {
            var csx = center.X - center.X * scale.X;
            var csy = center.Y - center.Y * scale.Y;
            var csz = center.Z - center.Z * scale.Z;

            // We have to set the bottom row first because it depends
            // on values that will change
            _offsetX += _m11 * csx + _m21 * csy + _m31 * csz;
            _offsetY += _m12 * csx + _m22 * csy + _m32 * csz;
            _offsetZ += _m13 * csx + _m23 * csy + _m33 * csz;
            _m44 += _m14 * csx + _m24 * csy + _m34 * csz;

            _m11 *= scale.X;
            _m12 *= scale.X;
            _m13 *= scale.X;
            _m14 *= scale.X;
            _m21 *= scale.Y;
            _m22 *= scale.Y;
            _m23 *= scale.Y;
            _m24 *= scale.Y;
            _m31 *= scale.Z;
            _m32 *= scale.Z;
            _m33 *= scale.Z;
            _m34 *= scale.Z;
        }
    }


    public void Translate(Vector3D offset)
    {
        if (IsDistinguishedIdentity)
        {
            SetTranslationMatrix(ref offset);
        }
        else
        {
            _m11 += _m14 * offset.X;
            _m12 += _m14 * offset.Y;
            _m13 += _m14 * offset.Z;
            _m21 += _m24 * offset.X;
            _m22 += _m24 * offset.Y;
            _m23 += _m24 * offset.Z;
            _m31 += _m34 * offset.X;
            _m32 += _m34 * offset.Y;
            _m33 += _m34 * offset.Z;
            _offsetX += _m44 * offset.X;
            _offsetY += _m44 * offset.Y;
            _offsetZ += _m44 * offset.Z;
        }
    }

    public void TranslatePrepend(Vector3D offset)
    {
        if (IsDistinguishedIdentity)
        {
            SetTranslationMatrix(ref offset);
        }
        else
        {
            _offsetX += _m11 * offset.X + _m21 * offset.Y + _m31 * offset.Z;
            _offsetY += _m12 * offset.X + _m22 * offset.Y + _m32 * offset.Z;
            _offsetZ += _m13 * offset.X + _m23 * offset.Y + _m33 * offset.Z;
            _m44 += _m14 * offset.X + _m24 * offset.Y + _m34 * offset.Z;
        }
    }


    public static Matrix3D operator *(Matrix3D matrix1, Matrix3D matrix2)
    {
        // Check if multiplying by identity.
        if (matrix1.IsDistinguishedIdentity)
            return matrix2;
        if (matrix2.IsDistinguishedIdentity)
            return matrix1;

        // Regular 4x4 matrix multiplication.
        Matrix3D result = new(
            matrix1._m11 * matrix2._m11 + matrix1._m12 * matrix2._m21 +
            matrix1._m13 * matrix2._m31 + matrix1._m14 * matrix2._offsetX,
            matrix1._m11 * matrix2._m12 + matrix1._m12 * matrix2._m22 +
            matrix1._m13 * matrix2._m32 + matrix1._m14 * matrix2._offsetY,
            matrix1._m11 * matrix2._m13 + matrix1._m12 * matrix2._m23 +
            matrix1._m13 * matrix2._m33 + matrix1._m14 * matrix2._offsetZ,
            matrix1._m11 * matrix2._m14 + matrix1._m12 * matrix2._m24 +
            matrix1._m13 * matrix2._m34 + matrix1._m14 * matrix2._m44,
            matrix1._m21 * matrix2._m11 + matrix1._m22 * matrix2._m21 +
            matrix1._m23 * matrix2._m31 + matrix1._m24 * matrix2._offsetX,
            matrix1._m21 * matrix2._m12 + matrix1._m22 * matrix2._m22 +
            matrix1._m23 * matrix2._m32 + matrix1._m24 * matrix2._offsetY,
            matrix1._m21 * matrix2._m13 + matrix1._m22 * matrix2._m23 +
            matrix1._m23 * matrix2._m33 + matrix1._m24 * matrix2._offsetZ,
            matrix1._m21 * matrix2._m14 + matrix1._m22 * matrix2._m24 +
            matrix1._m23 * matrix2._m34 + matrix1._m24 * matrix2._m44,
            matrix1._m31 * matrix2._m11 + matrix1._m32 * matrix2._m21 +
            matrix1._m33 * matrix2._m31 + matrix1._m34 * matrix2._offsetX,
            matrix1._m31 * matrix2._m12 + matrix1._m32 * matrix2._m22 +
            matrix1._m33 * matrix2._m32 + matrix1._m34 * matrix2._offsetY,
            matrix1._m31 * matrix2._m13 + matrix1._m32 * matrix2._m23 +
            matrix1._m33 * matrix2._m33 + matrix1._m34 * matrix2._offsetZ,
            matrix1._m31 * matrix2._m14 + matrix1._m32 * matrix2._m24 +
            matrix1._m33 * matrix2._m34 + matrix1._m34 * matrix2._m44,
            matrix1._offsetX * matrix2._m11 + matrix1._offsetY * matrix2._m21 +
            matrix1._offsetZ * matrix2._m31 + matrix1._m44 * matrix2._offsetX,
            matrix1._offsetX * matrix2._m12 + matrix1._offsetY * matrix2._m22 +
            matrix1._offsetZ * matrix2._m32 + matrix1._m44 * matrix2._offsetY,
            matrix1._offsetX * matrix2._m13 + matrix1._offsetY * matrix2._m23 +
            matrix1._offsetZ * matrix2._m33 + matrix1._m44 * matrix2._offsetZ,
            matrix1._offsetX * matrix2._m14 + matrix1._offsetY * matrix2._m24 +
            matrix1._offsetZ * matrix2._m34 + matrix1._m44 * matrix2._m44);

        return result;
    }

    public static Matrix3D Multiply(Matrix3D matrix1, Matrix3D matrix2)
    {
        return matrix1 * matrix2;
    }


    public Point3D Transform(Point3D point)
    {
        MultiplyPoint(ref point);
        return point;
    }

    public void Transform(Point3D[] points)
    {
        if (points != null)
            for (var i = 0; i < points.Length; i++)
                MultiplyPoint(ref points[i]);
    }

    public Point4D Transform(Point4D point)
    {
        MultiplyPoint(ref point);
        return point;
    }

    public void Transform(Point4D[] points)
    {
        if (points != null)
            for (var i = 0; i < points.Length; i++)
                MultiplyPoint(ref points[i]);
    }

    public Vector3D Transform(Vector3D vector)
    {
        MultiplyVector(ref vector);
        return vector;
    }

    public void Transform(Vector3D[] vectors)
    {
        if (vectors != null)
            for (var i = 0; i < vectors.Length; i++)
                MultiplyVector(ref vectors[i]);
    }


    public bool IsAffine =>
        IsDistinguishedIdentity ||
        (_m14 == 0.0 && _m24 == 0.0 && _m34 == 0.0 && _m44 == 1.0);


    public double Determinant
    {
        get
        {
            if (IsDistinguishedIdentity)
                return 1.0;
            if (IsAffine)
                return GetNormalizedAffineDeterminant();

            // NOTE: The beginning of this code is duplicated between
            //       the Invert method and the Determinant property.

            // compute all six 2x2 determinants of 2nd two columns
            var y01 = _m13 * _m24 - _m23 * _m14;
            var y02 = _m13 * _m34 - _m33 * _m14;
            var y03 = _m13 * _m44 - _offsetZ * _m14;
            var y12 = _m23 * _m34 - _m33 * _m24;
            var y13 = _m23 * _m44 - _offsetZ * _m24;
            var y23 = _m33 * _m44 - _offsetZ * _m34;

            // Compute 3x3 cofactors for 1st the column
            var z30 = _m22 * y02 - _m32 * y01 - _m12 * y12;
            var z20 = _m12 * y13 - _m22 * y03 + _offsetY * y01;
            var z10 = _m32 * y03 - _offsetY * y02 - _m12 * y23;
            var z00 = _m22 * y23 - _m32 * y13 + _offsetY * y12;

            return _offsetX * z30 + _m31 * z20 + _m21 * z10 + _m11 * z00;
        }
    }

    public bool HasInverse => !DoubleUtil.IsZero(Determinant);

    public void Invert()
    {
        if (!InvertCore()) throw new InvalidOperationException(SR.Format(SR.Matrix3D_NotInvertible, null));
    }


    public double M11
    {
        get
        {
            if (IsDistinguishedIdentity) return 1.0;

            return _m11;
        }
        set
        {
            if (IsDistinguishedIdentity)
            {
                this = Identity;
                IsDistinguishedIdentity = false;
            }

            _m11 = value;
        }
    }

    public double M12
    {
        get => _m12;
        set
        {
            if (IsDistinguishedIdentity)
            {
                this = Identity;
                IsDistinguishedIdentity = false;
            }

            _m12 = value;
        }
    }

    public double M13
    {
        get => _m13;
        set
        {
            if (IsDistinguishedIdentity)
            {
                this = Identity;
                IsDistinguishedIdentity = false;
            }

            _m13 = value;
        }
    }

    public double M14
    {
        get => _m14;
        set
        {
            if (IsDistinguishedIdentity)
            {
                this = Identity;
                IsDistinguishedIdentity = false;
            }

            _m14 = value;
        }
    }


    public double M21
    {
        get => _m21;
        set
        {
            if (IsDistinguishedIdentity)
            {
                this = Identity;
                IsDistinguishedIdentity = false;
            }

            _m21 = value;
        }
    }

    public double M22
    {
        get
        {
            if (IsDistinguishedIdentity) return 1.0;

            return _m22;
        }
        set
        {
            if (IsDistinguishedIdentity)
            {
                this = Identity;
                IsDistinguishedIdentity = false;
            }

            _m22 = value;
        }
    }

    public double M23
    {
        get => _m23;
        set
        {
            if (IsDistinguishedIdentity)
            {
                this = Identity;
                IsDistinguishedIdentity = false;
            }

            _m23 = value;
        }
    }

    public double M24
    {
        get => _m24;
        set
        {
            if (IsDistinguishedIdentity)
            {
                this = Identity;
                IsDistinguishedIdentity = false;
            }

            _m24 = value;
        }
    }


    public double M31
    {
        get => _m31;
        set
        {
            if (IsDistinguishedIdentity)
            {
                this = Identity;
                IsDistinguishedIdentity = false;
            }

            _m31 = value;
        }
    }

    public double M32
    {
        get => _m32;
        set
        {
            if (IsDistinguishedIdentity)
            {
                this = Identity;
                IsDistinguishedIdentity = false;
            }

            _m32 = value;
        }
    }

    public double M33
    {
        get
        {
            if (IsDistinguishedIdentity) return 1.0;

            return _m33;
        }
        set
        {
            if (IsDistinguishedIdentity)
            {
                this = Identity;
                IsDistinguishedIdentity = false;
            }

            _m33 = value;
        }
    }

    public double M34
    {
        get => _m34;
        set
        {
            if (IsDistinguishedIdentity)
            {
                this = Identity;
                IsDistinguishedIdentity = false;
            }

            _m34 = value;
        }
    }


    public double OffsetX
    {
        get => _offsetX;
        set
        {
            if (IsDistinguishedIdentity)
            {
                this = Identity;
                IsDistinguishedIdentity = false;
            }

            _offsetX = value;
        }
    }

    public double OffsetY
    {
        get => _offsetY;
        set
        {
            if (IsDistinguishedIdentity)
            {
                this = Identity;
                IsDistinguishedIdentity = false;
            }

            _offsetY = value;
        }
    }

    public double OffsetZ
    {
        get => _offsetZ;
        set
        {
            if (IsDistinguishedIdentity)
            {
                this = Identity;
                IsDistinguishedIdentity = false;
            }

            _offsetZ = value;
        }
    }


    public double M44
    {
        get
        {
            if (IsDistinguishedIdentity) return 1.0;

            return _m44;
        }
        set
        {
            if (IsDistinguishedIdentity)
            {
                this = Identity;
                IsDistinguishedIdentity = false;
            }

            _m44 = value;
        }
    }


    internal void SetScaleMatrix(ref Vector3D scale)
    {
        Debug.Assert(IsDistinguishedIdentity);

        _m11 = scale.X;
        _m22 = scale.Y;
        _m33 = scale.Z;
        _m44 = 1.0;

        IsDistinguishedIdentity = false;
    }

    internal void SetScaleMatrix(ref Vector3D scale, ref Point3D center)
    {
        Debug.Assert(IsDistinguishedIdentity);

        _m11 = scale.X;
        _m22 = scale.Y;
        _m33 = scale.Z;
        _m44 = 1.0;

        _offsetX = center.X - center.X * scale.X;
        _offsetY = center.Y - center.Y * scale.Y;
        _offsetZ = center.Z - center.Z * scale.Z;

        IsDistinguishedIdentity = false;
    }

    internal void SetTranslationMatrix(ref Vector3D offset)
    {
        Debug.Assert(IsDistinguishedIdentity);

        _m11 = _m22 = _m33 = _m44 = 1.0;

        _offsetX = offset.X;
        _offsetY = offset.Y;
        _offsetZ = offset.Z;

        IsDistinguishedIdentity = false;
    }

    //  Creates a rotation matrix given a quaternion and center.
    //
    //  Quaternion and center are passed by reference for performance
    //  only and are not modified.
    //
    internal static Matrix3D CreateRotationMatrix(ref Quaternion quaternion, ref Point3D center)
    {
        var matrix = Identity;
        matrix.IsDistinguishedIdentity = false; // Will be using direct member access
        double wx, wy, wz, xx, yy, yz, xy, xz, zz, x2, y2, z2;

        x2 = quaternion.X + quaternion.X;
        y2 = quaternion.Y + quaternion.Y;
        z2 = quaternion.Z + quaternion.Z;
        xx = quaternion.X * x2;
        xy = quaternion.X * y2;
        xz = quaternion.X * z2;
        yy = quaternion.Y * y2;
        yz = quaternion.Y * z2;
        zz = quaternion.Z * z2;
        wx = quaternion.W * x2;
        wy = quaternion.W * y2;
        wz = quaternion.W * z2;

        matrix._m11 = 1.0 - (yy + zz);
        matrix._m12 = xy + wz;
        matrix._m13 = xz - wy;
        matrix._m21 = xy - wz;
        matrix._m22 = 1.0 - (xx + zz);
        matrix._m23 = yz + wx;
        matrix._m31 = xz + wy;
        matrix._m32 = yz - wx;
        matrix._m33 = 1.0 - (xx + yy);

        if (center.X != 0 || center.Y != 0 || center.Z != 0)
        {
            matrix._offsetX = -center.X * matrix._m11 - center.Y * matrix._m21 - center.Z * matrix._m31 + center.X;
            matrix._offsetY = -center.X * matrix._m12 - center.Y * matrix._m22 - center.Z * matrix._m32 + center.Y;
            matrix._offsetZ = -center.X * matrix._m13 - center.Y * matrix._m23 - center.Z * matrix._m33 + center.Z;
        }

        return matrix;
    }

    //  Multiplies the given Point3D by this matrix, projecting the
    //  result back into the W=1 plane.
    //
    //  The point is modified in place for performance.
    //
    internal void MultiplyPoint(ref Point3D point)
    {
        if (IsDistinguishedIdentity)
            return;

        var x = point.X;
        var y = point.Y;
        var z = point.Z;

        point.X = x * _m11 + y * _m21 + z * _m31 + _offsetX;
        point.Y = x * _m12 + y * _m22 + z * _m32 + _offsetY;
        point.Z = x * _m13 + y * _m23 + z * _m33 + _offsetZ;

        if (!IsAffine)
        {
            var w = x * _m14 + y * _m24 + z * _m34 + _m44;

            point.X /= w;
            point.Y /= w;
            point.Z /= w;
        }
    }

    //  Multiplies the given Point4D by this matrix.
    //
    //  The point is modified in place for performance.
    //
    internal void MultiplyPoint(ref Point4D point)
    {
        if (IsDistinguishedIdentity)
            return;

        var x = point.X;
        var y = point.Y;
        var z = point.Z;
        var w = point.W;

        point.X = x * _m11 + y * _m21 + z * _m31 + w * _offsetX;
        point.Y = x * _m12 + y * _m22 + z * _m32 + w * _offsetY;
        point.Z = x * _m13 + y * _m23 + z * _m33 + w * _offsetZ;
        point.W = x * _m14 + y * _m24 + z * _m34 + w * _m44;
    }

    //  Multiplies the given Vector3D by this matrix.
    //
    //  The vector is modified in place for performance.
    //
    internal void MultiplyVector(ref Vector3D vector)
    {
        if (IsDistinguishedIdentity)
            return;

        var x = vector.X;
        var y = vector.Y;
        var z = vector.Z;

        // Do not apply _offset to vectors.
        vector.X = x * _m11 + y * _m21 + z * _m31;
        vector.Y = x * _m12 + y * _m22 + z * _m32;
        vector.Z = x * _m13 + y * _m23 + z * _m33;
    }

    //  Computes the determinant of the matrix assuming that it's
    //  fourth column is 0,0,0,1 and it isn't identity
    internal double GetNormalizedAffineDeterminant()
    {
        Debug.Assert(!IsDistinguishedIdentity);
        Debug.Assert(IsAffine);

        // NOTE: The beginning of this code is duplicated between
        //       GetNormalizedAffineDeterminant() and NormalizedAffineInvert()

        var z20 = _m12 * _m23 - _m22 * _m13;
        var z10 = _m32 * _m13 - _m12 * _m33;
        var z00 = _m22 * _m33 - _m32 * _m23;

        return _m31 * z20 + _m21 * z10 + _m11 * z00;
    }

    // Assuming this matrix has fourth column of 0,0,0,1 and isn't identity this function:
    // Returns false if HasInverse is false, otherwise inverts the matrix.
    internal bool NormalizedAffineInvert()
    {
        Debug.Assert(!IsDistinguishedIdentity);
        Debug.Assert(IsAffine);

        // NOTE: The beginning of this code is duplicated between
        //       GetNormalizedAffineDeterminant() and NormalizedAffineInvert()

        var z20 = _m12 * _m23 - _m22 * _m13;
        var z10 = _m32 * _m13 - _m12 * _m33;
        var z00 = _m22 * _m33 - _m32 * _m23;
        var det = _m31 * z20 + _m21 * z10 + _m11 * z00;

        // Fancy logic here avoids using equality with possible nan values.
        Debug.Assert(!(det < Determinant || det > Determinant),
            "Matrix3D.Inverse: Determinant property does not match value computed in Inverse.");

        if (DoubleUtil.IsZero(det)) return false;

        // Compute 3x3 non-zero cofactors for the 2nd column
        var z21 = _m21 * _m13 - _m11 * _m23;
        var z11 = _m11 * _m33 - _m31 * _m13;
        var z01 = _m31 * _m23 - _m21 * _m33;

        // Compute all six 2x2 determinants of 1st two columns
        var y01 = _m11 * _m22 - _m21 * _m12;
        var y02 = _m11 * _m32 - _m31 * _m12;
        var y03 = _m11 * _offsetY - _offsetX * _m12;
        var y12 = _m21 * _m32 - _m31 * _m22;
        var y13 = _m21 * _offsetY - _offsetX * _m22;
        var y23 = _m31 * _offsetY - _offsetX * _m32;

        // Compute all non-zero and non-one 3x3 cofactors for 2nd
        // two columns
        var z23 = _m23 * y03 - _offsetZ * y01 - _m13 * y13;
        var z13 = _m13 * y23 - _m33 * y03 + _offsetZ * y02;
        var z03 = _m33 * y13 - _offsetZ * y12 - _m23 * y23;
        var z22 = y01;
        var z12 = -y02;
        var z02 = y12;

        var rcp = 1.0 / det;

        // Multiply all 3x3 cofactors by reciprocal & transpose
        _m11 = z00 * rcp;
        _m12 = z10 * rcp;
        _m13 = z20 * rcp;

        _m21 = z01 * rcp;
        _m22 = z11 * rcp;
        _m23 = z21 * rcp;

        _m31 = z02 * rcp;
        _m32 = z12 * rcp;
        _m33 = z22 * rcp;

        _offsetX = z03 * rcp;
        _offsetY = z13 * rcp;
        _offsetZ = z23 * rcp;

        return true;
    }

    // RETURNS true if has inverse & invert was done.  Otherwise returns false & leaves matrix unchanged.
    internal bool InvertCore()
    {
        if (IsDistinguishedIdentity)
            return true;

        if (IsAffine) return NormalizedAffineInvert();

        // NOTE: The beginning of this code is duplicated between
        //       the Invert method and the Determinant property.

        // compute all six 2x2 determinants of 2nd two columns
        var y01 = _m13 * _m24 - _m23 * _m14;
        var y02 = _m13 * _m34 - _m33 * _m14;
        var y03 = _m13 * _m44 - _offsetZ * _m14;
        var y12 = _m23 * _m34 - _m33 * _m24;
        var y13 = _m23 * _m44 - _offsetZ * _m24;
        var y23 = _m33 * _m44 - _offsetZ * _m34;

        // Compute 3x3 cofactors for 1st the column
        var z30 = _m22 * y02 - _m32 * y01 - _m12 * y12;
        var z20 = _m12 * y13 - _m22 * y03 + _offsetY * y01;
        var z10 = _m32 * y03 - _offsetY * y02 - _m12 * y23;
        var z00 = _m22 * y23 - _m32 * y13 + _offsetY * y12;

        // Compute 4x4 determinant
        var det = _offsetX * z30 + _m31 * z20 + _m21 * z10 + _m11 * z00;

        // If Determinant is computed using a different method then Inverse can throw
        // NotInvertable when HasInverse is true.  (Windows OS #901174)
        //
        // The strange logic below is equivalent to "det == Determinant", but NaN safe.
        Debug.Assert(!(det < Determinant || det > Determinant),
            "Matrix3D.Inverse: Determinant property does not match value computed in Inverse.");

        if (DoubleUtil.IsZero(det)) return false;

        // Compute 3x3 cofactors for the 2nd column
        var z31 = _m11 * y12 - _m21 * y02 + _m31 * y01;
        var z21 = _m21 * y03 - _offsetX * y01 - _m11 * y13;
        var z11 = _m11 * y23 - _m31 * y03 + _offsetX * y02;
        var z01 = _m31 * y13 - _offsetX * y12 - _m21 * y23;

        // Compute all six 2x2 determinants of 1st two columns
        y01 = _m11 * _m22 - _m21 * _m12;
        y02 = _m11 * _m32 - _m31 * _m12;
        y03 = _m11 * _offsetY - _offsetX * _m12;
        y12 = _m21 * _m32 - _m31 * _m22;
        y13 = _m21 * _offsetY - _offsetX * _m22;
        y23 = _m31 * _offsetY - _offsetX * _m32;

        // Compute all 3x3 cofactors for 2nd two columns
        var z33 = _m13 * y12 - _m23 * y02 + _m33 * y01;
        var z23 = _m23 * y03 - _offsetZ * y01 - _m13 * y13;
        var z13 = _m13 * y23 - _m33 * y03 + _offsetZ * y02;
        var z03 = _m33 * y13 - _offsetZ * y12 - _m23 * y23;
        var z32 = _m24 * y02 - _m34 * y01 - _m14 * y12;
        var z22 = _m14 * y13 - _m24 * y03 + _m44 * y01;
        var z12 = _m34 * y03 - _m44 * y02 - _m14 * y23;
        var z02 = _m24 * y23 - _m34 * y13 + _m44 * y12;

        var rcp = 1.0 / det;

        // Multiply all 3x3 cofactors by reciprocal & transpose
        _m11 = z00 * rcp;
        _m12 = z10 * rcp;
        _m13 = z20 * rcp;
        _m14 = z30 * rcp;

        _m21 = z01 * rcp;
        _m22 = z11 * rcp;
        _m23 = z21 * rcp;
        _m24 = z31 * rcp;

        _m31 = z02 * rcp;
        _m32 = z12 * rcp;
        _m33 = z22 * rcp;
        _m34 = z32 * rcp;

        _offsetX = z03 * rcp;
        _offsetY = z13 * rcp;
        _offsetZ = z23 * rcp;
        _m44 = z33 * rcp;

        return true;
    }


    private static Matrix3D CreateIdentity()
    {
        // Don't call this function, use s_identity.
        Matrix3D matrix = new(1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1)
        {
            IsDistinguishedIdentity = true
        };
        return matrix;
    }


    // Returns true if this matrix is guaranteed to be the identity matrix.
    // This is true when a new matrix has been created or after the Identity
    // has already been computed.
    //
    // NOTE: In the case of a new matrix, the _m* fields on the diagonal
    // will be uninitialized.  You should either use the properties which interpret
    // this state and return 1.0 or you can frequently early exit with a known
    // value for the identity matrix.
    //
    // NOTE: This property being false does not mean that the matrix is
    // not the identity matrix, it means that we do not know for certain if
    // it is the identity matrix.  Use the Identity property if you need to
    // know if the matrix is the identity matrix.  (The result will be cached
    // and this property will start returning true.)
    //
    private bool IsDistinguishedIdentity
    {
        get
        {
            Debug.Assert(
                _isNotKnownToBeIdentity
                || (
                    (_m11 == 0.0 || _m11 == 1.0) && _m12 == 0.0 && _m13 == 0.0 && _m14 == 0.0 &&
                    _m21 == 0.0 && (_m22 == 0.0 || _m22 == 1.0) && _m23 == 0.0 && _m24 == 0.0 &&
                    _m31 == 0.0 && _m32 == 0.0 && (_m33 == 0.0 || _m33 == 1.0) && _m34 == 0.0 &&
                    _offsetX == 0.0 && _offsetY == 0.0 && _offsetZ == 0.0 && (_m44 == 0.0 || _m44 == 1.0)),
                "Matrix3D.IsDistinguishedIdentity - _isNotKnownToBeIdentity flag is inconsistent with matrix state.");

            return !_isNotKnownToBeIdentity;
        }

        set
        {
            _isNotKnownToBeIdentity = !value;

            // This not only verifies we got the inversion right, but we also hit the
            // the assert above which verifies the value matches the state of the matrix.
            Debug.Assert(IsDistinguishedIdentity == value,
                "Matrix3D.IsDistinguishedIdentity - Error detected setting IsDistinguishedIdentity.");
        }
    }


    private double _m11;
    private double _m12;
    private double _m13;
    private double _m14;

    private double _m21;
    private double _m22;
    private double _m23;
    private double _m24;

    private double _m31;
    private double _m32;
    private double _m33;
    private double _m34;

    private double _offsetX;
    private double _offsetY;
    private double _offsetZ;

    private double _m44;

    // Internal matrix representation
    private bool _isNotKnownToBeIdentity;

    // NOTE: The ctor used to create this identity sets the
    //       _isNotKnownToBeIdentity flag to true (i.e., s_identity
    //       is assumed not to be the identity by methods which
    //       early exit on the identity matrix.)
    //
    //       For performance you should only use s_identity to
    //       initialize a matrix before writing new values.  If
    //       you actually want an identity matrix you should use
    //       "new Matrix3D()" which takes advantage of the various
    //       opitimizations in the identity case.
    //

    // The hash code for a matrix is the xor of its element's hashes.
    // Since the identity matrix has 4 1's and 12 0's its hash is 0.
    private const int c_identityHashCode = 0;
}