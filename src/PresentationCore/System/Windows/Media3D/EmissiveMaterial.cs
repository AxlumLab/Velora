// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: 3D emissive material
//
//              See spec at *** FILL IN LATER ***
//

namespace System.Windows.Media.Media3D;

public sealed partial class EmissiveMaterial : Material
{
    public EmissiveMaterial()
    {
    }

    public EmissiveMaterial(Brush brush)
    {
        Brush = brush;
    }
}