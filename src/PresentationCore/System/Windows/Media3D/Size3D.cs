// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Media.Media3D;

public partial struct Size3D
{
    public Size3D(double x, double y, double z)
    {
        if (x < 0 || y < 0 || z < 0) throw new ArgumentException(SR.Size3D_DimensionCannotBeNegative);


        _x = x;
        _y = y;
        _z = z;
    }


    public static Size3D Empty { get; } = CreateEmptySize3D();


    public bool IsEmpty => _x < 0;

    public double X
    {
        get => _x;
        set
        {
            if (IsEmpty) throw new InvalidOperationException(SR.Size3D_CannotModifyEmptySize);

            if (value < 0) throw new ArgumentException(SR.Size3D_DimensionCannotBeNegative);

            _x = value;
        }
    }

    public double Y
    {
        get => _y;
        set
        {
            if (IsEmpty) throw new InvalidOperationException(SR.Size3D_CannotModifyEmptySize);

            if (value < 0) throw new ArgumentException(SR.Size3D_DimensionCannotBeNegative);

            _y = value;
        }
    }


    public double Z
    {
        get => _z;
        set
        {
            if (IsEmpty) throw new InvalidOperationException(SR.Size3D_CannotModifyEmptySize);

            if (value < 0) throw new ArgumentException(SR.Size3D_DimensionCannotBeNegative);

            _z = value;
        }
    }


    public static explicit operator Vector3D(Size3D size)
    {
        return new Vector3D(size._x, size._y, size._z);
    }

    public static explicit operator Point3D(Size3D size)
    {
        return new Point3D(size._x, size._y, size._z);
    }


    private static Size3D CreateEmptySize3D()
    {
        Size3D empty = new()
        {
            // Can't use setters because they throw on negative values
            _x = double.NegativeInfinity,
            _y = double.NegativeInfinity,
            _z = double.NegativeInfinity
        };
        return empty;
    }
}