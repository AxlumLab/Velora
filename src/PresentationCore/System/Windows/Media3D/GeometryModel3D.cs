// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: 3D geometry primitive implementation.
//
//              See spec at http://avalon/medialayer/Specifications/Avalon3D%20API%20Spec.mht
//
//

using MS.Internal.Media3D;

namespace System.Windows.Media.Media3D;

public sealed partial class GeometryModel3D : Model3D
{
    public GeometryModel3D()
    {
    }

    public GeometryModel3D(Geometry3D geometry, Material material)
    {
        Geometry = geometry;
        Material = material;
    }


    internal override Rect3D CalculateSubgraphBoundsInnerSpace()
    {
        var geometry = Geometry;

        if (geometry == null) return Rect3D.Empty;

        return geometry.Bounds;
    }

    internal override void RayHitTestCore(RayHitTestParameters rayParams)
    {
        var geometry = Geometry;

        if (geometry != null)
        {
            // If our Geometry3D hit test intersects anything we should return "this" Model3D
            // as the HitTestResult.ModelHit.
            rayParams.CurrentModel = this;

            var facesToHit = FaceType.None;

            if (Material != null) facesToHit |= FaceType.Front;

            if (BackMaterial != null) facesToHit |= FaceType.Back;

            if (facesToHit != FaceType.None) geometry.RayHitTest(rayParams, facesToHit);
        }
    }

    internal void MaterialPropertyChangedHook(DependencyPropertyChangedEventArgs e)
    {
    }

    internal void BackMaterialPropertyChangedHook(DependencyPropertyChangedEventArgs e)
    {
        MaterialPropertyChangedHook(e);
    }
}