using Wpf.Backend.Impeller;
using Wpf.Backend.Impeller.Interop;
using Wpf.Platform.Rendering;
using Wpf.Platform.Text;
using Wpf.Platform.Windowing;
using Xunit;

namespace Wpf.Backend.Tests;

public sealed class RenderFfiTests
{
    [Fact]
    public void DisplayListBuilder_RecordsDrawsPresentsAndCleansUp()
    {
        using var host = new ImpellerPlatformHost();
        host.Initialize();

        var surface = host.Rendering.CreateSurfaceForWindow(new WindowId(0));
        host.Rendering.ResizeSurface(surface, 128, 128);

        DisplayListId dl;
        using (var builder = host.Rendering.CreateDisplayListBuilder())
        {
            builder.Clear(new ColorF(0.05f, 0.1f, 0.2f, 1.0f));
            builder.Save();
            builder.Translate(10f, 12f);
            builder.ClipRect(new RectF(0f, 0f, 80f, 80f));
            builder.DrawRect(
                new RectF(4f, 4f, 40f, 30f),
                new PaintDesc(new ColorF(1f, 0.2f, 0.2f, 1f)));
            builder.DrawRoundedRect(
                new RoundedRectF(new RectF(20f, 40f, 40f, 24f), 6f, 6f, 6f, 6f, 6f, 6f, 6f, 6f),
                new PaintDesc(new ColorF(0.2f, 0.9f, 0.4f, 1f)));
            builder.DrawLine(
                new PointF(0f, 0f),
                new PointF(60f, 60f),
                new PaintDesc(new ColorF(1f, 1f, 1f, 1f), PaintStyle.Stroke, 2f));
            builder.Restore();

            dl = builder.Build();
            Assert.True(dl.Value > 0);
            Assert.Throws<InvalidOperationException>(() => builder.Save());
        }

        host.Rendering.Present(surface, dl);
        host.Rendering.DestroyDisplayList(dl);
        host.Rendering.DestroySurface(surface);
    }

    [Fact]
    public void DisplayListBuilder_UnbuiltDispose_ReleasesNativeHandleSafely()
    {
        using var host = new ImpellerPlatformHost();
        host.Initialize();

        var builder = host.Rendering.CreateDisplayListBuilder();
        builder.Clear(new ColorF(0f, 0f, 0f, 1f));
        builder.Dispose();

        Assert.Throws<ObjectDisposedException>(() => builder.Save());
    }

    [Fact]
    public void PathLifecycleAndInvalidHandles_ThrowExpectedExceptions()
    {
        using var host = new ImpellerPlatformHost();
        host.Initialize();

        var path = host.Rendering.CreatePath();
        Assert.True(path.Value > 0);

        // Verify DrawPath across FFI.
        var surface = host.Rendering.CreateSurfaceForWindow(new WindowId(0));
        host.Rendering.ResizeSurface(surface, 64, 64);
        using (var builder = host.Rendering.CreateDisplayListBuilder())
        {
            builder.DrawPath(path, new PaintDesc(new ColorF(0.2f, 0.8f, 0.3f, 1.0f)));
            var dl = builder.Build();
            host.Rendering.Present(surface, dl);
            host.Rendering.DestroyDisplayList(dl);
        }

        host.Rendering.DestroySurface(surface);

        host.Rendering.DestroyPath(path);
        Assert.Throws<ObjectDisposedException>(() => host.Rendering.DestroyPath(path));

        Assert.Throws<ObjectDisposedException>(() => host.Rendering.DestroyDisplayList(new DisplayListId(0)));
        Assert.Throws<ObjectDisposedException>(() => host.Rendering.DestroySurface(new SurfaceId(999999)));
        Assert.Throws<ObjectDisposedException>(() => host.Windows.GetMetrics(new WindowId(999999)));

        Assert.Equal(WpfResult.InvalidHandle, NativeMethods.PathDestroy(nint.Zero, 1));
    }

    [Fact]
    public void Dispatcher_ScheduleAndCancelTimer_Works()
    {
        using var host = new ImpellerPlatformHost();
        host.Initialize();

        var timerId = host.Dispatcher.ScheduleTimer(1000, () => { });
        Assert.True(timerId > 0);
        host.Dispatcher.CancelTimer(timerId);
        Assert.Throws<ObjectDisposedException>(() => host.Dispatcher.CancelTimer(timerId));
    }

