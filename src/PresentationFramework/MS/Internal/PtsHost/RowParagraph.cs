// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: RowParagraph represents a single row in a table
//

using System.Windows;
using System.Windows.Documents;
using MS.Internal.PtsHost.UnsafeNativeMethods;
using MS.Internal.Text;

namespace MS.Internal.PtsHost;

internal sealed class RowParagraph : BaseParagraph
{
    private CellParagraph[] _spannedCells; //  row spanned cell storage


    internal RowParagraph(DependencyObject element, StructuralCache structuralCache)
        : base(element, structuralCache)
    {
    }


    internal TableRow Row => (TableRow)Element;

    internal Table Table => Row.Table;

    internal CellParagraph[] Cells { get; private set; }

    public override void Dispose()
    {
        if (Cells != null)
            for (var index = 0; index < Cells.Length; index++)
                Cells[index].Dispose();

        Cells = null;

        base.Dispose();
    }


    internal override void GetParaProperties(
        ref PTS.FSPAP fspap) // OUT: paragraph properties
    {
        Invariant.Assert(false); // No para properties for row.
    }

    internal override void CreateParaclient(
        out IntPtr paraClientHandle) // OUT: opaque to PTS paragraph client
    {
        Invariant.Assert(false); // No valid para client for a row paragraph.
        paraClientHandle = IntPtr.Zero;
    }

    internal override void UpdGetParaChange(
        out PTS.FSKCHANGE fskch, // OUT: kind of change
        out int fNoFurtherChanges) // OUT: no changes after?
    {
        base.UpdGetParaChange(out fskch, out fNoFurtherChanges);

        fskch = PTS.FSKCHANGE.fskchNew;
    }

    internal void GetRowProperties(
        uint fswdirTable, // IN:
        out PTS.FSTABLEROWPROPS rowprops) // OUT:
    {
        // local variables
        var isLastRowOfRowGroup = Row.Index == Row.RowGroup.Rows.Count - 1;

        //  Note: PTS generally does not accept rows with no real cells
        //  (Defintinion: real cell is
        //      a) cell with no vertical merge;
        //      OR
        //      b) vertically merged cell ending in this row)
        //  However PTS accepts a row with no real cells if it has explicit height set.
        //  So fskrowheight is set to "0" if
        //      a) user said so;
        //      b) no real cells found;

        GetRowHeight(out var fskrowheight, out var dvrAboveBelow);

        // initialize output parameter(s)
        rowprops = new PTS.FSTABLEROWPROPS
        {
            fskrowbreak = PTS.FSKROWBREAKRESTRICTION.fskrowbreakAnywhere,
            fskrowheight = fskrowheight,
            dvrRowHeightRestriction = 0,
            dvrAboveRow = dvrAboveBelow,
            dvrBelowRow = dvrAboveBelow
        };


        var cellSpacing = TextDpi.ToTextDpi(Table.InternalCellSpacing);

        // Clip MBP values to structural cache's current format context size. Also use current format context's page height to
        // clip cell spacing
        var mbpInfo = MbpInfo.FromElement(Table, StructuralCache.TextFormatterHost.PixelsPerDip);

        if (Row.Index == 0 && Table.IsFirstNonEmptyRowGroup(Row.RowGroup.Index))
            rowprops.dvrAboveTopRow = mbpInfo.BPTop + cellSpacing / 2;
        else
            rowprops.dvrAboveTopRow = dvrAboveBelow;

        if (isLastRowOfRowGroup && Table.IsLastNonEmptyRowGroup(Row.RowGroup.Index))
            rowprops.dvrBelowBottomRow = mbpInfo.BPBottom + cellSpacing / 2;
        else
            rowprops.dvrBelowBottomRow = dvrAboveBelow;

        rowprops.dvrAboveRowBreak = cellSpacing / 2;
        rowprops.dvrBelowRowBreak = cellSpacing / 2;

        rowprops.cCells = Row.FormatCellCount;
    }

    internal void FInterruptFormattingTable(
        int dvr,
        out int fInterrupt)
    {
        fInterrupt = PTS.False;
    }

    internal unsafe void CalcHorizontalBBoxOfRow(
        int cCells,
        IntPtr* rgnmCell,
        IntPtr* rgpfsCell,
        out int urBBox,
        out int durBBox)
    {
        Debug.Assert(cCells == Row.FormatCellCount);

        urBBox = 0;
        durBBox = 0;

        for (var index = 0; index < cCells; index++)
            if (rgpfsCell[index] != IntPtr.Zero)
            {
                var cellParaClient = PtsContext.HandleToObject(rgpfsCell[index]) as CellParaClient;
                PTS.ValidateHandle(cellParaClient);

                durBBox = TextDpi.ToTextDpi(cellParaClient.TableParaClient.TableDesiredWidth);
                break;
            }
    }

