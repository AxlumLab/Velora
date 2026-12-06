// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//

namespace System.Windows.Media.Media3D;

public sealed class RayMeshGeometry3DHitTestResult : RayHitTestResult
{
    private readonly Point _barycentricCoordinate;


    private double _distanceToRayOrigin; // Not readonly because it can be adjusted after construction.


    internal RayMeshGeometry3DHitTestResult(
        Visual3D visualHit,
        Model3D modelHit,
        MeshGeometry3D meshHit,
        Point3D pointHit,
        double distanceToRayOrigin,
        int vertexIndex1,
        int vertexIndex2,
        int vertexIndex3,
        Point barycentricCoordinate) : base(visualHit, modelHit)
    {
        MeshHit = meshHit;
        PointHit = pointHit;
        _distanceToRayOrigin = distanceToRayOrigin;
        VertexIndex1 = vertexIndex1;
        VertexIndex2 = vertexIndex2;
        VertexIndex3 = vertexIndex3;
        _barycentricCoordinate = barycentricCoordinate;
    }


    public override Point3D PointHit { get; }

    public override double DistanceToRayOrigin => _distanceToRayOrigin;

    public int VertexIndex1 { get; }

    public int VertexIndex2 { get; }

    public int VertexIndex3 { get; }

    public double VertexWeight1 => 1 - VertexWeight2 - VertexWeight3;

    public double VertexWeight2 => _barycentricCoordinate.X;

    public double VertexWeight3 => _barycentricCoordinate.Y;

    public MeshGeometry3D MeshHit { get; }


    internal override void SetDistanceToRayOrigin(double distance)
    {
        _distanceToRayOrigin = distance;
    }
}