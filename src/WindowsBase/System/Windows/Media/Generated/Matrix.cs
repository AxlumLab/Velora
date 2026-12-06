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
using System.Windows.Media.Converters;
using MS.Internal;

namespace System.Windows.Media;

[Serializable]
[TypeConverter(typeof(MatrixConverter))]
[ValueSerializer(typeof(MatrixValueSerializer))] // Used by MarkupWriter
public partial struct Matrix : IFormattable
{
    public static bool operator ==(Matrix matrix1, Matrix matrix2)
    {
        if (matrix1.IsDistinguishedIdentity || matrix2.IsDistinguishedIdentity)
            return matrix1.IsIdentity == matrix2.IsIdentity;

        return matrix1.M11 == matrix2.M11 &&
               matrix1.M12 == matrix2.M12 &&
               matrix1.M21 == matrix2.M21 &&
               matrix1.M22 == matrix2.M22 &&
               matrix1.OffsetX == matrix2.OffsetX &&
               matrix1.OffsetY == matrix2.OffsetY;
    }

    public static bool operator !=(Matrix matrix1, Matrix matrix2)
    {
        return !(matrix1 == matrix2);
    }

    public static bool Equals(Matrix matrix1, Matrix matrix2)
    {
        if (matrix1.IsDistinguishedIdentity || matrix2.IsDistinguishedIdentity)
            return matrix1.IsIdentity == matrix2.IsIdentity;

        return matrix1.M11.Equals(matrix2.M11) &&
               matrix1.M12.Equals(matrix2.M12) &&
               matrix1.M21.Equals(matrix2.M21) &&
               matrix1.M22.Equals(matrix2.M22) &&
               matrix1.OffsetX.Equals(matrix2.OffsetX) &&
               matrix1.OffsetY.Equals(matrix2.OffsetY);
    }

    public override bool Equals(object o)
    {
        if (o is null or not Matrix) return false;

        var value = (Matrix)o;
        return Equals(this, value);
    }

    public bool Equals(Matrix value)
    {
        return Equals(this, value);
    }

    public override int GetHashCode()
    {
        if (IsDistinguishedIdentity) return c_identityHashCode;

        // Perform field-by-field XOR of HashCodes
        return M11.GetHashCode() ^
               M12.GetHashCode() ^
               M21.GetHashCode() ^
               M22.GetHashCode() ^
               OffsetX.GetHashCode() ^
               OffsetY.GetHashCode();
    }

    public static Matrix Parse(string source)
    {
        IFormatProvider formatProvider = TypeConverterHelper.InvariantEnglishUS;

        TokenizerHelper th = new(source, formatProvider);

        Matrix value;

        var firstToken = th.NextTokenRequired();

        // The token will already have had whitespace trimmed so we can do a
        // simple string compare.
        if (firstToken == "Identity")
            value = Identity;
        else
            value = new Matrix(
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
        if (IsIdentity) return "Identity";

        // Helper to get the numeric list separator for a given culture.
        var separator = TokenizerHelper.GetNumericListSeparator(provider);
        return string.Format(provider,
            "{1:" + format + "}{0}{2:" + format + "}{0}{3:" + format + "}{0}{4:" + format + "}{0}{5:" + format +
            "}{0}{6:" + format + "}",
            separator,
            _m11,
            _m12,
            _m21,
            _m22,
            _offsetX,
            _offsetY);
    }
}