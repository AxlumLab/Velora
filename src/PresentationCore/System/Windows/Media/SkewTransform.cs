// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//                                             

namespace System.Windows.Media;

public sealed partial class SkewTransform : Transform
{
    public SkewTransform()
    {
    }

    public SkewTransform(double angleX, double angleY)
    {
        AngleX = angleX;
        AngleY = angleY;
    }

    public SkewTransform(double angleX, double angleY, double centerX, double centerY) : this(angleX, angleY)
    {
        CenterX = centerX;
        CenterY = centerY;
    }

    public override Matrix Value
    {
        get
        {
            ReadPreamble();

            Matrix matrix = new();

            var angleX = AngleX;
            var angleY = AngleY;
            var centerX = CenterX;
            var centerY = CenterY;

            var hasCenter = centerX != 0 || centerY != 0;

            if (hasCenter) matrix.Translate(-centerX, -centerY);

            matrix.Skew(angleX, angleY);

            if (hasCenter) matrix.Translate(centerX, centerY);

            return matrix;
        }
    }

    internal override bool IsIdentity => AngleX == 0 && AngleY == 0 && CanFreeze;
}