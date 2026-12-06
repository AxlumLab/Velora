// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: TableParaClient holds display related information.
//


using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using MS.Internal.Documents;
using MS.Internal.PtsHost.UnsafeNativeMethods;
using MS.Internal.PtsTable;
using MS.Internal.Text;

namespace MS.Internal.PtsHost;

internal sealed class TableParaClient : BaseParaClient
{
    // Rectangle of column table para client is in.
    private PTS.FSRECT _columnRect;
    private double _durMaxWidth; //  maximum wudth of the table

    private double _durMinWidth; //  minimum width of the table
    private bool _isFirstChunk;
    private bool _isLastChunk;

    private double _previousTableWidth; // Table width on previous layout pass.


    internal TableParaClient(TableParagraph paragraph) : base(paragraph)
    {
    }


    internal TableParagraph TableParagraph => (TableParagraph)_paragraph;

    internal Table Table => TableParagraph.Table;


    internal double TableDesiredWidth
    {
        get
        {
            // Use current format context's page width to limit cell spacing
            double durRet = 0;

            var cols = CalculatedColumns;

            for (var i = 0; i < cols.Length; i++) durRet += cols[i].DurWidth + Table.InternalCellSpacing;

            return durRet;
        }
    }

    internal CalculatedColumn[] CalculatedColumns { get; private set; }

    internal double AutofitWidth { get; private set; }

    internal override bool IsFirstChunk => _isFirstChunk;

    internal override bool IsLastChunk => _isLastChunk;


    protected override void OnArrange()
    {
        Debug.Assert(Table != null
                     && CalculatedColumns != null);

        base.OnArrange();

        _columnRect = Paragraph.StructuralCache.CurrentArrangeContext.ColumnRect;

        var calculatedColumns = CalculatedColumns;

        if ( //  table has no rows thus no cells to arrange
            !QueryTableDetails(out var arrayTableRowDesc, out var fskupdTable, out var rect)
            //  no changes requiring arrange in the table
            || fskupdTable == PTS.FSKUPDATE.fskupdNoChange
            || fskupdTable == PTS.FSKUPDATE.fskupdShifted)
            return;

        // Rect may have moved from collision with figure or floater.
        _rect = rect;

        // Update chunk information
        UpdateChunkInfo(arrayTableRowDesc);

        var mbp = MbpInfo.FromElement(TableParagraph.Element,
            TableParagraph.StructuralCache.TextFormatterHost.PixelsPerDip);

        if (ParentFlowDirection != PageFlowDirection)
        {
            var pageRect = _pageContext.PageRect;

            PTS.Validate(PTS.FsTransformRectangle(PTS.FlowDirectionToFswdir(ParentFlowDirection), ref pageRect,
                ref _rect, PTS.FlowDirectionToFswdir(PageFlowDirection), out _rect));
            mbp.MirrorMargin();
        }

        _rect.u += mbp.MarginLeft;
        _rect.du -= mbp.MarginLeft + mbp.MarginRight;

        var vrRowTop = GetTableOffsetFirstRowTop() + TextDpi.ToTextDpi(Table.InternalCellSpacing) / 2;

        for (var iR = 0; iR < arrayTableRowDesc.Length; ++iR)
        {
            PTS.FSKUPDATE fskupdRow;

            fskupdRow = arrayTableRowDesc[iR].fsupdinf.fskupd != PTS.FSKUPDATE.fskupdInherited
                ? arrayTableRowDesc[iR].fsupdinf.fskupd
                : fskupdTable;

            if (fskupdRow == PTS.FSKUPDATE.fskupdNoChange)
            {
                //  no changes requiring arrange in the row
                vrRowTop += arrayTableRowDesc[iR].u.dvrRow;
                continue;
            }

            QueryRowDetails(
                arrayTableRowDesc[iR].pfstablerow,
                out var arrayFsCell,
                out var arrayUpdate,
                out var arrayTableCellMerge);

            for (var iC = 0; iC < arrayFsCell.Length; ++iC)
            {
                if (arrayFsCell[iC] == IntPtr.Zero)
                    //  paginated case - cell may be null
                    continue;

                if (iR != 0 //  paginated case - row spanned cells appearing in first row on the page must be accounted
                    && (arrayTableCellMerge[iC] == PTS.FSTABLEKCELLMERGE.fskcellmergeMiddle
                        || arrayTableCellMerge[iC] == PTS.FSTABLEKCELLMERGE.fskcellmergeLast))
                    // this cell has been accounted
                    continue;

                var cellParaClient = (CellParaClient)PtsContext.HandleToObject(arrayFsCell[iC]);

                var urCellOffset = calculatedColumns[cellParaClient.ColumnIndex].UrOffset;

                cellParaClient.Arrange(TextDpi.ToTextDpi(urCellOffset), vrRowTop, _rect, ThisFlowDirection,
                    _pageContext);
            }

            vrRowTop += arrayTableRowDesc[iR].u.dvrRow;

            if (iR == 0 && IsFirstChunk)
                // Remove extra spacing we reported to PTS in RowProperties for top row in table
                vrRowTop -= mbp.BPTop;
        }
    }


    internal override void ValidateVisual(PTS.FSKUPDATE fskupdInherited)
    {
        Invariant.Assert(fskupdInherited != PTS.FSKUPDATE.fskupdInherited);
        Invariant.Assert(TableParagraph.Table != null && CalculatedColumns != null);

        var table = TableParagraph.Table;

        Visual.Clip = new RectangleGeometry(_columnRect.FromTextDpi());

        if (!QueryTableDetails(out var arrayTableRowDesc, out var fskupdTable, out var rect))
        {
            //  table has no rows thus no cell to validate
            _visual.Children.Clear();
            return;
        }

        var mbpInfo = MbpInfo.FromElement(TableParagraph.Element,
            TableParagraph.StructuralCache.TextFormatterHost.PixelsPerDip);
        if (ThisFlowDirection != PageFlowDirection) mbpInfo.MirrorBP();

        if (fskupdTable == PTS.FSKUPDATE.fskupdInherited) fskupdTable = fskupdInherited;

        if (fskupdTable == PTS.FSKUPDATE.fskupdNoChange)
            //  no need to arrange because nothing changed
            return;

        if (fskupdTable == PTS.FSKUPDATE.fskupdShifted) fskupdTable = PTS.FSKUPDATE.fskupdNew;

        var rowVisualsCollection = _visual.Children;
        if (fskupdTable == PTS.FSKUPDATE.fskupdNew) rowVisualsCollection.Clear();

        // Draw border and background info.
        var backgroundBrush = (Brush)Paragraph.Element.GetValue(TextElement.BackgroundProperty);

        using (var dc = _visual.RenderOpen())
        {
            var tableContentRect = GetTableContentRect(mbpInfo).FromTextDpi();

            _visual.DrawBackgroundAndBorderIntoContext(dc, backgroundBrush, mbpInfo.BorderBrush, mbpInfo.Border,
                _rect.FromTextDpi(), IsFirstChunk, IsLastChunk);

            DrawColumnBackgrounds(dc, tableContentRect);
            DrawRowGroupBackgrounds(dc, arrayTableRowDesc, tableContentRect, mbpInfo);
            DrawRowBackgrounds(dc, arrayTableRowDesc, tableContentRect, mbpInfo);
        }

        TableRow rowPrevious = null;

        for (var iR = 0; iR < arrayTableRowDesc.Length; ++iR)
        {
            PTS.FSKUPDATE fskupdRow;
            RowParagraph rowParagraph;
            TableRow row;

            fskupdRow = arrayTableRowDesc[iR].fsupdinf.fskupd != PTS.FSKUPDATE.fskupdInherited
                ? arrayTableRowDesc[iR].fsupdinf.fskupd
                : fskupdTable;


            rowParagraph = (RowParagraph)PtsContext.HandleToObject(arrayTableRowDesc[iR].fsnmRow);
            row = rowParagraph.Row;

            //
            //  STEP 1 SYNCHRONIZATION
            //  synchronize rowVisualCollection.
            //  for newly created rows visual is inserted;
            //  otherwise for removed rows (if any) corresponding visuals are removed
            //
            if (fskupdRow == PTS.FSKUPDATE.fskupdNew)
            {
                RowVisual rowVisual = new(row);
                rowVisualsCollection.Insert(iR, rowVisual);
            }
            else
            {
                SynchronizeRowVisualsCollection(rowVisualsCollection, iR, row);
            }

            Invariant.Assert(((RowVisual)rowVisualsCollection[iR]).Row == row);

            //
            //  STEP 2 CELL VISUALS VALIDATION
            //  for new or changed rows go inside and validate cells
            //
            if (fskupdRow is PTS.FSKUPDATE.fskupdNew
                or PTS.FSKUPDATE.fskupdChangeInside)
            {
                // paginated case - if first row of a given rowgroup for this para client has foreign cells, they need to
                // be rendered regardless of merge state
                if (rowParagraph.Row.HasForeignCells && (rowPrevious == null || rowPrevious.RowGroup != row.RowGroup))
                    ValidateRowVisualComplex(
                        (RowVisual)rowVisualsCollection[iR],
                        arrayTableRowDesc[iR].pfstablerow,
                        CalculatedColumns.Length,
                        fskupdRow,
                        CalculatedColumns);
                else
                    ValidateRowVisualSimple(
                        (RowVisual)rowVisualsCollection[iR],
                        arrayTableRowDesc[iR].pfstablerow,
                        fskupdRow,
                        CalculatedColumns);
            }

            rowPrevious = row;
        }

        //
        //  STEP 4 CHECK IF ROWS WERE DELETED FROM THE END OF THE TABLE
        //
        if (rowVisualsCollection.Count > arrayTableRowDesc.Length)
            rowVisualsCollection.RemoveRange(
                arrayTableRowDesc.Length,
                rowVisualsCollection.Count - arrayTableRowDesc.Length);
    }

