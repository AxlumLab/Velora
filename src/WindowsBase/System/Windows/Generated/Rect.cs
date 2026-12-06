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
[TypeConverter(typeof(RectConverter))]
[ValueSerializer(typeof(RectValueSerializer))] // Used by MarkupWriter
public partial struct Rect : IFormattable
{
    public static bool operator ==(Rect rect1, Rect rect2)
    {
        return rect1.X == rect2.X &&
               rect1.Y == rect2.Y &&
               rect1.Width == rect2.Width &&
               rect1.Height == rect2.Height;
    }

    public static bool operator !=(Rect rect1, Rect rect2)
    {
        return !(rect1 == rect2);
    }

    public static bool Equals(Rect rect1, Rect rect2)
    {
        if (rect1.IsEmpty) return rect2.IsEmpty;

        return rect1.X.Equals(rect2.X) &&
               rect1.Y.Equals(rect2.Y) &&
               rect1.Width.Equals(rect2.Width) &&
               rect1.Height.Equals(rect2.Height);
    }

    public override bool Equals(object o)
    {
        if (o is null or not Rect) return false;

        var value = (Rect)o;
        return Equals(this, value);
    }

    public bool Equals(Rect value)
    {
        return Equals(this, value);
    }

    public override int GetHashCode()
    {
        if (IsEmpty) return 0;

        // Perform field-by-field XOR of HashCodes
        return X.GetHashCode() ^
               Y.GetHashCode() ^
               Width.GetHashCode() ^
               Height.GetHashCode();
    }

    public static Rect Parse(string source)
    {
        IFormatProvider formatProvider = TypeConverterHelper.InvariantEnglishUS;

        TokenizerHelper th = new(source, formatProvider);

        Rect value;

        var firstToken = th.NextTokenRequired();

        // The token will already have had whitespace trimmed so we can do a
        // simple string compare.
        if (firstToken == "Empty")
            value = Empty;
        else
            value = new Rect(
                Convert.ToDouble(firstToken, formatProvider),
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
            "{1:" + format + "}{0}{2:" + format + "}{0}{3:" + format + "}{0}{4:" + format + "}",
            separator,
            _x,
            _y,
            _width,
            _height);
    }


    internal double _x;
    internal double _y;
    internal double _width;
    internal double _height;
}