// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: 3D spot light implementation.
//
//              See spec at http://avalon/medialayer/Specifications/Avalon3D%20API%20Spec.mht
//
//

namespace System.Windows.Media.Media3D;

public sealed partial class SpotLight : PointLightBase
{
    public SpotLight(Color diffuseColor, Point3D position, Vector3D direction,
        double outerConeAngle, double innerConeAngle) : this()
    {
        // Set PointLightBase properties
        Color = diffuseColor;
        Position = position;

        // Set SpotLight properties
        Direction = direction;
        OuterConeAngle = outerConeAngle;
        InnerConeAngle = innerConeAngle;
    }

    public SpotLight()
    {
    }
}