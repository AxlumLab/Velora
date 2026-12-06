// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Reflection;

namespace System.Xaml.MS.Impl;

[DebuggerDisplay("{ClrNamespace} {Assembly.FullName}")]
internal readonly struct AssemblyNamespacePair
{
    private readonly WeakReference<Assembly> _assembly;

    public AssemblyNamespacePair(Assembly asm, string clrNamespace)
    {
        _assembly = new WeakReference<Assembly>(asm);
        ClrNamespace = clrNamespace;
    }

    public Assembly? Assembly => _assembly.TryGetTarget(out var assembly) ? assembly : null;

    public string ClrNamespace { get; }
}