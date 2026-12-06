// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Text;

namespace System.Windows.Controls;

public class DataGridRowClipboardEventArgs : EventArgs
{
    private List<DataGridClipboardCellContent> _clipboardRowContent;

    public DataGridRowClipboardEventArgs(object item, int startColumnDisplayIndex, int endColumnDisplayIndex,
        bool isColumnHeadersRow)
    {
        Item = item;
        StartColumnDisplayIndex = startColumnDisplayIndex;
        EndColumnDisplayIndex = endColumnDisplayIndex;
        IsColumnHeadersRow = isColumnHeadersRow;
    }

    internal DataGridRowClipboardEventArgs(object item, int startColumnDisplayIndex, int endColumnDisplayIndex,
        bool isColumnHeadersRow, int rowIndexHint) :
        this(item, startColumnDisplayIndex, endColumnDisplayIndex, isColumnHeadersRow)
    {
        RowIndexHint = rowIndexHint;
    }

    public object Item { get; }

    public List<DataGridClipboardCellContent> ClipboardRowContent
    {
        get
        {
            _clipboardRowContent ??= new List<DataGridClipboardCellContent>();

            return _clipboardRowContent;
        }
    }

    public int StartColumnDisplayIndex { get; }

    public int EndColumnDisplayIndex { get; }

    public bool IsColumnHeadersRow { get; }

    internal int RowIndexHint { get; } = -1;

    public string FormatClipboardCellValues(string format)
    {
        StringBuilder sb = new();
        var count = ClipboardRowContent.Count;
        for (var i = 0; i < count; i++)
            DataGridClipboardHelper.FormatCell(ClipboardRowContent[i].Content, i == 0 /* firstCell */,
                i == count - 1 /* lastCell */, sb, format);

        return sb.ToString();
    }
}