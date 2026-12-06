// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Scroll pattern provider interface

using System.Runtime.InteropServices;

namespace System.Windows.Automation.Provider;

[ComVisible(true)]
[Guid("b38b8077-1fc3-42a5-8cae-d40c2215055a")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
#if NO_INTERNAL_COMPILE_BUG1080665
internal interface IScrollProvider
#else
public interface IScrollProvider
#endif
{
    void Scroll(ScrollAmount horizontalAmount, ScrollAmount verticalAmount);

    void SetScrollPercent(double horizontalPercent, double verticalPercent);

    double HorizontalScrollPercent { get; }

    double VerticalScrollPercent { get; }

    double HorizontalViewSize { get; }

    double VerticalViewSize { get; }

    bool HorizontallyScrollable
    {
        [return: MarshalAs(UnmanagedType.Bool)] // Without this, only lower SHORT of BOOL*pRetVal param is updated.
        get;
    }

    bool VerticallyScrollable
    {
        [return: MarshalAs(UnmanagedType.Bool)] // Without this, only lower SHORT of BOOL*pRetVal param is updated.
        get;
    }
}