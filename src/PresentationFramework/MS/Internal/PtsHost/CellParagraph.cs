// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: CellParagraph represents a single list item.
//


using System.Windows;
using System.Windows.Documents;
using MS.Internal.PtsHost.UnsafeNativeMethods;
using MS.Internal.Text;

namespace MS.Internal.PtsHost;

internal sealed class CellParagraph : SubpageParagraph
{
    internal CellParagraph(DependencyObject element, StructuralCache structuralCache)
        : base(element, structuralCache)
    {
        _isInterruptible = false;
    }

    internal TableCell Cell => (TableCell)Element;

    internal void FormatCellFinite(
        TableParaClient tableParaClient, // IN:  
        IntPtr pfsbrkcellIn, // IN:  not NULL if cell broken from previous page/column
        IntPtr pfsFtnRejector, // IN:  
        int fEmptyOK, // IN:  
        uint fswdirTable, // IN:  
        int dvrAvailable, // IN:  
        out PTS.FSFMTR pfmtr, // OUT: 
        out IntPtr ppfscell, // OUT: cell object
        out IntPtr pfsbrkcellOut, // OUT: break if cell does not fit in dvrAvailable
        out int dvrUsed) // OUT: height -- min height required 

    {
        Debug.Assert(Cell.Index != -1 && Cell.ColumnIndex != -1,
            "Cell is not in a table");

        CellParaClient cellParaClient;
        Size subpageSize;

        Debug.Assert(Cell.Table != null);

        cellParaClient = new CellParaClient(this, tableParaClient);

        subpageSize = new Size(
            cellParaClient.CalculateCellWidth(tableParaClient),
            Math.Max(TextDpi.FromTextDpi(dvrAvailable), 0));


        cellParaClient.FormatCellFinite(subpageSize,
            pfsbrkcellIn,
            PTS.ToBoolean(fEmptyOK),
            fswdirTable,
            PTS.FSKSUPPRESSHARDBREAKBEFOREFIRSTPARA.fsksuppresshardbreakbeforefirstparaNone,
            out pfmtr,
            out dvrUsed,
            out pfsbrkcellOut);

        //  initialize output parameters
        ppfscell = cellParaClient.Handle;

        if (pfmtr.kstop == PTS.FSFMTRKSTOP.fmtrNoProgressOutOfSpace)
        {
            cellParaClient.Dispose();
            ppfscell = IntPtr.Zero;
            dvrUsed = 0;
        }

        if (dvrAvailable < dvrUsed)
        {
            if (PTS.ToBoolean(fEmptyOK))
            {
                cellParaClient?.Dispose();
                if (pfsbrkcellOut != IntPtr.Zero)
                {
                    PTS.Validate(PTS.FsDestroySubpageBreakRecord(cellParaClient.PtsContext.Context, pfsbrkcellOut),
                        cellParaClient.PtsContext);
                    pfsbrkcellOut = IntPtr.Zero;
                }

                ppfscell = IntPtr.Zero;
                pfmtr.kstop = PTS.FSFMTRKSTOP.fmtrNoProgressOutOfSpace;
                dvrUsed = 0;
            }
            else
            {
                pfmtr.fForcedProgress = PTS.True;
            }
        }
    }

    internal void FormatCellBottomless(
            TableParaClient tableParaClient, // IN:  
            uint fswdirTable, // IN:  
            out PTS.FSFMTRBL fmtrbl, // OUT: 
            out IntPtr ppfscell, // OUT: cell object
            out int dvrUsed) // OUT: height -- min height 
        //      required 
    {
        Debug.Assert(Cell.Index != -1 && Cell.ColumnIndex != -1,
            "Cell is not in a table");

        Debug.Assert(Cell.Table != null);

        CellParaClient cellParaClient = new(this, tableParaClient);

        cellParaClient.FormatCellBottomless(fswdirTable, cellParaClient.CalculateCellWidth(tableParaClient), out fmtrbl,
            out dvrUsed);


        //  initialize output parameters
        ppfscell = cellParaClient.Handle;
    }

    internal void UpdateBottomlessCell(
        CellParaClient cellParaClient, // IN:  
        TableParaClient tableParaClient, // IN:  
        uint fswdirTable, // IN:  
        out PTS.FSFMTRBL fmtrbl, // OUT: 
        out int dvrUsed) // OUT: height -- min height required 
    {
        Debug.Assert(Cell.Index != -1 && Cell.ColumnIndex != -1,
            "Cell is not in a table");

        Debug.Assert(Cell.Table != null);

        cellParaClient.UpdateBottomlessCell(fswdirTable, cellParaClient.CalculateCellWidth(tableParaClient), out fmtrbl,
            out dvrUsed);
    }

    internal void SetCellHeight(
        CellParaClient cellParaClient, // IN: cell object
        TableParaClient tableParaClient, // table's para client
        IntPtr subpageBreakRecord, // not NULL if cell broken from previous page/column
        int fBrokenHere, // TRUE if cell broken on this page/column: no reformatting
        uint fswdirTable,
        int dvrActual)
    {
        cellParaClient.ArrangeHeight = TextDpi.FromTextDpi(dvrActual);
    }


    internal void UpdGetCellChange(
        out int fWidthChanged, // OUT: 
        out PTS.FSKCHANGE fskchCell) // OUT: 
    {
        //  calculate state change
        fWidthChanged = PTS.True;
        fskchCell = PTS.FSKCHANGE.fskchNew;
    }
}