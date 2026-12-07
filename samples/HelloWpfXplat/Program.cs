using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Velora;
using Wpf.Backend.Impeller;
using Wpf.Platform;
using Wpf.Platform.Rendering;

using var host = new ImpellerPlatformHost();
host.Initialize();
WpfPlatform.Register(host);

var titleBlock = new TextBlock
{
    Text =
        "Velora — 跨平台 WPF 运行时 (Cross-Platform Runtime)\nPowered by .NET 10 + Rust + Impeller / wgpu\n支持中英文混排自动折行与可编辑 TextBox：你好 Velora 2026！",
    FontSize = 18,
    FontWeight = FontWeights.SemiBold,
    Foreground = new SolidColorBrush(Color.FromRgb(17, 24, 39)),
    TextWrapping = TextWrapping.Wrap,
    Margin = new Thickness(0, 0, 0, 14)
};

var inputBox = new TextBox
{
    Width = 360,
    Text = "Velora",
    FontSize = 15,
    Padding = new Thickness(8, 6, 8, 6),
    Margin = new Thickness(0, 0, 0, 12),
    HorizontalAlignment = HorizontalAlignment.Left
};

var includeInputCheck = new CheckBox
{
    Content = "Include TextBox text in status",
    IsChecked = true,
    FontSize = 14,
    Margin = new Thickness(0, 0, 0, 12)
};

var statusBlock = new TextBlock
{
    Text = "Clicks: 0 | Text: \"Velora\"",
    FontSize = 14,
    Foreground = new SolidColorBrush(Color.FromRgb(55, 65, 81)),
    TextWrapping = TextWrapping.Wrap,
    Margin = new Thickness(0, 12, 0, 0)
};

var clicks = 0;
var button = new Button
{
    Content = "Click me (0)",
    Width = 170,
    Height = 36,
    FontSize = 15,
    HorizontalAlignment = HorizontalAlignment.Left
};

var root = new StackPanel
{
    Orientation = Orientation.Vertical,
    Background = new SolidColorBrush(Color.FromRgb(243, 244, 246)),
    Margin = new Thickness(24)
};
root.Children.Add(titleBlock);
root.Children.Add(inputBox);
root.Children.Add(includeInputCheck);
root.Children.Add(button);
root.Children.Add(statusBlock);

var window = new Window
{
    Title = "Velora — Cross-Platform WPF",
    Width = 640,
    Height = 400,
    Background = new SolidColorBrush(Color.FromRgb(243, 244, 246)),
    Content = root
};

void RefreshStatus()
{
    button.Content = $"Click me ({clicks})";
    statusBlock.Text = includeInputCheck.IsChecked == true
        ? $"Clicks: {clicks} | Text: \"{inputBox.Text}\""
        : $"Clicks: {clicks}";
}

button.Click += (_, _) =>
{
    clicks++;
    RefreshStatus();
    if (PresentationSource.FromVisual(window) is VeloraPresentationSource source) source.RequestRedraw();
};

includeInputCheck.Checked += (_, _) => RefreshStatus();
includeInputCheck.Unchecked += (_, _) => RefreshStatus();

if (args.Contains("--headless-smoke"))
{
    root.Measure(new Size(592, 352));
    root.Arrange(new Rect(0, 0, 592, 352));

    var dl1 = VeloraVisualRenderer.RenderToDisplayList(root, host.Rendering, new ColorF(0.95f, 0.96f, 0.97f, 1f));
    host.Rendering.DestroyDisplayList(dl1);

    // Exercise editable TextBox input + Backspace + multi-line TextBlock offscreen layout/render
    var smokeSource = new HeadlessSmokePresentationSource(root);
    inputBox.CaretIndex = inputBox.Text.Length;
    inputBox.RaiseEvent(new TextCompositionEventArgs(
        Keyboard.PrimaryDevice,
        new TextComposition(InputManager.Current, inputBox, "!?"))
    {
        RoutedEvent = TextCompositionManager.TextInputEvent
    });
    inputBox.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, smokeSource, Environment.TickCount, Key.Back)
    {
        RoutedEvent = Keyboard.KeyDownEvent
    });

    if (inputBox.Text != "Velora!")
        throw new InvalidOperationException(
            $"Expected TextBox text 'Velora!' after headless edit, got '{inputBox.Text}'.");

    clicks = 1;
    RefreshStatus();

    root.Measure(new Size(592, 352));
    root.Arrange(new Rect(0, 0, 592, 352));
    var dl2 = VeloraVisualRenderer.RenderToDisplayList(root, host.Rendering, new ColorF(0.95f, 0.96f, 0.97f, 1f));
    host.Rendering.DestroyDisplayList(dl2);

    var multiLineLayout = new VeloraTextLayout(
        titleBlock.Text,
        new Typeface("sans-serif"),
        18.0,
        320.0,
        TextWrapping.Wrap);
    if (multiLineLayout.Lines.Count < 3)
        throw new InvalidOperationException($"Expected at least 3 wrapped lines, got {multiLineLayout.Lines.Count}.");

    Console.WriteLine(
        $"HelloWpfXplat headless-smoke OK (lines={multiLineLayout.Lines.Count}, text=\"{inputBox.Text}\")");
    return;
}

var app = new Application();
app.Run(window);

internal sealed class HeadlessSmokePresentationSource : PresentationSource
{
    public HeadlessSmokePresentationSource(Visual rootVisual)
    {
        RootVisual = rootVisual;
    }

    public override Visual RootVisual { get; set; }

    public override bool IsDisposed => false;

    protected override CompositionTarget GetCompositionTargetCore()
    {
        return null!;
    }
}