// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Markup;
using System.Windows.Media.Composition;
using MS.Internal;
using UnsafeNativeMethods = MS.Win32.PresentationCore.UnsafeNativeMethods;

namespace System.Windows.Media;

[Flags]
internal enum PathGeometryInternalFlags
{
    None = 0x0,
    Invalid = 0x1,
    Dirty = 0x2,
    BoundsValid = 0x4
}

[ContentProperty("Figures")]
public sealed partial class PathGeometry : Geometry
{
    internal MilRectD _bounds; // Cached Bounds


    internal PathGeometryInternalFlags _flags = PathGeometryInternalFlags.None;

    public PathGeometry()
    {
    }

    public PathGeometry(IEnumerable<PathFigure> figures)
    {
        ArgumentNullException.ThrowIfNull(figures);

        foreach (var item in figures) Figures.Add(item);

        SetDirty();
    }

    public PathGeometry(IEnumerable<PathFigure> figures, FillRule fillRule, Transform transform)
    {
        Transform = transform;
        if (ValidateEnums.IsFillRuleValid(fillRule))
        {
            FillRule = fillRule;

            ArgumentNullException.ThrowIfNull(figures);

            foreach (var item in figures) Figures.Add(item);

            SetDirty();
        }
    }

    public override Rect Bounds
    {
        get
        {
            ReadPreamble();

            if (IsEmpty()) return Rect.Empty;

            if ((_flags & PathGeometryInternalFlags.BoundsValid) == 0)
            {
                // Update the cached bounds
                _bounds = GetPathBoundsAsRB(
                    GetPathGeometryData(),
                    null, // pen
                    Matrix.Identity,
                    StandardFlatteningTolerance,
                    ToleranceType.Absolute,
                    false); // Do not skip non-fillable figures

                _flags |= PathGeometryInternalFlags.BoundsValid;
            }

            return _bounds.AsRect;
        }
    }

    public static PathGeometry CreateFromGeometry(Geometry geometry)
    {
        if (geometry == null) return null;

        return geometry.GetAsPathGeometry();
    }

