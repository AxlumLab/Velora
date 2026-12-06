// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Provider interface for UI that raises events

using System.Runtime.InteropServices;

namespace System.Windows.Automation.Provider;

[ComVisible(true)]
[Guid("a407b27b-0f6d-4427-9292-473c7bf93258")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
#if NO_INTERNAL_COMPILE_BUG1080665
internal interface IRawElementProviderAdviseEvents : IRawElementProviderSimple
#else
public interface IRawElementProviderAdviseEvents : IRawElementProviderSimple
#endif
{
    void AdviseEventAdded(int eventId, int[] properties);

    void AdviseEventRemoved(int eventId, int[] properties);
}