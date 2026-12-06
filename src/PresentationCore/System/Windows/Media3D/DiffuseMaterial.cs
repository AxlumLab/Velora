// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: 3D diffuse material
//

namespace System.Windows.Media.Media3D;

public sealed partial class DiffuseMaterial : Material
{
    public DiffuseMaterial()
    {
    }

    public DiffuseMaterial(Brush brush)
    {
        Brush = brush;
    }
}