    internal override void UpdateViewport(ref PTS.FSRECT viewport)
    {
        Debug.Assert(TableParagraph.Table != null
                     && CalculatedColumns != null);


        if (QueryTableDetails(out var arrayTableRowDesc, out var fskupdTable, out var rectTable))
            for (var iR = 0; iR < arrayTableRowDesc.Length; ++iR)
            {
                QueryRowDetails(
                    arrayTableRowDesc[iR].pfstablerow,
                    out var arrayFsCell,
                    out var arrayUpdate,
                    out var arrayTableCellMerge);

                for (var iC = 0; iC < arrayFsCell.Length; ++iC)
                {
                    if (arrayFsCell[iC] == IntPtr.Zero)
                        //  paginated case - cell may be null
                        continue;

                    var cellParaClient = (CellParaClient)PtsContext.HandleToObject(arrayFsCell[iC]);
                    cellParaClient.UpdateViewport(ref viewport);
                }
            }
    }

    internal override IInputElement InputHitTest(PTS.FSPOINT pt)
    {
        Debug.Assert(TableParagraph.Table != null
                     && CalculatedColumns != null);

        IInputElement element = null;

        if (QueryTableDetails(out var arrayTableRowDesc, out var fskupdTable, out var rectTable))
        {
            // Start vrRowTop from 'true' v of table
            var vrRowTop = GetTableOffsetFirstRowTop() + rectTable.v;
            for (var iR = 0; iR < arrayTableRowDesc.Length; ++iR)
            {
                if (pt.v >= vrRowTop && pt.v <= vrRowTop + arrayTableRowDesc[iR].u.dvrRow)
                {
                    QueryRowDetails(
                        arrayTableRowDesc[iR].pfstablerow,
                        out var arrayFsCell,
                        out var arrayUpdate,
                        out var arrayTableCellMerge);

                    for (var iC = 0; iC < arrayFsCell.Length; ++iC)
                    {
                        if (arrayFsCell[iC] == IntPtr.Zero)
                            //  paginated case - cell may be null
                            continue;

                        var cellParaClient = (CellParaClient)PtsContext.HandleToObject(arrayFsCell[iC]);
                        var rect = cellParaClient.Rect;

                        if (cellParaClient.Rect.Contains(pt))
                        {
                            element = cellParaClient.InputHitTest(pt);
                            break;
                        }
                    }

                    break;
                }

                vrRowTop += arrayTableRowDesc[iR].u.dvrRow;
            }
        }

        if (element == null && _rect.Contains(pt)) element = TableParagraph.Table;

        return element;
    }

    internal override List<Rect> GetRectangles(ContentElement e, int start, int length)
    {
        Debug.Assert(TableParagraph.Table != null
                     && CalculatedColumns != null);
        List<Rect> rectangles = new();

        if (TableParagraph.Table == e)
        {
            // We have found the element. Return rectangles for this paragraph.
            GetRectanglesForParagraphElement(out rectangles);
        }
        else
        {
            // Search subpage for table cells

            rectangles = new List<Rect>();
            if (QueryTableDetails(out var arrayTableRowDesc, out var fskupdTable, out var rectTable))
                for (var iR = 0; iR < arrayTableRowDesc.Length; ++iR)
                {
                    QueryRowDetails(
                        arrayTableRowDesc[iR].pfstablerow,
                        out var arrayFsCell,
                        out var arrayUpdate,
                        out var arrayTableCellMerge);
                    for (var iC = 0; iC < arrayFsCell.Length; ++iC)
                    {
                        if (arrayFsCell[iC] == IntPtr.Zero)
                            //  paginated case - cell may be null
                            continue;

                        var cellParaClient = (CellParaClient)PtsContext.HandleToObject(arrayFsCell[iC]);
                        if (start < cellParaClient.Paragraph.ParagraphEndCharacterPosition)
                        {
                            // Element start is within cell boundary
                            rectangles = cellParaClient.GetRectangles(e, start, length);
                            Invariant.Assert(rectangles != null);
                            if (rectangles.Count != 0) break;
                        }
                    }

                    if (rectangles.Count != 0) break;
                }
        }

        Invariant.Assert(rectangles != null);
        return rectangles;
    }

    internal override ParagraphResult CreateParagraphResult()
    {
        return new TableParagraphResult(this);
    }

    internal override TextContentRange GetTextContentRange()
    {
        TextContentRange range = null;

        // Search subpage for table cells
        if (QueryTableDetails(out var arrayTableRowDesc, out var fskupdTable, out var rectTable))
        {
            range = new TextContentRange();
            UpdateChunkInfo(arrayTableRowDesc);
            var elementOwner = Paragraph.Element as TextElement;

            // Add range for Table leading edge, if necessary
            if (_isFirstChunk)
                range.Merge(TextContainerHelper.GetTextContentRangeForTextElementEdge(
                    elementOwner, ElementEdge.BeforeStart));

            for (var iR = 0; iR < arrayTableRowDesc.Length; ++iR)
            {
                var row = ((RowParagraph)PtsContext.HandleToObject(arrayTableRowDesc[iR].fsnmRow)).Row;
                PTS.Validate(PTS.FsQueryTableObjRowDetails(
                    PtsContext.Context,
                    arrayTableRowDesc[iR].pfstablerow,
                    out var tableRowDetails));

                if (tableRowDetails.fskboundaryAbove != PTS.FSKTABLEROWBOUNDARY.fsktablerowboundaryBreak)
                {
                    // Add range for TableRowGroup leading edge, if necessary
                    if (row.Index == 0)
                        range.Merge(TextContainerHelper.GetTextContentRangeForTextElementEdge(
                            row.RowGroup, ElementEdge.BeforeStart));

                    range.Merge(TextContainerHelper.GetTextContentRangeForTextElementEdge(
                        row, ElementEdge.BeforeStart));
                }

                QueryRowDetails(
                    arrayTableRowDesc[iR].pfstablerow,
                    out var arrayFsCell,
                    out var arrayUpdate,
                    out var arrayTableCellMerge);

                for (var iC = 0; iC < arrayFsCell.Length; ++iC)
                {
                    if (arrayFsCell[iC] == IntPtr.Zero)
                        //  paginated case - cell may be null
                        continue;

                    var cellParaClient = (CellParaClient)PtsContext.HandleToObject(arrayFsCell[iC]);
                    range.Merge(cellParaClient.GetTextContentRange());
                }

                if (tableRowDetails.fskboundaryBelow != PTS.FSKTABLEROWBOUNDARY.fsktablerowboundaryBreak)
                {
                    range.Merge(TextContainerHelper.GetTextContentRangeForTextElementEdge(
                        row, ElementEdge.AfterEnd));

                    // Add range for TableRowGroup trailing edge, if necessary
                    if (row.Index == row.RowGroup.Rows.Count - 1)
                        range.Merge(TextContainerHelper.GetTextContentRangeForTextElementEdge(
                            row.RowGroup, ElementEdge.AfterEnd));
                }
            }

            // Add range for Table trailing edge, if necessary
            if (_isLastChunk)
                range.Merge(TextContainerHelper.GetTextContentRangeForTextElementEdge(
                    elementOwner, ElementEdge.AfterEnd));
        }

        // if table has no rows or no cells
        range ??= TextContainerHelper.GetTextContentRangeForTextElement(TableParagraph.Table);

        return range;
    }

