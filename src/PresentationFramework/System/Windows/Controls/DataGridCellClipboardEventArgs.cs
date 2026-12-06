// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Controls;

public class DataGridCellClipboardEventArgs : EventArgs
{
    public DataGridCellClipboardEventArgs(object item, DataGridColumn column, object content)
    {
        Item = item;
        Column = column;
        Content = content;
    }

    public object Content { get; set; }

    public object Item { get; }

    public DataGridColumn Column { get; }
}