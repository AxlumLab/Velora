// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: Automation peer for Table
//

using System.Windows.Automation.Provider;
using System.Windows.Documents;
// IRawElementProviderSimple

namespace System.Windows.Automation.Peers;

public class TableAutomationPeer : TextElementAutomationPeer, IGridProvider
{
    private int _columnCount;

    private int _rowCount;

    public TableAutomationPeer(Table owner)
        : base(owner)
    {
        _rowCount = GetRowCount();
        _columnCount = GetColumnCount();
    }


    IRawElementProviderSimple IGridProvider.GetItem(int row, int column)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(row);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(row, ((IGridProvider)this).RowCount);
        ArgumentOutOfRangeException.ThrowIfNegative(column);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(column, ((IGridProvider)this).ColumnCount);

        var currentRow = 0;

        var table = (Table)Owner;
        foreach (var group in table.RowGroups)
            if (currentRow + group.Rows.Count < row)
                currentRow += group.Rows.Count;
            else
                foreach (var tableRow in group.Rows)
                    if (currentRow == row)
                    {
                        foreach (var cell in tableRow.Cells)
                            if (cell.ColumnIndex <= column && cell.ColumnIndex + cell.ColumnSpan > column)
                                return ProviderFromPeer(CreatePeerForElement(cell));

                        // check spanned cells
                        foreach (var cell in tableRow.SpannedCells)
                            if (cell.ColumnIndex <= column && cell.ColumnIndex + cell.ColumnSpan > column)
                                return ProviderFromPeer(CreatePeerForElement(cell));
                    }
                    else
                    {
                        currentRow++;
                    }

        return null;
    }

    int IGridProvider.RowCount => _rowCount;

    int IGridProvider.ColumnCount => _columnCount;

    public override object GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.Grid) return this;

        return base.GetPattern(patternInterface);
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Table;
    }

    protected override string GetClassNameCore()
    {
        return "Table";
    }

    protected override bool IsControlElementCore()
    {
        // We only want this peer to show up in the Control view if it is visible
        // For compat we allow falling back to legacy behavior (returning true always)
        // based on AppContext flags, IncludeInvisibleElementsInControlView evaluates them.
        return IncludeInvisibleElementsInControlView || IsTextViewVisible == true;
    }

    internal void OnStructureInvalidated()
    {
        var rowCount = GetRowCount();
        if (rowCount != _rowCount)
        {
            RaisePropertyChangedEvent(GridPatternIdentifiers.RowCountProperty, _rowCount, rowCount);
            _rowCount = rowCount;
        }

        var columnCount = GetColumnCount();
        if (columnCount != _columnCount)
        {
            RaisePropertyChangedEvent(GridPatternIdentifiers.ColumnCountProperty, _columnCount, columnCount);
            _columnCount = columnCount;
        }
    }

    private int GetRowCount()
    {
        var rows = 0;
        foreach (var group in ((Table)Owner).RowGroups) rows += group.Rows.Count;
        return rows;
    }

    private int GetColumnCount()
    {
        return ((Table)Owner).ColumnCount;
    }
}