using System.Windows.Interop;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Velora;
using System.Windows.Threading;
using Wpf.Platform;
using Wpf.Platform.Input;
using Wpf.Platform.Rendering;
using Wpf.Platform.Windowing;
using Xunit;

namespace Wpf.Managed.Tests;

[Collection("WpfPlatform")]
public sealed class AllThemesInteractiveAuditTests
{
    static AllThemesInteractiveAuditTests()
    {
        if (!UriParser.IsKnownScheme("pack"))
            UriParser.Register(new GenericUriParser(GenericUriParserOptions.GenericAuthority), "pack", -1);
    }
    private static readonly (string Name, string PackUri)[] AllThemes =
    [
        ("Aero2", "pack://application:,,,/PresentationFramework.Aero2;component/themes/aero2.normalcolor.xaml"),
        ("Aero", "pack://application:,,,/PresentationFramework.Aero;component/themes/aero.normalcolor.xaml"),
        ("AeroLite", "pack://application:,,,/PresentationFramework.AeroLite;component/themes/aerolite.normalcolor.xaml"),
        ("Classic", "pack://application:,,,/PresentationFramework.Classic;component/themes/classic.xaml"),
        ("Luna", "pack://application:,,,/PresentationFramework.Luna;component/themes/luna.normalcolor.xaml"),
        ("Luna.Homestead", "pack://application:,,,/PresentationFramework.Luna;component/themes/luna.homestead.xaml"),
        ("Luna.Metallic", "pack://application:,,,/PresentationFramework.Luna;component/themes/luna.metallic.xaml"),
        ("Royale", "pack://application:,,,/PresentationFramework.Royale;component/themes/royale.normalcolor.xaml"),
        ("Fluent", "pack://application:,,,/PresentationFramework.Fluent;component/themes/fluent.light.xaml"),
        ("Fluent.Dark", "pack://application:,,,/PresentationFramework.Fluent;component/themes/fluent.dark.xaml"),
        ("Fluent.HC", "pack://application:,,,/PresentationFramework.Fluent;component/themes/fluent.hc.xaml"),
    ];

    [Fact]
    public void MediaContext_VeloraTickAnimations_AdvancesDoubleAnimation_ViaRenderFrame()
    {
        var border = new Border { Width = 100, Height = 40, Background = Brushes.Blue, Opacity = 0.0 };
        using var source = new VeloraPresentationSource(
            new WindowCreateOptions("AnimTest", 200, 100),
            new HeadlessWindowBackend(),
            new CountingRenderBackend());
        source.RootVisual = border;

        var anim = new DoubleAnimation(0.0, 1.0, new Duration(TimeSpan.FromMilliseconds(40)));
        border.BeginAnimation(UIElement.OpacityProperty, anim);

        source.RenderFrame();
        Thread.Sleep(60);
        source.RenderFrame();

        Assert.True(border.Opacity > 0.5, $"Expected RenderFrame to advance Opacity > 0.5, got {border.Opacity}");
    }

    [Fact]
    public void VeloraVisualRenderer_DoesNotCullOverflowingChild_WhenClipToBoundsIsFalse()
    {
        var canvas = new Canvas
        {
            Width = 10,
            Height = 10,
            ClipToBounds = false
        };
        var child = new Border
        {
            Width = 40,
            Height = 40,
            Background = Brushes.Red
        };
        Canvas.SetLeft(child, 50);
        Canvas.SetTop(child, 50);
        canvas.Children.Add(child);

        canvas.Measure(new Size(200, 200));
        canvas.Arrange(new Rect(0, 0, 10, 10));
        canvas.UpdateLayout();

        var recorder = new CountingRenderBackend();
        // Viewport covers (40..100, 40..100): does NOT intersect canvas's (0..10, 0..10) RenderSize,
        // but DOES intersect child at (50..90, 50..90). Since ClipToBounds is false, child MUST be rendered.
        VeloraVisualRenderer.RenderToDisplayList(canvas, recorder, null, 1f, 1f, new Rect(40, 40, 60, 60));

        Assert.True(recorder.DrawRectCount > 0, "Overflowing child inside ClipToBounds=false parent was wrongly culled.");
    }

