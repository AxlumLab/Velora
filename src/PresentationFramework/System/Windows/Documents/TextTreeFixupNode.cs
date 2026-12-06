// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: A special TextContainer node used to parent deleted nodes.
//

using MS.Internal;

namespace System.Windows.Documents;

// TextTreeFixupNodes never actually appear in live trees.  However,
// whenever nodes are removed from the tree, we parent them to a fixup
// node whose job it is to serve as a guide for any orphaned TextPositions
// that might later need to find their way back to the original tree.
internal class TextTreeFixupNode : TextTreeNode
{
    // If this fixup is for a single TextElementNode extraction, this
    // field is the first contained node of the extracted element node.

    // If this fixup is for a single TextElementNode extraction, this
    // field is the last contained node of the extracted element node.

    // The edge immediately following the deleted content parented by this fixup node.

    // The node immediately following the deleted content parented by this fixup node.

    // The edge immediately preceding the deleted content parented by this fixup node.


    // The node immediately preceding the deleted content parented by this fixup node.


    // Creates a new TextTreeFixupNode instance.
    // previousNode/Edge should point to the node TextPositions will
    // move to after synchronizing against the deleted content.
    internal TextTreeFixupNode(TextTreeNode previousNode, ElementEdge previousEdge, TextTreeNode nextNode,
        ElementEdge nextEdge) :
        this(previousNode, previousEdge, nextNode, nextEdge, null, null)
    {
    }

    // Creates a new TextTreeFixupNode instance.
    // This ctor should only be called when extracting a single TextTreeTextElementNode.
    // previousNode/Edge should point to the node TextPositions will
    // move to after synchronizing against the deleted content.
    // first/lastContainedNode point to the first and last contained nodes
    // of an extracted element node.  Positions may move into these nodes.
    internal TextTreeFixupNode(TextTreeNode previousNode, ElementEdge previousEdge, TextTreeNode nextNode,
        ElementEdge nextEdge,
        TextTreeNode firstContainedNode, TextTreeNode lastContainedNode)
    {
        PreviousNode = previousNode;
        PreviousEdge = previousEdge;
        NextNode = nextNode;
        NextEdge = nextEdge;
        FirstContainedNode = firstContainedNode;
        LastContainedNode = lastContainedNode;
    }


    // Fixup nodes never have parents.
    internal override SplayTreeNode ParentNode
    {
        get => null;

        set => Invariant.Assert(false, "FixupNode");
    }

    // Fixup nodes never contain nodes.
    internal override SplayTreeNode ContainedNode
    {
        get => null;

        set => Invariant.Assert(false, "FixupNode");
    }

    // Fixup nodes don't have symbol counts.
    internal override int LeftSymbolCount
    {
        get => 0;

        set => Invariant.Assert(false, "FixupNode");
    }

    // Fixup nodes don't have char counts.
    internal override int LeftCharCount
    {
        get => 0;

        set => Invariant.Assert(false, "FixupNode");
    }

    // Fixup nodes don't have siblings.
    internal override SplayTreeNode LeftChildNode
    {
        get => null;

        set => Invariant.Assert(false, "FixupNode");
    }

    // Fixup nodes don't have siblings.
    internal override SplayTreeNode RightChildNode
    {
        get => null;

        set => Invariant.Assert(false, "FixupNode");
    }

    // Fixup nodes don't have symbol counts.
    internal override uint Generation
    {
        get => 0;

        set => Invariant.Assert(false, "FixupNode");
    }

    // Fixup nodes don't have symbol counts.
    internal override int SymbolOffsetCache
    {
        get => -1;

        set => Invariant.Assert(false, "FixupNode");
    }

    // Fixup nodes don't have symbol counts.
    internal override int SymbolCount
    {
        get => 0;

        set => Invariant.Assert(false, "FixupNode");
    }

    // Fixup nodes don't have char counts.
    internal override int IMECharCount
    {
        get => 0;

        set => Invariant.Assert(false, "FixupNode");
    }

    // Fixup nodes are never referenced by TextPositions.
    internal override bool BeforeStartReferenceCount
    {
        get => false;

        set => Invariant.Assert(false, "TextTreeFixupNode should never have a position reference!");
    }

    // Fixup nodes are never referenced by TextPositions.
    internal override bool AfterStartReferenceCount
    {
        get => false;

        set => Invariant.Assert(false, "TextTreeFixupNode should never have a position reference!");
    }

    // Fixup nodes are never referenced by TextPositions.
    internal override bool BeforeEndReferenceCount
    {
        get => false;

        set => Invariant.Assert(false, "TextTreeFixupNode should never have a position reference!");
    }

    // Fixup nodes are never referenced by TextPositions.
    internal override bool AfterEndReferenceCount
    {
        get => false;

        set => Invariant.Assert(false, "TextTreeFixupNode should never have a position reference!");
    }

    // The node TextPositions with Backward gravity should move to
    // when leaving the deleted content.
    internal TextTreeNode PreviousNode { get; }

    // The edge TextPositions with Backward gravity should move to
    // when leaving the deleted content.
    internal ElementEdge PreviousEdge { get; }

    // The node TextPositions with Forward gravity should move to
    // when leaving the deleted content.
    internal TextTreeNode NextNode { get; }

    // The edge TextPositions with Forward gravity should move to
    // when leaving the deleted content.
    internal ElementEdge NextEdge { get; }

    // If this fixup is for a single TextElementNode extraction, this
    // field is the first contained node of the extracted element node.
    internal TextTreeNode FirstContainedNode { get; }

    // If this fixup is for a single TextElementNode extraction, this
    // field is the last contained node of the extracted element node.
    internal TextTreeNode LastContainedNode { get; }


#if DEBUG
    // Debug-only ToString override.
    public override string ToString()
    {
        return "FixupNode Id=" + DebugId;
    }
#endif // DEBUG


    // Returns a shallow copy of this node.
    internal override TextTreeNode Clone()
    {
        Invariant.Assert(false, "Unexpected call to TextTreeFixupNode.Clone!");
        return null;
    }

    // Returns the TextPointerContext of the node.
    // Because fixup nodes are never in live trees, we should never get here.
    internal override TextPointerContext GetPointerContext(LogicalDirection direction)
    {
        Invariant.Assert(false, "Unexpected call to TextTreeFixupNode.GetPointerContext!");
        return TextPointerContext.None;
    }
}