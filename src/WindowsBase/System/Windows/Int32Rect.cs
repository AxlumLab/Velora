// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows;

public partial struct Int32Rect
{
    public Int32Rect(int x,
        int y,
        int width,
        int height)
    {
        _x = x;
        _y = y;
        _width = width;
        _height = height;
    }

    public static Int32Rect Empty { get; } = new(0, 0, 0, 0);

    public bool IsEmpty => _x == 0 && _y == 0 && _width == 0 && _height == 0;

    public bool HasArea => _width > 0 && _height > 0;

    // Various places use an Int32Rect to specify a dirty rect for a
    // bitmap.  The logic for validation is centralized here.  Note that
    // we could do a much better job of validation, but compatibility
    // concerns prevent this until a side-by-side release.
    internal void ValidateForDirtyRect(string paramName, int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(_x, paramName);
        ArgumentOutOfRangeException.ThrowIfNegative(_y, paramName);
        ArgumentOutOfRangeException.ThrowIfNegative(_width, paramName);
        ArgumentOutOfRangeException.ThrowIfNegative(_height, paramName);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(_width, width, paramName);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(_height, height, paramName);
    }
}