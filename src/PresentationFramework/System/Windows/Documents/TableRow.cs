// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Table row implementation
//
//              See spec at WPP TableOM.doc
//

using System.ComponentModel;
using System.Windows.Markup;
using MS.Internal.Documents;
using MS.Internal.PtsTable;

namespace System.Windows.Documents;

[ContentProperty("Cells")]
public class TableRow : TextElement, IAddChild, IIndexedChild<TableRowGroup>, IAcceptInsertion
{
    private Flags _flags; //  flags reflecting various aspects of row's state

    private int _parentIndex; //  row's index in parent's children collection
    private TableCell[] _spannedCells; //  row spanned cell storage


    public TableRow()
    {
        PrivateInitialize();
    }


    internal TableRowGroup RowGroup => Parent as TableRowGroup;

    internal Table Table => RowGroup?.Table;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public TableCellCollection Cells { get; private set; }

    internal int Index
    {
        get => _parentIndex;
        set
        {
            Debug.Assert(value >= -1 && _parentIndex != value);
            _parentIndex = value;
        }
    }

    internal int InsertionIndex { get; set; }

    internal TableCell[] SpannedCells => _spannedCells;

    internal int ColumnCount { get; private set; }

    internal bool HasForeignCells => CheckFlags(Flags.HasForeignCells);

    internal bool HasRealCells => CheckFlags(Flags.HasRealCells);

    internal int FormatCellCount { get; private set; }

    internal override bool IsIMEStructuralElement => true;

    int IAcceptInsertion.InsertionIndex
    {
        get => InsertionIndex;
        set => InsertionIndex = value;
    }


    void IAddChild.AddChild(object value)
    {
        ArgumentNullException.ThrowIfNull(value);

        if (value is TableCell cell)
        {
            Cells.Add(cell);
            return;
        }

        throw new ArgumentException(SR.Format(SR.UnexpectedParameterType, value.GetType(), typeof(TableCell)),
            nameof(value));
    }

    void IAddChild.AddText(string text)
    {
        XamlSerializerUtil.ThrowIfNonWhiteSpaceInAddText(text, this);
    }


    void IIndexedChild<TableRowGroup>.OnEnterParentTree()
    {
        OnEnterParentTree();
    }

    void IIndexedChild<TableRowGroup>.OnExitParentTree()
    {
        OnExitParentTree();
    }

    void IIndexedChild<TableRowGroup>.OnAfterExitParentTree(TableRowGroup parent)
    {
        OnAfterExitParentTree(parent);
    }

    int IIndexedChild<TableRowGroup>.Index
    {
        get => Index;
        set => Index = value;
    }


    internal override void OnNewParent(DependencyObject newParent)
    {
        var oldParent = Parent;

        if (newParent is not null and not TableRowGroup)
            throw new InvalidOperationException(
                SR.Format(SR.TableInvalidParentNodeType, newParent.GetType().ToString()));

        if (oldParent != null) ((TableRowGroup)oldParent).Rows.InternalRemove(this);

        base.OnNewParent(newParent);

        if (newParent != null) ((TableRowGroup)newParent).Rows.InternalAdd(this);
    }

    internal void OnEnterParentTree()
    {
        Table?.OnStructureChanged();
    }

    internal void OnExitParentTree()
    {
    }


    internal void OnAfterExitParentTree(TableRowGroup rowGroup)
    {
        if (rowGroup.Table != null) Table.OnStructureChanged();
    }

    internal void ValidateStructure(RowSpanVector rowSpanVector)
    {
        Debug.Assert(rowSpanVector != null);

        SetFlags(!rowSpanVector.Empty(), Flags.HasForeignCells);
        SetFlags(false, Flags.HasRealCells);

        FormatCellCount = 0;
        ColumnCount = 0;


        rowSpanVector.GetFirstAvailableRange(out var firstAvailableIndex, out var firstOccupiedIndex);
        for (var i = 0; i < Cells.Count; ++i)
        {
            var cell = Cells[i];

            // Get cloumn span and row span. Row span is limited to the number of rows in the row group.
            // Since we do not know the number of columns in the table at this point, column span is limited only
            // by internal constants
            var columnSpan = cell.ColumnSpan;
            var rowSpan = cell.RowSpan;

            while (firstAvailableIndex + columnSpan > firstOccupiedIndex)
                rowSpanVector.GetNextAvailableRange(out firstAvailableIndex, out firstOccupiedIndex);

            Debug.Assert(i <= firstAvailableIndex);

            cell.ValidateStructure(firstAvailableIndex);

            if (rowSpan > 1)
                rowSpanVector.Register(cell);
            else
                FormatCellCount++;

            firstAvailableIndex += columnSpan;
        }

        ColumnCount = firstAvailableIndex;

        rowSpanVector.GetSpanCells(out _spannedCells, out var isLastRowOfAnySpan);
        Debug.Assert(_spannedCells != null);

        if (FormatCellCount > 0 ||
            isLastRowOfAnySpan)
            SetFlags(true, Flags.HasRealCells);

        FormatCellCount += _spannedCells.Length;

        Debug.Assert(Cells.Count <= FormatCellCount);
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeCells()
    {
        return Cells.Count > 0;
    }


    private void PrivateInitialize()
    {
        Cells = new TableCellCollection(this);
        _parentIndex = -1;
        InsertionIndex = -1;
    }

    private void SetFlags(bool value, Flags flags)
    {
        _flags = value ? _flags | flags : _flags & ~flags;
    }

    private bool CheckFlags(Flags flags)
    {
        return (_flags & flags) == flags;
    }


    [Flags]
    private enum Flags
    {
        //
        //  state flags
        //
        HasForeignCells = 0x00000010, //  there are overhanging cells from the previous rows
        HasRealCells = 0x00000020 // real cells in row (not just spanning) (Only known by validation, not format)
    }
}