// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Media;

/*++
    Description:
        This class reprsents a table row on the page. It would contain several table cells
--*/

namespace System.Windows.Documents;

internal sealed class FixedSOMTableRow : FixedSOMContainer
{
    internal override FixedElement.ElementType[] ElementTypes => [FixedElement.ElementType.TableRow];

    internal bool IsEmpty
    {
        get
        {
            foreach (FixedSOMTableCell cell in SemanticBoxes)
                if (!cell.IsEmpty)
                    return false;

            return true;
        }
    }
#if DEBUG
    public override void Render(DrawingContext dc, string label, DrawDebugVisual debugVisual)
    {
        /*
        Pen pen = new Pen(Brushes.Red, 5);
        Rect rect = _boundingRect;
        dc.DrawRectangle(null, pen , rect);

        FormattedText ft = new FormattedText(String.Format("{0} columns", _semanticBoxes.Count),
                                    TypeConverterHelper.InvariantEnglishUS,
                                    FlowDirection.LeftToRight,
                                    new Typeface("Courier New"),
                                    20,
                                    Brushes.Red);
        Point labelLocation = new Point(rect.Right + 10, (rect.Bottom + rect.Top) / 2 - 10);
        dc.DrawText(ft, labelLocation);
        */
        for (var i = 0; i < _semanticBoxes.Count; i++) _semanticBoxes[i].Render(dc, $"{label}:{i}", debugVisual);
    }
#endif
    public void AddCell(FixedSOMTableCell cell)
    {
        Add(cell);
    }
}