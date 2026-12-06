// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: 3D directional light implementation.
//
//              See spec at http://avalon/medialayer/Specifications/Avalon3D%20API%20Spec.mht
//
//

namespace System.Windows.Media.Media3D;

public sealed partial class DirectionalLight : Light
{
    public DirectionalLight()
    {
    }

    public DirectionalLight(Color diffuseColor, Vector3D direction)
    {
        Color = diffuseColor;
        Direction = direction;
    }
}