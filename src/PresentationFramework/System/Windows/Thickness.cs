// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Contains the Thickness (double x4) value type. 
//

using System.ComponentModel;
using System.Globalization;
using MS.Internal;

namespace System.Windows;

[TypeConverter(typeof(ThicknessConverter))]
[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public struct Thickness : IEquatable<Thickness>
{
    public Thickness(double uniformLength)
    {
        Left = Top = Right = Bottom = uniformLength;
    }

    public Thickness(double left, double top, double right, double bottom)
    {
        Left = left;
        Top = top;
        Right = right;
        Bottom = bottom;
    }


    public override bool Equals(object obj)
    {
        if (obj is Thickness otherObj) return this == otherObj;
        return false;
    }

    public bool Equals(Thickness thickness)
    {
        return this == thickness;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Left, Top, Right, Bottom);
    }

    public override string ToString()
    {
        return ThicknessConverter.ToString(this, CultureInfo.InvariantCulture);
    }

    internal string ToString(CultureInfo cultureInfo)
    {
        return ThicknessConverter.ToString(this, cultureInfo);
    }

    internal bool IsZero =>
        DoubleUtil.IsZero(Left)
        && DoubleUtil.IsZero(Top)
        && DoubleUtil.IsZero(Right)
        && DoubleUtil.IsZero(Bottom);

    internal bool IsUniform =>
        DoubleUtil.AreClose(Left, Top)
        && DoubleUtil.AreClose(Left, Right)
        && DoubleUtil.AreClose(Left, Bottom);

    internal bool IsValid(bool allowNegative, bool allowNaN, bool allowPositiveInfinity, bool allowNegativeInfinity)
    {
        if (!allowNegative)
            if (Left < 0d || Right < 0d || Top < 0d || Bottom < 0d)
                return false;

        if (!allowNaN)
            if (double.IsNaN(Left) || double.IsNaN(Right) || double.IsNaN(Top) || double.IsNaN(Bottom))
                return false;

        if (!allowPositiveInfinity)
            if (double.IsPositiveInfinity(Left) || double.IsPositiveInfinity(Right) || double.IsPositiveInfinity(Top) ||
                double.IsPositiveInfinity(Bottom))
                return false;

        if (!allowNegativeInfinity)
            if (double.IsNegativeInfinity(Left) || double.IsNegativeInfinity(Right) || double.IsNegativeInfinity(Top) ||
                double.IsNegativeInfinity(Bottom))
                return false;

        return true;
    }

    internal bool IsClose(Thickness thickness)
    {
        return DoubleUtil.AreClose(Left, thickness.Left)
               && DoubleUtil.AreClose(Top, thickness.Top)
               && DoubleUtil.AreClose(Right, thickness.Right)
               && DoubleUtil.AreClose(Bottom, thickness.Bottom);
    }

    internal static bool AreClose(Thickness thickness0, Thickness thickness1)
    {
        return thickness0.IsClose(thickness1);
    }


    //  SEEALSO
    public static bool operator ==(Thickness t1, Thickness t2)
    {
        return (t1.Left == t2.Left || (double.IsNaN(t1.Left) && double.IsNaN(t2.Left)))
               && (t1.Top == t2.Top || (double.IsNaN(t1.Top) && double.IsNaN(t2.Top)))
               && (t1.Right == t2.Right || (double.IsNaN(t1.Right) && double.IsNaN(t2.Right)))
               && (t1.Bottom == t2.Bottom || (double.IsNaN(t1.Bottom) && double.IsNaN(t2.Bottom)));
    }

    //  SEEALSO
    public static bool operator !=(Thickness t1, Thickness t2)
    {
        return !(t1 == t2);
    }


    public double Left { get; set; }

    public double Top { get; set; }

    public double Right { get; set; }

    public double Bottom { get; set; }


    internal Size Size => new(Left + Right, Top + Bottom);
}