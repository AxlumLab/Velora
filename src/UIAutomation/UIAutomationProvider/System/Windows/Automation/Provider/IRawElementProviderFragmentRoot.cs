// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Root provider interface for n-level UI

using System.Runtime.InteropServices;

namespace System.Windows.Automation.Provider;

[ComVisible(true)]
[Guid("620ce2a5-ab8f-40a9-86cb-de3c75599b58")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
#if NO_INTERNAL_COMPILE_BUG1080665
internal interface IRawElementProviderFragmentRoot : IRawElementProviderFragment
#else
public interface IRawElementProviderFragmentRoot : IRawElementProviderFragment
#endif
{
    // Should we use Point now that it's available? Physical vs logical pixels?
    IRawElementProviderFragment ElementProviderFromPoint(double x, double y);

    IRawElementProviderFragment GetFocus();
}