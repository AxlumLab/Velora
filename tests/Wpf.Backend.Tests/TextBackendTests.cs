using Wpf.Backend.Impeller;
using Wpf.Platform.Rendering;
using Wpf.Platform.Text;
using Wpf.Platform.Windowing;
using Xunit;

namespace Wpf.Backend.Tests;

public sealed class TextBackendTests
{
    [Fact]
    public void ResolveFont_Metrics_ShapeText_And_ReleaseFont_WorkEndToEnd()
    {
        using var host = new ImpellerPlatformHost();
        host.Initialize();

        FontFaceId face;
        try
        {
            face = host.Text.ResolveFont(new FontRequest("sans-serif"));
        }
        catch (InvalidOperationException)
        {
            // Minimal container with zero installed system fonts.
            return;
        }

        Assert.True(face.Value > 0);

        var metrics = host.Text.GetFontMetrics(face);
        Assert.True(metrics.UnitsPerEm > 0);
        Assert.True(metrics.Ascent > 0f);

        var glyphs = host.Text.ShapeText(face, 16f, "Hello WPF");
        Assert.NotEmpty(glyphs);
        Assert.All(glyphs, g => Assert.True(g.AdvanceX >= 0f));
        var totalAdvance = glyphs.Sum(g => g.AdvanceX);
        Assert.True(totalAdvance > 0f);

        // Verify DrawGlyphRun records and presents cleanly via IRenderBackend.
        var surface = host.Rendering.CreateSurfaceForWindow(new WindowId(0));
        host.Rendering.ResizeSurface(surface, 160, 48);
        using (var builder = host.Rendering.CreateDisplayListBuilder())
        {
            builder.Clear(new ColorF(0f, 0f, 0f, 1f));
            builder.DrawGlyphRun(
                new GlyphRunDesc(face, 16f, 8f, 32f, glyphs),
                new PaintDesc(new ColorF(1f, 1f, 1f, 1f)));
            var dl = builder.Build();
            host.Rendering.Present(surface, dl);
            host.Rendering.DestroyDisplayList(dl);
        }

        host.Rendering.DestroySurface(surface);

        // Empty text shaping validates handle and returns empty array.
        Assert.Empty(host.Text.ShapeText(face, 16f, string.Empty));
        Assert.Empty(host.Text.ShapeTextRuns(face, 16f, string.Empty));

        // Mixed CJK + Latin shaping returns multiple font runs when fallback fonts exist.
        var mixedRuns = host.Text.ShapeTextRuns(face, 18f, "你好 Velora 2026");
        Assert.NotEmpty(mixedRuns);
        Assert.All(mixedRuns, r => Assert.NotEmpty(r.Glyphs));
        Assert.Contains(mixedRuns, r => r.FontFace == face);

        host.Text.ReleaseFont(face);
        Assert.Throws<ObjectDisposedException>(() => host.Text.GetFontMetrics(face));
        Assert.Throws<ObjectDisposedException>(() => host.Text.ShapeText(face, 16f, "Hello"));
        Assert.Throws<ObjectDisposedException>(() => host.Text.ShapeTextRuns(face, 16f, "Hello"));
        Assert.Throws<ObjectDisposedException>(() => host.Text.ReleaseFont(face));
    }
}