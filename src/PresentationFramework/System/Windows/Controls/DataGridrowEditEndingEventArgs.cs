// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Controls;

public class DataGridRowEditEndingEventArgs : EventArgs
{
    public DataGridRowEditEndingEventArgs(DataGridRow row, DataGridEditAction editAction)
    {
        Row = row;
        EditAction = editAction;
    }

    public bool Cancel { get; set; }

    public DataGridRow Row { get; }

    public DataGridEditAction EditAction { get; }
}