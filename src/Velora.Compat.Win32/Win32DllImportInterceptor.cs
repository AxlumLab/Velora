using System.Collections.Frozen;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Loader;

namespace Velora.Compat.Win32;

public static class Win32DllImportInterceptor
{
    private const string ShimLibraryName = "velora";

    private static readonly FrozenSet<string> Win32DllWhitelist = FrozenSet.ToFrozenSet(
    [
        "user32",
        "dwmapi",
        "uxtheme",
        "gdi32",
        "kernel32",
        "ntdll",
        "shcore",
        "shell32",
        "ole32",
        "advapi32",
        "imm32",
        "comctl32",
        "winmm",
        "propsys",
        "version",
        "oleaut32",
        "mono-2.0-bdwgc"
    ], StringComparer.OrdinalIgnoreCase);

    private static int _installed;
    private static nint _cachedShimHandle;

#pragma warning disable CA2255 // Intentional library bootstrap so third-party WPF assemblies resolve Win32 P/Invokes automatically.
    [ModuleInitializer]
    internal static void AutoInstall() => Install();
#pragma warning restore CA2255

    public static void Install()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        if (Interlocked.CompareExchange(ref _installed, 1, 0) == 0)
        {
            AssemblyLoadContext.Default.ResolvingUnmanagedDll += ResolveWin32Dll;
        }
    }

    public static bool IsWhitelistedDll(string libraryName)
    {
        var normalized = NormalizeLibraryName(libraryName);
        if (string.IsNullOrEmpty(normalized))
        {
            return false;
        }

        return Win32DllWhitelist.Contains(normalized) ||
               normalized.StartsWith("api-ms-win-core-", StringComparison.OrdinalIgnoreCase);
    }

    public static string NormalizeLibraryName(string libraryName)
    {
        if (string.IsNullOrWhiteSpace(libraryName))
        {
            return string.Empty;
        }

        var fileName = Path.GetFileName(libraryName.Replace('\\', '/').Trim());
        if (fileName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
        {
            fileName = fileName[..^4];
        }

        return fileName.ToLowerInvariant();
    }

    private static nint ResolveWin32Dll(Assembly requestingAssembly, string unmanagedDllName)
    {
        if (!IsWhitelistedDll(unmanagedDllName))
        {
            return nint.Zero;
        }

        var existing = Volatile.Read(ref _cachedShimHandle);
        if (existing != nint.Zero)
        {
            return existing;
        }

        if (NativeLibrary.TryLoad(ShimLibraryName, typeof(Win32DllImportInterceptor).Assembly, null, out var handle) ||
            NativeLibrary.TryLoad(ShimLibraryName, requestingAssembly, null, out handle) ||
            TryLoadFromBaseDirectory(out handle))
        {
            Volatile.Write(ref _cachedShimHandle, handle);
            return handle;
        }

        return nint.Zero;
    }

    private static bool TryLoadFromBaseDirectory(out nint handle)
    {
        var fileName = OperatingSystem.IsMacOS()
            ? "libvelora.dylib"
            : OperatingSystem.IsWindows()
                ? "velora.dll"
                : "libvelora.so";
        var candidate = Path.Combine(AppContext.BaseDirectory, fileName);
        if (File.Exists(candidate) && NativeLibrary.TryLoad(candidate, out handle))
        {
            return true;
        }

        handle = nint.Zero;
        return false;
    }
}
