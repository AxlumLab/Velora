// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//                                             

using MS.Internal;

namespace System.Windows.Media;

public sealed partial class TranslateTransform : Transform
{
    public TranslateTransform()
    {
    }

    public TranslateTransform(
        double offsetX,
        double offsetY
    )
    {
        X = offsetX;
        Y = offsetY;
    }

    public override Matrix Value
    {
        get
        {
            ReadPreamble();

            var matrix = Matrix.Identity;

            matrix.Translate(X, Y);

            return matrix;
        }
    }

    internal override bool IsIdentity => X == 0 && Y == 0 && CanFreeze;


    internal override void TransformRect(ref Rect rect)
    {
        if (!rect.IsEmpty) rect.Offset(X, Y);
    }

    internal override void MultiplyValueByMatrix(ref Matrix result, ref Matrix matrixToMultiplyBy)
    {
        result = Matrix.Identity;

        // Set the translate + type
        result._offsetX = X;
        result._offsetY = Y;
        result._type = MatrixTypes.TRANSFORM_IS_TRANSLATION;

        MatrixUtil.MultiplyMatrix(ref result, ref matrixToMultiplyBy);
    }
}