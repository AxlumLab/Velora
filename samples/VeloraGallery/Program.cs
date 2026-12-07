using System.Windows;
using Velora.Samples;
using Wpf.Backend.Impeller;
using Wpf.Platform;

using var host = new ImpellerPlatformHost();
host.Initialize();
WpfPlatform.Register(host);

try
{
    var application = new Application();
    BuiltInThemes.EnsurePackSchemeAndAssemblies();
    var initialPage = args.FirstOrDefault(arg => arg.StartsWith("--page=", StringComparison.Ordinal))?[7..];
    var initialTheme = args.FirstOrDefault(arg => arg.StartsWith("--theme=", StringComparison.Ordinal))?[8..];
    var window = new GalleryWindow(initialPage, initialTheme);
    if (args.Contains("--headless-smoke", StringComparer.OrdinalIgnoreCase))
    {
        window.RenderHeadless(host.Rendering);
        return 0;
    }

    return application.Run(window);
}
finally
{
    WpfPlatform.Reset();
}
