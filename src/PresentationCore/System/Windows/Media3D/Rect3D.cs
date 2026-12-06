// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Media.Media3D;

public partial struct Rect3D : IFormattable
{
    public Rect3D(Point3D location, Size3D size)
    {
        if (size.IsEmpty)
        {
            this = Empty;
        }
        else
        {
            _x = location._x;
            _y = location._y;
            _z = location._z;
            _sizeX = size._x;
            _sizeY = size._y;
            _sizeZ = size._z;
        }

        Debug.Assert(size.IsEmpty == IsEmpty);
    }

    public Rect3D(double x, double y, double z, double sizeX, double sizeY, double sizeZ)
    {
        if (sizeX < 0 || sizeY < 0 || sizeZ < 0) throw new ArgumentException(SR.Size3D_DimensionCannotBeNegative);

        _x = x;
        _y = y;
        _z = z;
        _sizeX = sizeX;
        _sizeY = sizeY;
        _sizeZ = sizeZ;
    }

    internal Rect3D(Point3D point1, Point3D point2)
    {
        _x = Math.Min(point1._x, point2._x);
        _y = Math.Min(point1._y, point2._y);
        _z = Math.Min(point1._z, point2._z);
        _sizeX = Math.Max(point1._x, point2._x) - _x;
        _sizeY = Math.Max(point1._y, point2._y) - _y;
        _sizeZ = Math.Max(point1._z, point2._z) - _z;
    }

    internal Rect3D(Point3D point, Vector3D vector) : this(point, point + vector)
    {
    }


    public static Rect3D Empty { get; } = CreateEmptyRect3D();

    public bool IsEmpty => _sizeX < 0;

    public Point3D Location
    {
        get => new(_x, _y, _z);
        set
        {
            if (IsEmpty) throw new InvalidOperationException(SR.Rect3D_CannotModifyEmptyRect);

            _x = value._x;
            _y = value._y;
            _z = value._z;
        }
    }

    public Size3D Size
    {
        get
        {
            if (IsEmpty)
                return Size3D.Empty;
            return new Size3D(_sizeX, _sizeY, _sizeZ);
        }
        set
        {
            if (value.IsEmpty)
            {
                this = Empty;
            }
            else
            {
                if (IsEmpty) throw new InvalidOperationException(SR.Rect3D_CannotModifyEmptyRect);

                _sizeX = value._x;
                _sizeY = value._y;
                _sizeZ = value._z;
            }
        }
    }

    public double SizeX
    {
        get => _sizeX;
        set
        {
            if (IsEmpty) throw new InvalidOperationException(SR.Rect3D_CannotModifyEmptyRect);

            if (value < 0) throw new ArgumentException(SR.Size3D_DimensionCannotBeNegative);

            _sizeX = value;
        }
    }

    public double SizeY
    {
        get => _sizeY;
        set
        {
            if (IsEmpty) throw new InvalidOperationException(SR.Rect3D_CannotModifyEmptyRect);

            if (value < 0) throw new ArgumentException(SR.Size3D_DimensionCannotBeNegative);

            _sizeY = value;
        }
    }

    public double SizeZ
    {
        get => _sizeZ;
        set
        {
            if (IsEmpty) throw new InvalidOperationException(SR.Rect3D_CannotModifyEmptyRect);

            if (value < 0) throw new ArgumentException(SR.Size3D_DimensionCannotBeNegative);

            _sizeZ = value;
        }
    }

    public double X
    {
        get => _x;
        set
        {
            if (IsEmpty) throw new InvalidOperationException(SR.Rect3D_CannotModifyEmptyRect);

            _x = value;
        }
    }

    public double Y
    {
        get => _y;
        set
        {
            if (IsEmpty) throw new InvalidOperationException(SR.Rect3D_CannotModifyEmptyRect);

            _y = value;
        }
    }

    public double Z
    {
        get => _z;
        set
        {
            if (IsEmpty) throw new InvalidOperationException(SR.Rect3D_CannotModifyEmptyRect);

            _z = value;
        }
    }


    public bool Contains(Point3D point)
    {
        return Contains(point._x, point._y, point._z);
    }

    public bool Contains(double x, double y, double z)
    {
        if (IsEmpty) return false;

        return ContainsInternal(x, y, z);
    }

    public bool Contains(Rect3D rect)
    {
        if (IsEmpty || rect.IsEmpty) return false;

        return _x <= rect._x &&
               _y <= rect._y &&
               _z <= rect._z &&
               _x + _sizeX >= rect._x + rect._sizeX &&
               _y + _sizeY >= rect._y + rect._sizeY &&
               _z + _sizeZ >= rect._z + rect._sizeZ;
    }

    public bool IntersectsWith(Rect3D rect)
    {
        if (IsEmpty || rect.IsEmpty) return false;

        return rect._x <= _x + _sizeX &&
               rect._x + rect._sizeX >= _x &&
               rect._y <= _y + _sizeY &&
               rect._y + rect._sizeY >= _y &&
               rect._z <= _z + _sizeZ &&
               rect._z + rect._sizeZ >= _z;
    }

