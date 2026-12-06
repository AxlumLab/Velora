// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using MS.Internal;

namespace System.Windows;

public struct DpiScale
{
    public DpiScale(double dpiScaleX, double dpiScaleY)
    {
        DpiScaleX = dpiScaleX;
        DpiScaleY = dpiScaleY;
    }

    public double DpiScaleX { get; }

    public double DpiScaleY { get; }

    public double PixelsPerDip => DpiScaleY;

    public double PixelsPerInchX => DpiUtil.DefaultPixelsPerInch * DpiScaleX;

    public double PixelsPerInchY => DpiUtil.DefaultPixelsPerInch * DpiScaleY;

    internal bool Equals(DpiScale other)
    {
        return DpiScaleX == other.DpiScaleX && DpiScaleY == other.DpiScaleY;
    }
}