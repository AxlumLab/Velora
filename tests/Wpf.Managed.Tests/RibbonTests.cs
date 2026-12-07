using System;
using System.IO.Packaging;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Media;
using System.Windows.Media.Velora;
using Wpf.Platform.Imaging;
using Wpf.Platform.Rendering;
using Wpf.Platform.Text;
using Xunit;

namespace Wpf.Managed.Tests;

[Collection("WpfPlatform")]
public sealed class RibbonTests
{
    [Fact]
    public void Ribbon_Tab_Group_Button_LayoutAndRenderToDisplayList()
    {
        if (!UriParser.IsKnownScheme("pack"))
        {
            UriParser.Register(new GenericUriParser(GenericUriParserOptions.GenericAuthority), "pack", -1);
        }
        System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);

        var ribbonButton = new RibbonButton
        {
            Label = "Play",
            Content = "Play"
        };

        var ribbonGroup = new RibbonGroup
        {
            Header = "Playback"
        };
        ribbonGroup.Items.Add(ribbonButton);

        var ribbonTab = new RibbonTab
        {
            Header = "Home"
        };
        ribbonTab.Items.Add(ribbonGroup);

        var ribbon = new Ribbon
        {
            Width = 640,
            Height = 140
        };
        ribbon.Items.Add(ribbonTab);

        var root = new Border
        {
            Width = 640,
            Height = 200,
            Background = Brushes.WhiteSmoke,
            Child = ribbon
        };

        root.Measure(new Size(640, 200));
        root.Arrange(new Rect(0, 0, 640, 200));

        Assert.True(ribbon.DesiredSize.Width > 0);
        Assert.True(ribbon.DesiredSize.Height > 0);

        var backend = new RecordingRenderBackend();
        var dl = VeloraVisualRenderer.RenderToDisplayList(root, backend, new ColorF(1f, 1f, 1f, 1f));
        Assert.NotEqual(default, dl);
        Assert.True(backend.TotalDrawCommands > 1, $"Expected > 1 draw commands from Ribbon hierarchy, got {backend.TotalDrawCommands}");
    }

    private sealed class RecordingRenderBackend : IRenderBackend
    {
        public int TotalDrawCommands { get; private set; }
        private uint _nextId = 1;

        public SurfaceId CreateSurfaceForWindow(Wpf.Platform.Windowing.WindowId window) => new(_nextId++);
        public void ResizeSurface(SurfaceId surface, int physicalWidth, int physicalHeight) { }
        public void DestroySurface(SurfaceId surface) { }
        public IDisplayListBuilder CreateDisplayListBuilder() => new RecordingBuilder(this);
        public void DestroyDisplayList(DisplayListId displayList) { }
        public PathId CreatePath() => new(_nextId++);
        public void DestroyPath(PathId path) { }
        public void Present(SurfaceId surface, DisplayListId displayList) { }

        private sealed class RecordingBuilder(RecordingRenderBackend owner) : IDisplayListBuilder
        {
            public void Save() { }
            public void SaveLayer(in RectF bounds, float opacity) { }
            public void Restore() { }
            public void Translate(float dx, float dy) { }
            public void Scale(float sx, float sy) { }
            public void Transform(in Matrix3x2F matrix) { }
            public void ClipRect(in RectF rect, ClipOp op = ClipOp.Intersect) { }
            public void ClipRoundedRect(in RoundedRectF rrect, ClipOp op = ClipOp.Intersect) { }
            public void Clear(in ColorF color) => owner.TotalDrawCommands++;
            public void DrawRect(in RectF rect, in PaintDesc paint) => owner.TotalDrawCommands++;
            public void DrawRoundedRect(in RoundedRectF rrect, in PaintDesc paint) => owner.TotalDrawCommands++;
            public void DrawLine(in Wpf.Platform.Rendering.PointF p0, in Wpf.Platform.Rendering.PointF p1, in PaintDesc paint) => owner.TotalDrawCommands++;
            public void DrawPath(PathId path, in PaintDesc paint) => owner.TotalDrawCommands++;
            public void DrawImage(ImageId image, in RectF srcRect, in RectF dstRect, float opacity) => owner.TotalDrawCommands++;
            public void DrawGlyphRun(in GlyphRunDesc glyphRun, in PaintDesc paint) => owner.TotalDrawCommands++;
            public DisplayListId Build() => new(owner._nextId++);
            public void Dispose() { }
        }
    }
}
