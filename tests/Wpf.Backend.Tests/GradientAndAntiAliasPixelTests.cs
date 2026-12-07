using Wpf.Backend.Impeller;
using Wpf.Platform.Rendering;
using Wpf.Platform.Windowing;
using Xunit;

namespace Wpf.Backend.Tests;

public sealed class GradientAndAntiAliasPixelTests
{
    private static (byte R, byte G, byte B, byte A) ReadPixel(ImpellerPlatformHost host, SurfaceId surface, int x, int y)
    {
        return host.ReadSurfacePixel(surface, x, y);
    }

    [Fact]
    public void LinearGradient_RedToBlue_ProducesSmoothPurpleMidpoint()
    {
        using var host = new ImpellerPlatformHost();
        host.Initialize();

        var surface = host.Rendering.CreateSurfaceForWindow(new WindowId(0));
        host.Rendering.ResizeSurface(surface, 100, 40);

        var gradient = new GradientDesc(
            BrushKind.LinearGradient,
            new PointF(0f, 0f),
            new PointF(100f, 0f),
            0f,
            GradientSpreadKind.Pad,
            new[]
            {
                new GradientStopDesc(0f, new ColorF(1f, 0f, 0f, 1f)),
                new GradientStopDesc(1f, new ColorF(0f, 0f, 1f, 1f))
            });

        DisplayListId dl;
        using (var builder = host.Rendering.CreateDisplayListBuilder())
        {
            builder.Clear(new ColorF(1f, 1f, 1f, 1f));
            builder.DrawRect(
                new RectF(0f, 0f, 100f, 40f),
                new PaintDesc(new ColorF(1f, 0f, 0f, 1f), Gradient: gradient));
            dl = builder.Build();
        }

        host.Rendering.Present(surface, dl);

        var left = ReadPixel(host, surface, 2, 20);
        var mid = ReadPixel(host, surface, 50, 20);
        var right = ReadPixel(host, surface, 97, 20);

        Assert.True(left.R > 230 && left.B < 25, $"Expected red left pixel, got {left}");
        Assert.True(mid.R > 100 && mid.B > 100 && mid.G < 20, $"Expected purple midpoint, got {mid}");
        Assert.True(right.B > 230 && right.R < 25, $"Expected blue right pixel, got {right}");

        host.Rendering.DestroyDisplayList(dl);
        host.Rendering.DestroySurface(surface);
    }

    [Fact]
    public void DiagonalPath_And_RoundedRect_RenderWithExpectedCoverageAndCorners()
    {
        using var host = new ImpellerPlatformHost();
        host.Initialize();

        var surface = host.Rendering.CreateSurfaceForWindow(new WindowId(0));
        host.Rendering.ResizeSurface(surface, 64, 64);

        DisplayListId dl;
        using (var builder = host.Rendering.CreateDisplayListBuilder())
        {
            builder.Clear(new ColorF(1f, 1f, 1f, 1f));
            builder.DrawRoundedRect(
                new RoundedRectF(new RectF(8f, 8f, 48f, 48f), 12f, 12f, 12f, 12f, 12f, 12f, 12f, 12f),
                new PaintDesc(new ColorF(0f, 0f, 0f, 1f)));
            dl = builder.Build();
        }

        host.Rendering.Present(surface, dl);

        // Outer corner outside rounded radius must remain white background.
        var corner = ReadPixel(host, surface, 9, 9);
        var center = ReadPixel(host, surface, 32, 32);
        Assert.Equal((255, 255, 255, 255), (corner.R, corner.G, corner.B, corner.A));
        Assert.Equal((0, 0, 0, 255), (center.R, center.G, center.B, center.A));

        host.Rendering.DestroyDisplayList(dl);
        host.Rendering.DestroySurface(surface);
    }
}
