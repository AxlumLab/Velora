// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

/*++
    Description:
       Abstract class that provides a common base class for all non-container semantic elements.
       These elements have a fixed node and start and end symbol indices associated with them.

--*/

namespace System.Windows.Documents;

internal abstract class FixedSOMElement : FixedSOMSemanticBox
{
    protected int _endIndex;


    protected FixedNode _fixedNode;

    protected Matrix _mat;
    protected int _startIndex;

    protected FixedSOMElement(FixedNode fixedNode, int startIndex, int endIndex, GeneralTransform transform)
    {
        _fixedNode = fixedNode;
        _startIndex = startIndex;
        _endIndex = endIndex;
        var trans = transform.AffineTransform;
        if (trans != null)
            _mat = trans.Value;
        else
            _mat = Transform.Identity.Value;
    }

    protected FixedSOMElement(FixedNode fixedNode, GeneralTransform transform)
    {
        _fixedNode = fixedNode;

        var trans = transform.AffineTransform;
        if (trans != null)
            _mat = trans.Value;
        else
            _mat = Transform.Identity.Value;
    }


    public FixedNode FixedNode => _fixedNode;

    public int StartIndex => _startIndex;

    public int EndIndex => _endIndex;


    internal FlowNode FlowNode { get; set; }

    internal int OffsetInFlowNode { get; set; }

    internal Matrix Matrix => _mat;


    public static FixedSOMElement CreateFixedSOMElement(FixedPage page, UIElement uiElement, FixedNode fixedNode,
        int startIndex, int endIndex)
    {
        FixedSOMElement element = null;
        if (uiElement is Glyphs)
        {
            var glyphs = uiElement as Glyphs;
            if (glyphs.UnicodeString.Length > 0)
            {
                var glyphRun = glyphs.ToGlyphRun();
                var alignmentBox = glyphRun.ComputeAlignmentBox();
                alignmentBox.Offset(glyphs.OriginX, glyphs.OriginY);
                var transform = glyphs.TransformToAncestor(page);

                if (startIndex < 0) startIndex = 0;
                if (endIndex < 0) endIndex = glyphRun.Characters == null ? 0 : glyphRun.Characters.Count;
                element = FixedSOMTextRun.Create(alignmentBox, transform, glyphs, fixedNode, startIndex, endIndex,
                    false);
            }
        }
        else if (uiElement is Image)
        {
            element = FixedSOMImage.Create(page, uiElement as Image, fixedNode);
        }
        else if (uiElement is Path)
        {
            element = FixedSOMImage.Create(page, uiElement as Path, fixedNode);
        }

        return element;
    }
}