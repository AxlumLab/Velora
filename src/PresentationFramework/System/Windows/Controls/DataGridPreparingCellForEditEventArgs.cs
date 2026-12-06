// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Controls;

public class DataGridPreparingCellForEditEventArgs : EventArgs
{
    public DataGridPreparingCellForEditEventArgs(DataGridColumn column, DataGridRow row,
        RoutedEventArgs editingEventArgs, FrameworkElement editingElement)
    {
        Column = column;
        Row = row;
        EditingEventArgs = editingEventArgs;
        EditingElement = editingElement;
    }

    public DataGridColumn Column { get; }

    public DataGridRow Row { get; }

    public RoutedEventArgs EditingEventArgs { get; }

    public FrameworkElement EditingElement { get; }
}