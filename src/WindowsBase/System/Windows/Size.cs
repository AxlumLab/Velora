// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows;

public partial struct Size
{
    public Size(double width, double height)
    {
        if (width < 0 || height < 0) throw new ArgumentException(SR.Size_WidthAndHeightCannotBeNegative);

        _width = width;
        _height = height;
    }


    public static Size Empty { get; } = CreateEmptySize();


    public bool IsEmpty => _width < 0;

    public double Width
    {
        get => _width;
        set
        {
            if (IsEmpty) throw new InvalidOperationException(SR.Size_CannotModifyEmptySize);

            if (value < 0) throw new ArgumentException(SR.Size_WidthCannotBeNegative);

            _width = value;
        }
    }

    public double Height
    {
        get => _height;
        set
        {
            if (IsEmpty) throw new InvalidOperationException(SR.Size_CannotModifyEmptySize);

            if (value < 0) throw new ArgumentException(SR.Size_HeightCannotBeNegative);

            _height = value;
        }
    }


    public static explicit operator Vector(Size size)
    {
        return new Vector(size._width, size._height);
    }

    public static explicit operator Point(Size size)
    {
        return new Point(size._width, size._height);
    }


    private static Size CreateEmptySize()
    {
        Size size = new()
        {
            // We can't set these via the property setters because negatives widths
            // are rejected in those APIs.
            _width = double.NegativeInfinity,
            _height = double.NegativeInfinity
        };
        return size;
    }
}