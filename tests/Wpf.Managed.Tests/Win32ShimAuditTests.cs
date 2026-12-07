using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Velora.Compat.Win32;
using Xunit;
using Xunit.Abstractions;

namespace Wpf.Managed.Tests;

public sealed class Win32ShimAuditTests(ITestOutputHelper output)
{
    private static readonly HashSet<string> Tier1Symbols = new(StringComparer.Ordinal)
    {
        "RtlGetVersion",
        "DwmIsCompositionEnabled",
        "DwmSetWindowAttribute",
        "DwmExtendFrameIntoClientArea",
        "DwmGetWindowAttribute",
        "ShouldAppsUseDarkMode",
        "AllowDarkModeForWindow",
        "SetWindowTheme",
        "RefreshImmersiveColorPolicyState",
        "GetDpiForMonitor",
        "GetDpiForWindow",
        "GetSystemMetrics",
        "GetSystemMetricsForDpi",
        "GetWindowLongW",
        "SetWindowLongW",
        "GetWindowLongPtrW",
        "SetWindowLongPtrW",
        "MonitorFromWindow",
        "MonitorFromRect",
        "GetMonitorInfo",
        "GetMonitorInfoW",
        "SystemParametersInfoW",
        "SetWindowPos",
        "SendMessageW",
        "PostMessageW",
        "RegisterWindowMessageW",
        "GetCursorPos",
        "GetForegroundWindow",
        "IsWindow",
        "GetClientRect",
        "GetWindowRect",
        "GetDeviceCaps",
        "DeleteObject",
        "CreateRectRgn",
        "GetCurrentThreadId",
        "GetModuleHandleW",
        "GetProcAddress",
        "AllocConsole",
        "FreeConsole"
    };

    [Fact]
    public void SampleMusic_And_ModernWpf_Win32Imports_MustAllResolveInShim()
    {
        var repoRoot = FindRepoRoot();
        var assembliesToScan = DiscoverTargetAssemblies(repoRoot);
        Assert.NotEmpty(assembliesToScan);

        var imports = new SortedDictionary<string, (string Dll, string Symbol)>(StringComparer.Ordinal);
        foreach (var asmPath in assembliesToScan)
        {
            foreach (var (dll, symbol) in ReadWin32MethodImports(asmPath))
            {
                var normalizedDll = Win32DllImportInterceptor.NormalizeLibraryName(dll);
                var key = $"{normalizedDll}!{symbol}";
                imports.TryAdd(key, (normalizedDll, symbol));
            }
        }

        // Also scan SampleMusic .cs sources in case netmusiconline.dll has not been built yet.
        foreach (var (dll, symbol) in ReadSampleMusicSourceDllImports(repoRoot))
        {
            var normalizedDll = Win32DllImportInterceptor.NormalizeLibraryName(dll);
            var key = $"{normalizedDll}!{symbol}";
            imports.TryAdd(key, (normalizedDll, symbol));
        }

        Assert.NotEmpty(imports);

        var shimPath = FindShimLibraryPath(repoRoot);
        Assert.True(File.Exists(shimPath), $"Expected unified libvelora at '{shimPath}'.");
        Assert.True(NativeLibrary.TryLoad(shimPath, out var shimHandle), $"Failed to load '{shimPath}'.");

        try
        {
            var tier1Covered = new List<string>();
            var tier2Covered = new List<string>();
            var missing = new List<(string Dll, string Symbol)>();

            foreach (var (key, (dll, symbol)) in imports)
            {
                if (!Win32DllImportInterceptor.IsWhitelistedDll(dll))
                {
                    missing.Add((dll, symbol));
                    continue;
                }

                if (NativeLibrary.TryGetExport(shimHandle, symbol, out _))
                {
                    if (Tier1Symbols.Contains(symbol))
                    {
                        tier1Covered.Add(key);
                    }
                    else
                    {
                        tier2Covered.Add(key);
                    }
                }
                else
                {
                    missing.Add((dll, symbol));
                }
            }

            var report = new StringBuilder();
            report.AppendLine($"Scanned assemblies ({assembliesToScan.Count}): {string.Join(", ", assembliesToScan.Select(Path.GetFileName))}");
            report.AppendLine($"Total distinct Win32 imports: {imports.Count}");
            report.AppendLine($"Tier 1 covered: {tier1Covered.Count} ({string.Join(", ", tier1Covered)})");
            report.AppendLine($"Tier 2 covered: {tier2Covered.Count} ({string.Join(", ", tier2Covered)})");
            report.AppendLine($"Missing symbols: {missing.Count}");

            if (missing.Count > 0)
            {
                report.AppendLine("Missing auto_stubs.rs entries:");
                foreach (var (dll, symbol) in missing)
                {
                    report.AppendLine($"win32_stub!({dll}, {symbol}, 0);");
                }
            }

            output.WriteLine(report.ToString());
            Assert.True(missing.Count == 0, report.ToString());
        }
        finally
        {
            NativeLibrary.Free(shimHandle);
        }
    }

