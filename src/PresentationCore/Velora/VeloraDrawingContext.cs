// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#if WPF_XPLAT
#nullable enable

using System.Runtime.InteropServices;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using MS.Internal.Media;
using Wpf.Platform.Rendering;
using Wpf.Platform.Text;
using PalPointF = Wpf.Platform.Rendering.PointF;

namespace System.Windows.Media.Velora;

internal sealed class VeloraDrawingContext : DrawingContextWalker
{
    private readonly IDisplayListBuilder _builder;
    private readonly Stack<double> _opacityStack = new();
    private readonly Stack<Brush?> _maskStack = new();
    private readonly Rect _contentBounds;
    private double _currentOpacity = 1.0;
    [ThreadStatic] private static int s_brushDepth;

    public VeloraDrawingContext(IDisplayListBuilder builder, Rect? contentBounds = null)
    {
        _builder = builder ?? throw new ArgumentNullException(nameof(builder));
        _contentBounds = contentBounds ?? Rect.Empty;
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
        return TryCreateFillPaint(brush, Rect.Empty, out paint);
    }

    private bool TryCreateFillPaint(Brush? brush, Rect bounds, out PaintDesc paint)
    {
        paint = default;
        if (brush is null) return false;

        if (brush is SolidColorBrush scb)
        {
            paint = new PaintDesc(ToColorF(scb.Color, scb.Opacity * _currentOpacity));
            return true;
        }

        if (brush is LinearGradientBrush lgb && lgb.GradientStops.Count > 0)
        {
            var start = lgb.StartPoint;
            var end = lgb.EndPoint;
            if (lgb.MappingMode == BrushMappingMode.RelativeToBoundingBox && !bounds.IsEmpty)
            {
                start = new Point(bounds.X + start.X * bounds.Width, bounds.Y + start.Y * bounds.Height);
                end = new Point(bounds.X + end.X * bounds.Width, bounds.Y + end.Y * bounds.Height);
            }

            var stops = BuildGradientStops(lgb.GradientStops, lgb.Opacity * _currentOpacity);
            var spread = MapSpread(lgb.SpreadMethod);
            var grad = new GradientDesc(
                BrushKind.LinearGradient,
                new PalPointF((float)start.X, (float)start.Y),
                new PalPointF((float)end.X, (float)end.Y),
                0f,
                spread,
                stops);
            // Stop colors already contain brush/current opacity; a neutral paint
            // avoids multiplying the gradient by its first stop (possibly transparent).
            paint = new PaintDesc(new ColorF(1, 1, 1, 1), Gradient: grad);
            return true;
        }

        if (brush is RadialGradientBrush rgb && rgb.GradientStops.Count > 0)
        {
            var center = rgb.Center;
            var rx = rgb.RadiusX;
            var ry = rgb.RadiusY;
            if (rgb.MappingMode == BrushMappingMode.RelativeToBoundingBox && !bounds.IsEmpty)
            {
                center = new Point(bounds.X + center.X * bounds.Width, bounds.Y + center.Y * bounds.Height);
                rx *= bounds.Width;
                ry *= bounds.Height;
            }

            var radius = (float)Math.Max(0.001, (Math.Abs(rx) + Math.Abs(ry)) * 0.5);
            var stops = BuildGradientStops(rgb.GradientStops, rgb.Opacity * _currentOpacity);
            var spread = MapSpread(rgb.SpreadMethod);
            var grad = new GradientDesc(
                BrushKind.RadialGradient,
                new PalPointF((float)center.X, (float)center.Y),
                default,
                radius,
                spread,
                stops);
            // Stop colors already contain brush/current opacity; a neutral paint
            // avoids multiplying the gradient by its first stop (possibly transparent).
            paint = new PaintDesc(new ColorF(1, 1, 1, 1), Gradient: grad);
            return true;
        }

        if (brush is GradientBrush gb && gb.GradientStops.Count > 0)
        {
            paint = new PaintDesc(ToColorF(gb.GradientStops[0].Color, gb.Opacity * _currentOpacity));
            return true;
        }

        return false;
    }

