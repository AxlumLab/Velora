using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Velora;
using Wpf.Platform.Imaging;
using Wpf.Platform.Rendering;
using Wpf.Platform.Text;
using Wpf.Platform.Windowing;
using Xunit;
using PalPointF = Wpf.Platform.Rendering.PointF;

namespace Wpf.Managed.Tests;

public sealed class PathAndCheckBoxRenderingTests
{
    [Fact]
    public void CheckBox_IsChecked_And_AsymmetricBorder_EmitRealDrawPath()
    {
        var builder = new RecordingDisplayListBuilder();
        var backend = new RecordingRenderBackend(builder);

        // 1. Real CheckBox with IsChecked = true and vector checkmark Path template
        var checkmarkFactory = new FrameworkElementFactory(typeof(System.Windows.Shapes.Path));
        checkmarkFactory.SetValue(System.Windows.Shapes.Path.DataProperty, Geometry.Parse("M 1,5 L 4,8 L 9,1"));
        checkmarkFactory.SetValue(System.Windows.Shapes.Path.StrokeProperty, Brushes.Black);
        checkmarkFactory.SetValue(System.Windows.Shapes.Path.StrokeThicknessProperty, 2.0);
        checkmarkFactory.SetValue(System.Windows.Shapes.Path.StrokeStartLineCapProperty, PenLineCap.Round);
        checkmarkFactory.SetValue(System.Windows.Shapes.Path.StrokeLineJoinProperty, PenLineJoin.Round);
        var checkBox = new CheckBox
        {
            Width = 100,
            Height = 24,
            IsChecked = true,
            Template = new ControlTemplate(typeof(CheckBox)) { VisualTree = checkmarkFactory }
        };
        checkBox.Measure(new Size(100, 24));
        checkBox.Arrange(new Rect(0, 0, 100, 24));
        checkBox.UpdateLayout();

        VeloraVisualRenderer.RenderToDisplayList(checkBox, backend);
        Assert.Contains(builder.InlinePathCalls, p => p.Verbs.Length >= 2);
        // CheckBox checkmark must be rendered via DrawPath, not a solid DrawRect matching the checkmark bounds.
        Assert.DoesNotContain(builder.RectCalls, r =>
            r.Paint.Style == PaintStyle.Fill &&
            r.Rect.Width is > 4f and < 14f &&
            r.Rect.Height is > 4f and < 14f &&
            r.Paint.Color is { R: < 0.25f, G: < 0.25f, B: < 0.25f });

        // 2. Asymmetric CornerRadius Border (8,2,12,0)
        builder.InlinePathCalls.Clear();
        builder.RoundedRectCalls.Clear();
        var border = new Border
        {
            Width = 80,
            Height = 40,
            CornerRadius = new CornerRadius(8, 2, 12, 0),
            Background = Brushes.CornflowerBlue,
            BorderBrush = Brushes.DarkBlue,
            BorderThickness = new Thickness(1)
        };
        border.Measure(new Size(80, 40));
        border.Arrange(new Rect(0, 0, 80, 40));
        border.UpdateLayout();

        VeloraVisualRenderer.RenderToDisplayList(border, backend);
        Assert.True(builder.InlinePathCalls.Count > 0 || builder.RoundedRectCalls.Count > 0);
    }

    private sealed class RecordingDisplayListBuilder : IDisplayListBuilder
    {
        public List<(RectF Rect, PaintDesc Paint)> RectCalls { get; } = [];
        public List<(RoundedRectF RRect, PaintDesc Paint)> RoundedRectCalls { get; } = [];
        public List<(PathVerb[] Verbs, FillRuleKind FillRule, PaintDesc Paint)> InlinePathCalls { get; } = [];

        public void Save() { }
        public void SaveLayer(in RectF bounds, float opacity) { }
        public void Restore() { }
        public void Translate(float dx, float dy) { }
        public void Scale(float sx, float sy) { }
        public void Transform(in Matrix3x2F matrix) { }
        public void ClipRect(in RectF rect, ClipOp op = ClipOp.Intersect) { }
        public void ClipRoundedRect(in RoundedRectF rrect, ClipOp op = ClipOp.Intersect) { }
        public void ClipPath(ReadOnlySpan<PathVerb> verbs, FillRuleKind fillRule, ClipOp op = ClipOp.Intersect) { }
        public void Clear(in ColorF color) { }
        public void DrawRect(in RectF rect, in PaintDesc paint) => RectCalls.Add((rect, paint));
        public void DrawRoundedRect(in RoundedRectF rrect, in PaintDesc paint) => RoundedRectCalls.Add((rrect, paint));
        public void DrawLine(in PalPointF p0, in PalPointF p1, in PaintDesc paint) { }
        public void DrawPath(PathId path, in PaintDesc paint) { }
        public void DrawPath(ReadOnlySpan<PathVerb> verbs, FillRuleKind fillRule, in PaintDesc paint) =>
            InlinePathCalls.Add((verbs.ToArray(), fillRule, paint));
        public void DrawImage(ImageId image, in RectF srcRect, in RectF dstRect, float opacity) { }
        public void DrawGlyphRun(in GlyphRunDesc glyphRun, in PaintDesc paint) { }
        public DisplayListId Build() => new(1);
        public void Dispose() { }
    }

    private sealed class RecordingRenderBackend(IDisplayListBuilder builder) : IRenderBackend
    {
        public SurfaceId CreateSurfaceForWindow(WindowId window) => new(1);
        public void ResizeSurface(SurfaceId surface, int physicalWidth, int physicalHeight) { }
        public void DestroySurface(SurfaceId surface) { }
        public IDisplayListBuilder CreateDisplayListBuilder() => builder;
        public void DestroyDisplayList(DisplayListId displayList) { }
        public PathId CreatePath() => new(1);
        public void DestroyPath(PathId path) { }
        public void Present(SurfaceId surface, DisplayListId displayList) { }
    }
}
