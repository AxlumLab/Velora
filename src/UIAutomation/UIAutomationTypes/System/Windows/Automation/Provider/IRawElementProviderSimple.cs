// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Basic Provider-side interface for 1-level UI

using System.Runtime.InteropServices;

namespace System.Windows.Automation.Provider;

[Flags]
#if NO_INTERNAL_COMPILE_BUG1080665
internal enum ProviderOptions
#else
public enum ProviderOptions
#endif
{
    ClientSideProvider = 0x0001,
    ServerSideProvider = 0x0002,
    NonClientAreaProvider = 0x0004,
    OverrideProvider = 0x0008,

    ProviderOwnsSetFocus = 0x0010,

    UseComThreading = 0x0020
}

[ComVisible(true)]
[Guid("d6dd68d1-86fd-4332-8666-9abedea2d24c")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
#if NO_INTERNAL_COMPILE_BUG1080665
internal interface IRawElementProviderSimple
#else
public interface IRawElementProviderSimple
#endif
{
    ProviderOptions ProviderOptions { get; }

    [return: MarshalAs(UnmanagedType.IUnknown)]
    object GetPatternProvider(int patternId);

    object GetPropertyValue(int propertyId);

    // Should we try and remove this, or move it to root?
    // Only native impl roots need to return something for this,
    // proxies always return null (cause we already know their HWNDs)
    // If proxies create themselves when handling winvents events, then they
    // also need to implement this so we can determine the HWND. Still only
    // lives on a root, however.
    IRawElementProviderSimple HostRawElementProvider { get; }
}