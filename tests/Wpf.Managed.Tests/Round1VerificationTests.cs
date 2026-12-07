using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Velora;
using Wpf.Platform;
using Wpf.Platform.Clipboard;
using Wpf.Platform.Dispatching;
using Wpf.Platform.Imaging;
using Wpf.Platform.Input;
using Wpf.Platform.Rendering;
using Wpf.Platform.Text;
using Wpf.Platform.Windowing;
using Xunit;
using PalPointF = Wpf.Platform.Rendering.PointF;

namespace Wpf.Managed.Tests;

[Collection("WpfPlatform")]
public sealed class Round1VerificationTests
{
    [Fact]
    public void PathGeometry_And_CheckBoxMark_EmitDrawPath_WithoutFakeDrawRect()
    {
        var builder = new RecordingDisplayListBuilder();
        var renderBackend = new RecordingRenderBackend(builder);

        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            var checkmark = Geometry.Parse("M 1,5 L 4,8 L 9,1");
            dc.DrawGeometry(null, new Pen(Brushes.Black, 2.0)
            {
                StartLineCap = PenLineCap.Round,
                LineJoin = PenLineJoin.Round
            }, checkmark);

            var evenOddPath = new PathGeometry
            {
                FillRule = FillRule.EvenOdd,
                Figures =
                {
                    new PathFigure(
                        new Point(10, 10),
                        new PathSegment[]
                        {
                            new LineSegment(new Point(40, 10), true),
                            new LineSegment(new Point(25, 40), true)
                        },
                        closed: true)
                }
            };
            dc.DrawGeometry(Brushes.Red, null, evenOddPath);
        }

        VeloraVisualRenderer.RenderToDisplayList(dv, renderBackend);

