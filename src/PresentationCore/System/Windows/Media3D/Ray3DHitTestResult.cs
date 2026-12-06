// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//

namespace System.Windows.Media.Media3D;

public abstract class RayHitTestResult : HitTestResult
{
    // Prevent 3rd parties from extending this abstract base class.
    internal RayHitTestResult(Visual3D visualHit, Model3D modelHit) : base(visualHit)
    {
        ModelHit = modelHit;
    }


    public new Visual3D VisualHit => (Visual3D)base.VisualHit;

    public Model3D ModelHit { get; }

    public abstract Point3D PointHit { get; }

    public abstract double DistanceToRayOrigin { get; }


    internal abstract void SetDistanceToRayOrigin(double distance);

    internal static int CompareByDistanceToRayOrigin(RayHitTestResult x, RayHitTestResult y)
    {
        return Math.Sign(x.DistanceToRayOrigin - y.DistanceToRayOrigin);
    }
}