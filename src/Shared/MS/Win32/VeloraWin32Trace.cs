// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#if WPF_XPLAT

using System;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

namespace MS.Win32;

internal static class VeloraWin32Trace
{
    private static readonly bool s_enabled = string.Equals(
        Environment.GetEnvironmentVariable("VELORA_TRACE_WIN32"),
        "1",
        StringComparison.Ordinal);

    private static readonly ConcurrentDictionary<string, byte> s_seen = new(StringComparer.Ordinal);

    internal static void LogUnimplemented(string apiName)
    {
        if (VeloraStubTrace.Enabled)
        {
            VeloraStubTrace.WarnOnce(apiName);
            return;
        }
        if (s_enabled && s_seen.TryAdd(apiName, 0)) Console.Error.WriteLine($"[velora:win32-stub] {apiName}");
    }
}

internal static class VeloraStubTrace
{
    internal static readonly bool Enabled = string.Equals(
        Environment.GetEnvironmentVariable("VELORA_TRACE_STUBS"), "1", StringComparison.Ordinal);

    // The set is only allocated when tracing is enabled and a stub is reached.
    private static class Sites
    {
        internal static readonly ConcurrentDictionary<string, byte> Seen = new(StringComparer.Ordinal);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void WarnOnce(string site)
    {
        if (Enabled && Sites.Seen.TryAdd(site, 0))
            Console.Error.WriteLine($"[velora:stub] {site}");
    }
}

#endif
