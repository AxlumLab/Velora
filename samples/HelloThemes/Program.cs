using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Xplat;
using Wpf.Backend.Impeller;
using Wpf.Platform;
using Wpf.Platform.Imaging;
using Wpf.Platform.Rendering;
using Wpf.Platform.Text;

namespace HelloThemes;

public sealed record ThemeEntry(
    string DisplayName,
    string AssemblyName,
    string PackUri,
    string EnvKey,
    bool IsDark);

public static class Program
{
    private static readonly ThemeEntry[] BuiltInThemes =
    [
        new("Aero2", "PresentationFramework.Aero2",
            "pack://application:,,,/PresentationFramework.Aero2;component/themes/aero2.normalcolor.xaml",
            "Aero2", false),
        new("Aero", "PresentationFramework.Aero",
            "pack://application:,,,/PresentationFramework.Aero;component/themes/aero.normalcolor.xaml",
            "Aero", false),
        new("AeroLite", "PresentationFramework.AeroLite",
            "pack://application:,,,/PresentationFramework.AeroLite;component/themes/aerolite.normalcolor.xaml",
            "AeroLite", false),
        new("Classic", "PresentationFramework.Classic",
            "pack://application:,,,/PresentationFramework.Classic;component/themes/classic.xaml",
            "Classic", false),
        new("Luna", "PresentationFramework.Luna",
            "pack://application:,,,/PresentationFramework.Luna;component/themes/luna.normalcolor.xaml",
            "Luna", false),
        new("Luna.Homestead", "PresentationFramework.Luna",
            "pack://application:,,,/PresentationFramework.Luna;component/themes/luna.homestead.xaml",
            "Luna.Homestead", false),
        new("Luna.Metallic", "PresentationFramework.Luna",
            "pack://application:,,,/PresentationFramework.Luna;component/themes/luna.metallic.xaml",
            "Luna.Metallic", false),
        new("Royale", "PresentationFramework.Royale",
            "pack://application:,,,/PresentationFramework.Royale;component/themes/royale.normalcolor.xaml",
            "Royale", false),
        new("Fluent", "PresentationFramework.Fluent",
            "pack://application:,,,/PresentationFramework.Fluent;component/themes/fluent.light.xaml",
            "Fluent", false),
        new("Fluent.Dark", "PresentationFramework.Fluent",
            "pack://application:,,,/PresentationFramework.Fluent;component/themes/fluent.dark.xaml",
            "Fluent.Dark", true),
        new("Fluent.HC", "PresentationFramework.Fluent",
            "pack://application:,,,/PresentationFramework.Fluent;component/themes/fluent.hc.xaml",
            "Fluent.HC", true)
    ];

    public static int Main(string[] args)
    {
        var headlessSmoke = args.Contains("--headless-smoke", StringComparer.OrdinalIgnoreCase);
        if (headlessSmoke && string.IsNullOrEmpty(Environment.GetEnvironmentVariable("VELORA_RENDER_BACKEND")))
        {
            Environment.SetEnvironmentVariable("VELORA_RENDER_BACKEND", "software");
        }

        using var host = new ImpellerPlatformHost();
        host.Initialize();
        WpfPlatform.Register(host);

        var app = new Application();
        EnsurePackSchemeAndAssemblies();

        var dictionaryCache = new Dictionary<string, ResourceDictionary>(StringComparer.Ordinal);
        ResourceDictionary GetThemeDictionary(ThemeEntry entry)
        {
            if (dictionaryCache.TryGetValue(entry.DisplayName, out var cached))
            {
                return cached;
            }

            var dict = new ResourceDictionary
            {
                Source = new Uri(entry.PackUri, UriKind.Absolute)
            };
            dictionaryCache[entry.DisplayName] = dict;
            return dict;
        }

        var activeIndex = 0;
        var sampleClicks = 0;

        var selectorRow = new WrapPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(0, 0, 0, 12)
        };

        var previewHost = new Border
        {
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(20)
        };