    internal CellParaClient GetCellParaClientFromPoint(Point point, bool snapToText)
    {
        Debug.Assert(TableParagraph.Table != null
                     && CalculatedColumns != null);

        var u = TextDpi.ToTextDpi(point.X);
        var v = TextDpi.ToTextDpi(point.Y);

        CellParaClient cpcFound = null;
        CellParaClient cpcClosest = null;
        var iClosestDistance = int.MaxValue;

        if (QueryTableDetails(out var arrayTableRowDesc, out var fskupdTable, out var rectTable))
            for (var iR = 0; iR < arrayTableRowDesc.Length && cpcFound == null; ++iR)
            {
                QueryRowDetails(
                    arrayTableRowDesc[iR].pfstablerow,
                    out var arrayFsCell,
                    out var arrayUpdate,
                    out var arrayTableCellMerge);

                for (var iC = 0; iC < arrayFsCell.Length && cpcFound == null; ++iC)
                {
                    if (arrayFsCell[iC] == IntPtr.Zero)
                        //  paginated case - cell may be null
                        continue;

                    var cpc = (CellParaClient)PtsContext.HandleToObject(arrayFsCell[iC]);
                    var rect = cpc.Rect;

                    if (u >= rect.u && u <= rect.u + rect.du &&
                        v >= rect.v && v <= rect.v + rect.dv)
                    {
                        cpcFound = cpc;
                    }
                    else if (snapToText)
                    {
                        var du = Math.Min(Math.Abs(rect.u - u), Math.Abs(rect.u + rect.du - u));
                        var dv = Math.Min(Math.Abs(rect.v - v), Math.Abs(rect.v + rect.dv - v));

                        if (du + dv < iClosestDistance)
                        {
                            iClosestDistance = du + dv;
                            cpcClosest = cpc;
                        }
                    }
                }
            }

        if (snapToText && cpcFound == null) cpcFound = cpcClosest;

        return cpcFound;
    }


    internal ReadOnlyCollection<ParagraphResult> GetChildrenParagraphResults(out bool hasTextContent)
    {
        var mbpInfo = MbpInfo.FromElement(TableParagraph.Element,
            TableParagraph.StructuralCache.TextFormatterHost.PixelsPerDip);
        if (ThisFlowDirection != PageFlowDirection) mbpInfo.MirrorBP();

        var tableContentRect = GetTableContentRect(mbpInfo).FromTextDpi();
        var rowTop = tableContentRect.Y;
        var rowRect = tableContentRect;
        hasTextContent = false;

        List<ParagraphResult> rowParagraphResults = new(0);

        if (QueryTableDetails(out var arrayTableRowDesc, out var fskupdTable, out var rectTable))
            for (var iR = 0; iR < arrayTableRowDesc.Length; ++iR)
            {
                var rowParagraph = (RowParagraph)PtsContext.HandleToObject(arrayTableRowDesc[iR].fsnmRow);

                rowRect.Y = rowTop;
                rowRect.Height = GetActualRowHeight(arrayTableRowDesc, iR, mbpInfo);
                RowParagraphResult rowParagraphResult = new(this, iR, rowRect, rowParagraph);
                if (rowParagraphResult.HasTextContent) hasTextContent = true;
                rowParagraphResults.Add(rowParagraphResult);

                rowTop += rowRect.Height; // Adjust for top of next row
            }

        return new ReadOnlyCollection<ParagraphResult>(rowParagraphResults);
    }

    internal ReadOnlyCollection<ParagraphResult> GetChildrenParagraphResultsForRow(int rowIndex,
        out bool hasTextContent)
    {
        List<ParagraphResult> cellParagraphResults = new(0);
        hasTextContent = false;

        if (QueryTableDetails(out var arrayTableRowDesc, out var fskupdTable, out var rectTable))
        {
            QueryRowDetails(
                arrayTableRowDesc[rowIndex].pfstablerow,
                out var arrayFsCell,
                out var arrayUpdate,
                out var arrayTableCellMerge);

            for (var iC = 0; iC < arrayFsCell.Length; ++iC)
                if (arrayFsCell[iC] != IntPtr.Zero &&
                    (rowIndex == 0 ||
                     (arrayTableCellMerge[iC] != PTS.FSTABLEKCELLMERGE.fskcellmergeMiddle &&
                      arrayTableCellMerge[iC] != PTS.FSTABLEKCELLMERGE.fskcellmergeLast)
                    )
                   )
                {
                    var cpc = (CellParaClient)PtsContext.HandleToObject(arrayFsCell[iC]);
                    var cellParagraphResult = cpc.CreateParagraphResult();
                    if (cellParagraphResult.HasTextContent) hasTextContent = true;
                    cellParagraphResults.Add(cellParagraphResult);
                }
        }

        return new ReadOnlyCollection<ParagraphResult>(cellParagraphResults);
    }

    internal ReadOnlyCollection<ParagraphResult> GetParagraphsFromPoint(Point point, bool snapToText)
    {
        var cpc = GetCellParaClientFromPoint(point, snapToText);

        List<ParagraphResult> listResults = new(0);

        if (cpc != null) listResults.Add(cpc.CreateParagraphResult());

        return new ReadOnlyCollection<ParagraphResult>(listResults);
    }

    internal ReadOnlyCollection<ParagraphResult> GetParagraphsFromPosition(ITextPointer position)
    {
        var cpc = GetCellParaClientFromPosition(position);

        List<ParagraphResult> listResults = new(0);

        if (cpc != null) listResults.Add(cpc.CreateParagraphResult());

        return new ReadOnlyCollection<ParagraphResult>(listResults);
    }

    internal Geometry GetTightBoundingGeometryFromTextPositions(ITextPointer startPosition, ITextPointer endPosition,
        Rect visibleRect)
    {
        Debug.Assert(TableParagraph.Table != null
                     && CalculatedColumns != null);

        Geometry geometry = null;


        if (QueryTableDetails(out var arrayTableRowDesc, out var fskupdTable, out var rectTable))
        {
            var passedEndPosition = false;

            for (var iR = 0; iR < arrayTableRowDesc.Length && !passedEndPosition; ++iR)
            {
                QueryRowDetails(
                    arrayTableRowDesc[iR].pfstablerow,
                    out var arrayFsCell,
                    out var arrayUpdate,
                    out var arrayTableCellMerge);

                for (var iC = 0; iC < arrayFsCell.Length; ++iC)
                {
                    if (arrayFsCell[iC] == IntPtr.Zero)
                        //  paginated case - cell may be null
                        continue;

                    var cpc = (CellParaClient)PtsContext.HandleToObject(arrayFsCell[iC]);

                    if (endPosition.CompareTo(cpc.Cell.ContentStart) <= 0)
                    {
                        //  remember that at least one cell in this row starts after the range's end.
                        //  in this case it is safe to break after this whole row is processed.
                        //  Note: can not break right away because cells in arrayFsCell come not
                        //  necessarily in backing store (cp) order.
                        passedEndPosition = true;
                    }
                    else
                    {
                        if (startPosition.CompareTo(cpc.Cell.ContentEnd) <= 0)
                        {
                            var cellGeometry =
                                cpc.GetTightBoundingGeometryFromTextPositions(startPosition, endPosition, visibleRect);
                            CaretElement.AddGeometry(ref geometry, cellGeometry);
                        }
                    }
                }
            }
        }

        if (geometry != null) geometry = Geometry.Combine(geometry, Visual.Clip, GeometryCombineMode.Intersect, null);
        return geometry;
    }

    internal CellParaClient GetCellParaClientFromPosition(ITextPointer position)
    {
        Debug.Assert(TableParagraph.Table != null
                     && CalculatedColumns != null);


        if (QueryTableDetails(out var arrayTableRowDesc, out var fskupdTable, out var rectTable))
            for (var iR = 0; iR < arrayTableRowDesc.Length; ++iR)
            {
                QueryRowDetails(
                    arrayTableRowDesc[iR].pfstablerow,
                    out var arrayFsCell,
                    out var arrayUpdate,
                    out var arrayTableCellMerge);

                for (var iC = 0; iC < arrayFsCell.Length; ++iC)
                {
                    if (arrayFsCell[iC] == IntPtr.Zero)
                        //  paginated case - cell may be null
                        continue;

                    var cpc = (CellParaClient)PtsContext.HandleToObject(arrayFsCell[iC]);

                    if (position.CompareTo(cpc.Cell.ContentStart) >= 0 && position.CompareTo(cpc.Cell.ContentEnd) <= 0)
                        return cpc;
                }
            }

        return null;
    }


    internal CellParaClient GetCellAbove(double suggestedX, int rowGroupIndex, int rowIndex)
    {
        Debug.Assert(TableParagraph.Table != null
                     && CalculatedColumns != null);

        var suggestedU = TextDpi.ToTextDpi(suggestedX);

        if (QueryTableDetails(out var arrayTableRowDesc, out var fskupdTable, out var rectTable))
        {
            var mbp = MbpInfo.FromElement(TableParagraph.Element,
                TableParagraph.StructuralCache.TextFormatterHost.PixelsPerDip);

            for (var iR = arrayTableRowDesc.Length - 1; iR >= 0; --iR)
            {
                QueryRowDetails(
                    arrayTableRowDesc[iR].pfstablerow,
                    out var arrayFsCell,
                    out var arrayUpdate,
                    out var arrayTableCellMerge);

                CellParaClient cpcClosest = null;
                var iClosestDistance = int.MaxValue;

                for (var iC = arrayFsCell.Length - 1; iC >= 0; --iC)
                {
                    if (arrayFsCell[iC] == IntPtr.Zero)
                        //  paginated case - cell may be null
                        continue;

                    var cpc = (CellParaClient)PtsContext.HandleToObject(arrayFsCell[iC]);

                    // Check if bottom row of cell is less than row index for moving up.

                    var cellBottomIndex = cpc.Cell.RowIndex + cpc.Cell.RowSpan - 1;
                    if ((cellBottomIndex < rowIndex && cpc.Cell.RowGroupIndex == rowGroupIndex) ||
                        cpc.Cell.RowGroupIndex < rowGroupIndex
                       )
                    {
                        if (suggestedU >= cpc.Rect.u && suggestedU <= cpc.Rect.u + cpc.Rect.du) return cpc;
                        // Else record it, and return it if we find nothing better for this row.

                        var iDistance = Math.Abs(cpc.Rect.u + cpc.Rect.du / 2 - suggestedU);

                        if (iDistance < iClosestDistance)
                        {
                            iClosestDistance = iDistance;
                            cpcClosest = cpc;
                        }
                    }
                }

                if (cpcClosest != null) return cpcClosest;
            }
        }

        return null;
    }