    [Theory]
    [MemberData(nameof(GetAllThemeCases))]
    public void AllElevenThemes_CoreControls_RespondToClicksAndRenderWithoutException(string name, string packUri)
    {
        if (!UriParser.IsKnownScheme("pack"))
            UriParser.Register(new GenericUriParser(GenericUriParserOptions.GenericAuthority), "pack", -1);
        System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
        _ = System.Reflection.Assembly.Load($"PresentationFramework.{name.Split('.')[0]}");
        var dict = new ResourceDictionary { Source = new Uri(packUri, UriKind.Absolute) };

        var host = new Border
        {
            Width = 600,
            Height = 420,
            Background = Brushes.White
        };
        host.Resources.MergedDictionaries.Add(dict);

        var panel = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(10) };

        var clicks = 0;
        var button = new Button { Content = $"Btn-{name}", Width = 160, Height = 32, HorizontalAlignment = HorizontalAlignment.Left };
        button.Click += (_, _) => clicks++;

        var checkBox = new CheckBox { Content = $"Chk-{name}", IsChecked = false, HorizontalAlignment = HorizontalAlignment.Left };
        var textBox = new TextBox { Text = "abc", Width = 200, Height = 28, HorizontalAlignment = HorizontalAlignment.Left };
        var listBox = new ListBox { Width = 200, Height = 90, HorizontalAlignment = HorizontalAlignment.Left };
        for (var i = 0; i < 15; i++) listBox.Items.Add($"Item {i}");

        panel.Children.Add(button);
        panel.Children.Add(checkBox);
        panel.Children.Add(textBox);
        panel.Children.Add(listBox);
        host.Child = panel;

        var fakeWindow = new HeadlessWindowBackend();
        var fakeRender = new CountingRenderBackend();
        using var source = new VeloraPresentationSource(
            new WindowCreateOptions($"Test-{name}", 600, 420),
            fakeWindow,
            fakeRender);

        source.RootVisual = host;
        source.RenderFrame();

        // Click Button center
        var btnPt = button.TranslatePoint(new Point(button.ActualWidth * 0.5, button.ActualHeight * 0.5), host);
        SendClick(source, (float)btnPt.X, (float)btnPt.Y);
        source.RenderFrame();
        if (clicks != 1)
        {
            var hit = VisualTreeHelper.HitTest(host, btnPt);
            var bg = button.Background?.ToString() ?? "null";
            var tmpl = button.Template != null;
            Assert.Fail($"[{name}] Button click failed! btnPt={btnPt}, size=({button.ActualWidth},{button.ActualHeight}), bg={bg}, hasTemplate={tmpl}, hit={hit?.VisualHit?.GetType().Name ?? "null"}, over={System.Windows.Input.Mouse.DirectlyOver?.GetType().Name ?? "null"}");
        }

        // Click CheckBox center
        var chkPt = checkBox.TranslatePoint(new Point(Math.Min(10, checkBox.ActualWidth * 0.5), checkBox.ActualHeight * 0.5), host);
        SendClick(source, (float)chkPt.X, (float)chkPt.Y);
        source.RenderFrame();
        Assert.True(checkBox.IsChecked == true, $"[{name}] CheckBox did not toggle to checked on click.");

        // Click TextBox & type text
        var tbPt = textBox.TranslatePoint(new Point(textBox.ActualWidth * 0.5, textBox.ActualHeight * 0.5), host);
        SendClick(source, (float)tbPt.X, (float)tbPt.Y);
        source.OnTextInput(source.WindowId, "Z");
        source.RenderFrame();

        // Wheel scroll over ListBox
        var lbPt = listBox.TranslatePoint(new Point(listBox.ActualWidth * 0.5, listBox.ActualHeight * 0.5), host);
        source.OnPointerEvent(source.WindowId, new PointerInputEvent(
            PointerEventKind.Moved, PointerButton.None, (float)lbPt.X, (float)lbPt.Y, 0, 0, KeyModifiers.None, 100));
        source.OnPointerEvent(source.WindowId, new PointerInputEvent(
            PointerEventKind.Wheel, PointerButton.None, (float)lbPt.X, (float)lbPt.Y, 0, -1f, KeyModifiers.None, 110));
        source.RenderFrame();

