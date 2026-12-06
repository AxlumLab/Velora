// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: Contains the CornerRadius (double x4) value type. 
//
//

using System.ComponentModel;
using System.Globalization;
using MS.Internal;

namespace System.Windows;

[TypeConverter(typeof(CornerRadiusConverter))]
public struct CornerRadius : IEquatable<CornerRadius>
{
    public CornerRadius(double uniformRadius)
    {
        TopLeft = TopRight = BottomLeft = BottomRight = uniformRadius;
    }

    public CornerRadius(double topLeft, double topRight, double bottomRight, double bottomLeft)
    {
        TopLeft = topLeft;
        TopRight = topRight;
        BottomRight = bottomRight;
        BottomLeft = bottomLeft;
    }


    public override bool Equals(object obj)
    {
        if (obj is CornerRadius otherObj) return this == otherObj;
        return false;
    }

    public bool Equals(CornerRadius cornerRadius)
    {
        return this == cornerRadius;
    }

    public override int GetHashCode()
    {
        return TopLeft.GetHashCode() ^ TopRight.GetHashCode() ^ BottomLeft.GetHashCode() ^ BottomRight.GetHashCode();
    }

    public override string ToString()
    {
        return CornerRadiusConverter.ToString(this, CultureInfo.InvariantCulture);
    }


    //  SEEALSO
    public static bool operator ==(CornerRadius cr1, CornerRadius cr2)
    {
        return (cr1.TopLeft == cr2.TopLeft || (double.IsNaN(cr1.TopLeft) && double.IsNaN(cr2.TopLeft)))
               && (cr1.TopRight == cr2.TopRight || (double.IsNaN(cr1.TopRight) && double.IsNaN(cr2.TopRight)))
               && (cr1.BottomRight == cr2.BottomRight ||
                   (double.IsNaN(cr1.BottomRight) && double.IsNaN(cr2.BottomRight)))
               && (cr1.BottomLeft == cr2.BottomLeft || (double.IsNaN(cr1.BottomLeft) && double.IsNaN(cr2.BottomLeft)));
    }

    //  SEEALSO
    public static bool operator !=(CornerRadius cr1, CornerRadius cr2)
    {
        return !(cr1 == cr2);
    }


    public double TopLeft { get; set; }

    public double TopRight { get; set; }

    public double BottomRight { get; set; }

    public double BottomLeft { get; set; }


    internal bool IsValid(bool allowNegative, bool allowNaN, bool allowPositiveInfinity, bool allowNegativeInfinity)
    {
        if (!allowNegative)
            if (TopLeft < 0d || TopRight < 0d || BottomLeft < 0d || BottomRight < 0d)
                return false;

        if (!allowNaN)
            if (double.IsNaN(TopLeft) || double.IsNaN(TopRight) || double.IsNaN(BottomLeft) ||
                double.IsNaN(BottomRight))
                return false;

        if (!allowPositiveInfinity)
            if (double.IsPositiveInfinity(TopLeft) || double.IsPositiveInfinity(TopRight) ||
                double.IsPositiveInfinity(BottomLeft) || double.IsPositiveInfinity(BottomRight))
                return false;

        if (!allowNegativeInfinity)
            if (double.IsNegativeInfinity(TopLeft) || double.IsNegativeInfinity(TopRight) ||
                double.IsNegativeInfinity(BottomLeft) || double.IsNegativeInfinity(BottomRight))
                return false;

        return true;
    }

    internal bool IsZero =>
        DoubleUtil.IsZero(TopLeft)
        && DoubleUtil.IsZero(TopRight)
        && DoubleUtil.IsZero(BottomRight)
        && DoubleUtil.IsZero(BottomLeft);
}