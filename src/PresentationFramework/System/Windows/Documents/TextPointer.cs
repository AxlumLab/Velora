// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: TextPointer object representing a location in formatted text.
//

using MS.Internal;

// doc comments

namespace System.Windows.Documents;

//
// Internal comments:
//
// TextContainer's implementation of the Text OM ITextPointer interface.
//
// TextPointers represent locations in the TextContainer.  They point to a
// node/edge pair where operations like insert/remove/gettext take place.
//
// TextPointers have a property called LogicalDirection, that specifies where
// they fall if content is insert at their position.  We track LogicalDirection
// implicitly: forward direction means the position is always at
// BeforeStart/BeforeEnd edges, backward direction the reverse.
//
// TextPointers are guaranteed to stick with their nodes across editing
// operations.  For inserts, this happens automatically.  However, if the
// node a TextPointer points to is removed from the tree, it is expected
// that a TextPointer will follow its LogicalDirection to the closest neighbor
// node still living in the tree.
//
// Since we don't store references to TextPointers in the tree itself,
// we have to wait until a method on the TextPointer is called, then
// check if the position's node is still in the tree.  This operation is
// called synchronization, and the core method is SyncToTreeGeneration.
//
// SyncToTreeGeneration must be called on every public entry point before
// attempting to use the TextPointer.
//
// Since positions always point to node/edge pairs, if we want to allocate
// a position that references a character not on a node edge, we must split
// the text node at the character position.  If we did no other work, the
// tree could become extremely fragmented, with a text node allocated for
// each character.  To keep the tree from fragmenting, positions ref count
// the nodes they occupy.  We do some gymnastics using a finalizer on
// TextPointer, adding unreferenced positions to a list we check
// periodically in all public TextContainer methods.  Dead positions decrement
// their nodes' ref counts, and a text node whose ref count drops to zero will
// attempt to merge with neighbors.
public class TextPointer : ContentPosition, ITextPointer
{
    internal TextPointer(TextPointer textPointer)
    {
        ArgumentNullException.ThrowIfNull(textPointer);

        InitializeOffset(textPointer, 0, textPointer.GetGravityInternal());
    }

    // Creates a new TextPointer instance.
    internal TextPointer(TextPointer position, int offset)
    {
        ArgumentNullException.ThrowIfNull(position);

        InitializeOffset(position, offset, position.GetGravityInternal());
    }

    // Creates a new TextPointer instance.
    internal TextPointer(TextPointer position, LogicalDirection direction)
    {
        InitializeOffset(position, 0, direction);
    }

    // Creates a new TextPointer instance.
    internal TextPointer(TextPointer position, int offset, LogicalDirection direction)
    {
        InitializeOffset(position, offset, direction);
    }

    // Creates a new TextPointer instance.
    internal TextPointer(TextContainer textContainer, int offset, LogicalDirection direction)
    {
        if (offset < 1 || offset > textContainer.InternalSymbolCount - 1) throw new ArgumentException(SR.BadDistance);

        textContainer.GetNodeAndEdgeAtOffset(offset, out var node, out var edge);

        Initialize(textContainer, (TextTreeNode)node, edge, direction, textContainer.PositionGeneration, false, false,
            textContainer.LayoutGeneration);
    }

    // Creates a new TextPointer instance.
    internal TextPointer(TextContainer tree, TextTreeNode node, ElementEdge edge)
    {
        Initialize(tree, node, edge, LogicalDirection.Forward, tree.PositionGeneration, false, false,
            tree.LayoutGeneration);
    }

    // Creates a new TextPointer instance.
    internal TextPointer(TextContainer tree, TextTreeNode node, ElementEdge edge, LogicalDirection direction)
    {
        Initialize(tree, node, edge, direction, tree.PositionGeneration, false, false, tree.LayoutGeneration);
    }

    // Constructor equivalent to ITextPointer.CreatePointer
    internal TextPointer CreatePointer()
    {
        return new TextPointer(this);
    }

    // Constructor equivalent to ITextPointer.CreatePointer
    internal TextPointer CreatePointer(LogicalDirection gravity)
    {
        return new TextPointer(this, gravity);
    }

#if REFCOUNT_DEAD_TEXTPOINTERS
    // *** This code removed ***
    // The TextContainer originally was designed to ref count TextPointer references
    // to TextTreeNodes.  When a TextPointer is created, it addrefs its node.
    // When moved, it addrefs the destination and decrements the old position.
    // When finalized, it would decrement its final TextTreeNode.
    //
    // There are two problems with this code:
    // - The GC will null out managed fields occasionally.  This means we simply
    //   cannot use a finalizer.
    // - We don't really know/can't depend on how expensive it is to use the GC,
    //   and the whole scheme is an attempt at perf optimization.
    //
    // The current state of the code is that we still ref count on create and
    // move, but we've disabled the finalizer so TextPointers will reference
    // their final nodes "forever".  This leads to fragmentation: because
    // we split TextTreeTextNodes as TextPointer reference individual
    // characters.  However, there's an upper bound on the fragmentation
    // (we can't have more nodes than characters) and in practice no one
    // walks documents character by character.
    //
    // So, until we identify a specific perf problem, we're not attempting
    // to ressurect this code.
    //
    // If ever do identify fragmentation as a problem worth solving,
    // we can already think of at least three possible approaches:
    //
    // 1. Keep the existing logic, but instead of using a finalizer,
    //    store an array of WeakReferences on each node (usually null).
    //    Periodically check the array, pruning WeakReferences with
    //    null Targets.
    // 2. As above, but introduce a TextPointerNode instead of hanging
    //    arrays off other nodes.
    // 3. Keep a static array of TextContainers in memory, ref counted
    //    by TextPointers.  Restore the TextPointer finalizer, and in
    //    addition to decrementing the node ref count, decrement the
    //    TextContainer ref count.

    // This method adds the position to a list of "dead" positions (no
    // external references) that will be examined later to decrement
    // reference counts on nodes, and ultimately merge text nodes.
    //
    // It's important here that we don't do anything complicated
    // that might block the finalizer thread or cause too much
    // contention and hurt perf.  The same goes for code in
    // TextContainer.EmptyDeadPositionList that also uses the lock.
    ~TextPointer()
    {
        ArrayList deadPositionList;

        deadPositionList = _tree.DeadPositionList;

        lock (deadPositionList)
        {
            deadPositionList.Add(this);
        }
    }
#endif // REFCOUNT_DEAD_TEXTPOINTERS


    public bool IsInSameDocument(TextPointer textPosition)
    {
        ArgumentNullException.ThrowIfNull(textPosition);

        TextContainer.EmptyDeadPositionList();

        return TextContainer == textPosition.TextContainer;
    }

    public int CompareTo(TextPointer position)
    {
        int offsetThis;
        int offsetPosition;
        int result;

        TextContainer.EmptyDeadPositionList();

        ValidationHelper.VerifyPosition(TextContainer, position);

        SyncToTreeGeneration();
        position.SyncToTreeGeneration();

        offsetThis = GetSymbolOffset();
        offsetPosition = position.GetSymbolOffset();

        if (offsetThis < offsetPosition)
            result = -1;
        else if (offsetThis > offsetPosition)
            result = +1;
        else
            result = 0;

        return result;
    }

    public TextPointerContext GetPointerContext(LogicalDirection direction)
    {
        ValidationHelper.VerifyDirection(direction, "direction");

        TextContainer.EmptyDeadPositionList();

        SyncToTreeGeneration();

        return direction == LogicalDirection.Forward
            ? GetPointerContextForward(Node, Edge)
            : GetPointerContextBackward(Node, Edge);
    }

    public int GetTextRunLength(LogicalDirection direction)
    {
        ValidationHelper.VerifyDirection(direction, "direction");

        TextContainer.EmptyDeadPositionList();

        SyncToTreeGeneration();

        var count = 0;

        // Combine adjacent text nodes into a single run.
        // This isn't just a perf optimization.  Because text positions
        // split text nodes, if we just returned a single node's text
        // callers would see strange side effects where position.GetTextLength() !=
        // position.GetText if a position is moved between the calls.
        if (TextContainer.PlainTextOnly)
        {
            // Optimize for TextBox, which only ever contains (sometimes
            // very large quantities of) text nodes.
            Invariant.Assert(GetScopingNode() is TextTreeRootNode);

            if (direction == LogicalDirection.Forward)
                count = TextContainer.InternalSymbolCount - GetSymbolOffset() - 1;
            else
                count = GetSymbolOffset() - 1;
        }
        else
        {
            TextTreeNode textNode = GetAdjacentTextNodeSibling(direction);

            while (textNode != null)
            {
                count += textNode.SymbolCount;
                textNode =
                    (direction == LogicalDirection.Forward ? textNode.GetNextNode() : textNode.GetPreviousNode()) as
                    TextTreeTextNode;
            }
        }

        return count;
    }

    public int GetOffsetToPosition(TextPointer position)
    {
        TextContainer.EmptyDeadPositionList();

        ValidationHelper.VerifyPosition(TextContainer, position);

        SyncToTreeGeneration();
        position.SyncToTreeGeneration();

        return position.GetSymbolOffset() - GetSymbolOffset();
    }

    public string GetTextInRun(LogicalDirection direction)
    {
        ValidationHelper.VerifyDirection(direction, "direction");

        return TextPointerBase.GetTextInRun(this, direction);
    }

    public int GetTextInRun(LogicalDirection direction, char[] textBuffer, int startIndex, int count)
    {
        TextTreeTextNode textNode;

        ValidationHelper.VerifyDirection(direction, "direction");

        SyncToTreeGeneration();

        textNode = GetAdjacentTextNodeSibling(direction);

        return textNode == null
            ? 0
            : GetTextInRun(TextContainer, GetSymbolOffset(), textNode, -1, direction, textBuffer, startIndex, count);
    }

    public DependencyObject GetAdjacentElement(LogicalDirection direction)
    {
        ValidationHelper.VerifyDirection(direction, "direction");

        TextContainer.EmptyDeadPositionList();
        SyncToTreeGeneration();

        return GetAdjacentElement(Node, Edge, direction);
    }

    public TextPointer GetPositionAtOffset(int offset)
    {
        return GetPositionAtOffset(offset, LogicalDirection);
    }

    public TextPointer GetPositionAtOffset(int offset, LogicalDirection direction)
    {
        TextPointer position = new(this, direction);
        var actualCount = position.MoveByOffset(offset);
        if (actualCount == offset)
        {
            position.Freeze();
            return position;
        }

        return null;
    }

