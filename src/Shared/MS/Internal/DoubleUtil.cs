// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: This file contains the implementation of DoubleUtil, which 
//              provides "fuzzy" comparison functionality for doubles and 
//              double-based classes and structs in our code.
// 
//  
//
//
//

using System.Windows;

namespace MS.Internal;

internal static class DoubleUtil
{
    // Const values come from sdk\inc\crt\float.h
    internal const double DBL_EPSILON = 2.2204460492503131e-016; /* smallest such that 1.0+DBL_EPSILON != 1.0 */
    internal const float FLT_MIN = 1.175494351e-38F; /* Number close to zero, where float.MinValue is -float.MaxValue */

    public static bool AreClose(double value1, double value2)
    {
        //in case they are Infinities (then epsilon check does not work)
        if (value1 == value2) return true;
        // This computes (|value1-value2| / (|value1| + |value2| + 10.0)) < DBL_EPSILON
        var eps = (Math.Abs(value1) + Math.Abs(value2) + 10.0) * DBL_EPSILON;
        var delta = value1 - value2;
        return -eps < delta && eps > delta;
    }

    public static bool LessThan(double value1, double value2)
    {
        return value1 < value2 && !AreClose(value1, value2);
    }


    public static bool GreaterThan(double value1, double value2)
    {
        return value1 > value2 && !AreClose(value1, value2);
    }

    public static bool GreaterThanZero(double value)
    {
        // return value > 0 && !IsZero(value)
        // = value > 0 && !(Math.Abs(value) < 10.0 * DBL_EPSILON)
        // = !(value < 10.0 * DBL_EPSILON)
        return value >= 10.0 * DBL_EPSILON;
    }

    public static bool LessThanOrClose(double value1, double value2)
    {
        return value1 < value2 || AreClose(value1, value2);
    }

    public static bool GreaterThanOrClose(double value1, double value2)
    {
        return value1 > value2 || AreClose(value1, value2);
    }

    public static bool IsOne(double value)
    {
        return Math.Abs(value - 1.0) < 10.0 * DBL_EPSILON;
    }

    public static bool IsZero(double value)
    {
        return Math.Abs(value) < 10.0 * DBL_EPSILON;
    }

    // The Point, Size, Rect and Matrix class have moved to WinCorLib.  However, we provide
    // internal AreClose methods for our own use here.

    public static bool AreClose(Point point1, Point point2)
    {
        return AreClose(point1.X, point2.X) &&
               AreClose(point1.Y, point2.Y);
    }

    public static bool AreClose(Size size1, Size size2)
    {
        return AreClose(size1.Width, size2.Width) &&
               AreClose(size1.Height, size2.Height);
    }

    public static bool AreClose(Vector vector1, Vector vector2)
    {
        return AreClose(vector1.X, vector2.X) &&
               AreClose(vector1.Y, vector2.Y);
    }

    public static bool AreClose(Rect rect1, Rect rect2)
    {
        // If they're both empty, don't bother with the double logic.
        if (rect1.IsEmpty) return rect2.IsEmpty;

        // At this point, rect1 isn't empty, so the first thing we can test is
        // rect2.IsEmpty, followed by property-wise compares.

        return !rect2.IsEmpty &&
               AreClose(rect1.X, rect2.X) &&
               AreClose(rect1.Y, rect2.Y) &&
               AreClose(rect1.Height, rect2.Height) &&
               AreClose(rect1.Width, rect2.Width);
    }

    public static bool IsBetweenZeroAndOne(double val)
    {
        return GreaterThanOrClose(val, 0) && LessThanOrClose(val, 1);
    }

    public static int DoubleToInt(double val)
    {
        return 0 < val ? (int)(val + 0.5) : (int)(val - 0.5);
    }


    public static bool RectHasNaN(Rect r)
    {
        if (double.IsNaN(r.X)
            || double.IsNaN(r.Y)
            || double.IsNaN(r.Height)
            || double.IsNaN(r.Width))
            return true;
        return false;
    }
}