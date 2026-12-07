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
    return application.Run(new GalleryWindow(initialPage, initialTheme));
}
finally
{
    WpfPlatform.Reset();
}