    public TextPointer GetNextContextPosition(LogicalDirection direction)
    {
        return (TextPointer)((ITextPointer)this).GetNextContextPosition(direction);
    }

    public TextPointer GetInsertionPosition(LogicalDirection direction)
    {
        return (TextPointer)((ITextPointer)this).GetInsertionPosition(direction);
    }

    // Used for pointer normalization in cases when direction does not matter.
    internal TextPointer GetInsertionPosition()
    {
        return GetInsertionPosition(LogicalDirection.Forward);
    }

    public TextPointer GetNextInsertionPosition(LogicalDirection direction)
    {
        return (TextPointer)((ITextPointer)this).GetNextInsertionPosition(direction);
    }

    public TextPointer GetLineStartPosition(int count)
    {
        var lineStartPosition = GetLineStartPosition(count, out var actualCount);

        return actualCount != count ? null : lineStartPosition;
    }

    public TextPointer GetLineStartPosition(int count, out int actualCount)
    {
        ValidateLayout();

        TextPointer position = new(this);

        if (HasValidLayout)
            actualCount = position.MoveToLineBoundary(count);
        else
            actualCount = 0;

        position.SetLogicalDirection(LogicalDirection.Forward);
        position.Freeze();

        return position;
    }

    public Rect GetCharacterRect(LogicalDirection direction)
    {
        ValidationHelper.VerifyDirection(direction, "direction");

        TextContainer.EmptyDeadPositionList();
        SyncToTreeGeneration();

        ValidateLayout();

        if (!HasValidLayout) return Rect.Empty;

        return TextPointerBase.GetCharacterRect(this, direction);
    }

    public void InsertTextInRun(string textData)
    {
        ArgumentNullException.ThrowIfNull(textData);

        TextContainer.EmptyDeadPositionList();
        SyncToTreeGeneration();

        TextPointer insertPosition;

        if (TextSchema.IsInTextContent(this))
            insertPosition = this;
        else
            insertPosition = TextRangeEditTables.EnsureInsertionPosition(this);

        TextContainer.BeginChange();
        try
        {
            TextContainer.InsertTextInternal(insertPosition, textData);
        }
        finally
        {
            TextContainer.EndChange();
        }
    }

    public int DeleteTextInRun(int count)
    {
        TextContainer.EmptyDeadPositionList();
        SyncToTreeGeneration();

        // TextSchema Validation
        if (!TextSchema.IsInTextContent(this)) return 0;

        // Direction to delete text in run
        var direction = count < 0 ? LogicalDirection.Backward : LogicalDirection.Forward;

        // Get text run length in given direction
        var maxDeleteCount = GetTextRunLength(direction);

        // Truncate count if it extends past the run in given direction
        if (count > 0 && count > maxDeleteCount)
            count = maxDeleteCount;
        else if (count < 0 && count < -maxDeleteCount) count = -maxDeleteCount;

        // Get a new pointer for deletion
        TextPointer deleteToPosition = new(this, count);

        TextContainer.BeginChange();
        try
        {
            if (count > 0)
                TextContainer.DeleteContentInternal(this, deleteToPosition);
            else if (count < 0) TextContainer.DeleteContentInternal(deleteToPosition, this);
        }
        finally
        {
            TextContainer.EndChange();
        }

        return count;
    }

    internal void InsertTextElement(TextElement textElement)
    {
        Invariant.Assert(textElement != null);

        TextContainer.EmptyDeadPositionList();
        SyncToTreeGeneration();

        ValidationHelper.ValidateChild(this, textElement, nameof(textElement));

        if (textElement.Parent != null)
            throw new InvalidOperationException(SR.TextPointer_CannotInsertTextElementBecauseItBelongsToAnotherTree);
        textElement.RepositionWithContent(this);
    }

    public TextPointer InsertParagraphBreak()
    {
        TextContainer.EmptyDeadPositionList();
        SyncToTreeGeneration();

        if (TextContainer.Parent != null)
        {
            var containerType = TextContainer.Parent.GetType();
            if (!TextSchema.IsValidChildOfContainer(containerType, typeof(Paragraph)))
                throw new InvalidOperationException(SR.Format(SR.TextSchema_IllegalElement, "Paragraph",
                    containerType));
        }

        var ancestor = GetNonMergeableInlineAncestor();

        if (ancestor != null)
            // Cannot split a hyperlink element!
            throw new InvalidOperationException(SR.Format(SR.TextSchema_CannotSplitElement, ancestor.GetType().Name));

        TextPointer position;

        TextContainer.BeginChange();
        try
        {
            position = TextRangeEdit.InsertParagraphBreak(this, /*moveIntoSecondParagraph:*/true);
        }
        finally
        {
            TextContainer.EndChange();
        }

        return position;
    }

    public TextPointer InsertLineBreak()
    {
        TextContainer.EmptyDeadPositionList();
        SyncToTreeGeneration();

        TextPointer position;

        TextContainer.BeginChange();
        try
        {
            position = TextRangeEdit.InsertLineBreak(this);
        }
        finally
        {
            TextContainer.EndChange();
        }

        return position;
    }

    public override string ToString()
    {
#if DEBUG
        return $"TextPointer Id={DebugId} NodeId={Node.DebugId} Edge={Edge}";
#else
        return base.ToString();
#endif // DEBUG
    }


    // Internal methods that depend on this property:
    //  - MoveToNextCaretPosition
    //  - MoveToBackspaceCaretPosition
    public bool HasValidLayout => TextContainer.TextView == null
        ? false
        : TextContainer.TextView.IsValid && TextContainer.TextView.Contains(this);

    public LogicalDirection LogicalDirection => GetGravityInternal();

    public DependencyObject Parent
    {
        get
        {
            TextContainer.EmptyDeadPositionList();
            SyncToTreeGeneration();

            return GetLogicalTreeNode();
        }
    }

    public bool IsAtInsertionPosition
    {
        get
        {
            TextContainer.EmptyDeadPositionList();
            SyncToTreeGeneration();

            return TextPointerBase.IsAtInsertionPosition(this);
        }
    }

    public bool IsAtLineStartPosition
    {
        get
        {
            TextContainer.EmptyDeadPositionList();
            SyncToTreeGeneration();

            ValidateLayout();

            if (!HasValidLayout) return false;

            var lineRange = TextContainer.TextView.GetLineRange(this);

            // Null lineRange if no layout is available.
            if (!lineRange.IsNull)
            {
                TextPointer position = new(this);
                var backwardContext = position.GetPointerContext(LogicalDirection.Backward);

                // Skip past any formatting.
                while ((backwardContext == TextPointerContext.ElementStart ||
                        backwardContext == TextPointerContext.ElementEnd) &&
                       TextSchema.IsFormattingType(position.GetAdjacentElement(LogicalDirection.Backward).GetType()))
                {
                    position.MoveToNextContextPosition(LogicalDirection.Backward);
                    backwardContext = position.GetPointerContext(LogicalDirection.Backward);
                }

                if (position.CompareTo((TextPointer)lineRange.Start) <= 0) return true;
            }

            return false;
        }
    }

    public Paragraph Paragraph
    {
        get
        {
            TextContainer.EmptyDeadPositionList();
            SyncToTreeGeneration();

            return ParentBlock as Paragraph;
        }
    }

    internal Block ParagraphOrBlockUIContainer
    {
        //  Introduce a new class - common base for Paragraph and BlockUIContainer
        get
        {
            TextContainer.EmptyDeadPositionList();
            SyncToTreeGeneration();

            var parentBlock = ParentBlock;
            return parentBlock is Paragraph || parentBlock is BlockUIContainer ? parentBlock : null;
        }
    }

    public TextPointer DocumentStart => TextContainer.Start;

    public TextPointer DocumentEnd => TextContainer.End;


    // Returns this TextPointer's topmost Inline ancestor, which is not a mergeable (or splittable) Inline element. (e.g. Hyperlink)
    internal Inline GetNonMergeableInlineAncestor()
    {
        var ancestor = Parent as Inline;

        while (ancestor != null && TextSchema.IsMergeableInline(ancestor.GetType()))
            ancestor = ancestor.Parent as Inline;

        return ancestor;
    }

    // Returns this TextPointer's closest ListItem ancestor.
    internal ListItem GetListAncestor()
    {
        var ancestor = Parent as TextElement;

        while (ancestor is not null and not ListItem) ancestor = ancestor.Parent as TextElement;

        return ancestor as ListItem;
    }

    internal static int GetTextInRun(TextContainer textContainer, int symbolOffset, TextTreeTextNode textNode,
        int nodeOffset, LogicalDirection direction, char[] textBuffer, int startIndex, int count)
    {
        int skipCount;
        int finalCount;

        ArgumentNullException.ThrowIfNull(textBuffer);
        if (startIndex < 0) throw new ArgumentException(SR.Format(SR.NegativeValue, "startIndex"));
        if (startIndex > textBuffer.Length)
            throw new ArgumentException(SR.Format(SR.StartIndexExceedsBufferSize, startIndex, textBuffer.Length));
        if (count < 0) throw new ArgumentException(SR.Format(SR.NegativeValue, "count"));
        if (count > textBuffer.Length - startIndex)
            throw new ArgumentException(SR.Format(SR.MaxLengthExceedsBufferSize, count, textBuffer.Length, startIndex));
        Invariant.Assert(textNode != null, "textNode is expected to be non-null");

        textContainer.EmptyDeadPositionList();

        if (nodeOffset < 0)
        {
            skipCount = 0;
        }
        else
        {
            skipCount = direction == LogicalDirection.Forward ? nodeOffset : textNode.SymbolCount - nodeOffset;
            symbolOffset += nodeOffset;
        }

        finalCount = 0;

        // Loop and combine adjacent text nodes into a single run.
        // This isn't just a perf optimization.  Because text positions
        // split text nodes, if we just returned a single node's text
        // callers would see strange side effects where position.GetTextLength() !=
        // position.GetText() if another position is moved between the calls.
        while (textNode != null)
        {
            // Never return more textBuffer than the text following this position in the current text node.
            finalCount += Math.Min(count - finalCount, textNode.SymbolCount - skipCount);
            skipCount = 0;
            if (finalCount == count)
                break;
            textNode =
                (direction == LogicalDirection.Forward ? textNode.GetNextNode() : textNode.GetPreviousNode()) as
                TextTreeTextNode;
        }

        // If we're reading backwards, need to fixup symbolOffset to point into the node.
        if (direction == LogicalDirection.Backward) symbolOffset -= finalCount;

        if (finalCount > 0) // We may not have allocated textContainer.RootTextBlock if no text was ever inserted.
            TextTreeText.ReadText(textContainer.RootTextBlock, symbolOffset, finalCount, textBuffer, startIndex);

        return finalCount;
    }