        Assert.Empty(builder.RectCalls);
        Assert.Equal(2, builder.InlinePathCalls.Count);
        Assert.Equal(PaintStyle.Stroke, builder.InlinePathCalls[0].Paint.Style);
        Assert.Equal(StrokeCapKind.Round, builder.InlinePathCalls[0].Paint.StrokeCap);
        Assert.Equal(StrokeJoinKind.Round, builder.InlinePathCalls[0].Paint.StrokeJoin);
        Assert.Equal(FillRuleKind.EvenOdd, builder.InlinePathCalls[1].FillRule);
        Assert.Equal(PaintStyle.Fill, builder.InlinePathCalls[1].Paint.Style);
    }

    [Fact]
    public void HiDpi2x_RenderScale_And_PointerHitTest_AreConsistent()
    {
        var builder = new RecordingDisplayListBuilder();
        var renderBackend = new RecordingRenderBackend(builder);
        var windowBackend = new MockWindowBackend(new WindowMetrics(800, 600, 2.0f, 2.0f));
        var host = new MockPlatformHost(windowBackend, renderBackend);
        WpfPlatform.Register(host);

        try
        {
            var canvas = new Canvas { Width = 400, Height = 300, Background = Brushes.White };
            var checkBox = new CheckBox { Width = 40, Height = 20, Content = "OK" };
            Canvas.SetLeft(checkBox, 80);
            Canvas.SetTop(checkBox, 40);
            canvas.Children.Add(checkBox);

            using var source = new VeloraPresentationSource(
                new WindowCreateOptions("HiDPI", 400, 300),
                windowBackend,
                renderBackend);
            source.RootVisual = canvas;
            source.Show();
            source.OnResized(source.WindowId, new WindowMetrics(800, 600, 2.0f, 2.0f));
            source.RenderFrame();

            Assert.Contains(builder.ScaleCalls, s => Math.Abs(s.Sx - 2.0f) < 0.001f && Math.Abs(s.Sy - 2.0f) < 0.001f);

            // Logical coordinates (100, 50) fall inside CheckBox at (80, 40, 40x20) even at 2x DPI.
            source.OnPointerEvent(source.WindowId, new PointerInputEvent(
                PointerEventKind.Moved, PointerButton.None, 100f, 50f, 0f, 0f, KeyModifiers.None, 1));
            source.OnPointerEvent(source.WindowId, new PointerInputEvent(
                PointerEventKind.ButtonDown, PointerButton.Left, 100f, 50f, 0f, 0f, KeyModifiers.None, 2));
            source.OnPointerEvent(source.WindowId, new PointerInputEvent(
                PointerEventKind.ButtonUp, PointerButton.Left, 100f, 50f, 0f, 0f, KeyModifiers.None, 3));

            Assert.True(checkBox.IsChecked);
        }
        finally
        {
            WpfPlatform.Reset();
        }
    }

    [Fact]
    public void MouseWheel_SingleLineDelta_ProducesStandard120()
    {
        var builder = new RecordingDisplayListBuilder();
        var renderBackend = new RecordingRenderBackend(builder);
        var windowBackend = new MockWindowBackend(new WindowMetrics(400, 300, 1.0f, 1.0f));
        var host = new MockPlatformHost(windowBackend, renderBackend);
        WpfPlatform.Register(host);

        try
        {
            var deltas = new List<int>();
            var border = new Border { Width = 400, Height = 300, Background = Brushes.White };
            border.MouseWheel += (_, e) => deltas.Add(e.Delta);

            using var source = new VeloraPresentationSource(
                new WindowCreateOptions("Wheel", 400, 300),
                windowBackend,
                renderBackend);
            source.RootVisual = border;
            source.Show();

            source.OnPointerEvent(source.WindowId, new PointerInputEvent(
                PointerEventKind.Moved, PointerButton.None, 100f, 100f, 0f, 0f, KeyModifiers.None, 1));
            source.OnPointerEvent(source.WindowId, new PointerInputEvent(
                PointerEventKind.Wheel, PointerButton.None, 100f, 100f, 0f, -1.0f, KeyModifiers.None, 2));
            source.OnPointerEvent(source.WindowId, new PointerInputEvent(
                PointerEventKind.Wheel, PointerButton.None, 100f, 100f, 0f, 1.0f, KeyModifiers.None, 3));

            Assert.Equal([-120, 120], deltas);
        }
        finally
        {
            WpfPlatform.Reset();
        }
    }

    private sealed class RecordingDisplayListBuilder : IDisplayListBuilder
    {
        public List<(float Sx, float Sy)> ScaleCalls { get; } = [];
        public List<(RectF Rect, PaintDesc Paint)> RectCalls { get; } = [];
        public List<(PathVerb[] Verbs, FillRuleKind FillRule, PaintDesc Paint)> InlinePathCalls { get; } = [];

        public void Save() { }
        public void SaveLayer(in RectF bounds, float opacity) { }
        public void Restore() { }
        public void Translate(float dx, float dy) { }
        public void Scale(float sx, float sy) => ScaleCalls.Add((sx, sy));
        public void Transform(in Matrix3x2F matrix) { }
        public void ClipRect(in RectF rect, ClipOp op = ClipOp.Intersect) { }
        public void ClipRoundedRect(in RoundedRectF rrect, ClipOp op = ClipOp.Intersect) { }
        public void ClipPath(ReadOnlySpan<PathVerb> verbs, FillRuleKind fillRule, ClipOp op = ClipOp.Intersect) { }
        public void Clear(in ColorF color) { }
        public void DrawRect(in RectF rect, in PaintDesc paint) => RectCalls.Add((rect, paint));
        public void DrawRoundedRect(in RoundedRectF rrect, in PaintDesc paint) { }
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

    private sealed class MockWindowBackend(WindowMetrics metrics) : IWindowBackend
    {
        public WindowId CreateWindow(in WindowCreateOptions options, IWindowEventSink sink) => new(1);
        public void DestroyWindow(WindowId window) { }
        public void SetTitle(WindowId window, string title) { }
        public void SetSize(WindowId window, int logicalWidth, int logicalHeight) { }
        public void Show(WindowId window) { }
        public void Hide(WindowId window) { }
        public void RequestRedraw(WindowId window) { }
        public void SetCursor(WindowId window, CursorKind cursor) { }
        public WindowMetrics GetMetrics(WindowId window) => metrics;
    }

    private sealed class MockDispatcherBackend : IDispatcherBackend
    {
        private ulong _nextId;
        private readonly Dictionary<ulong, Action> _timers = new();
        public void WakeUp() { }
        public void RequestExit() { }
        public void RunEventLoop(Action onTick) => throw new NotSupportedException();
        public ulong ScheduleTimer(ulong delayMs, Action callback)
        {
            var id = ++_nextId;
            _timers.Add(id, callback);
            return id;
        }
        public void CancelTimer(ulong timerId) => _timers.Remove(timerId);
    }

    private sealed class MockPlatformHost(IWindowBackend windows, IRenderBackend rendering) : IPlatformHost
    {
        public uint AbiVersion => 1;
        public IDispatcherBackend Dispatcher { get; } = new MockDispatcherBackend();
        public IWindowBackend Windows => windows;
        public IRenderBackend Rendering => rendering;
        public ITextBackend Text { get; } = new MockTextBackend();
        public IImageBackend Imaging => throw new NotSupportedException();
        public IClipboardBackend Clipboard => throw new NotSupportedException();
        public void Initialize() { }
        public void Shutdown() { }
        public void Dispose() { }
    }

    private sealed class MockTextBackend : ITextBackend
    {
        public FontFaceId ResolveFont(in FontRequest request) => new(1);
        public void ReleaseFont(FontFaceId fontFace) { }
        public FontMetrics GetFontMetrics(FontFaceId fontFace) => new(800, 200, 100, 700, 500, 1000);
        public PositionedGlyph[] ShapeText(FontFaceId fontFace, float fontSize, ReadOnlySpan<char> text)
        {
            var glyphs = new PositionedGlyph[text.Length];
            for (var i = 0; i < text.Length; i++)
                glyphs[i] = new PositionedGlyph((uint)(text[i] + 100), fontSize * 0.6f, 0f, 0f);
            return glyphs;
        }
    }
}