        Assert.True(fakeRender.TotalCommands > 0, $"[{name}] Expected non-empty draw commands.");
    }

    public static IEnumerable<object[]> GetAllThemeCases()
    {
        foreach (var t in AllThemes) yield return [t.Name, t.PackUri];
    }

    private static void SendClick(VeloraPresentationSource source, float x, float y)
    {
        source.OnPointerEvent(source.WindowId, new PointerInputEvent(
            PointerEventKind.Moved, PointerButton.None, x, y, 0, 0, KeyModifiers.None, 10));
        source.OnPointerEvent(source.WindowId, new PointerInputEvent(
            PointerEventKind.ButtonDown, PointerButton.Left, x, y, 0, 0, KeyModifiers.None, 20));
        source.OnPointerEvent(source.WindowId, new PointerInputEvent(
            PointerEventKind.ButtonUp, PointerButton.Left, x, y, 0, 0, KeyModifiers.None, 30));
    }

    private sealed class HeadlessWindowBackend : IWindowBackend
    {
        public WindowId CreateWindow(in WindowCreateOptions options, IWindowEventSink sink) => new(1);
        public void DestroyWindow(WindowId window) { }
        public void SetTitle(WindowId window, string title) { }
        public void SetSize(WindowId window, int logicalWidth, int logicalHeight) { }
        public void Show(WindowId window) { }
        public void Hide(WindowId window) { }
        public void RequestRedraw(WindowId window) { }
        public void SetCursor(WindowId window, CursorKind cursor) { }
        public WindowMetrics GetMetrics(WindowId window) => new(600, 420, 1f, 1f);
    }

    private sealed class CountingRenderBackend : IRenderBackend
    {
        public int DrawRectCount { get; private set; }
        public int TotalCommands { get; private set; }

        public SurfaceId CreateSurfaceForWindow(WindowId window) => new(1);
        public void ResizeSurface(SurfaceId surface, int physicalWidth, int physicalHeight) { }
        public void DestroySurface(SurfaceId surface) { }
        public IDisplayListBuilder CreateDisplayListBuilder() => new Builder(this);
        public void DestroyDisplayList(DisplayListId displayList) { }
        public PathId CreatePath() => new(1);
        public void DestroyPath(PathId path) { }
        public void Present(SurfaceId surface, DisplayListId displayList) { }

        private sealed class Builder(CountingRenderBackend owner) : IDisplayListBuilder
        {
            public void Dispose() { }
            public void Save() { }
            public void SaveLayer(in RectF bounds, float opacity) { }
            public void Restore() { }
            public void Translate(float dx, float dy) { }
            public void Scale(float sx, float sy) { }
            public void Transform(in Matrix3x2F matrix) { }
            public void ClipRect(in RectF rect, ClipOp op = ClipOp.Intersect) { }
            public void ClipRoundedRect(in RoundedRectF rrect, ClipOp op = ClipOp.Intersect) { }
            public void ClipPath(ReadOnlySpan<PathVerb> verbs, FillRuleKind fillRule = FillRuleKind.NonZero, ClipOp op = ClipOp.Intersect) { }
            public void Clear(in ColorF color) { }
            public void DrawRect(in RectF rect, in PaintDesc paint) { owner.DrawRectCount++; owner.TotalCommands++; }
            public void DrawRoundedRect(in RoundedRectF rrect, in PaintDesc paint) { owner.TotalCommands++; }
            public void DrawLine(in PointF p0, in PointF p1, in PaintDesc paint) { owner.TotalCommands++; }
            public void DrawPath(PathId path, in PaintDesc paint) { owner.TotalCommands++; }
            public void DrawPath(ReadOnlySpan<PathVerb> verbs, FillRuleKind fillRule, in PaintDesc paint) { owner.TotalCommands++; }
            public void DrawImage(Wpf.Platform.Imaging.ImageId image, in RectF srcRect, in RectF dstRect, float opacity) { owner.TotalCommands++; }
            public void DrawGlyphRun(in Wpf.Platform.Text.GlyphRunDesc glyphRun, in PaintDesc paint) { owner.TotalCommands++; }
            public DisplayListId Build() => new(1);
        }
    }
}