    internal static void ParsePathGeometryData(PathGeometryData pathData, CapacityStreamGeometryContext ctx)
    {
        if (pathData.IsEmpty()) return;

        unsafe
        {
            var currentOffset = 0;

            fixed (byte* pbData = pathData.SerializedData)
            {
                // This assert is a logical correctness test
                Debug.Assert(pathData.Size >= currentOffset + sizeof(MIL_PATHGEOMETRY));

                // ... while this assert tests "physical" correctness (i.e. are we running out of buffer).
                Invariant.Assert(pathData.SerializedData.Length >= currentOffset + sizeof(MIL_PATHGEOMETRY));

                var pPathGeometry = (MIL_PATHGEOMETRY*)pbData;

                // Move the current offset to after the Path's data
                currentOffset += sizeof(MIL_PATHGEOMETRY);

                // Are there any Figures to add?
                if (pPathGeometry->FigureCount > 0)
                {
                    // Allocate the correct number of Figures up front
                    ctx.SetFigureCount((int)pPathGeometry->FigureCount);

                    // ... and iterate on the Figures.
                    for (var i = 0; i < pPathGeometry->FigureCount; i++)
                    {
                        // We only expect well-formed data, but we should assert that we're not reading
                        // too much data.
                        Debug.Assert(pathData.SerializedData.Length >= currentOffset + sizeof(MIL_PATHFIGURE));

                        var pPathFigure = (MIL_PATHFIGURE*)(pbData + currentOffset);

                        // Move the current offset to the after of the Figure's data
                        currentOffset += sizeof(MIL_PATHFIGURE);

                        ctx.BeginFigure(pPathFigure->StartPoint,
                            (pPathFigure->Flags & MilPathFigureFlags.IsFillable) != 0,
                            (pPathFigure->Flags & MilPathFigureFlags.IsClosed) != 0);

                        if (pPathFigure->Count > 0)
                        {
                            // Allocate the correct number of Segments up front
                            ctx.SetSegmentCount((int)pPathFigure->Count);

                            // ... and iterate on the Segments.
                            for (var j = 0; j < pPathFigure->Count; j++)
                            {
                                // We only expect well-formed data, but we should assert that we're not reading too much data.
                                Debug.Assert(pathData.SerializedData.Length >= currentOffset + sizeof(MIL_SEGMENT));
                                Debug.Assert(pathData.Size >= currentOffset + sizeof(MIL_SEGMENT));

                                var pSegment = (MIL_SEGMENT*)(pbData + currentOffset);

                                switch (pSegment->Type)
                                {
                                    case MIL_SEGMENT_TYPE.MilSegmentLine:
                                    {
                                        // We only expect well-formed data, but we should assert that we're not reading too much data.
                                        Debug.Assert(pathData.SerializedData.Length >=
                                                     currentOffset + sizeof(MIL_SEGMENT_LINE));
                                        Debug.Assert(pathData.Size >= currentOffset + sizeof(MIL_SEGMENT_LINE));

                                        var pSegmentLine = (MIL_SEGMENT_LINE*)(pbData + currentOffset);

                                        ctx.LineTo(pSegmentLine->Point,
                                            (pSegmentLine->Flags & MILCoreSegFlags.SegIsAGap) == 0,
                                            (pSegmentLine->Flags & MILCoreSegFlags.SegSmoothJoin) != 0);

                                        currentOffset += sizeof(MIL_SEGMENT_LINE);
                                    }
                                        break;
                                    case MIL_SEGMENT_TYPE.MilSegmentBezier:
                                    {
                                        // We only expect well-formed data, but we should assert that we're not reading too much data.
                                        Debug.Assert(pathData.SerializedData.Length >=
                                                     currentOffset + sizeof(MIL_SEGMENT_BEZIER));
                                        Debug.Assert(pathData.Size >= currentOffset + sizeof(MIL_SEGMENT_BEZIER));

                                        var pSegmentBezier = (MIL_SEGMENT_BEZIER*)(pbData + currentOffset);

                                        ctx.BezierTo(pSegmentBezier->Point1,
                                            pSegmentBezier->Point2,
                                            pSegmentBezier->Point3,
                                            (pSegmentBezier->Flags & MILCoreSegFlags.SegIsAGap) == 0,
                                            (pSegmentBezier->Flags & MILCoreSegFlags.SegSmoothJoin) != 0);

                                        currentOffset += sizeof(MIL_SEGMENT_BEZIER);
                                    }
                                        break;
                                    case MIL_SEGMENT_TYPE.MilSegmentQuadraticBezier:
                                    {
                                        // We only expect well-formed data, but we should assert that we're not reading too much data.
                                        Debug.Assert(pathData.SerializedData.Length >=
                                                     currentOffset + sizeof(MIL_SEGMENT_QUADRATICBEZIER));
                                        Debug.Assert(pathData.Size >=
                                                     currentOffset + sizeof(MIL_SEGMENT_QUADRATICBEZIER));

                                        var pSegmentQuadraticBezier =
                                            (MIL_SEGMENT_QUADRATICBEZIER*)(pbData + currentOffset);

                                        ctx.QuadraticBezierTo(pSegmentQuadraticBezier->Point1,
                                            pSegmentQuadraticBezier->Point2,
                                            (pSegmentQuadraticBezier->Flags & MILCoreSegFlags.SegIsAGap) == 0,
                                            (pSegmentQuadraticBezier->Flags & MILCoreSegFlags.SegSmoothJoin) != 0);

                                        currentOffset += sizeof(MIL_SEGMENT_QUADRATICBEZIER);
                                    }
                                        break;
                                    case MIL_SEGMENT_TYPE.MilSegmentArc:
                                    {
                                        // We only expect well-formed data, but we should assert that we're not reading too much data.
                                        Debug.Assert(pathData.SerializedData.Length >=
                                                     currentOffset + sizeof(MIL_SEGMENT_ARC));
                                        Debug.Assert(pathData.Size >= currentOffset + sizeof(MIL_SEGMENT_ARC));

                                        var pSegmentArc = (MIL_SEGMENT_ARC*)(pbData + currentOffset);

                                        ctx.ArcTo(pSegmentArc->Point,
                                            pSegmentArc->Size,
                                            pSegmentArc->XRotation,
                                            pSegmentArc->LargeArc != 0,
                                            pSegmentArc->Sweep == 0
                                                ? SweepDirection.Counterclockwise
                                                : SweepDirection.Clockwise,
                                            (pSegmentArc->Flags & MILCoreSegFlags.SegIsAGap) == 0,
                                            (pSegmentArc->Flags & MILCoreSegFlags.SegSmoothJoin) != 0);

                                        currentOffset += sizeof(MIL_SEGMENT_ARC);
                                    }
                                        break;
                                    case MIL_SEGMENT_TYPE.MilSegmentPolyLine:
                                    case MIL_SEGMENT_TYPE.MilSegmentPolyBezier:
                                    case MIL_SEGMENT_TYPE.MilSegmentPolyQuadraticBezier:
                                    {
                                        // We only expect well-formed data, but we should assert that we're not reading too much data.
                                        Debug.Assert(pathData.SerializedData.Length >=
                                                     currentOffset + sizeof(MIL_SEGMENT_POLY));
                                        Debug.Assert(pathData.Size >= currentOffset + sizeof(MIL_SEGMENT_POLY));

                                        var pSegmentPoly = (MIL_SEGMENT_POLY*)(pbData + currentOffset);

                                        Debug.Assert(pSegmentPoly->Count <= int.MaxValue);

                                        if (pSegmentPoly->Count > 0)
                                        {
                                            List<Point> points = new((int)pSegmentPoly->Count);

                                            // We only expect well-formed data, but we should assert that we're not reading too much data.
                                            Debug.Assert(pathData.SerializedData.Length >=
                                                         currentOffset +
                                                         sizeof(MIL_SEGMENT_POLY) +
                                                         (int)pSegmentPoly->Count * sizeof(Point));
                                            Debug.Assert(pathData.Size >=
                                                         currentOffset +
                                                         sizeof(MIL_SEGMENT_POLY) +
                                                         (int)pSegmentPoly->Count * sizeof(Point));

                                            var pPoint = (Point*)(pbData + currentOffset + sizeof(MIL_SEGMENT_POLY));

                                            for (uint k = 0; k < pSegmentPoly->Count; k++)
                                            {
                                                points.Add(*pPoint);
                                                pPoint++;
                                            }

                                            switch (pSegment->Type)
                                            {
                                                case MIL_SEGMENT_TYPE.MilSegmentPolyLine:
                                                    ctx.PolyLineTo(points,
                                                        (pSegmentPoly->Flags & MILCoreSegFlags.SegIsAGap) == 0,
                                                        (pSegmentPoly->Flags & MILCoreSegFlags.SegSmoothJoin) != 0);
                                                    break;
                                                case MIL_SEGMENT_TYPE.MilSegmentPolyBezier:
                                                    ctx.PolyBezierTo(points,
                                                        (pSegmentPoly->Flags & MILCoreSegFlags.SegIsAGap) == 0,
                                                        (pSegmentPoly->Flags & MILCoreSegFlags.SegSmoothJoin) != 0);
                                                    break;
                                                case MIL_SEGMENT_TYPE.MilSegmentPolyQuadraticBezier:
                                                    ctx.PolyQuadraticBezierTo(points,
                                                        (pSegmentPoly->Flags & MILCoreSegFlags.SegIsAGap) == 0,
                                                        (pSegmentPoly->Flags & MILCoreSegFlags.SegSmoothJoin) != 0);
                                                    break;
                                            }
                                        }

                                        currentOffset += sizeof(MIL_SEGMENT_POLY) +
                                                         (int)pSegmentPoly->Count * sizeof(Point);
                                    }
                                        break;
#if DEBUG
                                    case MIL_SEGMENT_TYPE.MilSegmentNone:
                                        throw new InvalidOperationException();
                                    default:
                                        throw new InvalidOperationException();
#endif
                                }
                            }
                        }
                    }
                }
            }
        }
    }


