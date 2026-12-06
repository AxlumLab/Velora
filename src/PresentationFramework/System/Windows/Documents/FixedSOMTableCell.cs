// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Media;

/*++
    Description:
        This class reprsents a table cell on the page. Objects of this class would contain
        several FixedBlocks, Images etc. that fit within the cell boundaries
--*/

namespace System.Windows.Documents;

internal sealed class FixedSOMTableCell : FixedSOMContainer
{
    private bool _containsTable;

    public FixedSOMTableCell(double left, double top, double right, double bottom)
    {
        _boundingRect = new Rect(new Point(left, top), new Point(right, bottom));
        _containsTable = false;
        ColumnSpan = 1;
    }


    internal override FixedElement.ElementType[] ElementTypes => [FixedElement.ElementType.TableCell];

    internal bool IsEmpty
    {
        get
        {
            foreach (FixedSOMContainer container in SemanticBoxes)
            {
                if (container is FixedSOMTable table && !table.IsEmpty) return false;
                if (container is FixedSOMFixedBlock block && !block.IsWhiteSpace) return false;
            }

            return true;
        }
    }

    internal int ColumnSpan { get; set; }


#if DEBUG
    public override void Render(DrawingContext dc, string label, DrawDebugVisual debugVisual)
    {
        Pen pen = new(Brushes.Red, 2);
        var rect = _boundingRect;
        dc.DrawRectangle(null, pen, rect);
        /*
        for (int i = 0; i < _semanticBoxes.Count; i++)
        {
            _semanticBoxes[i].Render(dc, null,debugVisual);
        }
        */
    }
#endif
    public void AddContainer(FixedSOMContainer container)
    {
        //Check nested tables first
        if (!(_containsTable &&
              _AddToInnerTable(container)))
            Add(container);

        if (container is FixedSOMTable) _containsTable = true;
    }

    public override void SetRTFProperties(FixedElement element)
    {
        element.SetValue(Block.BorderThicknessProperty, new Thickness(1));
        element.SetValue(Block.BorderBrushProperty, Brushes.Black);
        element.SetValue(TableCell.ColumnSpanProperty, ColumnSpan);
    }


    private bool _AddToInnerTable(FixedSOMContainer container)
    {
        foreach (var box in _semanticBoxes)
            if (box is FixedSOMTable table &&
                table.AddContainer(container))
                return true;

        return false;
    }
}