    internal static DependencyObject GetAdjacentElement(TextTreeNode node, ElementEdge edge, LogicalDirection direction)
    {
        TextTreeNode adjacentNode;
        DependencyObject element;

        adjacentNode = GetAdjacentNode(node, edge, direction);

        if (adjacentNode is TextTreeObjectNode)
            element = ((TextTreeObjectNode)adjacentNode).EmbeddedElement;
        else if (adjacentNode is TextTreeTextElementNode)
            element = ((TextTreeTextElementNode)adjacentNode).TextElement;
        else
            // We're adjacent to a text node, or have no sibling in the specified direction.
            element = null;

        return element;
    }

    internal void MoveToPosition(TextPointer textPosition)
    {
        ValidationHelper.VerifyPosition(TextContainer, textPosition);

        VerifyNotFrozen();

        TextContainer.EmptyDeadPositionList();

        SyncToTreeGeneration();
        textPosition.SyncToTreeGeneration();

        MoveToNode(TextContainer, textPosition.Node, textPosition.Edge);
    }

    internal int MoveByOffset(int offset)
    {
        int symbolOffset;
        int currentOffset;

        VerifyNotFrozen();

        TextContainer.EmptyDeadPositionList();

        SyncToTreeGeneration();

        if (offset != 0)
        {
            currentOffset = GetSymbolOffset();
            symbolOffset = unchecked(currentOffset + offset);

            if (symbolOffset < 1)
            {
                if (offset > 0)
                {
                    // Rolled past Int32.MaxValue.  Go to end of doc.
                    symbolOffset = TextContainer.InternalSymbolCount - 1;
                    offset = symbolOffset - currentOffset;
                }
                else
                {
                    // Underflow.  Go to start of doc.
                    offset += 1 - symbolOffset;
                    symbolOffset = 1;
                }
            }
            else if (symbolOffset > TextContainer.InternalSymbolCount - 1)
            {
                // Overflow.  Go to end of doc.
                // NB: there's no symmetric check here for rolling under with distance=Int32.MinValue.
                // Since GetSymbolOffset is always positive, we can't roll-around with a min value.
                offset -= symbolOffset - (TextContainer.InternalSymbolCount - 1);
                symbolOffset = TextContainer.InternalSymbolCount - 1;
            }

            TextContainer.GetNodeAndEdgeAtOffset(symbolOffset, out var node, out var edge);
            MoveToNode(TextContainer, (TextTreeNode)node, edge);
        }

        return offset;
    }

    internal bool MoveToNextContextPosition(LogicalDirection direction)
    {
        TextTreeNode node;
        ElementEdge edge;
        bool moved;

        ValidationHelper.VerifyDirection(direction, "direction");
        VerifyNotFrozen();

        TextContainer.EmptyDeadPositionList();

        SyncToTreeGeneration();

        if (direction == LogicalDirection.Forward)
            moved = GetNextNodeAndEdge(out node, out edge);
        else
            moved = GetPreviousNodeAndEdge(out node, out edge);

        if (moved)
        {
            SetNodeAndEdge(AdjustRefCounts(node, edge, Node, Edge), edge);
            DebugAssertGeneration();
        }

        AssertState();

        return moved;
    }


    internal bool MoveToInsertionPosition(LogicalDirection direction)
    {
        ValidationHelper.VerifyDirection(direction, "direction");
        VerifyNotFrozen();

        TextContainer.EmptyDeadPositionList();
        SyncToTreeGeneration();

        return TextPointerBase.MoveToInsertionPosition(this, direction);
    }

    internal bool MoveToNextInsertionPosition(LogicalDirection direction)
    {
        ValidationHelper.VerifyDirection(direction, "direction");
        VerifyNotFrozen();

        TextContainer.EmptyDeadPositionList();
        SyncToTreeGeneration();

        return TextPointerBase.MoveToNextInsertionPosition(this, direction);
    }

    internal int MoveToLineBoundary(int count)
    {
        VerifyNotFrozen();

        ValidateLayout();

        if (!HasValidLayout) return 0;

        TextContainer.EmptyDeadPositionList();
        SyncToTreeGeneration();

        return TextPointerBase.MoveToLineBoundary(this, TextContainer.TextView, count);
    }

    internal void InsertUIElement(UIElement uiElement)
    {
        ArgumentNullException.ThrowIfNull(uiElement);

        TextContainer.EmptyDeadPositionList();
        SyncToTreeGeneration();

        ValidationHelper.ValidateChild(this, uiElement, nameof(uiElement));

        if (!((TextElement)Parent).IsEmpty) // the parent may be InlineUIContainer or BlockUIContainer
            throw new InvalidOperationException(SR.TextSchema_UIElementNotAllowedInThisPosition);

        TextContainer.BeginChange();
        try
        {
            TextContainer.InsertEmbeddedObjectInternal(this, uiElement);
        }
        finally
        {
            TextContainer.EndChange();
        }
    }

    // consider adding this to public API.
    internal TextElement GetAdjacentElementFromOuterPosition(LogicalDirection direction)
    {
        TextTreeTextElementNode elementNode;

        TextContainer.EmptyDeadPositionList();
        SyncToTreeGeneration();

        elementNode = GetAdjacentTextElementNodeSibling(direction);
        return elementNode?.TextElement;
    }

    internal void SetLogicalDirection(LogicalDirection direction)
    {
        SplayTreeNode newNode;
        ElementEdge edge;

        ValidationHelper.VerifyDirection(direction, "direction");

        VerifyNotFrozen();

        TextContainer.EmptyDeadPositionList();

        if (GetGravityInternal() != direction)
        {
            SyncToTreeGeneration();

            newNode = Node;

            // We need to shift nodes to match the new gravity.
            switch (Edge)
            {
                case ElementEdge.BeforeStart:
                    newNode = Node.GetPreviousNode();
                    if (newNode != null)
                    {
                        // Move to the previous sibling.
                        edge = ElementEdge.AfterEnd;
                    }
                    else
                    {
                        // Move to parent inner edge.
                        newNode = Node.GetContainingNode();
                        Invariant.Assert(newNode != null, "Bad tree state: newNode must be non-null (BeforeStart)");
                        edge = ElementEdge.AfterStart;
                    }

                    break;

                case ElementEdge.AfterStart:
                    newNode = Node.GetFirstContainedNode();
                    if (newNode != null)
                    {
                        // Move to first child.
                        edge = ElementEdge.BeforeStart;
                    }
                    else
                    {
                        // Move to opposite edge.
                        newNode = Node;
                        edge = ElementEdge.BeforeEnd;
                    }

                    break;

                case ElementEdge.BeforeEnd:
                    newNode = Node.GetLastContainedNode();
                    if (newNode != null)
                    {
                        // Move to last child.
                        edge = ElementEdge.AfterEnd;
                    }
                    else
                    {
                        // Move to opposite edge.
                        newNode = Node;
                        edge = ElementEdge.AfterStart;
                    }

                    break;

                case ElementEdge.AfterEnd:
                    newNode = Node.GetNextNode();
                    if (newNode != null)
                    {
                        // Move to the next sibling.
                        edge = ElementEdge.BeforeStart;
                    }
                    else
                    {
                        // Move to parent inner edge.
                        newNode = Node.GetContainingNode();
                        Invariant.Assert(newNode != null, "Bad tree state: newNode must be non-null (AfterEnd)");
                        edge = ElementEdge.BeforeEnd;
                    }

                    break;

                default:
                    Invariant.Assert(false, "Bad ElementEdge value");
                    edge = Edge;
                    break;
            }

            SetNodeAndEdge(AdjustRefCounts((TextTreeNode)newNode, edge, Node, Edge), edge);
            Invariant.Assert(GetGravityInternal() == direction, "Inconsistent position gravity");
        }
    }

    internal bool IsFrozen
    {
        get
        {
            TextContainer.EmptyDeadPositionList();

            return (_flags & (uint)Flags.IsFrozen) == (uint)Flags.IsFrozen;
        }
    }

    internal void Freeze()
    {
        TextContainer.EmptyDeadPositionList();

        SetIsFrozen();
    }

    internal TextPointer GetFrozenPointer(LogicalDirection logicalDirection)
    {
        ValidationHelper.VerifyDirection(logicalDirection, "logicalDirection");

        TextContainer.EmptyDeadPositionList();

        return (TextPointer)TextPointerBase.GetFrozenPointer(this, logicalDirection);
    }

    void ITextPointer.SetLogicalDirection(LogicalDirection direction)
    {
        SetLogicalDirection(direction);
    }

    int ITextPointer.CompareTo(ITextPointer position)
    {
        return CompareTo((TextPointer)position);
    }

    int ITextPointer.CompareTo(StaticTextPointer position)
    {
        int offsetThis;
        int offsetPosition;
        int result;

        offsetThis = Offset + 1;
        offsetPosition = TextContainer.GetInternalOffset(position);

        if (offsetThis < offsetPosition)
            result = -1;
        else if (offsetThis > offsetPosition)
            result = +1;
        else
            result = 0;

        return result;
    }

    int ITextPointer.GetOffsetToPosition(ITextPointer position)
    {
        return GetOffsetToPosition((TextPointer)position);
    }

    TextPointerContext ITextPointer.GetPointerContext(LogicalDirection direction)
    {
        return GetPointerContext(direction);
    }

    int ITextPointer.GetTextRunLength(LogicalDirection direction)
    {
        return GetTextRunLength(direction);
    }

    // <see cref="System.Windows.Documents.ITextPointer.GetTextInRun"/>
    string ITextPointer.GetTextInRun(LogicalDirection direction)
    {
        return TextPointerBase.GetTextInRun(this, direction);
    }

    int ITextPointer.GetTextInRun(LogicalDirection direction, char[] textBuffer, int startIndex, int count)
    {
        return GetTextInRun(direction, textBuffer, startIndex, count);
    }

    object ITextPointer.GetAdjacentElement(LogicalDirection direction)
    {
        return GetAdjacentElement(direction);
    }

    Type ITextPointer.GetElementType(LogicalDirection direction)
    {
        DependencyObject element;

        ValidationHelper.VerifyDirection(direction, "direction");

        TextContainer.EmptyDeadPositionList();

        SyncToTreeGeneration();

        element = GetElement(direction);

        return element?.GetType();
    }

