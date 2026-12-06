using Wpf.Backend.Impeller;
using Wpf.Platform.Rendering;
using Wpf.Platform.Windowing;
using Xunit;

namespace Wpf.Backend.Tests;

public sealed class ImageAndClipboardTests
{
    // Minimal valid 1x1 RGBA PNG (68 bytes).
    private static readonly byte[] OneByOnePng =
    [
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A,
        0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52,
        0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x01,
        0x08, 0x06, 0x00, 0x00, 0x00, 0x1F, 0x15, 0xC4,
        0x89, 0x00, 0x00, 0x00, 0x0D, 0x49, 0x44, 0x41,
        0x54, 0x78, 0x9C, 0x63, 0xF8, 0xCF, 0xC0, 0xF0,
        0x1F, 0x00, 0x05, 0x00, 0x01, 0xFF, 0x89, 0x99,
        0x3D, 0x1D, 0x00, 0x00, 0x00, 0x00, 0x49, 0x45,
        0x4E, 0x44, 0xAE, 0x42, 0x60, 0x82
    ];

    [Fact]
    public void CreateFromRgba8_And_DrawImage_WorkEndToEnd()
    {
        using var host = new ImpellerPlatformHost();
        host.Initialize();

        byte[] rgba =
        [
            255, 0, 0, 255,
            0, 255, 0, 255,
            0, 0, 255, 255,
            255, 255, 255, 255
        ];

        var imageId = host.Imaging.CreateFromRgba8(rgba, 2, 2);
        Assert.True(imageId.Value > 0);

        var surface = host.Rendering.CreateSurfaceForWindow(new WindowId(0));
        host.Rendering.ResizeSurface(surface, 32, 32);
        using (var builder = host.Rendering.CreateDisplayListBuilder())
        {
            builder.Clear(new ColorF(0f, 0f, 0f, 1f));
            builder.DrawImage(imageId, new RectF(0f, 0f, 2f, 2f), new RectF(4f, 4f, 16f, 16f), 1.0f);
            var dl = builder.Build();
            host.Rendering.Present(surface, dl);
            host.Rendering.DestroyDisplayList(dl);
        }

        host.Rendering.DestroySurface(surface);

        host.Imaging.DestroyImage(imageId);
        Assert.Throws<ObjectDisposedException>(() => host.Imaging.DestroyImage(imageId));
        Assert.Throws<ArgumentException>(() => host.Imaging.CreateFromRgba8(rgba.AsSpan(0, 4), 2, 2));
    }

    [Fact]
    public void DecodeFromMemory_ValidatesPngAndRejectsCorruptBytes()
    {
        using var host = new ImpellerPlatformHost();
        host.Initialize();

        var imageId = host.Imaging.DecodeFromMemory(OneByOnePng, out var info);
        Assert.True(imageId.Value > 0);
        Assert.Equal(1, info.PixelWidth);
        Assert.Equal(1, info.PixelHeight);
        Assert.Equal(4u, info.StrideBytes);

        host.Imaging.DestroyImage(imageId);

        Assert.Throws<ArgumentException>(() => host.Imaging.DecodeFromMemory("invalid-image-bytes"u8, out _));
    }

    [Fact]
    public void Clipboard_SetGetClear_Or_HeadlessFallback_NeverCrashes()
    {
        using var host = new ImpellerPlatformHost();
        host.Initialize();

        try
        {
            const string payload = "wpf-xplat-clipboard-test";
            host.Clipboard.SetText(payload);
            var readBack = host.Clipboard.GetText();
            if (readBack is not null) Assert.Equal(payload, readBack);
            host.Clipboard.Clear();
        }
        catch (InvalidOperationException)
        {
            // Headless CI or restricted Wayland/X11 session without clipboard server.
        }
    }
}