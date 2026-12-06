// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Media;
using MS.Internal.FontCache;
using TypeConverterHelper = System.Windows.Markup.TypeConverterHelper;

/*++
    Description:
        This class reprsents a table on the page
--*/

namespace System.Windows.Documents;

internal sealed class FixedSOMTable : FixedSOMPageElement
{
    private const double _minColumnWidth = 5; // empty columns narrower than this will be deleted
    private const double _minRowHeight = 10; //empty rows smaller than this will be deleted
    private int _LTRCount;

    private int _RTLCount;
    private int _numCols;

    public FixedSOMTable(FixedSOMPage page) : base(page)
    {
        _numCols = 0;
    }


    public override bool IsRTL => _RTLCount > _LTRCount;

    internal override FixedElement.ElementType[] ElementTypes =>
        [FixedElement.ElementType.Table, FixedElement.ElementType.TableRowGroup];

    internal bool IsEmpty
    {
        get
        {
            foreach (FixedSOMTableRow row in SemanticBoxes)
                if (!row.IsEmpty)
                    return false;

            return true;
        }
    }

    internal bool IsSingleCelled
    {
        get
        {
            if (SemanticBoxes.Count == 1)
            {
                var row = SemanticBoxes[0] as FixedSOMTableRow;
                Debug.Assert(row != null);
                return row.SemanticBoxes.Count == 1;
            }

            return false;
        }
    }


#if DEBUG
    public override void Render(DrawingContext dc, string label, DrawDebugVisual debugVisual)
    {
        Pen pen = new(Brushes.Green, 5);
        var rect = _boundingRect;
        dc.DrawRectangle(null, pen, rect);

        FormattedText ft = new(label,
            TypeConverterHelper.InvariantEnglishUS,
            FlowDirection.LeftToRight,
            new Typeface("Courier New"),
            20,
            Brushes.Blue,
            Util.PixelsPerDip);
        Point labelLocation = new(rect.Left - 25, (rect.Bottom + rect.Top) / 2 - 10);
        //  dc.DrawText(ft, labelLocation);            

        for (var i = 0; i < _semanticBoxes.Count; i++) _semanticBoxes[i].Render(dc, $"{label} {i}", debugVisual);
    }
#endif
    public void AddRow(FixedSOMTableRow row)
    {
        Add(row);
        var colCount = row.SemanticBoxes.Count;
        if (colCount > _numCols) _numCols = colCount;
    }

    public bool AddContainer(FixedSOMContainer container)
    {
        var bounds = container.BoundingRect;


        //Allow couple pixels margin
        var verticalOverlap = bounds.Height * 0.2;
        var horizontalOverlap = bounds.Width * 0.2;
        bounds.Inflate(-horizontalOverlap, -verticalOverlap);

        if (BoundingRect.Contains(bounds))
            foreach (FixedSOMTableRow row in SemanticBoxes)
                if (row.BoundingRect.Contains(bounds))
                    foreach (FixedSOMTableCell cell in row.SemanticBoxes)
                        if (cell.BoundingRect.Contains(bounds))
                        {
                            cell.AddContainer(container);
                            if (container is FixedSOMFixedBlock block)
                            {
                                if (block.IsRTL)
                                    _RTLCount++;
                                else
                                    _LTRCount++;
                            }

                            return true;
                        }

        return false;
    }


    public override void SetRTFProperties(FixedElement element)
    {
        if (element.Type == typeof(Table)) element.SetValue(Table.CellSpacingProperty, 0.0);
    }


    internal void DeleteEmptyRows()
    {
        for (var i = 0; i < SemanticBoxes.Count;)
        {
            var row = SemanticBoxes[i] as FixedSOMTableRow;
            Debug.Assert(row != null);
            if (row != null && row.IsEmpty && row.BoundingRect.Height < _minRowHeight)
                SemanticBoxes.RemoveAt(i);
            else
                i++;
        }
    }

    //Deletes an entire column if its empty
    //Sets column spans

    internal void DeleteEmptyColumns()
    {
        var nRows = SemanticBoxes.Count;
        var indexInRow = new int[nRows];

        while (true)
        {
            var nextCol = double.MaxValue;
            var deleteCol = true;
            int r;
            for (r = 0; r < nRows; r++)
            {
                var row = (FixedSOMTableRow)SemanticBoxes[r];
                var idx = indexInRow[r];
                FixedSOMTableCell cell;

                deleteCol = deleteCol && idx < row.SemanticBoxes.Count;
                if (deleteCol)
                {
                    cell = (FixedSOMTableCell)row.SemanticBoxes[idx];
                    // is empty?
                    deleteCol = cell.IsEmpty && cell.BoundingRect.Width < _minColumnWidth;
                }

                // where does next column start?
                if (idx + 1 < row.SemanticBoxes.Count)
                {
                    cell = (FixedSOMTableCell)row.SemanticBoxes[idx + 1];
                    var cellStart = cell.BoundingRect.Left;

                    if (cellStart < nextCol)
                    {
                        if (nextCol != double.MaxValue)
                            // can't delete colums where not all have same width
                            deleteCol = false;
                        nextCol = cellStart;
                    }
                    else if (cellStart > nextCol)
                    {
                        deleteCol = false;
                    }
                }
            }

            if (deleteCol)
            {
                for (r = 0; r < nRows; r++)
                {
                    var row = (FixedSOMTableRow)SemanticBoxes[r];
                    row.SemanticBoxes.RemoveAt(indexInRow[r]);
                }

                if (nextCol == double.MaxValue) break;

                continue;
            }

            // are we done?
            if (nextCol == double.MaxValue) break;
            // increment ColumnSpans, indexInRow
            for (r = 0; r < nRows; r++)
            {
                var row = (FixedSOMTableRow)SemanticBoxes[r];
                var idx = indexInRow[r];
                if (idx + 1 < row.SemanticBoxes.Count && row.SemanticBoxes[idx + 1].BoundingRect.Left == nextCol)
                    indexInRow[r] = idx + 1;
                else
                    ((FixedSOMTableCell)row.SemanticBoxes[idx]).ColumnSpan++;
            }
        }
    }
}