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
[TypeConverter(typeof(Rect3DConverter))]
[ValueSerializer(typeof(Rect3DValueSerializer))] // Used by MarkupWriter
public partial struct Rect3D : IFormattable
{
    public static bool operator ==(Rect3D rect1, Rect3D rect2)
    {
        return rect1.X == rect2.X &&
               rect1.Y == rect2.Y &&
               rect1.Z == rect2.Z &&
               rect1.SizeX == rect2.SizeX &&
               rect1.SizeY == rect2.SizeY &&
               rect1.SizeZ == rect2.SizeZ;
    }

    public static bool operator !=(Rect3D rect1, Rect3D rect2)
    {
        return !(rect1 == rect2);
    }

    public static bool Equals(Rect3D rect1, Rect3D rect2)
    {
        if (rect1.IsEmpty) return rect2.IsEmpty;

        return rect1.X.Equals(rect2.X) &&
               rect1.Y.Equals(rect2.Y) &&
               rect1.Z.Equals(rect2.Z) &&
               rect1.SizeX.Equals(rect2.SizeX) &&
               rect1.SizeY.Equals(rect2.SizeY) &&
               rect1.SizeZ.Equals(rect2.SizeZ);
    }

    public override bool Equals(object o)
    {
        if (o is null or not Rect3D) return false;

        var value = (Rect3D)o;
        return Equals(this, value);
    }

    public bool Equals(Rect3D value)
    {
        return Equals(this, value);
    }

    public override int GetHashCode()
    {
        if (IsEmpty) return 0;

        // Perform field-by-field XOR of HashCodes
        return X.GetHashCode() ^
               Y.GetHashCode() ^
               Z.GetHashCode() ^
               SizeX.GetHashCode() ^
               SizeY.GetHashCode() ^
               SizeZ.GetHashCode();
    }

    public static Rect3D Parse(string source)
    {
        IFormatProvider formatProvider = Markup.TypeConverterHelper.InvariantEnglishUS;

        TokenizerHelper th = new(source, formatProvider);

        Rect3D value;

        var firstToken = th.NextTokenRequired();

        // The token will already have had whitespace trimmed so we can do a
        // simple string compare.
        if (firstToken == "Empty")
            value = Empty;
        else
            value = new Rect3D(
                Convert.ToDouble(firstToken, formatProvider),
                Convert.ToDouble(th.NextTokenRequired(), formatProvider),
                Convert.ToDouble(th.NextTokenRequired(), formatProvider),
                Convert.ToDouble(th.NextTokenRequired(), formatProvider),
                Convert.ToDouble(th.NextTokenRequired(), formatProvider),
                Convert.ToDouble(th.NextTokenRequired(), formatProvider));

        // There should be no more tokens in this string.
        th.LastTokenRequired();

        return value;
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
        if (IsEmpty) return "Empty";

        // Helper to get the numeric list separator for a given culture.
        var separator = TokenizerHelper.GetNumericListSeparator(provider);
        return string.Format(provider,
            "{1:" + format + "}{0}{2:" + format + "}{0}{3:" + format + "}{0}{4:" + format + "}{0}{5:" + format +
            "}{0}{6:" + format + "}",
            separator,
            _x,
            _y,
            _z,
            _sizeX,
            _sizeY,
            _sizeZ);
    }


    internal double _x;
    internal double _y;
    internal double _z;
    internal double _sizeX;
    internal double _sizeY;
    internal double _sizeZ;
}