    private static GradientStopDesc[] BuildGradientStops(GradientStopCollection collection, double opacity)
    {
        var stops = new GradientStopDesc[collection.Count];
        for (var i = 0; i < collection.Count; i++)
        {
            var s = collection[i];
            stops[i] = new GradientStopDesc(
                (float)Math.Clamp(s.Offset, 0.0, 1.0),
                ToColorF(s.Color, opacity));
        }

        Array.Sort(stops, static (a, b) => a.Offset.CompareTo(b.Offset));
        return stops;
    }

    private static GradientSpreadKind MapSpread(GradientSpreadMethod method)
    {
        return method switch
        {
            GradientSpreadMethod.Reflect => GradientSpreadKind.Reflect,
            GradientSpreadMethod.Repeat => GradientSpreadKind.Repeat,
            _ => GradientSpreadKind.Pad
        };
    }

    private bool TryCreateStrokePaint(Pen? pen, out PaintDesc paint)
    {
        return TryCreateStrokePaint(pen, Rect.Empty, out paint);
    }

    private bool TryCreateStrokePaint(Pen? pen, Rect bounds, out PaintDesc paint)
    {
        paint = default;
        if (pen is null || pen.Brush is null || pen.Thickness <= 0) return false;

        if (!TryCreateFillPaint(pen.Brush, bounds, out var brushPaint)) return false;

        var cap = pen.StartLineCap switch
        {
            PenLineCap.Round => StrokeCapKind.Round,
            PenLineCap.Square => StrokeCapKind.Square,
            _ => StrokeCapKind.Butt
        };
        var join = pen.LineJoin switch
        {
            PenLineJoin.Round => StrokeJoinKind.Round,
            PenLineJoin.Bevel => StrokeJoinKind.Bevel,
            _ => StrokeJoinKind.Miter
        };
        var miter = pen.MiterLimit > 0 ? (float)pen.MiterLimit : 10.0f;

        paint = new PaintDesc(
            brushPaint.Color,
            PaintStyle.Stroke,
            (float)pen.Thickness,
            StrokeCap: cap,
            StrokeJoin: join,
            MiterLimit: miter,
            Gradient: brushPaint.Gradient);
        return true;
    }

    public override void DrawLine(Pen? pen, Point point0, Point point1)
    {
        if (HasDashes(pen))
        {
            StrokePath([PathVerb.MoveTo((float)point0.X, (float)point0.Y),
                PathVerb.LineTo((float)point1.X, (float)point1.Y)], pen!, new Rect(point0, point1));
            return;
        }
        if (TryCreateStrokePaint(pen, new Rect(point0, point1), out var paint))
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
        if (brush is TileBrush tb)
            DrawTileBrush(tb, rectangle, 0.0, 0.0);
        else if (TryCreateFillPaint(brush, rectangle, out var fillPaint))
            _builder.DrawRect(rectF, fillPaint);

        if (HasDashes(pen)) StrokePath(RectangleVerbs(rectangle, 0, 0), pen!, rectangle);
        else if (TryCreateStrokePaint(pen, rectangle, out var strokePaint)) _builder.DrawRect(rectF, strokePaint);
    }

    public override void DrawRectangle(Brush? brush, Pen? pen, Rect rectangle, AnimationClock? rectangleAnimations)
    {
        DrawRectangle(brush, pen, rectangle);
    }

    public override void DrawRoundedRectangle(Brush? brush, Pen? pen, Rect rectangle, double radiusX, double radiusY)
    {
        if (rectangle.IsEmpty) return;

        var rrect = ToRoundedRectF(rectangle, radiusX, radiusY);
        if (brush is TileBrush tb)
            DrawTileBrush(tb, rectangle, radiusX, radiusY);
        else if (TryCreateFillPaint(brush, rectangle, out var fillPaint))
            _builder.DrawRoundedRect(rrect, fillPaint);

        if (HasDashes(pen)) StrokePath(RectangleVerbs(rectangle, radiusX, radiusY), pen!, rectangle);
        else if (TryCreateStrokePaint(pen, rectangle, out var strokePaint)) _builder.DrawRoundedRect(rrect, strokePaint);
    }

