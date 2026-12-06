// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Provider interface that allows for overriding HWND-based UI

using System.Runtime.InteropServices;

namespace System.Windows.Automation.Provider;

[ComVisible(true)]
[Guid("1d5df27c-8947-4425-b8d9-79787bb460b8")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
#if NO_INTERNAL_COMPILE_BUG1080665
internal interface IRawElementProviderHwndOverride : IRawElementProviderSimple
#else
public interface IRawElementProviderHwndOverride : IRawElementProviderSimple
#endif
{
    IRawElementProviderSimple GetOverrideProviderForHwnd(IntPtr hwnd);
}