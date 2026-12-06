// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.ComponentModel;
using System.Windows.Markup;
using System.Windows.Media.Media3D.Converters;
using MS.Internal;

namespace System.Windows.Media.Media3D;

[Serializable]
[TypeConverter(typeof(Point4DConverter))]
[ValueSerializer(typeof(Point4DValueSerializer))] // Used by MarkupWriter
public partial struct Point4D : IFormattable
{
    public static bool operator ==(Point4D point1, Point4D point2)
    {
        return point1.X == point2.X &&
               point1.Y == point2.Y &&
               point1.Z == point2.Z &&
               point1.W == point2.W;
    }

    public static bool operator !=(Point4D point1, Point4D point2)
    {
        return !(point1 == point2);
    }

    public static bool Equals(Point4D point1, Point4D point2)
    {
        return point1.X.Equals(point2.X) &&
               point1.Y.Equals(point2.Y) &&
               point1.Z.Equals(point2.Z) &&
               point1.W.Equals(point2.W);
    }

    public override bool Equals(object o)
    {
        if (o is null or not Point4D) return false;

        var value = (Point4D)o;
        return Equals(this, value);
    }

    public bool Equals(Point4D value)
    {
        return Equals(this, value);
    }

    public override int GetHashCode()
    {
        // Perform field-by-field XOR of HashCodes
        return X.GetHashCode() ^
               Y.GetHashCode() ^
               Z.GetHashCode() ^
               W.GetHashCode();
    }

    public static Point4D Parse(string source)
    {
        IFormatProvider formatProvider = Markup.TypeConverterHelper.InvariantEnglishUS;

        TokenizerHelper th = new(source, formatProvider);

        Point4D value;

        var firstToken = th.NextTokenRequired();

        value = new Point4D(
            Convert.ToDouble(firstToken, formatProvider),
            Convert.ToDouble(th.NextTokenRequired(), formatProvider),
            Convert.ToDouble(th.NextTokenRequired(), formatProvider),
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

    public double Z
    {
        get => _z;

        set => _z = value;
    }

    public double W
    {
        get => _w;

        set => _w = value;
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
            "{1:" + format + "}{0}{2:" + format + "}{0}{3:" + format + "}{0}{4:" + format + "}",
            separator,
            _x,
            _y,
            _z,
            _w);
    }


    internal double _x;
    internal double _y;
    internal double _z;
    internal double _w;
}