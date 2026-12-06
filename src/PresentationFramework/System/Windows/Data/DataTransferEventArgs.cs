// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: DataTransfer event arguments
//
// Specs:       UIBinding.mht
//

namespace System.Windows.Data;

public class DataTransferEventArgs : RoutedEventArgs
{
    internal DataTransferEventArgs(DependencyObject targetObject, DependencyProperty dp)
    {
        TargetObject = targetObject;
        Property = dp;
    }


    public DependencyObject TargetObject { get; }

    public DependencyProperty Property { get; }


    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (EventHandler<DataTransferEventArgs>)genericHandler;

        handler(genericTarget, this);
    }
}