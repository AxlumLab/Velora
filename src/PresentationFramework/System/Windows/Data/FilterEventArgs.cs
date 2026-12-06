// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Filter event arguments
//
// Specs:       CollectionViewSource.mht
//

namespace System.Windows.Data;

public class FilterEventArgs : EventArgs
{
    internal FilterEventArgs(object item)
    {
        Item = item;
        Accepted = true;
    }


    public object Item { get; }

    public bool Accepted { get; set; }
}

public delegate void FilterEventHandler(object sender, FilterEventArgs e);