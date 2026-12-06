// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

namespace System.Windows.Media.Media3D;

public partial class Rotation3D
{
    static Rotation3D()
    {
        // Create our singleton frozen instance
        Identity = new QuaternionRotation3D();
        Identity.Freeze();
    }

    // Prevent 3rd parties from extending this abstract base class
    internal Rotation3D()
    {
    }


    public static Rotation3D Identity { get; }


    // Used by animation to get a snapshot of the current rotational
    // configuration for interpolation in Rotation3DAnimations.
    internal abstract Quaternion InternalQuaternion { get; }
}