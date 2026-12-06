// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//

using System.Windows.Media.Animation;
using System.Windows.Media.Composition;
using MS.Internal.Media3D;

namespace System.Windows.Media.Media3D;

[Localizability(LocalizationCategory.None,
    Readability = Readability.Unreadable)] // cannot be read & localized as string        
public abstract partial class Geometry3D : Animatable, DUCE.IResource
{
    // Prevent 3rd parties from extending this abstract base class.
    internal Geometry3D()
    {
    }


    public abstract Rect3D Bounds { get; }


    // NOTE: Geometry3D hit testing takes the rayParams in the outer space of the
    //       Geometry3D.  That is, RayHitTest() will apply this geometry's 
    //       transform to the ray for the caller.
    //
    //       This is different than Visual hit testing which does not transform
    //       the hit testing parameters by the Visual's transform.
    internal void RayHitTest(RayHitTestParameters rayParams, FaceType facesToHit)
    {
        Debug.Assert(facesToHit != FaceType.None,
            "Caller should make sure we're trying to hit something");

        var bounds = Bounds;

        if (bounds.IsEmpty) return;

        // Geometry3D's do not yet support a Transform property
        //
        // Transform3D transform = Transform;
        // rayParams.PushTransform(transform);


        rayParams.GetLocalLine(out var origin, out var direction);

        if (LineUtil.ComputeLineBoxIntersection(ref origin, ref direction, ref bounds, rayParams.IsRay))
            RayHitTestCore(rayParams, facesToHit);

        // Geometry3D's do not yet support a Transform property
        //
        // rayParams.PopTransform(transform);
    }

    internal abstract void RayHitTestCore(RayHitTestParameters rayParams, FaceType hitTestableFaces);
}