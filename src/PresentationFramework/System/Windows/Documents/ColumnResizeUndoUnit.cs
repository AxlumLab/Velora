// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Undo unit for resizing columns
//

using MS.Internal.Documents;

namespace System.Windows.Documents;

internal class ColumnResizeUndoUnit : ParentUndoUnit
{
    private readonly int _columnIndex;
    private readonly double[] _columnWidths;
    private readonly int _cpTable;
    private readonly double _resizeAmount;


    private readonly TextContainer _textContainer;

    internal ColumnResizeUndoUnit(TextPointer textPointerTable, int columnIndex, double[] columnWidths,
        double resizeAmount) : base("ColumnResize")

    {
        _textContainer = textPointerTable.TextContainer;
        _cpTable = _textContainer.Start.GetOffsetToPosition(textPointerTable);
        _columnWidths = columnWidths;
        _columnIndex = columnIndex;
        _resizeAmount = resizeAmount;
    }


    public override void Do()
    {
        UndoManager undoManager;
        IParentUndoUnit redo;
        TextPointer textPointerTable;
        Table table;

        undoManager = TopContainer as UndoManager;
        redo = null;

        textPointerTable = new TextPointer(_textContainer.Start, _cpTable, LogicalDirection.Forward);
        table = (Table)textPointerTable.Parent;

        _columnWidths[_columnIndex] -= _resizeAmount;
        if (_columnIndex < table.ColumnCount - 1) _columnWidths[_columnIndex + 1] += _resizeAmount;

        if (undoManager != null && undoManager.IsEnabled)
        {
            redo = new ColumnResizeUndoUnit(textPointerTable, _columnIndex, _columnWidths, -_resizeAmount);
            undoManager.Open(redo);
        }

        TextRangeEditTables.EnsureTableColumnsAreFixedSize(table, _columnWidths);

        if (redo != null) undoManager.Close(redo, UndoCloseAction.Commit);
    }
}