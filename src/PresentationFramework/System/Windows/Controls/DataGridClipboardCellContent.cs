// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Controls;

public struct DataGridClipboardCellContent
{
    public DataGridClipboardCellContent(object item, DataGridColumn column, object content)
    {
        Item = item;
        Column = column;
        Content = content;
    }

    public object Item { get; }

    public DataGridColumn Column { get; }

    public object Content { get; }

    public override bool Equals(object data)
    {
        DataGridClipboardCellContent clipboardCellContent;
        if (data is DataGridClipboardCellContent)
        {
            clipboardCellContent = (DataGridClipboardCellContent)data;

            return
                Column == clipboardCellContent.Column &&
                Content == clipboardCellContent.Content &&
                Item == clipboardCellContent.Item;
        }

        return false;
    }

    public override int GetHashCode()
    {
        return (Column == null ? 0 : Column.GetHashCode()) ^
               (Content == null ? 0 : Content.GetHashCode()) ^
               (Item == null ? 0 : Item.GetHashCode());
    }

    public static bool operator ==(
        DataGridClipboardCellContent clipboardCellContent1,
        DataGridClipboardCellContent clipboardCellContent2)
    {
        return
            clipboardCellContent1.Column == clipboardCellContent2.Column &&
            clipboardCellContent1.Content == clipboardCellContent2.Content &&
            clipboardCellContent1.Item == clipboardCellContent2.Item;
    }

    public static bool operator !=(
        DataGridClipboardCellContent clipboardCellContent1,
        DataGridClipboardCellContent clipboardCellContent2)
    {
        return
            clipboardCellContent1.Column != clipboardCellContent2.Column ||
            clipboardCellContent1.Content != clipboardCellContent2.Content ||
            clipboardCellContent1.Item != clipboardCellContent2.Item;
    }
}