    protected override void OnChanged()
    {
        SetDirty();

        base.OnChanged();
    }

    internal override PathFigureCollection GetTransformedFigureCollection(Transform transform)
    {
        // Combine the transform argument with the internal transform
        var matrix = GetCombinedMatrix(transform);

        // Get the figure collection
        PathFigureCollection result;

        if (matrix.IsIdentity)
        {
            // There is no need to transform, return the figure collection
            result = Figures;
            result ??= new PathFigureCollection();
        }
        else
        {
            // Return a transformed copy of the figure collection
            result = new PathFigureCollection();
            var figures = Figures;
            var count = figures != null ? figures.Count : 0;
            for (var i = 0; i < count; ++i)
            {
                var figure = figures.Internal_GetItem(i);
                result.Add(figure.GetTransformedCopy(matrix));
            }
        }

        Debug.Assert(result != null);
        return result;
    }

    public void AddGeometry(Geometry geometry)
    {
        ArgumentNullException.ThrowIfNull(geometry);

        if (geometry.IsEmpty()) return;

        var figureCollection = geometry.GetPathFigureCollection();
        Debug.Assert(figureCollection != null);

        var figures = Figures;

        figures ??= Figures = new PathFigureCollection();

        for (var i = 0; i < figureCollection.Count; ++i) figures.Add(figureCollection.Internal_GetItem(i));
    }