    bool ITextPointer.HasEqualScope(ITextPointer position)
    {
        TextTreeNode parent1;
        TextTreeNode parent2;
        TextPointer textPointer;

        TextContainer.EmptyDeadPositionList();

        ValidationHelper.VerifyPosition(TextContainer, position);

        textPointer = (TextPointer)position;

        SyncToTreeGeneration();
        textPointer.SyncToTreeGeneration();

        parent1 = GetScopingNode();
        parent2 = textPointer.GetScopingNode();

        return parent1 == parent2;
    }

    // Candidate for replacing MoveToNextContextPosition for immutable TextPointer model
    ITextPointer ITextPointer.GetNextContextPosition(LogicalDirection direction)
    {
        var pointer = ((ITextPointer)this).CreatePointer();
        if (pointer.MoveToNextContextPosition(direction))
            pointer.Freeze();
        else
            pointer = null;
        return pointer;
    }

    // Candidate for replacing MoveToInsertionPosition for immutable TextPointer model
    ITextPointer ITextPointer.GetInsertionPosition(LogicalDirection direction)
    {
        var pointer = ((ITextPointer)this).CreatePointer();
        pointer.MoveToInsertionPosition(direction);
        pointer.Freeze();
        return pointer;
    }

    // Returns the closest insertion position, treating all unicode code points
    // as valid insertion positions.  A useful performance win over
    // GetNextInsertionPosition when only formatting scopes are important.
    ITextPointer ITextPointer.GetFormatNormalizedPosition(LogicalDirection direction)
    {
        var pointer = ((ITextPointer)this).CreatePointer();
        TextPointerBase.MoveToFormatNormalizedPosition(pointer, direction);
        pointer.Freeze();
        return pointer;
    }

    // Candidate for replacing MoveToNextInsertionPosition for immutable TextPointer model
    ITextPointer ITextPointer.GetNextInsertionPosition(LogicalDirection direction)
    {
        var pointer = ((ITextPointer)this).CreatePointer();
        if (pointer.MoveToNextInsertionPosition(direction))
            pointer.Freeze();
        else
            pointer = null;
        return pointer;
    }

    object ITextPointer.GetValue(DependencyProperty formattingProperty)
    {
        DependencyObject parent;
        object val;

        ArgumentNullException.ThrowIfNull(formattingProperty);

        TextContainer.EmptyDeadPositionList();

        SyncToTreeGeneration();

        parent = GetDependencyParent();

        if (parent == null)
            val = DependencyProperty.UnsetValue;
        else
            val = parent.GetValue(formattingProperty);

        return val;
    }

    object ITextPointer.ReadLocalValue(DependencyProperty formattingProperty)
    {
        TextElement element;

        ArgumentNullException.ThrowIfNull(formattingProperty);

        TextContainer.EmptyDeadPositionList();

        SyncToTreeGeneration();

        element = Parent as TextElement;
        if (element == null) throw new InvalidOperationException(SR.Format(SR.NoScopingElement, "This TextPointer"));

        return element.ReadLocalValue(formattingProperty);
    }

    LocalValueEnumerator ITextPointer.GetLocalValueEnumerator()
    {
        DependencyObject element;

        TextContainer.EmptyDeadPositionList();

        SyncToTreeGeneration();

        element = Parent as TextElement;
        if (element == null)
            //  Look into adding an empty ctor to LocalValueEnumerator.
            return new DependencyObject().GetLocalValueEnumerator();

        return element.GetLocalValueEnumerator();
    }

    ITextPointer ITextPointer.CreatePointer()
    {
        return ((ITextPointer)this).CreatePointer(0, LogicalDirection);
    }

    StaticTextPointer ITextPointer.CreateStaticPointer()
    {
        TextContainer.EmptyDeadPositionList();
        SyncToTreeGeneration();

        return new StaticTextPointer(TextContainer, Node, Node.GetOffsetFromEdge(Edge));
    }

    ITextPointer ITextPointer.CreatePointer(int offset)
    {
        return ((ITextPointer)this).CreatePointer(offset, LogicalDirection);
    }

    ITextPointer ITextPointer.CreatePointer(LogicalDirection gravity)
    {
        return ((ITextPointer)this).CreatePointer(0, gravity);
    }

    ITextPointer ITextPointer.CreatePointer(int offset, LogicalDirection gravity)
    {
        return new TextPointer(this, offset, gravity);
    }

    // <see cref="ITextPointer.Freeze"/>
    void ITextPointer.Freeze()
    {
        Freeze();
    }

    ITextPointer ITextPointer.GetFrozenPointer(LogicalDirection logicalDirection)
    {
        return GetFrozenPointer(logicalDirection);
    }

    // Worker for Min, accepts any ITextPointer.
    bool ITextPointer.MoveToNextContextPosition(LogicalDirection direction)
    {
        return MoveToNextContextPosition(direction);
    }

    int ITextPointer.MoveByOffset(int offset)
    {
        return MoveByOffset(offset);
    }

    void ITextPointer.MoveToPosition(ITextPointer position)
    {
        MoveToPosition((TextPointer)position);
    }

    void ITextPointer.MoveToElementEdge(ElementEdge edge)
    {
        MoveToElementEdge(edge);
    }

    internal void MoveToElementEdge(ElementEdge edge)
    {
        TextTreeTextElementNode elementNode;

        ValidationHelper.VerifyElementEdge(edge, "edge");
        VerifyNotFrozen();

        TextContainer.EmptyDeadPositionList();

        SyncToTreeGeneration();

        var scopingNode = GetScopingNode();
        elementNode = scopingNode as TextTreeTextElementNode;
        if (elementNode == null)
        {
            // if we're at the root of the tree, the pointer is
            // already at the element edge, and nothing more need be done.
            // This case can arise when a text tree contains only a
            // BlockUIContainer (and no text)
            if (scopingNode is TextTreeRootNode) return;

            throw new InvalidOperationException(SR.Format(SR.NoScopingElement, "This TextNavigator"));
        }

        MoveToNode(TextContainer, elementNode, edge);
    }

    // <see cref="TextPointer.MoveToLineBoundary"/>
    int ITextPointer.MoveToLineBoundary(int count)
    {
        return MoveToLineBoundary(count);
    }

    // <see cref="TextPointer.GetCharacterRect"/>
    Rect ITextPointer.GetCharacterRect(LogicalDirection direction)
    {
        return GetCharacterRect(direction);
    }

    bool ITextPointer.MoveToInsertionPosition(LogicalDirection direction)
    {
        return MoveToInsertionPosition(direction);
    }

    bool ITextPointer.MoveToNextInsertionPosition(LogicalDirection direction)
    {
        return MoveToNextInsertionPosition(direction);
    }

    // The caret methods are debug only until we actually start to use them.
    //  enable this code in retail once it is used.
#if DEBUG
    internal bool MoveToCaretPosition(LogicalDirection contentDirection)
    {
        TextPointer position;
        LogicalDirection oppositeDirection;
        bool moved;

        ValidationHelper.VerifyDirection(contentDirection, "contentDirection");

        TextContainer.EmptyDeadPositionList();
        SyncToTreeGeneration();

        VerifyNotFrozen();

        ValidateLayout();

        if (!HasValidLayout) return false;

        moved = false;

        if (!TextContainer.TextView.IsAtCaretUnitBoundary(this))
        {
            oppositeDirection = contentDirection == LogicalDirection.Forward
                ? LogicalDirection.Backward
                : LogicalDirection.Forward;
            position = (TextPointer)TextContainer.TextView.GetNextCaretUnitPosition(this, oppositeDirection);
            MoveToPosition(position);
            moved = true;
        }

        return moved;
    }

    internal bool MoveToNextCaretPosition(LogicalDirection direction)
    {
        TextPointer position;
        bool moved;

        ValidationHelper.VerifyDirection(direction, "direction");

        TextContainer.EmptyDeadPositionList();
        SyncToTreeGeneration();

        VerifyNotFrozen();

        ValidateLayout();

        if (!HasValidLayout) return false;

        position = (TextPointer)TextContainer.TextView.GetNextCaretUnitPosition(this, direction);
        moved = false;

        if (CompareTo(position) != 0)
        {
            MoveToPosition(position);
            moved = true;
        }

        return moved;
    }

    internal bool MoveToBackspaceCaretPosition()
    {
        TextPointer position;
        bool moved;

        TextContainer.EmptyDeadPositionList();
        SyncToTreeGeneration();

        VerifyNotFrozen();

        ValidateLayout();

        if (!HasValidLayout) return false;

        position = (TextPointer)TextContainer.TextView.GetBackspaceCaretUnitPosition(this);
        moved = false;

        if (CompareTo(position) != 0)
        {
            MoveToPosition(position);
            moved = true;
        }

        return moved;
    }
#endif

    void ITextPointer.InsertTextInRun(string textData)
    {
        InsertTextInRun(textData);
    }

    //  this method no longer has a matching public analogue.
    // We should consider removing it, probably replacing it with
    // DeleteTextInRun.
    // Also need to consider whether or not it's appropriate to create a
    // default change block here.
    void ITextPointer.DeleteContentToPosition(ITextPointer limit)
    {
        TextContainer.BeginChange();
        try
        {
            // DeleteContent is clever enough to handle the this > limit case.
            TextRangeEditTables.DeleteContent(this, (TextPointer)limit);
        }
        finally
        {
            TextContainer.EndChange();
        }
    }

    bool ITextPointer.ValidateLayout()
    {
        return ValidateLayout();
    }

    internal bool ValidateLayout()
    {
        return TextPointerBase.ValidateLayout(this, TextContainer.TextView);
    }

    // Returns the TextTreeTextNode in the direction indicated bordering
    // a TextPointer, or null if no such node exists.
    internal TextTreeTextNode GetAdjacentTextNodeSibling(LogicalDirection direction)
    {
        return GetAdjacentSiblingNode(direction) as TextTreeTextNode;
    }

    // Returns the TextTreeTextNode in the direction indicated bordering
    // a TextPointer, or null if no such node exists.
    internal static TextTreeTextNode GetAdjacentTextNodeSibling(TextTreeNode node, ElementEdge edge,
        LogicalDirection direction)
    {
        return GetAdjacentSiblingNode(node, edge, direction) as TextTreeTextNode;
    }

    // Returns the TextTreeTextNode in the direction indicated bordering
    // a TextPointer, or null if no such node exists.
    internal TextTreeTextElementNode GetAdjacentTextElementNodeSibling(LogicalDirection direction)
    {
        return GetAdjacentSiblingNode(direction) as TextTreeTextElementNode;
    }

