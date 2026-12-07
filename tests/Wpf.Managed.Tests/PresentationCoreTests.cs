using System.Globalization;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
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
public sealed class PresentationCoreTests
{
    private static readonly RoutedEvent TestPreviewEvent = EventManager.RegisterRoutedEvent(
        "TestPreview", RoutingStrategy.Tunnel, typeof(RoutedEventHandler), typeof(PresentationCoreTests));

    private static readonly RoutedEvent TestBubbleEvent = EventManager.RegisterRoutedEvent(
        "TestBubble", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(PresentationCoreTests));

    [Fact]
    public void UIElement_MeasureArrangeAndRoutedEventTunnelBubble_WorkEndToEnd()
    {
        var log = new List<string>();
        var parent = new TestContainerElement(log, "Parent");
        var child = new TestLeafElement(log, "Child");
        parent.SetChild(child);

        parent.Measure(new Size(300, 200));
        Assert.Equal(new Size(120, 48), parent.DesiredSize);

        parent.Arrange(new Rect(0, 0, 300, 200));
        Assert.Equal(new Size(300, 200), parent.RenderSize);
        Assert.Equal(new Size(120, 48), child.RenderSize);
        Assert.Equal(new Vector(16, 20), VisualTreeHelper.GetOffset(child));

        // Verify tunneling (Preview) -> target -> bubbling order
        var previewArgs = new RoutedEventArgs(TestPreviewEvent, child);
        var bubbleArgs = new RoutedEventArgs(TestBubbleEvent, child);

        parent.AddHandler(TestPreviewEvent, new RoutedEventHandler((_, _) => log.Add("Parent:Preview")));
        child.AddHandler(TestPreviewEvent, new RoutedEventHandler((_, _) => log.Add("Child:Preview")));
        child.AddHandler(TestBubbleEvent, new RoutedEventHandler((_, _) => log.Add("Child:Bubble")));
        parent.AddHandler(TestBubbleEvent, new RoutedEventHandler((_, _) => log.Add("Parent:Bubble")));

        child.RaiseEvent(previewArgs);
        child.RaiseEvent(bubbleArgs);

        Assert.Equal(
            ["Parent:Preview", "Child:Preview", "Child:Bubble", "Parent:Bubble"],
            log);
    }

    [Fact]
    public void DrawingVisual_FormattedTextAndSolidRect_RenderToMockDisplayListBuilder()
    {
        var recordingBuilder = new RecordingDisplayListBuilder();
        var renderBackend = new RecordingRenderBackend(recordingBuilder);
        var textBackend = new RecordingTextBackend();
        var host = new MockCorePlatformHost(renderBackend: renderBackend, textBackend: textBackend);
        WpfPlatform.Register(host);

        try
        {
            var root = new DrawingVisual();
            using (var dc = root.RenderOpen())
            {
                dc.DrawRectangle(
                    new SolidColorBrush(Color.FromArgb(255, 0x33, 0x66, 0x99)),
                    null,
                    new Rect(10, 20, 200, 80));

                var formattedText = new FormattedText(
                    "Hi",
                    CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight,
                    new Typeface("Inter"),
                    24.0,
                    new SolidColorBrush(Colors.White),
                    1.0);

                dc.DrawText(formattedText, new Point(24, 32));
            }

            var surfaceId = new SurfaceId(7);
            VeloraVisualRenderer.RenderRoot(root, renderBackend, surfaceId, new ColorF(0f, 0f, 0f, 1f));

            Assert.Equal(surfaceId, renderBackend.PresentedSurface);
            Assert.Equal(1, recordingBuilder.ClearedCount);

            var rectCall = Assert.Single(recordingBuilder.RectCalls);
            Assert.Equal(new RectF(10f, 20f, 200f, 80f), rectCall.Rect);
            Assert.Equal(PaintStyle.Fill, rectCall.Paint.Style);
            Assert.InRange(rectCall.Paint.Color.R, 0.19f, 0.21f);
            Assert.InRange(rectCall.Paint.Color.G, 0.39f, 0.41f);
            Assert.InRange(rectCall.Paint.Color.B, 0.59f, 0.61f);

            var glyphCall = Assert.Single(recordingBuilder.GlyphRunCalls);
            Assert.Equal(new FontFaceId(99), glyphCall.Run.FontFace);
            Assert.Equal(24.0f, glyphCall.Run.FontSize);
            Assert.Equal(24.0f, glyphCall.Run.OriginX);
            Assert.Equal(2, glyphCall.Run.Glyphs.Length);
            Assert.Equal(1.0f, glyphCall.Paint.Color.R);
            Assert.Equal(1.0f, glyphCall.Paint.Color.G);
            Assert.Equal(1.0f, glyphCall.Paint.Color.B);
        }
        finally
        {
            WpfPlatform.Reset();
        }
    }

