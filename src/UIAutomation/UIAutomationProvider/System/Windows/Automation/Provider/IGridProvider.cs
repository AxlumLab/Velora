// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Grid pattern provider interface

using System.Runtime.InteropServices;

namespace System.Windows.Automation.Provider;

[ComVisible(true)]
[Guid("b17d6187-0907-464b-a168-0ef17a1572b1")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
#if NO_INTERNAL_COMPILE_BUG1080665
internal interface IGridProvider
#else
public interface IGridProvider
#endif
{
    IRawElementProviderSimple GetItem(int row, int column);

    int RowCount { get; }

    int ColumnCount { get; }
}