using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using RibbonControl = System.Windows.Controls.Ribbon.Ribbon;
using RibbonButton = System.Windows.Controls.Ribbon.RibbonButton;
using RibbonGroup = System.Windows.Controls.Ribbon.RibbonGroup;
using RibbonTab = System.Windows.Controls.Ribbon.RibbonTab;

namespace Velora.Samples;

internal static class GalleryPages
{
    private static readonly Lazy<BitmapImage> Swatches = new(() =>
    {
        using var stream = typeof(GalleryPages).Assembly.GetManifestResourceStream("VeloraGallery.Swatches.png")
            ?? throw new InvalidOperationException("The gallery swatch image is missing.");
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.StreamSource = stream;
        bitmap.EndInit();
        return bitmap;
    });

    internal static FrameworkElement Controls()
    {
        var panel = new StackPanel();
        var events = Label("点击、切换或拖动下方控件。");
        var button = Button("Button");
        var count = 0;
        button.Click += (_, _) => events.Text = $"Button.Click · {++count}";
        var toggle = new ToggleButton { Content = "ToggleButton", Margin = new Thickness(0, 0, 8, 8) };
        var repeat = new RepeatButton { Content = "长按 RepeatButton", Margin = new Thickness(0, 0, 8, 8) };
        repeat.Click += (_, _) => events.Text = $"RepeatButton.Click · {++count}";
        Section(panel, "按钮与选择", Row(button, Button("禁用", false), repeat, toggle));
        panel.Children.Add(Row(
            new CheckBox { Content = "三态 CheckBox", IsThreeState = true, Margin = new Thickness(0, 0, 20, 8) },
            new RadioButton { Content = "RadioButton A", GroupName = "gallery", IsChecked = true, Margin = new Thickness(0, 0, 20, 8) },
            new RadioButton { Content = "RadioButton B", GroupName = "gallery" }));
        panel.Children.Add(events);

        var slider = new Slider { Minimum = 0, Maximum = 100, Value = 42, Width = 320, HorizontalAlignment = HorizontalAlignment.Left };
        var progress = new ProgressBar { Minimum = 0, Maximum = 100, Width = 320, Height = 16, HorizontalAlignment = HorizontalAlignment.Left };
        var value = Label("42 / 100");
        progress.SetBinding(RangeBase.ValueProperty, new System.Windows.Data.Binding(nameof(Slider.Value)) { Source = slider });
        slider.ValueChanged += (_, args) => value.Text = $"{args.NewValue:0} / 100";
        Section(panel, "范围控件", slider);
        panel.Children.Add(progress);
        panel.Children.Add(value);
        return panel;
    }

    internal static FrameworkElement Layout()
    {
        var panel = new StackPanel();
        var grid = new Grid { Height = 112 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(140) });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.RowDefinitions.Add(new RowDefinition());
        grid.RowDefinitions.Add(new RowDefinition());
        string[] gridLabels = ["固定宽度", "星号列", "第二行 · 第一列", "第二行 · 第二列"];
        for (var index = 0; index < gridLabels.Length; index++)
        {
            var tile = Tile(gridLabels[index]);
            Grid.SetColumn(tile, index % 2);
            Grid.SetRow(tile, index / 2);
            grid.Children.Add(tile);
        }
        Section(panel, "Grid · 固定宽度、星号比例", grid);

        var dock = new DockPanel { Height = 95 };
        var top = Tile("Dock.Top");
        var left = Tile("Dock.Left");
        DockPanel.SetDock(top, Dock.Top);
        DockPanel.SetDock(left, Dock.Left);
        dock.Children.Add(top);
        dock.Children.Add(left);
        dock.Children.Add(Tile("LastChildFill"));
        Section(panel, "DockPanel", dock);

        var wrap = new WrapPanel();
        foreach (var item in Enumerable.Range(1, 8))
        {
            var tile = Tile($"Wrap {item}");
            tile.Width = 95;
            wrap.Children.Add(tile);
        }
        Section(panel, "WrapPanel · 改变窗口宽度观察换行", wrap);

