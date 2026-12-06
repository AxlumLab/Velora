// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#if WPF_XPLAT
#nullable enable

using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using MS.Internal.Media;
using Wpf.Platform.Rendering;
using Wpf.Platform.Text;
using PalPointF = Wpf.Platform.Rendering.PointF;

namespace System.Windows.Media.Xplat;

internal sealed class XplatDrawingContext : DrawingContextWalker
{
    private readonly IDisplayListBuilder _builder;
    private readonly Stack<double> _opacityStack = new();
    private double _currentOpacity = 1.0;

    public XplatDrawingContext(IDisplayListBuilder builder)
    {
        _builder = builder ?? throw new ArgumentNullException(nameof(builder));
    }

    internal static ColorF ToColorF(Color color, double opacityMultiplier = 1.0)
    {
        var alpha = (float)Math.Clamp(color.A / 255.0 * opacityMultiplier, 0.0, 1.0);
        return new ColorF(color.R / 255f, color.G / 255f, color.B / 255f, alpha);
    }

    internal static RectF ToRectF(Rect rect)
    {
        return new RectF((float)rect.X, (float)rect.Y, (float)rect.Width, (float)rect.Height);
    }

    internal static RoundedRectF ToRoundedRectF(Rect rect, double radiusX, double radiusY)
    {
        var rx = (float)Math.Max(0.0, radiusX);
        var ry = (float)Math.Max(0.0, radiusY);
        return new RoundedRectF(ToRectF(rect), rx, ry, rx, ry, rx, ry, rx, ry);
    }

    internal static Matrix3x2F ToMatrix3x2F(Matrix m)
    {
        return new Matrix3x2F((float)m.M11, (float)m.M12, (float)m.M21, (float)m.M22, (float)m.OffsetX,
            (float)m.OffsetY);
    }

    private bool TryCreateFillPaint(Brush? brush, out PaintDesc paint)
    {
        paint = default;
        if (brush is null) return false;

        if (brush is SolidColorBrush scb)
        {
            paint = new PaintDesc(ToColorF(scb.Color, scb.Opacity));
            return true;
        }

        if (brush is GradientBrush gb && gb.GradientStops.Count > 0)
        {
            paint = new PaintDesc(ToColorF(gb.GradientStops[0].Color, gb.Opacity));
            return true;
        }

        return false;
    }

    private bool TryCreateStrokePaint(Pen? pen, out PaintDesc paint)
    {
        paint = default;
        if (pen is null || pen.Brush is null || pen.Thickness <= 0) return false;

        if (!TryCreateFillPaint(pen.Brush, out var brushPaint)) return false;

        paint = new PaintDesc(brushPaint.Color, PaintStyle.Stroke, (float)pen.Thickness);
        return true;
    }

    public override void DrawLine(Pen? pen, Point point0, Point point1)
    {
        if (TryCreateStrokePaint(pen, out var paint))
            _builder.DrawLine(
                new PalPointF((float)point0.X, (float)point0.Y),
                new PalPointF((float)point1.X, (float)point1.Y),
                paint);
    }

    public override void DrawLine(Pen? pen, Point point0, AnimationClock? point0Animations, Point point1,
        AnimationClock? point1Animations)
    {
        DrawLine(pen, point0, point1);
    }

    public override void DrawRectangle(Brush? brush, Pen? pen, Rect rectangle)
    {
        if (rectangle.IsEmpty) return;

        var rectF = ToRectF(rectangle);
        if (TryCreateFillPaint(brush, out var fillPaint)) _builder.DrawRect(rectF, fillPaint);

        if (TryCreateStrokePaint(pen, out var strokePaint)) _builder.DrawRect(rectF, strokePaint);
    }

    public override void DrawRectangle(Brush? brush, Pen? pen, Rect rectangle, AnimationClock? rectangleAnimations)
    {
        DrawRectangle(brush, pen, rectangle);
    }

    public override void DrawRoundedRectangle(Brush? brush, Pen? pen, Rect rectangle, double radiusX, double radiusY)
    {
        if (rectangle.IsEmpty) return;

        var rrect = ToRoundedRectF(rectangle, radiusX, radiusY);
        if (TryCreateFillPaint(brush, out var fillPaint)) _builder.DrawRoundedRect(rrect, fillPaint);

        if (TryCreateStrokePaint(pen, out var strokePaint)) _builder.DrawRoundedRect(rrect, strokePaint);
    }

    public override void DrawRoundedRectangle(Brush? brush, Pen? pen, Rect rectangle,
        AnimationClock? rectangleAnimations, double radiusX, AnimationClock? radiusXAnimations, double radiusY,
        AnimationClock? radiusYAnimations)
    {
        DrawRoundedRectangle(brush, pen, rectangle, radiusX, radiusY);
    }