    // Returns the TextTreeTextNode in the direction indicated bordering
    // a TextPointer, or null if no such node exists.
    internal TextTreeTextElementNode GetAdjacentTextElementNode(LogicalDirection direction)
    {
        return GetAdjacentNode(direction) as TextTreeTextElementNode;
    }

    // Returns the sibling node (ie, node in the same scope) in the direction indicated bordering
    // a TextPointer, or null if no such node exists.
    internal TextTreeNode GetAdjacentSiblingNode(LogicalDirection direction)
    {
        DebugAssertGeneration();

        return GetAdjacentSiblingNode(Node, Edge, direction);
    }

    internal static TextTreeNode GetAdjacentSiblingNode(TextTreeNode node, ElementEdge edge, LogicalDirection direction)
    {
        SplayTreeNode sibling;

        if (direction == LogicalDirection.Forward)
            sibling = edge switch
            {
                ElementEdge.BeforeStart => node,
                ElementEdge.AfterStart => node.GetFirstContainedNode(),
                ElementEdge.AfterEnd => node.GetNextNode(),
                _ => null
            };
        else // direction == LogicalDirection.Backward
            sibling = edge switch
            {
                ElementEdge.BeforeStart => node.GetPreviousNode(),
                ElementEdge.BeforeEnd => node.GetLastContainedNode(),
                ElementEdge.AfterEnd => node,
                _ => null
            };

        return (TextTreeNode)sibling;
    }

    // Returns the symbol offset within the TextContainer of this Position.
    internal int GetSymbolOffset()
    {
        DebugAssertGeneration();

        return GetSymbolOffset(TextContainer, Node, Edge);
    }

    // Returns the symbol offset within the TextContainer of this Position.
    internal static int GetSymbolOffset(TextContainer tree, TextTreeNode node, ElementEdge edge)
    {
        int offset;

        switch (edge)
        {
            case ElementEdge.BeforeStart:
                offset = node.GetSymbolOffset(tree.Generation);
                break;

            case ElementEdge.AfterStart:
                offset = node.GetSymbolOffset(tree.Generation) + 1;
                break;

            case ElementEdge.BeforeEnd:
                offset = node.GetSymbolOffset(tree.Generation) + node.SymbolCount - 1;
                break;

            case ElementEdge.AfterEnd:
                offset = node.GetSymbolOffset(tree.Generation) + node.SymbolCount;
                break;

            default:
                Invariant.Assert(false, "Unknown value for position edge");
                offset = 0;
                break;
        }

        return offset;
    }

    // Returns the Logical Tree Node scoping this position.
    internal DependencyObject GetLogicalTreeNode()
    {
        DebugAssertGeneration();

        return GetScopingNode().GetLogicalTreeNode();
    }

    // Updates the position state if the node referenced by this position has
    // been removed from the TextContainer.  This method must be called before
    // referencing the position's state when a public entry point is called.
    internal void SyncToTreeGeneration()
    {
        SplayTreeNode node;
        SplayTreeNode searchNode;
        SplayTreeNode parentNode;
        SplayTreeNode splayNode;
        ElementEdge edge;
        TextTreeFixupNode fixup = null;

        // If the tree hasn't had any deletions since the last time we
        // checked there's no work to do.
        if (_generation == TextContainer.PositionGeneration)
            return;

        // Invalidate the caret unit boundary cache -- the surrounding
        // content may have changed.
        IsCaretUnitBoundaryCacheValid = false;

        node = Node;
        edge = Edge;

        // If we can find a fixup node in the ancestor chain, this position
        // needs to be updated.
        //
        // It's possible to have cascading deletes -- some content was
        // deleted, then the nodes pointed to by a fixup node were themselves
        // deleted, and so forth.  So we have to keep checking all the
        // way up to the root.

        while (true)
        {
            searchNode = node;
            splayNode = node;

            while (true)
            {
                parentNode = searchNode.ParentNode;
                if (parentNode == null) // The root node is always valid.
                    break;

                fixup = parentNode as TextTreeFixupNode;
                if (fixup != null)
                    break;

                if (searchNode.Role == SplayTreeNodeRole.LocalRoot)
                {
                    splayNode.Splay();
                    splayNode = parentNode;
                }

                searchNode = parentNode;
            }

            if (parentNode == null)
                break; // Checked all the way to the root, position is valid.

            // If we make it here we've found a fixup node.  Our gravity
            // tells us which direction to follow it.
            if (GetGravityInternal() == LogicalDirection.Forward)
            {
                if (edge == ElementEdge.BeforeStart && fixup.FirstContainedNode != null)
                {
                    // We get here if and only if a single TextElementNode was removed.
                    // Because only a single element was removed, we don't have to worry
                    // about whether the position was originally in some contained content.
                    // It originally pointed to the extracted node, so we can always
                    // move to contained content.
                    node = fixup.FirstContainedNode;
                    Invariant.Assert(edge == ElementEdge.BeforeStart, "edge BeforeStart is expected");
                }
                else
                {
                    node = fixup.NextNode;
                    edge = fixup.NextEdge;
                }
            }
            else
            {
                if (edge == ElementEdge.AfterEnd && fixup.LastContainedNode != null)
                {
                    // We get here if and only if a single TextElementNode was removed.
                    // Because only a single element was removed, we don't have to worry
                    // about whether the position was originally in some contained content.
                    // It originally pointed to the extracted node, so we can always
                    // move to contained content.
                    node = fixup.LastContainedNode;
                    Invariant.Assert(edge == ElementEdge.AfterEnd, "edge AfterEnd is expected");
                }
                else
                {
                    node = fixup.PreviousNode;
                    edge = fixup.PreviousEdge;
                }
            }
        }

        // Note we intentionally don't call AdjustRefCounts here.
        // We already incremented ref counts when the old target
        // node was deleted.
        SetNodeAndEdge((TextTreeNode)node, edge);

        // Update the position generation, so we don't do this work again
        // until the tree changes.
        _generation = TextContainer.PositionGeneration;

        AssertState();
    }

    // Returns the logical parent node of a text position.
    internal TextTreeNode GetScopingNode()
    {
        return GetScopingNode(Node, Edge);
    }

    internal static TextTreeNode GetScopingNode(TextTreeNode node, ElementEdge edge)
    {
        var scopingNode = edge switch
        {
            ElementEdge.BeforeStart or ElementEdge.AfterEnd => (TextTreeNode)node.GetContainingNode(),
            _ => node
        };
        return scopingNode;
    }

    // Debug only -- asserts this TextPointer is synchronized to the current tree generation.
    internal void DebugAssertGeneration()
    {
        Invariant.Assert(_generation == TextContainer.PositionGeneration,
            "TextPointer not synchronized to tree generation!");
    }

    internal bool GetNextNodeAndEdge(out TextTreeNode node, out ElementEdge edge)
    {
        DebugAssertGeneration();

        return GetNextNodeAndEdge(Node, Edge, TextContainer.PlainTextOnly, out node, out edge);
    }

    // Finds the next run, returned as a node/edge pair.
    // Returns false if there is no following run, in which case node/edge will match the input position.
    // The returned node/edge pair respects the input position's gravity.
    internal static bool GetNextNodeAndEdge(TextTreeNode sourceNode, ElementEdge sourceEdge, bool plainTextOnly,
        out TextTreeNode node, out ElementEdge edge)
    {
        SplayTreeNode currentNode;
        SplayTreeNode newNode;
        SplayTreeNode nextNode;
        SplayTreeNode containingNode;
        bool startedAdjacentToTextNode;
        bool endedAdjacentToTextNode;

        node = sourceNode;
        edge = sourceEdge;

        newNode = node;
        currentNode = node;

        // If we started next to a TextTreeTextNode, and the next node
        // is also a TextTreeTextNode, then skip past the second node
        // as well -- multiple text nodes count as a single Move run.
        do
        {
            startedAdjacentToTextNode = false;
            endedAdjacentToTextNode = false;

            switch (edge)
            {
                case ElementEdge.BeforeStart:
                    newNode = currentNode.GetFirstContainedNode();
                    if (newNode != null)
                    {
                        // Move to inner edge/first child.
                    }
                    else if (currentNode is TextTreeTextElementNode)
                    {
                        // Move to inner edge.
                        newNode = currentNode;
                        edge = ElementEdge.BeforeEnd;
                    }
                    else
                    {
                        // Move to next node.
                        startedAdjacentToTextNode = currentNode is TextTreeTextNode;
                        edge = ElementEdge.BeforeEnd;
                        goto case ElementEdge.BeforeEnd;
                    }

                    break;

                case ElementEdge.AfterStart:
                    newNode = currentNode.GetFirstContainedNode();
                    if (newNode != null)
                    {
                        // Move to first child/second child or first child/first child child
                        if (newNode is TextTreeTextElementNode)
                        {
                            edge = ElementEdge.AfterStart;
                        }
                        else
                        {
                            startedAdjacentToTextNode = newNode is TextTreeTextNode;
                            endedAdjacentToTextNode = newNode.GetNextNode() is TextTreeTextNode;
                            edge = ElementEdge.AfterEnd;
                        }
                    }
                    else if (currentNode is TextTreeTextElementNode)
                    {
                        // Move to next node.
                        newNode = currentNode;
                        edge = ElementEdge.AfterEnd;
                    }
                    else
                    {
                        Invariant.Assert(currentNode is TextTreeRootNode,
                            "currentNode is expected to be TextTreeRootNode");
                        // This is the root node, leave newNode null.
                    }

                    break;

                case ElementEdge.BeforeEnd:
                    newNode = currentNode.GetNextNode();
                    if (newNode != null)
                    {
                        // Move to next node;
                        endedAdjacentToTextNode = newNode is TextTreeTextNode;
                        edge = ElementEdge.BeforeStart;
                    }
                    else
                    {
                        // Move to inner edge of parent.
                        newNode = currentNode.GetContainingNode();
                    }

                    break;

                case ElementEdge.AfterEnd:
                    nextNode = currentNode.GetNextNode();
                    startedAdjacentToTextNode = nextNode is TextTreeTextNode;

                    newNode = nextNode;
                    if (newNode != null)
                    {
                        // Move to next node/first child;
                        if (newNode is TextTreeTextElementNode)
                            edge = ElementEdge.AfterStart;
                        else
                            // Move to next node/next next node.
                            endedAdjacentToTextNode = newNode.GetNextNode() is TextTreeTextNode;
                    }
                    else
                    {
                        containingNode = currentNode.GetContainingNode();

                        if (containingNode is not TextTreeRootNode)
                            // Move to parent.
                            newNode = containingNode;
                    }

                    break;

                default:
                    Invariant.Assert(false, "Unknown ElementEdge value");
                    break;
            }

            currentNode = newNode;

            // Multiple text nodes count as a single Move run.
            // Instead of iterating through N text nodes, exploit
            // the fact (when we can) that text nodes are only ever contained in
            // runs with no other content.  Jump straight to the end.
            if (startedAdjacentToTextNode && endedAdjacentToTextNode && plainTextOnly)
            {
                newNode = newNode.GetContainingNode();
                Invariant.Assert(newNode is TextTreeRootNode);

                if (edge == ElementEdge.BeforeStart)
                {
                    edge = ElementEdge.BeforeEnd;
                }
                else
                {
                    newNode = newNode.GetLastContainedNode();
                    Invariant.Assert(newNode != null);
                    Invariant.Assert(edge == ElementEdge.AfterEnd);
                }

                break;
            }
        } while (startedAdjacentToTextNode && endedAdjacentToTextNode);

        if (newNode != null) node = (TextTreeNode)newNode;

        return newNode != null;
    }

