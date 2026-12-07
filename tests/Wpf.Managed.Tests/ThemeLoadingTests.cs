extern alias Aero;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO.Packaging;
using System.Numerics;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Velora;
using System.Windows.Navigation;
using Wpf.Platform.Imaging;
using Wpf.Platform.Rendering;
using Wpf.Platform.Text;
using Xunit;
using AeroButtonChrome = Aero::Microsoft.Windows.Themes.ButtonChrome;
using AeroDataGridHeaderBorder = Aero::Microsoft.Windows.Themes.DataGridHeaderBorder;
using AeroListBoxChrome = Aero::Microsoft.Windows.Themes.ListBoxChrome;
using AeroScrollChrome = Aero::Microsoft.Windows.Themes.ScrollChrome;
using AeroScrollGlyph = Aero::Microsoft.Windows.Themes.ScrollGlyph;

namespace Wpf.Managed.Tests;

[Collection("WpfPlatform")]
public sealed class ThemeLoadingTests
{
    public static IEnumerable<object[]> ThemePackUris()
    {
        yield return ["Aero", "pack://application:,,,/PresentationFramework.Aero;component/themes/aero.normalcolor.xaml"];
        yield return ["Aero2", "pack://application:,,,/PresentationFramework.Aero2;component/themes/aero2.normalcolor.xaml"];
        yield return ["AeroLite", "pack://application:,,,/PresentationFramework.AeroLite;component/themes/aerolite.normalcolor.xaml"];
        yield return ["Classic", "pack://application:,,,/PresentationFramework.Classic;component/themes/classic.xaml"];
        yield return ["Luna", "pack://application:,,,/PresentationFramework.Luna;component/themes/luna.normalcolor.xaml"];
        yield return ["Royale", "pack://application:,,,/PresentationFramework.Royale;component/themes/royale.normalcolor.xaml"];
        yield return ["Fluent", "pack://application:,,,/PresentationFramework.Fluent;component/themes/fluent.light.xaml"];
    }

    [Theory]
    [MemberData(nameof(ThemePackUris))]
    public void AllSevenThemes_LoadFromPackUri_AndContainButtonStyle(string themeName, string packUri)
    {
        _ = themeName;
        EnsurePackSchemeRegistered();

        // Ensure the target theme assembly is loaded into the AppDomain for pack:// resolution.
        var assemblyName = $"PresentationFramework.{themeName.Split('.')[0]}";
        var loaded = Assembly.Load(assemblyName);
        Assert.NotNull(loaded);

        var dict = new ResourceDictionary
        {
            Source = new Uri(packUri, UriKind.Absolute)
        };

        Assert.True(dict.Count > 0, $"{themeName} dictionary loaded zero entries.");
        Assert.True(dict.Contains(typeof(Button)), $"{themeName} dictionary did not contain default Style for Button.");
        Assert.IsType<Style>(dict[typeof(Button)]);
    }

    [Fact]
    public void DefaultTheme_Aero2_ResolvesFromSystemResources_WithFallbackIntact()
    {
        EnsurePackSchemeRegistered();
        var originalTheme = Environment.GetEnvironmentVariable("VELORA_DEFAULT_THEME");
        try
        {
            Environment.SetEnvironmentVariable("VELORA_DEFAULT_THEME", null);
            RefreshUxThemeState();

            var button = new Button { Content = "Themed" };
            var sysResType = typeof(FrameworkElement).Assembly.GetType("System.Windows.SystemResources", throwOnError: true)!;
            var findResourceInternal = sysResType.GetMethod("FindResourceInternal", BindingFlags.Static | BindingFlags.NonPublic, null, [typeof(object)], null)!;
            var realThemeButtonStyle = findResourceInternal.Invoke(null, [typeof(Button)]) as Style;
            Assert.NotNull(realThemeButtonStyle);

            var findThemeStyle = sysResType.GetMethod("FindThemeStyle", BindingFlags.Static | BindingFlags.NonPublic)!;
            var buttonStyle = findThemeStyle.Invoke(null, [button.DependencyObjectType]) as Style;
            Assert.Same(realThemeButtonStyle, buttonStyle);

            Assert.Equal("PresentationFramework.Aero2", UxThemeWrapperName());
        }
        finally
        {
            Environment.SetEnvironmentVariable("VELORA_DEFAULT_THEME", originalTheme);
            RefreshUxThemeState();
        }
    }

    [Fact]
    public void AeroChromeControls_LayoutAndRenderToDisplayList()
    {
        var buttonChrome = new AeroButtonChrome
        {
            Width = 120,
            Height = 32,
            Background = Brushes.LightGray,
            BorderBrush = Brushes.DarkGray,
            RenderMouseOver = true,
            Child = new TextBlock { Text = "AeroButton" }
        };

        var listBoxChrome = new AeroListBoxChrome
        {
            Width = 160,
            Height = 100,
            Background = Brushes.White,
            BorderBrush = Brushes.SlateGray,
            BorderThickness = new Thickness(1)
        };

        var scrollChrome = new AeroScrollChrome
        {
            Width = 18,
            Height = 18
        };
        AeroScrollChrome.SetScrollGlyph(scrollChrome, AeroScrollGlyph.DownArrow);

        var headerBorder = new AeroDataGridHeaderBorder
        {
            Width = 140,
            Height = 28,
            IsClickable = true,
            IsHovered = true,
            Child = new TextBlock { Text = "Column" }
        };

        var host = new StackPanel { Width = 200, Height = 240 };
        host.Children.Add(buttonChrome);
        host.Children.Add(listBoxChrome);
        host.Children.Add(scrollChrome);
        host.Children.Add(headerBorder);

        host.Measure(new Size(200, 240));
        host.Arrange(new Rect(0, 0, 200, 240));

        var backend = new RecordingRenderBackend();
        var dl = VeloraVisualRenderer.RenderToDisplayList(host, backend, new ColorF(1f, 1f, 1f, 1f));
        Assert.NotEqual(default, dl);
        Assert.True(backend.TotalDrawCommands > 0, $"Expected > 0 draw commands, got {backend.TotalDrawCommands}");
    }

    private static void EnsurePackSchemeRegistered()
    {
        if (!UriParser.IsKnownScheme("pack"))
        {
            UriParser.Register(new GenericUriParser(GenericUriParserOptions.GenericAuthority), "pack", -1);
        }
        System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
    }

    private static void RefreshUxThemeState()
    {
        var uxThemeType = typeof(FrameworkElement).Assembly.GetType("MS.Win32.UxThemeWrapper", throwOnError: true)!;
        uxThemeType.GetMethod("OnThemeChanged", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, null);

        var sysResType = typeof(FrameworkElement).Assembly.GetType("System.Windows.SystemResources", throwOnError: true)!;
        sysResType.GetMethod("OnThemeChanged", BindingFlags.Static | BindingFlags.NonPublic, Type.DefaultBinder, Type.EmptyTypes, null)?.Invoke(null, null);
    }

    private static string UxThemeWrapperName()
    {
        var uxThemeType = typeof(FrameworkElement).Assembly.GetType("MS.Win32.UxThemeWrapper", throwOnError: true)!;
        var name = uxThemeType.GetProperty("ThemeName", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null) as string;
        return $"PresentationFramework.{name}";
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