    [Fact]
    public void VeloraPresentationSource_UIElementOnRenderResizeAndClipboard_WorkViaPal()
    {
        var builder = new RecordingDisplayListBuilder();
        var renderBackend = new RecordingRenderBackend(builder);
        var windowBackend = new RecordingWindowBackend();
        var clipboardBackend = new RecordingClipboardBackend();
        var imageBackend = new RecordingImageBackend();
        var host = new MockCorePlatformHost(
            windowBackend: windowBackend,
            renderBackend: renderBackend,
            imageBackend: imageBackend,
            clipboardBackend: clipboardBackend);
        WpfPlatform.Register(host);

        try
        {
            var root = new RedBoxElement();
            using var source = new VeloraPresentationSource(new WindowCreateOptions("Xplat", 400, 300), windowBackend,
                renderBackend);
            source.RootVisual = root;
            source.Show();

            source.OnResized(source.WindowId, new WindowMetrics(800, 600, 1.0f, 1.0f));

            source.OnRedrawRequested(source.WindowId); // layout + ResizeSurface are coalesced into the frame
            Assert.Equal(new Size(800, 600), root.RenderSize);
            Assert.Contains(builder.RectCalls,
                r => Math.Abs(r.Rect.Width - 800f) < 0.01f && Math.Abs(r.Rect.Height - 600f) < 0.01f);

            // Clipboard PAL round-trip
            Clipboard.SetText("hello-pal");
            Assert.True(Clipboard.ContainsText());
            Assert.Equal("hello-pal", Clipboard.GetText());
            Clipboard.Clear();
            Assert.False(Clipboard.ContainsText());

            // Image PAL integration via WriteableBitmap -> DrawingContext.DrawImage -> IDisplayListBuilder.DrawImage
            var wb = new WriteableBitmap(2, 2, 96, 96, PixelFormats.Bgra32, null);
            Assert.Equal(2, wb.PixelWidth);
            Assert.Equal(2, wb.PixelHeight);

            var imgVisual = new DrawingVisual();
            using (var dc = imgVisual.RenderOpen())
            {
                dc.DrawImage(wb, new Rect(5, 6, 32, 16));
            }

            VeloraVisualRenderer.RenderRoot(imgVisual, renderBackend, source.SurfaceId);
            var drawImgCall = Assert.Single(builder.ImageCalls);
            Assert.NotEqual(0UL, drawImgCall.Image.Value);
            Assert.Equal(new RectF(0, 0, 2, 2), drawImgCall.SrcRect);
            Assert.Equal(new RectF(5, 6, 32, 16), drawImgCall.DstRect);

            var closeRaised = false;
            source.CloseRequested += (_, _) => closeRaised = true;
            source.OnCloseRequested(source.WindowId);
            Assert.True(closeRaised);
            Assert.True(source.IsDisposed);
        }
        finally
        {
            WpfPlatform.Reset();
        }
    }

    private sealed class RedBoxElement : UIElement
    {
        protected override Size MeasureCore(Size availableSize)
        {
            return availableSize;
        }

        protected override void ArrangeCore(Rect finalRect)
        {
            base.ArrangeCore(finalRect);
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            drawingContext.DrawRectangle(Brushes.Red, null, new Rect(RenderSize));
        }
    }

    private sealed class TestLeafElement : UIElement
    {
        private readonly List<string> _log;
        private readonly string _name;

        public TestLeafElement(List<string> log, string name)
        {
            _log = log;
            _name = name;
        }