    internal bool GetPreviousNodeAndEdge(out TextTreeNode node, out ElementEdge edge)
    {
        DebugAssertGeneration();

        return GetPreviousNodeAndEdge(Node, Edge, TextContainer.PlainTextOnly, out node, out edge);
    }

    // Finds the previous run, returned as a node/edge pair.
    // Returns false if there is no preceding run, in which case node/edge will match the input position.
    // The returned node/edge pair respects the input positon's gravity.
    internal static bool GetPreviousNodeAndEdge(TextTreeNode sourceNode, ElementEdge sourceEdge, bool plainTextOnly,
        out TextTreeNode node, out ElementEdge edge)
    {
        SplayTreeNode currentNode;
        SplayTreeNode newNode;
        SplayTreeNode containingNode;
        bool startedAdjacentToTextNode;
        bool endedAdjacentToTextNode;

        node = sourceNode;
        edge = sourceEdge;

        newNode = node;
        currentNode = node;

        // If we started next to a TextTreeTextNode, and the next node
        // is also a TextTreeTextNode, then skip past the second node
        // as well -- multiple text nodes count as a single Move run.
        do
        {
            startedAdjacentToTextNode = false;
            endedAdjacentToTextNode = false;

            switch (edge)
            {
                case ElementEdge.BeforeStart:
                    newNode = currentNode.GetPreviousNode();
                    if (newNode != null)
                    {
                        // Move to next node/last child;
                        if (newNode is TextTreeTextElementNode)
                        {
                            // Move to previous node last child/previous node
                            edge = ElementEdge.BeforeEnd;
                        }
                        else
                        {
                            // Move to previous previous node/previous node.
                            startedAdjacentToTextNode = newNode is TextTreeTextNode;
                            endedAdjacentToTextNode = startedAdjacentToTextNode &&
                                                      newNode.GetPreviousNode() is TextTreeTextNode;
                        }
                    }
                    else
                    {
                        containingNode = currentNode.GetContainingNode();

                        if (containingNode is not TextTreeRootNode)
                            // Move to parent.
                            newNode = containingNode;
                    }

                    break;

                case ElementEdge.AfterStart:
                    newNode = currentNode.GetPreviousNode();
                    if (newNode != null)
                    {
                        endedAdjacentToTextNode = newNode is TextTreeTextNode;

                        // Move to previous node;
                        edge = ElementEdge.AfterEnd;
                    }
                    else
                    {
                        // Move to inner edge of parent.
                        newNode = currentNode.GetContainingNode();
                    }

                    break;

                case ElementEdge.BeforeEnd:
                    newNode = currentNode.GetLastContainedNode();
                    if (newNode != null)
                    {
                        // Move to penultimate child/last child or inner edge of last child.
                        if (newNode is TextTreeTextElementNode)
                        {
                            edge = ElementEdge.BeforeEnd;
                        }
                        else
                        {
                            startedAdjacentToTextNode = newNode is TextTreeTextNode;
                            endedAdjacentToTextNode = startedAdjacentToTextNode &&
                                                      newNode.GetPreviousNode() is TextTreeTextNode;
                            edge = ElementEdge.BeforeStart;
                        }
                    }
                    else if (currentNode is TextTreeTextElementNode)
                    {
                        // Move to next node.
                        newNode = currentNode;
                        edge = ElementEdge.BeforeStart;
                    }
                    else
                    {
                        Invariant.Assert(currentNode is TextTreeRootNode,
                            "currentNode is expected to be a TextTreeRootNode");
                        // This is the root node, leave newNode null.
                    }

                    break;

                case ElementEdge.AfterEnd:
                    newNode = currentNode.GetLastContainedNode();
                    if (newNode != null)
                    {
                        // Move to inner edge/last child.
                    }
                    else if (currentNode is TextTreeTextElementNode)
                    {
                        // Move to opposite edge.
                        newNode = currentNode;
                        edge = ElementEdge.AfterStart;
                    }
                    else
                    {
                        // Move to previous node.
                        startedAdjacentToTextNode = currentNode is TextTreeTextNode;
                        edge = ElementEdge.AfterStart;
                        goto case ElementEdge.AfterStart;
                    }

                    break;

                default:
                    Invariant.Assert(false, "Unknown ElementEdge value");
                    break;
            }

            currentNode = newNode;

            // Multiple text nodes count as a single Move run.
            // Instead of iterating through N text nodes, exploit
            // the fact (when we can) that text nodes are only ever contained in
            // runs with no other content.  Jump straight to the start.
            if (startedAdjacentToTextNode && endedAdjacentToTextNode && plainTextOnly)
            {
                newNode = newNode.GetContainingNode();
                Invariant.Assert(newNode is TextTreeRootNode);

                if (edge == ElementEdge.AfterEnd)
                {
                    edge = ElementEdge.AfterStart;
                }
                else
                {
                    newNode = newNode.GetFirstContainedNode();
                    Invariant.Assert(newNode != null);
                    Invariant.Assert(edge == ElementEdge.BeforeStart);
                }

                break;
            }
        } while (startedAdjacentToTextNode && endedAdjacentToTextNode);

        if (newNode != null) node = (TextTreeNode)newNode;

        return newNode != null;
    }

    internal static TextPointerContext GetPointerContextForward(TextTreeNode node, ElementEdge edge)
    {
        TextTreeNode nextNode;
        TextTreeNode firstContainedNode;
        TextPointerContext symbolType;

        switch (edge)
        {
            case ElementEdge.BeforeStart:
                symbolType = node.GetPointerContext(LogicalDirection.Forward);
                break;

            case ElementEdge.AfterStart:
                if (node.ContainedNode != null)
                {
                    firstContainedNode = (TextTreeNode)node.GetFirstContainedNode();
                    symbolType = firstContainedNode.GetPointerContext(LogicalDirection.Forward);
                }
                else
                {
                    goto case ElementEdge.BeforeEnd;
                }

                break;

            case ElementEdge.BeforeEnd:
                // The root node is special, there's no ElementStart/End, so test for null parent.
                Invariant.Assert(node.ParentNode != null || node is TextTreeRootNode, "Inconsistent node.ParentNode");
                symbolType = node.ParentNode != null ? TextPointerContext.ElementEnd : TextPointerContext.None;
                break;

            case ElementEdge.AfterEnd:
                nextNode = (TextTreeNode)node.GetNextNode();
                if (nextNode != null)
                {
                    symbolType = nextNode.GetPointerContext(LogicalDirection.Forward);
                }
                else
                {
                    // The root node is special, there's no ElementStart/End, so test for null parent.
                    Invariant.Assert(node.GetContainingNode() != null,
                        "Bad position!"); // Illegal to be at root AfterEnd.
                    symbolType = node.GetContainingNode() is TextTreeRootNode
                        ? TextPointerContext.None
                        : TextPointerContext.ElementEnd;
                }

                break;

            default:
                Invariant.Assert(false, "Unreachable code.");
                symbolType = TextPointerContext.Text;
                break;
        }

        return symbolType;
    }

    // Returns the symbol type preceding thisPosition.
    internal static TextPointerContext GetPointerContextBackward(TextTreeNode node, ElementEdge edge)
    {
        TextPointerContext symbolType;
        TextTreeNode previousNode;
        TextTreeNode lastChildNode;

        switch (edge)
        {
            case ElementEdge.BeforeStart:
                previousNode = (TextTreeNode)node.GetPreviousNode();
                if (previousNode != null)
                {
                    symbolType = previousNode.GetPointerContext(LogicalDirection.Backward);
                }
                else
                {
                    // The root node is special, there's no ElementStart/End, so test for null parent.
                    Invariant.Assert(node.GetContainingNode() != null,
                        "Bad position!"); // Illegal to be at root BeforeStart.
                    symbolType = node.GetContainingNode() is TextTreeRootNode
                        ? TextPointerContext.None
                        : TextPointerContext.ElementStart;
                }

                break;

            case ElementEdge.AfterStart:
                // The root node is special, there's no ElementStart/End, so test for null parent.
                Invariant.Assert(node.ParentNode != null || node is TextTreeRootNode, "Inconsistent node.ParentNode");
                symbolType = node.ParentNode != null ? TextPointerContext.ElementStart : TextPointerContext.None;
                break;

            case ElementEdge.BeforeEnd:
                lastChildNode = (TextTreeNode)node.GetLastContainedNode();
                if (lastChildNode != null)
                    symbolType = lastChildNode.GetPointerContext(LogicalDirection.Backward);
                else
                    goto case ElementEdge.AfterStart;
                break;

            case ElementEdge.AfterEnd:
                symbolType = node.GetPointerContext(LogicalDirection.Backward);
                break;

            default:
                Invariant.Assert(false, "Unknown ElementEdge value");
                symbolType = TextPointerContext.Text;
                break;
        }

        return symbolType;
    }

