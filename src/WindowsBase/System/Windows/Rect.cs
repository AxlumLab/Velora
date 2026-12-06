// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Media;
using MS.Internal;

namespace System.Windows;

public partial struct Rect
{
    public Rect(Point location,
        Size size)
    {
        if (size.IsEmpty)
        {
            this = Empty;
        }
        else
        {
            _x = location._x;
            _y = location._y;
            _width = size._width;
            _height = size._height;
        }
    }

    public Rect(double x,
        double y,
        double width,
        double height)
    {
        if (width < 0 || height < 0) throw new ArgumentException(SR.Size_WidthAndHeightCannotBeNegative);

        _x = x;
        _y = y;
        _width = width;
        _height = height;
    }

    public Rect(Point point1,
        Point point2)
    {
        _x = Math.Min(point1._x, point2._x);
        _y = Math.Min(point1._y, point2._y);

        //  Max with 0 to prevent double weirdness from causing us to be (-epsilon..0)
        _width = Math.Max(Math.Max(point1._x, point2._x) - _x, 0);
        _height = Math.Max(Math.Max(point1._y, point2._y) - _y, 0);
    }

    public Rect(Point point,
        Vector vector) : this(point, point + vector)
    {
    }

    public Rect(Size size)
    {
        if (size.IsEmpty)
        {
            this = Empty;
        }
        else
        {
            _x = _y = 0;
            _width = size.Width;
            _height = size.Height;
        }
    }


    public static Rect Empty { get; } = CreateEmptyRect();


    public bool IsEmpty
    {
        get
        {
            // The funny width and height tests are to handle NaNs
            Debug.Assert((!(_width < 0) && !(_height < 0)) || this == Empty);

            return _width < 0;
        }
    }

    public Point Location
    {
        get => new(_x, _y);
        set
        {
            if (IsEmpty) throw new InvalidOperationException(SR.Rect_CannotModifyEmptyRect);

            _x = value._x;
            _y = value._y;
        }
    }

    public Size Size
    {
        get
        {
            if (IsEmpty)
                return Size.Empty;
            return new Size(_width, _height);
        }
        set
        {
            if (value.IsEmpty)
            {
                this = Empty;
            }
            else
            {
                if (IsEmpty) throw new InvalidOperationException(SR.Rect_CannotModifyEmptyRect);

                _width = value._width;
                _height = value._height;
            }
        }
    }

    public double X
    {
        get => _x;
        set
        {
            if (IsEmpty) throw new InvalidOperationException(SR.Rect_CannotModifyEmptyRect);

            _x = value;
        }
    }

    public double Y
    {
        get => _y;
        set
        {
            if (IsEmpty) throw new InvalidOperationException(SR.Rect_CannotModifyEmptyRect);

            _y = value;
        }
    }

    public double Width
    {
        get => _width;
        set
        {
            if (IsEmpty) throw new InvalidOperationException(SR.Rect_CannotModifyEmptyRect);

            if (value < 0) throw new ArgumentException(SR.Size_WidthCannotBeNegative);

            _width = value;
        }
    }

    public double Height
    {
        get => _height;
        set
        {
            if (IsEmpty) throw new InvalidOperationException(SR.Rect_CannotModifyEmptyRect);

            if (value < 0) throw new ArgumentException(SR.Size_HeightCannotBeNegative);

            _height = value;
        }
    }

    public double Left => _x;

    public double Top => _y;

    public double Right
    {
        get
        {
            if (IsEmpty) return double.NegativeInfinity;

            return _x + _width;
        }
    }

    public double Bottom
    {
        get
        {
            if (IsEmpty) return double.NegativeInfinity;

            return _y + _height;
        }
    }

    public Point TopLeft => new(Left, Top);

    public Point TopRight => new(Right, Top);

    public Point BottomLeft => new(Left, Bottom);

    public Point BottomRight => new(Right, Bottom);


    public bool Contains(Point point)
    {
        return Contains(point._x, point._y);
    }

    public bool Contains(double x, double y)
    {
        if (IsEmpty) return false;

        return ContainsInternal(x, y);
    }

    public bool Contains(Rect rect)
    {
        if (IsEmpty || rect.IsEmpty) return false;

        return _x <= rect._x &&
               _y <= rect._y &&
               _x + _width >= rect._x + rect._width &&
               _y + _height >= rect._y + rect._height;
    }

    public bool IntersectsWith(Rect rect)
    {
        if (IsEmpty || rect.IsEmpty) return false;

        return rect.Left <= Right &&
               rect.Right >= Left &&
               rect.Top <= Bottom &&
               rect.Bottom >= Top;
    }

    public void Intersect(Rect rect)
    {
        if (!IntersectsWith(rect))
        {
            this = Empty;
        }
        else
        {
            var left = Math.Max(Left, rect.Left);
            var top = Math.Max(Top, rect.Top);

            //  Max with 0 to prevent double weirdness from causing us to be (-epsilon..0)
            _width = Math.Max(Math.Min(Right, rect.Right) - left, 0);
            _height = Math.Max(Math.Min(Bottom, rect.Bottom) - top, 0);

            _x = left;
            _y = top;
        }
    }

