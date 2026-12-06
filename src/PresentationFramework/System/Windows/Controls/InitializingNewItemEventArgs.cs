// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Controls;

public class InitializingNewItemEventArgs : EventArgs
{
    public InitializingNewItemEventArgs(object newItem)
    {
        NewItem = newItem;
    }

    public object NewItem { get; }
}