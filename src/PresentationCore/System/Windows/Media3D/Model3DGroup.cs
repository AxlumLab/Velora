// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: 3D model collection.
//
//              See spec at http://avalon/medialayer/Specifications/Avalon3D%20API%20Spec.mht
//
//

using System.Windows.Markup;

namespace System.Windows.Media.Media3D;

[ContentProperty("Children")]
public sealed partial class Model3DGroup : Model3D
{
    private static Model3DGroup s_empty;


    // named EmptyGroup not to collide with public Model3D.Empty
    internal static Model3DGroup EmptyGroup
    {
        get
        {
            if (s_empty == null)
            {
                s_empty = new Model3DGroup();
                s_empty.Freeze();
            }

            return s_empty;
        }
    }

    internal override void RayHitTestCore(
        RayHitTestParameters rayParams)
    {
        var children = Children;

        if (children == null) return;

        for (var i = children.Count - 1; i >= 0; i--)
        {
            var child = children.Internal_GetItem(i);

            // Perform the hit-test against the child.
            child.RayHitTest(rayParams);
        }
    }

    internal override Rect3D CalculateSubgraphBoundsInnerSpace()
    {
        var children = Children;

        if (children == null) return Rect3D.Empty;

        var bounds = Rect3D.Empty;

        for (int i = 0, count = children.Count; i < count; i++)
        {
            var child = children.Internal_GetItem(i);

            // Calls CSBOS rather than Bounds to avoid ReadPreamble.
            bounds.Union(child.CalculateSubgraphBoundsOuterSpace());
        }

        return bounds;
    }
}