    internal CellParaClient GetCellBelow(double suggestedX, int rowGroupIndex, int rowIndex)
    {
        Debug.Assert(TableParagraph.Table != null
                     && CalculatedColumns != null);

        var suggestedU = TextDpi.ToTextDpi(suggestedX);

        if (QueryTableDetails(out var arrayTableRowDesc, out var fskupdTable, out var rectTable))
            for (var iR = 0; iR < arrayTableRowDesc.Length; ++iR)
            {
                QueryRowDetails(
                    arrayTableRowDesc[iR].pfstablerow,
                    out var arrayFsCell,
                    out var arrayUpdate,
                    out var arrayTableCellMerge);

                CellParaClient cpcClosest = null;
                var iClosestDistance = int.MaxValue;

                for (var iC = arrayFsCell.Length - 1; iC >= 0; --iC)
                {
                    if (arrayFsCell[iC] == IntPtr.Zero)
                        //  paginated case - cell may be null
                        continue;

                    var cpc = (CellParaClient)PtsContext.HandleToObject(arrayFsCell[iC]);

                    if ((cpc.Cell.RowIndex > rowIndex && cpc.Cell.RowGroupIndex == rowGroupIndex) ||
                        cpc.Cell.RowGroupIndex > rowGroupIndex
                       )
                    {
                        if (suggestedU >= cpc.Rect.u && suggestedU <= cpc.Rect.u + cpc.Rect.du) return cpc;

                        // Else record it and report it if we find nothing better in this row.
                        var iDistance = Math.Abs(cpc.Rect.u + cpc.Rect.du / 2 - suggestedU);

                        if (iDistance < iClosestDistance)
                        {
                            iClosestDistance = iDistance;
                            cpcClosest = cpc;
                        }
                    }
                }

                if (cpcClosest != null) return cpcClosest;
            }

        return null;
    }


    internal CellInfo GetCellInfoFromPoint(Point point)
    {
        var cpc = GetCellParaClientFromPoint(point, true);

        if (cpc != null) return new CellInfo(this, cpc);

        return null;
    }

    internal Rect GetRectangleFromRowEndPosition(ITextPointer position)
    {
        Debug.Assert(TableParagraph.Table != null
                     && CalculatedColumns != null);


        if (QueryTableDetails(out var arrayTableRowDesc, out var fskupdTable, out var rectTable))
        {
            var vrCur = GetTableOffsetFirstRowTop() + rectTable.v;

            for (var iR = 0; iR < arrayTableRowDesc.Length; ++iR)
            {
                var row = ((RowParagraph)PtsContext.HandleToObject(arrayTableRowDesc[iR].fsnmRow)).Row;

                if (((TextPointer)position).CompareTo(row.ContentEnd) == 0)
                    return new Rect(TextDpi.FromTextDpi(rectTable.u + rectTable.du),
                        TextDpi.FromTextDpi(vrCur),
                        1.0,
                        TextDpi.FromTextDpi(arrayTableRowDesc[iR].u.dvrRow));

                vrCur += arrayTableRowDesc[iR].u.dvrRow;
            }
        }

        // Valid row end position should have been specified.
        Debug.Assert(false);

        return System.Windows.Rect.Empty;
    }


    internal void AutofitTable(
        uint fswdirTrack, // IN:  direction of Track
        int durAvailableSpace, // IN:  available space (?)
        out int durTableWidth) // OUT: Table width after autofit. It is the same for all rows :)
    {
        Debug.Assert(Table != null);

        var availableSpace = TextDpi.FromTextDpi(durAvailableSpace);

        Autofit(availableSpace, out var tableWidth);
        durTableWidth = TextDpi.ToTextDpi(tableWidth);
    }

    internal void UpdAutofitTable(
        uint fswdirTrack, // IN:  direction of Track
        int durAvailableSpace, // IN:  available space (?)
        out int durTableWidth, // OUT: Table width after autofit.
        out int fNoChangeInCellWidths) // OUT:
    {
        Debug.Assert(Table != null);

        var availableSpace = TextDpi.FromTextDpi(durAvailableSpace);
        fNoChangeInCellWidths = Autofit(availableSpace, out var tableWidth);
        durTableWidth = TextDpi.ToTextDpi(tableWidth);
    }


    internal int Autofit(double availableWidth, out double tableWidth)
    {
        var ret = PTS.True;

        ValidateCalculatedColumns();

        if (!DoubleUtil.AreClose(availableWidth, AutofitWidth))
            ret = ValidateTableWidths(availableWidth, out tableWidth);
        else
            tableWidth = _previousTableWidth;

        AutofitWidth = availableWidth;
        _previousTableWidth = tableWidth;

        return ret;
    }


    private void UpdateChunkInfo(PTS.FSTABLEROWDESCRIPTION[] arrayTableRowDesc)
    {
        var rowParagraph = (RowParagraph)PtsContext.HandleToObject(arrayTableRowDesc[0].fsnmRow);
        var row = rowParagraph.Row;

        PTS.Validate(PTS.FsQueryTableObjRowDetails(
            PtsContext.Context,
            arrayTableRowDesc[0].pfstablerow,
            out var tableRowDetails));

        _isFirstChunk = tableRowDetails.fskboundaryAbove == PTS.FSKTABLEROWBOUNDARY.fsktablerowboundaryOuter &&
                        row.Index == 0 && Table.IsFirstNonEmptyRowGroup(row.RowGroup.Index);

        row = ((RowParagraph)PtsContext.HandleToObject(arrayTableRowDesc[^1].fsnmRow)).Row;

        PTS.Validate(PTS.FsQueryTableObjRowDetails(
            PtsContext.Context,
            arrayTableRowDesc[^1].pfstablerow,
            out tableRowDetails));

        _isLastChunk = tableRowDetails.fskboundaryBelow == PTS.FSKTABLEROWBOUNDARY.fsktablerowboundaryOuter &&
                       row.Index == row.RowGroup.Rows.Count - 1 && Table.IsLastNonEmptyRowGroup(row.RowGroup.Index);
    }


    private unsafe bool QueryTableDetails(
        out PTS.FSTABLEROWDESCRIPTION[] arrayTableRowDesc,
        out PTS.FSKUPDATE fskupdTable,
        out PTS.FSRECT rect)
    {
        PTS.Validate(PTS.FsQueryTableObjDetails(
            PtsContext.Context,
            _paraHandle,
            out var tableObjDetails));
        Debug.Assert(TableParagraph == (TableParagraph)PtsContext.HandleToObject(tableObjDetails.fsnmTable));

        fskupdTable = tableObjDetails.fskupdTableProper;
        rect = tableObjDetails.fsrcTableObj;

        PTS.Validate(PTS.FsQueryTableObjTableProperDetails(
            PtsContext.Context,
            tableObjDetails.pfstableProper,
            out var tableDetails));

        if (tableDetails.cRows == 0)
        {
            //  table has no rows (thus no content)
            arrayTableRowDesc = null;
            return false;
        }

        arrayTableRowDesc = new PTS.FSTABLEROWDESCRIPTION[tableDetails.cRows];

        fixed (PTS.FSTABLEROWDESCRIPTION* rgTableRowDesc = arrayTableRowDesc)
        {
            PTS.Validate(PTS.FsQueryTableObjRowList(
                PtsContext.Context,
                tableObjDetails.pfstableProper,
                tableDetails.cRows,
                rgTableRowDesc,
                out var cRowsActual));

            Debug.Assert(tableDetails.cRows == cRowsActual);
        }

        return true;
    }

    private unsafe void QueryRowDetails(
        IntPtr pfstablerow,
        out IntPtr[] arrayFsCell,
        out PTS.FSKUPDATE[] arrayUpdate,
        out PTS.FSTABLEKCELLMERGE[] arrayTableCellMerge)
    {
        PTS.Validate(PTS.FsQueryTableObjRowDetails(
            PtsContext.Context,
            pfstablerow,
            out var tableRowDetails));

        arrayUpdate = new PTS.FSKUPDATE[tableRowDetails.cCells];
        arrayFsCell = new IntPtr[tableRowDetails.cCells];
        arrayTableCellMerge = new PTS.FSTABLEKCELLMERGE[tableRowDetails.cCells];

        if (tableRowDetails.cCells > 0)
            fixed (PTS.FSKUPDATE* rgUpdate = arrayUpdate)
            {
                fixed (IntPtr* rgFsCell = arrayFsCell)
                {
                    fixed (PTS.FSTABLEKCELLMERGE* rgTableCellMerge = arrayTableCellMerge)
                    {
                        PTS.Validate(PTS.FsQueryTableObjCellList(
                            PtsContext.Context,
                            pfstablerow,
                            tableRowDetails.cCells,
                            rgUpdate,
                            rgFsCell,
                            rgTableCellMerge,
                            out var cCellsActual));

                        Debug.Assert(tableRowDetails.cCells == cCellsActual);
                    }
                }
            }
    }

