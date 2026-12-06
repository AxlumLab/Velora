// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

namespace System.Windows.Media.Media3D;

public abstract partial class ProjectionCamera : Camera
{
    internal ProjectionCamera()
    {
    }


    internal override Matrix3D GetViewMatrix()
    {
        var position = Position;
        var lookDirection = LookDirection;
        var upDirection = UpDirection;

        return CreateViewMatrix(Transform, ref position, ref lookDirection, ref upDirection);
    }

    // Transfrom that moves the world to a camera coordinate system
    // where the camera is at the origin looking down the negative z
    // axis and y is up.
    //
    // NOTE: We consider camera.Transform to be part of the view matrix.
    //
    internal static Matrix3D CreateViewMatrix(Transform3D transform, ref Point3D position, ref Vector3D lookDirection,
        ref Vector3D upDirection)
    {
        var zaxis = -lookDirection;
        zaxis.Normalize();

        var xaxis = Vector3D.CrossProduct(upDirection, zaxis);
        xaxis.Normalize();

        var yaxis = Vector3D.CrossProduct(zaxis, xaxis);

        var positionVec = (Vector3D)position;
        var cx = -Vector3D.DotProduct(xaxis, positionVec);
        var cy = -Vector3D.DotProduct(yaxis, positionVec);
        var cz = -Vector3D.DotProduct(zaxis, positionVec);

        Matrix3D viewMatrix = new(
            xaxis.X, yaxis.X, zaxis.X, 0,
            xaxis.Y, yaxis.Y, zaxis.Y, 0,
            xaxis.Z, yaxis.Z, zaxis.Z, 0,
            cx, cy, cz, 1);

        PrependInverseTransform(transform, ref viewMatrix);

        return viewMatrix;
    }
}