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
[TypeConverter(typeof(SizeConverter))]
[ValueSerializer(typeof(SizeValueSerializer))] // Used by MarkupWriter
public partial struct Size : IFormattable
{
    public static bool operator ==(Size size1, Size size2)
    {
        return size1.Width == size2.Width &&
               size1.Height == size2.Height;
    }

    public static bool operator !=(Size size1, Size size2)
    {
        return !(size1 == size2);
    }

    public static bool Equals(Size size1, Size size2)
    {
        if (size1.IsEmpty) return size2.IsEmpty;

        return size1.Width.Equals(size2.Width) &&
               size1.Height.Equals(size2.Height);
    }

    public override bool Equals(object o)
    {
        if (o is null or not Size) return false;

        var value = (Size)o;
        return Equals(this, value);
    }

    public bool Equals(Size value)
    {
        return Equals(this, value);
    }

    public override int GetHashCode()
    {
        if (IsEmpty) return 0;

        // Perform field-by-field XOR of HashCodes
        return Width.GetHashCode() ^
               Height.GetHashCode();
    }

    public static Size Parse(string source)
    {
        IFormatProvider formatProvider = TypeConverterHelper.InvariantEnglishUS;

        TokenizerHelper th = new(source, formatProvider);

        Size value;

        var firstToken = th.NextTokenRequired();

        // The token will already have had whitespace trimmed so we can do a
        // simple string compare.
        if (firstToken == "Empty")
            value = Empty;
        else
            value = new Size(
                Convert.ToDouble(firstToken, formatProvider),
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
            "{1:" + format + "}{0}{2:" + format + "}",
            separator,
            _width,
            _height);
    }


    internal double _width;
    internal double _height;
}