    private static List<string> DiscoverTargetAssemblies(string repoRoot)
    {
        var found = new List<string>();

        var sampleOutDir = Path.Combine(repoRoot, "samples", "SampleMusic", "bin", "Debug", "net10.0");
        if (Directory.Exists(sampleOutDir))
        {
            foreach (var dll in Directory.EnumerateFiles(sampleOutDir, "*.dll"))
            {
                var name = Path.GetFileName(dll);
                if (name.StartsWith("ModernWpf", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("netmusiconline.dll", StringComparison.OrdinalIgnoreCase))
                {
                    found.Add(dll);
                }
            }
        }

        var nugetRoot = Environment.GetEnvironmentVariable("NUGET_PACKAGES");
        if (string.IsNullOrWhiteSpace(nugetRoot))
        {
            nugetRoot = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                ".nuget",
                "packages");
        }

        string[] nugetCandidates =
        [
            Path.Combine(nugetRoot, "modernwpf", "1.4.6", "lib", "net40-Client", "ModernWPF.dll"),
            Path.Combine(nugetRoot, "modernwpfui", "0.9.6", "lib", "netcoreapp3.0", "ModernWpf.dll"),
            Path.Combine(nugetRoot, "modernwpfui", "0.9.6", "lib", "netcoreapp3.0", "ModernWpf.Controls.dll"),
            Path.Combine(nugetRoot, "modernwpfui", "0.9.6", "lib", "net462", "ModernWpf.dll"),
            Path.Combine(nugetRoot, "modernwpfui", "0.9.6", "lib", "net462", "ModernWpf.Controls.dll"),
        ];

        var seenNames = new HashSet<string>(found.Select(p => Path.GetFileName(p)), StringComparer.Ordinal);
        foreach (var candidate in nugetCandidates)
        {
            if (File.Exists(candidate) && seenNames.Add(Path.GetFileName(candidate)))
            {
                found.Add(candidate);
            }
        }

        return found;
    }

    private static List<(string Dll, string Symbol)> ReadWin32MethodImports(string assemblyPath)
    {
        var results = new List<(string, string)>();
        using var fs = File.OpenRead(assemblyPath);
        using var pe = new PEReader(fs);
        if (!pe.HasMetadata)
        {
            return results;
        }

        var reader = pe.GetMetadataReader();
        foreach (var methodHandle in reader.MethodDefinitions)
        {
            var method = reader.GetMethodDefinition(methodHandle);
            var import = method.GetImport();
            if (import.Module.IsNil)
            {
                continue;
            }

            var moduleName = reader.GetString(reader.GetModuleReference(import.Module).Name);
            var funcName = reader.GetString(import.Name);
            results.Add((moduleName, funcName));
        }

        return results;
    }

    private static IEnumerable<(string Dll, string Symbol)> ReadSampleMusicSourceDllImports(string repoRoot)
    {
        var sampleDir = Path.Combine(repoRoot, "samples", "SampleMusic");
        if (!Directory.Exists(sampleDir))
        {
            yield break;
        }

        var regex = new Regex(
            @"\[DllImport\(\s*""([^""]+)""[^\]]*\)\s*\]\s*(?:public|private|internal|protected|static|extern|\s)+[^\s]+\s+([A-Za-z_][A-Za-z0-9_]*)\s*\(",
            RegexOptions.Multiline);

        foreach (var cs in Directory.EnumerateFiles(sampleDir, "*.cs", SearchOption.AllDirectories))
        {
            if (cs.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal) ||
                cs.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            {
                continue;
            }

            var text = File.ReadAllText(cs);
            foreach (Match m in regex.Matches(text))
            {
                yield return (m.Groups[1].Value, m.Groups[2].Value);
            }
        }
    }

    private static string FindShimLibraryPath(string repoRoot)
    {
        var libName = OperatingSystem.IsMacOS()
            ? "libvelora.dylib"
            : OperatingSystem.IsWindows()
                ? "velora.dll"
                : "libvelora.so";
        var local = Path.Combine(AppContext.BaseDirectory, libName);
        if (File.Exists(local))
        {
            return local;
        }

        return Path.Combine(repoRoot, "backend", "target", "debug", libName);
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Velora.slnx")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }

        throw new InvalidOperationException("Could not locate Velora.slnx from test base directory.");
    }
}
