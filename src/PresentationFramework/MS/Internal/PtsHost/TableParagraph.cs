// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Implementation of the PTS paragraph corresponding to table.
//

using System.Windows;
using System.Windows.Documents;
using MS.Internal.PtsHost.UnsafeNativeMethods;

namespace MS.Internal.PtsHost;

internal sealed class TableParagraph : BaseParagraph
{
    private BaseParagraph _firstChild;


    internal TableParagraph(DependencyObject element, StructuralCache structuralCache)
        : base(element, structuralCache)
    {
        Table.TableStructureChanged += TableStructureChanged;
    }


    internal Table Table => (Table)Element;

    public override void Dispose()
    {
        Table.TableStructureChanged -= TableStructureChanged;

        var paraChild = _firstChild;
        while (paraChild != null)
        {
            var para = paraChild;
            paraChild = paraChild.Next;
            para.Dispose();
            para.Next = null;
            para.Previous = null;
        }

        _firstChild = null;

        base.Dispose();
    }


    internal override void CollapseMargin(
        BaseParaClient paraClient, // IN:
        MarginCollapsingState mcs, // IN:  input margin collapsing state
        uint fswdir, // IN:  current direction (of the track, in which margin collapsing is happening)
        bool suppressTopSpace, // IN:  suppress empty space at the top of page
        out int dvr) // OUT: dvr, calculated based on margin collapsing state
    {
        if (suppressTopSpace && (StructuralCache.CurrentFormatContext.FinitePage || mcs == null))
        {
            dvr = 0;
        }
        else
        {
            var mbp = MbpInfo.FromElement(Table, StructuralCache.TextFormatterHost.PixelsPerDip);
            MarginCollapsingState.CollapseTopMargin(PtsContext, mbp, mcs, out var mcsOut, out dvr);

            if (mcsOut != null)
            {
                dvr = mcsOut.Margin;
                mcsOut.Dispose();
                mcsOut = null;
            }
        }
    }

    internal override void GetParaProperties(
        ref PTS.FSPAP fspap) // OUT: paragraph properties
    {
        fspap.idobj = PtsHost.TableParagraphId;
        // should think about setting page break controlling bits here.
        // (Previously this was not needed, because of double para structure we had)
        fspap.fKeepWithNext = PTS.False;
        fspap.fBreakPageBefore = PTS.False;
        fspap.fBreakColumnBefore = PTS.False;
    }

    internal override void CreateParaclient(
        out IntPtr pfsparaclient) // OUT: opaque to PTS paragraph client
    {
        // TableParaClient is an UnmamangedHandle, that adds itself
        // to HandleMapper that holds a reference to it. PTS manages lifetime of this object, and 
        // calls DestroyParaclient to get rid of it. DestroyParaclient will call Dispose() on the object
        // and remove it from HandleMapper.
        TableParaClient paraClient = new(this);
        pfsparaclient = paraClient.Handle;
    }

    internal void GetTableProperties(
        uint fswdirTrack, // IN:  direction of Track
        out PTS.FSTABLEOBJPROPS fstableobjprops) // OUT: properties of the table
    {
        fstableobjprops = new PTS.FSTABLEOBJPROPS
        {
            fskclear = PTS.FSKCLEAR.fskclearNone,
            ktablealignment = PTS.FSKTABLEOBJALIGNMENT.fsktableobjAlignLeft,
            fFloat = PTS.False,
            fskwr = PTS.FSKWRAP.fskwrBoth,
            fDelayNoProgress = PTS.False,
            dvrCaptionTop = 0,
            dvrCaptionBottom = 0,
            durCaptionLeft = 0,
            durCaptionRight = 0,
            fswdirTable =
                PTS.FlowDirectionToFswdir((FlowDirection)Element.GetValue(FrameworkElement.FlowDirectionProperty))
        };
    }

