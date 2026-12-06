// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
// Implementation of Ellipse shape element.
//


using System.Windows.Media;

namespace System.Windows.Shapes;

public sealed class Ellipse : Shape
{
    private Rect _rect = Rect.Empty;

    // The default stretch mode of Ellipse is Fill
    static Ellipse()
    {
        StretchProperty.OverrideMetadata(typeof(Ellipse), new FrameworkPropertyMetadata(Stretch.Fill));
    }


    // For an Ellipse, RenderedGeometry = defining geometry and GeometryTransform = Identity

    public override Geometry RenderedGeometry =>
        // RenderedGeometry = defining geometry
        DefiningGeometry;

    public override Transform GeometryTransform => Transform.Identity;

    protected override Geometry DefiningGeometry
    {
        get
        {
            if (_rect.IsEmpty) return Geometry.Empty;

            return new EllipseGeometry(_rect);
        }
    }

    //
    //  This property
    //  1. Finds the correct initial size for the _effectiveValues store on the current DependencyObject
    //  2. This is a performance optimization
    //
    internal override int EffectiveValuesInitialSize => 13;


    protected override Size MeasureOverride(Size constraint)
    {
        if (Stretch == Stretch.UniformToFill)
        {
            var width = constraint.Width;
            var height = constraint.Height;

            if (double.IsInfinity(width) && double.IsInfinity(height)) return GetNaturalSize();

            if (double.IsInfinity(width) || double.IsInfinity(height))
                width = Math.Min(width, height);
            else
                width = Math.Max(width, height);

            return new Size(width, width);
        }

        return GetNaturalSize();
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        // We construct the rectangle to fit finalSize with the appropriate Stretch mode.  The rendering
        // transformation will thus be the identity.

        var penThickness = GetStrokeThickness();
        var margin = penThickness / 2;

        _rect = new Rect(
            margin, // X
            margin, // Y
            Math.Max(0, finalSize.Width - penThickness), // Width
            Math.Max(0, finalSize.Height - penThickness)); // Height

        switch (Stretch)
        {
            case Stretch.None:
                // A 0 Rect.Width and Rect.Height rectangle
                _rect.Width = _rect.Height = 0;
                break;

            case Stretch.Fill:
                // The most common case: a rectangle that fills the box.
                // _rect has already been initialized for that.
                break;

            case Stretch.Uniform:
                // The maximal square that fits in the final box
                if (_rect.Width > _rect.Height)
                    _rect.Width = _rect.Height;
                else // _rect.Width <= _rect.Height
                    _rect.Height = _rect.Width;
                break;

            case Stretch.UniformToFill:

                // The minimal square that fills the final box
                if (_rect.Width < _rect.Height)
                    _rect.Width = _rect.Height;
                else // _rect.Width >= _rect.Height
                    _rect.Height = _rect.Width;
                break;
        }

        ResetRenderedGeometry();

        return finalSize;
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        if (!_rect.IsEmpty)
        {
            var pen = GetPen();
            drawingContext.DrawGeometry(Fill, pen, new EllipseGeometry(_rect));
        }
    }


    internal override void CacheDefiningGeometry()
    {
        var margin = GetStrokeThickness() / 2;

        _rect = new Rect(margin, margin, 0, 0);
    }

    internal override Size GetNaturalSize()
    {
        var strokeThickness = GetStrokeThickness();
        return new Size(strokeThickness, strokeThickness);
    }

    internal override Rect GetDefiningGeometryBounds()
    {
        return _rect;
    }
}