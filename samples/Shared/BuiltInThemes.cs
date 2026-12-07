using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;

namespace Velora.Samples;

internal sealed record ThemeEntry(
    string DisplayName,
    string AssemblyName,
    string PackUri,
    string EnvKey,
    bool IsDark);

internal static class BuiltInThemes
{
    internal static IReadOnlyList<ThemeEntry> Entries { get; } =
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

    internal static void EnsurePackSchemeAndAssemblies()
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
}
