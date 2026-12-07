using System.Windows;
using System.Windows.Media.Velora;
using Wpf.Backend.Impeller;
using Wpf.Platform;

namespace HelloVeloraXaml;

public static class Program
{
    public static int Main(string[] args)
    {
        var headlessSmoke = args.Contains("--headless-smoke", StringComparer.OrdinalIgnoreCase);

        using var host = new ImpellerPlatformHost();
        host.Initialize();
        WpfPlatform.Register(host);

        var app = new Application();
        var window = new MainWindow();

        if (headlessSmoke)
        {
            window.SetNameInput("Alice");
            window.TriggerSubmit();

            window.Measure(new Size(520, 320));
            window.Arrange(new Rect(0, 0, 520, 320));

            var dl = VeloraVisualRenderer.RenderToDisplayList(window, host.Rendering);
            host.Rendering.DestroyDisplayList(dl);
            Console.WriteLine(
                $"HelloVeloraXaml headless-smoke OK (title=\"{window.GetTitleText()}\", status=\"{window.GetStatusText()}\")");
            return 0;
        }

        return app.Run(window);
    }
}