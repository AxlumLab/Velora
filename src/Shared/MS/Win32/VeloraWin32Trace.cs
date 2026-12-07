// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#if WPF_XPLAT

using System;
using System.Collections.Concurrent;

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
        if (s_enabled && s_seen.TryAdd(apiName, 0)) Console.Error.WriteLine($"[velora:win32-stub] {apiName}");
    }
}

#endif