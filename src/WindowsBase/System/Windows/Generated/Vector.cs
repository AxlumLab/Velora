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
[TypeConverter(typeof(VectorConverter))]
[ValueSerializer(typeof(VectorValueSerializer))] // Used by MarkupWriter
public partial struct Vector : IFormattable
{
    public static bool operator ==(Vector vector1, Vector vector2)
    {
        return vector1.X == vector2.X &&
               vector1.Y == vector2.Y;
    }

    public static bool operator !=(Vector vector1, Vector vector2)
    {
        return !(vector1 == vector2);
    }

    public static bool Equals(Vector vector1, Vector vector2)
    {
        return vector1.X.Equals(vector2.X) &&
               vector1.Y.Equals(vector2.Y);
    }

    public override bool Equals(object o)
    {
        if (o is null or not Vector) return false;

        var value = (Vector)o;
        return Equals(this, value);
    }

    public bool Equals(Vector value)
    {
        return Equals(this, value);
    }

    public override int GetHashCode()
    {
        // Perform field-by-field XOR of HashCodes
        return X.GetHashCode() ^
               Y.GetHashCode();
    }

    public static Vector Parse(string source)
    {
        IFormatProvider formatProvider = TypeConverterHelper.InvariantEnglishUS;

        TokenizerHelper th = new(source, formatProvider);

        Vector value;

        var firstToken = th.NextTokenRequired();

        value = new Vector(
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