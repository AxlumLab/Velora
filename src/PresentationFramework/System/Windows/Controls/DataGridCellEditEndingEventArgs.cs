// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Controls;

public class DataGridCellEditEndingEventArgs : EventArgs
{
    public DataGridCellEditEndingEventArgs(DataGridColumn column, DataGridRow row, FrameworkElement editingElement,
        DataGridEditAction editAction)
    {
        Column = column;
        Row = row;
        EditingElement = editingElement;
        EditAction = editAction;
    }

    public bool Cancel { get; set; }

    public DataGridColumn Column { get; }

    public DataGridRow Row { get; }

    public FrameworkElement EditingElement { get; }

    public DataGridEditAction EditAction { get; }
}