    // Inserts an Inline at the current location, adding contextual
    // elements as needed to enforce the schema.
    internal void InsertInline(Inline inline)
    {
        var position = this;

        // Check for hyperlink schema validity first -- we'll throw on an illegal Hyperlink descendent insert.
        var isValidChild = TextSchema.ValidateChild(position, /*childType*/inline.GetType(),
            false /* throwIfIllegalChild */, true /* throwIfIllegalHyperlinkDescendent */);

        // Now, it is safe to assume that !isValidChild will be the case of incomplete content.
        if (!isValidChild)
        {
            if (position.Parent == null)
                // We should try to fix up the schema by adding elements instead of throwing here.
                throw new InvalidOperationException(SR.TextSchema_CannotInsertContentInThisPosition);

            // Ensure text content.
            position = TextRangeEditTables.EnsureInsertionPosition(this);
            Invariant.Assert(position.Parent is Run,
                "EnsureInsertionPosition() must return a position in text content");
            var run = (Run)position.Parent;

            if (run.IsEmpty)
                // Remove the implicit (empty) Run, since we are going to insert an inline at this position.
                run.RepositionWithContent(null);
            else
                // Position is parented by Run, split formatting elements to prepare for inserting inline at this position.
                position = TextRangeEdit.SplitFormattingElement(position, /*keepEmptyFormatting:*/ false);

            Invariant.Assert(TextSchema.IsValidChild(position, /*childType*/inline.GetType()));
        }

        inline.RepositionWithContent(position);
    }

    // Helper that returns a DependencyObject which is a common ancestor of two pointers.
    internal static DependencyObject GetCommonAncestor(TextPointer position1, TextPointer position2)
    {
        DependencyObject commonAncestor;

        if (position1.Parent is not TextElement element1)
            commonAncestor = position1.Parent;
        else if (position2.Parent is not TextElement element2)
            commonAncestor = position2.Parent;
        else
            commonAncestor = TextElement.GetCommonAncestor(element1, element2);

        return commonAncestor;
    }


    // <see cref="System.Windows.Documents.ITextPointer.ParentType"/>
    Type ITextPointer.ParentType
    {
        get
        {
            TextContainer.EmptyDeadPositionList();

            SyncToTreeGeneration();

            var element = Parent;

            return element?.GetType();
        }
    }

    ITextContainer ITextPointer.TextContainer => TextContainer;

    // <see cref="TextPointer.HasValidLayout"/>
    bool ITextPointer.HasValidLayout => HasValidLayout;

    // <see cref="ITextPointer.IsAtCaretUnitBoundary"/>
    bool ITextPointer.IsAtCaretUnitBoundary
    {
        get
        {
            TextContainer.EmptyDeadPositionList();
            SyncToTreeGeneration(); // NB: this call might set this.IsCaretUnitBoundaryCacheValid == false.

            ValidateLayout();
            if (!HasValidLayout) return false;

            if (_layoutGeneration != TextContainer.LayoutGeneration) IsCaretUnitBoundaryCacheValid = false;

            if (!IsCaretUnitBoundaryCacheValid)
            {
                CaretUnitBoundaryCache = TextContainer.IsAtCaretUnitBoundary(this);
                _layoutGeneration = TextContainer.LayoutGeneration;
                IsCaretUnitBoundaryCacheValid = true;
            }

            return CaretUnitBoundaryCache;
        }
    }

    LogicalDirection ITextPointer.LogicalDirection => LogicalDirection;

    /*
        set
        {
            this.LogicalDirection = value;
        }
        */
    bool ITextPointer.IsAtInsertionPosition => IsAtInsertionPosition;

    // <see cref="TextPointer.IsFrozen"/>
    bool ITextPointer.IsFrozen => IsFrozen;

    // <see cref="ITextPointer.Offset"/>
    int ITextPointer.Offset => Offset;

    // <see cref="ITextPointer.Offset"/>
    internal int Offset
    {
        get
        {
            TextContainer.EmptyDeadPositionList();
            SyncToTreeGeneration();

            return GetSymbolOffset() - 1;
        }
    }

    // Offset in unicode chars within the document.
    int ITextPointer.CharOffset => CharOffset;

    // Offset in unicode chars within the document.
    internal int CharOffset
    {
        get
        {
            TextTreeTextElementNode elementNode;

            TextContainer.EmptyDeadPositionList();
            SyncToTreeGeneration();

            int charOffset;

            switch (Edge)
            {
                case ElementEdge.BeforeStart:
                    charOffset = Node.GetIMECharOffset();
                    break;

                case ElementEdge.AfterStart:
                    charOffset = Node.GetIMECharOffset();

                    elementNode = Node as TextTreeTextElementNode;
                    if (elementNode != null) charOffset += elementNode.IMELeftEdgeCharCount;
                    break;

                case ElementEdge.BeforeEnd:
                case ElementEdge.AfterEnd:
                    charOffset = Node.GetIMECharOffset() + Node.IMECharCount;
                    break;

                default:
                    Invariant.Assert(false, "Unknown value for position edge");
                    charOffset = 0;
                    break;
            }

            return charOffset;
        }
    }

    internal TextContainer TextContainer { get; private set; }

    internal FrameworkElement ContainingFrameworkElement => (FrameworkElement)TextContainer.Parent;

    // Position at row end (immediately before Row closing tag) is a valid stopper for a caret.
    // Editing operations are restricted here (e.g. typing should automatically jump
    // to the following character position.
    // This property identifies such special position.
    internal bool IsAtRowEnd => TextPointerBase.IsAtRowEnd(this);

#if DEBUG
    // Debug-only unique identifier for this instance.
    private int DebugId { get; } = _debugIdCounter++;
#endif // DEBUG

    // Indicates if this TextPointer has an ancestor that is not a mergeable (or splittable) Inline element. (e.g. Hyperlink)
    internal bool HasNonMergeableInlineAncestor
    {
        get
        {
            var ancestor = GetNonMergeableInlineAncestor();

            return ancestor != null;
        }
    }

    // Returns true if position is at the start boundary of a non-mergeable inline ancestor (hyperlink)
    internal bool IsAtNonMergeableInlineStart => TextPointerBase.IsAtNonMergeableInlineStart(this);

    // The node referenced by this position.
    internal TextTreeNode Node { get; private set; }

    // The edge referenced by this position.
    internal ElementEdge Edge => (ElementEdge)(_flags & (uint)Flags.EdgeMask);

    // Returns the Block parenting this TextPointer, or null if none exists.
    internal Block ParentBlock
    {
        get
        {
            TextContainer.EmptyDeadPositionList();
            SyncToTreeGeneration();

            var parentBlock = Parent;

            while (parentBlock is Inline and not AnchoredBlock) parentBlock = ((Inline)parentBlock).Parent;

            return parentBlock as Block;
        }
    }


    // Called by the TextPointer ctor.  Initializes this instance.
    private void InitializeOffset(TextPointer position, int distance, LogicalDirection direction)
    {
        SplayTreeNode node;
        ElementEdge edge;
        int offset;
        bool isCaretUnitBoundaryCacheValid;

        // We MUST sync to the current tree, otherwise we could addref
        // an orphaned node, resulting in a future unmatched release...
        // Ref counts on orphaned nodes are only considered at the time
        // of removal, not afterwards.
        position.SyncToTreeGeneration();

        if (distance != 0)
        {
            offset = position.GetSymbolOffset() + distance;
            if (offset < 1 || offset > position.TextContainer.InternalSymbolCount - 1)
                throw new ArgumentException(SR.BadDistance);

            position.TextContainer.GetNodeAndEdgeAtOffset(offset, out node, out edge);

            isCaretUnitBoundaryCacheValid = false;
        }
        else
        {
            node = position.Node;
            edge = position.Edge;
            isCaretUnitBoundaryCacheValid = position.IsCaretUnitBoundaryCacheValid;
        }

        Initialize(position.TextContainer, (TextTreeNode)node, edge, direction,
            position.TextContainer.PositionGeneration,
            position.CaretUnitBoundaryCache, isCaretUnitBoundaryCacheValid, position._layoutGeneration);
    }

    // Called by the TextPointer ctor.  Initializes this instance.
    private void Initialize(TextContainer tree, TextTreeNode node, ElementEdge edge, LogicalDirection gravity,
        uint generation,
        bool caretUnitBoundaryCache, bool isCaretUnitBoundaryCacheValid, uint layoutGeneration)
    {
        TextContainer = tree;

        // Fixup of the target node based on gravity.
        // Positions always cling to a node edge that matches their gravity,
        // so that insert ops never affect the position.
        RepositionForGravity(ref node, ref edge, gravity);

        SetNodeAndEdge(node.IncrementReferenceCount(edge), edge);
        _generation = generation;

        CaretUnitBoundaryCache = caretUnitBoundaryCache;
        IsCaretUnitBoundaryCacheValid = isCaretUnitBoundaryCacheValid;
        _layoutGeneration = layoutGeneration;

        VerifyFlags();
        tree.AssertTree();
        AssertState();
    }

    // Throws an exception if this TextPointer is frozen.
    private void VerifyNotFrozen()
    {
        if (IsFrozen) throw new InvalidOperationException(SR.TextPositionIsFrozen);
    }

    // Inc/decs the position ref counts on TextTreeTextNodes as the navigator
    // is repositioned.
    // If the new ref is to a TextTreeTextNode, the node may be split.
    // Returns the actual node referenced, which will always be newNode,
    // unless newNode is a TextTreeTextNode that gets split.  The caller
    // should use the returned node to position navigators.
    private TextTreeNode AdjustRefCounts(TextTreeNode newNode, ElementEdge newNodeEdge, TextTreeNode oldNode,
        ElementEdge oldNodeEdge)
    {
        TextTreeNode node;

        // This test should walk the tree upwards to catch all errors...probably not worth the slowdown though.
        Invariant.Assert(oldNode.ParentNode == null || oldNode.IsChildOfNode(oldNode.ParentNode),
            "Trying to add ref a dead node!");
        Invariant.Assert(newNode.ParentNode == null || newNode.IsChildOfNode(newNode.ParentNode),
            "Trying to add ref a dead node!");

        node = newNode;

        if (newNode != oldNode || newNodeEdge != oldNodeEdge)
        {
            node = newNode.IncrementReferenceCount(newNodeEdge);
            oldNode.DecrementReferenceCount(oldNodeEdge);
        }

        return node;
    }