    internal void GetMCSClientAfterTable(
        uint fswdirTrack,
        IntPtr pmcsclientIn,
        out IntPtr ppmcsclientOut)
    {
        ppmcsclientOut = IntPtr.Zero;
        var mbp = MbpInfo.FromElement(Table, StructuralCache.TextFormatterHost.PixelsPerDip);
        MarginCollapsingState mcs = null;

        if (pmcsclientIn != IntPtr.Zero)
            mcs = PtsContext.HandleToObject(pmcsclientIn) as MarginCollapsingState;

        MarginCollapsingState.CollapseBottomMargin(PtsContext, mbp, mcs, out var mcsNew, out var margin);
        if (mcsNew != null)
            ppmcsclientOut = mcsNew.Handle;
    }

    internal void GetFirstHeaderRow(
        int fRepeatedHeader,
        out int fFound,
        out IntPtr pnmFirstHeaderRow)
    {
        fFound = PTS.False;
        pnmFirstHeaderRow = IntPtr.Zero;
    }

    internal void GetNextHeaderRow(
        int fRepeatedHeader,
        IntPtr nmHeaderRow,
        out int fFound,
        out IntPtr pnmNextHeaderRow)
    {
        fFound = PTS.False;
        pnmNextHeaderRow = IntPtr.Zero;
    }

    internal void GetFirstFooterRow(
        int fRepeatedFooter,
        out int fFound,
        out IntPtr pnmFirstFooterRow)
    {
        fFound = PTS.False;
        pnmFirstFooterRow = IntPtr.Zero;
    }

    internal void GetNextFooterRow(
        int fRepeatedFooter,
        IntPtr nmFooterRow,
        out int fFound,
        out IntPtr pnmNextFooterRow)
    {
        fFound = PTS.False;
        pnmNextFooterRow = IntPtr.Zero;
    }

    internal void GetFirstRow(
        out int fFound,
        out IntPtr pnmFirstRow)
    {
        if (_firstChild == null)
        {
            TableRow tableRow = null;
            for (var rowGroupIndex = 0; rowGroupIndex < Table.RowGroups.Count && tableRow == null; rowGroupIndex++)
            {
                var rowGroup = Table.RowGroups[rowGroupIndex];
                if (rowGroup.Rows.Count > 0)
                {
                    tableRow = rowGroup.Rows[0];
                    Invariant.Assert(tableRow.Index != -1);
                }
            }

            if (tableRow != null)
            {
                _firstChild = new RowParagraph(tableRow, StructuralCache);

                ((RowParagraph)_firstChild).CalculateRowSpans();
            }
        }

        if (_firstChild != null)
        {
            fFound = PTS.True;
            pnmFirstRow = _firstChild.Handle;
        }
        else
        {
            fFound = PTS.False;
            pnmFirstRow = IntPtr.Zero;
        }
    }

    internal void GetNextRow(
        IntPtr nmRow,
        out int fFound,
        out IntPtr pnmNextRow)
    {
        Debug.Assert(Table.RowGroups.Count > 0);

        BaseParagraph prevParagraph = (RowParagraph)PtsContext.HandleToObject(nmRow);
        var nextParagraph = prevParagraph.Next;

        if (nextParagraph == null)
        {
            var currentRow = ((RowParagraph)prevParagraph).Row;
            var currentRowGroup = currentRow.RowGroup;
            TableRow tableRow = null;

            var nextRowIndex = currentRow.Index + 1;
            var nextRowGroupIndex = currentRowGroup.Index + 1;

            if (nextRowIndex < currentRowGroup.Rows.Count)
            {
                Debug.Assert(currentRowGroup.Rows[nextRowIndex].Index != -1,
                    "Row is not in a table");

                tableRow = currentRowGroup.Rows[nextRowIndex];
            }

            while (tableRow == null)
            {
                if (nextRowGroupIndex == Table.RowGroups.Count) break;

                var Rows = Table.RowGroups[nextRowGroupIndex].Rows;

                if (Rows.Count > 0)
                {
                    Debug.Assert(Rows[0].Index != -1,
                        "Row is not in a table");

                    tableRow = Rows[0];
                }

                nextRowGroupIndex++;
            }

            if (tableRow != null)
            {
                nextParagraph = new RowParagraph(tableRow, StructuralCache);
                prevParagraph.Next = nextParagraph;
                nextParagraph.Previous = prevParagraph;

                ((RowParagraph)nextParagraph).CalculateRowSpans();
            }
        }

        if (nextParagraph != null)
        {
            fFound = PTS.True;
            pnmNextRow = nextParagraph.Handle;
        }
        else
        {
            fFound = PTS.False;
            pnmNextRow = IntPtr.Zero;
        }
    }

