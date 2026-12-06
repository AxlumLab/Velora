// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Value pattern provider interface

using System.Runtime.InteropServices;

namespace System.Windows.Automation.Provider;

[ComVisible(true)]
[Guid("c7935180-6fb3-4201-b174-7df73adbf64a")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
#if NO_INTERNAL_COMPILE_BUG1080665
internal interface IValueProvider
#else
public interface IValueProvider
#endif
{
    void SetValue([MarshalAs(UnmanagedType.LPWStr)] string value);

    string Value { get; }

    bool IsReadOnly
    {
        [return: MarshalAs(UnmanagedType.Bool)] // Without this, only lower SHORT of BOOL*pRetVal param is updated.
        get;
    }
}