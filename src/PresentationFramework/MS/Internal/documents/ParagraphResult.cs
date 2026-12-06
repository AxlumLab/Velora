// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
// Description: The ParagraphResult class provides access to layout-calculated 
//              information for a paragraph. 
//

using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using MS.Internal.PtsHost;
using MS.Internal.Text;

namespace MS.Internal.Documents;

internal abstract class ParagraphResult
{
    protected readonly DependencyObject _element;

    protected readonly Rect _layoutBox;


    protected readonly BaseParaClient _paraClient;

    private TextContentRange _contentRange;

    protected bool _hasTextContent;


    internal ParagraphResult(BaseParaClient paraClient)
    {
        _paraClient = paraClient;
        _layoutBox = _paraClient.Rect.FromTextDpi();
        _element = paraClient.Paragraph.Element;
    }

    internal ParagraphResult(BaseParaClient paraClient, Rect layoutBox, DependencyObject element) : this(paraClient)
    {
        _layoutBox = layoutBox;
        _element = element;
    }


    internal ITextPointer StartPosition
    {
        get
        {
            EnsureTextContentRange();
            return _contentRange.StartPosition;
        }
    }

    internal ITextPointer EndPosition
    {
        get
        {
            EnsureTextContentRange();
            return _contentRange.EndPosition;
        }
    }

    internal Rect LayoutBox => _layoutBox;

    internal DependencyObject Element => _element;

    internal virtual bool HasTextContent => false;


    internal virtual bool Contains(ITextPointer position, bool strict)
    {
        EnsureTextContentRange();
        return _contentRange.Contains(position, strict);
    }


    private void EnsureTextContentRange()
    {
        if (_contentRange == null)
        {
            _contentRange = _paraClient.GetTextContentRange();
            Invariant.Assert(_contentRange != null);
        }
    }
}

internal sealed class ContainerParagraphResult : ParagraphResult
{
    private ReadOnlyCollection<ParagraphResult> _paragraphs;


    internal ContainerParagraphResult(ContainerParaClient paraClient)
        : base(paraClient)
    {
    }


    internal ReadOnlyCollection<ParagraphResult> Paragraphs
    {
        get
        {
            // While getting children paragraph results, each paragraph is queried for text content
            _paragraphs ??= ((ContainerParaClient)_paraClient).GetChildrenParagraphResults(out _hasTextContent);
            Invariant.Assert(_paragraphs != null, "Paragraph collection is empty");
            return _paragraphs;
        }
    }

    internal override bool HasTextContent
    {
        get
        {
            if (_paragraphs == null)
            {
                // Getting Paragraphs collection queries each paragraph for text content and sets the value
                var paragraphs = Paragraphs;
            }

            return _hasTextContent;
        }
    }


    internal Geometry GetTightBoundingGeometryFromTextPositions(ITextPointer startPosition, ITextPointer endPosition,
        Rect visibleRect)
    {
        return ((ContainerParaClient)_paraClient).GetTightBoundingGeometryFromTextPositions(startPosition, endPosition,
            visibleRect);
    }
}

internal sealed class TextParagraphResult : ParagraphResult
{
    private ReadOnlyCollection<ParagraphResult> _figures;

    private ReadOnlyCollection<ParagraphResult> _floaters;


    private ReadOnlyCollection<LineResult> _lines;


    internal TextParagraphResult(TextParaClient paraClient)
        : base(paraClient)
    {
    }


    internal ReadOnlyCollection<LineResult> Lines
    {
        get
        {
            _lines ??= ((TextParaClient)_paraClient).GetLineResults();
            Invariant.Assert(_lines != null, "Lines collection is null");
            return _lines;
        }
    }

    internal ReadOnlyCollection<ParagraphResult> Floaters
    {
        get
        {
            _floaters ??= ((TextParaClient)_paraClient).GetFloaters();
            return _floaters;
        }
    }

    internal ReadOnlyCollection<ParagraphResult> Figures
    {
        get
        {
            _figures ??= ((TextParaClient)_paraClient).GetFigures();
            return _figures;
        }
    }

    internal override bool HasTextContent => Lines.Count > 0 && !ContainsOnlyFloatingElements;


