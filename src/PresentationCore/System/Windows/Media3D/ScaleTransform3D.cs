// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: 3D scale transformation.
//
//              See spec at http://avalon/medialayer/Specifications/Avalon3D%20API%20Spec.mht
//
//

namespace System.Windows.Media.Media3D;

public sealed partial class ScaleTransform3D : AffineTransform3D
{
    public ScaleTransform3D()
    {
    }

    public ScaleTransform3D(Vector3D scale)
    {
        ScaleX = scale.X;
        ScaleY = scale.Y;
        ScaleZ = scale.Z;
    }


    public ScaleTransform3D(double scaleX, double scaleY, double scaleZ)
    {
        ScaleX = scaleX;
        ScaleY = scaleY;
        ScaleZ = scaleZ;
    }

    public ScaleTransform3D(Vector3D scale, Point3D center)
    {
        ScaleX = scale.X;
        ScaleY = scale.Y;
        ScaleZ = scale.Z;
        CenterX = center.X;
        CenterY = center.Y;
        CenterZ = center.Z;
    }

    public ScaleTransform3D(double scaleX, double scaleY, double scaleZ, double centerX, double centerY, double centerZ)
    {
        ScaleX = scaleX;
        ScaleY = scaleY;
        ScaleZ = scaleZ;
        CenterX = centerX;
        CenterY = centerY;
        CenterZ = centerZ;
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
        Vector3D scale = new(_cachedScaleXValue, _cachedScaleYValue, _cachedScaleZValue);

        if (_cachedCenterXValue == 0.0 && _cachedCenterYValue == 0.0 && _cachedCenterZValue == 0.0)
            matrix.Scale(scale);
        else
            matrix.ScaleAt(scale, new Point3D(_cachedCenterXValue, _cachedCenterYValue, _cachedCenterZValue));
    }
}