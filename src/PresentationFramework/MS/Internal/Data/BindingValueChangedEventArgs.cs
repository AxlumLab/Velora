// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: BindingValueChanged event arguments
//
// Specs:       UIBinding.mht
//

namespace MS.Internal.Data;

internal class BindingValueChangedEventArgs : EventArgs
{
    internal BindingValueChangedEventArgs(object oldValue, object newValue)
    {
        OldValue = oldValue;
        NewValue = newValue;
    }


    public object OldValue { get; }

    public object NewValue { get; }
}