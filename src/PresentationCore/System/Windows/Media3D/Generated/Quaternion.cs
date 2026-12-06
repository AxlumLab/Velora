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
[TypeConverter(typeof(QuaternionConverter))]
[ValueSerializer(typeof(QuaternionValueSerializer))] // Used by MarkupWriter
public partial struct Quaternion : IFormattable
{
    public static bool operator ==(Quaternion quaternion1, Quaternion quaternion2)
    {
        if (quaternion1.IsDistinguishedIdentity || quaternion2.IsDistinguishedIdentity)
            return quaternion1.IsIdentity == quaternion2.IsIdentity;

        return quaternion1.X == quaternion2.X &&
               quaternion1.Y == quaternion2.Y &&
               quaternion1.Z == quaternion2.Z &&
               quaternion1.W == quaternion2.W;
    }

    public static bool operator !=(Quaternion quaternion1, Quaternion quaternion2)
    {
        return !(quaternion1 == quaternion2);
    }

    public static bool Equals(Quaternion quaternion1, Quaternion quaternion2)
    {
        if (quaternion1.IsDistinguishedIdentity || quaternion2.IsDistinguishedIdentity)
            return quaternion1.IsIdentity == quaternion2.IsIdentity;

        return quaternion1.X.Equals(quaternion2.X) &&
               quaternion1.Y.Equals(quaternion2.Y) &&
               quaternion1.Z.Equals(quaternion2.Z) &&
               quaternion1.W.Equals(quaternion2.W);
    }

    public override bool Equals(object o)
    {
        if (o is null or not Quaternion) return false;

        var value = (Quaternion)o;
        return Equals(this, value);
    }

    public bool Equals(Quaternion value)
    {
        return Equals(this, value);
    }

    public override int GetHashCode()
    {
        if (IsDistinguishedIdentity) return c_identityHashCode;

        // Perform field-by-field XOR of HashCodes
        return X.GetHashCode() ^
               Y.GetHashCode() ^
               Z.GetHashCode() ^
               W.GetHashCode();
    }

    public static Quaternion Parse(string source)
    {
        IFormatProvider formatProvider = Markup.TypeConverterHelper.InvariantEnglishUS;

        TokenizerHelper th = new(source, formatProvider);

        Quaternion value;

        var firstToken = th.NextTokenRequired();

        // The token will already have had whitespace trimmed so we can do a
        // simple string compare.
        if (firstToken == "Identity")
            value = Identity;
        else
            value = new Quaternion(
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
        if (IsIdentity) return "Identity";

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
}