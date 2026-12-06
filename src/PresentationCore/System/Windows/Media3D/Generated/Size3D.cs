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
[TypeConverter(typeof(Size3DConverter))]
[ValueSerializer(typeof(Size3DValueSerializer))] // Used by MarkupWriter
public partial struct Size3D : IFormattable
{
    public static bool operator ==(Size3D size1, Size3D size2)
    {
        return size1.X == size2.X &&
               size1.Y == size2.Y &&
               size1.Z == size2.Z;
    }

    public static bool operator !=(Size3D size1, Size3D size2)
    {
        return !(size1 == size2);
    }

    public static bool Equals(Size3D size1, Size3D size2)
    {
        if (size1.IsEmpty) return size2.IsEmpty;

        return size1.X.Equals(size2.X) &&
               size1.Y.Equals(size2.Y) &&
               size1.Z.Equals(size2.Z);
    }

    public override bool Equals(object o)
    {
        if (o is null or not Size3D) return false;

        var value = (Size3D)o;
        return Equals(this, value);
    }

    public bool Equals(Size3D value)
    {
        return Equals(this, value);
    }

    public override int GetHashCode()
    {
        if (IsEmpty) return 0;

        // Perform field-by-field XOR of HashCodes
        return X.GetHashCode() ^
               Y.GetHashCode() ^
               Z.GetHashCode();
    }

    public static Size3D Parse(string source)
    {
        IFormatProvider formatProvider = Markup.TypeConverterHelper.InvariantEnglishUS;

        TokenizerHelper th = new(source, formatProvider);

        Size3D value;

        var firstToken = th.NextTokenRequired();

        // The token will already have had whitespace trimmed so we can do a
        // simple string compare.
        if (firstToken == "Empty")
            value = Empty;
        else
            value = new Size3D(
                Convert.ToDouble(firstToken, formatProvider),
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