    private void SynchronizeRowVisualsCollection(
        VisualCollection rowVisualsCollection,
        int firstIndex,
        TableRow row)
    {
        //  quick check to see if collection is already synchronized
        if (((RowVisual)rowVisualsCollection[firstIndex]).Row != row)
        {
            var lastIndex = firstIndex;
            var count = rowVisualsCollection.Count;

            while (++lastIndex < count)
            {
                var rowVisual = (RowVisual)rowVisualsCollection[lastIndex];
                if (rowVisual.Row == row) break;
            }

            rowVisualsCollection.RemoveRange(firstIndex, lastIndex - firstIndex);
        }
    }

    private void SynchronizeCellVisualsCollection(
        VisualCollection cellVisualsCollection,
        int firstIndex,
        Visual visual)
    {
        //  quick check to see if collection is already synchronized
        if (cellVisualsCollection[firstIndex] != visual)
        {
            var lastIndex = firstIndex;
            var count = cellVisualsCollection.Count;

            while (++lastIndex < count)
                if (cellVisualsCollection[lastIndex] == visual)
                    break;

            cellVisualsCollection.RemoveRange(firstIndex, lastIndex - firstIndex);
        }
    }

    private void ValidateRowVisualSimple(
        RowVisual rowVisual,
        IntPtr pfstablerow,
        PTS.FSKUPDATE fskupdRow,
        CalculatedColumn[] calculatedColumns)
    {
        VisualCollection cellVisualsCollection;
        int sourceIndex;

        QueryRowDetails(
            pfstablerow,
            out var arrayFsCell,
            out var arrayUpdate,
            out var arrayTableCellMerge);

        cellVisualsCollection = rowVisual.Children;
        sourceIndex = 0;

        for (var iC = 0; iC < arrayFsCell.Length; ++iC)
        {
            CellParaClient cellParaClient;
            double urCellOffset;
            PTS.FSKUPDATE fskupdCell;

            if ( //  paginated case - cell may be null
                arrayFsCell[iC] == IntPtr.Zero
                //  exclude hanging cells
                || arrayTableCellMerge[iC] == PTS.FSTABLEKCELLMERGE.fskcellmergeMiddle
                || arrayTableCellMerge[iC] == PTS.FSTABLEKCELLMERGE.fskcellmergeLast)
                continue;

            fskupdCell = arrayUpdate[iC] != PTS.FSKUPDATE.fskupdInherited
                ? arrayUpdate[iC]
                : fskupdRow;

            if (fskupdCell != PTS.FSKUPDATE.fskupdNoChange)
            {
                cellParaClient = (CellParaClient)PtsContext.HandleToObject(arrayFsCell[iC]);
                urCellOffset = calculatedColumns[cellParaClient.ColumnIndex].UrOffset;

                cellParaClient.ValidateVisual();

                if (fskupdCell == PTS.FSKUPDATE.fskupdNew
                    //  PTS bug is a suspect here - this is a temp workaround:
                    || VisualTreeHelper.GetParent(cellParaClient.Visual) == null)
                {
                    if (VisualTreeHelper.GetParent(cellParaClient.Visual) is Visual currentParent)
                    {
                        var parent = currentParent as ContainerVisual;
                        Invariant.Assert(parent != null, "parent should always derives from ContainerVisual");
                        parent.Children.Remove(cellParaClient.Visual);
                    }

                    cellVisualsCollection.Insert(sourceIndex, cellParaClient.Visual);
                }
                else
                {
                    Debug.Assert(cellParaClient.Visual != null
                                 //  If the check below fails, then PTS cheats by reporting "ChangInside" for
                                 //  a cell that in fact was re-Formatted.
                                 && VisualTreeHelper.GetParent(cellParaClient.Visual) != null);

                    SynchronizeCellVisualsCollection(cellVisualsCollection, sourceIndex, cellParaClient.Visual);
                }
            }

            sourceIndex++;
        }

        if (cellVisualsCollection.Count > sourceIndex)
            cellVisualsCollection.RemoveRange(
                sourceIndex,
                cellVisualsCollection.Count - sourceIndex);

#if DEBUGDEBUG
        for (int iC = 0, sourceIndex = 0; iC < arrayFsCell.Length; ++iC)
        {
            if (    arrayFsCell[iC] != IntPtr.Zero
                &&  arrayTableCellMerge[iC] != PTS.FSTABLEKCELLMERGE.fskcellmergeMiddle
                &&  arrayTableCellMerge[iC] != PTS.FSTABLEKCELLMERGE.fskcellmergeLast   )
            {
                CellParaClient cellParaClient = (CellParaClient)(PtsContext.HandleToObject(arrayFsCell[iC]));
                Debug.Assert(rowVisual.Children.IndexOf(cellParaClient.Visual) == sourceIndex);
                sourceIndex++;
            }
        }
#endif // DEBUGDEBUG
    }

    private void ValidateRowVisualComplex(
        RowVisual rowVisual,
        IntPtr pfstablerow,
        int tableColumnCount,
        PTS.FSKUPDATE fskupdRow,
        CalculatedColumn[] calculatedColumns)
    {
        CellParaClientEntry[] arrayCellParaClients;
        VisualCollection cellVisualsCollection;
        int sourceIndex;

        QueryRowDetails(
            pfstablerow,
            out var arrayFsCell,
            out var arrayUpdate,
            out var arrayTableCellMerge);

        //  arrayFsCell lists cells in order different from one we want to maintain in visual collection.
        //  before going to update visual collection it is necessary to reorder ascending by cell's column index.
        //  knowing the following facts:
        //  * total number of columns the row holds (including row spanned cells from previous rows) less or equal to tableColumnCount;
        //  * total number of cells (including row spanned cells from previous rows) is less or equal to tableColumnCount;
        //  * cells do not overlap - no two cells have the same column index;
        //  * cells' column indices fall into the range [0, tableColumnCount - 1];
        //  it is possible to write custom and optimized sorting routine:
        //  * iterate through arrayFsCell;
        //  * for each item record its CellParaClient value into arrayCellParaClients[CellParaClient.ColumnIndex];
        //  once complete, arrayCellParaClients will contain CellParaClients in correct order. some entries however will be null
        //  due to potential column spanning of cells.
        arrayCellParaClients = new CellParaClientEntry[tableColumnCount];

        for (var iC = 0; iC < arrayFsCell.Length; ++iC)
        {
            CellParaClient cellParaClient;
            PTS.FSKUPDATE fskupdCell;
            int columnIndex;

            if (arrayFsCell[iC] == IntPtr.Zero)
                //  paginated case - cell may be null
                continue;

            fskupdCell = arrayUpdate[iC] != PTS.FSKUPDATE.fskupdInherited
                ? arrayUpdate[iC]
                : fskupdRow;

            cellParaClient = (CellParaClient)PtsContext.HandleToObject(arrayFsCell[iC]);
            columnIndex = cellParaClient.ColumnIndex;
            arrayCellParaClients[columnIndex].cellParaClient = cellParaClient;
            arrayCellParaClients[columnIndex].fskupdCell = fskupdCell;
        }

        cellVisualsCollection = rowVisual.Children;
        sourceIndex = 0;

        for (var columnIndex = 0; columnIndex < arrayCellParaClients.Length; ++columnIndex)
        {
            CellParaClient cellParaClient;
            double urCellOffset;
            PTS.FSKUPDATE fskupdCell;

            cellParaClient = arrayCellParaClients[columnIndex].cellParaClient;
            if (cellParaClient == null)
                //  paginated case - cell may be null
                continue;

            fskupdCell = arrayCellParaClients[columnIndex].fskupdCell;

            if (fskupdCell != PTS.FSKUPDATE.fskupdNoChange)
            {
                urCellOffset = calculatedColumns[columnIndex].UrOffset;
                cellParaClient.ValidateVisual();

                if (fskupdCell == PTS.FSKUPDATE.fskupdNew)
                {
                    cellVisualsCollection.Insert(sourceIndex, cellParaClient.Visual);
                }
                else
                {
                    Debug.Assert(cellParaClient.Visual != null
                                 //  If the check below fails, then PTS cheats by reporting "ChangInside" for
                                 //  a cell that in fact was re-Formatted.
                                 && VisualTreeHelper.GetParent(cellParaClient.Visual) != null);

                    SynchronizeCellVisualsCollection(cellVisualsCollection, sourceIndex, cellParaClient.Visual);
                }
            }

            sourceIndex++;
        }

        if (cellVisualsCollection.Count > sourceIndex)
            cellVisualsCollection.RemoveRange(
                sourceIndex,
                cellVisualsCollection.Count - sourceIndex);

#if DEBUGDEBUG
        for (int columnIndex = 0, sourceIndex = 0; columnIndex < arrayCellParaClients.Length; ++columnIndex)
        {
            CellParaClient cellParaClient = arrayCellParaClients[columnIndex].cellParaClient;
            if (cellParaClient != null)
            {
                Debug.Assert(rowVisual.Children.IndexOf(cellParaClient.Visual) == sourceIndex);
                sourceIndex++;
            }
        }
#endif // DEBUGDEBUG
    }