        protected override Size MeasureCore(Size availableSize)
        {
            return new Size(120, 48);
        }
    }

    private sealed class TestContainerElement : UIElement
    {
        private readonly List<string> _log;
        private readonly string _name;
        private UIElement? _child;

        public TestContainerElement(List<string> log, string name)
        {
            _log = log;
            _name = name;
        }

        protected override int VisualChildrenCount => _child != null ? 1 : 0;

        public void SetChild(UIElement child)
        {
            _child = child;
            AddVisualChild(child);
        }

        protected override Visual GetVisualChild(int index)
        {
            return _child ?? throw new ArgumentOutOfRangeException(nameof(index));
        }

        protected override Size MeasureCore(Size availableSize)
        {
            _child?.Measure(availableSize);
            return _child?.DesiredSize ?? Size.Empty;
        }

        protected override void ArrangeCore(Rect finalRect)
        {
            base.ArrangeCore(finalRect);
            _child?.Arrange(new Rect(new Point(16, 20), _child.DesiredSize));
        }
    }

    private sealed class RecordingDisplayListBuilder : IDisplayListBuilder
    {
        public int ClearedCount { get; private set; }
        public List<(RectF Rect, PaintDesc Paint)> RectCalls { get; } = [];
        public List<(ImageId Image, RectF SrcRect, RectF DstRect, float Opacity)> ImageCalls { get; } = [];
        public List<(GlyphRunDesc Run, PaintDesc Paint)> GlyphRunCalls { get; } = [];

        public void Save()
        {
        }

        public void SaveLayer(in RectF bounds, float opacity)
        {
        }

        public void Restore()
        {
        }

        public void Translate(float dx, float dy)
        {
        }

        public void Scale(float sx, float sy)
        {
        }

        public void Transform(in Matrix3x2F matrix)
        {
        }

        public void ClipRect(in RectF rect, ClipOp op = ClipOp.Intersect)
        {
        }

        public void ClipRoundedRect(in RoundedRectF rrect, ClipOp op = ClipOp.Intersect)
        {
        }

        public void Clear(in ColorF color)
        {
            ClearedCount++;
        }

        public void DrawRect(in RectF rect, in PaintDesc paint)
        {
            RectCalls.Add((rect, paint));
        }

        public void DrawRoundedRect(in RoundedRectF rrect, in PaintDesc paint)
        {
        }

        public void DrawLine(in PalPointF p0, in PalPointF p1, in PaintDesc paint)
        {
        }

        public void DrawPath(PathId path, in PaintDesc paint)
        {
        }

        public void DrawImage(ImageId image, in RectF srcRect, in RectF dstRect, float opacity)
        {
            ImageCalls.Add((image, srcRect, dstRect, opacity));
        }

        public void DrawGlyphRun(in GlyphRunDesc glyphRun, in PaintDesc paint)
        {
            GlyphRunCalls.Add((glyphRun, paint));
        }

        public DisplayListId Build()
        {
            return new DisplayListId(1);
        }

        public void Dispose()
        {
        }
    }

    private sealed class RecordingRenderBackend : IRenderBackend
    {
        private readonly IDisplayListBuilder _builder;

        public RecordingRenderBackend(IDisplayListBuilder builder)
        {
            _builder = builder;
        }

        public SurfaceId PresentedSurface { get; private set; }

        public SurfaceId CreateSurfaceForWindow(WindowId window)
        {
            return new SurfaceId(10);
        }

        public void ResizeSurface(SurfaceId surface, int physicalWidth, int physicalHeight)
        {
        }

        public void DestroySurface(SurfaceId surface)
        {
        }

        public IDisplayListBuilder CreateDisplayListBuilder()
        {
            return _builder;
        }

        public void DestroyDisplayList(DisplayListId displayList)
        {
        }

        public PathId CreatePath()
        {
            return new PathId(1);
        }

        public void DestroyPath(PathId path)
        {
        }

        public void Present(SurfaceId surface, DisplayListId displayList)
        {
            PresentedSurface = surface;
        }
    }

    private sealed class RecordingTextBackend : ITextBackend
    {
        public FontFaceId ResolveFont(in FontRequest request)
        {
            return new FontFaceId(99);
        }

