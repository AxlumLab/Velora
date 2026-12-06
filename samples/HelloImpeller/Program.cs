using Wpf.Backend.Impeller;
using Wpf.Platform.Input;
using Wpf.Platform.Rendering;
using Wpf.Platform.Windowing;

using var host = new ImpellerPlatformHost();
host.Initialize();

if (args.Contains("--headless-smoke"))
{
    var offscreenSurface = host.Rendering.CreateSurfaceForWindow(new WindowId(0));
    host.Rendering.ResizeSurface(offscreenSurface, 800, 600);
    using var builder = host.Rendering.CreateDisplayListBuilder();
    HelloWindowSink.RecordSampleScene(builder);
    var dl = builder.Build();
    host.Rendering.Present(offscreenSurface, dl);
    host.Rendering.DestroyDisplayList(dl);
    host.Rendering.DestroySurface(offscreenSurface);
    return 0;
}

var sink = new HelloWindowSink(host);
var windowId = host.Windows.CreateWindow(
    new WindowCreateOptions("Velora — Impeller Backend", 800, 600, true),
    sink);

host.Dispatcher.RunEventLoop(static () => { });

sink.Cleanup();
host.Windows.DestroyWindow(windowId);
return 0;

internal sealed class HelloWindowSink(ImpellerPlatformHost host) : IWindowEventSink
{
    private SurfaceId? _surface;

    public void OnResized(WindowId window, WindowMetrics metrics)
    {
        if (metrics.PhysicalWidth <= 0 || metrics.PhysicalHeight <= 0) return;
        _surface ??= host.Rendering.CreateSurfaceForWindow(window);
        host.Rendering.ResizeSurface(_surface.Value, metrics.PhysicalWidth, metrics.PhysicalHeight);
        host.Windows.RequestRedraw(window);
    }

    public void OnCloseRequested(WindowId window)
    {
        host.Dispatcher.RequestExit();
    }

    public void OnFocusChanged(WindowId window, bool focused)
    {
    }

    public void OnPointerEvent(WindowId window, in PointerInputEvent e)
    {
    }

    public void OnKeyEvent(WindowId window, in KeyInputEvent e)
    {
    }

    public void OnTextInput(WindowId window, string text)
    {
    }

    public void OnRedrawRequested(WindowId window)
    {
        _surface ??= host.Rendering.CreateSurfaceForWindow(window);
        using var builder = host.Rendering.CreateDisplayListBuilder();
        RecordSampleScene(builder);
        var dl = builder.Build();
        host.Rendering.Present(_surface.Value, dl);
        host.Rendering.DestroyDisplayList(dl);
    }

    public static void RecordSampleScene(IDisplayListBuilder builder)
    {
        builder.Clear(new ColorF(0.08f, 0.11f, 0.18f, 1.0f));
        builder.DrawRect(
            new RectF(60f, 60f, 240f, 140f),
            new PaintDesc(new ColorF(0.20f, 0.58f, 0.96f, 1.0f)));
        builder.DrawRoundedRect(
            new RoundedRectF(new RectF(340f, 110f, 260f, 160f), 18f, 18f, 18f, 18f, 18f, 18f, 18f, 18f),
            new PaintDesc(new ColorF(0.95f, 0.42f, 0.28f, 1.0f)));
        builder.DrawLine(
            new PointF(60f, 320f),
            new PointF(600f, 320f),
            new PaintDesc(new ColorF(0.92f, 0.94f, 0.98f, 1.0f), PaintStyle.Stroke, 4.0f));
    }

    public void Cleanup()
    {
        if (_surface is { } surface)
        {
            host.Rendering.DestroySurface(surface);
            _surface = null;
        }
    }
}