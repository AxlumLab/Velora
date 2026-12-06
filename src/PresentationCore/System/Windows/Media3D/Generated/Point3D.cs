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
[TypeConverter(typeof(Point3DConverter))]
[ValueSerializer(typeof(Point3DValueSerializer))] // Used by MarkupWriter
public partial struct Point3D : IFormattable
{
    public static bool operator ==(Point3D point1, Point3D point2)
    {
        return point1.X == point2.X &&
               point1.Y == point2.Y &&
               point1.Z == point2.Z;
    }

    public static bool operator !=(Point3D point1, Point3D point2)
    {
        return !(point1 == point2);
    }

    public static bool Equals(Point3D point1, Point3D point2)
    {
        return point1.X.Equals(point2.X) &&
               point1.Y.Equals(point2.Y) &&
               point1.Z.Equals(point2.Z);
    }

    public override bool Equals(object o)
    {
        if (o is null or not Point3D) return false;

        var value = (Point3D)o;
        return Equals(this, value);
    }

    public bool Equals(Point3D value)
    {
        return Equals(this, value);
    }

    public override int GetHashCode()
    {
        // Perform field-by-field XOR of HashCodes
        return X.GetHashCode() ^
               Y.GetHashCode() ^
               Z.GetHashCode();
    }

    public static Point3D Parse(string source)
    {
        IFormatProvider formatProvider = Markup.TypeConverterHelper.InvariantEnglishUS;

        TokenizerHelper th = new(source, formatProvider);

        Point3D value;

        var firstToken = th.NextTokenRequired();

        value = new Point3D(
            Convert.ToDouble(firstToken, formatProvider),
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
            "{1:" + format + "}{0}{2:" + format + "}{0}{3:" + format + "}",
            separator,
            _x,
            _y,
            _z);
    }


    internal double _x;
    internal double _y;
    internal double _z;
}