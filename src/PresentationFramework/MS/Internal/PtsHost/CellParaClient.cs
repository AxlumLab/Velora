// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: Para client for cell
//

using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using MS.Internal.Documents;
using MS.Internal.PtsHost.UnsafeNativeMethods;
using MS.Internal.Text;

namespace MS.Internal.PtsHost;

internal sealed class CellParaClient : SubpageParaClient
{
    private double _arrangeHeight; //  height for arrange


    internal CellParaClient(CellParagraph cellParagraph, TableParaClient tableParaClient) : base(cellParagraph)
    {
        TableParaClient = tableParaClient;
    }


    internal TableCell Cell => CellParagraph.Cell;

    internal Table Table => Cell.Table;

    internal CellParagraph CellParagraph => (CellParagraph)_paragraph;

    internal int ColumnIndex => Cell.ColumnIndex;

    internal double ArrangeHeight
    {
        set => _arrangeHeight = value;
    }

    internal TableParaClient TableParaClient { get; }


    internal void Arrange(int du, int dv, PTS.FSRECT rcTable, FlowDirection tableFlowDirection, PageContext pageContext)
    {
        //
        // Determine cell width based on column widths.
        //
        var calculatedColumns = TableParaClient.CalculatedColumns;
        Debug.Assert(calculatedColumns != null
                     && Cell.ColumnIndex + Cell.ColumnSpan <= calculatedColumns.Length);

        var durCellSpacing = Table.InternalCellSpacing;
        var durCellWidth = -durCellSpacing;

        // find the width sum of all columns the cell spans
        var i = Cell.ColumnIndex + Cell.ColumnSpan - 1;

        do
        {
            durCellWidth += calculatedColumns[i].DurWidth + durCellSpacing;
        } while (--i >= ColumnIndex);

        if (tableFlowDirection != PageFlowDirection)
        {
            var pageRect = pageContext.PageRect;

            PTS.Validate(PTS.FsTransformRectangle(PTS.FlowDirectionToFswdir(PageFlowDirection), ref pageRect,
                ref rcTable, PTS.FlowDirectionToFswdir(tableFlowDirection), out rcTable));
        }

        _rect.u = du + rcTable.u;
        _rect.v = dv + rcTable.v;
        _rect.du = TextDpi.ToTextDpi(durCellWidth);
        _rect.dv = TextDpi.ToTextDpi(_arrangeHeight);

        if (tableFlowDirection != PageFlowDirection)
        {
            var pageRect = pageContext.PageRect;

            PTS.Validate(PTS.FsTransformRectangle(PTS.FlowDirectionToFswdir(tableFlowDirection), ref pageRect,
                ref _rect, PTS.FlowDirectionToFswdir(PageFlowDirection), out _rect));
        }

        _flowDirectionParent = tableFlowDirection;
        _flowDirection = (FlowDirection)Paragraph.Element.GetValue(FrameworkElement.FlowDirectionProperty);
        _pageContext = pageContext;

        OnArrange();

        if (_paraHandle != IntPtr.Zero)
            PTS.Validate(PTS.FsClearUpdateInfoInSubpage(PtsContext.Context, _paraHandle), PtsContext);
    }

    internal void ValidateVisual()
    {
        ValidateVisual(PTS.FSKUPDATE.fskupdNew);
    }


