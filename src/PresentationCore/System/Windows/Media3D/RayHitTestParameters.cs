// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//

using MS.Internal.Media3D;

namespace System.Windows.Media.Media3D;

public sealed class RayHitTestParameters : HitTestParameters3D
{
    private readonly List<RayHitTestResult> results = new();

    // 'true' if this is a ray hit test, 'false' if the ray has become a line


    public RayHitTestParameters(Point3D origin, Vector3D direction)
    {
        Origin = origin;
        Direction = direction;
        IsRay = true;
    }


    public Point3D Origin { get; }

    public Vector3D Direction { get; }


    internal bool IsRay { get; private set; }


    internal void ReportResult(
        MeshGeometry3D meshHit,
        Point3D pointHit,
        double distanceToRayOrigin,
        int vertexIndex1,
        int vertexIndex2,
        int vertexIndex3,
        Point barycentric)
    {
        results.Add(new RayMeshGeometry3DHitTestResult(
            CurrentVisual,
            CurrentModel,
            meshHit,
            pointHit,
            distanceToRayOrigin,
            vertexIndex1,
            vertexIndex2,
            vertexIndex3,
            barycentric));
    }

    internal HitTestResultBehavior RaiseCallback(HitTestResultCallback resultCallback,
        HitTestFilterCallback filterCallback,
        HitTestResultBehavior lastResult)
    {
        return RaiseCallback(resultCallback, filterCallback, lastResult, 0.0);
    }

    internal HitTestResultBehavior RaiseCallback(HitTestResultCallback resultCallback,
        HitTestFilterCallback filterCallback,
        HitTestResultBehavior lastResult,
        double distanceAdjustment)
    {
        results.Sort(RayHitTestResult.CompareByDistanceToRayOrigin);

        for (int i = 0, count = results.Count; i < count; i++)
        {
            var result = results[i];

            result.SetDistanceToRayOrigin(result.DistanceToRayOrigin + distanceAdjustment);

            if (result.VisualHit is Viewport2DVisual3D viewport2DVisual3D)
            {
                var viewport2DVisual3DChild = viewport2DVisual3D.Visual;

                if (viewport2DVisual3DChild != null)
                    if (Viewport2DVisual3D.GetIntersectionInfo(result, out var intersectionPoint))
                    {
                        // convert the resulting point to visual coordinates
                        var visualPoint =
                            Viewport2DVisual3D.TextureCoordsToVisualCoords(intersectionPoint, viewport2DVisual3DChild);
                        var gt = viewport2DVisual3DChild.TransformToOuterSpace().Inverse;

                        if (gt != null && gt.TryTransform(visualPoint, out var pointOnChild))
                        {
                            var behavior2D = viewport2DVisual3DChild.HitTestPoint(filterCallback,
                                resultCallback,
                                new PointHitTestParameters(pointOnChild));

                            if (behavior2D == HitTestResultBehavior.Stop) return HitTestResultBehavior.Stop;
                        }
                    }
            }

            var behavior = resultCallback(results[i]);

            if (behavior == HitTestResultBehavior.Stop) return HitTestResultBehavior.Stop;
        }

        return lastResult;
    }

    // Gets the hit testing line/ray specified as an origin and direction in
    // the current local space.
    internal void GetLocalLine(out Point3D origin, out Vector3D direction)
    {
        origin = Origin;
        direction = Direction;

        var isRay = true;

        if (HasWorldTransformMatrix) LineUtil.Transform(WorldTransformMatrix, ref origin, ref direction, out isRay);

        // At any point along the tree walk we may encounter a transform that turns the ray into
        // a line and if so we must stay a line
        IsRay &= isRay;
    }

    internal void ClearResults()
    {
        results?.Clear();
    }
}