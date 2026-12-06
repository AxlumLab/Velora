// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: The root node of a TextContainer.
//

using System.Windows.Threading;
using MS.Internal;

namespace System.Windows.Documents;

// All TextContainers contain a single TextTreeRootNode, which contains all other
// nodes.  The root node is special because it contains tree-global data,
// and TextPositions may never reference its BeforeStart/AfterEnd edges.
// Because of the restrictions on TextPointer, the root node may never
// be removed from the tree.
internal class TextTreeRootNode : TextTreeNode
{
    // Creates a TextTreeRootNode instance.
    internal TextTreeRootNode(TextContainer tree)
    {
        TextContainer = tree;
#if REFCOUNT_DEAD_TEXTPOINTERS
        _deadPositionList = new ArrayList(0);
#endif // REFCOUNT_DEAD_TEXTPOINTERS

        // Root node has two imaginary element edges to match TextElementNode semantics.
        _symbolCount = 2;

        // CaretUnitBoundaryCache always starts unset.
        CaretUnitBoundaryCacheOffset = -1;
    }


#if DEBUG
    // Debug-only ToString override.
    public override string ToString()
    {
        return "RootNode Id=" + DebugId + " SymbolCount=" + _symbolCount;
    }
#endif // DEBUG


    // Returns a shallow copy of this node.
    // This should never be called for the root node, since it is never
    // involved in delete operations.
    internal override TextTreeNode Clone()
    {
        Invariant.Assert(false, "Unexpected call to TextTreeRootNode.Clone!");
        return null;
    }

    // Returns the TextPointerContext of the node.
    // If node is TextTreeTextElementNode, this method returns ElementStart
    // if direction == Forward, otherwise ElementEnd if direction == Backward.
    internal override TextPointerContext GetPointerContext(LogicalDirection direction)
    {
        // End-of-tree is "None".
        return TextPointerContext.None;
    }


    // The root node never has a parent node.
    internal override SplayTreeNode ParentNode
    {
        get => null;

        set => Invariant.Assert(false, "Can't set ParentNode on TextContainer root!");
    }

    // Root node of a contained tree, if any.
    internal override SplayTreeNode ContainedNode
    {
        get => _containedNode;

        set => _containedNode = (TextTreeNode)value;
    }

    // The root node never has sibling nodes, so the LeftSymbolCount is a
    // constant zero.
    internal override int LeftSymbolCount
    {
        get => 0;

        set => Invariant.Assert(false, "TextContainer root is never a sibling!");
    }

    // The root node never has sibling nodes, so the LeftCharCount is a
    // constant zero.
    internal override int LeftCharCount
    {
        get => 0;

        set => Invariant.Assert(false, "TextContainer root is never a sibling!");
    }

    // The root node never has siblings, so it never has child nodes.
    internal override SplayTreeNode LeftChildNode
    {
        get => null;

        set => Invariant.Assert(false, "TextContainer root never has sibling nodes!");
    }

    // The root node never has siblings, so it never has child nodes.
    internal override SplayTreeNode RightChildNode
    {
        get => null;

        set => Invariant.Assert(false, "TextContainer root never has sibling nodes!");
    }

    // The tree generation.  Incremented whenever the tree content changes.
    internal override uint Generation { get; set; }

    // Like the Generation property, but this counter is only updated when
    // an edit that might affect TextPositions occurs.  In practice, inserts
    // do not bother TextPositions, but deletions do.
    internal uint PositionGeneration { get; set; }

    // Incremeneted whenever a layout property value changes on a TextElement.
    internal uint LayoutGeneration
    {
        get => _layoutGeneration;

        set
        {
            _layoutGeneration = value;

            // Invalidate the caret unit boundary cache on layout update.
            CaretUnitBoundaryCacheOffset = -1;
        }
    }

    // Cached symbol offset.  The root node is always at offset zero.
    internal override int SymbolOffsetCache
    {
        get => 0;

        set => Invariant.Assert(value == 0, "Bad SymbolOffsetCache on TextContainer root!");
    }