    // TileBrush content is drawn in its own coordinates and clipped at both the
    // destination geometry and each tile, including UniformToFill overflow.
    private void DrawTileBrush(TileBrush brush, Rect bounds, double radiusX = 0, double radiusY = 0)
    {
        if (s_brushDepth >= 4 || bounds.IsEmpty || bounds.Width <= 0 || bounds.Height <= 0) return;
        if (brush is VisualBrush { AutoLayoutContent: true, Visual: UIElement element } &&
            VisualTreeHelper.GetParent(element) == null && !element.IsArrangeValid)
        {
            element.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            element.Arrange(new Rect(element.DesiredSize));
        }
        var content = brush switch
        {
            DrawingBrush db when db.Drawing != null => db.Drawing.Bounds,
            VisualBrush vb when vb.Visual != null => VeloraVisualRenderer.GetContentBounds(vb.Visual),
            ImageBrush ib when ib.ImageSource is BitmapSource bs => new Rect(0, 0, bs.Width, bs.Height),
            _ => Rect.Empty
        };
        if (content.IsEmpty || content.Width <= 0 || content.Height <= 0) return;
        static Rect MapBox(Rect r, Rect basis) => new(basis.X + r.X * basis.Width,
            basis.Y + r.Y * basis.Height, r.Width * basis.Width, r.Height * basis.Height);
        var viewbox = brush.ViewboxUnits == BrushMappingMode.RelativeToBoundingBox
            ? MapBox(brush.Viewbox, content) : brush.Viewbox;
        var viewport = brush.ViewportUnits == BrushMappingMode.RelativeToBoundingBox
            ? MapBox(brush.Viewport, bounds) : brush.Viewport;
        if (viewbox.IsEmpty || viewport.IsEmpty || viewbox.Width <= 0 || viewbox.Height <= 0 ||
            viewport.Width <= 0 || viewport.Height <= 0) return;
        var sx = viewport.Width / viewbox.Width;
        var sy = viewport.Height / viewbox.Height;
        if (brush.Stretch == Stretch.None) sx = sy = 1;
        else if (brush.Stretch == Stretch.Uniform) sx = sy = Math.Min(sx, sy);
        else if (brush.Stretch == Stretch.UniformToFill) sx = sy = Math.Max(sx, sy);
        var ax = brush.AlignmentX == AlignmentX.Left ? 0 : brush.AlignmentX == AlignmentX.Right ? 1 : .5;
        var ay = brush.AlignmentY == AlignmentY.Top ? 0 : brush.AlignmentY == AlignmentY.Bottom ? 1 : .5;
        var mapping = new Matrix(sx, 0, 0, sy,
            viewport.X + (viewport.Width - viewbox.Width * sx) * ax - viewbox.X * sx,
            viewport.Y + (viewport.Height - viewbox.Height * sy) * ay - viewbox.Y * sy);
        var brushMatrix = Matrix.Identity;
        var relative = brush.RelativeTransform?.Value ?? Matrix.Identity;
        if (!relative.IsIdentity)
        {
            brushMatrix.Translate(-bounds.X, -bounds.Y);
            brushMatrix.Scale(1 / bounds.Width, 1 / bounds.Height);
            brushMatrix.Append(relative);
            brushMatrix.Scale(bounds.Width, bounds.Height);
            brushMatrix.Translate(bounds.X, bounds.Y);
        }
        brushMatrix.Append(brush.Transform?.Value ?? Matrix.Identity);
        if (!brushMatrix.HasInverse) return;
        var inverse = brushMatrix; inverse.Invert();
        var coverage = Rect.Transform(bounds, inverse);
        var tiled = brush.TileMode != TileMode.None;
        var firstX = tiled ? Math.Floor((coverage.Left - viewport.Left) / viewport.Width) : 0;
        var lastX = tiled ? Math.Ceiling((coverage.Right - viewport.Left) / viewport.Width) - 1 : 0;
        var firstY = tiled ? Math.Floor((coverage.Top - viewport.Top) / viewport.Height) : 0;
        var lastY = tiled ? Math.Ceiling((coverage.Bottom - viewport.Top) / viewport.Height) - 1 : 0;
        // Avoid unbounded work for degenerate viewports/transforms.
        if (!double.IsFinite(firstX + lastX + firstY + lastY) ||
            (lastX - firstX + 1) * (lastY - firstY + 1) > 65536) return;
        s_brushDepth++;
        _builder.SaveLayer(ToRectF(bounds), (float)Math.Clamp(brush.Opacity * _currentOpacity, 0, 1));
        var savedOpacity = _currentOpacity;
        _currentOpacity = 1;
        try
        {
            if (radiusX > 0 || radiusY > 0) _builder.ClipRoundedRect(ToRoundedRectF(bounds, radiusX, radiusY));
            else _builder.ClipRect(ToRectF(bounds));
            _builder.Transform(ToMatrix3x2F(brushMatrix));
            for (var y = firstY; y <= lastY; y++)
            for (var x = firstX; x <= lastX; x++)
            {
                _builder.Save();
                try
                {
                    _builder.Translate((float)(x * viewport.Width), (float)(y * viewport.Height));
                    _builder.ClipRect(ToRectF(viewport));
                    var flipX = (brush.TileMode == TileMode.FlipX || brush.TileMode == TileMode.FlipXY) && x % 2 != 0;
                    var flipY = (brush.TileMode == TileMode.FlipY || brush.TileMode == TileMode.FlipXY) && y % 2 != 0;
                    if (flipX || flipY)
                        _builder.Transform(new Matrix3x2F(flipX ? -1 : 1, 0, 0, flipY ? -1 : 1,
                            flipX ? (float)(2 * viewport.X + viewport.Width) : 0,
                            flipY ? (float)(2 * viewport.Y + viewport.Height) : 0));
                    _builder.Transform(ToMatrix3x2F(mapping));
                    _builder.ClipRect(ToRectF(viewbox));
                    switch (brush)
                    {
                        case DrawingBrush db: DrawDrawing(db.Drawing); break;
                        case VisualBrush vb when vb.Visual != null:
                            VeloraVisualRenderer.RenderBrushVisual(vb.Visual, _builder); break;
                        case ImageBrush ib when ib.ImageSource is BitmapSource bs && bs.VeloraImageId.Value != 0:
                            _builder.DrawImage(bs.VeloraImageId, new RectF(0, 0, bs.PixelWidth, bs.PixelHeight),
                                ToRectF(content), 1); break;
                    }
                }
                finally { _builder.Restore(); }
            }
        }
        finally
        {
            _currentOpacity = savedOpacity;
            _builder.Restore();
            s_brushDepth--;
        }
    }