    public static Rect Intersect(Rect rect1, Rect rect2)
    {
        rect1.Intersect(rect2);
        return rect1;
    }

    public void Union(Rect rect)
    {
        if (IsEmpty)
        {
            this = rect;
        }
        else if (!rect.IsEmpty)
        {
            var left = Math.Min(Left, rect.Left);
            var top = Math.Min(Top, rect.Top);


            // We need this check so that the math does not result in NaN
            if (rect.Width == double.PositiveInfinity || Width == double.PositiveInfinity)
            {
                _width = double.PositiveInfinity;
            }
            else
            {
                //  Max with 0 to prevent double weirdness from causing us to be (-epsilon..0)                    
                var maxRight = Math.Max(Right, rect.Right);
                _width = Math.Max(maxRight - left, 0);
            }

            // We need this check so that the math does not result in NaN
            if (rect.Height == double.PositiveInfinity || Height == double.PositiveInfinity)
            {
                _height = double.PositiveInfinity;
            }
            else
            {
                //  Max with 0 to prevent double weirdness from causing us to be (-epsilon..0)
                var maxBottom = Math.Max(Bottom, rect.Bottom);
                _height = Math.Max(maxBottom - top, 0);
            }

            _x = left;
            _y = top;
        }
    }

    public static Rect Union(Rect rect1, Rect rect2)
    {
        rect1.Union(rect2);
        return rect1;
    }

    public void Union(Point point)
    {
        Union(new Rect(point, point));
    }

    public static Rect Union(Rect rect, Point point)
    {
        rect.Union(new Rect(point, point));
        return rect;
    }

    public void Offset(Vector offsetVector)
    {
        if (IsEmpty) throw new InvalidOperationException(SR.Rect_CannotCallMethod);

        _x += offsetVector._x;
        _y += offsetVector._y;
    }

    public void Offset(double offsetX, double offsetY)
    {
        if (IsEmpty) throw new InvalidOperationException(SR.Rect_CannotCallMethod);

        _x += offsetX;
        _y += offsetY;
    }

    public static Rect Offset(Rect rect, Vector offsetVector)
    {
        rect.Offset(offsetVector.X, offsetVector.Y);
        return rect;
    }

    public static Rect Offset(Rect rect, double offsetX, double offsetY)
    {
        rect.Offset(offsetX, offsetY);
        return rect;
    }

    public void Inflate(Size size)
    {
        Inflate(size._width, size._height);
    }

    public void Inflate(double width, double height)
    {
        if (IsEmpty) throw new InvalidOperationException(SR.Rect_CannotCallMethod);

        _x -= width;
        _y -= height;

        // Do two additions rather than multiplication by 2 to avoid spurious overflow
        // That is: (A + 2 * B) != ((A + B) + B) if 2*B overflows.
        // Note that multiplication by 2 might work in this case because A should start
        // positive & be "clamped" to positive after, but consider A = Inf & B = -MAX.
        _width += width;
        _width += width;
        _height += height;
        _height += height;

        // We catch the case of inflation by less than -width/2 or -height/2 here.  This also
        // maintains the invariant that either the Rect is Empty or _width and _height are
        // non-negative, even if the user parameters were NaN, though this isn't strictly maintained
        // by other methods.
        if (!(_width >= 0 && _height >= 0)) this = Empty;
    }

    public static Rect Inflate(Rect rect, Size size)
    {
        rect.Inflate(size._width, size._height);
        return rect;
    }

    public static Rect Inflate(Rect rect, double width, double height)
    {
        rect.Inflate(width, height);
        return rect;
    }

    public static Rect Transform(Rect rect, Matrix matrix)
    {
        MatrixUtil.TransformRect(ref rect, ref matrix);
        return rect;
    }

    public void Transform(Matrix matrix)
    {
        MatrixUtil.TransformRect(ref this, ref matrix);
    }

    public void Scale(double scaleX, double scaleY)
    {
        if (IsEmpty) return;

        _x *= scaleX;
        _y *= scaleY;
        _width *= scaleX;
        _height *= scaleY;

        // If the scale in the X dimension is negative, we need to normalize X and Width
        if (scaleX < 0)
        {
            // Make X the left-most edge again
            _x += _width;

            // and make Width positive
            _width *= -1;
        }

        // Do the same for the Y dimension
        if (scaleY < 0)
        {
            // Make Y the top-most edge again
            _y += _height;

            // and make Height positive
            _height *= -1;
        }
    }


    private bool ContainsInternal(double x, double y)
    {
        // We include points on the edge as "contained".
        // We do "x - _width <= _x" instead of "x <= _x + _width"
        // so that this check works when _width is PositiveInfinity
        // and _x is NegativeInfinity.
        return x >= _x && x - _width <= _x &&
               y >= _y && y - _height <= _y;
    }

    private static Rect CreateEmptyRect()
    {
        Rect rect = new()
        {
            // We can't set these via the property setters because negatives widths
            // are rejected in those APIs.
            _x = double.PositiveInfinity,
            _y = double.PositiveInfinity,
            _width = double.NegativeInfinity,
            _height = double.NegativeInfinity
        };
        return rect;
    }
}