    private void DrawColumnBackgrounds(DrawingContext dc, Rect tableContentRect)
    {
        var columnStart = tableContentRect.X;
        var colRect = tableContentRect;
        Brush columnBackgroundBrush;

        if (ThisFlowDirection != PageFlowDirection)
            for (var iC = CalculatedColumns.Length - 1; iC >= 0; iC--)
            {
                columnBackgroundBrush = iC < Table.Columns.Count
                    ? Table.Columns[iC].Background
                    : null;

                colRect.Width = CalculatedColumns[iC].DurWidth + Table.InternalCellSpacing;

                if (columnBackgroundBrush != null)
                {
                    colRect.X = columnStart;
                    dc.DrawRectangle(columnBackgroundBrush, null, colRect);
                }

                columnStart += colRect.Width;
            }
        else
            for (var iC = 0; iC < CalculatedColumns.Length; iC++)
            {
                columnBackgroundBrush = iC < Table.Columns.Count
                    ? Table.Columns[iC].Background
                    : null;

                colRect.Width = CalculatedColumns[iC].DurWidth + Table.InternalCellSpacing;

                if (columnBackgroundBrush != null)
                {
                    colRect.X = columnStart;
                    dc.DrawRectangle(columnBackgroundBrush, null, colRect);
                }

                columnStart += colRect.Width;
            }
    }

    private double GetActualRowHeight(PTS.FSTABLEROWDESCRIPTION[] arrayTableRowDesc, int rowIndex, MbpInfo mbpInfo)
    {
        var dvAdjustment = 0;

        if (IsFirstChunk && rowIndex == 0) dvAdjustment = -mbpInfo.BPTop;

        if (IsLastChunk && rowIndex == arrayTableRowDesc.Length - 1) dvAdjustment = -mbpInfo.BPBottom;

        return TextDpi.FromTextDpi(arrayTableRowDesc[rowIndex].u.dvrRow + dvAdjustment);
    }

    private void DrawRowGroupBackgrounds(DrawingContext dc, PTS.FSTABLEROWDESCRIPTION[] arrayTableRowDesc,
        Rect tableContentRect, MbpInfo mbpInfo)
    {
        var rowGroupTop = tableContentRect.Y;
        double rowGroupHeight = 0;
        var rowRect = tableContentRect;
        Brush rowGroupBackgroundBrush;

        if (arrayTableRowDesc.Length > 0)
        {
            var row = ((RowParagraph)PtsContext.HandleToObject(arrayTableRowDesc[0].fsnmRow)).Row;
            var tableRowGroup = row.RowGroup;

            for (var iR = 0; iR < arrayTableRowDesc.Length; ++iR)
            {
                row = ((RowParagraph)PtsContext.HandleToObject(arrayTableRowDesc[iR].fsnmRow)).Row;

                if (tableRowGroup != row.RowGroup)
                {
                    rowGroupBackgroundBrush = (Brush)tableRowGroup.GetValue(TextElement.BackgroundProperty);

                    if (rowGroupBackgroundBrush != null)
                    {
                        rowRect.Y = rowGroupTop;
                        rowRect.Height = rowGroupHeight;
                        dc.DrawRectangle(rowGroupBackgroundBrush, null, rowRect);
                    }

                    rowGroupTop += rowGroupHeight;
                    tableRowGroup = row.RowGroup;
                    rowGroupHeight = GetActualRowHeight(arrayTableRowDesc, iR, mbpInfo);
                }
                else
                {
                    rowGroupHeight += GetActualRowHeight(arrayTableRowDesc, iR, mbpInfo);
                }
            }

            rowGroupBackgroundBrush = (Brush)tableRowGroup.GetValue(TextElement.BackgroundProperty);
            if (rowGroupBackgroundBrush != null)
            {
                rowRect.Y = rowGroupTop;
                rowRect.Height = rowGroupHeight;
                dc.DrawRectangle(rowGroupBackgroundBrush, null, rowRect);
            }
        }
    }

    private void DrawRowBackgrounds(DrawingContext dc, PTS.FSTABLEROWDESCRIPTION[] arrayTableRowDesc,
        Rect tableContentRect, MbpInfo mbpInfo)
    {
        var rowTop = tableContentRect.Y;
        var rowRect = tableContentRect;

        for (var iR = 0; iR < arrayTableRowDesc.Length; ++iR)
        {
            var row = ((RowParagraph)PtsContext.HandleToObject(arrayTableRowDesc[iR].fsnmRow)).Row;
            var rowBackgroundBrush = (Brush)row.GetValue(TextElement.BackgroundProperty);

            rowRect.Y = rowTop;
            rowRect.Height = GetActualRowHeight(arrayTableRowDesc, iR, mbpInfo);

            if (rowBackgroundBrush != null) dc.DrawRectangle(rowBackgroundBrush, null, rowRect);

            rowTop += rowRect.Height; // Adjust for top of next row
        }
    }

    private void ValidateCalculatedColumns()
    {
        double totalPadding;
        var columns = Table.ColumnCount;

        if (CalculatedColumns == null)
        {
            CalculatedColumns = new CalculatedColumn[columns];
        }
        else if (CalculatedColumns.Length != columns)
        {
            var newCalculatedColumns = new CalculatedColumn[columns];

            Array.Copy(
                CalculatedColumns,
                newCalculatedColumns,
                Math.Min(CalculatedColumns.Length, columns));

            CalculatedColumns = newCalculatedColumns;
        }

        if (CalculatedColumns.Length > 0)
        {
            var i = 0;

            while (i < CalculatedColumns.Length && i < Table.Columns.Count)
            {
                CalculatedColumns[i].UserWidth = Table.Columns[i].Width;
                i++;
            }

            while (i < CalculatedColumns.Length)
            {
                CalculatedColumns[i].UserWidth = TableColumn.DefaultWidth;
                i++;
            }
        }

        _durMinWidth = _durMaxWidth = 0;

        for (var i = 0; i < CalculatedColumns.Length; ++i)
        {
            switch (CalculatedColumns[i].UserWidth.GridUnitType)
            {
                case GridUnitType.Auto:
                    //  cell does not support min max.
                    //  assign some numbers here.
                    CalculatedColumns[i].ValidateAuto(1.0, 10e5);
                    break;

                case GridUnitType.Star:
                    CalculatedColumns[i].ValidateAuto(1.0, 10e5);
                    break;

                case GridUnitType.Pixel:
                    CalculatedColumns[i].ValidateAuto(
                        CalculatedColumns[i].UserWidth.Value,
                        CalculatedColumns[i].UserWidth.Value);
                    break;

                default:
                    Debug.Fail("Unsupported unit type");
                    break;
            }

            _durMinWidth += CalculatedColumns[i].DurMinWidth;
            _durMaxWidth += CalculatedColumns[i].DurMaxWidth;
        }

        // Use durAvailable as width limit for MBP, and MaxWidth as height limit since height values will not be used
        var mbpInfo = MbpInfo.FromElement(Paragraph.Element, Paragraph.StructuralCache.TextFormatterHost.PixelsPerDip);

        totalPadding = Table.InternalCellSpacing * Table.ColumnCount + mbpInfo.Margin.Left + mbpInfo.Border.Left +
                       mbpInfo.Padding.Left + mbpInfo.Padding.Right + mbpInfo.Border.Right + mbpInfo.Margin.Right;
        _durMinWidth += totalPadding;
        _durMaxWidth += totalPadding;
    }

