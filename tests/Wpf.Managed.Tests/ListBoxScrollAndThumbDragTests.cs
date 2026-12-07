using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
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
public sealed class ListBoxScrollAndThumbDragTests
{
    [Fact]
    public void ListBox_MouseWheel_And_ScrollBarThumbDrag_PreserveCaptureAndScrollSmoothly()
    {
        var builder = new RecordingDisplayListBuilder();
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
            for (var i = 0; i < 50; i++)
                listBox.Items.Add($"Item {i:D2}");

            using var source = new VeloraPresentationSource(
                new WindowCreateOptions("ListBoxDrag", 220, 120),
                windowBackend,
                renderBackend);
            source.RootVisual = listBox;
            source.Show();
            source.RenderFrame();

            var scrollViewer = FindVisualChild<ScrollViewer>(listBox);
            Assert.NotNull(scrollViewer);
            Assert.True(scrollViewer!.ScrollableHeight > 0, $"Expected ScrollableHeight > 0, got {scrollViewer.ScrollableHeight}");

            // 1. 3 wheel-down notches over an item should scroll smoothly without jumping straight to bottom.
            source.OnPointerEvent(source.WindowId, new PointerInputEvent(
                PointerEventKind.Moved, PointerButton.None, 20f, 30f, 0f, 0f, KeyModifiers.None, 1));
            for (var i = 0; i < 3; i++)
            {
                source.OnPointerEvent(source.WindowId, new PointerInputEvent(
                    PointerEventKind.Wheel, PointerButton.None, 20f, 30f, 0f, -1.0f, KeyModifiers.None, (ulong)(2 + i)));
            }
            source.UpdateRootLayout();
            source.RenderFrame();

            var offsetAfterWheel = scrollViewer.VerticalOffset;
            Assert.True(offsetAfterWheel > 0,
                $"Expected VerticalOffset > 0 after wheel, got {offsetAfterWheel}; DirectlyOver={Mouse.DirectlyOver?.GetType().Name}");
            Assert.True(offsetAfterWheel < scrollViewer.ScrollableHeight,
                $"Expected wheel not to jump straight to bottom ({offsetAfterWheel} vs {scrollViewer.ScrollableHeight})");

            // 2. Drag ScrollBar.Thumb (including brief PointerEventKind.Exited across window edge).
            var vbar = FindVisualChild<ScrollBar>(scrollViewer, sb => sb.Orientation == Orientation.Vertical);
            Assert.NotNull(vbar);
            var thumb = FindVisualChild<Thumb>(vbar!);
            Assert.NotNull(thumb);

            var thumbCenter = thumb!.TransformToAncestor(listBox)
                .Transform(new Point(thumb.ActualWidth * 0.5, thumb.ActualHeight * 0.5));

            source.OnPointerEvent(source.WindowId, new PointerInputEvent(
                PointerEventKind.Moved, PointerButton.None, (float)thumbCenter.X, (float)thumbCenter.Y, 0f, 0f, KeyModifiers.None, 10));
            source.OnPointerEvent(source.WindowId, new PointerInputEvent(
                PointerEventKind.ButtonDown, PointerButton.Left, (float)thumbCenter.X, (float)thumbCenter.Y, 0f, 0f, KeyModifiers.None, 11));

            Assert.Same(thumb, Mouse.Captured);

            // Briefly exit window edge while dragging Thumb: capture must remain intact.
            source.OnPointerEvent(source.WindowId, new PointerInputEvent(
                PointerEventKind.Exited, PointerButton.None, (float)thumbCenter.X, (float)thumbCenter.Y, 0f, 0f, KeyModifiers.None, 12));
            Assert.Same(thumb, Mouse.Captured);

            var dragEvents = 0;
            thumb.DragDelta += (_, _) => dragEvents++;

            source.OnPointerEvent(source.WindowId, new PointerInputEvent(
                PointerEventKind.Moved, PointerButton.None, (float)thumbCenter.X, (float)(thumbCenter.Y + 30.0), 0f, 0f, KeyModifiers.None, 13));
            source.UpdateRootLayout();
            source.RenderFrame();
            var offsetAfterDrag = scrollViewer.VerticalOffset;
            Assert.True(offsetAfterDrag > offsetAfterWheel,
                $"Expected Thumb drag to increase VerticalOffset ({offsetAfterDrag} vs {offsetAfterWheel}); dragEvents={dragEvents}, vbarVal={vbar!.Value}, vbarMax={vbar.Maximum}, thumbCenter={thumbCenter}, thumbSize={thumb.ActualWidth}x{thumb.ActualHeight}, trackSize={vbar.Track?.ActualWidth}x{vbar.Track?.ActualHeight}");

            source.OnPointerEvent(source.WindowId, new PointerInputEvent(
                PointerEventKind.ButtonUp, PointerButton.Left, (float)thumbCenter.X, (float)(thumbCenter.Y + 30.0), 0f, 0f, KeyModifiers.None, 14));
            Assert.Null(Mouse.Captured);
        }
        finally
        {
            Mouse.Capture(null);
            WpfPlatform.Reset();
        }
    }

    private static T? FindVisualChild<T>(DependencyObject root, Func<T, bool>? predicate = null)
        where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T typed && (predicate == null || predicate(typed)))
                return typed;

            var nested = FindVisualChild(child, predicate);
            if (nested != null)
                return nested;
        }

        return null;
    }

    private sealed class RecordingDisplayListBuilder : IDisplayListBuilder
    {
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