    public override void DrawEllipse(Brush? brush, Pen? pen, Point center, double radiusX, double radiusY)
    {
        var bounds = new Rect(center.X - radiusX, center.Y - radiusY, radiusX * 2.0, radiusY * 2.0);
        DrawRoundedRectangle(brush, pen, bounds, radiusX, radiusY);
    }

    public override void DrawEllipse(Brush? brush, Pen? pen, Point center, AnimationClock? centerAnimations,
        double radiusX, AnimationClock? radiusXAnimations, double radiusY, AnimationClock? radiusYAnimations)
    {
        DrawEllipse(brush, pen, center, radiusX, radiusY);
    }

    public override void DrawGeometry(Brush? brush, Pen? pen, Geometry? geometry)
    {
        if (geometry == null) return;

        var transform = geometry.Transform;
        var hasTransform = transform is not null && !transform.Value.IsIdentity;
        if (hasTransform)
        {
            _builder.Save();
            _builder.Transform(ToMatrix3x2F(transform!.Value));
        }

        try
        {
            switch (geometry)
            {
                case RectangleGeometry rg:
                    DrawRoundedRectangle(brush, pen, rg.Rect, rg.RadiusX, rg.RadiusY);
                    return;

                case LineGeometry lg:
                    DrawLine(pen, lg.StartPoint, lg.EndPoint);
                    return;

                case EllipseGeometry eg:
                    DrawEllipse(brush, pen, eg.Center, eg.RadiusX, eg.RadiusY);
                    return;

                case GeometryGroup gg:
                    for (var i = 0; i < gg.Children.Count; i++) DrawGeometry(brush, pen, gg.Children[i]);
                    return;

                default:
                    var path = geometry as PathGeometry ?? geometry.GetFlattenedPathGeometry();
                    if (path != null) DrawFlattenedPath(brush, pen, path);
                    return;
            }
        }
        finally
        {
            if (hasTransform) _builder.Restore();
        }
    }

    private void DrawFlattenedPath(Brush? brush, Pen? pen, PathGeometry path)
    {
        var bounds = path.Bounds;
        if (!bounds.IsEmpty && TryCreateFillPaint(brush, out var fillPaint))
            _builder.DrawRect(ToRectF(bounds), fillPaint);

        if (!TryCreateStrokePaint(pen, out var strokePaint)) return;

        foreach (var figure in path.Figures)
        {
            var current = figure.StartPoint;
            foreach (var segment in figure.Segments)
                switch (segment)
                {
                    case LineSegment ls:
                        if (ls.IsStroked)
                            _builder.DrawLine(
                                new PalPointF((float)current.X, (float)current.Y),
                                new PalPointF((float)ls.Point.X, (float)ls.Point.Y),
                                strokePaint);
                        current = ls.Point;
                        break;

                    case PolyLineSegment pls:
                        for (var i = 0; i < pls.Points.Count; i++)
                        {
                            var next = pls.Points[i];
                            if (pls.IsStroked)
                                _builder.DrawLine(
                                    new PalPointF((float)current.X, (float)current.Y),
                                    new PalPointF((float)next.X, (float)next.Y),
                                    strokePaint);
                            current = next;
                        }

                        break;
                }

            if (figure.IsClosed && current != figure.StartPoint)
                _builder.DrawLine(
                    new PalPointF((float)current.X, (float)current.Y),
                    new PalPointF((float)figure.StartPoint.X, (float)figure.StartPoint.Y),
                    strokePaint);
        }
    }

    public override void DrawImage(ImageSource? imageSource, Rect rectangle)
    {
        if (imageSource is null || rectangle.IsEmpty) return;

        if (imageSource is DrawingImage di && di.Drawing is not null)
        {
            DrawDrawing(di.Drawing);
            return;
        }

        if (imageSource is BitmapSource bs && bs.XplatImageId.Value != 0)
        {
            var srcRect = new RectF(0f, 0f, bs.PixelWidth, bs.PixelHeight);
            _builder.DrawImage(bs.XplatImageId, srcRect, ToRectF(rectangle), (float)_currentOpacity);
        }
    }

    public override void DrawImage(ImageSource? imageSource, Rect rectangle, AnimationClock? rectangleAnimations)
    {
        DrawImage(imageSource, rectangle);
    }

