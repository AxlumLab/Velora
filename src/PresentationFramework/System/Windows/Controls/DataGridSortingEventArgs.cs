// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Controls;

public class DataGridSortingEventArgs : DataGridColumnEventArgs
{
    public DataGridSortingEventArgs(DataGridColumn column)
        : base(column)
    {
    }

    public bool Handled { get; set; }
}