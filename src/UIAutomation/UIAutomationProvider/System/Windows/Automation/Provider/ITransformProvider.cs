// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Transform pattern provider interface

using System.Runtime.InteropServices;

namespace System.Windows.Automation.Provider;

[ComVisible(true)]
[Guid("6829ddc4-4f91-4ffa-b86f-bd3e2987cb4c")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
#if NO_INTERNAL_COMPILE_BUG1080665
internal interface ITransformProvider
#else
public interface ITransformProvider
#endif
{
    void Move(double x, double y);

    void Resize(double width, double height);

    void Rotate(double degrees);

    bool CanMove
    {
        [return: MarshalAs(UnmanagedType.Bool)] // Without this, only lower SHORT of BOOL*pRetVal param is updated.
        get;
    }

    bool CanResize
    {
        [return: MarshalAs(UnmanagedType.Bool)] // Without this, only lower SHORT of BOOL*pRetVal param is updated.
        get;
    }

    bool CanRotate
    {
        [return: MarshalAs(UnmanagedType.Bool)] // Without this, only lower SHORT of BOOL*pRetVal param is updated.
        get;
    }
}