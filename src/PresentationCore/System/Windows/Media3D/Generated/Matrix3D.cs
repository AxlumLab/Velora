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
[TypeConverter(typeof(Matrix3DConverter))]
[ValueSerializer(typeof(Matrix3DValueSerializer))] // Used by MarkupWriter
public partial struct Matrix3D : IFormattable
{
    public static bool operator ==(Matrix3D matrix1, Matrix3D matrix2)
    {
        if (matrix1.IsDistinguishedIdentity || matrix2.IsDistinguishedIdentity)
            return matrix1.IsIdentity == matrix2.IsIdentity;

        return matrix1.M11 == matrix2.M11 &&
               matrix1.M12 == matrix2.M12 &&
               matrix1.M13 == matrix2.M13 &&
               matrix1.M14 == matrix2.M14 &&
               matrix1.M21 == matrix2.M21 &&
               matrix1.M22 == matrix2.M22 &&
               matrix1.M23 == matrix2.M23 &&
               matrix1.M24 == matrix2.M24 &&
               matrix1.M31 == matrix2.M31 &&
               matrix1.M32 == matrix2.M32 &&
               matrix1.M33 == matrix2.M33 &&
               matrix1.M34 == matrix2.M34 &&
               matrix1.OffsetX == matrix2.OffsetX &&
               matrix1.OffsetY == matrix2.OffsetY &&
               matrix1.OffsetZ == matrix2.OffsetZ &&
               matrix1.M44 == matrix2.M44;
    }

    public static bool operator !=(Matrix3D matrix1, Matrix3D matrix2)
    {
        return !(matrix1 == matrix2);
    }

    public static bool Equals(Matrix3D matrix1, Matrix3D matrix2)
    {
        if (matrix1.IsDistinguishedIdentity || matrix2.IsDistinguishedIdentity)
            return matrix1.IsIdentity == matrix2.IsIdentity;

        return matrix1.M11.Equals(matrix2.M11) &&
               matrix1.M12.Equals(matrix2.M12) &&
               matrix1.M13.Equals(matrix2.M13) &&
               matrix1.M14.Equals(matrix2.M14) &&
               matrix1.M21.Equals(matrix2.M21) &&
               matrix1.M22.Equals(matrix2.M22) &&
               matrix1.M23.Equals(matrix2.M23) &&
               matrix1.M24.Equals(matrix2.M24) &&
               matrix1.M31.Equals(matrix2.M31) &&
               matrix1.M32.Equals(matrix2.M32) &&
               matrix1.M33.Equals(matrix2.M33) &&
               matrix1.M34.Equals(matrix2.M34) &&
               matrix1.OffsetX.Equals(matrix2.OffsetX) &&
               matrix1.OffsetY.Equals(matrix2.OffsetY) &&
               matrix1.OffsetZ.Equals(matrix2.OffsetZ) &&
               matrix1.M44.Equals(matrix2.M44);
    }

    public override bool Equals(object o)
    {
        if (o is null or not Matrix3D) return false;

        var value = (Matrix3D)o;
        return Equals(this, value);
    }

    public bool Equals(Matrix3D value)
    {
        return Equals(this, value);
    }

    public override int GetHashCode()
    {
        if (IsDistinguishedIdentity) return c_identityHashCode;

        // Perform field-by-field XOR of HashCodes
        return M11.GetHashCode() ^
               M12.GetHashCode() ^
               M13.GetHashCode() ^
               M14.GetHashCode() ^
               M21.GetHashCode() ^
               M22.GetHashCode() ^
               M23.GetHashCode() ^
               M24.GetHashCode() ^
               M31.GetHashCode() ^
               M32.GetHashCode() ^
               M33.GetHashCode() ^
               M34.GetHashCode() ^
               OffsetX.GetHashCode() ^
               OffsetY.GetHashCode() ^
               OffsetZ.GetHashCode() ^
               M44.GetHashCode();
    }

    public static Matrix3D Parse(string source)
    {
        IFormatProvider formatProvider = Markup.TypeConverterHelper.InvariantEnglishUS;

        TokenizerHelper th = new(source, formatProvider);

        Matrix3D value;

        var firstToken = th.NextTokenRequired();

        // The token will already have had whitespace trimmed so we can do a
        // simple string compare.
        if (firstToken == "Identity")
            value = Identity;
        else
            value = new Matrix3D(
                Convert.ToDouble(firstToken, formatProvider),
                Convert.ToDouble(th.NextTokenRequired(), formatProvider),
                Convert.ToDouble(th.NextTokenRequired(), formatProvider),
                Convert.ToDouble(th.NextTokenRequired(), formatProvider),
                Convert.ToDouble(th.NextTokenRequired(), formatProvider),
                Convert.ToDouble(th.NextTokenRequired(), formatProvider),
                Convert.ToDouble(th.NextTokenRequired(), formatProvider),
                Convert.ToDouble(th.NextTokenRequired(), formatProvider),
                Convert.ToDouble(th.NextTokenRequired(), formatProvider),
                Convert.ToDouble(th.NextTokenRequired(), formatProvider),
                Convert.ToDouble(th.NextTokenRequired(), formatProvider),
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
            "}{0}{6:" + format + "}{0}{7:" + format + "}{0}{8:" + format + "}{0}{9:" + format + "}{0}{10:" + format +
            "}{0}{11:" + format + "}{0}{12:" + format + "}{0}{13:" + format + "}{0}{14:" + format + "}{0}{15:" +
            format + "}{0}{16:" + format + "}",
            separator,
            _m11,
            _m12,
            _m13,
            _m14,
            _m21,
            _m22,
            _m23,
            _m24,
            _m31,
            _m32,
            _m33,
            _m34,
            _offsetX,
            _offsetY,
            _offsetZ,
            _m44);
    }
}