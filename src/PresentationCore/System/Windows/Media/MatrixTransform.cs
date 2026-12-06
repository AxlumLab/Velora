// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//                                             

using MS.Internal;

namespace System.Windows.Media;

public sealed partial class MatrixTransform : Transform
{
    public MatrixTransform()
    {
    }

    public MatrixTransform(
        double m11,
        double m12,
        double m21,
        double m22,
        double offsetX,
        double offsetY
    )
    {
        Matrix = new Matrix(m11, m12, m21, m22, offsetX, offsetY);
    }

    public MatrixTransform(Matrix matrix)
    {
        Matrix = matrix;
    }


    public override Matrix Value
    {
        get
        {
            ReadPreamble();

            return Matrix;
        }
    }


    internal override bool IsIdentity => Matrix.IsIdentity && CanFreeze;

    internal override bool CanSerializeToString()
    {
        return CanFreeze;
    }

    internal override string ConvertToString(string format, IFormatProvider provider)
    {
        if (!CanSerializeToString()) return base.ConvertToString(format, provider);

        return ((IFormattable)Matrix).ToString(format, provider);
    }

    internal override void TransformRect(ref Rect rect)
    {
        var matrix = Matrix;
        MatrixUtil.TransformRect(ref rect, ref matrix);
    }

    internal override void MultiplyValueByMatrix(ref Matrix result, ref Matrix matrixToMultiplyBy)
    {
        result = Matrix;
        MatrixUtil.MultiplyMatrix(ref result, ref matrixToMultiplyBy);
    }
}