// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: Shape element is a base class for shapes like Path,
//              Rectangle, GlyphRun etc.
//


using System.ComponentModel;
using System.Windows.Media;
using MS.Internal;
using MS.Internal.PresentationFramework;

namespace System.Windows.Shapes;

[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public abstract class Shape : FrameworkElement
{
    public static readonly DependencyProperty StretchProperty
        = DependencyProperty.Register(
            "Stretch", // Property name
            typeof(Stretch), // Property type
            typeof(Shape), // Property owner
            new FrameworkPropertyMetadata(Stretch.None,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsArrange));

    [CommonDependencyProperty] public static readonly DependencyProperty FillProperty =
        DependencyProperty.Register(
            "Fill",
            typeof(Brush),
            typeof(Shape),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.SubPropertiesDoNotAffectRender));

    [CommonDependencyProperty] public static readonly DependencyProperty StrokeProperty =
        DependencyProperty.Register(
            "Stroke",
            typeof(Brush),
            typeof(Shape),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.AffectsMeasure |
                FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.SubPropertiesDoNotAffectRender,
                OnPenChanged));

    [CommonDependencyProperty] public static readonly DependencyProperty StrokeThicknessProperty =
        DependencyProperty.Register(
            "StrokeThickness",
            typeof(double),
            typeof(Shape),
            new FrameworkPropertyMetadata(
                1.0d,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                OnPenChanged));

    public static readonly DependencyProperty StrokeStartLineCapProperty =
        DependencyProperty.Register(
            "StrokeStartLineCap",
            typeof(PenLineCap),
            typeof(Shape),
            new FrameworkPropertyMetadata(
                PenLineCap.Flat,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                OnPenChanged),
            Media.ValidateEnums.IsPenLineCapValid);


    public static readonly DependencyProperty StrokeEndLineCapProperty =
        DependencyProperty.Register(
            "StrokeEndLineCap",
            typeof(PenLineCap),
            typeof(Shape),
            new FrameworkPropertyMetadata(
                PenLineCap.Flat,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                OnPenChanged),
            Media.ValidateEnums.IsPenLineCapValid);


    public static readonly DependencyProperty StrokeDashCapProperty =
        DependencyProperty.Register(
            "StrokeDashCap",
            typeof(PenLineCap),
            typeof(Shape),
            new FrameworkPropertyMetadata(
                PenLineCap.Flat,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                OnPenChanged),
            Media.ValidateEnums.IsPenLineCapValid);

    public static readonly DependencyProperty StrokeLineJoinProperty =
        DependencyProperty.Register(
            "StrokeLineJoin",
            typeof(PenLineJoin),
            typeof(Shape),
            new FrameworkPropertyMetadata(
                PenLineJoin.Miter,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                OnPenChanged),
            Media.ValidateEnums.IsPenLineJoinValid);

    public static readonly DependencyProperty StrokeMiterLimitProperty =
        DependencyProperty.Register(
            "StrokeMiterLimit",
            typeof(double),
            typeof(Shape),
            new FrameworkPropertyMetadata(
                10.0,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                OnPenChanged));

    public static readonly DependencyProperty StrokeDashOffsetProperty =
        DependencyProperty.Register(
            "StrokeDashOffset",
            typeof(double),
            typeof(Shape),
            new FrameworkPropertyMetadata(
                0.0,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                OnPenChanged));

    public static readonly DependencyProperty StrokeDashArrayProperty =
        DependencyProperty.Register(
            "StrokeDashArray",
            typeof(DoubleCollection),
            typeof(Shape),
            new FrameworkPropertyMetadata(
                new FreezableDefaultValueFactory(DoubleCollection.Empty),
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                OnPenChanged));

    private static readonly UncommonField<BoxedMatrix> StretchMatrixField = new(null);


    private Pen _pen;

    private Geometry _renderedGeometry = Geometry.Empty;

    public Stretch Stretch
    {
        get => (Stretch)GetValue(StretchProperty);
        set => SetValue(StretchProperty, value);
    }

    public virtual Geometry RenderedGeometry
    {
        get
        {
            EnsureRenderedGeometry();

            var geometry = _renderedGeometry.CloneCurrentValue();
            if (geometry == null || geometry == Geometry.Empty) return Geometry.Empty;

            // We need to return a frozen copy
            if (ReferenceEquals(geometry, _renderedGeometry))
            {
                // geometry is a reference to _renderedGeometry, so we need to copy
                geometry = geometry.Clone();
                geometry.Freeze();
            }

            return geometry;
        }
    }

    public virtual Transform GeometryTransform
    {
        get
        {
            var stretchMatrix = StretchMatrixField.GetValue(this);

            if (stretchMatrix == null) return Transform.Identity;

            return new MatrixTransform(stretchMatrix.Value);
        }
    }

    public Brush Fill
    {
        get => (Brush)GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    public Brush Stroke
    {
        get => (Brush)GetValue(StrokeProperty);
        set => SetValue(StrokeProperty, value);
    }

    [TypeConverter(typeof(LengthConverter))]
    public double StrokeThickness
    {
        get => (double)GetValue(StrokeThicknessProperty);
        set => SetValue(StrokeThicknessProperty, value);
    }

    public PenLineCap StrokeStartLineCap
    {
        get => (PenLineCap)GetValue(StrokeStartLineCapProperty);
        set => SetValue(StrokeStartLineCapProperty, value);
    }

    public PenLineCap StrokeEndLineCap
    {
        get => (PenLineCap)GetValue(StrokeEndLineCapProperty);
        set => SetValue(StrokeEndLineCapProperty, value);
    }

    public PenLineCap StrokeDashCap
    {
        get => (PenLineCap)GetValue(StrokeDashCapProperty);
        set => SetValue(StrokeDashCapProperty, value);
    }

    public PenLineJoin StrokeLineJoin
    {
        get => (PenLineJoin)GetValue(StrokeLineJoinProperty);
        set => SetValue(StrokeLineJoinProperty, value);
    }

    public double StrokeMiterLimit
    {
        get => (double)GetValue(StrokeMiterLimitProperty);
        set => SetValue(StrokeMiterLimitProperty, value);
    }

    public double StrokeDashOffset
    {
        get => (double)GetValue(StrokeDashOffsetProperty);
        set => SetValue(StrokeDashOffsetProperty, value);
    }

    public DoubleCollection StrokeDashArray
    {
        get => (DoubleCollection)GetValue(StrokeDashArrayProperty);
        set => SetValue(StrokeDashArrayProperty, value);
    }


    protected abstract Geometry DefiningGeometry { get; }

    internal bool IsPenNoOp
    {
        get
        {
            var strokeThickness = StrokeThickness;
            return Stroke == null || double.IsNaN(strokeThickness) || DoubleUtil.IsZero(strokeThickness);
        }
    }

    private static void OnPenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // Called when any of the Stroke properties is invalidated.
        // That means that the cached pen should be recalculated.
        ((Shape)d)._pen = null;
    }


    protected override Size MeasureOverride(Size constraint)
    {
        CacheDefiningGeometry();

        Size newSize;

        var mode = Stretch;

        if (mode == Stretch.None)
            newSize = GetNaturalSize();
        else
            newSize = GetStretchedRenderSize(mode, GetStrokeThickness(), constraint, GetDefiningGeometryBounds());

        if (SizeIsInvalidOrEmpty(newSize))
        {
            // We've encountered a numerical error. Don't draw anything.
            newSize = new Size(0, 0);
            _renderedGeometry = Geometry.Empty;
        }

        return newSize;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        Size newSize;

        var mode = Stretch;

        if (mode == Stretch.None)
        {
            StretchMatrixField.ClearValue(this);

            ResetRenderedGeometry();

            newSize = finalSize;
        }
        else
        {
            newSize = GetStretchedRenderSizeAndSetStretchMatrix(
                mode, GetStrokeThickness(), finalSize, GetDefiningGeometryBounds());
        }

        if (SizeIsInvalidOrEmpty(newSize))
        {
            // We've encountered a numerical error. Don't draw anything.
            newSize = new Size(0, 0);
            _renderedGeometry = Geometry.Empty;
        }

        return newSize;
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        EnsureRenderedGeometry();

        if (_renderedGeometry != Geometry.Empty) drawingContext.DrawGeometry(Fill, GetPen(), _renderedGeometry);
    }


    internal bool SizeIsInvalidOrEmpty(Size size)
    {
        return double.IsNaN(size.Width) ||
               double.IsNaN(size.Height) ||
               size.IsEmpty;
    }

    internal double GetStrokeThickness()
    {
        if (IsPenNoOp) return 0;

        return Math.Abs(StrokeThickness);
    }

    internal Pen GetPen()
    {
        if (IsPenNoOp) return null;

        if (_pen == null)
        {
            var thickness = 0.0;
            var strokeThickness = StrokeThickness;

            thickness = Math.Abs(strokeThickness);

            // This pen is internal to the system and
            // must not participate in freezable treeness
            _pen = new Pen
            {
                CanBeInheritanceContext = false,

                Thickness = thickness,
                Brush = Stroke,
                StartLineCap = StrokeStartLineCap,
                EndLineCap = StrokeEndLineCap,
                DashCap = StrokeDashCap,
                LineJoin = StrokeLineJoin,
                MiterLimit = StrokeMiterLimit
            };

            // StrokeDashArray is usually going to be its default value and GetValue
            // on a mutable default has a per-instance cost associated with it so we'll
            // try to avoid caching the default value
            DoubleCollection strokeDashArray = null;
            if (GetValueSource(StrokeDashArrayProperty, null, out var hasModifiers)
                != BaseValueSourceInternal.Default || hasModifiers)
                strokeDashArray = StrokeDashArray;

            // Avoid creating the DashStyle if we can
            var strokeDashOffset = StrokeDashOffset;
            if (strokeDashArray != null || strokeDashOffset != 0.0)
                _pen.DashStyle = new DashStyle(strokeDashArray, strokeDashOffset);
        }

        return _pen;
    }

    // Double verification helpers.  Property system will verify type for us; we only need to verify the value.
    internal static bool IsDoubleFiniteNonNegative(object o)
    {
        var d = (double)o;
        return !(double.IsInfinity(d) || double.IsNaN(d) || d < 0.0);
    }

    internal static bool IsDoubleFinite(object o)
    {
        var d = (double)o;
        return !(double.IsInfinity(d) || double.IsNaN(d));
    }

    internal static bool IsDoubleFiniteOrNaN(object o)
    {
        var d = (double)o;
        return !double.IsInfinity(d);
    }

    internal virtual void CacheDefiningGeometry()
    {
    }

    internal Size GetStretchedRenderSize(Stretch mode, double strokeThickness, Size availableSize, Rect geometryBounds)
    {
        GetStretchMetrics(mode, strokeThickness, availableSize, geometryBounds,
            out var xScale, out var yScale, out var dX, out var dY, out var renderSize);

        return renderSize;
    }

    internal Size GetStretchedRenderSizeAndSetStretchMatrix(Stretch mode, double strokeThickness, Size availableSize,
        Rect geometryBounds)
    {
        GetStretchMetrics(mode, strokeThickness, availableSize, geometryBounds,
            out var xScale, out var yScale, out var dX, out var dY, out var renderSize);

        // Construct the matrix
        var stretchMatrix = Matrix.Identity;
        stretchMatrix.ScaleAt(xScale, yScale, geometryBounds.Location.X, geometryBounds.Location.Y);
        stretchMatrix.Translate(dX, dY);
        StretchMatrixField.SetValue(this, new BoxedMatrix(stretchMatrix));

        ResetRenderedGeometry();

        return renderSize;
    }

    internal void ResetRenderedGeometry()
    {
        // reset rendered geometry
        _renderedGeometry = null;
    }

    internal void GetStretchMetrics(Stretch mode, double strokeThickness, Size availableSize, Rect geometryBounds,
        out double xScale, out double yScale, out double dX, out double dY, out Size stretchedSize)
    {
        if (!geometryBounds.IsEmpty)
        {
            var margin = strokeThickness / 2;
            var hasThinDimension = false;

            // Initialization for mode == Fill
            xScale = Math.Max(availableSize.Width - strokeThickness, 0);
            yScale = Math.Max(availableSize.Height - strokeThickness, 0);
            dX = margin - geometryBounds.Left;
            dY = margin - geometryBounds.Top;

            // Compute the scale factors from the geometry to the size.
            // The scale factors are ratios, and they have already been initialize to the numerators.
            // To prevent fp overflow, we need to make sure that numerator / denomiator < limit;
            // To do that without actually deviding, we check that denominator > numerator / limit.
            // We take 1/epsilon as the limit, so the check is denominator > numerator * epsilon

            // (Shapes: hasThinDimension should not ignore logic in Uniform case)
            // If the scale is infinite in both dimensions, return the natural size.
            // If it's infinite in only one dimension, for non-fill stretch modes we constrain the size based
            // on the unconstrained dimension.
            // If our shape is "thin", i.e. a horizontal or vertical line, we can ignore non-fill stretches.
            if (geometryBounds.Width > xScale * double.Epsilon)
            {
                xScale /= geometryBounds.Width;
            }
            else
            {
                xScale = 1;
                // We can ignore uniform and uniform-to-fill stretches if we have a vertical line.
                if (geometryBounds.Width == 0) hasThinDimension = true;
            }

            if (geometryBounds.Height > yScale * double.Epsilon)
            {
                yScale /= geometryBounds.Height;
            }
            else
            {
                yScale = 1;
                // We can ignore uniform and uniform-to-fill stretches if we have a horizontal line.
                if (geometryBounds.Height == 0) hasThinDimension = true;
            }

            // Because this case was handled by the caller
            Debug.Assert(mode != Stretch.None);

            // We are initialized for Fill, but for the other modes
            // If one of our dimensions is thin, uniform stretches are
            // meaningless, so we treat the stretch as fill.
            if (mode != Stretch.Fill && !hasThinDimension)
            {
                if (mode == Stretch.Uniform)
                {
                    if (yScale > xScale)
                        // Resize to fit the size's width
                        yScale = xScale;
                    else // if xScale >= yScale
                        // Resize to fit the size's height
                        xScale = yScale;
                }
                else
                {
                    Debug.Assert(mode == Stretch.UniformToFill);

                    if (xScale > yScale)
                        // Resize to fill the size vertically, spilling out horizontally
                        yScale = xScale;
                    else // if yScale >= xScale
                        // Resize to fill the size horizontally, spilling out vertically
                        xScale = yScale;
                }
            }

            stretchedSize = new Size(geometryBounds.Width * xScale + strokeThickness,
                geometryBounds.Height * yScale + strokeThickness);
        }
        else
        {
            xScale = yScale = 1;
            dX = dY = 0;
            stretchedSize = new Size(0, 0);
        }
    }

    internal virtual Size GetNaturalSize()
    {
        var geometry = DefiningGeometry;

        Debug.Assert(geometry != null);

        //
        // For the purposes of computing layout size, don't consider dashing. This will give us
        // slightly different bounds, but the computation will be faster and more stable.
        //
        // NOTE: If GetPen() is ever made public, we will need to change this logic so the user
        // isn't affected by our surreptitious change of DashStyle.
        //
        var pen = GetPen();
        DashStyle style = null;

        if (pen != null)
        {
            style = pen.DashStyle;

            if (style != null) pen.DashStyle = null;
        }

        var bounds = geometry.GetRenderBounds(pen);

        if (style != null) pen.DashStyle = style;

        return new Size(Math.Max(bounds.Right, 0),
            Math.Max(bounds.Bottom, 0));
    }

    internal virtual Rect GetDefiningGeometryBounds()
    {
        var geometry = DefiningGeometry;

        Debug.Assert(geometry != null);

        return geometry.Bounds;
    }

    internal void EnsureRenderedGeometry()
    {
        if (_renderedGeometry == null)
        {
            _renderedGeometry = DefiningGeometry;

            Debug.Assert(_renderedGeometry != null);

            if (Stretch != Stretch.None)
            {
                var currentValue = _renderedGeometry.CloneCurrentValue();
                if (ReferenceEquals(_renderedGeometry, currentValue))
                    _renderedGeometry = currentValue.Clone();
                else
                    _renderedGeometry = currentValue;

                var renderedTransform = _renderedGeometry.Transform;

                var boxedStretchMatrix = StretchMatrixField.GetValue(this);
                var stretchMatrix = boxedStretchMatrix == null ? Matrix.Identity : boxedStretchMatrix.Value;
                if (renderedTransform == null || renderedTransform.IsIdentity)
                    _renderedGeometry.Transform = new MatrixTransform(stretchMatrix);
                else
                    _renderedGeometry.Transform = new MatrixTransform(renderedTransform.Value * stretchMatrix);
            }
        }
    }
}

internal class BoxedMatrix
{
    public Matrix Value;

    public BoxedMatrix(Matrix value)
    {
        Value = value;
    }
}