    internal unsafe void GetCells(
        int cCells,
        IntPtr* rgnmCell,
        PTS.FSTABLEKCELLMERGE* rgkcellmerge)
    {
        Invariant.Assert(cCells == Row.FormatCellCount);

        // To protect against a buffer overflow, we must check that we aren't writing more
        // cells than were allocated.  So we check against the cell count we have -
        // Row.FormatCellCount.  But that's calculated elsewhere.  What if it's stale?
        // There aren't any direct values available to compare against at the start of
        // this function, so we need two separate asserts.  Bug 1149633.
        Invariant.Assert(cCells >= Row.Cells.Count); // Protect against buffer overflow


        var i = 0;

        //  first, submit all non vertically merged cells
        for (var j = 0; j < Row.Cells.Count; ++j)
        {
            var cell = Row.Cells[j];
            if (cell.RowSpan == 1)
            {
                rgnmCell[i] = Cells[j].Handle;
                rgkcellmerge[i] = PTS.FSTABLEKCELLMERGE.fskcellmergeNo;
                i++;
            }
        }

        // i now contains the exact number of non-rowspan cells on this row.  Use it to verify
        // total number of cells, before we possibly write off end of allocated array.
        Invariant.Assert(cCells == i + _spannedCells.Length); // Protect against buffer overflow

        //  second, submit all vertically merged cells
        if (_spannedCells.Length > 0)
        {
            var lastRow = Row.Index == Row.RowGroup.Rows.Count - 1;

            for (var j = 0; j < _spannedCells.Length; ++j)
            {
                Debug.Assert(_spannedCells[j] != null);

                var cell = _spannedCells[j].Cell;
                rgnmCell[i] = _spannedCells[j].Handle;

                if (cell.RowIndex == Row.Index)
                {
                    rgkcellmerge[i] = lastRow
                        ? PTS.FSTABLEKCELLMERGE.fskcellmergeNo
                        : PTS.FSTABLEKCELLMERGE.fskcellmergeFirst;
                }
                else if (Row.Index - cell.RowIndex + 1 < cell.RowSpan)
                {
                    rgkcellmerge[i] = lastRow
                        ? PTS.FSTABLEKCELLMERGE.fskcellmergeLast
                        : PTS.FSTABLEKCELLMERGE.fskcellmergeMiddle;
                }
                else
                {
                    Debug.Assert(Row.Index - cell.RowIndex + 1 == cell.RowSpan);
                    rgkcellmerge[i] = PTS.FSTABLEKCELLMERGE.fskcellmergeLast;
                }

                i++;
            }
        }
    }

    internal void CalculateRowSpans()
    {
        RowParagraph rowPrevious = null;

        if (Row.Index != 0 && Previous != null) rowPrevious = (RowParagraph)Previous;

        Invariant.Assert(Cells == null);

        Cells = new CellParagraph[Row.Cells.Count];

        for (var cellIndex = 0; cellIndex < Row.Cells.Count; cellIndex++)
            Cells[cellIndex] = new CellParagraph(Row.Cells[cellIndex], StructuralCache);

        Invariant.Assert(_spannedCells == null);

        if (Row.SpannedCells != null)
            _spannedCells = new CellParagraph[Row.SpannedCells.Length];
        else
            _spannedCells = [];

        for (var index = 0; index < _spannedCells.Length; index++)
            _spannedCells[index] = FindCellParagraphForCell(rowPrevious, Row.SpannedCells[index]);
    }

    internal void GetRowHeight(out PTS.FSKROWHEIGHTRESTRICTION fskrowheight, out int dvrAboveBelow)
    {
        var isLastRowOfRowGroup = Row.Index == Row.RowGroup.Rows.Count - 1;

        if (Row.HasRealCells ||
            (isLastRowOfRowGroup && _spannedCells.Length > 0))
        {
            // Use current format context's page height to limit vertical cell spacing
            fskrowheight = PTS.FSKROWHEIGHTRESTRICTION.fskrowheightNatural;
            dvrAboveBelow = TextDpi.ToTextDpi(Table.InternalCellSpacing / 2.0);
        }
        else
        {
            fskrowheight = PTS.FSKROWHEIGHTRESTRICTION.fskrowheightExactNoBreak;
            dvrAboveBelow = 0;
        }
    }


    private CellParagraph FindCellParagraphForCell(RowParagraph previousRow, TableCell cell)
    {
        for (var index = 0; index < Cells.Length; index++)
            if (Cells[index].Cell == cell)
                return Cells[index];

        if (previousRow != null)
            for (var index = 0; index < previousRow._spannedCells.Length; index++)
                if (previousRow._spannedCells[index].Cell == cell)
                    return previousRow._spannedCells[index];

        Invariant.Assert(false, "Structural integrity for table not correct.");
        return null;
    }
}