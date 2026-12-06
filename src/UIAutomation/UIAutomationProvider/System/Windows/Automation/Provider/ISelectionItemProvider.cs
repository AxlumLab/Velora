// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Selection Item pattern provider interface

using System.Runtime.InteropServices;

namespace System.Windows.Automation.Provider;

[ComVisible(true)]
[Guid("2acad808-b2d4-452d-a407-91ff1ad167b2")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
#if NO_INTERNAL_COMPILE_BUG1080665
internal interface ISelectionItemProvider
#else
public interface ISelectionItemProvider
#endif
{
    void Select();

    void AddToSelection();

    void RemoveFromSelection();

    bool IsSelected
    {
        [return: MarshalAs(UnmanagedType.Bool)] // Without this, only lower SHORT of BOOL*pRetVal param is updated.
        get;
    }

    IRawElementProviderSimple SelectionContainer { get; }
}