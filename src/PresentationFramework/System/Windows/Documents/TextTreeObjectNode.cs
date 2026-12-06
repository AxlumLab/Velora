// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: A TextContainer node representing a UIElement.
//

using MS.Internal;

namespace System.Windows.Documents;

// UIElements in the TextContainer are represented internally by TextTreeObjectNodes.
//
// This class is a simple container for a UIElement, it only holds state.
internal class TextTreeObjectNode : TextTreeNode
{
    // The UIElement or ContentElement linked to this node.

    // Reference counts of TextPositions referencing this node.
    // Lazy allocated -- null means no references.
    private ElementEdge _edgeReferenceCounts;

    // The TextContainer's generation when SymbolOffsetCache was last updated.
    // If the current generation doesn't match TextContainer.Generation, then
    // SymbolOffsetCache is invalid.

    // Count of chars of all siblings preceding this node.

    // Left child node in a sibling tree.
    private TextTreeNode _leftChildNode;


    // Count of symbols of all siblings preceding this node.

    // If this node is a local root, then ParentNode contains it.
    // Otherwise, this is the node parenting this node within its tree.
    private TextTreeNode _parentNode;

    // Right child node in a sibling tree.
    private TextTreeNode _rightChildNode;

    // Cached symbol offset.
    private int _symbolOffsetCache;


    // Creates a new TextTreeObjectNode instance.
    internal TextTreeObjectNode(DependencyObject embeddedElement)
    {
        EmbeddedElement = embeddedElement;
        _symbolOffsetCache = -1;
    }


    // If this node is a local root, then ParentNode contains it.
    // Otherwise, this is the node parenting this node within its tree.
    internal override SplayTreeNode ParentNode
    {
        get => _parentNode;

        set => _parentNode = (TextTreeNode)value;
    }

    // TextTreeObjectNode never has contained nodes.
    internal override SplayTreeNode ContainedNode
    {
        get => null;

        set => Invariant.Assert(false, "Can't set contained node on a TextTreeObjectNode!");
    }

    // Count of symbols of all siblings preceding this node.
    internal override int LeftSymbolCount { get; set; }

    // Count of symbols of all siblings preceding this node.
    internal override int LeftCharCount { get; set; }

    // Left child node in a sibling tree.
    internal override SplayTreeNode LeftChildNode
    {
        get => _leftChildNode;

        set => _leftChildNode = (TextTreeNode)value;
    }

    // Right child node in a sibling tree.
    internal override SplayTreeNode RightChildNode
    {
        get => _rightChildNode;

        set => _rightChildNode = (TextTreeNode)value;
    }

    // The TextContainer's generation when SymbolOffsetCache was last updated.
    // If the current generation doesn't match TextContainer.Generation, then
    // SymbolOffsetCache is invalid.
    internal override uint Generation { get; set; }

    // Cached symbol offset.
    internal override int SymbolOffsetCache
    {
        get => _symbolOffsetCache;

        set => _symbolOffsetCache = value;
    }

    // Count of symbols covered by this node.
    internal override int SymbolCount
    {
        get => 1;

        set => Invariant.Assert(false, "Can't set SymbolCount on TextTreeObjectNode!");
    }

    // Count of symbols covered by this node.
    internal override int IMECharCount
    {
        get => 1;

        set => Invariant.Assert(false, "Can't set CharCount on TextTreeObjectNode!");
    }

    // Count of TextPositions referencing the node's BeforeStart edge.
    // Since nodes don't usually have any references, we demand allocate
    // storage when needed.
    internal override bool BeforeStartReferenceCount
    {
        get => (_edgeReferenceCounts & ElementEdge.BeforeStart) != 0;

        set
        {
            Invariant.Assert(value); // Illegal to clear a set ref count.
            _edgeReferenceCounts |= ElementEdge.BeforeStart;
        }
    }

    // Count of TextPositions referencing the node's AfterStart edge.
    // Since object nodes don't have an AfterStart edge, this is always zero.
    internal override bool AfterStartReferenceCount
    {
        get => false;

        set => Invariant.Assert(false, "Object nodes don't have an AfterStart edge!");
    }

    // Count of TextPositions referencing the node's BeforeEnd edge.
    // Since object nodes don't have an BeforeEnd edge, this is always zero.
    internal override bool BeforeEndReferenceCount
    {
        get => false;

        set => Invariant.Assert(false, "Object nodes don't have a BeforeEnd edge!");
    }

    // Count of TextPositions referencing the node's right
    // edge.
    // Since nodes don't usually have any references, we demand allocate
    // storage when needed.
    internal override bool AfterEndReferenceCount
    {
        get => (_edgeReferenceCounts & ElementEdge.AfterEnd) != 0;

        set
        {
            Invariant.Assert(value); // Illegal to clear a set ref count.
            _edgeReferenceCounts |= ElementEdge.AfterEnd;
        }
    }

    // The UIElement or ContentElement linked to this node.
    internal DependencyObject EmbeddedElement { get; }


#if DEBUG
    // Debug-only ToString override.
    public override string ToString()
    {
        return "ObjectNode Id=" + DebugId + " Object=" + EmbeddedElement;
    }
#endif // DEBUG


    // Returns a shallow copy of this node.
    internal override TextTreeNode Clone()
    {
        TextTreeObjectNode clone;

        clone = new TextTreeObjectNode(EmbeddedElement);

        return clone;
    }

    // Returns the TextPointerContext of the node.
    internal override TextPointerContext GetPointerContext(LogicalDirection direction)
    {
        return TextPointerContext.EmbeddedElement;
    }
}