    private static bool HasDashes(Pen? pen) => pen?.DashStyle?.Dashes.Count > 0;

    private static PathVerb[] RectangleVerbs(Rect r, double rx, double ry)
    {
        rx = Math.Clamp(rx, 0, r.Width / 2); ry = Math.Clamp(ry, 0, r.Height / 2);
        const double k = .5522847498307936;
        return [PathVerb.MoveTo((float)(r.Left + rx), (float)r.Top),
            PathVerb.LineTo((float)(r.Right - rx), (float)r.Top),
            PathVerb.CubicTo((float)(r.Right - rx + k * rx), (float)r.Top, (float)r.Right, (float)(r.Top + ry - k * ry), (float)r.Right, (float)(r.Top + ry)),
            PathVerb.LineTo((float)r.Right, (float)(r.Bottom - ry)),
            PathVerb.CubicTo((float)r.Right, (float)(r.Bottom - ry + k * ry), (float)(r.Right - rx + k * rx), (float)r.Bottom, (float)(r.Right - rx), (float)r.Bottom),
            PathVerb.LineTo((float)(r.Left + rx), (float)r.Bottom),
            PathVerb.CubicTo((float)(r.Left + rx - k * rx), (float)r.Bottom, (float)r.Left, (float)(r.Bottom - ry + k * ry), (float)r.Left, (float)(r.Bottom - ry)),
            PathVerb.LineTo((float)r.Left, (float)(r.Top + ry)),
            PathVerb.CubicTo((float)r.Left, (float)(r.Top + ry - k * ry), (float)(r.Left + rx - k * rx), (float)r.Top, (float)(r.Left + rx), (float)r.Top), PathVerb.Close()];
    }

