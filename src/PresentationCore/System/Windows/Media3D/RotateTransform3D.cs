// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: 3D rotate transforms.
//
//              See spec at http://avalon/medialayer/Specifications/Avalon3D%20API%20Spec.mht
//
//

namespace System.Windows.Media.Media3D;

public sealed partial class RotateTransform3D : AffineTransform3D
{
    public RotateTransform3D()
    {
    }

    public RotateTransform3D(Rotation3D rotation)
    {
        Rotation = rotation;
    }

    public RotateTransform3D(Rotation3D rotation, Point3D center)
    {
        Rotation = rotation;
        CenterX = center.X;
        CenterY = center.Y;
        CenterZ = center.Z;
    }


    public RotateTransform3D(Rotation3D rotation, double centerX, double centerY, double centerZ)
    {
        Rotation = rotation;
        CenterX = centerX;
        CenterY = centerY;
        CenterZ = centerZ;
    }


    public override Matrix3D Value
    {
        get
        {
            ReadPreamble();

            var rotation = _cachedRotationValue;

            if (rotation == null) return Matrix3D.Identity;

            var quaternion = rotation.InternalQuaternion;
            Point3D center = new(_cachedCenterXValue, _cachedCenterYValue, _cachedCenterZValue);

            return Matrix3D.CreateRotationMatrix(ref quaternion, ref center);
        }
    }


    internal override void Append(ref Matrix3D matrix)
    {
        matrix *= Value;
    }
}