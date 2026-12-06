// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: 3D light implementation. 
//
//              See spec at http://avalon/medialayer/Specifications/Avalon3D%20API%20Spec.mht 
//
//

namespace System.Windows.Media.Media3D;

public abstract partial class Light : Model3D
{
    // Prevent 3rd parties from extending this abstract base class.
    internal Light()
    {
    }


    internal override void RayHitTestCore(RayHitTestParameters rayParams)
    {
        // Lights are considered to be part of the model graph, but they
        // have no geometry and therefore can not be hit tested.            
    }

    internal override Rect3D CalculateSubgraphBoundsInnerSpace()
    {
        // Lights are considered to be part of the model graph, but they
        // have no geometry and therefore no bounds.

        return Rect3D.Empty;
    }
}