// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: 3D positional light base class implementation.
//
//              See spec at http://avalon/medialayer/Specifications/Avalon3D%20API%20Spec.mht
//
//

namespace System.Windows.Media.Media3D;

public abstract partial class PointLightBase : Light
{
    // Prevent 3rd parties from extending this abstract base class.
    internal PointLightBase()
    {
    }
}