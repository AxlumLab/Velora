using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Velora;
using HelloMvvmXaml.ViewModels;
using Wpf.Backend.Impeller;
using Wpf.Platform;
using Wpf.Platform.Rendering;
using Wpf.Platform.Windowing;

using var host = new ImpellerPlatformHost();
host.Initialize();
WpfPlatform.Register(host);

var xamlPath = Path.Combine(AppContext.BaseDirectory, "Views", "MainView.xaml");
var xamlText = File.ReadAllText(xamlPath);

var view = (Border)XamlReader.Parse(xamlText);
var vm = new MainViewModel();
view.DataContext = vm;

var window = new Window
{
    Title = "Velora — XAML + MVVM Sample",
    Width = 800,
    Height = 560,
    Background = Brushes.White,
    Content = view
};

// Trigger redraw when ViewModel properties change while hosted in a desktop window
vm.PropertyChanged += (_, _) =>
{
    if (PresentationSource.FromVisual(window) is VeloraPresentationSource source)
    {
        source.UpdateRootLayout();
        source.RequestRedraw();
    }
};

if (args.Contains("--headless-smoke"))
{
    view.Measure(new Size(800, 560));
    view.Arrange(new Rect(0, 0, 800, 560));
    view.UpdateLayout();

    var title = (TextBlock)view.FindName("TitleText")!;
    var input = (TextBox)view.FindName("NameInput")!;
    var chk = (CheckBox)view.FindName("EnableCheck")!;
    var btn = (Button)view.FindName("SubmitBtn")!;
    var status = (TextBlock)view.FindName("StatusText")!;
    var list = (ListBox)view.FindName("ItemsList")!;

    if (title.Text != "Welcome, Velora!")
        throw new InvalidOperationException($"Initial binding failed: '{title.Text}'.");

    input.Text = "Bob";
    if (vm.UserName != "Bob" || title.Text != "Welcome, Bob!")
        throw new InvalidOperationException($"TwoWay binding failed: vm='{vm.UserName}', title='{title.Text}'.");

    typeof(Button)
        .GetMethod("OnClick", BindingFlags.Instance | BindingFlags.NonPublic)!
        .Invoke(btn, null);

    if (vm.SubmitCount != 1 || status.Text != "Submitted #1 for Bob" || list.Items.Count != 3)
        throw new InvalidOperationException(
            $"Command/ItemsSource failed: count={vm.SubmitCount}, status='{status.Text}', items={list.Items.Count}.");

    chk.IsChecked = false;
    if (btn.IsEnabled) throw new InvalidOperationException("Button should be disabled when CanSubmit is false.");

    var surface = host.Rendering.CreateSurfaceForWindow(new WindowId(0));
    host.Rendering.ResizeSurface(surface, 800, 560);
    try
    {
        view.Measure(new Size(800, 560));
        view.Arrange(new Rect(0, 0, 800, 560));
        view.UpdateLayout();
        VeloraVisualRenderer.RenderRoot(view, host.Rendering, surface, new ColorF(1f, 1f, 1f, 1f));
    }
    finally
    {
        host.Rendering.DestroySurface(surface);
        WpfPlatform.Reset();
    }

    Console.WriteLine(
        $"HelloMvvmXaml headless-smoke OK (title=\"{title.Text}\", status=\"{status.Text}\", items={list.Items.Count})");
    return 0;
}

try
{
    var app = new Application();
    return app.Run(window);
}
finally
{
    WpfPlatform.Reset();
}