    public void Intersect(Rect3D rect)
    {
        if (IsEmpty || rect.IsEmpty || !IntersectsWith(rect))
        {
            this = Empty;
        }
        else
        {
            var x = Math.Max(_x, rect._x);
            var y = Math.Max(_y, rect._y);
            var z = Math.Max(_z, rect._z);
            _sizeX = Math.Min(_x + _sizeX, rect._x + rect._sizeX) - x;
            _sizeY = Math.Min(_y + _sizeY, rect._y + rect._sizeY) - y;
            _sizeZ = Math.Min(_z + _sizeZ, rect._z + rect._sizeZ) - z;

            _x = x;
            _y = y;
            _z = z;
        }
    }

    public static Rect3D Intersect(Rect3D rect1, Rect3D rect2)
    {
        rect1.Intersect(rect2);
        return rect1;
    }

    public void Union(Rect3D rect)
    {
        if (IsEmpty)
        {
            this = rect;
        }
        else if (!rect.IsEmpty)
        {
            var x = Math.Min(_x, rect._x);
            var y = Math.Min(_y, rect._y);
            var z = Math.Min(_z, rect._z);
            _sizeX = Math.Max(_x + _sizeX, rect._x + rect._sizeX) - x;
            _sizeY = Math.Max(_y + _sizeY, rect._y + rect._sizeY) - y;
            _sizeZ = Math.Max(_z + _sizeZ, rect._z + rect._sizeZ) - z;
            _x = x;
            _y = y;
            _z = z;
        }
    }

    public static Rect3D Union(Rect3D rect1, Rect3D rect2)
    {
        rect1.Union(rect2);
        return rect1;
    }

    public void Union(Point3D point)
    {
        Union(new Rect3D(point, point));
    }

    public static Rect3D Union(Rect3D rect, Point3D point)
    {
        rect.Union(new Rect3D(point, point));
        return rect;
    }

    public void Offset(Vector3D offsetVector)
    {
        Offset(offsetVector._x, offsetVector._y, offsetVector._z);
    }

    public void Offset(double offsetX, double offsetY, double offsetZ)
    {
        if (IsEmpty) throw new InvalidOperationException(SR.Rect3D_CannotCallMethod);

        _x += offsetX;
        _y += offsetY;
        _z += offsetZ;
    }

    public static Rect3D Offset(Rect3D rect, Vector3D offsetVector)
    {
        rect.Offset(offsetVector._x, offsetVector._y, offsetVector._z);
        return rect;
    }

    public static Rect3D Offset(Rect3D rect, double offsetX, double offsetY, double offsetZ)
    {
        rect.Offset(offsetX, offsetY, offsetZ);
        return rect;
    }


    internal static readonly Rect3D Infinite = CreateInfiniteRect3D();


    private bool ContainsInternal(double x, double y, double z)
    {
        // We include points on the edge as "contained"
        return x >= _x && x <= _x + _sizeX &&
               y >= _y && y <= _y + _sizeY &&
               z >= _z && z <= _z + _sizeZ;
    }

    private static Rect3D CreateEmptyRect3D()
    {
        Rect3D empty = new()
        {
            _x = double.PositiveInfinity,
            _y = double.PositiveInfinity,
            _z = double.PositiveInfinity,
            // Can't use setters because they throw on negative values
            _sizeX = double.NegativeInfinity,
            _sizeY = double.NegativeInfinity,
            _sizeZ = double.NegativeInfinity
        };
        return empty;
    }

    private static Rect3D CreateInfiniteRect3D()
    {
        // Robustness with infinities
        //
        //   Once the issue with Rect robustness with infinities is addressed we
        //   should change the values below to make this rectangle truely extend
        //   from -Infinite to +Infinity.
        //
        //   Until then we use a Rect from -float.MaxValue to +float.MaxValue.
        //   Because this rect is used only as a conservative bounding box for
        //   ScreenSpaceLines3D this span should be sufficient for the following
        //   reasons:
        //
        //     1.  Our meshes and transforms are reprensented in single precision
        //         at render time.  If it's not in this range it will not be
        //         rendered.
        //
        //     2.  SSLines3Ds are constructed as simple quads at render time.
        //         We will hit the guard band on the GPU at a limit far less than
        //         +/- float.MaxValue.
        //
        //     3.  We do our managed math in double precision so this still
        //         leaves us ample space to account for transforms, etc.
        //

        Rect3D infinite = new()
        {
            _x = -float.MaxValue,
            _y = -float.MaxValue,
            _z = -float.MaxValue,
            _sizeX = float.MaxValue * 2.0,
            _sizeY = float.MaxValue * 2.0,
            _sizeZ = float.MaxValue * 2.0
        };
        return infinite;
    }
}