    internal void FormatCellFinite(Size subpageSize, IntPtr breakRecordIn, bool isEmptyOk, uint fswdir,
        PTS.FSKSUPPRESSHARDBREAKBEFOREFIRSTPARA fsksuppresshardbreakbeforefirstparaIn,
        out PTS.FSFMTR fsfmtr, out int dvrUsed, out IntPtr breakRecordOut)
    {
        PTS.FSPAP fspap;

        if (CellParagraph.StructuralCache.DtrList != null && breakRecordIn != IntPtr.Zero)
            CellParagraph.InvalidateStructure(TextContainerHelper.GetCPFromElement(
                CellParagraph.StructuralCache.TextContainer, CellParagraph.Element, ElementEdge.BeforeStart));

        // Ensures segment is created for paragraph
        fspap = new PTS.FSPAP();
        CellParagraph.GetParaProperties(ref fspap);

        PTS.FSRECT rectCell;

        rectCell = new PTS.FSRECT();

        rectCell.u = rectCell.v = 0;

        rectCell.du = TextDpi.ToTextDpi(subpageSize.Width);
        rectCell.dv = TextDpi.ToTextDpi(subpageSize.Height);

        // Suppress top space if cell is broken, but not otherwise
        var suppressTopSpace = breakRecordIn != IntPtr.Zero ? true : false;

        CellParagraph.FormatParaFinite(this, breakRecordIn,
            PTS.FromBoolean(true),
            IntPtr.Zero,
            PTS.FromBoolean(isEmptyOk),
            PTS.FromBoolean(suppressTopSpace),
            fswdir,
            ref rectCell,
            null,
            PTS.FSKCLEAR.fskclearNone,
            fsksuppresshardbreakbeforefirstparaIn,
            out fsfmtr,
            out var pfspara,
            out breakRecordOut,
            out dvrUsed,
            out var fsbbox,
            out var pmcsclientOut,
            out var fskclearOut,
            out var dvrTopSpace);

        if (pmcsclientOut != IntPtr.Zero)
        {
            var mcs = PtsContext.HandleToObject(pmcsclientOut) as MarginCollapsingState;
            PTS.ValidateHandle(mcs);
            dvrUsed += mcs.Margin;
            mcs.Dispose();
            pmcsclientOut = IntPtr.Zero;
        }

        _paraHandle = pfspara;
    }

    internal void FormatCellBottomless(uint fswdir, double width, out PTS.FSFMTRBL fmtrbl, out int dvrUsed)
    {
        PTS.FSPAP fspap;


        if (CellParagraph.StructuralCache.DtrList != null)
            CellParagraph.InvalidateStructure(TextContainerHelper.GetCPFromElement(
                CellParagraph.StructuralCache.TextContainer, CellParagraph.Element, ElementEdge.BeforeStart));

        fspap = new PTS.FSPAP();
        CellParagraph.GetParaProperties(ref fspap);

        CellParagraph.FormatParaBottomless(this, PTS.FromBoolean(false),
            fswdir, 0, TextDpi.ToTextDpi(width),
            0, null, PTS.FSKCLEAR.fskclearNone,
            PTS.FromBoolean(true),
            out fmtrbl,
            out var pfspara,
            out dvrUsed,
            out var fsbbox,
            out var pmcsclientOut,
            out var fskclearOut,
            out var dvrTopSpace,
            out var fPageBecomesUninterruptable);

        if (pmcsclientOut != IntPtr.Zero)
        {
            var mcs = PtsContext.HandleToObject(pmcsclientOut) as MarginCollapsingState;
            PTS.ValidateHandle(mcs);
            dvrUsed += mcs.Margin;
            mcs.Dispose();
            pmcsclientOut = IntPtr.Zero;
        }

        _paraHandle = pfspara;
    }


    internal void UpdateBottomlessCell(uint fswdir, double width, out PTS.FSFMTRBL fmtrbl, out int dvrUsed)
    {
        PTS.FSPAP fspap;

        fspap = new PTS.FSPAP();
        CellParagraph.GetParaProperties(ref fspap);

        CellParagraph.UpdateBottomlessPara(_paraHandle, this,
            PTS.FromBoolean(false),
            fswdir, 0,
            TextDpi.ToTextDpi(width),
            0, null,
            PTS.FSKCLEAR.fskclearNone,
            PTS.FromBoolean(true),
            out fmtrbl,
            out dvrUsed,
            out var fsbbox,
            out var pmcsclientOut,
            out var fskclearOut,
            out var dvrTopSpace,
            out var fPageBecomesUninterruptable);
        if (pmcsclientOut != IntPtr.Zero)
        {
            var mcs = PtsContext.HandleToObject(pmcsclientOut) as MarginCollapsingState;
            PTS.ValidateHandle(mcs);
            dvrUsed += mcs.Margin;
            mcs.Dispose();
            pmcsclientOut = IntPtr.Zero;
        }
    }

