// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//                                             

using MS.Internal;

namespace System.Windows.Media;

public sealed partial class ScaleTransform : Transform
{
    public ScaleTransform()
    {
    }

    public ScaleTransform(
        double scaleX,
        double scaleY
    )
    {
        ScaleX = scaleX;
        ScaleY = scaleY;
    }

    public ScaleTransform(
        double scaleX,
        double scaleY,
        double centerX,
        double centerY
    ) : this(scaleX, scaleY)
    {
        CenterX = centerX;
        CenterY = centerY;
    }

    public override Matrix Value
    {
        get
        {
            ReadPreamble();

            Matrix m = new();

            m.ScaleAt(ScaleX, ScaleY, CenterX, CenterY);

            return m;
        }
    }

    internal override bool IsIdentity => ScaleX == 1 && ScaleY == 1 && CanFreeze;

    internal override void TransformRect(ref Rect rect)
    {
        if (rect.IsEmpty) return;

        var scaleX = ScaleX;
        var scaleY = ScaleY;
        var centerX = CenterX;
        var centerY = CenterY;

        var translateCenter = centerX != 0 || centerY != 0;

        if (translateCenter)
        {
            rect.X -= centerX;
            rect.Y -= centerY;
        }

        rect.Scale(scaleX, scaleY);

        if (translateCenter)
        {
            rect.X += centerX;
            rect.Y += centerY;
        }
    }

    internal override void MultiplyValueByMatrix(ref Matrix result, ref Matrix matrixToMultiplyBy)
    {
        result = Matrix.Identity;

        result._m11 = ScaleX;
        result._m22 = ScaleY;
        var centerX = CenterX;
        var centerY = CenterY;

        result._type = MatrixTypes.TRANSFORM_IS_SCALING;

        if (centerX != 0 || centerY != 0)
        {
            result._offsetX = centerX - centerX * result._m11;
            result._offsetY = centerY - centerY * result._m22;
            result._type |= MatrixTypes.TRANSFORM_IS_TRANSLATION;
        }

        MatrixUtil.MultiplyMatrix(ref result, ref matrixToMultiplyBy);
    }
}