    internal void UpdFChangeInHeaderFooter( // we don't do update in header/footer
        out int fHeaderChanged, // OUT: 
        out int fFooterChanged, // OUT: 
        out int fRepeatedHeaderChanged, // OUT: unneeded for bottomless page, but...
        out int fRepeatedFooterChanged) // OUT: unneeded for bottomless page, but...
    {
        fHeaderChanged = PTS.False;
        fRepeatedHeaderChanged = PTS.False;
        fFooterChanged = PTS.False;
        fRepeatedFooterChanged = PTS.False;
    }

    internal void UpdGetFirstChangeInTable(
        out int fFound, // OUT: 
        out int fChangeFirst, // OUT: 
        out IntPtr pnmRowBeforeChange) // OUT: 
    {
        // No incremental update for table.
        fFound = PTS.True;
        fChangeFirst = PTS.True;
        pnmRowBeforeChange = IntPtr.Zero;
    }

    internal void GetDistributionKind(
        uint fswdirTable, // IN:  direction of the Table
        out PTS.FSKTABLEHEIGHTDISTRIBUTION tabledistr) // OUT: height distribution kind
    {
        tabledistr = PTS.FSKTABLEHEIGHTDISTRIBUTION.fskdistributeUnchanged;
    }

    internal override void UpdGetParaChange(
        out PTS.FSKCHANGE fskch, // OUT: kind of change
        out int fNoFurtherChanges) // OUT: no changes after?
    {
        base.UpdGetParaChange(out fskch, out fNoFurtherChanges);

        fskch = PTS.FSKCHANGE.fskchNew;
    }

    internal override bool InvalidateStructure(int startPosition)
    {
        var isEntireTableInvalid = true;
        var currentParagraph = _firstChild as RowParagraph;

        while (currentParagraph != null)
        {
            if (!InvalidateRowStructure(currentParagraph, startPosition)) isEntireTableInvalid = false;

            currentParagraph = currentParagraph.Next as RowParagraph;
        }

        return isEntireTableInvalid;
    }

    internal override void InvalidateFormatCache()
    {
        var currentParagraph = _firstChild as RowParagraph;

        while (currentParagraph != null)
        {
            InvalidateRowFormatCache(currentParagraph);

            currentParagraph = currentParagraph.Next as RowParagraph;
        }
    }


    private bool InvalidateRowStructure(RowParagraph rowParagraph, int startPosition)
    {
        var isEntireTableInvalid = true;

        for (var iCell = 0; iCell < rowParagraph.Cells.Length; iCell++)
        {
            var cellParagraph = rowParagraph.Cells[iCell];

            if (cellParagraph.ParagraphEndCharacterPosition < startPosition ||
                !cellParagraph.InvalidateStructure(startPosition))
                isEntireTableInvalid = false;
        }

        return isEntireTableInvalid;
    }

    private void InvalidateRowFormatCache(RowParagraph rowParagraph)
    {
        for (var iCell = 0; iCell < rowParagraph.Cells.Length; iCell++)
            rowParagraph.Cells[iCell].InvalidateFormatCache();
    }

    private void TableStructureChanged(object sender, EventArgs e)
    {
        // Disconnect obsolete paragraphs.
        var paraInvalid = _firstChild;
        while (paraInvalid != null)
        {
            paraInvalid.Dispose();
            paraInvalid = paraInvalid.Next;
        }

        _firstChild = null;

        //
        // Since whole table content is disposed, we need 
        // - to create dirty text range corresponding to the Table content
        // - notify formatter that Table's content is changed.
        //
        var charCount =
            Table.SymbolCount -
            2; // This is equivalent to (ContentEndOffset – ContentStartOffset) but is more performant.
        if (charCount > 0)
        {
            DirtyTextRange dtr = new(Table.ContentStartOffset, charCount, charCount);
            StructuralCache.AddDirtyTextRange(dtr);
        }

        StructuralCache.FormattingOwner.Formatter?.OnContentInvalidated(true, Table.ContentStart, Table.ContentEnd);
    }
}