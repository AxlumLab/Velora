// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: A TextContainer node representing a TextElement.
//

using MS.Internal;

namespace System.Windows.Documents;

// Each TextElement inserted though a public API is represented internally
// by a TextTreeTextElementNode.
//
// TextTreeTextElementNodes may contain trees of child nodes, nodes in
// a contained tree are scoped by the element node.
internal class TextTreeTextElementNode : TextTreeNode
{
    // Root node of a contained tree, if any.
    private TextTreeNode _containedNode;

    // Reference counts of TextPositions referencing this node.
    // Lazy allocated -- null means no references.
    private ElementEdge _edgeReferenceCounts;

    // The TextContainer's generation when SymbolOffsetCache was last updated.
    // If the current generation doesn't match TextContainer.Generation, then
    // SymbolOffsetCache is invalid.

    // Count of chars covered by this node and any contained nodes.
    private int _imeCharCount;

    // Count of chars of all siblings preceding this node.

    // Left child node in a sibling tree.
    private TextTreeNode _leftChildNode;


    // Count of symbols of all siblings preceding this node.

    // If this node is a local root, then ParentNode contains it.
    // Otherwise, this is the node parenting this node within its tree.
    private TextTreeNode _parentNode;

    // Right child node in a sibling tree.
    private TextTreeNode _rightChildNode;

    // Count of symbols covered by this node and any contained nodes.
    // Includes two symbols for this node's start/end edges.
    private int _symbolCount;

    // Cached symbol offset.
    private int _symbolOffsetCache;

    // The TextElement associated with this node.


    // Creates a new instance.
    internal TextTreeTextElementNode()
    {
        _symbolOffsetCache = -1;
    }


    // If this node is a local root, then ParentNode contains it.
    // Otherwise, this is the node parenting this node within its tree.
    internal override SplayTreeNode ParentNode
    {
        get => _parentNode;

        set => _parentNode = (TextTreeNode)value;
    }

    // Root node of a contained tree, if any.
    internal override SplayTreeNode ContainedNode
    {
        get => _containedNode;

        set => _containedNode = (TextTreeNode)value;
    }

    // Count of symbols of all siblings preceding this node.
    internal override int LeftSymbolCount { get; set; }

    // Count of chars of all siblings preceding this node.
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

    // Count of symbols covered by this node and any contained nodes.
    // Includes two symbols for this node's start/end edges.
    internal override int SymbolCount
    {
        get => _symbolCount;

        set => _symbolCount = value;
    }

    // Count of chars covered by this node and any contained nodes.
    internal override int IMECharCount
    {
        get => _imeCharCount;

        set => _imeCharCount = value;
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
    // Since nodes don't usually have any references, we demand allocate
    // storage when needed.
    internal override bool AfterStartReferenceCount
    {
        get => (_edgeReferenceCounts & ElementEdge.AfterStart) != 0;

        set
        {
            Invariant.Assert(value); // Illegal to clear a set ref count.
            _edgeReferenceCounts |= ElementEdge.AfterStart;
        }
    }

    // Count of TextPositions referencing the node's BeforeEnd edge.
    // Since nodes don't usually have any references, we demand allocate
    // storage when needed.
    internal override bool BeforeEndReferenceCount
    {
        get => (_edgeReferenceCounts & ElementEdge.BeforeEnd) != 0;

        set
        {
            Invariant.Assert(value); // Illegal to clear a set ref count.
            _edgeReferenceCounts |= ElementEdge.BeforeEnd;
        }
    }

    // Count of TextPositions referencing the node's AfterEnd edge.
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

    // The TextElement associated with this node.
    internal TextElement TextElement { get; set; }

    // Plain text character count of this element's start edge.
    // This property depends on the current location of the node!
    internal int IMELeftEdgeCharCount => TextElement == null ? -1 : TextElement.IMELeftEdgeCharCount;

    // Returns true if this node is the leftmost sibling of its parent.
    internal bool IsFirstSibling
    {
        get
        {
            Splay();
            return _leftChildNode == null;
        }
    }


#if DEBUG
    // Debug-only ToString override.
    public override string ToString()
    {
        return "TextElementNode Id=" + DebugId + " SymbolCount=" + _symbolCount;
    }
#endif // DEBUG


    // Returns a shallow copy of this node.
    internal override TextTreeNode Clone()
    {
        TextTreeTextElementNode clone;

        clone = new TextTreeTextElementNode
        {
            _symbolCount = _symbolCount,
            _imeCharCount = _imeCharCount,
            TextElement = TextElement
        };

        return clone;
    }

    // Returns the TextPointerContext of the node.
    // Returns ElementStart if direction == Forward, otherwise ElementEnd
    // if direction == Backward.
    internal override TextPointerContext GetPointerContext(LogicalDirection direction)
    {
        return direction == LogicalDirection.Forward ? TextPointerContext.ElementStart : TextPointerContext.ElementEnd;
    }
}