    private void StrokePath(ReadOnlySpan<PathVerb> verbs, Pen pen, Rect bounds)
    {
        if (!TryCreateStrokePaint(pen, bounds, out var paint)) return;
        if (!HasDashes(pen)) { _builder.DrawPath(verbs, FillRuleKind.NonZero, paint); return; }
        var dashes = pen.DashStyle.Dashes;
        var count = dashes.Count % 2 == 0 ? dashes.Count : dashes.Count * 2;
        var pattern = new double[count];
        double period = 0;
        for (var i = 0; i < count; i++)
        {
            var length = dashes[i % dashes.Count] * pen.Thickness;
            if (!double.IsFinite(length) || length < 0) return;
            period += pattern[i] = length;
        }
        if (period <= 1e-9 || !double.IsFinite(period)) return;
        paint = paint with { StrokeCap = pen.DashCap == PenLineCap.Round ? StrokeCapKind.Round :
            pen.DashCap == PenLineCap.Square ? StrokeCapKind.Square : StrokeCapKind.Butt };
        var result = new List<PathVerb>();
        var index = 0; double remaining = 0;
        var continuing = false;
        void Reset()
        {
            var offset = pen.DashStyle.Offset * pen.Thickness;
            offset = double.IsFinite(offset) ? (offset % period + period) % period : 0;
            index = 0;
            while (offset > 0 && offset >= pattern[index]) { offset -= pattern[index]; index = (index + 1) % count; }
            remaining = pattern[index] - offset;
            continuing = false;
        }
        void Segment(Point a, Point b)
        {
            var delta = b - a; var length = delta.Length;
            if (!double.IsFinite(length) || length <= 1e-9) return;
            double position = 0;
            while (position < length && result.Count < 1_000_000)
            {
                if (remaining <= 1e-9)
                {
                    if ((index & 1) == 0 && pattern[index] == 0 && paint.StrokeCap != StrokeCapKind.Butt)
                    {
                        var dot = a + delta * (position / length);
                        result.Add(PathVerb.MoveTo((float)dot.X, (float)dot.Y));
                        result.Add(PathVerb.LineTo((float)(dot.X + delta.X / length * 1e-4), (float)(dot.Y + delta.Y / length * 1e-4)));
                    }
                    index = (index + 1) % count; remaining = pattern[index]; continuing = false;
                    continue;
                }
                var take = Math.Min(remaining, length - position);
                if ((index & 1) == 0)
                {
                    var start = a + delta * (position / length);
                    var end = a + delta * ((position + take) / length);
                    if (!continuing) result.Add(PathVerb.MoveTo((float)start.X, (float)start.Y));
                    result.Add(PathVerb.LineTo((float)end.X, (float)end.Y));
                    continuing = true;
                }
                else continuing = false;
                position += take; remaining -= take;
            }
        }
        void Cubic(Point a, Point b, Point c, Point d, int depth = 0)
        {
            var chord = (d - a).Length;
            if (depth >= 12 || (b - a).Length + (c - b).Length + (d - c).Length - chord < .01)
            { Segment(a, d); return; }
            var ab = a + (b - a) * .5; var bc = b + (c - b) * .5; var cd = c + (d - c) * .5;
            var abc = ab + (bc - ab) * .5; var bcd = bc + (cd - bc) * .5; var mid = abc + (bcd - abc) * .5;
            Cubic(a, ab, abc, mid, depth + 1); Cubic(mid, bcd, cd, d, depth + 1);
        }
        Point current = default, first = default;
        Reset();
        foreach (var verb in verbs)
        {
            var p0 = new Point(verb.X0, verb.Y0); var p1 = new Point(verb.X1, verb.Y1); var p2 = new Point(verb.X2, verb.Y2);
            switch (verb.Kind)
            {
                case PathVerbKind.MoveTo: current = first = p0; Reset(); break;
                case PathVerbKind.LineTo: Segment(current, p0); current = p0; break;
                case PathVerbKind.QuadTo:
                    Cubic(current, current + (p0 - current) * (2.0 / 3), p1 + (p0 - p1) * (2.0 / 3), p1); current = p1; break;
                case PathVerbKind.CubicTo: Cubic(current, p0, p1, p2); current = p2; break;
                case PathVerbKind.Close: Segment(current, first); current = first; break;
            }
        }
        if (result.Count > 0) _builder.DrawPath(CollectionsMarshal.AsSpan(result), FillRuleKind.NonZero, paint);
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
                    var path = geometry as PathGeometry ?? PathGeometry.CreateFromGeometry(geometry);
                    if (path != null) DrawPathGeometry(brush, pen, path);
                    return;
            }
        }
        finally
        {
            if (hasTransform) _builder.Restore();
        }
    }

    private void DrawPathGeometry(Brush? brush, Pen? pen, PathGeometry path)
    {
        var verbs = new List<PathVerb>();
        if (!TryBuildPathVerbs(path, verbs)) return;

        var fillRule = path.FillRule == FillRule.EvenOdd ? FillRuleKind.EvenOdd : FillRuleKind.NonZero;
        var span = CollectionsMarshal.AsSpan(verbs);
        var bounds = path.Bounds;

        if (brush is TileBrush tile)
        {
            _builder.Save();
            try { _builder.ClipPath(span, fillRule); DrawTileBrush(tile, bounds); }
            finally { _builder.Restore(); }
        }
        else if (TryCreateFillPaint(brush, bounds, out var fillPaint))
            _builder.DrawPath(span, fillRule, fillPaint);

        if (HasDashes(pen)) StrokePath(span, pen!, bounds);
        else if (TryCreateStrokePaint(pen, bounds, out var strokePaint))
            _builder.DrawPath(span, fillRule, strokePaint);
    }

    internal static bool TryBuildPathVerbs(PathGeometry path, List<PathVerb> verbs)
    {
        foreach (var figure in path.Figures)
        {
            var current = figure.StartPoint;
            verbs.Add(PathVerb.MoveTo((float)current.X, (float)current.Y));

            foreach (var segment in figure.Segments)
            {
                switch (segment)
                {
                    case LineSegment ls:
                        verbs.Add(PathVerb.LineTo((float)ls.Point.X, (float)ls.Point.Y));
                        current = ls.Point;
                        break;

                    case PolyLineSegment pls:
                        for (var i = 0; i < pls.Points.Count; i++)
                        {
                            var pt = pls.Points[i];
                            verbs.Add(PathVerb.LineTo((float)pt.X, (float)pt.Y));
                            current = pt;
                        }
                        break;

                    case BezierSegment bs:
                        verbs.Add(PathVerb.CubicTo(
                            (float)bs.Point1.X, (float)bs.Point1.Y,
                            (float)bs.Point2.X, (float)bs.Point2.Y,
                            (float)bs.Point3.X, (float)bs.Point3.Y));
                        current = bs.Point3;
                        break;

                    case PolyBezierSegment pbs:
                        for (var i = 0; i + 2 < pbs.Points.Count; i += 3)
                        {
                            var p1 = pbs.Points[i];
                            var p2 = pbs.Points[i + 1];
                            var p3 = pbs.Points[i + 2];
                            verbs.Add(PathVerb.CubicTo(
                                (float)p1.X, (float)p1.Y,
                                (float)p2.X, (float)p2.Y,
                                (float)p3.X, (float)p3.Y));
                            current = p3;
                        }
                        break;

                    case QuadraticBezierSegment qbs:
                        verbs.Add(PathVerb.QuadTo(
                            (float)qbs.Point1.X, (float)qbs.Point1.Y,
                            (float)qbs.Point2.X, (float)qbs.Point2.Y));
                        current = qbs.Point2;
                        break;

                    case PolyQuadraticBezierSegment pqbs:
                        for (var i = 0; i + 1 < pqbs.Points.Count; i += 2)
                        {
                            var p1 = pqbs.Points[i];
                            var p2 = pqbs.Points[i + 1];
                            verbs.Add(PathVerb.QuadTo(
                                (float)p1.X, (float)p1.Y,
                                (float)p2.X, (float)p2.Y));
                            current = p2;
                        }
                        break;

                    case ArcSegment arc:
                        AppendArcAsCubics(verbs, current, arc);
                        current = arc.Point;
                        break;
                }
            }

            if (figure.IsClosed)
                verbs.Add(PathVerb.Close());
        }

        return verbs.Count > 0;
    }

    private static void AppendArcAsCubics(List<PathVerb> verbs, Point start, ArcSegment arc)
    {
        var end = arc.Point;
        if (start == end) return;

        var rx = Math.Abs(arc.Size.Width);
        var ry = Math.Abs(arc.Size.Height);
        if (rx < 1e-6 || ry < 1e-6)
        {
            verbs.Add(PathVerb.LineTo((float)end.X, (float)end.Y));
            return;
        }

        var phi = arc.RotationAngle * Math.PI / 180.0;
        var cosPhi = Math.Cos(phi);
        var sinPhi = Math.Sin(phi);

        var dx2 = (start.X - end.X) * 0.5;
        var dy2 = (start.Y - end.Y) * 0.5;
        var x1p = cosPhi * dx2 + sinPhi * dy2;
        var y1p = -sinPhi * dx2 + cosPhi * dy2;

        var rx2 = rx * rx;
        var ry2 = ry * ry;
        var x1p2 = x1p * x1p;
        var y1p2 = y1p * y1p;

        var lambda = x1p2 / rx2 + y1p2 / ry2;
        if (lambda > 1.0)
        {
            var scale = Math.Sqrt(lambda);
            rx *= scale;
            ry *= scale;
            rx2 = rx * rx;
            ry2 = ry * ry;
        }

        var num = Math.Max(0.0, rx2 * ry2 - rx2 * y1p2 - ry2 * x1p2);
        var den = rx2 * y1p2 + ry2 * x1p2;
        var factor = den > 1e-12 ? Math.Sqrt(num / den) : 0.0;
        if (arc.IsLargeArc == (arc.SweepDirection == SweepDirection.Clockwise))
            factor = -factor;

        var cxp = factor * rx * y1p / ry;
        var cyp = -factor * ry * x1p / rx;

        var cx = cosPhi * cxp - sinPhi * cyp + (start.X + end.X) * 0.5;
        var cy = sinPhi * cxp + cosPhi * cyp + (start.Y + end.Y) * 0.5;

        static double VecAngle(double ux, double uy, double vx, double vy)
        {
            var dot = ux * vx + uy * vy;
            var len = Math.Sqrt((ux * ux + uy * uy) * (vx * vx + vy * vy));
            var cos = len > 1e-12 ? Math.Clamp(dot / len, -1.0, 1.0) : 1.0;
            var ang = Math.Acos(cos);
            return ux * vy - uy * vx < 0.0 ? -ang : ang;
        }

        var ux = (x1p - cxp) / rx;
        var uy = (y1p - cyp) / ry;
        var vx = (-x1p - cxp) / rx;
        var vy = (-y1p - cyp) / ry;

        var theta1 = VecAngle(1.0, 0.0, ux, uy);
        var dTheta = VecAngle(ux, uy, vx, vy);
        if (arc.SweepDirection == SweepDirection.Counterclockwise && dTheta > 0.0)
            dTheta -= 2.0 * Math.PI;
        else if (arc.SweepDirection == SweepDirection.Clockwise && dTheta < 0.0)
            dTheta += 2.0 * Math.PI;

        var segments = Math.Max(1, (int)Math.Ceiling(Math.Abs(dTheta) / (Math.PI * 0.5)));
        var delta = dTheta / segments;
        var t = 4.0 / 3.0 * Math.Tan(delta * 0.25);

        for (var i = 0; i < segments; i++)
        {
            var t1 = theta1 + i * delta;
            var t2 = t1 + delta;
            var cos1 = Math.Cos(t1);
            var sin1 = Math.Sin(t1);
            var cos2 = Math.Cos(t2);
            var sin2 = Math.Sin(t2);

            var e1x = cos1 - t * sin1;
            var e1y = sin1 + t * cos1;
            var e2x = cos2 + t * sin2;
            var e2y = sin2 - t * cos2;

            var c1x = cx + cosPhi * (rx * e1x) - sinPhi * (ry * e1y);
            var c1y = cy + sinPhi * (rx * e1x) + cosPhi * (ry * e1y);
            var c2x = cx + cosPhi * (rx * e2x) - sinPhi * (ry * e2y);
            var c2y = cy + sinPhi * (rx * e2x) + cosPhi * (ry * e2y);
            var px = i == segments - 1 ? end.X : cx + cosPhi * (rx * cos2) - sinPhi * (ry * sin2);
            var py = i == segments - 1 ? end.Y : cy + sinPhi * (rx * cos2) + cosPhi * (ry * sin2);

            verbs.Add(PathVerb.CubicTo((float)c1x, (float)c1y, (float)c2x, (float)c2y, (float)px, (float)py));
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

        if (imageSource is BitmapSource bs && bs.VeloraImageId.Value != 0)
        {
            var srcRect = new RectF(0f, 0f, bs.PixelWidth, bs.PixelHeight);
            _builder.DrawImage(bs.VeloraImageId, srcRect, ToRectF(rectangle), (float)_currentOpacity);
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

        var positioned = glyphRun.VeloraPositionedGlyphs;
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

        var faceId = glyphRun.VeloraFontFaceId.Value != 0
            ? glyphRun.VeloraFontFaceId
            : glyphRun.GlyphTypeface?.VeloraFontFaceId ?? default;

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

                if (dg.OpacityMask != null)
                {
                    PushOpacityMask(dg.OpacityMask);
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
        _maskStack.Push(null);

        if (clipGeometry is RectangleGeometry rg)
        {
            if (rg.RadiusX > 0 || rg.RadiusY > 0)
                _builder.ClipRoundedRect(ToRoundedRectF(rg.Rect, rg.RadiusX, rg.RadiusY));
            else
                _builder.ClipRect(ToRectF(rg.Rect));
        }
        else if (clipGeometry is not null)
        {
            var path = clipGeometry as PathGeometry ?? PathGeometry.CreateFromGeometry(clipGeometry);
            if (path is not null)
            {
                var verbs = new List<PathVerb>();
                if (TryBuildPathVerbs(path, verbs))
                {
                    var fillRule = path.FillRule == FillRule.EvenOdd ? FillRuleKind.EvenOdd : FillRuleKind.NonZero;
                    _builder.ClipPath(CollectionsMarshal.AsSpan(verbs), fillRule);
                }
            }
        }
    }

    internal void DrawOpacityMask(Brush mask, Rect bounds)
    {
        _builder.SaveLayer(ToRectF(bounds), 1, 0, BlendMode.DestinationIn);
        var opacity = _currentOpacity; _currentOpacity = 1;
        try { DrawRectangle(mask, null, bounds); }
        finally { _currentOpacity = opacity; _builder.Restore(); }
    }

    public override void PushOpacityMask(Brush? opacityMask)
    {
        if (opacityMask != null && !_contentBounds.IsEmpty) _builder.SaveLayer(ToRectF(_contentBounds), 1);
        else _builder.Save();
        _opacityStack.Push(_currentOpacity);
        _maskStack.Push(opacityMask);
    }

    public override void PushOpacity(double opacity)
    {
        _opacityStack.Push(_currentOpacity);
        _maskStack.Push(null);
        var clamped = (float)Math.Clamp(opacity, 0.0, 1.0);
        _currentOpacity *= clamped;
        _builder.Save();
    }

    public override void PushOpacity(double opacity, AnimationClock? opacityAnimations)
    {
        PushOpacity(opacity);
    }

    public override void PushTransform(Transform? transform)
    {
        _builder.Save();
        _opacityStack.Push(_currentOpacity);
        _maskStack.Push(null);
        if (transform is not null && !transform.Value.IsIdentity) _builder.Transform(ToMatrix3x2F(transform.Value));
    }

    public override void PushGuidelineSet(GuidelineSet? guidelines)
    {
        _builder.Save();
        _opacityStack.Push(_currentOpacity);
        _maskStack.Push(null);
    }

    internal override void PushGuidelineY1(double coordinate)
    {
        _builder.Save();
        _opacityStack.Push(_currentOpacity);
        _maskStack.Push(null);
    }

    internal override void PushGuidelineY2(double leadingCoordinate, double offsetToDrivenCoordinate)
    {
        _builder.Save();
        _opacityStack.Push(_currentOpacity);
        _maskStack.Push(null);
    }

    [Obsolete(VisualTreeUtils.BitmapEffectObsoleteMessage)]
    public override void PushEffect(BitmapEffect? effect, BitmapEffectInput? effectInput)
    {
        _builder.Save();
        _opacityStack.Push(_currentOpacity);
        _maskStack.Push(null);
    }

    public override void Pop()
    {
        var mask = _maskStack.Count > 0 ? _maskStack.Pop() : null;
        if (mask != null && !_contentBounds.IsEmpty) DrawOpacityMask(mask, _contentBounds);
        if (_opacityStack.Count > 0) _currentOpacity = _opacityStack.Pop();
        _builder.Restore();
    }
}

#endif