// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//                                             

namespace System.Windows.Media;

public sealed partial class RotateTransform : Transform
{
    public RotateTransform()
    {
    }

    public RotateTransform(double angle)
    {
        Angle = angle;
    }

    public RotateTransform(
        double angle,
        double centerX,
        double centerY
    ) : this(angle)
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

            m.RotateAt(Angle, CenterX, CenterY);

            return m;
        }
    }

    internal override bool IsIdentity => Angle == 0 && CanFreeze;
}