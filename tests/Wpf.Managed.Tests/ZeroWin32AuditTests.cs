using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using Xunit;

namespace Wpf.Managed.Tests;

public sealed class ZeroWin32AuditTests
{
    private static readonly string[] AuditedManagedAssemblies =
    [
        "Wpf.Platform.dll",
        "System.Windows.Primitives.dll",
        "System.Xaml.dll",
        "UIAutomationTypes.dll",
        "UIAutomationProvider.dll",
        "WindowsBase.dll",
        "PresentationCore.dll",
        "PresentationFramework.dll",
        "System.Windows.Presentation.dll",
        "PresentationFramework.Aero.dll",
        "PresentationFramework.Aero2.dll",
        "PresentationFramework.AeroLite.dll",
        "PresentationFramework.Classic.dll",
        "PresentationFramework.Fluent.dll",
        "PresentationFramework.Luna.dll",
        "PresentationFramework.Royale.dll",
        "System.Windows.Controls.Ribbon.dll",
        "ReachFramework.dll",
        "PresentationUI.dll",
        "System.Printing.dll",
        "System.Windows.Input.Manipulations.dll",
        "UIAutomationClient.dll"
    ];

    [Theory]
    [MemberData(nameof(GetManagedAssemblyNames))]
    public void ManagedWpfAssemblies_MustContainZeroNativeImports(string assemblyFileName)
    {
        var assemblyPath = Path.Combine(AppContext.BaseDirectory, assemblyFileName);
        Assert.True(File.Exists(assemblyPath), $"Expected assembly not found at '{assemblyPath}'.");

        var imports = ReadMethodImports(assemblyPath);
        Assert.True(
            imports.Count == 0,
            $"{assemblyFileName} must have 0 P/Invoke imports, found {imports.Count}: {string.Join(", ", imports.Take(20))}");
    }

    [Fact]
    public void WpfBackendImpeller_MustOnlyImportWpfImpellerBackend()
    {
        // Load via backend assembly path if present alongside test output or via build layout
        var backendPath = FindBackendImpellerDll();
        Assert.False(string.IsNullOrEmpty(backendPath), "Could not locate Wpf.Backend.Impeller.dll for audit.");

        var imports = ReadMethodImports(backendPath!);
        Assert.NotEmpty(imports);
        foreach (var import in imports)
            Assert.StartsWith("velora!", import, StringComparison.OrdinalIgnoreCase);
    }

    public static IEnumerable<object[]> GetManagedAssemblyNames()
    {
        foreach (var name in AuditedManagedAssemblies) yield return [name];
    }

    private static List<string> ReadMethodImports(string assemblyPath)
    {
        using var fs = File.OpenRead(assemblyPath);
        using var pe = new PEReader(fs);
        var reader = pe.GetMetadataReader();
        var imports = new List<string>();

        foreach (var methodHandle in reader.MethodDefinitions)
        {
            var method = reader.GetMethodDefinition(methodHandle);
            var import = method.GetImport();
            if (!import.Module.IsNil)
            {
                var moduleName = reader.GetString(reader.GetModuleReference(import.Module).Name);
                var funcName = reader.GetString(import.Name);
                imports.Add($"{moduleName}!{funcName}");
            }
        }

        return imports;
    }

    private static string? FindBackendImpellerDll()
    {
        var local = Path.Combine(AppContext.BaseDirectory, "Wpf.Backend.Impeller.dll");
        if (File.Exists(local)) return local;

        var dir = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar,
            Path.AltDirectorySeparatorChar));
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, "src", "Wpf.Backend.Impeller", "bin", "Debug", "net10.0",
                "Wpf.Backend.Impeller.dll");
            if (File.Exists(candidate)) return candidate;
            candidate = Path.Combine(dir.FullName, "src", "Wpf.Backend.Impeller", "bin", "Release", "net10.0",
                "Wpf.Backend.Impeller.dll");
            if (File.Exists(candidate)) return candidate;
            dir = dir.Parent;
        }

        return null;
    }
}
