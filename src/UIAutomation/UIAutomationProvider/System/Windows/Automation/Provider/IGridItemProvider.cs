// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Grid Item pattern provider interface

using System.Runtime.InteropServices;

namespace System.Windows.Automation.Provider;

[ComVisible(true)]
[Guid("d02541f1-fb81-4d64-ae32-f520f8a6dbd1")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
#if NO_INTERNAL_COMPILE_BUG1080665
internal interface IGridItemProvider
#else
public interface IGridItemProvider
#endif
{
    int Row { get; }

    int Column { get; }

    int RowSpan { get; }

    int ColumnSpan { get; }

    IRawElementProviderSimple ContainingGrid { get; }
}