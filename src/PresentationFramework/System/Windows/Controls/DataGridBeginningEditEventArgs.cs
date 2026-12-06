// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Controls;

public class DataGridBeginningEditEventArgs : EventArgs
{
    public DataGridBeginningEditEventArgs(DataGridColumn column, DataGridRow row, RoutedEventArgs editingEventArgs)
    {
        Column = column;
        Row = row;
        EditingEventArgs = editingEventArgs;
    }

    public bool Cancel { get; set; }

    public DataGridColumn Column { get; }

    public DataGridRow Row { get; }

    public RoutedEventArgs EditingEventArgs { get; }
}