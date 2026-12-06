// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Contains the Border Decorator class.
//              Spec at Border.xml
//


using System.Windows.Media;
using MS.Internal;
using MS.Internal.Telemetry.PresentationFramework;
using MS.Internal.PresentationFramework;

namespace System.Windows.Controls;

public class Border : Decorator
{
    [CommonDependencyProperty] public static readonly DependencyProperty BorderThicknessProperty
        = DependencyProperty.Register("BorderThickness", typeof(Thickness), typeof(Border),
            new FrameworkPropertyMetadata(
                new Thickness(),
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                OnClearPenCache),
            IsThicknessValid);

    public static readonly DependencyProperty PaddingProperty
        = DependencyProperty.Register("Padding", typeof(Thickness), typeof(Border),
            new FrameworkPropertyMetadata(
                new Thickness(),
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender),
            IsThicknessValid);

    public static readonly DependencyProperty CornerRadiusProperty
        = DependencyProperty.Register("CornerRadius", typeof(CornerRadius), typeof(Border),
            new FrameworkPropertyMetadata(
                new CornerRadius(),
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender),
            IsCornerRadiusValid);

    [CommonDependencyProperty] public static readonly DependencyProperty BorderBrushProperty
        = DependencyProperty.Register("BorderBrush", typeof(Brush), typeof(Border),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.SubPropertiesDoNotAffectRender,
                OnClearPenCache));

    [CommonDependencyProperty] public static readonly DependencyProperty BackgroundProperty =
        Panel.BackgroundProperty.AddOwner(typeof(Border),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.SubPropertiesDoNotAffectRender));


    private static readonly UncommonField<StreamGeometry> BorderGeometryField = new();
    private static readonly UncommonField<StreamGeometry> BackgroundGeometryField = new();
    private static readonly UncommonField<Pen> LeftPenField = new();
    private static readonly UncommonField<Pen> RightPenField = new();
    private static readonly UncommonField<Pen> TopPenField = new();
    private static readonly UncommonField<Pen> BottomPenField = new();


    private bool _useComplexRenderCodePath;


    static Border()
    {
        ControlsTraceLogger.AddControl(TelemetryControls.Border);
    }


    public Thickness BorderThickness
    {
        get => (Thickness)GetValue(BorderThicknessProperty);
        set => SetValue(BorderThicknessProperty, value);
    }

    public Thickness Padding
    {
        get => (Thickness)GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
    }

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public Brush BorderBrush
    {
        get => (Brush)GetValue(BorderBrushProperty);
        set => SetValue(BorderBrushProperty, value);
    }

    public Brush Background
    {
        get => (Brush)GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    //
    //  This property
    //  1. Finds the correct initial size for the _effectiveValues store on the current DependencyObject
    //  2. This is a performance optimization
    //
    internal override int EffectiveValuesInitialSize => 9;

    private StreamGeometry BorderGeometryCache
    {
        get => BorderGeometryField.GetValue(this);

        set
        {
            if (value == null)
                BorderGeometryField.ClearValue(this);
            else
                BorderGeometryField.SetValue(this, value);
        }
    }

    private StreamGeometry BackgroundGeometryCache
    {
        get => BackgroundGeometryField.GetValue(this);

        set
        {
            if (value == null)
                BackgroundGeometryField.ClearValue(this);
            else
                BackgroundGeometryField.SetValue(this, value);
        }
    }

    private Pen LeftPenCache
    {
        get => LeftPenField.GetValue(this);

        set
        {
            if (value == null)
                LeftPenField.ClearValue(this);
            else
                LeftPenField.SetValue(this, value);
        }
    }

    private Pen RightPenCache
    {
        get => RightPenField.GetValue(this);

        set
        {
            if (value == null)
                RightPenField.ClearValue(this);
            else
                RightPenField.SetValue(this, value);
        }
    }

    private Pen TopPenCache
    {
        get => TopPenField.GetValue(this);

        set
        {
            if (value == null)
                TopPenField.ClearValue(this);
            else
                TopPenField.SetValue(this, value);
        }
    }

    private Pen BottomPenCache
    {
        get => BottomPenField.GetValue(this);

        set
        {
            if (value == null)
                BottomPenField.ClearValue(this);
            else
                BottomPenField.SetValue(this, value);
        }
    }

    private static void OnClearPenCache(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var border = (Border)d;
        border.LeftPenCache = null;
        border.RightPenCache = null;
        border.TopPenCache = null;
        border.BottomPenCache = null;
    }

    private static bool IsThicknessValid(object value)
    {
        var t = (Thickness)value;
        return t.IsValid(false, false, false, false);
    }

    private static bool IsCornerRadiusValid(object value)
    {
        var cr = (CornerRadius)value;
        return cr.IsValid(false, false, false, false);
    }


    protected override Size MeasureOverride(Size constraint)
    {
        var child = Child;
        Size mySize = new();
        var borders = BorderThickness;
        if (UseLayoutRounding && !FrameworkAppContextSwitches.DoNotApplyLayoutRoundingToMarginsAndBorderThickness)
        {
            var dpi = GetDpi();
            borders = new Thickness(RoundLayoutValue(borders.Left, dpi.DpiScaleX),
                RoundLayoutValue(borders.Top, dpi.DpiScaleY),
                RoundLayoutValue(borders.Right, dpi.DpiScaleX), RoundLayoutValue(borders.Bottom, dpi.DpiScaleY));
        }

        // Compute the chrome size added by the various elements
        var border = HelperCollapseThickness(borders);
        var padding = HelperCollapseThickness(Padding);

        //If we have a child
        if (child != null)
        {
            // Combine into total decorating size
            Size combined = new(border.Width + padding.Width, border.Height + padding.Height);

            // Remove size of border only from child's reference size.
            Size childConstraint = new(Math.Max(0.0, constraint.Width - combined.Width),
                Math.Max(0.0, constraint.Height - combined.Height));


            child.Measure(childConstraint);
            var childSize = child.DesiredSize;

            // Now use the returned size to drive our size, by adding back the margins, etc.
            mySize.Width = childSize.Width + combined.Width;
            mySize.Height = childSize.Height + combined.Height;
        }
        else
        {
            // Combine into total decorating size
            mySize = new Size(border.Width + padding.Width, border.Height + padding.Height);
        }

        return mySize;
    }


    protected override Size ArrangeOverride(Size finalSize)
    {
        var borders = BorderThickness;
        if (UseLayoutRounding && !FrameworkAppContextSwitches.DoNotApplyLayoutRoundingToMarginsAndBorderThickness)
        {
            var dpi = GetDpi();
            borders = new Thickness(RoundLayoutValue(borders.Left, dpi.DpiScaleX),
                RoundLayoutValue(borders.Top, dpi.DpiScaleY),
                RoundLayoutValue(borders.Right, dpi.DpiScaleX), RoundLayoutValue(borders.Bottom, dpi.DpiScaleY));
        }

        Rect boundRect = new(finalSize);
        var innerRect = HelperDeflateRect(boundRect, borders);

        //  arrange child
        var child = Child;
        if (child != null)
        {
            var childRect = HelperDeflateRect(innerRect, Padding);
            child.Arrange(childRect);
        }

        var radii = CornerRadius;
        var borderBrush = BorderBrush;
        var uniformCorners = AreUniformCorners(radii);

        //  decide which code path to execute. complex (geometry path based) rendering 
        //  is used if one of the following is true:

        //  1. there are non-uniform rounded corners
        _useComplexRenderCodePath = !uniformCorners;

        if (!_useComplexRenderCodePath
            && borderBrush != null)
        {
            var uniformBorders = borders.IsUniform;

            _useComplexRenderCodePath =
                //  2. the border brush is origin dependent (the only origin independent brush is a solid color brush)
                borderBrush is not SolidColorBrush originIndependentBrush
                //  3. the border brush is semi-transtarent solid color brush AND border thickness is not uniform
                //     (for uniform semi-transparent border Border.OnRender draws rectangle outline - so it works fine)
                || (originIndependentBrush.Color.A < 0xff && !uniformBorders)
                //  4. there are rounded corners AND the border thickness is not uniform
                || (!DoubleUtil.IsZero(radii.TopLeft) && !uniformBorders);
        }

        if (_useComplexRenderCodePath)
        {
            Radii innerRadii = new(radii, borders, false);

            StreamGeometry backgroundGeometry = null;

            //  calculate border / background rendering geometry
            if (!DoubleUtil.IsZero(innerRect.Width) && !DoubleUtil.IsZero(innerRect.Height))
            {
                backgroundGeometry = new StreamGeometry();

                using (var ctx = backgroundGeometry.Open())
                {
                    GenerateGeometry(ctx, innerRect, innerRadii);
                }

                backgroundGeometry.Freeze();
                BackgroundGeometryCache = backgroundGeometry;
            }
            else
            {
                BackgroundGeometryCache = null;
            }

            if (!DoubleUtil.IsZero(boundRect.Width) && !DoubleUtil.IsZero(boundRect.Height))
            {
                Radii outerRadii = new(radii, borders, true);
                StreamGeometry borderGeometry = new();

                using (var ctx = borderGeometry.Open())
                {
                    GenerateGeometry(ctx, boundRect, outerRadii);

                    if (backgroundGeometry != null) GenerateGeometry(ctx, innerRect, innerRadii);
                }

                borderGeometry.Freeze();
                BorderGeometryCache = borderGeometry;
            }
            else
            {
                BorderGeometryCache = null;
            }
        }
        else
        {
            BackgroundGeometryCache = null;
            BorderGeometryCache = null;
        }

        return finalSize;
    }

    protected override void OnRender(DrawingContext dc)
    {
        var useLayoutRounding = UseLayoutRounding;
        var dpi = GetDpi();

        if (_useComplexRenderCodePath)
        {
            Brush brush;
            var borderGeometry = BorderGeometryCache;
            if (borderGeometry != null
                && (brush = BorderBrush) != null)
                dc.DrawGeometry(brush, null, borderGeometry);

            var backgroundGeometry = BackgroundGeometryCache;
            if (backgroundGeometry != null
                && (brush = Background) != null)
                dc.DrawGeometry(brush, null, backgroundGeometry);
        }
        else
        {
            var border = BorderThickness;
            Brush borderBrush;

            var cornerRadius = CornerRadius;
            var outerCornerRadius = cornerRadius.TopLeft; // Already validated that all corners have the same radius
            var roundedCorners = !DoubleUtil.IsZero(outerCornerRadius);

            // If we have a brush with which to draw the border, do so.
            // NB: We double draw corners right now.  Corner handling is tricky (bevelling, &c...) and
            //     we need a firm spec before doing "the right thing."  (greglett, ffortes)
            if (!border.IsZero
                && (borderBrush = BorderBrush) != null)
            {
                // Initialize the first pen.  Note that each pen is created via new()
                // and frozen if possible.  Doing this avoids the pen 
                // being copied when used in the DrawLine methods.
                var pen = LeftPenCache;
                if (pen == null)
                {
                    pen = new Pen
                    {
                        Brush = borderBrush
                    };

                    if (useLayoutRounding)
                        pen.Thickness = RoundLayoutValue(border.Left, dpi.DpiScaleX);
                    else
                        pen.Thickness = border.Left;
                    if (borderBrush.IsFrozen) pen.Freeze();

                    LeftPenCache = pen;
                }

                double halfThickness;
                if (border.IsUniform)
                {
                    halfThickness = pen.Thickness * 0.5;


                    // Create rect w/ border thickness, and round if applying layout rounding.
                    Rect rect = new(new Point(halfThickness, halfThickness),
                        new Point(RenderSize.Width - halfThickness, RenderSize.Height - halfThickness));

                    if (roundedCorners)
                        dc.DrawRoundedRectangle(
                            null,
                            pen,
                            rect,
                            outerCornerRadius,
                            outerCornerRadius);
                    else
                        dc.DrawRectangle(
                            null,
                            pen,
                            rect);
                }
                else
                {
                    // Nonuniform border; stroke each edge.
                    if (DoubleUtil.GreaterThanZero(border.Left))
                    {
                        halfThickness = pen.Thickness * 0.5;
                        dc.DrawLine(
                            pen,
                            new Point(halfThickness, 0),
                            new Point(halfThickness, RenderSize.Height));
                    }

                    if (DoubleUtil.GreaterThanZero(border.Right))
                    {
                        pen = RightPenCache;
                        if (pen == null)
                        {
                            pen = new Pen
                            {
                                Brush = borderBrush
                            };

                            if (useLayoutRounding)
                                pen.Thickness = RoundLayoutValue(border.Right, dpi.DpiScaleX);
                            else
                                pen.Thickness = border.Right;

                            if (borderBrush.IsFrozen) pen.Freeze();

                            RightPenCache = pen;
                        }

                        halfThickness = pen.Thickness * 0.5;
                        dc.DrawLine(
                            pen,
                            new Point(RenderSize.Width - halfThickness, 0),
                            new Point(RenderSize.Width - halfThickness, RenderSize.Height));
                    }

                    if (DoubleUtil.GreaterThanZero(border.Top))
                    {
                        pen = TopPenCache;
                        if (pen == null)
                        {
                            pen = new Pen
                            {
                                Brush = borderBrush
                            };
                            if (useLayoutRounding)
                                pen.Thickness = RoundLayoutValue(border.Top, dpi.DpiScaleY);
                            else
                                pen.Thickness = border.Top;

                            if (borderBrush.IsFrozen) pen.Freeze();

                            TopPenCache = pen;
                        }

                        halfThickness = pen.Thickness * 0.5;
                        dc.DrawLine(
                            pen,
                            new Point(0, halfThickness),
                            new Point(RenderSize.Width, halfThickness));
                    }

                    if (DoubleUtil.GreaterThanZero(border.Bottom))
                    {
                        pen = BottomPenCache;
                        if (pen == null)
                        {
                            pen = new Pen
                            {
                                Brush = borderBrush
                            };
                            if (useLayoutRounding)
                                pen.Thickness = RoundLayoutValue(border.Bottom, dpi.DpiScaleY);
                            else
                                pen.Thickness = border.Bottom;
                            if (borderBrush.IsFrozen) pen.Freeze();

                            BottomPenCache = pen;
                        }

                        halfThickness = pen.Thickness * 0.5;
                        dc.DrawLine(
                            pen,
                            new Point(0, RenderSize.Height - halfThickness),
                            new Point(RenderSize.Width, RenderSize.Height - halfThickness));
                    }
                }
            }

            // Draw background in rectangle inside border.
            var background = Background;
            if (background != null)
            {
                // Intialize background 
                Point ptTL, ptBR;

                if (useLayoutRounding)
                {
                    ptTL = new Point(RoundLayoutValue(border.Left, dpi.DpiScaleX),
                        RoundLayoutValue(border.Top, dpi.DpiScaleY));

                    if (FrameworkAppContextSwitches.DoNotApplyLayoutRoundingToMarginsAndBorderThickness)
                        ptBR = new Point(RoundLayoutValue(RenderSize.Width - border.Right, dpi.DpiScaleX),
                            RoundLayoutValue(RenderSize.Height - border.Bottom, dpi.DpiScaleY));
                    else
                        ptBR = new Point(RenderSize.Width - RoundLayoutValue(border.Right, dpi.DpiScaleX),
                            RenderSize.Height - RoundLayoutValue(border.Bottom, dpi.DpiScaleY));
                }
                else
                {
                    ptTL = new Point(border.Left, border.Top);
                    ptBR = new Point(RenderSize.Width - border.Right, RenderSize.Height - border.Bottom);
                }

                // Do not draw background if the borders are so large that they overlap.
                if (ptBR.X > ptTL.X && ptBR.Y > ptTL.Y)
                {
                    if (roundedCorners)
                    {
                        Radii innerRadii = new(cornerRadius, border, false); // Determine the inner edge radius
                        var innerCornerRadius =
                            innerRadii.TopLeft; // Already validated that all corners have the same radius
                        dc.DrawRoundedRectangle(background, null, new Rect(ptTL, ptBR), innerCornerRadius,
                            innerCornerRadius);
                    }
                    else
                    {
                        dc.DrawRectangle(background, null, new Rect(ptTL, ptBR));
                    }
                }
            }
        }
    }


    // Helper function to add up the left and right size as width, as well as the top and bottom size as height
    private static Size HelperCollapseThickness(Thickness th)
    {
        return new Size(th.Left + th.Right, th.Top + th.Bottom);
    }

    private static bool AreUniformCorners(CornerRadius borderRadii)
    {
        var topLeft = borderRadii.TopLeft;
        return DoubleUtil.AreClose(topLeft, borderRadii.TopRight) &&
               DoubleUtil.AreClose(topLeft, borderRadii.BottomLeft) &&
               DoubleUtil.AreClose(topLeft, borderRadii.BottomRight);
    }

    private static Rect HelperDeflateRect(Rect rt, Thickness thick)
    {
        return new Rect(rt.Left + thick.Left,
            rt.Top + thick.Top,
            Math.Max(0.0, rt.Width - thick.Left - thick.Right),
            Math.Max(0.0, rt.Height - thick.Top - thick.Bottom));
    }

    private static void GenerateGeometry(StreamGeometryContext ctx, Rect rect, Radii radii)
    {
        //
        //  compute the coordinates of the key points
        //

        Point topLeft = new(radii.LeftTop, 0);
        Point topRight = new(rect.Width - radii.RightTop, 0);
        Point rightTop = new(rect.Width, radii.TopRight);
        Point rightBottom = new(rect.Width, rect.Height - radii.BottomRight);
        Point bottomRight = new(rect.Width - radii.RightBottom, rect.Height);
        Point bottomLeft = new(radii.LeftBottom, rect.Height);
        Point leftBottom = new(0, rect.Height - radii.BottomLeft);
        Point leftTop = new(0, radii.TopLeft);

        //
        //  check keypoints for overlap and resolve by partitioning radii according to
        //  the percentage of each one.  
        //

        //  top edge is handled here
        if (topLeft.X > topRight.X)
        {
            var v = radii.LeftTop / (radii.LeftTop + radii.RightTop) * rect.Width;
            topLeft.X = v;
            topRight.X = v;
        }

        //  right edge
        if (rightTop.Y > rightBottom.Y)
        {
            var v = radii.TopRight / (radii.TopRight + radii.BottomRight) * rect.Height;
            rightTop.Y = v;
            rightBottom.Y = v;
        }

        //  bottom edge
        if (bottomRight.X < bottomLeft.X)
        {
            var v = radii.LeftBottom / (radii.LeftBottom + radii.RightBottom) * rect.Width;
            bottomRight.X = v;
            bottomLeft.X = v;
        }

        // left edge
        if (leftBottom.Y < leftTop.Y)
        {
            var v = radii.TopLeft / (radii.TopLeft + radii.BottomLeft) * rect.Height;
            leftBottom.Y = v;
            leftTop.Y = v;
        }

        //
        //  add on offsets
        //

        Vector offset = new(rect.TopLeft.X, rect.TopLeft.Y);
        topLeft += offset;
        topRight += offset;
        rightTop += offset;
        rightBottom += offset;
        bottomRight += offset;
        bottomLeft += offset;
        leftBottom += offset;
        leftTop += offset;

        //
        //  create the border geometry
        //
        ctx.BeginFigure(topLeft, true /* is filled */, true /* is closed */);

        // Top line
        ctx.LineTo(topRight, true /* is stroked */, false /* is smooth join */);

        // Upper-right corner
        var radiusX = rect.TopRight.X - topRight.X;
        var radiusY = rightTop.Y - rect.TopRight.Y;
        if (!DoubleUtil.IsZero(radiusX)
            || !DoubleUtil.IsZero(radiusY))
            ctx.ArcTo(rightTop, new Size(radiusX, radiusY), 0, false, SweepDirection.Clockwise, true, false);

        // Right line
        ctx.LineTo(rightBottom, true /* is stroked */, false /* is smooth join */);

        // Lower-right corner
        radiusX = rect.BottomRight.X - bottomRight.X;
        radiusY = rect.BottomRight.Y - rightBottom.Y;
        if (!DoubleUtil.IsZero(radiusX)
            || !DoubleUtil.IsZero(radiusY))
            ctx.ArcTo(bottomRight, new Size(radiusX, radiusY), 0, false, SweepDirection.Clockwise, true, false);

        // Bottom line
        ctx.LineTo(bottomLeft, true /* is stroked */, false /* is smooth join */);

        // Lower-left corner
        radiusX = bottomLeft.X - rect.BottomLeft.X;
        radiusY = rect.BottomLeft.Y - leftBottom.Y;
        if (!DoubleUtil.IsZero(radiusX)
            || !DoubleUtil.IsZero(radiusY))
            ctx.ArcTo(leftBottom, new Size(radiusX, radiusY), 0, false, SweepDirection.Clockwise, true, false);

        // Left line
        ctx.LineTo(leftTop, true /* is stroked */, false /* is smooth join */);

        // Upper-left corner
        radiusX = topLeft.X - rect.TopLeft.X;
        radiusY = leftTop.Y - rect.TopLeft.Y;
        if (!DoubleUtil.IsZero(radiusX)
            || !DoubleUtil.IsZero(radiusY))
            ctx.ArcTo(topLeft, new Size(radiusX, radiusY), 0, false, SweepDirection.Clockwise, true, false);
    }


    private struct Radii
    {
        internal Radii(CornerRadius radii, Thickness borders, bool outer)
        {
            var left = 0.5 * borders.Left;
            var top = 0.5 * borders.Top;
            var right = 0.5 * borders.Right;
            var bottom = 0.5 * borders.Bottom;

            if (outer)
            {
                if (DoubleUtil.IsZero(radii.TopLeft))
                {
                    LeftTop = TopLeft = 0.0;
                }
                else
                {
                    LeftTop = radii.TopLeft + left;
                    TopLeft = radii.TopLeft + top;
                }

                if (DoubleUtil.IsZero(radii.TopRight))
                {
                    TopRight = RightTop = 0.0;
                }
                else
                {
                    TopRight = radii.TopRight + top;
                    RightTop = radii.TopRight + right;
                }

                if (DoubleUtil.IsZero(radii.BottomRight))
                {
                    RightBottom = BottomRight = 0.0;
                }
                else
                {
                    RightBottom = radii.BottomRight + right;
                    BottomRight = radii.BottomRight + bottom;
                }

                if (DoubleUtil.IsZero(radii.BottomLeft))
                {
                    BottomLeft = LeftBottom = 0.0;
                }
                else
                {
                    BottomLeft = radii.BottomLeft + bottom;
                    LeftBottom = radii.BottomLeft + left;
                }
            }
            else
            {
                LeftTop = Math.Max(0.0, radii.TopLeft - left);
                TopLeft = Math.Max(0.0, radii.TopLeft - top);
                TopRight = Math.Max(0.0, radii.TopRight - top);
                RightTop = Math.Max(0.0, radii.TopRight - right);
                RightBottom = Math.Max(0.0, radii.BottomRight - right);
                BottomRight = Math.Max(0.0, radii.BottomRight - bottom);
                BottomLeft = Math.Max(0.0, radii.BottomLeft - bottom);
                LeftBottom = Math.Max(0.0, radii.BottomLeft - left);
            }
        }

        internal readonly double LeftTop;
        internal readonly double TopLeft;
        internal readonly double TopRight;
        internal readonly double RightTop;
        internal readonly double RightBottom;
        internal readonly double BottomRight;
        internal readonly double BottomLeft;
        internal readonly double LeftBottom;
    }
}