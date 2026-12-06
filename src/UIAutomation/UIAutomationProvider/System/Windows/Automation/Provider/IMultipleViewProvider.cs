// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Multiple View pattern provider interface

using System.Runtime.InteropServices;

namespace System.Windows.Automation.Provider;

[ComVisible(true)]
[Guid("6278cab1-b556-4a1a-b4e0-418acc523201")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
#if NO_INTERNAL_COMPILE_BUG1080665
internal interface IMultipleViewProvider
#else
public interface IMultipleViewProvider
#endif
{
    string GetViewName(int viewId);

    void SetCurrentView(int viewId);

    int CurrentView { get; }

    int[] GetSupportedViews();
}