    // The count of all symbols in the tree, including two edge symbols for
    // the root node itself.
    internal override int SymbolCount
    {
        get => _symbolCount;

        set
        {
            Invariant.Assert(value >= 2, "Bad _symbolCount on TextContainer root!");
            _symbolCount = value;
        }
    }

    // The count of all chars in the tree.
    internal override int IMECharCount
    {
        get => _imeCharCount;

        set
        {
            Invariant.Assert(value >= 0, "IMECharCount may never be negative!");
            _imeCharCount = value;
        }
    }

    // Count of TextPositions referencing the node's BeforeStart
    // edge.  We don't bother to actually track this for the root node
    // since it is only useful in delete operations and the root node
    // is never deleted.
    internal override bool BeforeStartReferenceCount
    {
        get => false;

        set => Invariant.Assert(!value, "Root node BeforeStart edge can never be referenced!");
    }

    // Count of TextPositions referencing the node's AfterStart
    // edge.  We don't bother to actually track this for the root node
    // since it is only useful in delete operations and the root node
    // is never deleted.
    internal override bool AfterStartReferenceCount
    {
        get => false;

        set
        {
            // We can ignore the value because the TextContainer root is never removed.
        }
    }

    // Count of TextPositions referencing the node's BeforeEnd
    // edge.  We don't bother to actually track this for the root node
    // since it is only useful in delete operations and the root node
    // is never deleted.
    internal override bool BeforeEndReferenceCount
    {
        get => false;

        set
        {
            // We can ignore the value because the TextContainer root is never removed.
        }
    }

    // Count of TextPositions referencing the node's AfterEnd
    // edge.  We don't bother to actually track this for the root node
    // since it is only useful in delete operations and the root node
    // is never deleted.
    internal override bool AfterEndReferenceCount
    {
        get => false;

        set => Invariant.Assert(!value, "Root node AfterEnd edge can never be referenced!");
    }

    // The owning TextContainer.
    internal TextContainer TextContainer { get; }

    // A tree of TextTreeTextBlocks, used to store raw text for the entire
    // tree.
    internal TextTreeRootTextBlock RootTextBlock { get; set; }

#if REFCOUNT_DEAD_TEXTPOINTERS
    // A list of positions ready to be garbage collected.  The TextPointer
    // finalizer adds positions to this list.
    internal ArrayList DeadPositionList
    {
        get
        {
            return _deadPositionList;
        }

        set
        {
            _deadPositionList = value;
        }
    }
#endif // REFCOUNT_DEAD_TEXTPOINTERS

    // Structure that allows for dispatcher processing to be
    // enabled after a call to Dispatcher.DisableProcessing.
    internal DispatcherProcessingDisabled DispatcherProcessingDisabled { get; set; }

    // Cached TextView.IsAtCaretUnitBoundary calculation for CaretUnitBoundaryCacheOffset. 
    internal bool CaretUnitBoundaryCache { get; set; }

    // Symbol offset of CaretUnitBoundaryCache, or -1 if the cache is empty.
    internal int CaretUnitBoundaryCacheOffset { get; set; }


    // The owning TextContainer.

    // Root node of a contained tree, if any.
    private TextTreeNode _containedNode;

    // The count of all symbols in the tree, including two edge symbols for
    // the root node itself.
    private int _symbolCount;

    // The count of all chars in the tree.
    private int _imeCharCount;

    // The tree generation.  Incremented whenever the tree content changes.

    // Like _generation, but only updated when a change could affect positions.

    // Like _generation, but only updated when on a TextElement layout property change.
    private uint _layoutGeneration;

    // A tree of TextTreeTextBlocks, used to store raw text for the entire TextContainer.

#if REFCOUNT_DEAD_TEXTPOINTERS
    // A list of positions ready to be garbage collected.  The TextPointer
    // finalizer adds positions to this list.
    private ArrayList _deadPositionList;
#endif // REFCOUNT_DEAD_TEXTPOINTERS

    // Cached TextView.IsAtCaretUnitBoundary calculation for _caretUnitBoundaryCacheOffset. 

    // Symbol offset of _caretUnitBoundaryCache, or -1 if the cache is empty.

    // Structure that allows for dispatcher processing to be
    // enabled after a call to Dispatcher.DisableProcessing.
}