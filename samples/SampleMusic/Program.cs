using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Velora;
using Velora.Compat.Win32;
using Wpf.Backend.Impeller;
using Wpf.Platform;
using Wpf.Platform.Imaging;
using Wpf.Platform.Rendering;
using Wpf.Platform.Text;
using Wpf.Platform.Windowing;

namespace netmusiconline;

public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        Win32DllImportInterceptor.Install();

        var headlessSmoke = args.Contains("--headless-smoke", StringComparer.OrdinalIgnoreCase);
        using var host = new ImpellerPlatformHost();
        host.Initialize();
        WpfPlatform.Register(host);

        var app = new App();
        app.InitializeComponent();
        var window = new MainWindow();

        if (headlessSmoke)
        {
            var content = (FrameworkElement)window.Content;
            content.Measure(new Size(1280, 720));
            content.Arrange(new Rect(0, 0, 1280, 720));
            content.UpdateLayout();

            var visualNodes = CountVisualNodes(content);
            var countingBackend = new CountingRenderBackend(host.Rendering);
            var dl = VeloraVisualRenderer.RenderToDisplayList(content, countingBackend, new ColorF(1f, 1f, 1f, 1f));
            host.Rendering.DestroyDisplayList(dl);

            Console.WriteLine(
                $"[SampleMusic][headless-smoke] visual_nodes={visualNodes} dl_commands={countingBackend.TotalCommands} draw_rect={countingBackend.DrawRectCount} draw_glyph_run={countingBackend.DrawGlyphRunCount} draw_image={countingBackend.DrawImageCount}");

            return visualNodes > 1 && countingBackend.TotalCommands > 1 ? 0 : 1;
        }

        return app.Run(window);
    }

    private static int CountVisualNodes(Visual? root)
    {
        if (root is null) return 0;
        var count = 0;
        var stack = new Stack<Visual>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var v = stack.Pop();
            count++;
            var n = VisualTreeHelper.GetChildrenCount(v);
            for (var i = 0; i < n; i++)
            {
                if (VisualTreeHelper.GetChild(v, i) is Visual child)
                {
                    stack.Push(child);
                }
            }
        }
        return count;
    }

    private sealed class CountingRenderBackend(IRenderBackend inner) : IRenderBackend
    {
        public int TotalCommands { get; private set; }
        public int DrawRectCount { get; private set; }
        public int DrawGlyphRunCount { get; private set; }
        public int DrawImageCount { get; private set; }

        public SurfaceId CreateSurfaceForWindow(WindowId window) => inner.CreateSurfaceForWindow(window);
        public void ResizeSurface(SurfaceId surface, int physicalWidth, int physicalHeight) => inner.ResizeSurface(surface, physicalWidth, physicalHeight);
        public void DestroySurface(SurfaceId surface) => inner.DestroySurface(surface);
        public IDisplayListBuilder CreateDisplayListBuilder() => new CountingBuilder(this, inner.CreateDisplayListBuilder());
        public void DestroyDisplayList(DisplayListId displayList) => inner.DestroyDisplayList(displayList);
        public PathId CreatePath() => inner.CreatePath();
        public void DestroyPath(PathId path) => inner.DestroyPath(path);
        public void Present(SurfaceId surface, DisplayListId displayList) => inner.Present(surface, displayList);

        private sealed class CountingBuilder(CountingRenderBackend owner, IDisplayListBuilder inner) : IDisplayListBuilder
        {
            public void Save() => inner.Save();
            public void SaveLayer(in RectF bounds, float opacity) => inner.SaveLayer(in bounds, opacity);
            public void SaveLayer(in RectF bounds, float opacity, float blurRadius, BlendMode blendMode = BlendMode.SourceOver, ColorF? tint = null)
                => inner.SaveLayer(in bounds, opacity, blurRadius, blendMode, tint);
            public void Restore() => inner.Restore();
            public void Translate(float dx, float dy) => inner.Translate(dx, dy);
            public void Scale(float sx, float sy) => inner.Scale(sx, sy);
            public void Transform(in Matrix3x2F matrix) => inner.Transform(in matrix);
            public void ClipRect(in RectF rect, ClipOp op = ClipOp.Intersect) => inner.ClipRect(in rect, op);
            public void ClipRoundedRect(in RoundedRectF rrect, ClipOp op = ClipOp.Intersect) => inner.ClipRoundedRect(in rrect, op);
            public void Clear(in ColorF color) { owner.TotalCommands++; inner.Clear(in color); }
            public void DrawRect(in RectF rect, in PaintDesc paint) { owner.TotalCommands++; owner.DrawRectCount++; inner.DrawRect(in rect, in paint); }
            public void DrawRoundedRect(in RoundedRectF rrect, in PaintDesc paint) { owner.TotalCommands++; owner.DrawRectCount++; inner.DrawRoundedRect(in rrect, in paint); }
            public void DrawLine(in PointF p0, in PointF p1, in PaintDesc paint) { owner.TotalCommands++; inner.DrawLine(in p0, in p1, in paint); }
            public void DrawPath(PathId path, in PaintDesc paint) { owner.TotalCommands++; inner.DrawPath(path, in paint); }
            public void DrawImage(ImageId image, in RectF srcRect, in RectF dstRect, float opacity) { owner.TotalCommands++; owner.DrawImageCount++; inner.DrawImage(image, in srcRect, in dstRect, opacity); }
            public void DrawGlyphRun(in GlyphRunDesc glyphRun, in PaintDesc paint) { owner.TotalCommands++; owner.DrawGlyphRunCount++; inner.DrawGlyphRun(in glyphRun, in paint); }
            public DisplayListId Build() => inner.Build();
            public void Dispose() => inner.Dispose();
        }
    }
}