    private bool ContainsOnlyFloatingElements
    {
        get
        {
            var floatingElementsOnly = false;
            var textParagraph = _paraClient.Paragraph as TextParagraph;
            Invariant.Assert(textParagraph != null);
            if (textParagraph.HasFiguresOrFloaters())
            {
                if (Lines.Count == 0)
                {
                    // No lines, only attached objects
                    floatingElementsOnly = true;
                }
                else if (Lines.Count == 1)
                {
                    // If this line has no content, paragraph contains only attached objects
                    var lastDcpAttachedObjectBeforeLine = textParagraph.GetLastDcpAttachedObjectBeforeLine(0);
                    if (lastDcpAttachedObjectBeforeLine + textParagraph.ParagraphStartCharacterPosition ==
                        textParagraph.ParagraphEndCharacterPosition) floatingElementsOnly = true;
                }
            }

            return floatingElementsOnly;
        }
    }


    internal Rect GetRectangleFromTextPosition(ITextPointer position)
    {
        return ((TextParaClient)_paraClient).GetRectangleFromTextPosition(position);
    }

    internal Geometry GetTightBoundingGeometryFromTextPositions(ITextPointer startPosition, ITextPointer endPosition,
        double paragraphTopSpace, Rect visibleRect)
    {
        return ((TextParaClient)_paraClient).GetTightBoundingGeometryFromTextPositions(startPosition, endPosition,
            paragraphTopSpace, visibleRect);
    }

    internal bool IsAtCaretUnitBoundary(ITextPointer position)
    {
        return ((TextParaClient)_paraClient).IsAtCaretUnitBoundary(position);
    }

    internal ITextPointer GetNextCaretUnitPosition(ITextPointer position, LogicalDirection direction)
    {
        return ((TextParaClient)_paraClient).GetNextCaretUnitPosition(position, direction);
    }

    internal ITextPointer GetBackspaceCaretUnitPosition(ITextPointer position)
    {
        return ((TextParaClient)_paraClient).GetBackspaceCaretUnitPosition(position);
    }

    internal void GetGlyphRuns(List<GlyphRun> glyphRuns, ITextPointer start, ITextPointer end)
    {
        ((TextParaClient)_paraClient).GetGlyphRuns(glyphRuns, start, end);
    }

    internal override bool Contains(ITextPointer position, bool strict)
    {
        var contains = base.Contains(position, strict);
        // If the last line of text paragraph does not have content (example: some text<LineBreak /><Para />),
        // position after LineBreak with Forward direction belongs to this text paragraph and indicates
        // the last line of it. 
        // Because of that, always treat position after th last character of text paragraph as a valid
        // position for it. It is safe to do it because it is impossible to get 2 adjacent text paragraphs.
        if (!contains && strict) contains = position.CompareTo(EndPosition) == 0;
        return contains;
    }
}

internal sealed class TableParagraphResult : ParagraphResult
{
    private ReadOnlyCollection<ParagraphResult> _paragraphs;


    internal TableParagraphResult(BaseParaClient paraClient)
        : base(paraClient)
    {
    }


    internal ReadOnlyCollection<ParagraphResult> Paragraphs
    {
        get
        {
            // While getting children paras, query each one for text content and use the result to set _hasTextContent
            _paragraphs ??= ((TableParaClient)_paraClient).GetChildrenParagraphResults(out _hasTextContent);
            Invariant.Assert(_paragraphs != null, "Paragraph collection is empty");
            return _paragraphs;
        }
    }

    internal override bool HasTextContent
    {
        get
        {
            if (_paragraphs == null)
            {
                // Getting Paragraphs collection sets the value of _hasTextContent by checking each child for text content
                var paragraphs = Paragraphs;
            }

            return _hasTextContent;
        }
    }


    internal ReadOnlyCollection<ParagraphResult> GetParagraphsFromPoint(Point point, bool snapToText)
    {
        return ((TableParaClient)_paraClient).GetParagraphsFromPoint(point, snapToText);
    }

    internal ReadOnlyCollection<ParagraphResult> GetParagraphsFromPosition(ITextPointer position)
    {
        return ((TableParaClient)_paraClient).GetParagraphsFromPosition(position);
    }

    internal Geometry GetTightBoundingGeometryFromTextPositions(ITextPointer startPosition, ITextPointer endPosition,
        Rect visibleRect)
    {
        return ((TableParaClient)_paraClient).GetTightBoundingGeometryFromTextPositions(startPosition, endPosition,
            visibleRect);
    }

    internal CellParaClient GetCellParaClientFromPosition(ITextPointer position)
    {
        return ((TableParaClient)_paraClient).GetCellParaClientFromPosition(position);
    }