    [Fact]
    public unsafe void BatchDisplayList_All15Commands_SubmitAndPresentSuccessfully()
    {
        using var host = new ImpellerPlatformHost();
        host.Initialize();

        var surface = host.Rendering.CreateSurfaceForWindow(new WindowId(0));
        host.Rendering.ResizeSurface(surface, 128, 128);

        var path = host.Rendering.CreatePath();

        var rgba = new byte[4 * 4 * 4];
        Array.Fill(rgba, (byte)255);
        var image = host.Imaging.CreateFromRgba8(rgba, 4, 4);

        var font = host.Text.ResolveFont(new FontRequest("sans-serif"));
        var glyphs = host.Text.ShapeText(font, 14f, "OK");

        using (var builder = host.Rendering.CreateDisplayListBuilder())
        {
            builder.Clear(new ColorF(0.1f, 0.1f, 0.1f, 1f));
            builder.Save();
            builder.SaveLayer(new RectF(0f, 0f, 128f, 128f), 0.9f);
            builder.Translate(2f, 2f);
            builder.Scale(1f, 1f);
            builder.Transform(new Matrix3x2F(1f, 0f, 0f, 1f, 0f, 0f));
            builder.ClipRect(new RectF(0f, 0f, 120f, 120f));
            builder.ClipRoundedRect(new RoundedRectF(new RectF(2f, 2f, 110f, 110f), 4f, 4f, 4f, 4f, 4f, 4f, 4f, 4f));
            builder.DrawRect(new RectF(6f, 6f, 30f, 20f), new PaintDesc(new ColorF(1f, 0f, 0f, 1f)));
            builder.DrawRoundedRect(new RoundedRectF(new RectF(40f, 6f, 30f, 20f), 3f, 3f, 3f, 3f, 3f, 3f, 3f, 3f),
                new PaintDesc(new ColorF(0f, 1f, 0f, 1f)));
            builder.DrawLine(new PointF(6f, 32f), new PointF(80f, 32f),
                new PaintDesc(new ColorF(0f, 0f, 1f, 1f), PaintStyle.Stroke, 2f));
            builder.DrawPath(path, new PaintDesc(new ColorF(1f, 1f, 0f, 1f)));
            builder.DrawImage(image, new RectF(0f, 0f, 4f, 4f), new RectF(80f, 40f, 16f, 16f), 1f);
            builder.DrawGlyphRun(new GlyphRunDesc(font, 14f, 8f, 72f, glyphs),
                new PaintDesc(new ColorF(1f, 1f, 1f, 1f)));
            builder.Restore();
            builder.Restore();

            var dl = builder.Build();
            Assert.True(dl.Value > 0);
            host.Rendering.Present(surface, dl);
            host.Rendering.DestroyDisplayList(dl);
        }

        // Legacy single-command builder FFI and malformed batch rejection via raw host handle.
        Assert.Equal(WpfResult.Ok, NativeMethods.Init(out var rawHost));
        try
        {
            Assert.Equal(WpfResult.Ok, NativeMethods.PathCreate(rawHost, out var rawPath));
            Assert.Equal(WpfResult.Ok, NativeMethods.PathMoveTo(rawHost, rawPath, 10f, 10f));
            Assert.Equal(WpfResult.Ok, NativeMethods.PathLineTo(rawHost, rawPath, 50f, 10f));
            Assert.Equal(WpfResult.Ok, NativeMethods.PathClose(rawHost, rawPath));
            Assert.Equal(WpfResult.Ok, NativeMethods.PathDestroy(rawHost, rawPath));

            Assert.Equal(WpfResult.Ok, NativeMethods.DisplayListBuilderCreate(rawHost, out var legacyBuilder));
            Assert.Equal(WpfResult.Ok, NativeMethods.DisplayListBuilderSave(rawHost, legacyBuilder));
            Assert.Equal(WpfResult.Ok, NativeMethods.DisplayListBuilderRestore(rawHost, legacyBuilder));
            Assert.Equal(WpfResult.Ok, NativeMethods.DisplayListBuilderBuild(rawHost, legacyBuilder, out var legacyDl));
            Assert.True(legacyDl > 0);
            Assert.Equal(WpfResult.Ok, NativeMethods.DisplayListDestroy(rawHost, legacyDl));

            byte[] invalid = [(byte)'B', (byte)'A', (byte)'D', 0, 1, 0, 0, 0];
            fixed (byte* p = invalid)
            {
                Assert.Equal(WpfResult.InvalidArgument,
                    NativeMethods.DisplayListBuildBatch(rawHost, p, (nuint)invalid.Length, out _));
            }
        }
        finally
        {
            Assert.Equal(WpfResult.Ok, NativeMethods.Shutdown(rawHost));
        }

        host.Text.ReleaseFont(font);
        host.Imaging.DestroyImage(image);
        host.Rendering.DestroyPath(path);
        host.Rendering.DestroySurface(surface);
    }
}