        var canvas = new Canvas { Height = 110, Background = Brushes.LightSteelBlue, ClipToBounds = true };
        var child = Tile("Canvas.Left = 36");
        Canvas.SetLeft(child, 36);
        Canvas.SetTop(child, 48);
        canvas.Children.Add(child);
        Section(panel, "Canvas · 绝对定位与裁剪", canvas);
        return panel;
    }

    internal static FrameworkElement Collections()
    {
        var panel = new StackPanel();
        var data = new ObservableCollection<string>(["Aero", "Classic", "Fluent"]);
        var list = new ListBox { ItemsSource = data, Height = 130, SelectionMode = SelectionMode.Extended };
        var selection = Label("支持 Ctrl / Shift 多选。");
        list.SelectionChanged += (_, _) => selection.Text = $"已选 {list.SelectedItems.Count} 项";
        var add = Button("追加一项");
        add.Click += (_, _) => data.Add($"Theme {data.Count + 1}");
        var remove = Button("移除选中");
        remove.Click += (_, _) =>
        {
            foreach (var item in list.SelectedItems.Cast<string>().ToArray()) data.Remove(item);
        };
        Section(panel, "ListBox · 集合变化与选择事件", list);
        panel.Children.Add(Row(add, remove));
        panel.Children.Add(selection);

        var tabs = new TabControl { Height = 125 };
        tabs.Items.Add(new TabItem { Header = "布局", Content = new TextBlock { Text = "TabItem 内容 A", Margin = new Thickness(10) } });
        tabs.Items.Add(new TabItem { Header = "渲染", Content = new TextBlock { Text = "TabItem 内容 B", Margin = new Thickness(10) } });
        tabs.SelectedIndex = 0;
        Section(panel, "TabControl · 切换内容", tabs);

        var tree = new TreeView { MinHeight = 105 };
        var root = new TreeViewItem { Header = "PresentationFramework", IsExpanded = true };
        root.Items.Add(new TreeViewItem { Header = "Controls" });
        root.Items.Add(new TreeViewItem { Header = "Documents" });
        tree.Items.Add(root);
        Section(panel, "TreeView · 展开与选择预览", tree);
        return panel;
    }

    internal static FrameworkElement Text()
    {
        var panel = new StackPanel();
        var input = new TextBox { Text = "Velora / 世界 / かな / 한글", Height = 34 };
        var status = Label("点击定位光标，双击选词，拖动选择文本。");
        input.SelectionChanged += (_, _) => status.Text = $"SelectionStart = {input.SelectionStart} · SelectionLength = {input.SelectionLength}";
        Section(panel, "单行 TextBox", input);
        panel.Children.Add(status);
        Section(panel, "多行 TextBox", new TextBox
        {
            Text = "第一行\nSecond line · Ctrl+A/C/V/X\n第三行",
            AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Height = 108,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        });
        Section(panel, "TextBlock · 字体、字重、字号与换行", Label(
            "WPF · 大小可调的文本布局。缩小窗口观察换行。\nLatin, 中文, 日本語, 한국어", 19));
        return panel;
    }

    internal static FrameworkElement Binding()
    {
        const string xaml = """
            <StackPanel xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                <StackPanel.Resources>
                    <SolidColorBrush x:Key="Accent" Color="#246790"/>
                    <Style x:Key="ActionStyle" TargetType="{x:Type Button}">
                        <Setter Property="Padding" Value="12,6"/>
                        <Setter Property="Template">
                            <Setter.Value>
                                <ControlTemplate TargetType="{x:Type Button}">
                                    <Border Background="{StaticResource Accent}" Padding="{TemplateBinding Padding}" CornerRadius="5">
                                        <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
                                    </Border>
                                </ControlTemplate>
                            </Setter.Value>
                        </Setter>
                    </Style>
                </StackPanel.Resources>
                <TextBox Text="{Binding Name, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}"
                         Height="34" Margin="0,0,0,8"/>
                <TextBlock Text="{Binding Name}" FontSize="23" Margin="0,0,0,8"/>
                <Button Style="{StaticResource ActionStyle}" Content="执行 Reset 命令" Foreground="White"
                        Command="{Binding Reset}" HorizontalAlignment="Left"/>
            </StackPanel>
            """;
        var panel = new StackPanel();
        var example = (FrameworkElement)XamlReader.Parse(xaml);
        example.DataContext = new BindingModel();
        Section(panel, "XAML · TwoWay Binding、资源、Style、ControlTemplate、ICommand", example);
        return panel;
    }

    internal static FrameworkElement Graphics()
    {
        var panel = new StackPanel();
        var linear = new LinearGradientBrush(Colors.RoyalBlue, Colors.DeepSkyBlue, 25);
        var radial = new RadialGradientBrush(Colors.Gold, Colors.DarkOrange);
        var shapes = Row(
            new Rectangle { Width = 125, Height = 85, RadiusX = 12, RadiusY = 12, Fill = linear, Margin = new Thickness(0, 0, 18, 0) },
            new Ellipse { Width = 95, Height = 85, Fill = radial, Stroke = Brushes.SaddleBrown, StrokeThickness = 2, Margin = new Thickness(0, 0, 18, 0) },
            new System.Windows.Shapes.Path
            {
                Width = 105, Height = 85, Data = Geometry.Parse("M 4,72 C 12,8 86,2 98,45 L 70,78 Z"),
                Fill = Brushes.MediumSeaGreen, Stroke = Brushes.DarkGreen, StrokeThickness = 3
            });
        Section(panel, "Rectangle、Ellipse、Path · 渐变填充与描边", shapes);

        var clip = new Canvas { Width = 250, Height = 106, ClipToBounds = true, Background = Brushes.LightSteelBlue, HorizontalAlignment = HorizontalAlignment.Left };
        var rotated = new Rectangle
        {
            Width = 195, Height = 82, Fill = Brushes.Indigo, Opacity = 0.72,
            RenderTransform = new RotateTransform(17), RenderTransformOrigin = new Point(0.5, 0.5)
        };
        Canvas.SetLeft(rotated, 83);
        Canvas.SetTop(rotated, 32);
        clip.Children.Add(rotated);
        Section(panel, "Transform、Opacity、ClipToBounds", clip);

        Section(panel, "Image · BitmapImage 从资源解码 PNG", new Image
        {
            Source = Swatches.Value, Width = 180, Height = 120, Stretch = Stretch.Uniform,
            HorizontalAlignment = HorizontalAlignment.Left
        });
        return panel;
    }

    internal static FrameworkElement Animation()
    {
        var panel = new StackPanel();
        var brush = new SolidColorBrush(Colors.RoyalBlue);
        var transform = new TranslateTransform();
        var shape = new Border
        {
            Width = 90, Height = 60, CornerRadius = new CornerRadius(10),
            Background = brush, RenderTransform = transform, HorizontalAlignment = HorizontalAlignment.Left
        };
        var track = new Border { Width = 310, Height = 90, ClipToBounds = true, HorizontalAlignment = HorizontalAlignment.Left, Child = shape };
        var play = Button("播放动画");
        var duration = new Duration(TimeSpan.FromMilliseconds(650));
        var movement = new DoubleAnimation(0, 185, duration) { AutoReverse = true };
        var tint = new ColorAnimation(Colors.RoyalBlue, Colors.MediumSeaGreen, duration) { AutoReverse = true };
        play.Click += (_, _) =>
        {
            transform.BeginAnimation(TranslateTransform.XProperty, movement);
            brush.BeginAnimation(SolidColorBrush.ColorProperty, tint);
        };
        Section(panel, "DoubleAnimation 与 ColorAnimation", play);
        panel.Children.Add(track);

        var expander = new Expander { Header = "Expander · 切换展开状态预览", Content = Label("折叠时此内容应隐藏。") };
        Section(panel, "控件状态", expander);
        return panel;
    }

    internal static FrameworkElement Ribbon()
    {
        var status = Label("单击 RibbonButton。");
        var button = new RibbonButton { Label = "Play", Content = "Play" };
        button.Click += (_, _) => status.Text = "RibbonButton.Click";
        var group = new RibbonGroup { Header = "Playback" };
        group.Items.Add(button);
        var tab = new RibbonTab { Header = "Home" };
        tab.Items.Add(group);
        var ribbon = new RibbonControl { Height = 140 };
        ribbon.Items.Add(tab);
        var panel = new StackPanel();
        Section(panel, "Ribbon、RibbonTab、RibbonGroup、RibbonButton", ribbon);
        panel.Children.Add(status);
        return panel;
    }

    internal static FrameworkElement Catalog()
    {
        var panel = new StackPanel();
        Section(panel, "当前跨平台缺口", Label(
            "Popup、ComboBox 下拉、Menu、ContextMenu、ToolTip、DatePicker 浮层\n" +
            "多窗口和模态对话框、系统对话框、WindowChrome\n" +
            "IME 预编辑、PasswordBox、RichTextBox、富文本与 Hyperlink\n" +
            "DrawingBrush、VisualBrush、TileBrush、虚线、滤镜和遮罩、原始像素图片写入\n" +
            "DataGrid 编辑与虚拟化、ListView GridView、3D、媒体播放、打印、Win32 互操作"));
        var controls = new[] { typeof(Control).Assembly, typeof(RibbonControl).Assembly }
            .SelectMany(assembly => assembly.ExportedTypes)
            .Where(type => !type.IsAbstract && type.IsSubclassOf(typeof(Control)))
            .Select(type => type.FullName ?? type.Name)
            .Order(StringComparer.Ordinal)
            .ToArray();
        var query = new TextBox { Height = 32, Margin = new Thickness(0, 0, 0, 6) };
        var results = new ListBox { Height = 215, ItemsSource = controls };
        query.TextChanged += (_, _) => results.ItemsSource = controls
            .Where(name => name.Contains(query.Text, StringComparison.OrdinalIgnoreCase)).ToArray();

        Section(panel, $"公开控件类型 · {controls.Length} 个", Label("输入类型名筛选。目录表示 API 可见，实际运行能力以各演示和兼容性说明为准。"));
        panel.Children.Add(query);
        panel.Children.Add(results);
        return panel;
    }

    private static TextBlock Label(string text, double size = 14) => new()
    {
        Text = text, FontSize = size, TextWrapping = TextWrapping.Wrap,
        Margin = new Thickness(0, 0, 0, 8)
    };

    private static void Section(Panel panel, string title, UIElement content)
    {
        var heading = Label(title, 17);
        heading.FontWeight = FontWeights.SemiBold;
        heading.Margin = new Thickness(0, panel.Children.Count == 0 ? 0 : 20, 0, 8);
        panel.Children.Add(heading);
        panel.Children.Add(content);
    }

    private static Border Tile(string text) => new()
    {
        Background = Brushes.AliceBlue, BorderBrush = Brushes.LightSteelBlue, BorderThickness = new Thickness(1),
        Margin = new Thickness(0, 0, 4, 4), Padding = new Thickness(8),
        Child = new TextBlock { Text = text, Foreground = Brushes.MidnightBlue }
    };

    private static WrapPanel Row(params UIElement[] elements)
    {
        var panel = new WrapPanel();
        foreach (var element in elements) panel.Children.Add(element);
        return panel;
    }

    private static Button Button(string content, bool enabled = true) => new()
    {
        Content = content, IsEnabled = enabled, MinWidth = 94, Padding = new Thickness(12, 6, 12, 6),
        Margin = new Thickness(0, 0, 8, 8)
    };

    private sealed class BindingModel : INotifyPropertyChanged
    {
        private const string InitialName = "Velora";
        private string _name = InitialName;

        internal BindingModel()
        {
            Reset = new ResetCommand(this);
        }

        public string Name
        {
            get => _name;
            set
            {
                if (value == _name) return;
                _name = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
            }
        }

        public ICommand Reset { get; }
        public event PropertyChangedEventHandler? PropertyChanged;

        private sealed class ResetCommand(BindingModel model) : ICommand
        {
            public event EventHandler? CanExecuteChanged { add { } remove { } }
            public bool CanExecute(object? parameter) => true;
            public void Execute(object? parameter) => model.Name = InitialName;
        }
    }
}
