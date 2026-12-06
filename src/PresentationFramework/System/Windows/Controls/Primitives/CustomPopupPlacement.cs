// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Controls.Primitives;

public struct CustomPopupPlacement
{
    public CustomPopupPlacement(Point point, PopupPrimaryAxis primaryAxis)
    {
        _point = point;
        PrimaryAxis = primaryAxis;
    }

    public Point Point
    {
        get => _point;

        set => _point = value;
    }

    public PopupPrimaryAxis PrimaryAxis { get; set; }

    public static bool operator ==(CustomPopupPlacement placement1, CustomPopupPlacement placement2)
    {
        return placement1.Equals(placement2);
    }

    public static bool operator !=(CustomPopupPlacement placement1, CustomPopupPlacement placement2)
    {
        return !placement1.Equals(placement2);
    }

    public override bool Equals(object o)
    {
        if (o is CustomPopupPlacement placement)
            return placement.PrimaryAxis == PrimaryAxis && placement._point == _point;

        return false;
    }

    public override int GetHashCode()
    {
        return PrimaryAxis.GetHashCode() ^ _point.GetHashCode();
    }

    private Point _point;
}