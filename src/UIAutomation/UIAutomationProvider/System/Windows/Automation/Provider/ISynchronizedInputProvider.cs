// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: SynchronizedInput control pattern provider interface

using System.Runtime.InteropServices;

namespace System.Windows.Automation.Provider;

[ComVisible(true)]
[Guid("29db1a06-02ce-4cf7-9b42-565d4fab20ee")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
#if NO_INTERNAL_COMPILE_BUG1080665
internal interface ISynchronizedInputProvider
#else
public interface ISynchronizedInputProvider
#endif
{
    void StartListening(SynchronizedInputType inputType);
    void Cancel();
}