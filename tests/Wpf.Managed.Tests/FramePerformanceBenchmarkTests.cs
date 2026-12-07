using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Velora;
using Wpf.Platform;
using Wpf.Platform.Clipboard;
using Wpf.Platform.Dispatching;
using Wpf.Platform.Imaging;
using Wpf.Platform.Rendering;
using Wpf.Platform.Text;
using Wpf.Platform.Windowing;
using Xunit;
using PalPointF = Wpf.Platform.Rendering.PointF;

namespace Wpf.Managed.Tests;

[Collection("WpfPlatform")]
public sealed class FramePerformanceBenchmarkTests
{
    [Fact]
    public void ListBox_100Items_ViewportCulling_ReducesGlyphRuns_And_FrameIsFast()
    {
        var builder = new CountingDisplayListBuilder();
        var renderBackend = new RecordingRenderBackend(builder);
        var windowBackend = new MockWindowBackend(new WindowMetrics(220, 120, 1.0f, 1.0f));
        var host = new MockPlatformHost(windowBackend, renderBackend);
        WpfPlatform.Register(host);

        try
        {
            var listBox = new ListBox
            {
                Width = 220,
                Height = 120,
                Background = Brushes.White
            };
            for (var i = 0; i < 100; i++)
                listBox.Items.Add($"Row {i:D3}");

            using var source = new VeloraPresentationSource(
                new WindowCreateOptions("PerfBench", 220, 120),
                windowBackend,
                renderBackend);
            source.RootVisual = listBox;
            source.Show();
            source.RenderFrame();

            var viewport = new Rect(0, 0, 220, 120);
            var sw = Stopwatch.StartNew();
            var lastGlyphRunCount = 0;
            for (var frame = 0; frame < 20; frame++)
            {
                builder.GlyphRunCount = 0;
                VeloraVisualRenderer.RenderToDisplayList(listBox, renderBackend, viewportRect: viewport);
                lastGlyphRunCount = builder.GlyphRunCount;
            }
            sw.Stop();
            var avgMs = sw.Elapsed.TotalMilliseconds / 20.0;

            Assert.True(lastGlyphRunCount > 0 && lastGlyphRunCount < 25,
                $"Expected viewport culling to emit < 25 glyph runs for 100-item ListBox, got {lastGlyphRunCount}");
            Assert.True(avgMs < 16.0, $"Expected avg frame < 16ms, got {avgMs:F3}ms");
        }
        finally
        {
            WpfPlatform.Reset();
        }
    }

    private sealed class CountingDisplayListBuilder : IDisplayListBuilder
    {
        public int GlyphRunCount { get; set; }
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
        public void DrawRect(in RectF rect, in PaintDesc paint) { }
        public void DrawRoundedRect(in RoundedRectF rrect, in PaintDesc paint) { }
        public void DrawLine(in PalPointF p0, in PalPointF p1, in PaintDesc paint) { }
        public void DrawPath(PathId path, in PaintDesc paint) { }
        public void DrawPath(ReadOnlySpan<PathVerb> verbs, FillRuleKind fillRule, in PaintDesc paint) { }
        public void DrawImage(ImageId image, in RectF srcRect, in RectF dstRect, float opacity) { }
        public void DrawGlyphRun(in GlyphRunDesc glyphRun, in PaintDesc paint) => GlyphRunCount++;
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

    private sealed class MockDispatcherBackend : IDispatcherBackend
    {
        public void SetWakeupCallback(Action callback) { }
        public void WakeUp() { }
        public void RunEventLoop(Action onIdle) { }
        public void RequestExit() { }
        public ulong ScheduleTimer(ulong delayMs, Action callback) => 1;
        public void CancelTimer(ulong timerId) { }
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