        public void ReleaseFont(FontFaceId fontFace)
        {
        }

        public FontMetrics GetFontMetrics(FontFaceId fontFace)
        {
            return new FontMetrics(800, 200, 100, 700, 500, 1000);
        }

        public PositionedGlyph[] ShapeText(FontFaceId fontFace, float fontSize, ReadOnlySpan<char> text)
        {
            var glyphs = new PositionedGlyph[text.Length];
            for (var i = 0; i < text.Length; i++)
                glyphs[i] = new PositionedGlyph((uint)(text[i] + 100), fontSize * 0.6f, 0f, 0f);
            return glyphs;
        }
    }

    private sealed class RecordingWindowBackend : IWindowBackend
    {
        private WindowMetrics _metrics = new(400, 300, 1.0f, 1.0f);

        public CursorKind LastCursor { get; private set; }

        public WindowId CreateWindow(in WindowCreateOptions options, IWindowEventSink sink)
        {
            return new WindowId(42);
        }

        public void DestroyWindow(WindowId window)
        {
        }

        public void SetTitle(WindowId window, string title)
        {
        }

        public void SetSize(WindowId window, int logicalWidth, int logicalHeight)
        {
            _metrics = new WindowMetrics(logicalWidth, logicalHeight, 1.0f, 1.0f);
        }

        public void Show(WindowId window)
        {
        }

        public void Hide(WindowId window)
        {
        }

        public void RequestRedraw(WindowId window)
        {
        }

        public void SetCursor(WindowId window, CursorKind cursor)
        {
            LastCursor = cursor;
        }

        public WindowMetrics GetMetrics(WindowId window)
        {
            return _metrics;
        }
    }

    private sealed class RecordingClipboardBackend : IClipboardBackend
    {
        private string? _text;

        public string? GetText()
        {
            return _text;
        }

        public void SetText(string text)
        {
            _text = text;
        }

        public void Clear()
        {
            _text = null;
        }
    }

    private sealed class RecordingImageBackend : IImageBackend
    {
        private ulong _nextId = 1;

        public ImageId DecodeFromMemory(ReadOnlySpan<byte> encodedBytes, out ImageInfo info)
        {
            info = new ImageInfo(4, 4, 16);
            return new ImageId(_nextId++);
        }

        public ImageId CreateFromRgba8(ReadOnlySpan<byte> rgbaPixels, int width, int height)
        {
            return new ImageId(_nextId++);
        }

        public void DestroyImage(ImageId image)
        {
        }
    }

    private sealed class MockCorePlatformHost : IPlatformHost
    {
        public MockCorePlatformHost(
            IDispatcherBackend? dispatcherBackend = null,
            IWindowBackend? windowBackend = null,
            IRenderBackend? renderBackend = null,
            ITextBackend? textBackend = null,
            IImageBackend? imageBackend = null,
            IClipboardBackend? clipboardBackend = null)
        {
            Dispatcher = dispatcherBackend ?? new NoOpDispatcher();
            Windows = windowBackend ?? new RecordingWindowBackend();
            Rendering = renderBackend ?? new RecordingRenderBackend(new RecordingDisplayListBuilder());
            Text = textBackend ?? new RecordingTextBackend();
            Imaging = imageBackend ?? new RecordingImageBackend();
            Clipboard = clipboardBackend ?? new RecordingClipboardBackend();
        }

        public uint AbiVersion => 1;
        public IDispatcherBackend Dispatcher { get; }
        public IWindowBackend Windows { get; }
        public IRenderBackend Rendering { get; }
        public ITextBackend Text { get; }
        public IImageBackend Imaging { get; }
        public IClipboardBackend Clipboard { get; }

        public void Initialize()
        {
        }

        public void Shutdown()
        {
        }

        public void Dispose()
        {
        }

        private sealed class NoOpDispatcher : IDispatcherBackend
        {
            public void RunEventLoop(Action onTick)
            {
            }

            public void WakeUp()
            {
            }

            public void RequestExit()
            {
            }

            public ulong ScheduleTimer(ulong delayMs, Action callback)
            {
                return 1;
            }

            public void CancelTimer(ulong timerId)
            {
            }
        }
    }
}