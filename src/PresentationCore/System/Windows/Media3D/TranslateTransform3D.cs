// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: 3D translate transformation.
//
//              See spec at http://avalon/medialayer/Specifications/Avalon3D%20API%20Spec.mht
//
//

namespace System.Windows.Media.Media3D;

public sealed partial class TranslateTransform3D : AffineTransform3D
{
    public TranslateTransform3D()
    {
    }

    public TranslateTransform3D(Vector3D offset)
    {
        OffsetX = offset.X;
        OffsetY = offset.Y;
        OffsetZ = offset.Z;
    }

    public TranslateTransform3D(double offsetX, double offsetY, double offsetZ)
    {
        OffsetX = offsetX;
        OffsetY = offsetY;
        OffsetZ = offsetZ;
    }


    public override Matrix3D Value
    {
        get
        {
            ReadPreamble();

            Matrix3D matrix = new();
            Append(ref matrix);

            return matrix;
        }
    }


    internal override void Append(ref Matrix3D matrix)
    {
        matrix.Translate(new Vector3D(_cachedOffsetXValue, _cachedOffsetYValue, _cachedOffsetZValue));
    }
}