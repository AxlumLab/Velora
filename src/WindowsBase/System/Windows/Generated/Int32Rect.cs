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
[TypeConverter(typeof(Int32RectConverter))]
[ValueSerializer(typeof(Int32RectValueSerializer))] // Used by MarkupWriter
public partial struct Int32Rect : IFormattable
{
    public static bool operator ==(Int32Rect int32Rect1, Int32Rect int32Rect2)
    {
        return int32Rect1.X == int32Rect2.X &&
               int32Rect1.Y == int32Rect2.Y &&
               int32Rect1.Width == int32Rect2.Width &&
               int32Rect1.Height == int32Rect2.Height;
    }

    public static bool operator !=(Int32Rect int32Rect1, Int32Rect int32Rect2)
    {
        return !(int32Rect1 == int32Rect2);
    }

    public static bool Equals(Int32Rect int32Rect1, Int32Rect int32Rect2)
    {
        if (int32Rect1.IsEmpty) return int32Rect2.IsEmpty;

        return int32Rect1.X.Equals(int32Rect2.X) &&
               int32Rect1.Y.Equals(int32Rect2.Y) &&
               int32Rect1.Width.Equals(int32Rect2.Width) &&
               int32Rect1.Height.Equals(int32Rect2.Height);
    }

    public override bool Equals(object o)
    {
        if (o is null or not Int32Rect) return false;

        var value = (Int32Rect)o;
        return Equals(this, value);
    }

    public bool Equals(Int32Rect value)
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

    public static Int32Rect Parse(string source)
    {
        IFormatProvider formatProvider = TypeConverterHelper.InvariantEnglishUS;

        TokenizerHelper th = new(source, formatProvider);

        Int32Rect value;

        var firstToken = th.NextTokenRequired();

        // The token will already have had whitespace trimmed so we can do a
        // simple string compare.
        if (firstToken == "Empty")
            value = Empty;
        else
            value = new Int32Rect(
                Convert.ToInt32(firstToken, formatProvider),
                Convert.ToInt32(th.NextTokenRequired(), formatProvider),
                Convert.ToInt32(th.NextTokenRequired(), formatProvider),
                Convert.ToInt32(th.NextTokenRequired(), formatProvider));

        // There should be no more tokens in this string.
        th.LastTokenRequired();

        return value;
    }


    public int X
    {
        get => _x;

        set => _x = value;
    }

    public int Y
    {
        get => _y;

        set => _y = value;
    }

    public int Width
    {
        get => _width;

        set => _width = value;
    }

    public int Height
    {
        get => _height;

        set => _height = value;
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


    internal int _x;
    internal int _y;
    internal int _width;
    internal int _height;
}