    // For any logical position (location between two symbols) there are two
    // possible node/edge pairs.  This method choses the pair that fits a
    // specified gravity, such that future inserts won't require that a text
    // position be moved, based on its gravity, at the node/edge pair.
    private static void RepositionForGravity(ref TextTreeNode node, ref ElementEdge edge, LogicalDirection gravity)
    {
        SplayTreeNode newNode;
        ElementEdge newEdge;

        newNode = node;
        newEdge = edge;

        switch (edge)
        {
            case ElementEdge.BeforeStart:
                if (gravity == LogicalDirection.Backward)
                {
                    newNode = node.GetPreviousNode();
                    newEdge = ElementEdge.AfterEnd;
                    if (newNode == null)
                    {
                        newNode = node.GetContainingNode();
                        newEdge = ElementEdge.AfterStart;
                    }
                }

                break;

            case ElementEdge.AfterStart:
                if (gravity == LogicalDirection.Forward)
                {
                    newNode = node.GetFirstContainedNode();
                    newEdge = ElementEdge.BeforeStart;
                    if (newNode == null)
                    {
                        newNode = node;
                        newEdge = ElementEdge.BeforeEnd;
                    }
                }

                break;

            case ElementEdge.BeforeEnd:
                if (gravity == LogicalDirection.Backward)
                {
                    newNode = node.GetLastContainedNode();
                    newEdge = ElementEdge.AfterEnd;
                    if (newNode == null)
                    {
                        newNode = node;
                        newEdge = ElementEdge.AfterStart;
                    }
                }

                break;

            case ElementEdge.AfterEnd:
                if (gravity == LogicalDirection.Forward)
                {
                    newNode = node.GetNextNode();
                    newEdge = ElementEdge.BeforeStart;
                    if (newNode == null)
                    {
                        newNode = node.GetContainingNode();
                        newEdge = ElementEdge.BeforeEnd;
                    }
                }

                break;
        }

        node = (TextTreeNode)newNode;
        edge = newEdge;
    }

    // Worker for GetGravity.  No parameter validation.
    private LogicalDirection GetGravityInternal()
    {
        return Edge is ElementEdge.BeforeStart or ElementEdge.BeforeEnd
            ? LogicalDirection.Forward
            : LogicalDirection.Backward;
    }

    // Returns the DependencyObject scoping this position.
    private DependencyObject GetDependencyParent()
    {
        DebugAssertGeneration();

        return GetScopingNode().GetDependencyParent();
    }

    // Returns the node in the direction indicated bordering
    // a TextPointer, or null if no such node exists.
    internal TextTreeNode GetAdjacentNode(LogicalDirection direction)
    {
        return GetAdjacentNode(Node, Edge, direction);
    }

    internal static TextTreeNode GetAdjacentNode(TextTreeNode node, ElementEdge edge, LogicalDirection direction)
    {
        TextTreeNode adjacentNode;

        adjacentNode = GetAdjacentSiblingNode(node, edge, direction);

        if (adjacentNode == null)
        {
            // We're the first or last child, try the parent.
            if (edge is ElementEdge.AfterStart or ElementEdge.BeforeEnd)
                adjacentNode = node;
            else
                adjacentNode = (TextTreeNode)node.GetContainingNode();
        }

        return adjacentNode;
    }

    // Positions this navigator at a node/edge pair.
    // Node/edge are adjusted based on the current gravity.
    private void MoveToNode(TextContainer tree, TextTreeNode node, ElementEdge edge)
    {
        RepositionForGravity(ref node, ref edge, GetGravityInternal());

        TextContainer = tree;
        SetNodeAndEdge(AdjustRefCounts(node, edge, Node, Edge), edge);
        _generation = tree.PositionGeneration;
    }

    private TextElement GetElement(LogicalDirection direction)
    {
        TextTreeTextElementNode elementNode;

        DebugAssertGeneration();

        elementNode = GetAdjacentTextElementNode(direction);

        return elementNode?.TextElement;
    }

    // Invariant.Strict only.  Asserts this position has good state.
    private void AssertState()
    {
        if (Invariant.Strict)
        {
            // Positions must never have a null tree pointer.
            Invariant.Assert(Node != null, "Null position node!");

            if (GetGravityInternal() == LogicalDirection.Forward)
                // Positions with forward gravity must stay at left edges, otherwise inserts could displace them.
                Invariant.Assert(Edge is ElementEdge.BeforeStart or ElementEdge.BeforeEnd,
                    "Bad position edge/gravity pair! (1)");
            else
                // Positions with backward gravity must stay at right edges, otherwise inserts could displace them.
                Invariant.Assert(Edge is ElementEdge.AfterStart or ElementEdge.AfterEnd,
                    "Bad position edge/gravity pair! (2)");

            if (Node is TextTreeRootNode)
                // Positions may never be at the outer edge of the root node, since you can't insert content there.
                Invariant.Assert(Edge is not ElementEdge.BeforeStart and not ElementEdge.AfterEnd,
                    "Position at outer edge of root!");
            else if (Node is TextTreeTextNode or TextTreeObjectNode)
                // Text and object nodes have no inner edges/chilren, so you can't put a position there.
                Invariant.Assert(Edge is not ElementEdge.AfterStart and not ElementEdge.BeforeEnd,
                    "Position at inner leaf node edge!");
            else
                // Add new asserts for new node types here.
                Invariant.Assert(Node is TextTreeTextElementNode, "Unknown node type!");

            Invariant.Assert(TextContainer != null, "Position has no tree!");

#if DEBUG_SLOW
            // This test is so slow we can't afford to run it even with Invariant.Strict.
            // It grinds execution to a halt.

            int count;

            if (_tree.RootTextBlock == null)
            {
                count = 2; // Empty tree has two implicit edge symbols.
            }
            else
            {
                count = 0;
                for (TextTreeTextBlock textBlock = (TextTreeTextBlock)_tree.RootTextBlock.ContainedNode.GetMinSibling();
                     textBlock != null;
                     textBlock = (TextTreeTextBlock)textBlock.GetNextNode())
                {
                    Invariant.Assert(textBlock.Count > 0, "Empty TextBlock!");
                    count += textBlock.Count;
                }
            }
            Invariant.Assert(_tree.InternalSymbolCount == count, "Bad root symbol count!");

            Invariant.Assert((_tree.RootNode == null && count == 2) || count == GetNodeSymbolCountSlow(_tree.RootNode), "TextNode symbol count not in synch with tree!");

            if (_tree.RootNode != null)
            {
                DebugWalkTree(_tree.RootNode.GetMinSibling());
            }
#endif // DEBUG_SLOW
        }
    }

#if DEBUG_SLOW
    // This test is so slow we can't afford to run it even with Invariant.Strict.
    // It grinds execution to a halt.
    private static void DebugWalkTree(SplayTreeNode node)
    {
        SplayTreeNode previousNode;
        SplayTreeNode previousPreviousNode;

        previousNode = null;
        previousPreviousNode = null;

        for (; node != null; node = node.GetNextNode())
        {
            if (node.SymbolCount == 0 &&
                previousNode != null && previousNode.SymbolCount == 0 &&
                previousPreviousNode != null && previousPreviousNode.SymbolCount == 0)
            {
                Invariant.Assert(false, "Found three consecuative zero length nodes!");
            }

            previousPreviousNode = previousNode;
            previousNode = node;

            if (node.ContainedNode != null)
            {
                DebugWalkTree(node.ContainedNode.GetMinSibling());
            }
        }
    }

    // Debug only.  Walks a node and all its children to get a brute force
    // symbol count.
    private static int GetNodeSymbolCountSlow(SplayTreeNode node)
    {
        SplayTreeNode child;
        int count;

        if (node is TextTreeRootNode || node is TextTreeTextElementNode)
        {
            count = 2;
            for (child = node.GetFirstContainedNode(); child != null; child = child.GetNextNode())
            {
                count += GetNodeSymbolCountSlow(child);
            }
        }
        else
        {
            Invariant.Assert(node.ContainedNode == null, "Expected leaf node!");
            count = node.SymbolCount;
        }

        return count;
    }
#endif // DEBUG_SLOW

    // Repositions the TextPointer and clears any relevant caches.
    private void SetNodeAndEdge(TextTreeNode node, ElementEdge edge)
    {
        Invariant.Assert(edge is ElementEdge.BeforeStart or
            ElementEdge.AfterStart or
            ElementEdge.BeforeEnd or
            ElementEdge.AfterEnd);

        Node = node;
        _flags = (_flags & ~(uint)Flags.EdgeMask) | (uint)edge;
        VerifyFlags();

        // Always clear the caret unit boundary cache when we move to a new position.
        IsCaretUnitBoundaryCacheValid = false;
    }

    // Setter for the public IsFrozen property.
    private void SetIsFrozen()
    {
        _flags |= (uint)Flags.IsFrozen;
        VerifyFlags();
    }

    // Ensure we have a valid _flags field.
    // See bug 1249258.
    private void VerifyFlags()
    {
        var edge = (ElementEdge)(_flags & (uint)Flags.EdgeMask);

        Invariant.Assert(edge is ElementEdge.BeforeStart or
            ElementEdge.AfterStart or
            ElementEdge.BeforeEnd or
            ElementEdge.AfterEnd);
    }


    // True when the CaretUnitBoundaryCache is ready for use.
    // If false the cache is not reliable.
    private bool IsCaretUnitBoundaryCacheValid
    {
        get => (_flags & (uint)Flags.IsCaretUnitBoundaryCacheValid) == (uint)Flags.IsCaretUnitBoundaryCacheValid;

        set
        {
            _flags = (_flags & ~(uint)Flags.IsCaretUnitBoundaryCacheValid) |
                     (value ? (uint)Flags.IsCaretUnitBoundaryCacheValid : 0);
            VerifyFlags();
        }
    }

    // Cached value from this.TextContainer.TextView.IsAtCaretUnitBoundary.
    private bool CaretUnitBoundaryCache
    {
        get => (_flags & (uint)Flags.CaretUnitBoundaryCache) == (uint)Flags.CaretUnitBoundaryCache;

        set
        {
            _flags = (_flags & ~(uint)Flags.CaretUnitBoundaryCache) | (value ? (uint)Flags.CaretUnitBoundaryCache : 0);
            VerifyFlags();
        }
    }


    // Enum used for the _flags bitfield.
    [Flags]
    private enum Flags
    {
        EdgeMask = 15, // 4 low-order bis are an ElementEdge.
        IsFrozen = 16,
        IsCaretUnitBoundaryCacheValid = 32,
        CaretUnitBoundaryCache = 64
    }


    // The position's TextContainer.

    // The node referenced by this position.

    // The value of TextContainer.PositionGeneration the last time this position
    // called SyncToTreeGeneration.
    private uint _generation;

    // The value of TextContainer.LayoutGeneration the last time
    // this position queried ITextView.IsAtCaretUnitBoundary.
    private uint _layoutGeneration;

    // Bitfield used by Edge, IsFrozen, IsCaretUnitBoundaryCacheValid, and
    // CaretUnitBoundaryCache properties.
    private uint _flags;

#if DEBUG
    // Debug-only unique identifier for this instance.

    // Debug-only id counter.
    private static int _debugIdCounter;
#endif // DEBUG
}