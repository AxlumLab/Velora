// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Reflection;
using System.Reflection.Metadata;
using System.Runtime.CompilerServices;

namespace MS.Internal;

internal static class ReflectionUtils
{
#if !NETFX
    internal static ReadOnlySpan<char> GetAssemblyPartialName(Assembly assembly)
#else
    internal static string GetAssemblyPartialName(Assembly assembly)
#endif
    {
#if !NETFX
        ArgumentNullException.ThrowIfNull(assembly);
        // We know that the input is trusted (it will be properly escaped, with ", " between tokens etc.)
        // So we can allow ourselves to do a little trick, where we just find the first separator
        // You cannot load an assembly (or define) where name is empty, it needs to be at least 1 character
        // But we will keep this for consistency of the previous function, maybe I've missed a class
        ReadOnlySpan<char> fullName = assembly.FullName;
        if (fullName.IsEmpty)
            return [];

        var nameSlice = fullName;
        // Skip any escaped commas in the name if present
        var escapedComma = fullName.LastIndexOf("\\,", StringComparison.Ordinal);
        if (escapedComma != -1)
            nameSlice = nameSlice[(escapedComma + 2)..];

        // Find the real ending of the name section
        var commaIndex = nameSlice.IndexOf(',');
        if (commaIndex != -1)
            fullName = fullName[..(fullName.Length - nameSlice.Length + commaIndex)];

        // Check if we need to unescape, this is very rare case so we can just do it the dirty way
        if (escapedComma != -1 || fullName.Contains('\\'))
            UnescapeDirty(ref fullName);

        // Since having "," or "=" in the assembly name is very rare, we don't want to inline
        // and we will fallback to the runtime implementation to handle such case for us
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void UnescapeDirty(ref ReadOnlySpan<char> dirtyName)
        {
            dirtyName = !AssemblyNameInfo.TryParse(dirtyName, out var result) ? [] : result.Name;
        }

        return fullName;
#else
        AssemblyName name = new(assembly.FullName);
        return name.Name ?? string.Empty;
#endif
    }

#if !NETFX
    internal static void GetAssemblyVersionPlusToken(Assembly assembly, out ReadOnlySpan<char> assemblyVersion,
        out ReadOnlySpan<char> assemblyToken)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        ReadOnlySpan<char> assemblyName = assembly.FullName;

        assemblyVersion = [];
        assemblyToken = [];

        // Parse Version section
        var versionIndex = assemblyName.IndexOf(Version);
        if (versionIndex != -1)
        {
            var tokenEnding = assemblyName[(versionIndex + 1)..].IndexOf(',') + 1;
            var tokenLength = tokenEnding == 0 ? assemblyName[versionIndex..].Length : tokenEnding;

            assemblyVersion = assemblyName.Slice(versionIndex + Version.Length, tokenLength - Version.Length);
        }

        // Parse PublicKeyToken section
        var tokenIndex = assemblyName.IndexOf(PublicKeyToken);
        if (tokenIndex != -1)
        {
            var tokenEnding = assemblyName[(tokenIndex + 1)..].IndexOf(',') + 1;
            var tokenLength = tokenEnding == 0 ? assemblyName[tokenIndex..].Length : tokenEnding;

            // PublicKeyToken is always 8 bytes (16 chars in HEX), in other cases it is gonna be "null",
            // however it is simply faster to match it via Length as original parser does it than anything else
            assemblyToken = assemblyName.Slice(tokenIndex + PublicKeyToken.Length, tokenLength - PublicKeyToken.Length);
            if (assemblyToken.Length != 16)
                assemblyToken = [];
        }
    }
#endif
#if !NETFX
    private const string Version = ", Version=";
    private const string PublicKeyToken = ", PublicKeyToken=";

    internal static string GetFullAssemblyNameFromPartialName(Assembly assembly, string partialName)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        var fullName = assembly.FullName;
        ArgumentNullException.ThrowIfNull(fullName, nameof(Assembly.FullName));

        AssemblyName name = new(fullName) { Name = partialName };
        return name.FullName;
    }
#endif
}