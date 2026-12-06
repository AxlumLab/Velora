// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: Interface implemented by AvalonAdapter in WinFormsIntegration to provide KeyboardNavigation 
//              with information to determine how to process a Keytab coming from ElementHost.
//

namespace System.Windows.Input;

internal interface IAvalonAdapter
{
    bool OnNoMoreTabStops(TraversalRequest request, ref bool ShouldCycle);
}

internal class AvalonAdapterImpl : IAvalonAdapter
{
    bool IAvalonAdapter.OnNoMoreTabStops(TraversalRequest request, ref bool ShouldCycle)
    {
        return false;
    }
}