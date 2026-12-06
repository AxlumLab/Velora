// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: Implementation of the class Geometry
//
//

using System.ComponentModel;
using System.Windows.Media.Animation;
using System.Windows.Media.Composition;
using MS.Internal;
using MS.Win32.PresentationCore;

namespace System.Windows.Media;

[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public abstract partial class Geometry : Animatable, DUCE.IResource
{
    private const double c_tolerance = 0.25;

    private static readonly PathGeometryData s_emptyPathGeometryData = MakeEmptyPathGeometryData();

    internal Geometry()
    {
    }


    public static Geometry Empty { get; } = MakeEmptyGeometry();

    public virtual Rect Bounds =>
        PathGeometry.GetPathBounds(
            GetPathGeometryData(),
            null, // pen
            Matrix.Identity,
            StandardFlatteningTolerance,
            ToleranceType.Absolute,
            false); // Do not skip non-fillable figures

    public static double StandardFlatteningTolerance => c_tolerance;


    public virtual Rect GetRenderBounds(Pen pen, double tolerance, ToleranceType type)
    {
        ReadPreamble();

        var matrix = Matrix.Identity;
        return GetBoundsInternal(pen, matrix, tolerance, type);
    }

    public Rect GetRenderBounds(Pen pen)
    {
        ReadPreamble();

        var matrix = Matrix.Identity;
        return GetBoundsInternal(pen, matrix, StandardFlatteningTolerance, ToleranceType.Absolute);
    }


    internal virtual bool AreClose(Geometry geometry)
    {
        return false;
    }

    internal virtual Rect GetBoundsInternal(Pen pen, Matrix matrix, double tolerance, ToleranceType type)
    {
        if (IsObviouslyEmpty()) return Rect.Empty;

        var pathData = GetPathGeometryData();

        return PathGeometry.GetPathBounds(
            pathData,
            pen,
            matrix,
            tolerance,
            type,
            true);
    }

    internal Rect GetBoundsInternal(Pen pen, Matrix matrix)
    {
        return GetBoundsInternal(pen, matrix, StandardFlatteningTolerance, ToleranceType.Absolute);
    }


    internal static unsafe Rect GetBoundsHelper(
        Pen pen,
        Matrix* pWorldMatrix,
        Point* pPoints,
        byte* pTypes,
        uint pointCount,
        uint segmentCount,
        Matrix* pGeometryMatrix,
        double tolerance,
        ToleranceType type,
        bool fSkipHollows)
    {
#if WPF_XPLAT
        if (pPoints == null || pointCount == 0) return Rect.Empty;

        var combined = pGeometryMatrix != null ? *pGeometryMatrix * *pWorldMatrix : *pWorldMatrix;
        var minX = double.PositiveInfinity;
        var minY = double.PositiveInfinity;
        var maxX = double.NegativeInfinity;
        var maxY = double.NegativeInfinity;
        for (uint i = 0; i < pointCount; i++)
        {
            var pt = combined.Transform(pPoints[i]);
            if (double.IsNaN(pt.X) || double.IsNaN(pt.Y)) return Rect.Empty;
            if (pt.X < minX) minX = pt.X;
            if (pt.Y < minY) minY = pt.Y;
            if (pt.X > maxX) maxX = pt.X;
            if (pt.Y > maxY) maxY = pt.Y;
        }

        Rect result = new(minX, minY, maxX - minX, maxY - minY);
        if (Pen.ContributesToBounds(pen))
        {
            var inflate = Math.Max(0.0, pen.Thickness * 0.5);
            result.Inflate(inflate, inflate);
        }

        return result;
#else
        MIL_PEN_DATA penData;
        double[] dashArray = null;

        // If the pen contributes to the bounds, populate the CMD struct
        bool fPenContributesToBounds = Pen.ContributesToBounds(pen);

        if (fPenContributesToBounds)
        {
            pen.GetBasicPenData(&penData, out dashArray);
        }

        MilMatrix3x2D geometryMatrix;
        if (pGeometryMatrix != null)
        {
            geometryMatrix = CompositionResourceManager.MatrixToMilMatrix3x2D(ref (*pGeometryMatrix));
        }

        Debug.Assert(pWorldMatrix != null);
        MilMatrix3x2D worldMatrix =
            CompositionResourceManager.MatrixToMilMatrix3x2D(ref (*pWorldMatrix));

        Rect bounds;

        fixed (double *pDashArray = dashArray)
        {
            int hr = MilCoreApi.MilUtility_PolygonBounds(
                &worldMatrix,
                (fPenContributesToBounds) ? &penData : null,
                (dashArray == null) ? null : pDashArray,
                pPoints,
                pTypes,
                pointCount,
                segmentCount,
                (pGeometryMatrix == null) ? null : &geometryMatrix,
                tolerance,
                type == ToleranceType.Relative,
                fSkipHollows,
                &bounds
            );

            if (hr == (int)MILErrors.WGXERR_BADNUMBER)
            {
                // When we encounter NaNs in the renderer, we absorb the error and draw
                // nothing. To be consistent, we report that the geometry has empty bounds.
                bounds = Rect.Empty;
            }
            else
            {
                HRESULT.Check(hr);
            }
        }

        return bounds;
#endif
    }

    internal virtual void TransformPropertyChangedHook(DependencyPropertyChangedEventArgs e)
    {
        // Do nothing here -- Overriden by PathGeometry to clear cached bounds.
    }

    internal Geometry GetTransformedCopy(Transform transform)
    {
        var copy = Clone();
        var internalTransform = Transform;

        if (transform != null && !transform.IsIdentity)
        {
            if (internalTransform == null || internalTransform.IsIdentity)
                copy.Transform = transform;
            else
                copy.Transform = new MatrixTransform(internalTransform.Value * transform.Value);
        }

        return copy;
    }


    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeTransform()
    {
        var transform = Transform;
        return transform != null && !transform.IsIdentity;
    }


    public virtual double GetArea(double tolerance, ToleranceType type)
    {
        ReadPreamble();

        if (IsObviouslyEmpty()) return 0;

        var pathData = GetPathGeometryData();

        if (pathData.IsEmpty()) return 0;

        double area;

        unsafe
        {
            // Call the core method on the path data
            fixed (byte* pbPathData = pathData.SerializedData)
            {
                Debug.Assert(pbPathData != (byte*)0);

                var hr = MilCoreApi.MilUtility_GeometryGetArea(
                    pathData.FillRule,
                    pbPathData,
                    pathData.Size,
                    &pathData.Matrix,
                    tolerance,
                    type == ToleranceType.Relative,
                    &area);

                if (hr == (int)MILErrors.WGXERR_BADNUMBER)
                    // When we encounter NaNs in the renderer, we absorb the error and draw
                    // nothing. To be consistent, we report that the geometry has 0 area.
                    area = 0.0;
                else
                    HRESULT.Check(hr);
            }
        }

        return area;
    }

    public double GetArea()
    {
        return GetArea(StandardFlatteningTolerance, ToleranceType.Absolute);
    }

    public abstract bool IsEmpty();

    public abstract bool MayHaveCurves();


    public bool FillContains(Point hitPoint, double tolerance, ToleranceType type)
    {
        return ContainsInternal(null, hitPoint, tolerance, type);
    }

    public bool FillContains(Point hitPoint)
    {
        return ContainsInternal(null, hitPoint, StandardFlatteningTolerance, ToleranceType.Absolute);
    }

    public bool StrokeContains(Pen pen, Point hitPoint, double tolerance, ToleranceType type)
    {
        if (pen == null) return false;

        return ContainsInternal(pen, hitPoint, tolerance, type);
    }

    internal virtual bool ContainsInternal(Pen pen, Point hitPoint, double tolerance, ToleranceType type)
    {
#if WPF_XPLAT
        if (IsObviouslyEmpty()) return false;
        var bounds = Bounds;
        if (bounds.IsEmpty) return false;
        if (pen != null)
        {
            var inflate = Math.Max(0.5, pen.Thickness * 0.5);
            bounds.Inflate(inflate, inflate);
        }

        return bounds.Contains(hitPoint);
#else
        if (IsObviouslyEmpty())
        {
            return false;
        }

        PathGeometryData pathData = GetPathGeometryData();

        if (pathData.IsEmpty())
        {
            return false;
        }

        bool contains = false;

        unsafe
        {   
            MIL_PEN_DATA penData;
            double[] dashArray = null;

            // If we have a pen, populate the CMD struct
            pen?.GetBasicPenData(&penData, out dashArray);

            fixed (byte* pbPathData = pathData.SerializedData)
            {
                Debug.Assert(pbPathData != (byte*)0);

                fixed (double * dashArrayFixed = dashArray)
                {
                    int hr = MilCoreApi.MilUtility_PathGeometryHitTest(
                            &pathData.Matrix,
                            (pen == null) ? null : &penData,
                            dashArrayFixed,
                            pathData.FillRule,
                            pbPathData,
                            pathData.Size,
                            tolerance,
                            type == ToleranceType.Relative,
                            &hitPoint,
                            out contains);

                    if (hr == (int)MILErrors.WGXERR_BADNUMBER)
                    {
                        // When we encounter NaNs in the renderer, we absorb the error and draw
                        // nothing. To be consistent, we report that the geometry is never hittable.
                        contains = false;
                    }
                    else
                    {
                        HRESULT.Check(hr);
                    }
                }
            }
        }

        return contains;
#endif
    }

    internal unsafe bool ContainsInternal(Pen pen, Point hitPoint, double tolerance, ToleranceType type,
        Point* pPoints, uint pointCount, byte* pTypes, uint typeCount)
    {
#if WPF_XPLAT
        if (pPoints == null || pointCount == 0) return false;
        var matrix = Transform != null ? Transform.Value : Matrix.Identity;
        var minX = double.PositiveInfinity;
        var minY = double.PositiveInfinity;
        var maxX = double.NegativeInfinity;
        var maxY = double.NegativeInfinity;
        for (uint i = 0; i < pointCount; i++)
        {
            var pt = matrix.Transform(pPoints[i]);
            if (double.IsNaN(pt.X) || double.IsNaN(pt.Y)) return false;
            if (pt.X < minX) minX = pt.X;
            if (pt.Y < minY) minY = pt.Y;
            if (pt.X > maxX) maxX = pt.X;
            if (pt.Y > maxY) maxY = pt.Y;
        }

        Rect rect = new(minX, minY, maxX - minX, maxY - minY);
        if (pen != null)
        {
            var inflate = Math.Max(0.5, pen.Thickness * 0.5);
            rect.Inflate(inflate, inflate);
        }

        return rect.Contains(hitPoint);
#else
        bool contains = false;

        MilMatrix3x2D matrix = CompositionResourceManager.TransformToMilMatrix3x2D(Transform);

        MIL_PEN_DATA penData;
        double[] dashArray = null;

        pen?.GetBasicPenData(&penData, out dashArray);

        fixed (double *dashArrayFixed = dashArray)
        {
            int hr = MilCoreApi.MilUtility_PolygonHitTest(
                    &matrix,
                    (pen == null) ? null : &penData,
                    dashArrayFixed,
                    pPoints,
                    pTypes,
                    pointCount,
                    typeCount,
                    tolerance,
                    type == ToleranceType.Relative,
                    &hitPoint,
                    out contains);

            if (hr == (int)MILErrors.WGXERR_BADNUMBER)
            {
                // When we encounter NaNs in the renderer, we absorb the error and draw
                // nothing. To be consistent, we report that the geometry is never hittable.
                contains = false;
            }
            else
            {
                HRESULT.Check(hr);
            }
        }

        return contains;
#endif
    }

    public bool StrokeContains(Pen pen, Point hitPoint)
    {
        return StrokeContains(pen, hitPoint, StandardFlatteningTolerance, ToleranceType.Absolute);
    }

    public bool FillContains(Geometry geometry, double tolerance, ToleranceType type)
    {
        var detail = FillContainsWithDetail(geometry, tolerance, type);

        return detail == IntersectionDetail.FullyContains;
    }

    public bool FillContains(Geometry geometry)
    {
        return FillContains(geometry, StandardFlatteningTolerance, ToleranceType.Absolute);
    }

    public virtual IntersectionDetail FillContainsWithDetail(Geometry geometry, double tolerance, ToleranceType type)
    {
        ReadPreamble();

        if (IsObviouslyEmpty() || geometry == null || geometry.IsObviouslyEmpty()) return IntersectionDetail.Empty;

        return PathGeometry.HitTestWithPathGeometry(this, geometry, tolerance, type);
    }


    public IntersectionDetail FillContainsWithDetail(Geometry geometry)
    {
        return FillContainsWithDetail(geometry, StandardFlatteningTolerance, ToleranceType.Absolute);
    }

    public IntersectionDetail StrokeContainsWithDetail(Pen pen, Geometry geometry, double tolerance, ToleranceType type)
    {
        if (IsObviouslyEmpty() || geometry == null || geometry.IsObviouslyEmpty() || pen == null)
            return IntersectionDetail.Empty;

        var pathGeometry1 = GetWidenedPathGeometry(pen);

        return PathGeometry.HitTestWithPathGeometry(pathGeometry1, geometry, tolerance, type);
    }

    public IntersectionDetail StrokeContainsWithDetail(Pen pen, Geometry geometry)
    {
        return StrokeContainsWithDetail(pen, geometry, StandardFlatteningTolerance, ToleranceType.Absolute);
    }


    public virtual PathGeometry GetFlattenedPathGeometry(double tolerance, ToleranceType type)
    {
        ReadPreamble();

        if (IsObviouslyEmpty()) return new PathGeometry();

        var pathData = GetPathGeometryData();

        if (pathData.IsEmpty()) return new PathGeometry();

        PathGeometry resultGeometry = null;

        unsafe
        {
            fixed (byte* pbPathData = pathData.SerializedData)
            {
                Debug.Assert(pbPathData != (byte*)0);

                var fillRule = FillRule.Nonzero;

                PathGeometry.FigureList list = new();

                var hr = UnsafeNativeMethods.MilCoreApi.MilUtility_PathGeometryFlatten(
                    &pathData.Matrix,
                    pathData.FillRule,
                    pbPathData,
                    pathData.Size,
                    tolerance,
                    type == ToleranceType.Relative,
                    list.AddFigureToList,
                    out fillRule);

                if (hr == (int)MILErrors.WGXERR_BADNUMBER)
                {
                    // When we encounter NaNs in the renderer, we absorb the error and draw
                    // nothing. To be consistent, we return an empty geometry.
                    resultGeometry = new PathGeometry();
                }
                else
                {
                    HRESULT.Check(hr);

                    resultGeometry = new PathGeometry(list.Figures, fillRule, null);
                }
            }

            return resultGeometry;
        }
    }

    public PathGeometry GetFlattenedPathGeometry()
    {
        // Use the default tolerance interpreted as absolute
        return GetFlattenedPathGeometry(StandardFlatteningTolerance, ToleranceType.Absolute);
    }


    public virtual PathGeometry GetWidenedPathGeometry(Pen pen, double tolerance, ToleranceType type)
    {
        ReadPreamble();

        ArgumentNullException.ThrowIfNull(pen);

        if (IsObviouslyEmpty()) return new PathGeometry();

        var pathData = GetPathGeometryData();

        if (pathData.IsEmpty()) return new PathGeometry();

        PathGeometry resultGeometry = null;

        unsafe
        {
            MIL_PEN_DATA penData;

            pen.GetBasicPenData(&penData, out var dashArray);

            fixed (byte* pbPathData = pathData.SerializedData)
            {
                Debug.Assert(pbPathData != (byte*)0);

                var fillRule = FillRule.Nonzero;
                PathGeometry.FigureList list = new();

                int hr; //If we don't have dashArray, we call without it (its optional)
                if (dashArray is null)
                    hr = UnsafeNativeMethods.MilCoreApi.MilUtility_PathGeometryWiden(&penData,
                        null,
                        &pathData.Matrix,
                        pathData.FillRule,
                        pbPathData,
                        pathData.Size,
                        tolerance,
                        type == ToleranceType.Relative,
                        list.AddFigureToList,
                        out fillRule);
                else // Pin the dashArray and use it, if we have one.
                    fixed (double* ptrDashArray = dashArray)
                    {
                        hr = UnsafeNativeMethods.MilCoreApi.MilUtility_PathGeometryWiden(&penData,
                            ptrDashArray,
                            &pathData.Matrix,
                            pathData.FillRule,
                            pbPathData,
                            pathData.Size,
                            tolerance,
                            type == ToleranceType.Relative,
                            list.AddFigureToList,
                            out fillRule);
                    }

                if (hr == (int)MILErrors.WGXERR_BADNUMBER)
                {
                    // When we encounter NaNs in the renderer, we absorb the error and draw
                    // nothing. To be consistent, we return an empty geometry.
                    resultGeometry = new PathGeometry();
                }
                else
                {
                    HRESULT.Check(hr);

                    resultGeometry = new PathGeometry(list.Figures, fillRule, null);
                }

                return resultGeometry;
            }
        }
    }

    public PathGeometry GetWidenedPathGeometry(Pen pen)
    {
        // Use the default tolerance interpreted as absolute
        return GetWidenedPathGeometry(pen, StandardFlatteningTolerance, ToleranceType.Absolute);
    }


    public static PathGeometry Combine(
        Geometry geometry1,
        Geometry geometry2,
        GeometryCombineMode mode,
        Transform transform,
        double tolerance,
        ToleranceType type)
    {
        return PathGeometry.InternalCombine(geometry1, geometry2, mode, transform, tolerance, type);
    }

    public static PathGeometry Combine(
        Geometry geometry1,
        Geometry geometry2,
        GeometryCombineMode mode,
        Transform transform)
    {
        return PathGeometry.InternalCombine(
            geometry1,
            geometry2,
            mode,
            transform,
            StandardFlatteningTolerance,
            ToleranceType.Absolute);
    }


    public virtual PathGeometry GetOutlinedPathGeometry(double tolerance, ToleranceType type)
    {
        ReadPreamble();

        if (IsObviouslyEmpty()) return new PathGeometry();

        var pathData = GetPathGeometryData();

        if (pathData.IsEmpty()) return new PathGeometry();

        PathGeometry resultGeometry = null;

        unsafe
        {
            fixed (byte* pbPathData = pathData.SerializedData)
            {
                Invariant.Assert(pbPathData != (byte*)0);

                var fillRule = FillRule.Nonzero;
                PathGeometry.FigureList list = new();

                var hr = UnsafeNativeMethods.MilCoreApi.MilUtility_PathGeometryOutline(
                    &pathData.Matrix,
                    pathData.FillRule,
                    pbPathData,
                    pathData.Size,
                    tolerance,
                    type == ToleranceType.Relative,
                    list.AddFigureToList,
                    out fillRule);

                if (hr == (int)MILErrors.WGXERR_BADNUMBER)
                {
                    // When we encounter NaNs in the renderer, we absorb the error and draw
                    // nothing. To be consistent, we return an empty geometry.
                    resultGeometry = new PathGeometry();
                }
                else
                {
                    HRESULT.Check(hr);

                    resultGeometry = new PathGeometry(list.Figures, fillRule, null);
                }
            }
        }

        return resultGeometry;
    }

    public PathGeometry GetOutlinedPathGeometry()
    {
        return GetOutlinedPathGeometry(StandardFlatteningTolerance, ToleranceType.Absolute);
    }


    internal abstract PathGeometry GetAsPathGeometry();

    internal abstract PathGeometryData GetPathGeometryData();

    internal PathFigureCollection GetPathFigureCollection()
    {
        return GetTransformedFigureCollection(null);
    }

    // Get the combination of the internal transform with a given transform.
    // Return true if the result is nontrivial.
    internal Matrix GetCombinedMatrix(Transform transform)
    {
        var matrix = Matrix.Identity;
        var internalTransform = Transform;

        if (internalTransform != null && !internalTransform.IsIdentity)
        {
            matrix = internalTransform.Value;

            if (transform != null && !transform.IsIdentity) matrix *= transform.Value;
        }
        else if (transform != null && !transform.IsIdentity)
        {
            matrix = transform.Value;
        }

        return matrix;
    }

    internal abstract PathFigureCollection GetTransformedFigureCollection(Transform transform);

    // This method is used for eliminating unnecessary work when the geometry is obviously empty.
    // For most Geometry types the definite IsEmpty() query is just as cheap.  The exceptions will 
    // be CombinedGeometry and GeometryGroup.
    internal virtual bool IsObviouslyEmpty()
    {
        return IsEmpty();
    }

    internal virtual bool CanSerializeToString()
    {
        return false;
    }

    internal static PathGeometryData GetEmptyPathGeometryData()
    {
        return s_emptyPathGeometryData;
    }


    private static PathGeometryData MakeEmptyPathGeometryData()
    {
        PathGeometryData data = new()
        {
            FillRule = FillRule.EvenOdd,
            Matrix = CompositionResourceManager.MatrixToMilMatrix3x2D(Matrix.Identity)
        };

        unsafe
        {
            var size = sizeof(MIL_PATHGEOMETRY);

            data.SerializedData = new byte[size];

            fixed (byte* pbData = data.SerializedData)
            {
                var pPathGeometry = (MIL_PATHGEOMETRY*)pbData;

                // implicitly set pPathGeometry->Flags = 0;
                pPathGeometry->FigureCount = 0;
                pPathGeometry->Size = (uint)size;
            }
        }

        return data;
    }

    private static Geometry MakeEmptyGeometry()
    {
        Geometry empty = new StreamGeometry();
        empty.Freeze();
        return empty;
    }

    internal struct PathGeometryData
    {
        internal bool IsEmpty()
        {
            if (SerializedData == null || SerializedData.Length <= 0) return true;

            unsafe
            {
                fixed (byte* pbPathData = SerializedData)
                {
                    var pPathGeometry = (MIL_PATHGEOMETRY*)pbPathData;

                    return pPathGeometry->FigureCount <= 0;
                }
            }
        }

        internal FillRule FillRule;
        internal MilMatrix3x2D Matrix;
        internal byte[] SerializedData;

        internal uint Size
        {
            get
            {
                if (SerializedData == null || SerializedData.Length <= 0) return 0;

                unsafe
                {
                    fixed (byte* pbPathData = SerializedData)
                    {
                        var pPathGeometryData = (MIL_PATHGEOMETRY*)pbPathData;
                        var size = pPathGeometryData == null ? 0 : pPathGeometryData->Size;

                        Invariant.Assert(size <= (uint)SerializedData.Length);

                        return size;
                    }
                }
            }
        }
    }
}