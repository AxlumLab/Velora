// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows;

namespace MS.Internal;

internal class DpiScale2 : IEquatable<DpiScale2>, IEquatable<DpiScale>
{
    private DpiScale dpiScale;

    internal DpiScale2(DpiScale dpiScale)
    {
        this.dpiScale = dpiScale;
    }

    internal DpiScale2(double dpiScaleX, double dpiScaleY)
        : this(new DpiScale(dpiScaleX, dpiScaleY))
    {
    }

    internal double DpiScaleX => dpiScale.DpiScaleX;

    internal double DpiScaleY => dpiScale.DpiScaleY;

    internal double PixelsPerDip => dpiScale.PixelsPerDip;

    internal double PixelsPerInchX => dpiScale.PixelsPerInchX;

    internal double PixelsPerInchY => dpiScale.PixelsPerInchY;

    public bool Equals(DpiScale2 dpiScale2)
    {
        if (ReferenceEquals(dpiScale2, null)) return false;

        return Equals(dpiScale2.dpiScale);
    }

    public bool Equals(DpiScale dpiScale)
    {
        return
            DoubleUtil.AreClose(DpiScaleX, dpiScale.DpiScaleX) &&
            DoubleUtil.AreClose(DpiScaleY, dpiScale.DpiScaleY);
    }

    public static implicit operator DpiScale(DpiScale2 dpiScale2)
    {
        return dpiScale2.dpiScale;
    }

    public static bool operator !=(DpiScale2 dpiScaleA, DpiScale2 dpiScaleB)
    {
        if ((ReferenceEquals(dpiScaleA, null) && !ReferenceEquals(dpiScaleB, null)) ||
            (!ReferenceEquals(dpiScaleA, null) && ReferenceEquals(dpiScaleB, null)))
            return true;

        return !dpiScaleA.Equals(dpiScaleB);
    }

    public static bool operator ==(DpiScale2 dpiScaleA, DpiScale2 dpiScaleB)
    {
        if (ReferenceEquals(dpiScaleA, null) &&
            ReferenceEquals(dpiScaleB, null))
            return true;

        return dpiScaleA.Equals(dpiScaleB);
    }

    public override bool Equals(object obj)
    {
        var areEqual = false;

        if (obj is DpiScale)
            areEqual = Equals((DpiScale)obj);
        else if (obj is DpiScale2)
            areEqual = Equals((DpiScale2)obj);
        else
            areEqual = base.Equals(obj);

        return areEqual;
    }

    public override int GetHashCode()
    {
        return ((int)PixelsPerInchX).GetHashCode();
    }

    internal static DpiScale2 FromPixelsPerInch(double ppiX, double ppiY)
    {
        if (DoubleUtil.LessThanOrClose(ppiX, 0) || DoubleUtil.LessThanOrClose(ppiY, 0)) return null;

        return new DpiScale2(ppiX / DpiUtil.DefaultPixelsPerInch, ppiY / DpiUtil.DefaultPixelsPerInch);
    }
}