// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Controls;

public class DataGridColumnReorderingEventArgs : DataGridColumnEventArgs
{
    public DataGridColumnReorderingEventArgs(DataGridColumn dataGridColumn)
        : base(dataGridColumn)
    {
    }


    public bool Cancel { get; set; }

    public Control DropLocationIndicator { get; set; }

    public Control DragIndicator { get; set; }
}