    public override void DrawGlyphRun(Brush? foregroundBrush, GlyphRun? glyphRun)
    {
        if (glyphRun is null) return;

        var paint = TryCreateFillPaint(foregroundBrush, out var fillPaint)
            ? fillPaint
            : new PaintDesc(new ColorF(0f, 0f, 0f, (float)_currentOpacity));

        var positioned = glyphRun.XplatPositionedGlyphs;
        if (positioned is null || positioned.Length == 0)
        {
            var indices = glyphRun.GlyphIndices;
            if (indices is null || indices.Count == 0) return;

            var advances = glyphRun.AdvanceWidths;
            var offsets = glyphRun.GlyphOffsets;
            positioned = new PositionedGlyph[indices.Count];
            for (var i = 0; i < indices.Count; i++)
            {
                var adv = advances is not null && i < advances.Count ? (float)advances[i] : 0f;
                var ox = offsets is not null && i < offsets.Count ? (float)offsets[i].X : 0f;
                var oy = offsets is not null && i < offsets.Count ? (float)offsets[i].Y : 0f;
                positioned[i] = new PositionedGlyph(indices[i], adv, ox, oy);
            }
        }

        var faceId = glyphRun.XplatFontFaceId.Value != 0
            ? glyphRun.XplatFontFaceId
            : glyphRun.GlyphTypeface?.XplatFontFaceId ?? default;

        var desc = new GlyphRunDesc(
            faceId,
            (float)glyphRun.FontRenderingEmSize,
            (float)glyphRun.BaselineOrigin.X,
            (float)glyphRun.BaselineOrigin.Y,
            positioned);

        _builder.DrawGlyphRun(desc, paint);
    }

    public override void DrawDrawing(Drawing? drawing)
    {
        if (drawing == null) return;

        switch (drawing)
        {
            case GeometryDrawing gd:
                DrawGeometry(gd.Brush, gd.Pen, gd.Geometry);
                break;
            case GlyphRunDrawing grd:
                DrawGlyphRun(grd.ForegroundBrush, grd.GlyphRun);
                break;
            case ImageDrawing id:
                DrawImage(id.ImageSource, id.Rect);
                break;
            case DrawingGroup dg:
                var pushes = 0;
                if (dg.Transform != null && !dg.Transform.Value.IsIdentity)
                {
                    PushTransform(dg.Transform);
                    pushes++;
                }

                if (dg.ClipGeometry != null)
                {
                    PushClip(dg.ClipGeometry);
                    pushes++;
                }

                if (dg.Opacity < 1.0)
                {
                    PushOpacity(dg.Opacity);
                    pushes++;
                }

                try
                {
                    for (var i = 0; i < dg.Children.Count; i++) DrawDrawing(dg.Children[i]);
                }
                finally
                {
                    for (var i = 0; i < pushes; i++) Pop();
                }

                break;
        }
    }

    public override void DrawVideo(MediaPlayer? player, Rect rectangle)
    {
    }

    public override void DrawVideo(MediaPlayer? player, Rect rectangle, AnimationClock? rectangleAnimations)
    {
    }

    public override void PushClip(Geometry? clipGeometry)
    {
        _builder.Save();
        _opacityStack.Push(_currentOpacity);

        if (clipGeometry is RectangleGeometry rg)
        {
            if (rg.RadiusX > 0 || rg.RadiusY > 0)
                _builder.ClipRoundedRect(ToRoundedRectF(rg.Rect, rg.RadiusX, rg.RadiusY));
            else
                _builder.ClipRect(ToRectF(rg.Rect));
        }
        else if (clipGeometry is not null && !clipGeometry.Bounds.IsEmpty)
        {
            _builder.ClipRect(ToRectF(clipGeometry.Bounds));
        }
    }

    public override void PushOpacityMask(Brush? opacityMask)
    {
        _builder.Save();
        _opacityStack.Push(_currentOpacity);
    }

    public override void PushOpacity(double opacity)
    {
        _opacityStack.Push(_currentOpacity);
        var clamped = (float)Math.Clamp(opacity, 0.0, 1.0);
        _currentOpacity *= clamped;
        _builder.SaveLayer(new RectF(0f, 0f, 16384f, 16384f), clamped);
    }

    public override void PushOpacity(double opacity, AnimationClock? opacityAnimations)
    {
        PushOpacity(opacity);
    }

    public override void PushTransform(Transform? transform)
    {
        _builder.Save();
        _opacityStack.Push(_currentOpacity);
        if (transform is not null && !transform.Value.IsIdentity) _builder.Transform(ToMatrix3x2F(transform.Value));
    }

    public override void PushGuidelineSet(GuidelineSet? guidelines)
    {
        _builder.Save();
        _opacityStack.Push(_currentOpacity);
    }

    internal override void PushGuidelineY1(double coordinate)
    {
        _builder.Save();
        _opacityStack.Push(_currentOpacity);
    }

    internal override void PushGuidelineY2(double leadingCoordinate, double offsetToDrivenCoordinate)
    {
        _builder.Save();
        _opacityStack.Push(_currentOpacity);
    }

    [Obsolete(VisualTreeUtils.BitmapEffectObsoleteMessage)]
    public override void PushEffect(BitmapEffect? effect, BitmapEffectInput? effectInput)
    {
        _builder.Save();
        _opacityStack.Push(_currentOpacity);
    }

    public override void Pop()
    {
        if (_opacityStack.Count > 0) _currentOpacity = _opacityStack.Pop();
        _builder.Restore();
    }
}

#endif