    internal CellParaClient GetCellAbove(double suggestedX, int rowGroupIndex, int rowIndex)
    {
        return ((TableParaClient)_paraClient).GetCellAbove(suggestedX, rowGroupIndex, rowIndex);
    }

    internal CellParaClient GetCellBelow(double suggestedX, int rowGroupIndex, int rowIndex)
    {
        return ((TableParaClient)_paraClient).GetCellBelow(suggestedX, rowGroupIndex, rowIndex);
    }

    internal CellInfo GetCellInfoFromPoint(Point point)
    {
        return ((TableParaClient)_paraClient).GetCellInfoFromPoint(point);
    }

    internal Rect GetRectangleFromRowEndPosition(ITextPointer position)
    {
        return ((TableParaClient)_paraClient).GetRectangleFromRowEndPosition(position);
    }
}

internal sealed class RowParagraphResult : ParagraphResult
{
    private readonly int _index;


    private ReadOnlyCollection<ParagraphResult> _cells;


    internal RowParagraphResult(BaseParaClient paraClient, int index, Rect rowRect, RowParagraph rowParagraph)
        : base(paraClient, rowRect, rowParagraph.Element)
    {
        _index = index;
    }


    internal ReadOnlyCollection<ParagraphResult> CellParagraphs
    {
        get
        {
            // Check each cell for text content when getting cell paragraph results
            _cells ??= ((TableParaClient)_paraClient).GetChildrenParagraphResultsForRow(_index, out _hasTextContent);
            Invariant.Assert(_cells != null, "Paragraph collection is empty");
            return _cells;
        }
    }

    internal override bool HasTextContent
    {
        get
        {
            if (_cells == null)
            {
                // Getting cell paragraph results queries each one for text content
                var cells = CellParagraphs;
            }

            return _hasTextContent;
        }
    }
}

internal sealed class SubpageParagraphResult : ParagraphResult
{
    private ReadOnlyCollection<ColumnResult> _columns;

    private ReadOnlyCollection<ParagraphResult> _floatingElements;


    internal SubpageParagraphResult(BaseParaClient paraClient)
        : base(paraClient)
    {
    }


    internal ReadOnlyCollection<ColumnResult> Columns
    {
        get
        {
            if (_columns == null)
            {
                // Check subpage columns for text content
                _columns = ((SubpageParaClient)_paraClient).GetColumnResults(out _hasTextContent);
                Invariant.Assert(_columns != null, "Columns collection is null");
            }

            return _columns;
        }
    }

    internal override bool HasTextContent
    {
        get
        {
            if (_columns == null)
            {
                var columns = Columns;
            }

            return _hasTextContent;
        }
    }

    internal ReadOnlyCollection<ParagraphResult> FloatingElements
    {
        get
        {
            if (_floatingElements == null)
            {
                _floatingElements = ((SubpageParaClient)_paraClient).FloatingElementResults;
                Invariant.Assert(_floatingElements != null, "Floating elements collection is null");
            }

            return _floatingElements;
        }
    }

    internal Vector ContentOffset
    {
        get
        {
            var mbp = MbpInfo.FromElement(_paraClient.Paragraph.Element,
                _paraClient.Paragraph.StructuralCache.TextFormatterHost.PixelsPerDip);
            return new Vector(LayoutBox.X + TextDpi.FromTextDpi(mbp.BPLeft),
                LayoutBox.Y + TextDpi.FromTextDpi(mbp.BPTop));
        }
    }
}

internal sealed class FigureParagraphResult : ParagraphResult
{
    private ReadOnlyCollection<ColumnResult> _columns;

    private ReadOnlyCollection<ParagraphResult> _floatingElements;


    internal FigureParagraphResult(BaseParaClient paraClient)
        : base(paraClient)
    {
    }


    internal ReadOnlyCollection<ColumnResult> Columns
    {
        get
        {
            if (_columns == null)
            {
                // Check figure's columns for text content
                _columns = ((FigureParaClient)_paraClient).GetColumnResults(out _hasTextContent);
                Invariant.Assert(_columns != null, "Columns collection is null");
            }

            return _columns;
        }
    }

    internal override bool HasTextContent
    {
        get
        {
            if (_columns == null)
            {
                var columns = Columns;
            }

            return _hasTextContent;
        }
    }

