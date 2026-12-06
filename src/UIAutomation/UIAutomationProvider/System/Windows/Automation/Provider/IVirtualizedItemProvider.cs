// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Virtualized Item pattern provider interface

using System.Runtime.InteropServices;

namespace System.Windows.Automation.Provider;

[ComVisible(true)]
[Guid("cb98b665-2d35-4fac-ad35-f3c60d0c0b8b")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
#if NO_INTERNAL_COMPILE_BUG1080665
internal interface IVirtualizedItemProvider
#else
public interface IVirtualizedItemProvider
#endif
{
    void Realize();
}