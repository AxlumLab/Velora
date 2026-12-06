// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:  A rotation in 3-space defined by a Quaternion.
//              
//

namespace System.Windows.Media.Media3D;

public partial class QuaternionRotation3D
{
    public QuaternionRotation3D()
    {
    }

    public QuaternionRotation3D(Quaternion quaternion)
    {
        Quaternion = quaternion;
    }


    // Used by animation to get a snapshot of the current rotational
    // configuration for interpolation in Rotation3DAnimations.
    internal override Quaternion InternalQuaternion => _cachedQuaternionValue;
}