    private int ValidateTableWidths(double durAvailableWidth, out double durTableWidth)
    {
        var exactWidth = false; //  assume that width should never be "exact"
        double durAbsoluteMin, durAbsoluteMax; //  sum of min and max for all user absolute specified columns
        double durScalableMin; //  sum if min for all user percent specified columns
        double durAutoMin, durAutoMax; //  sum of min and max for all non-specified columns
        double mul, div, fP;
        double iPercent, iP;
        double durAbsoluteWidths; //  calculated sum of widths for all absolute columns
        double durAbsoluteAndAutoWidths; //  calculated sum of widths for all non-scalable columns
        double durAutoWidths; //  calculated sum of widths for all non-specified columns
        bool fUseMax = false, fUseMin = false, fUseMaxMax = false;
        bool fUseUserMax = false, fUseUserMin = false, fUseUserMaxMax = false;
        bool fSubtract = false, fUserSubtract = false;
        double durTableUserWidth;
        var cellSpacing = Table.InternalCellSpacing;
        // Use durAvailable for MBP width limits and MaxWidth for height limits. Height values are not used in this calculation.
        var mbpInfo = MbpInfo.FromElement(Paragraph.Element, Paragraph.StructuralCache.TextFormatterHost.PixelsPerDip);

        var durTotalPadding = cellSpacing * Table.ColumnCount + TextDpi.FromTextDpi(mbpInfo.MBPLeft + mbpInfo.MBPRight);
        var ptsNoWidthChanges = PTS.True;

        // initialize output
        durTableWidth = 0;

        //
        // first calc sum of known percent, absolute and auto widths up
        //
        iPercent = 0;
        durAbsoluteMin = durAbsoluteMax = 0;
        durScalableMin = 0;
        durAutoMin = durAutoMax = 0;

        //
        // also keep track of the maxWidth/percent ratio necessary to
        // display the table with the columns at max width and the right
        // percent value
        //

        // Step 1 - Run through all of our calculated columns, and determine min and max widths (these widths do NOT include cell spacing)
        mul = 0;
        div = 1;
        for (var i = 0; i < CalculatedColumns.Length; ++i)
        {
            Debug.Assert(
                CalculatedColumns[i].UserWidth.GridUnitType is GridUnitType.Auto or GridUnitType.Star
                    or GridUnitType.Pixel, "Unexpected GridUnitType");
            if (CalculatedColumns[i].UserWidth.IsAuto)
            {
                Debug.Assert(0 <= CalculatedColumns[i].DurMinWidth && 0 <= CalculatedColumns[i].DurMaxWidth);
                durAutoMin += CalculatedColumns[i].DurMinWidth;
                durAutoMax += CalculatedColumns[i].DurMaxWidth;
            }
            else
            {
                if (CalculatedColumns[i].UserWidth.IsStar)
                {
                    iP = CalculatedColumns[i].UserWidth.Value;
                    if (iP < 0) iP = 0;

                    // check for over 100% overflow
                    if (iPercent + iP > 100)
                    {
                        iP = 100 - iPercent;
                        iPercent = 100;
                        CalculatedColumns[i].UserWidth = new GridLength(iP, GridUnitType.Star);
                    }
                    else
                    {
                        iPercent += iP;
                    }

                    if (iP == 0)
                        // non empty cell should get at least 1%
                        iP = 1;

                    // remember maxWidth/percentage ratio
                    if (CalculatedColumns[i].DurMaxWidth * div > iP * mul)
                    {
                        mul = CalculatedColumns[i].DurMaxWidth;
                        div = iP;
                    }

                    durScalableMin += CalculatedColumns[i].DurMinWidth;
                }
                else
                {
                    durAbsoluteMin += CalculatedColumns[i].DurMinWidth;
                    durAbsoluteMax += CalculatedColumns[i].DurMaxWidth;
                }
            }
        }

        // iP is what left from the 100%

        // Step 2 - Calculate table user width - This width includes all padding and is a percentage of durAvailableWidth or _durMinWidth / _durMaxWidth,
        // all three values include padding.

        iP = 100 - iPercent;
        Debug.Assert(0 < iP || DoubleUtil.IsZero(iP));
        if (exactWidth)
        {
            // have no choice - table's parent requires the width to be exact
            durTableUserWidth = durAvailableWidth;
            if (durTableUserWidth < _durMinWidth && !DoubleUtil.AreClose(durTableUserWidth, _durMinWidth))
                durTableUserWidth = _durMinWidth;
        }
        else if (0 < iPercent) // if user width is not given back calculate it from the maxWidth/percentage ratio
        {
            // check if the remaining user and normal columns are requiring bigger ratio
            if (0 < iP)
            {
                var tl = (durAbsoluteMax + durAutoMax) * div;
                var tr = iP * mul;

                // floating point (tl > tr)
                if (tl > tr && !DoubleUtil.AreClose(tl, tr))
                {
                    mul = durAbsoluteMax + durAutoMax;
                    div = iP;
                }
            }

            //
            // if there is percentage left or there are only percentage columns use the ratio
            // to back-calculate the table width
            //
            if (0 < iP || DoubleUtil.IsZero(durAbsoluteMax + durAutoMax))
            {
                durTableUserWidth = mul * 100 / div + durTotalPadding;

                // floating point (durTableUserWidth > durAvailableWidth)
                if (durTableUserWidth > durAvailableWidth && !DoubleUtil.AreClose(durTableUserWidth, durAvailableWidth))
                    durTableUserWidth = durAvailableWidth;
            }
            else
            {
                // otherwise use available width
                durTableUserWidth = durAvailableWidth;
            }

            // floating point (durTableUserWidth < _durMinWidth)
            if (durTableUserWidth < _durMinWidth && !DoubleUtil.AreClose(durTableUserWidth, _durMinWidth))
                durTableUserWidth = _durMinWidth;
        }
        else
        {
            // floating point (_durMaxWidth < durAvailableWidth)
            if (_durMaxWidth < durAvailableWidth && !DoubleUtil.AreClose(_durMaxWidth, durAvailableWidth))
                // use max value if that smaller the parent size
                durTableUserWidth = _durMaxWidth;
            // floating point (_durMinWidth > durAvailableWidth)
            else if (_durMinWidth > durAvailableWidth && !DoubleUtil.AreClose(_durMinWidth, durAvailableWidth))
                // have to use min if that is bigger the parent
                durTableUserWidth = _durMinWidth;
            else
                // use parent between min and max
                durTableUserWidth = durAvailableWidth;
        }

        // subtract padding width which contains border and cellspacing
        // floating point (durTableUserWidth >= durTotalPadding)

        // Step 3 - Remove padding - (REVIEW - Is this guaranteed?)
        if (durTableUserWidth > durTotalPadding || DoubleUtil.AreClose(durTableUserWidth, durTotalPadding))
            durTableUserWidth -= durTotalPadding;

        // floating point (0 < (durAutoMax + durAbsoluteMax))
        // Step 4 - Calculate the space for 'auto' sized columns.
        if (0 < durAutoMax + durAbsoluteMax && !DoubleUtil.IsZero(durAutoMax + durAbsoluteMax))
        {
            // cache width remaining for normal and user columns over percent columns (durAbsoluteAndAutoWidths)
            durAbsoluteAndAutoWidths = iP * durTableUserWidth / 100;

            // floating point (durAbsoluteAndAutoWidths < (durAbsoluteMin + durAutoMin))
            if (durAbsoluteAndAutoWidths < durAbsoluteMin + durAutoMin &&
                !DoubleUtil.AreClose(durAbsoluteAndAutoWidths, durAbsoluteMin + durAutoMin))
                durAbsoluteAndAutoWidths = durAbsoluteMin + durAutoMin;

            // floating point (durAbsoluteAndAutoWidths > (durTableUserWidth - durScalableMin))
            if (durAbsoluteAndAutoWidths > durTableUserWidth - durScalableMin &&
                !DoubleUtil.AreClose(durAbsoluteAndAutoWidths, durTableUserWidth - durScalableMin))
                durAbsoluteAndAutoWidths = durTableUserWidth - durScalableMin;
        }
        else
        {
            // all widths is for percent columns
            durAbsoluteAndAutoWidths = 0;
        }

        //
        // distribute remaining width amongst normal and user columns
        // first try to use max width for user columns and normal columns
        //
        // floating point (0 < durAbsoluteMax)
        if (0 < durAbsoluteMax && !DoubleUtil.IsZero(durAbsoluteMax))
        {
            durAbsoluteWidths = durAbsoluteMax;
            if (durAbsoluteWidths > durAbsoluteAndAutoWidths &&
                !DoubleUtil.AreClose(durAbsoluteWidths, durAbsoluteAndAutoWidths))
                durAbsoluteWidths = durAbsoluteAndAutoWidths;

            // floating point (0 < durAutoMax)
            if (0 < durAutoMax && !DoubleUtil.IsZero(durAutoMax))
            {
                durAutoWidths = durAutoMin;

                // floating point ((durAbsoluteWidths + durAutoWidths) <= durAbsoluteAndAutoWidths)
                if (durAbsoluteWidths + durAutoWidths < durAbsoluteAndAutoWidths ||
                    DoubleUtil.AreClose(durAbsoluteWidths + durAutoWidths, durAbsoluteAndAutoWidths))
                {
                    durAutoWidths = durAbsoluteAndAutoWidths - durAbsoluteWidths;
                }
                else
                {
                    durAbsoluteWidths = durAbsoluteMin;

                    // floating point ((durAbsoluteWidths + durAutoWidths) <= durAbsoluteAndAutoWidths)
                    if (durAbsoluteWidths + durAutoWidths < durAbsoluteAndAutoWidths ||
                        DoubleUtil.AreClose(durAbsoluteWidths + durAutoWidths, durAbsoluteAndAutoWidths))
                        durAbsoluteWidths = durAbsoluteAndAutoWidths - durAutoWidths;
                }
            }
            else
            {
                durAutoWidths = 0;

                // floating point (durAbsoluteWidths < durAbsoluteAndAutoWidths)
                if (durAbsoluteWidths < durAbsoluteAndAutoWidths &&
                    !DoubleUtil.AreClose(durAbsoluteWidths, durAbsoluteAndAutoWidths))
                    durAbsoluteWidths = durAbsoluteAndAutoWidths;
            }
        }
        else
        {
            durAbsoluteWidths = 0;

            // floating point (0 < durAutoMax)
            if (0 < durAutoMax && !DoubleUtil.IsZero(durAutoMax))
            {
                durAutoWidths = durAutoMin;

                // floating point (durAutoWidths < durAbsoluteAndAutoWidths)
                if (durAutoWidths < durAbsoluteAndAutoWidths &&
                    !DoubleUtil.AreClose(durAutoWidths, durAbsoluteAndAutoWidths))
                    durAutoWidths = durAbsoluteAndAutoWidths;
            }
            else
            {
                durAutoWidths = 0;
            }
        }

        // floating point (durAutoWidths > durAutoMax)
        if (durAutoWidths > durAutoMax && !DoubleUtil.AreClose(durAutoWidths, durAutoMax))
            fUseMaxMax = true;
        // floating point (durAutoWidths == durAutoMax)
        else if (DoubleUtil.AreClose(durAutoWidths, durAutoMax))
            fUseMax = true;
        // floating point (durAutoWidths == durAutoMin)
        else if (DoubleUtil.AreClose(durAutoWidths, durAutoMin))
            fUseMin = true;
        // floating point (durAutoWidths < durAutoMax)
        else if (durAutoWidths < durAutoMax && !DoubleUtil.AreClose(durAutoWidths, durAutoMax)) fSubtract = true;

        // floating point (durAbsoluteWidths > durAbsoluteMax)
        if (durAbsoluteWidths > durAbsoluteMax && !DoubleUtil.AreClose(durAbsoluteWidths, durAbsoluteMax))
            fUseUserMaxMax = true;
        // floating point (durAbsoluteWidths == durAbsoluteMax)
        else if (DoubleUtil.AreClose(durAbsoluteWidths, durAbsoluteMax))
            fUseUserMax = true;
        // floating point (durAbsoluteWidths == durAbsoluteMin)
        else if (DoubleUtil.AreClose(durAbsoluteWidths, durAbsoluteMin))
            fUseUserMin = true;
        // floating point (durAbsoluteWidths < durAbsoluteMax)
        else if (durAbsoluteWidths < durAbsoluteMax && !DoubleUtil.AreClose(durAbsoluteWidths, durAbsoluteMax))
            fUserSubtract = true;

        // calculate real percentage of percent columns in the table now using the final widths
        fP = 0 < durTableUserWidth
            ? 100 * (durTableUserWidth - durAbsoluteWidths - durAutoWidths) / durTableUserWidth
            : 0;

        var fAbsWidthsHaveFlex = !DoubleUtil.AreClose(durAbsoluteMax, durAbsoluteMin);

        // start with content area of table
        durTableWidth = TextDpi.FromTextDpi(mbpInfo.BPLeft);
        //
        // now go and calculate column widths by distributing the extra width over
        // the min width or subtracting the extra width from max
        //
        for (var i = 0; i < CalculatedColumns.Length; ++i)
        {
            if (CalculatedColumns[i].UserWidth.IsAuto)
            {
                // adjust normal column by adding to min or subtracting from max
                CalculatedColumns[i].DurWidth =
                    fSubtract
                        ? CalculatedColumns[i].DurMaxWidth -
                          (CalculatedColumns[i].DurMaxWidth - CalculatedColumns[i].DurMinWidth) *
                          (durAutoMax - durAutoWidths) / (durAutoMax - durAutoMin)
                        : fUseMaxMax
                            ? CalculatedColumns[i].DurMaxWidth + CalculatedColumns[i].DurMaxWidth *
                            (durAutoWidths - durAutoMax) / durAutoMax
                            : fUseMax
                                ? CalculatedColumns[i].DurMaxWidth
                                : fUseMin
                                    ? CalculatedColumns[i].DurMinWidth
                                    // floating point (0 < durAutoMax)
                                    : 0 < durAutoMax && !DoubleUtil.IsZero(durAutoMax)
                                        ? CalculatedColumns[i].DurMinWidth + CalculatedColumns[i].DurMaxWidth *
                                        (durAutoWidths - durAutoMin) / durAutoMax
                                        : 0;
            }
            else if (CalculatedColumns[i].UserWidth.IsStar)
            {
                //
                // if percent first calculate the width from the percent
                //
                durAbsoluteAndAutoWidths =
                    0 < iPercent
                        ? durTableUserWidth * (fP * CalculatedColumns[i].UserWidth.Value / iPercent) / 100
                        : 0;

                //
                // make sure it is over the min width
                //
                durAbsoluteAndAutoWidths -= CalculatedColumns[i].DurMinWidth;

                // floating point (durAbsoluteAndAutoWidths < 0)
                if (durAbsoluteAndAutoWidths < 0 && !DoubleUtil.IsZero(durAbsoluteAndAutoWidths))
                    durAbsoluteAndAutoWidths = 0;

                CalculatedColumns[i].DurWidth = CalculatedColumns[i].DurMinWidth + durAbsoluteAndAutoWidths;
            }
            else
            {
                Debug.Assert(CalculatedColumns[i].UserWidth.IsAbsolute);

                // adjust user column by adding to min or subtracting from max
                CalculatedColumns[i].DurWidth =
                    fUserSubtract
                        // table needs to be (durAbsoluteMax - durAbsoluteWidths) shorter, so subtract width
                        // from columns proportionally to (_calculatedColumns[i].DurMaxWidth - _calculatedColumns[i].DurMinWidth)
                        // But if all columns have DurMaxWidth==DurMinWidth (hence durAbsoluteMax == durAbsoluteMin),
                        // subtract proportionally to column.DurMaxWidth, to avoid divide-by-zero 
                        ? fAbsWidthsHaveFlex
                            ? CalculatedColumns[i].DurMaxWidth -
                              (CalculatedColumns[i].DurMaxWidth - CalculatedColumns[i].DurMinWidth) *
                              (durAbsoluteMax - durAbsoluteWidths) / (durAbsoluteMax - durAbsoluteMin)
                            : CalculatedColumns[i].DurMaxWidth - CalculatedColumns[i].DurMaxWidth *
                            (durAbsoluteMax - durAbsoluteWidths) / durAbsoluteMax
                        : fUseUserMaxMax
                            ? CalculatedColumns[i].DurMaxWidth + CalculatedColumns[i].DurMaxWidth *
                            (durAbsoluteWidths - durAbsoluteMax) / durAbsoluteMax
                            : fUseUserMax
                                ? CalculatedColumns[i].DurMaxWidth
                                : fUseUserMin
                                    ? CalculatedColumns[i].DurMinWidth
                                    // floating point (0 < durAbsoluteMax)
                                    : 0 < durAbsoluteMax && !DoubleUtil.IsZero(durAbsoluteMax)
                                        ? CalculatedColumns[i].DurMinWidth + CalculatedColumns[i].DurMaxWidth *
                                        (durAbsoluteWidths - durAbsoluteMin) / durAbsoluteMax
                                        : 0;
            }

            Debug.Assert(CalculatedColumns[i].DurMinWidth <= CalculatedColumns[i].DurMaxWidth);
            // Cells themselves are 1/2 cell spacing inside column
            CalculatedColumns[i].UrOffset = durTableWidth + cellSpacing / 2.0;

            durTableWidth += CalculatedColumns[i].DurWidth + cellSpacing; // Advance to next column

            if (CalculatedColumns[i].PtsWidthChanged == PTS.True) ptsNoWidthChanges = PTS.False;
        }

        durTableWidth += mbpInfo.Margin.Left + TextDpi.FromTextDpi(mbpInfo.MBPRight);

        return ptsNoWidthChanges;
    }

    private PTS.FSRECT GetTableContentRect(MbpInfo mbpInfo)
    {
        var calculatedBPTop = IsFirstChunk ? mbpInfo.BPTop : 0;
        var calculatedBPBottom = IsLastChunk ? mbpInfo.BPBottom : 0;

        return new PTS.FSRECT(_rect.u + mbpInfo.BPLeft,
            _rect.v + calculatedBPTop,
            Math.Max(_rect.du - (mbpInfo.BPRight + mbpInfo.BPLeft), 1),
            Math.Max(_rect.dv - calculatedBPBottom - calculatedBPTop, 1)
        );
    }

    private int GetTableOffsetFirstRowTop()
    {
        var mbp = MbpInfo.FromElement(TableParagraph.Element,
            TableParagraph.StructuralCache.TextFormatterHost.PixelsPerDip);

        return IsFirstChunk ? mbp.BPTop : 0;
    }


    private struct CellParaClientEntry
    {
        internal CellParaClient cellParaClient;
        internal PTS.FSKUPDATE fskupdCell;
    }
}