// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description: Manages Text Services Compartment.
//
//

using MS.Win32;

namespace System.Windows.Input;

internal class TextServicesCompartmentEventSink : UnsafeNativeMethods.ITfCompartmentEventSink
{
    private readonly InputMethod _inputmethod;

    internal TextServicesCompartmentEventSink(InputMethod inputmethod)
    {
        _inputmethod = inputmethod;
    }


    public void OnChange(ref Guid rguid)
    {
        _inputmethod.OnChange(ref rguid);
    }
}