        var rootPanel = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Margin = new Thickness(20),
            Background = new SolidColorBrush(Color.FromRgb(243, 244, 246))
        };

        var headerRow = new DockPanel
        {
            Margin = new Thickness(0, 0, 0, 10)
        };

        var cycleButton = new Button
        {
            Content = "Next Theme ▶",
            Padding = new Thickness(12, 6, 12, 6),
            Margin = new Thickness(12, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        DockPanel.SetDock(cycleButton, Dock.Right);

        var topTitle = new TextBlock
        {
            Text = "Velora 内置主题实时切换实验室 (Built-in WPF Themes Switcher)",
            FontSize = 18,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(17, 24, 39)),
            VerticalAlignment = VerticalAlignment.Center
        };
        headerRow.Children.Add(cycleButton);
        headerRow.Children.Add(topTitle);

        rootPanel.Children.Add(headerRow);
        rootPanel.Children.Add(selectorRow);
        rootPanel.Children.Add(previewHost);

        var window = new Window
        {
            Title = "Velora — Built-in WPF Themes Showcase",
            Width = 980,
            Height = 680,
            Background = new SolidColorBrush(Color.FromRgb(243, 244, 246)),
            Content = rootPanel
        };

        var themeButtons = new List<Button>(BuiltInThemes.Length);

        void ApplyTheme(int index)
        {
            activeIndex = ((index % BuiltInThemes.Length) + BuiltInThemes.Length) % BuiltInThemes.Length;
            var entry = BuiltInThemes[activeIndex];

            Environment.SetEnvironmentVariable("VELORA_DEFAULT_THEME", entry.EnvKey);
            var themeDict = GetThemeDictionary(entry);

            previewHost.Resources.MergedDictionaries.Clear();
            previewHost.Resources.MergedDictionaries.Add(themeDict);

            var surfaceBg = entry.IsDark
                ? Color.FromRgb(30, 30, 34)
                : Color.FromRgb(255, 255, 255);
            var surfaceBorder = entry.IsDark
                ? Color.FromRgb(75, 85, 99)
                : Color.FromRgb(203, 213, 225);
            var primaryFg = entry.IsDark
                ? Color.FromRgb(243, 244, 246)
                : Color.FromRgb(17, 24, 39);
            var secondaryFg = entry.IsDark
                ? Color.FromRgb(156, 163, 175)
                : Color.FromRgb(75, 85, 99);

            previewHost.Background = new SolidColorBrush(surfaceBg);
            previewHost.BorderBrush = new SolidColorBrush(surfaceBorder);

            for (var i = 0; i < themeButtons.Count; i++)
            {
                var btn = themeButtons[i];
                var isSelected = i == activeIndex;
                btn.FontWeight = isSelected ? FontWeights.Bold : FontWeights.Normal;
                btn.BorderThickness = new Thickness(isSelected ? 2 : 1);
            }

            var hasButtonStyle = themeDict.Contains(typeof(Button)) && themeDict[typeof(Button)] is Style;
            var infoTitle = new TextBlock
            {
                Text = $"当前主题: {entry.DisplayName}   |   程序集: {entry.AssemblyName}",
                FontSize = 16,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(primaryFg)
            };
            var infoMeta = new TextBlock
            {
                Text = $"Pack URI: {entry.PackUri}  |  资源条目: {themeDict.Count}  |  Button 默认样式已加载: {hasButtonStyle}",
                FontSize = 12,
                Foreground = new SolidColorBrush(secondaryFg),
                Margin = new Thickness(0, 4, 0, 16),
                TextWrapping = TextWrapping.Wrap
            };

            var actionStatus = new TextBlock
            {
                Text = $"交互状态: Clicks={sampleClicks}, Slider=55, 输入=\"Hello {entry.DisplayName}\"",
                FontSize = 13,
                Foreground = new SolidColorBrush(primaryFg),
                Margin = new Thickness(0, 12, 0, 0)
            };

            var previewBtn = new Button
            {
                Content = $"Themed Button ({sampleClicks})",
                Width = 180,
                Height = 32,
                Margin = new Thickness(0, 0, 12, 0)
            };
            var disabledBtn = new Button
            {
                Content = "Disabled Button",
                Width = 150,
                Height = 32,
                IsEnabled = false
            };

            var btnRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 0, 0, 12)
            };
            btnRow.Children.Add(previewBtn);
            btnRow.Children.Add(disabledBtn);

            var checkBox = new CheckBox
            {
                Content = $"CheckBox ({entry.DisplayName})",
                IsChecked = true,
                Foreground = new SolidColorBrush(primaryFg),
                Margin = new Thickness(0, 0, 18, 0)
            };
            var radioA = new RadioButton
            {
                Content = "Option A",
                IsChecked = true,
                GroupName = "ThemeDemoGroup",
                Foreground = new SolidColorBrush(primaryFg),
                Margin = new Thickness(0, 0, 12, 0)
            };
            var radioB = new RadioButton
            {
                Content = "Option B",
                GroupName = "ThemeDemoGroup",
                Foreground = new SolidColorBrush(primaryFg)
            };

            var toggleRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 0, 0, 12)
            };
            toggleRow.Children.Add(checkBox);
            toggleRow.Children.Add(radioA);
            toggleRow.Children.Add(radioB);

            var textBox = new TextBox
            {
                Width = 320,
                Text = $"Hello {entry.DisplayName}!",
                Margin = new Thickness(0, 0, 0, 12),
                HorizontalAlignment = HorizontalAlignment.Left
            };

            var progress = new ProgressBar
            {
                Width = 320,
                Height = 14,
                Minimum = 0,
                Maximum = 100,
                Value = 55,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 0, 0, 8)
            };

            var slider = new Slider
            {
                Width = 320,
                Minimum = 0,
                Maximum = 100,
                Value = 55,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 0, 0, 12)
            };

            void UpdateStatusText()
            {
                previewBtn.Content = $"Themed Button ({sampleClicks})";
                actionStatus.Text =
                    $"交互状态: Clicks={sampleClicks}, Slider={(int)slider.Value}, 输入=\"{textBox.Text}\"";
                if (PresentationSource.FromVisual(window) is XplatPresentationSource src)
                {
                    src.UpdateRootLayout();
                    src.RequestRedraw();
                }
            }

            previewBtn.Click += (_, _) =>
            {
                sampleClicks++;
                UpdateStatusText();
            };

            slider.ValueChanged += (_, e) =>
            {
                progress.Value = e.NewValue;
                UpdateStatusText();
            };

            var listBox = new ListBox
            {
                Width = 320,
                Height = 110,
                HorizontalAlignment = HorizontalAlignment.Left
            };
            listBox.Items.Add($"Theme: {entry.DisplayName}");
            listBox.Items.Add($"Assembly: {entry.AssemblyName}");
            listBox.Items.Add($"Entries: {themeDict.Count}");
            listBox.SelectedIndex = 0;

            var previewContent = new StackPanel { Orientation = Orientation.Vertical };
            previewContent.Children.Add(infoTitle);
            previewContent.Children.Add(infoMeta);
            previewContent.Children.Add(btnRow);
            previewContent.Children.Add(toggleRow);
            previewContent.Children.Add(textBox);
            previewContent.Children.Add(progress);
            previewContent.Children.Add(slider);
            previewContent.Children.Add(listBox);
            previewContent.Children.Add(actionStatus);

            previewHost.Child = previewContent;

            if (PresentationSource.FromVisual(window) is XplatPresentationSource source)
            {
                source.UpdateRootLayout();
                source.RequestRedraw();
            }
        }

        for (var i = 0; i < BuiltInThemes.Length; i++)
        {
            var idx = i;
            var entry = BuiltInThemes[i];
            var btn = new Button
            {
                Content = entry.DisplayName,
                Padding = new Thickness(10, 5, 10, 5),
                Margin = new Thickness(0, 0, 8, 8)
            };
            btn.Click += (_, _) => ApplyTheme(idx);
            themeButtons.Add(btn);
            selectorRow.Children.Add(btn);
        }

        cycleButton.Click += (_, _) => ApplyTheme(activeIndex + 1);
        ApplyTheme(0);

        if (headlessSmoke)
        {
            var totalCommands = 0;
            for (var i = 0; i < BuiltInThemes.Length; i++)
            {
                ApplyTheme(i);
                rootPanel.Measure(new Size(980, 680));
                rootPanel.Arrange(new Rect(0, 0, 980, 680));
                rootPanel.UpdateLayout();

                var counter = new CountingRenderBackend(host.Rendering);
                var dl = XplatVisualRenderer.RenderToDisplayList(
                    rootPanel,
                    counter,
                    new ColorF(0.95f, 0.96f, 0.97f, 1f));
                host.Rendering.DestroyDisplayList(dl);

                if (counter.TotalCommands <= 5)
                {
                    throw new InvalidOperationException(
                        $"Theme '{BuiltInThemes[i].DisplayName}' produced only {counter.TotalCommands} DisplayList commands.");
                }

                Console.WriteLine(
                    $"[HelloThemes] theme={BuiltInThemes[i].DisplayName} dict_count={GetThemeDictionary(BuiltInThemes[i]).Count} dl_commands={counter.TotalCommands}");
                totalCommands += counter.TotalCommands;
            }

            Console.WriteLine(
                $"[HelloThemes][headless-smoke] OK themes={BuiltInThemes.Length}/{BuiltInThemes.Length} total_dl_commands={totalCommands}");
            return 0;
        }

        return app.Run(window);
    }

    private static void EnsurePackSchemeAndAssemblies()
    {
        if (!UriParser.IsKnownScheme("pack"))
        {
            UriParser.Register(new GenericUriParser(GenericUriParserOptions.GenericAuthority), "pack", -1);
        }

        RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);

        string[] themeAssemblies =
        [
            "PresentationFramework.Aero",
            "PresentationFramework.Aero2",
            "PresentationFramework.AeroLite",
            "PresentationFramework.Classic",
            "PresentationFramework.Fluent",
            "PresentationFramework.Luna",
            "PresentationFramework.Royale"
        ];

        foreach (var asmName in themeAssemblies)
        {
            Assembly.Load(asmName);
        }
    }

    private sealed class CountingRenderBackend(IRenderBackend inner) : IRenderBackend
    {
        public int TotalCommands { get; private set; }

        public SurfaceId CreateSurfaceForWindow(Wpf.Platform.Windowing.WindowId window) =>
            inner.CreateSurfaceForWindow(window);

        public void ResizeSurface(SurfaceId surface, int physicalWidth, int physicalHeight) =>
            inner.ResizeSurface(surface, physicalWidth, physicalHeight);

        public void DestroySurface(SurfaceId surface) => inner.DestroySurface(surface);

        public IDisplayListBuilder CreateDisplayListBuilder() =>
            new CountingBuilder(inner.CreateDisplayListBuilder(), this);

        public void DestroyDisplayList(DisplayListId displayList) => inner.DestroyDisplayList(displayList);
        public PathId CreatePath() => inner.CreatePath();
        public void DestroyPath(PathId path) => inner.DestroyPath(path);
        public void Present(SurfaceId surface, DisplayListId displayList) => inner.Present(surface, displayList);

        private sealed class CountingBuilder(IDisplayListBuilder inner, CountingRenderBackend owner)
            : IDisplayListBuilder
        {
            public void Save() => inner.Save();
            public void SaveLayer(in RectF bounds, float opacity) => inner.SaveLayer(bounds, opacity);
            public void Restore() => inner.Restore();
            public void Translate(float dx, float dy) => inner.Translate(dx, dy);
            public void Scale(float sx, float sy) => inner.Scale(sx, sy);
            public void Transform(in Matrix3x2F matrix) => inner.Transform(matrix);
            public void ClipRect(in RectF rect, ClipOp op = ClipOp.Intersect) => inner.ClipRect(rect, op);

            public void ClipRoundedRect(in RoundedRectF rrect, ClipOp op = ClipOp.Intersect) =>
                inner.ClipRoundedRect(rrect, op);

            public void Clear(in ColorF color)
            {
                owner.TotalCommands++;
                inner.Clear(color);
            }

            public void DrawRect(in RectF rect, in PaintDesc paint)
            {
                owner.TotalCommands++;
                inner.DrawRect(rect, paint);
            }

            public void DrawRoundedRect(in RoundedRectF rrect, in PaintDesc paint)
            {
                owner.TotalCommands++;
                inner.DrawRoundedRect(rrect, paint);
            }

            public void DrawLine(in Wpf.Platform.Rendering.PointF p0, in Wpf.Platform.Rendering.PointF p1,
                in PaintDesc paint)
            {
                owner.TotalCommands++;
                inner.DrawLine(p0, p1, paint);
            }

            public void DrawPath(PathId path, in PaintDesc paint)
            {
                owner.TotalCommands++;
                inner.DrawPath(path, paint);
            }

            public void DrawImage(ImageId image, in RectF srcRect, in RectF dstRect, float opacity)
            {
                owner.TotalCommands++;
                inner.DrawImage(image, srcRect, dstRect, opacity);
            }

            public void DrawGlyphRun(in GlyphRunDesc glyphRun, in PaintDesc paint)
            {
                owner.TotalCommands++;
                inner.DrawGlyphRun(glyphRun, paint);
            }

            public DisplayListId Build() => inner.Build();
            public void Dispose() => inner.Dispose();
        }
    }
}