    public void GetPointAtFractionLength(
        double progress,
        out Point point,
        out Point tangent)
    {
        if (IsEmpty())
        {
            point = new Point();
            tangent = new Point();
            return;
        }

        unsafe
        {
            var pathData = GetPathGeometryData();

            fixed (byte* pbPathData = pathData.SerializedData)
            {
                Debug.Assert(pbPathData != (byte*)0);

                HRESULT.Check(MilCoreApi.MilUtility_GetPointAtLengthFraction(
                    &pathData.Matrix,
                    pathData.FillRule,
                    pbPathData,
                    pathData.Size,
                    progress,
                    out point,
                    out tangent));
            }
        }
    }

    internal static PathGeometry InternalCombine(
        Geometry geometry1,
        Geometry geometry2,
        GeometryCombineMode mode,
        Transform transform,
        double tolerance,
        ToleranceType type)
    {
        PathGeometry resultGeometry = null;

        unsafe
        {
            var matrix = CompositionResourceManager.TransformToMilMatrix3x2D(transform);

            var data1 = geometry1.GetPathGeometryData();
            var data2 = geometry2.GetPathGeometryData();

            fixed (byte* pPathData1 = data1.SerializedData)
            {
                Debug.Assert(pPathData1 != (byte*)0);

                fixed (byte* pPathData2 = data2.SerializedData)
                {
                    Debug.Assert(pPathData2 != (byte*)0);

                    var fillRule = FillRule.Nonzero;

                    FigureList list = new();
                    var hr = UnsafeNativeMethods.MilCoreApi.MilUtility_PathGeometryCombine(
                        &matrix,
                        &data1.Matrix,
                        data1.FillRule,
                        pPathData1,
                        data1.Size,
                        &data2.Matrix,
                        data2.FillRule,
                        pPathData2,
                        data2.Size,
                        tolerance,
                        type == ToleranceType.Relative,
                        list.AddFigureToList,
                        mode,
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
        }

        return resultGeometry;
    }

    public void Clear()
    {
        var figures = Figures;

        figures?.Clear();
    }

    internal static Rect GetPathBounds(
        PathGeometryData pathData,
        Pen pen,
        Matrix worldMatrix,
        double tolerance,
        ToleranceType type,
        bool skipHollows)
    {
        if (pathData.IsEmpty()) return Rect.Empty;

        var bounds = GetPathBoundsAsRB(
            pathData,
            pen,
            worldMatrix,
            tolerance,
            type,
            skipHollows);

        return bounds.AsRect;
    }

#if WPF_XPLAT
    private sealed class VeloraBoundsContext : CapacityStreamGeometryContext
    {
        private readonly Matrix _transform;
        private double _minX = double.PositiveInfinity;
        private double _minY = double.PositiveInfinity;
        private double _maxX = double.NegativeInfinity;
        private double _maxY = double.NegativeInfinity;
        private bool _hasPoint;

        public VeloraBoundsContext(Matrix transform) => _transform = transform;

        private void Include(Point pt)
        {
            var t = _transform.Transform(pt);
            if (double.IsNaN(t.X) || double.IsNaN(t.Y)) return;
            if (t.X < _minX) _minX = t.X;
            if (t.Y < _minY) _minY = t.Y;
            if (t.X > _maxX) _maxX = t.X;
            if (t.Y > _maxY) _maxY = t.Y;
            _hasPoint = true;
        }

        public MilRectD GetBounds(Pen pen)
        {
            if (!_hasPoint) return MilRectD.NaN;
            var pad = pen != null && pen.Thickness > 0 ? pen.Thickness * 0.5 : 0.0;
            return new MilRectD { left = _minX - pad, top = _minY - pad, right = _maxX + pad, bottom = _maxY + pad };
        }

        internal override void SetFigureCount(int figureCount) { }
        internal override void SetSegmentCount(int segmentCount) { }
        public override void BeginFigure(Point startPoint, bool isFilled, bool isClosed) => Include(startPoint);
        public override void LineTo(Point point, bool isStroked, bool isSmoothJoin) => Include(point);
        public override void QuadraticBezierTo(Point point1, Point point2, bool isStroked, bool isSmoothJoin) { Include(point1); Include(point2); }
        public override void BezierTo(Point point1, Point point2, Point point3, bool isStroked, bool isSmoothJoin) { Include(point1); Include(point2); Include(point3); }
        public override void PolyLineTo(IList<Point> points, bool isStroked, bool isSmoothJoin) { for (var i = 0; i < points.Count; i++) Include(points[i]); }
        public override void PolyQuadraticBezierTo(IList<Point> points, bool isStroked, bool isSmoothJoin) { for (var i = 0; i < points.Count; i++) Include(points[i]); }
        public override void PolyBezierTo(IList<Point> points, bool isStroked, bool isSmoothJoin) { for (var i = 0; i < points.Count; i++) Include(points[i]); }
        public override void ArcTo(Point point, Size size, double rotationAngle, bool isLargeArc, SweepDirection sweepDirection, bool isStroked, bool isSmoothJoin) => Include(point);
        internal override void SetClosedState(bool closed) { }
    }
#endif

    internal static MilRectD GetPathBoundsAsRB(
        PathGeometryData pathData,
        Pen pen,
        Matrix worldMatrix,
        double tolerance,
        ToleranceType type,
        bool skipHollows)
    {
        // This method can't handle the empty geometry case, as it's impossible for us to
        // return Rect.Empty. Callers should do their own check.
        Debug.Assert(!pathData.IsEmpty());

#if WPF_XPLAT
        if (pathData.IsEmpty()) return MilRectD.NaN;
        var pathMatrix = CompositionResourceManager.MilMatrix3x2DToMatrix(ref pathData.Matrix);
        var combined = pathMatrix * worldMatrix;
        var ctx = new VeloraBoundsContext(combined);
        ParsePathGeometryData(pathData, ctx);
        return ctx.GetBounds(pen);
#else
        unsafe
        {
            MIL_PEN_DATA penData;

            // If we have a pen, populate the CMD struct
            pen?.GetBasicPenData(&penData, out var dashArray);

            var worldMatrix3X2 = CompositionResourceManager.MatrixToMilMatrix3x2D(ref worldMatrix);

            fixed (byte* pbPathData = pathData.SerializedData)
            {
                MilRectD bounds;

                Debug.Assert(pbPathData != (byte*)0);

                fixed (double* pDashArray = dashArray)
                {
                    var hr = UnsafeNativeMethods.MilCoreApi.MilUtility_PathGeometryBounds(
                        pen == null ? null : &penData,
                        pDashArray,
                        &worldMatrix3X2,
                        pathData.FillRule,
                        pbPathData,
                        pathData.Size,
                        &pathData.Matrix,
                        tolerance,
                        type == ToleranceType.Relative,
                        skipHollows,
                        &bounds
                    );

                    if (hr == (int)MILErrors.WGXERR_BADNUMBER)
                        // When we encounter NaNs in the renderer, we absorb the error and draw
                        // nothing. To be consistent, we report that the geometry has empty bounds
                        // (NaN will get transformed into Rect.Empty higher up).
                        bounds = MilRectD.NaN;
                    else
                        HRESULT.Check(hr);
                }

                return bounds;
            }
        }
#endif
    }


    internal static IntersectionDetail HitTestWithPathGeometry(
        Geometry geometry1,
        Geometry geometry2,
        double tolerance,
        ToleranceType type)
    {
        var detail = IntersectionDetail.NotCalculated;

        unsafe
        {
            var data1 = geometry1.GetPathGeometryData();
            var data2 = geometry2.GetPathGeometryData();

            fixed (byte* pbPathData1 = data1.SerializedData)
            {
                Debug.Assert(pbPathData1 != (byte*)0);

                fixed (byte* pbPathData2 = data2.SerializedData)
                {
                    Debug.Assert(pbPathData2 != (byte*)0);

                    var hr = MilCoreApi.MilUtility_PathGeometryHitTestPathGeometry(
                        &data1.Matrix,
                        data1.FillRule,
                        pbPathData1,
                        data1.Size,
                        &data2.Matrix,
                        data2.FillRule,
                        pbPathData2,
                        data2.Size,
                        tolerance,
                        type == ToleranceType.Relative,
                        &detail);

                    if (hr == (int)MILErrors.WGXERR_BADNUMBER)
                        // When we encounter NaNs in the renderer, we absorb the error and draw
                        // nothing. To be consistent, we report that the geometry is never hittable.
                        detail = IntersectionDetail.Empty;
                    else
                        HRESULT.Check(hr);
                }
            }
        }

        Debug.Assert(detail != IntersectionDetail.NotCalculated);

        return detail;
    }


    public override bool IsEmpty()
    {
        var figures = Figures;
        return figures == null || figures.Count <= 0;
    }


    public override bool MayHaveCurves()
    {
        var figures = Figures;

        var count = figures != null ? figures.Count : 0;

        for (var i = 0; i < count; i++)
            if (figures.Internal_GetItem(i).MayHaveCurves())
                return true;

        return false;
    }


    internal override PathGeometry GetAsPathGeometry()
    {
        return CloneCurrentValue();
    }

    internal override string ConvertToString(string format, IFormatProvider provider)
    {
        var figures = Figures;
        var fillRule = FillRule;

        var figuresString = string.Empty;

        if (figures != null) figuresString = figures.ConvertToString(format, provider);

        if (fillRule != FillRule.EvenOdd) return "F1" + figuresString;

        return figuresString;
    }

    internal void SetDirty()
    {
        _flags = PathGeometryInternalFlags.Dirty;
    }

    internal override PathGeometryData GetPathGeometryData()
    {
        PathGeometryData data = new()
        {
            FillRule = FillRule,
            Matrix = CompositionResourceManager.TransformToMilMatrix3x2D(Transform)
        };

        if (IsObviouslyEmpty()) return GetEmptyPathGeometryData();

        ByteStreamGeometryContext ctx = new();

        var figures = Figures;

        var figureCount = figures == null ? 0 : figures.Count;

        for (var i = 0; i < figureCount; i++) figures.Internal_GetItem(i).SerializeData(ctx);

        ctx.Close();
        data.SerializedData = ctx.GetData();

        return data;
    }

    private void ManualUpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        // If we're told we can skip the channel check, then we must be on channel
        Debug.Assert(!skipOnChannelCheck || _duceResource.IsOnChannel(channel));

        if (skipOnChannelCheck || _duceResource.IsOnChannel(channel))
            checked
            {
                var vTransform = Transform;

                // Obtain handles for properties that implement DUCE.IResource
                DUCE.ResourceHandle hTransform;
                if (vTransform == null ||
                    ReferenceEquals(vTransform, Transform.Identity)
                   )
                    hTransform = DUCE.ResourceHandle.Null;
                else
                    hTransform = ((DUCE.IResource)vTransform).GetHandle(channel);

                DUCE.MILCMD_PATHGEOMETRY data;
                data.Type = MILCMD.MilCmdPathGeometry;
                data.Handle = _duceResource.GetHandle(channel);
                data.hTransform = hTransform;
                data.FillRule = FillRule;

                var pathData = GetPathGeometryData();

                data.FiguresSize = pathData.Size;

                unsafe
                {
                    channel.BeginCommand(
                        (byte*)&data,
                        sizeof(DUCE.MILCMD_PATHGEOMETRY),
                        (int)data.FiguresSize
                    );

                    fixed (byte* pPathData = pathData.SerializedData)
                    {
                        channel.AppendCommandData(pPathData, (int)data.FiguresSize);
                    }
                }

                channel.EndCommand();
            }
    }

    internal override void TransformPropertyChangedHook(DependencyPropertyChangedEventArgs e)
    {
        // PathGeometry caches the transformed bounds.  We hook the changed event
        // on the Transformed bounds so we can clear the cache.
        if ((_flags & PathGeometryInternalFlags.BoundsValid) != 0) SetDirty();
        // The UCE slave already has a notifier registered on its transform to
        // invalidate its cache.  No need to call InvalidateResource() here to
        // marshal the MIL_PATHGEOMETRY.Flags.
    }

    internal void FiguresPropertyChangedHook(DependencyPropertyChangedEventArgs e)
    {
        // This is necessary to invalidate the cached bounds.
        SetDirty();
    }


    internal unsafe class FigureList
    {
        internal PathFigureCollection _figures;

        internal FigureList()
        {
            _figures = new PathFigureCollection();
        }

        internal PathFigureCollection Figures => _figures;


        internal unsafe void AddFigureToList(bool isFilled, bool isClosed, MilPoint2F* pPoints, uint pointCount,
            byte* pSegTypes, uint segmentCount)
        {
            if (pointCount >= 1 && segmentCount >= 1)
            {
                PathFigure figure = new()
                {
                    IsFilled = isFilled,
                    StartPoint = new Point(pPoints->X, pPoints->Y)
                };

                var pointIndex = 1;
                var sameSegCount = 0;

                for (var segIndex = 0; segIndex < segmentCount; segIndex += sameSegCount)
                {
                    var segType = (byte)(pSegTypes[segIndex] & (byte)MILCoreSegFlags.SegTypeMask);

                    sameSegCount = 1;

                    // Look for a run of same-type segments for a PolyXXXSegment.
                    while (segIndex + sameSegCount < segmentCount &&
                           pSegTypes[segIndex] == pSegTypes[segIndex + sameSegCount])
                        sameSegCount++;

                    var fStroked = (pSegTypes[segIndex] & (byte)MILCoreSegFlags.SegIsAGap) == 0;
                    var fSmooth = (pSegTypes[segIndex] & (byte)MILCoreSegFlags.SegSmoothJoin) != 0;

                    if (segType == (byte)MILCoreSegFlags.SegTypeLine)
                    {
                        if (pointIndex + sameSegCount > pointCount)
                            throw new InvalidOperationException(SR.PathGeometry_InternalReadBackError);

                        if (sameSegCount > 1)
                        {
                            PointCollection ptCollection = new();
                            for (var i = 0; i < sameSegCount; i++)
                                ptCollection.Add(new Point(pPoints[pointIndex + i].X, pPoints[pointIndex + i].Y));
                            ptCollection.Freeze();

                            PolyLineSegment polySeg = new(ptCollection, fStroked, fSmooth);
                            polySeg.Freeze();

                            figure.Segments.Add(polySeg);
                        }
                        else
                        {
                            Debug.Assert(sameSegCount == 1);
                            figure.Segments.Add(new LineSegment(new Point(pPoints[pointIndex].X, pPoints[pointIndex].Y),
                                fStroked, fSmooth));
                        }

                        pointIndex += sameSegCount;
                    }
                    else if (segType == (byte)MILCoreSegFlags.SegTypeBezier)
                    {
                        var pointBezierCount = sameSegCount * 3;

                        if (pointIndex + pointBezierCount > pointCount)
                            throw new InvalidOperationException(SR.PathGeometry_InternalReadBackError);

                        if (sameSegCount > 1)
                        {
                            PointCollection ptCollection = new();
                            for (var i = 0; i < pointBezierCount; i++)
                                ptCollection.Add(new Point(pPoints[pointIndex + i].X, pPoints[pointIndex + i].Y));
                            ptCollection.Freeze();

                            PolyBezierSegment polySeg = new(ptCollection, fStroked, fSmooth);
                            polySeg.Freeze();

                            figure.Segments.Add(polySeg);
                        }
                        else
                        {
                            Debug.Assert(sameSegCount == 1);

                            figure.Segments.Add(new BezierSegment(
                                new Point(pPoints[pointIndex].X, pPoints[pointIndex].Y),
                                new Point(pPoints[pointIndex + 1].X, pPoints[pointIndex + 1].Y),
                                new Point(pPoints[pointIndex + 2].X, pPoints[pointIndex + 2].Y),
                                fStroked,
                                fSmooth));
                        }

                        pointIndex += pointBezierCount;
                    }
                    else
                    {
                        throw new InvalidOperationException(SR.PathGeometry_InternalReadBackError);
                    }
                }

                if (isClosed) figure.IsClosed = true;

                figure.Freeze();
                Figures.Add(figure);

                // Do not bother adding empty figures.
            }
        }
    }

    internal unsafe delegate void AddFigureToListDelegate(bool isFilled, bool isClosed, MilPoint2F* pPoints, uint pointCount,
        byte* pTypes, uint typeCount);
}