    internal Geometry GetTightBoundingGeometryFromTextPositions(ITextPointer startPosition, ITextPointer endPosition,
        Rect visibleRect)
    {
        Geometry geometry = null;

        // Find out if cell is selected. We consider cell selected if its end tag is crossed by selection.
        // The asymmetry is important here - it allows to use only normalized positions
        // and still be able to select individual cells.
        // Note that this logic is an assumption in textselection unit expansion mechanism
        // (TexSelection.ExtendSelectionToStructuralUnit method).
        if (endPosition.CompareTo(Cell.StaticElementEnd) >= 0)
        {
            geometry = new RectangleGeometry(_rect.FromTextDpi());
        }
        else
        {
            var paragraphResult = (SubpageParagraphResult)CreateParagraphResult();
            var colResults = paragraphResult.Columns;
            Transform transform;

            transform = new TranslateTransform(-TextDpi.FromTextDpi(ContentRect.u),
                -TextDpi.FromTextDpi(ContentRect.v));
            visibleRect = transform.TransformBounds(visibleRect);
            transform = null;

            geometry = TextDocumentView.GetTightBoundingGeometryFromTextPositionsHelper(colResults[0].Paragraphs,
                paragraphResult.FloatingElements, startPosition, endPosition, 0.0, visibleRect);

            if (geometry != null)
            {
                //  restrict geometry to the cell's content rect boundary.
                //  because of end-of-line / end-of-para simulation calculated geometry could be larger. 
                Rect viewport = new(0, 0, TextDpi.FromTextDpi(ContentRect.du), TextDpi.FromTextDpi(ContentRect.dv));
                CaretElement.ClipGeometryByViewport(ref geometry, viewport);

                transform = new TranslateTransform(TextDpi.FromTextDpi(ContentRect.u),
                    TextDpi.FromTextDpi(ContentRect.v));
                CaretElement.AddTransformToGeometry(geometry, transform);
            }
        }

        return geometry;
    }

    internal double CalculateCellWidth(TableParaClient tableParaClient)
    {
        Debug.Assert(tableParaClient != null);

        var calculatedColumns = tableParaClient.CalculatedColumns;
        Debug.Assert(calculatedColumns != null
                     && Cell.ColumnIndex + Cell.ColumnSpan <= calculatedColumns.Length);

        var durCellSpacing = Table.InternalCellSpacing;
        var durCellWidth = -durCellSpacing;

        // find the width sum of all columns the cell spans
        var i = Cell.ColumnIndex + Cell.ColumnSpan - 1;

        do
        {
            durCellWidth += calculatedColumns[i].DurWidth + durCellSpacing;
        } while (--i >= Cell.ColumnIndex);

        Debug.Assert(0 <= durCellWidth);

        return durCellWidth;
    }
}

internal class CellInfo
{
    private Rect _rectCell;
    private Rect _rectTable;

    internal CellInfo(TableParaClient tpc, CellParaClient cpc)
    {
        _rectTable = new Rect(TextDpi.FromTextDpi(tpc.Rect.u),
            TextDpi.FromTextDpi(tpc.Rect.v),
            TextDpi.FromTextDpi(tpc.Rect.du),
            TextDpi.FromTextDpi(tpc.Rect.dv));

        _rectCell = new Rect(TextDpi.FromTextDpi(cpc.Rect.u),
            TextDpi.FromTextDpi(cpc.Rect.v),
            TextDpi.FromTextDpi(cpc.Rect.du),
            TextDpi.FromTextDpi(cpc.Rect.dv));

        TableAutofitWidth = tpc.AutofitWidth;

        TableColumnWidths = new double[tpc.CalculatedColumns.Length];

        for (var index = 0; index < tpc.CalculatedColumns.Length; index++)
            TableColumnWidths[index] = tpc.CalculatedColumns[index].DurWidth;

        Cell = cpc.Cell;
    }

    internal TableCell Cell { get; }

    internal double[] TableColumnWidths { get; }

    internal double TableAutofitWidth { get; }

    internal Rect TableArea => _rectTable;

    internal Rect CellArea => _rectCell;

    internal void Adjust(Point ptAdjust)
    {
        _rectTable.X += ptAdjust.X;
        _rectTable.Y += ptAdjust.Y;

        _rectCell.X += ptAdjust.X;
        _rectCell.Y += ptAdjust.Y;
    }
}