    internal ReadOnlyCollection<ParagraphResult> FloatingElements
    {
        get
        {
            if (_floatingElements == null)
            {
                _floatingElements = ((FigureParaClient)_paraClient).FloatingElementResults;
                Invariant.Assert(_floatingElements != null, "Floating elements collection is null");
            }

            return _floatingElements;
        }
    }

    internal Vector ContentOffset
    {
        get
        {
            var mbp = MbpInfo.FromElement(_paraClient.Paragraph.Element,
                _paraClient.Paragraph.StructuralCache.TextFormatterHost.PixelsPerDip);
            return new Vector(LayoutBox.X + TextDpi.FromTextDpi(mbp.BPLeft),
                LayoutBox.Y + TextDpi.FromTextDpi(mbp.BPTop));
        }
    }


    internal Geometry GetTightBoundingGeometryFromTextPositions(ITextPointer startPosition, ITextPointer endPosition,
        Rect visibleRect, out bool success)
    {
        success = false;
        if (Contains(startPosition, true))
        {
            // Selection starts inside this floater and must end inside it
            success = true;
            var endPositionInThisPara = endPosition.CompareTo(EndPosition) < 0 ? endPosition : EndPosition;
            // Pass paragraph results and floating elements to para client so it doesn't have to generate them
            return ((FigureParaClient)_paraClient).GetTightBoundingGeometryFromTextPositions(Columns, FloatingElements,
                startPosition, endPositionInThisPara, visibleRect);
        }

        return null;
    }
}

internal abstract class FloaterBaseParagraphResult : ParagraphResult
{
    internal FloaterBaseParagraphResult(BaseParaClient paraClient)
        : base(paraClient)
    {
    }
}

internal sealed class FloaterParagraphResult : FloaterBaseParagraphResult
{
    private ReadOnlyCollection<ColumnResult> _columns;

    private ReadOnlyCollection<ParagraphResult> _floatingElements;


    internal FloaterParagraphResult(BaseParaClient paraClient)
        : base(paraClient)
    {
    }


    internal ReadOnlyCollection<ColumnResult> Columns
    {
        get
        {
            if (_columns == null)
            {
                // Query floater's columns for text content
                _columns = ((FloaterParaClient)_paraClient).GetColumnResults(out _hasTextContent);
                Invariant.Assert(_columns != null, "Columns collection is null");
            }

            return _columns;
        }
    }

    internal override bool HasTextContent
    {
        get
        {
            if (_columns == null)
            {
                var columns = Columns;
            }

            return _hasTextContent;
        }
    }

    internal ReadOnlyCollection<ParagraphResult> FloatingElements
    {
        get
        {
            if (_floatingElements == null)
            {
                _floatingElements = ((FloaterParaClient)_paraClient).FloatingElementResults;
                Invariant.Assert(_floatingElements != null, "Floating elements collection is null");
            }

            return _floatingElements;
        }
    }

    internal Vector ContentOffset
    {
        get
        {
            var mbp = MbpInfo.FromElement(_paraClient.Paragraph.Element,
                _paraClient.Paragraph.StructuralCache.TextFormatterHost.PixelsPerDip);
            return new Vector(LayoutBox.X + TextDpi.FromTextDpi(mbp.BPLeft),
                LayoutBox.Y + TextDpi.FromTextDpi(mbp.BPTop));
        }
    }


    internal Geometry GetTightBoundingGeometryFromTextPositions(ITextPointer startPosition, ITextPointer endPosition,
        Rect visibleRect, out bool success)
    {
        success = false;
        if (Contains(startPosition, true))
        {
            // Selection starts inside this floater and must end inside it
            success = true;
            var endPositionInThisPara = endPosition.CompareTo(EndPosition) < 0 ? endPosition : EndPosition;
            return ((FloaterParaClient)_paraClient).GetTightBoundingGeometryFromTextPositions(Columns, FloatingElements,
                startPosition, endPositionInThisPara, visibleRect);
        }

        return null;
    }
}

internal sealed class UIElementParagraphResult : FloaterBaseParagraphResult
{
    internal UIElementParagraphResult(BaseParaClient paraClient)
        : base(paraClient)
    {
    }


    internal override bool HasTextContent =>
        // We always treat BlockUIContainer as a 'line' from ContentStart to ContentEnd. So HasTextContent is always true
        true;

    internal Geometry GetTightBoundingGeometryFromTextPositions(ITextPointer startPosition, ITextPointer endPosition)
    {
        return ((UIElementParaClient)_paraClient).GetTightBoundingGeometryFromTextPositions(startPosition, endPosition);
    }
}