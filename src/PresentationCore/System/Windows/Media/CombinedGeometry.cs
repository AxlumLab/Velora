// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: Implementation of CombinedGeometry
//
//      2004/11/11-Michka
//          Created it
//

namespace System.Windows.Media;

public sealed partial class CombinedGeometry : Geometry
{
    public CombinedGeometry()
    {
    }

    public CombinedGeometry(
        Geometry geometry1,
        Geometry geometry2
    )
    {
        Geometry1 = geometry1;
        Geometry2 = geometry2;
    }

    public CombinedGeometry(
        GeometryCombineMode geometryCombineMode,
        Geometry geometry1,
        Geometry geometry2
    )
    {
        GeometryCombineMode = geometryCombineMode;
        Geometry1 = geometry1;
        Geometry2 = geometry2;
    }

    public CombinedGeometry(
        GeometryCombineMode geometryCombineMode,
        Geometry geometry1,
        Geometry geometry2,
        Transform transform)
    {
        GeometryCombineMode = geometryCombineMode;
        Geometry1 = geometry1;
        Geometry2 = geometry2;
        Transform = transform;
    }


    public override Rect Bounds
    {
        get
        {
            ReadPreamble();

            // GetAsPathGeometry() checks if the geometry is valid
            return GetAsPathGeometry().Bounds;
        }
    }

    internal override Rect GetBoundsInternal(Pen pen, Matrix matrix, double tolerance, ToleranceType type)
    {
        if (IsObviouslyEmpty()) return Rect.Empty;

        return GetAsPathGeometry().GetBoundsInternal(pen, matrix, tolerance, type);
    }

    internal override bool ContainsInternal(Pen pen, Point hitPoint, double tolerance, ToleranceType type)
    {
        if (pen == null)
        {
            ReadPreamble();

            // Hit the two operands
            var hit1 = false;
            var hit2 = false;

            var transform = Transform;
            if (transform != null && !transform.IsIdentity)
            {
                // Inverse-transform the hit point
                var matrix = transform.Value;
                if (matrix.HasInverse)
                {
                    matrix.Invert();
                    hitPoint *= matrix;
                }
                else
                {
                    // The matrix will collapse the geometry to nothing, containing nothing 
                    return false;
                }
            }

            var geometry1 = Geometry1;
            var geometry2 = Geometry2;
            if (geometry1 != null) hit1 = geometry1.ContainsInternal(pen, hitPoint, tolerance, type);
            if (geometry2 != null) hit2 = geometry2.ContainsInternal(pen, hitPoint, tolerance, type);

            // Determine containment according to the theoretical definition
            switch (GeometryCombineMode)
            {
                case GeometryCombineMode.Union:
                    return hit1 || hit2;

                case GeometryCombineMode.Intersect:
                    return hit1 && hit2;

                case GeometryCombineMode.Exclude:
                    return hit1 && !hit2;

                case GeometryCombineMode.Xor:
                    return hit1 != hit2;
            }

            // We should have returned from one of the cases
            Debug.Assert(false);
            return false;
        }

        // pen != null
        return base.ContainsInternal(pen, hitPoint, tolerance, type);
    }


    public override double GetArea(double tolerance, ToleranceType type)
    {
        ReadPreamble();

        // Potential speedup, to be done if proved important:  As the result of a Combine
        // operation, the result of GetAsPathGeometry() is guaranteed to be organized into
        // flattened well oriented figures.  Its area can therefore be computed much faster
        // without the heavy machinary of CArea.  This will require writing an internal 
        // CShapeBase::GetRawArea method, and a utility to invoke it.  For now:
        return GetAsPathGeometry().GetArea(tolerance, type);
    }


    internal override PathFigureCollection GetTransformedFigureCollection(Transform transform)
    {
        return GetAsPathGeometry().GetTransformedFigureCollection(transform);
    }

    internal override PathGeometryData GetPathGeometryData()
    {
        if (IsObviouslyEmpty()) return GetEmptyPathGeometryData();

        var pathGeometry = GetAsPathGeometry();

        return pathGeometry.GetPathGeometryData();
    }

    internal override PathGeometry GetAsPathGeometry()
    {
        // Get the operands, interpreting null as empty PathGeometry
        var g1 = Geometry1;
        var g2 = Geometry2;
        var geometry1 = g1 == null ? new PathGeometry() : g1.GetAsPathGeometry();

        Geometry geometry2 = g2 == null ? new PathGeometry() : g2.GetAsPathGeometry();

        // Combine them and return the result
        return Combine(geometry1, geometry2, GeometryCombineMode, Transform);
    }


    public override bool IsEmpty()
    {
        return GetAsPathGeometry().IsEmpty();
    }

    internal override bool IsObviouslyEmpty()
    {
        // See which operand is obviously empty
        var geometry1 = Geometry1;
        var geometry2 = Geometry2;
        var empty1 = geometry1 == null || geometry1.IsObviouslyEmpty();
        var empty2 = geometry2 == null || geometry2.IsObviouslyEmpty();

        // Depending on the operation -- 
        if (GeometryCombineMode == GeometryCombineMode.Intersect) return empty1 || empty2;

        if (GeometryCombineMode == GeometryCombineMode.Exclude) return empty1;

        // Union or Xor
        return empty1 && empty2;
    }


    public override bool MayHaveCurves()
    {
        var geometry1 = Geometry1;
        var geometry2 = Geometry2;
        return (geometry1 != null && geometry1.MayHaveCurves())
               ||
               (geometry2 != null && geometry2.MayHaveCurves());
    }
}