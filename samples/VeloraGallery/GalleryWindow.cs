using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Velora;
using Wpf.Platform.Rendering;
using Wpf.Platform.Windowing;

namespace Velora.Samples;

internal sealed class GalleryWindow : Window
{
    private sealed record Page(string Id, string Title, Func<FrameworkElement> Create);

    private static readonly Page[] Pages =
    [
        new("controls", "基础控件", GalleryPages.Controls),
        new("layout", "布局与滚动", GalleryPages.Layout),
        new("collections", "集合与选择", GalleryPages.Collections),
        new("text", "文本与编辑", GalleryPages.Text),
        new("binding", "XAML、绑定与命令", GalleryPages.Binding),
        new("graphics", "2D 图形与图像", GalleryPages.Graphics),
        new("animation", "动画与状态", GalleryPages.Animation),
        new("ribbon", "Ribbon", GalleryPages.Ribbon),
        new("catalog", "控件目录与兼容性", GalleryPages.Catalog)
    ];

    private static readonly Brush ShellBackground = new SolidColorBrush(Color.FromRgb(237, 242, 246));
    private static readonly Brush SidebarBackground = new SolidColorBrush(Color.FromRgb(218, 229, 237));
    private static readonly Brush Ink = new SolidColorBrush(Color.FromRgb(25, 43, 59));
    private readonly Dictionary<ThemeEntry, ResourceDictionary> _themes = new();
    private readonly Border _preview = new() { Padding = new Thickness(24), CornerRadius = new CornerRadius(8) };
    private readonly ScrollViewer _scroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    private readonly TextBlock _pageTitle = new() { FontSize = 28, FontWeight = FontWeights.SemiBold };
    private readonly TextBlock _themeLabel = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly ListBox _navigation = new();
    private readonly Button _previousTheme = new() { Content = "上一主题", MinWidth = 86 };
    private readonly Button _nextTheme = new() { Content = "下一主题", MinWidth = 86 };
    private int _themeIndex;

    internal GalleryWindow(string? initialPage, string? initialTheme)
    {
        Title = "Velora WPF Gallery";
        Width = 1100;
        Height = 760;
        MinWidth = 720;
        MinHeight = 480;
        Background = ShellBackground;

        var shell = new Grid();
        shell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(224) });
        shell.ColumnDefinitions.Add(new ColumnDefinition());

        var sidebar = new DockPanel { Margin = new Thickness(18), LastChildFill = true };
        var brand = new TextBlock
        {
            Text = "Velora Gallery", FontSize = 23, FontWeight = FontWeights.Bold,
            Foreground = Ink, Margin = new Thickness(2, 8, 0, 22)
        };
        DockPanel.SetDock(brand, Dock.Top);
        sidebar.Children.Add(brand);
        _navigation.ItemsSource = Pages.Select(page => page.Title);
        _navigation.Background = Brushes.Transparent;
        _navigation.BorderThickness = new Thickness(0);
        _navigation.Foreground = Ink;
        _navigation.SelectionChanged += (_, _) => ShowPage();
        sidebar.Children.Add(_navigation);
        shell.Children.Add(new Border { Background = SidebarBackground, Child = sidebar });

        var main = new DockPanel { Margin = new Thickness(24) };
        Grid.SetColumn(main, 1);
        shell.Children.Add(main);

        var header = new DockPanel { Margin = new Thickness(0, 4, 0, 18) };
        _pageTitle.Foreground = Ink;
        _themeLabel.Foreground = Ink;
        _themeLabel.Margin = new Thickness(0, 0, 10, 0);
        _previousTheme.Margin = new Thickness(0, 0, 5, 0);
        _previousTheme.Click += (_, _) => ChangeTheme(-1);
        _nextTheme.Click += (_, _) => ChangeTheme(1);
        var themeBar = new StackPanel { Orientation = Orientation.Horizontal };
        themeBar.Children.Add(_themeLabel);
        themeBar.Children.Add(_previousTheme);
        themeBar.Children.Add(_nextTheme);
        DockPanel.SetDock(themeBar, Dock.Right);
        header.Children.Add(themeBar);
        header.Children.Add(_pageTitle);
        DockPanel.SetDock(header, Dock.Top);
        main.Children.Add(header);
        _preview.Child = _scroll;
        main.Children.Add(_preview);

        Content = shell;
        for (var index = 0; index < BuiltInThemes.Entries.Count; index++)
        {
            if (!string.Equals(BuiltInThemes.Entries[index].DisplayName, initialTheme, StringComparison.OrdinalIgnoreCase)) continue;
            _themeIndex = index;
            break;
        }
        ChangeTheme(0);
        _navigation.SelectedIndex = Math.Max(0, Array.FindIndex(Pages, page => page.Id == initialPage));
    }

    private void ChangeTheme(int step)
    {
        var entries = BuiltInThemes.Entries;
        _themeIndex = (_themeIndex + step + entries.Count) % entries.Count;
        var theme = entries[_themeIndex];
        if (!_themes.TryGetValue(theme, out var dictionary))
        {
            dictionary = new ResourceDictionary { Source = new Uri(theme.PackUri, UriKind.Absolute) };
            _themes.Add(theme, dictionary);
        }

        _preview.Resources.MergedDictionaries.Clear();
        _preview.Resources.MergedDictionaries.Add(dictionary);
        _preview.Background = theme.IsDark ? Brushes.Black : Brushes.White;
        _themeLabel.Text = theme.DisplayName;
        ShowPage();
    }

    internal void RenderHeadless(IRenderBackend rendering)
    {
        var surface = rendering.CreateSurfaceForWindow(new WindowId(0));
        try
        {
            rendering.ResizeSurface(surface, 1100, 760);
            var root = (FrameworkElement)Content;
            for (var index = 0; index < Pages.Length; index++)
            {
                _navigation.SelectedIndex = index;
                root.Measure(new Size(1100, 760));
                root.Arrange(new Rect(0, 0, 1100, 760));
                root.UpdateLayout();
                VeloraVisualRenderer.RenderRoot(root, rendering, surface, new ColorF(1, 1, 1, 1));
                Console.WriteLine($"[VeloraGallery] rendered page={Pages[index].Id}");
            }
            Console.WriteLine($"[VeloraGallery][headless-smoke] OK pages={Pages.Length}/{Pages.Length}");
        }
        finally
        {
            rendering.DestroySurface(surface);
        }
    }

    private void ShowPage()
    {
        if (_navigation.SelectedIndex < 0) return;

        var page = Pages[_navigation.SelectedIndex];
        var content = page.Create();
        var theme = BuiltInThemes.Entries[_themeIndex];
        content.SetValue(TextElement.ForegroundProperty, theme.IsDark ? Brushes.White : Ink);
        _pageTitle.Text = page.Title;
        _scroll.Content = content;
        _scroll.ScrollToHome();

        if (PresentationSource.FromVisual(this) is VeloraPresentationSource source)
            source.RequestRedraw();
    }
}
