// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;
using System.Windows.Shapes;
using MS.Internal.Documents;
// Brush
// CharacterHit
// Glyphs

// Image

//
// Description:
//      Implements FixedHighlight 
//

namespace System.Windows.Documents;

internal sealed class FixedHighlight
{
    private readonly int _gBeginOffset; // Begin character offset with Glyphs
    private readonly int _gEndOffset; // End character offset with Glyphs

    internal FixedHighlight(UIElement element, int beginOffset, int endOffset, FixedHighlightType t,
        Brush foreground, Brush background)
    {
        Debug.Assert(element != null && beginOffset >= 0 && endOffset >= 0);
        Element = element;
        _gBeginOffset = beginOffset;
        _gEndOffset = endOffset;
        HighlightType = t;
        ForegroundBrush = foreground;
        BackgroundBrush = background;
    }


    internal FixedHighlightType HighlightType { get; }

    internal Glyphs Glyphs => Element as Glyphs;

    internal UIElement Element { get; }

    internal Brush ForegroundBrush { get; }

    internal Brush BackgroundBrush { get; }


    public override bool Equals(object oCompare)
    {
        if (oCompare is not FixedHighlight fh) return false;

        return fh.Element == Element && fh._gBeginOffset == _gBeginOffset && fh._gEndOffset == _gEndOffset &&
               fh.HighlightType == HighlightType;
    }

    public override int GetHashCode()
    {
        return Element == null ? 0 : Element.GetHashCode() + _gBeginOffset + _gEndOffset + (int)HighlightType;
    }


    // Compute the rectangle that covers this highlight
    internal Rect ComputeDesignRect()
    {
        if (Element is not Glyphs g)
        {
            if (Element is Image im && im.Source != null) return new Rect(0, 0, im.Width, im.Height);

            if (Element is Path p) return p.Data.Bounds;

            return Rect.Empty;
        }

        var run = g.MeasurementGlyphRun; // g.ToGlyphRun();
        if (run == null || _gBeginOffset >= _gEndOffset) return Rect.Empty;

        var designRect = run.ComputeAlignmentBox();
        designRect.Offset(g.OriginX, g.OriginY);

        var chrct = run.Characters == null ? 0 : run.Characters.Count;

        Debug.Assert(_gBeginOffset >= 0);
        Debug.Assert(_gEndOffset <= chrct);

        double x1, x2, width;

        x1 = run.GetDistanceFromCaretCharacterHit(new CharacterHit(_gBeginOffset, 0));

        if (_gEndOffset == chrct)
            x2 = run.GetDistanceFromCaretCharacterHit(new CharacterHit(chrct - 1, 1));
        else
            x2 = run.GetDistanceFromCaretCharacterHit(new CharacterHit(_gEndOffset, 0));

        if (x2 < x1)
        {
            var temp = x1;
            x1 = x2;
            x2 = temp;
        }

        width = x2 - x1;

        if ((run.BidiLevel & 1) != 0)
            // right to left
            designRect.X = g.OriginX - x2;
        else
            designRect.X = g.OriginX + x1;

        designRect.Width = width;

#if DEBUG
        DocumentsTrace.FixedTextOM.Highlight.Trace($"DesignBound {designRect}");
#endif
        return designRect;
    }
}

internal enum FixedHighlightType
{
    None = 0,
    TextSelection = 1,
    AnnotationHighlight = 2
}