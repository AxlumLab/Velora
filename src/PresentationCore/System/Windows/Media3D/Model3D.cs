// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: 3D model implementation. 
//
//              See spec at http://avalon/medialayer/Specifications/Avalon3D%20API%20Spec.mht 
//
//

using System.Windows.Media.Animation;
using MS.Internal.Media3D;

namespace System.Windows.Media.Media3D;

[Localizability(LocalizationCategory.None,
    Readability = Readability.Unreadable)] // cannot be read & localized as string
public abstract partial class Model3D : Animatable
{
    // Prevent 3rd parties from extending this abstract base class.
    internal Model3D()
    {
    }


    public Rect3D Bounds
    {
        get
        {
            ReadPreamble();

            return CalculateSubgraphBoundsOuterSpace();
        }
    }


    // NOTE: Model3D hit testing takes the rayParams in the outer space of the
    //       Model3D.  That is, RayHitTest() will apply this model's transform 
    //       to the ray for the caller.
    //
    //       This is different than Visual hit testing which does not transform
    //       the hit testing parameters by the Visual's transform.
    internal void RayHitTest(RayHitTestParameters rayParams)
    {
        var transform = Transform;

        rayParams.PushModelTransform(transform);
        RayHitTestCore(rayParams);
        rayParams.PopTransform(transform);
    }

    internal abstract void RayHitTestCore(RayHitTestParameters rayParams);

    internal Rect3D CalculateSubgraphBoundsOuterSpace()
    {
        var innerBounds = CalculateSubgraphBoundsInnerSpace();

        return M3DUtil.ComputeTransformedAxisAlignedBoundingBox(ref innerBounds, Transform);
    }

    internal abstract Rect3D CalculateSubgraphBoundsInnerSpace();
}