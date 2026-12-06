// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.ComponentModel;
using System.Windows.Converters;
using System.Windows.Markup;
using MS.Internal;

namespace System.Windows;

[Serializable]
[TypeConverter(typeof(PointConverter))]
[ValueSerializer(typeof(PointValueSerializer))] // Used by MarkupWriter
public partial struct Point : IFormattable
{
    public static bool operator ==(Point point1, Point point2)
    {
        return point1.X == point2.X &&
               point1.Y == point2.Y;
    }

    public static bool operator !=(Point point1, Point point2)
    {
        return !(point1 == point2);
    }

    public static bool Equals(Point point1, Point point2)
    {
        return point1.X.Equals(point2.X) &&
               point1.Y.Equals(point2.Y);
    }

    public override bool Equals(object o)
    {
        if (o is null or not Point) return false;

        var value = (Point)o;
        return Equals(this, value);
    }

    public bool Equals(Point value)
    {
        return Equals(this, value);
    }

    public override int GetHashCode()
    {
        // Perform field-by-field XOR of HashCodes
        return X.GetHashCode() ^
               Y.GetHashCode();
    }

    public static Point Parse(string source)
    {
        IFormatProvider formatProvider = TypeConverterHelper.InvariantEnglishUS;

        TokenizerHelper th = new(source, formatProvider);

        Point value;

        var firstToken = th.NextTokenRequired();

        value = new Point(
            Convert.ToDouble(firstToken, formatProvider),
            Convert.ToDouble(th.NextTokenRequired(), formatProvider));

        // There should be no more tokens in this string.
        th.LastTokenRequired();

        return value;
    }


    public double X
    {
        get => _x;

        set => _x = value;
    }

    public double Y
    {
        get => _y;

        set => _y = value;
    }


    public override string ToString()
    {
        // Delegate to the internal method which implements all ToString calls.
        return ConvertToString(null /* format string */, null /* format provider */);
    }

    public string ToString(IFormatProvider provider)
    {
        // Delegate to the internal method which implements all ToString calls.
        return ConvertToString(null /* format string */, provider);
    }

    string IFormattable.ToString(string format, IFormatProvider provider)
    {
        // Delegate to the internal method which implements all ToString calls.
        return ConvertToString(format, provider);
    }

    internal string ConvertToString(string format, IFormatProvider provider)
    {
        // Helper to get the numeric list separator for a given culture.
        var separator = TokenizerHelper.GetNumericListSeparator(provider);
        return string.Format(provider,
            "{1:" + format + "}{0}{2:" + format + "}",
            separator,
            _x,
            _y);
    }


    internal double _x;
    internal double _y;
}