// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using MS.Internal;
using MS.Internal.Documents;

namespace System.Windows.Documents;

internal sealed class DocumentSequenceTextContainer : ITextContainer
{
    private readonly FixedDocumentSequence _parent; // The content aggregator, supplied in ctor

    // BeginChange ref count.  When non-zero, we are inside a change block.
    private int _changeBlockLevel;

    // Array of pending changes in the current change block.
    // Null outside of a change block.
    private TextContainerChangedEventArgs _changes;
    private ChildDocumentBlock _doclistHead; // Head of the doubly linked list of child TextContainer entries
    private ChildDocumentBlock _doclistTail; // Tail of the doubly linked list of child TextContainer entries
    private DocumentSequenceTextPointer _end; // End of the aggregated TextContainer

    // Collection of highlights applied to TextContainer content.
    private Highlights _highlights;

    // Set true during Change event callback.
    // When true, modifying the TextContainer is disallowed.
    private bool _isReadOnly;
    private DocumentSequenceTextPointer _start; // Start of the aggregated TextContainer

    // TextView associated with this TextContainer.


    internal DocumentSequenceTextContainer(DependencyObject parent)
    {
        Debug.Assert(parent != null);
        Debug.Assert(parent is FixedDocumentSequence);

        _parent = (FixedDocumentSequence)parent;
        _Initialize();
    }


    internal Highlights Highlights
    {
        get
        {
            _highlights ??= new DocumentSequenceHighlights(this);

            return _highlights;
        }
    }

    // TextSelection associated with this container.
    internal ITextSelection TextSelection { get; private set; }


#if DEBUG
    internal uint DebugId { get; } = _debugIdCounter++;
#endif


    void ITextContainer.BeginChange()
    {
        _changeBlockLevel++;

        // We'll raise the Changing event when/if we get an actual
        // change added, inside AddChangeSegment.
    }

    void ITextContainer.BeginChangeNoUndo()
    {
        // We don't support undo, so follow the BeginChange codepath.
        ((ITextContainer)this).BeginChange();
    }

    void ITextContainer.EndChange()
    {
        ((ITextContainer)this).EndChange(false /* skipEvents */);
    }

    void ITextContainer.EndChange(bool skipEvents)
    {
        TextContainerChangedEventArgs changes;

        Invariant.Assert(_changeBlockLevel > 0, "Unmatched EndChange call!");

        _changeBlockLevel--;

        if (_changeBlockLevel == 0 &&
            _changes != null)
        {
            changes = _changes;
            _changes = null;

            if (Changed != null && !skipEvents) Changed(this, changes);
        }
    }

    // Allocate a new ITextPointer at the specified offset.
    // Equivalent to this.Start.CreatePointer(offset), but does not
    // necessarily allocate this.Start.
    ITextPointer ITextContainer.CreatePointerAtOffset(int offset, LogicalDirection direction)
    {
        return ((ITextContainer)this).Start.CreatePointer(offset, direction);
    }

    // Not Implemented.
    ITextPointer ITextContainer.CreatePointerAtCharOffset(int charOffset, LogicalDirection direction)
    {
        throw new NotImplementedException();
    }

    ITextPointer ITextContainer.CreateDynamicTextPointer(StaticTextPointer position, LogicalDirection direction)
    {
        return ((ITextPointer)position.Handle0).CreatePointer(direction);
    }

    StaticTextPointer ITextContainer.CreateStaticPointerAtOffset(int offset)
    {
        return new StaticTextPointer(this,
            ((ITextContainer)this).CreatePointerAtOffset(offset, LogicalDirection.Forward));
    }

    TextPointerContext ITextContainer.GetPointerContext(StaticTextPointer pointer, LogicalDirection direction)
    {
        return ((ITextPointer)pointer.Handle0).GetPointerContext(direction);
    }

    int ITextContainer.GetOffsetToPosition(StaticTextPointer position1, StaticTextPointer position2)
    {
        return ((ITextPointer)position1.Handle0).GetOffsetToPosition((ITextPointer)position2.Handle0);
    }

    int ITextContainer.GetTextInRun(StaticTextPointer position, LogicalDirection direction, char[] textBuffer,
        int startIndex, int count)
    {
        return ((ITextPointer)position.Handle0).GetTextInRun(direction, textBuffer, startIndex, count);
    }

    object ITextContainer.GetAdjacentElement(StaticTextPointer position, LogicalDirection direction)
    {
        return ((ITextPointer)position.Handle0).GetAdjacentElement(direction);
    }

    DependencyObject ITextContainer.GetParent(StaticTextPointer position)
    {
        return null;
    }

    StaticTextPointer ITextContainer.CreatePointer(StaticTextPointer position, int offset)
    {
        return new StaticTextPointer(this, ((ITextPointer)position.Handle0).CreatePointer(offset));
    }

    StaticTextPointer ITextContainer.GetNextContextPosition(StaticTextPointer position, LogicalDirection direction)
    {
        return new StaticTextPointer(this, ((ITextPointer)position.Handle0).GetNextContextPosition(direction));
    }

    int ITextContainer.CompareTo(StaticTextPointer position1, StaticTextPointer position2)
    {
        return ((ITextPointer)position1.Handle0).CompareTo((ITextPointer)position2.Handle0);
    }

    int ITextContainer.CompareTo(StaticTextPointer position1, ITextPointer position2)
    {
        return ((ITextPointer)position1.Handle0).CompareTo(position2);
    }

    object ITextContainer.GetValue(StaticTextPointer position, DependencyProperty formattingProperty)
    {
        return ((ITextPointer)position.Handle0).GetValue(formattingProperty);
    }


    bool ITextContainer.IsReadOnly => true;

    ITextPointer ITextContainer.Start
    {
        get
        {
            Debug.Assert(_start != null);
            return _start;
        }
    }


    ITextPointer ITextContainer.End
    {
        get
        {
            Debug.Assert(_end != null);
            return _end;
        }
    }

    uint ITextContainer.Generation =>
        // For read-only content, return some constant value.
        0;

    Highlights ITextContainer.Highlights => Highlights;

    DependencyObject ITextContainer.Parent => _parent;

    // TextEditor owns setting and clearing this property inside its
    // ctor/OnDetach methods.
    ITextSelection ITextContainer.TextSelection
    {
        get => TextSelection;
        set => TextSelection = value;
    }

    // Optional undo manager, always null for this ITextContainer.
    UndoManager ITextContainer.UndoManager => null;

    // <see cref="System.Windows.Documents.ITextContainer/>
    ITextView ITextContainer.TextView { get; set; }

    // Count of symbols in this tree, equivalent to this.Start.GetOffsetToPosition(this.End),
    // but doesn't necessarily allocate anything.
    int ITextContainer.SymbolCount => ((ITextContainer)this).Start.GetOffsetToPosition(((ITextContainer)this).End);

    // Not implemented.
    int ITextContainer.IMECharCount => throw new NotImplementedException();


    public event EventHandler Changing;

    public event TextContainerChangeEventHandler Change;

    public event TextContainerChangedEventHandler Changed;

#if DEBUG
    public override string ToString()
    {
        var blocks = 0;
        var cdb = _doclistHead;
        while (cdb != null)
        {
            blocks++;
            cdb = cdb.NextBlock;
        }

        return $"DSTC Id={DebugId} Blocks= {blocks}";
    }
#endif // DEBUG


    // Verify parameter. Throw Exception if necessary.
    internal DocumentSequenceTextPointer VerifyPosition(ITextPointer position)
    {
        ArgumentNullException.ThrowIfNull(position);

        if (position.TextContainer != this)
            throw new ArgumentException(SR.Format(SR.NotInAssociatedContainer, "position"));

        if (position is not DocumentSequenceTextPointer tp)
            throw new ArgumentException(SR.Format(SR.BadFixedTextPosition, "position"));

        return tp;
    }


    // Given an ITextPointer in a child TextContainer, create a position in parent's
    // address space to represent it.
    internal DocumentSequenceTextPointer MapChildPositionToParent(ITextPointer tp)
    {
        var cdb = _doclistHead;
        while (cdb != null)
        {
            if (cdb.ChildContainer == tp.TextContainer) return new DocumentSequenceTextPointer(cdb, tp);
            cdb = cdb.NextBlock;
        }

        return null;
    }


    // Find a ChildBlock in the list that corresponds to the given DocumentReference
    // Return null if cannot find
    internal ChildDocumentBlock FindChildBlock(DocumentReference docRef)
    {
        Debug.Assert(docRef != null);
        var cdb = _doclistHead.NextBlock;
        while (cdb != null)
        {
            if (cdb.DocRef == docRef) return cdb;
            cdb = cdb.NextBlock;
        }

        return null;
    }


    // Return distance between two child TextContainer
    // 0 means the same container
    // n means block1 is n steps before block2 in the link list
    // -n  means block1 is n steps after block2 in the link list
    internal int GetChildBlockDistance(ChildDocumentBlock block1, ChildDocumentBlock block2)
    {
        // Note: we can improve perf of this function by using generation
        // mark + caching index, if this function turns out to be costly.
        // However, I would expect it to not happen very often.
        if (block1 == block2) return 0;

        // Assuming block1 is before block2
        var count = 0;
        var cdb = block1;
        while (cdb != null)
        {
            if (cdb == block2) return count;
            count++;
            cdb = cdb.NextBlock;
        }

        // Now block2 has to be before block1
        count = 0;
        cdb = block1;
        while (cdb != null)
        {
            if (cdb == block2) return count;
            count--;
            cdb = cdb.PreviousBlock;
        }

        Debug.Fail("should never be here");
        return 0;
    }


    private void _Initialize()
    {
        Debug.Assert(_parent != null);

        // Create Start Block/Container/Position
        _doclistHead = new ChildDocumentBlock(this, new NullTextContainer());

        // Create End Block/Container/Position
        _doclistTail = new ChildDocumentBlock(this, new NullTextContainer());

        // Link Start and End container together
        _doclistHead.InsertNextBlock(_doclistTail);

        // Now initialize the child doc block list
        var currentBlock = _doclistHead;
        foreach (var docRef in _parent.References)
        {
            currentBlock.InsertNextBlock(new ChildDocumentBlock(this, docRef));
            currentBlock = currentBlock.NextBlock;
        }

        //if we have at least one document, start and end pointers should be set to valid child blocks not to the placeholders
        if (_parent.References.Count != 0)
        {
            _start = new DocumentSequenceTextPointer(_doclistHead.NextBlock,
                _doclistHead.NextBlock.ChildContainer.Start);
            _end = new DocumentSequenceTextPointer(_doclistTail.PreviousBlock,
                _doclistTail.PreviousBlock.ChildContainer.End);
        }
        else
        {
            _start = new DocumentSequenceTextPointer(_doclistHead, _doclistHead.ChildContainer.Start);
            _end = new DocumentSequenceTextPointer(_doclistTail, _doclistTail.ChildContainer.End);
        }

        // Listen to collection changes
        _parent.References.CollectionChanged += _OnContentChanged;

        // Listen to Highlights changes so that it can notify sub-TextContainer
        Highlights.Changed += _OnHighlightChanged;
    }

    private void AddChange(ITextPointer startPosition, int symbolCount, PrecursorTextChangeType precursorTextChange)
    {
        Invariant.Assert(!_isReadOnly, "Illegal to modify DocumentSequenceTextContainer inside Change event scope!");

        var textContainer = (ITextContainer)this;
        textContainer.BeginChange();
        try
        {
            // Contact any listeners.
            if (Changing != null) Changing(this, EventArgs.Empty);

            // Fire the ChangingEvent now if we haven't already.
            _changes ??= new TextContainerChangedEventArgs();

            _changes.AddChange(precursorTextChange,
                DocumentSequenceTextPointer.GetOffsetToPosition(_start, startPosition), symbolCount,
                false /* collectTextChanges */);

            if (Change != null)
            {
                Invariant.Assert(precursorTextChange is PrecursorTextChangeType.ContentAdded
                    or PrecursorTextChangeType.ContentRemoved);
                var textChange = precursorTextChange == PrecursorTextChangeType.ContentAdded
                    ? TextChangeType.ContentAdded
                    : TextChangeType.ContentRemoved;

                _isReadOnly = true;
                try
                {
                    // Pass in a -1 for charCount parameter.  DocumentSequenceTextContainer
                    // doesn't support this feature because it is only consumed by IMEs
                    // which never run on read-only documents.
                    Change(this, new TextContainerChangeEventArgs(startPosition, symbolCount, -1, textChange));
                }
                finally
                {
                    _isReadOnly = false;
                }
            }
        }
        finally
        {
            textContainer.EndChange();
        }
    }

    private void _OnContentChanged(object sender, NotifyCollectionChangedEventArgs args)
    {
#if DEBUG
        _generation++;
#endif

        if (args.Action == NotifyCollectionChangedAction.Add)
        {
            if (args.NewItems.Count != 1) throw new NotSupportedException(SR.RangeActionsNotSupported);

            var item = args.NewItems[0];
            var startingIndex = args.NewStartingIndex;

            if (startingIndex != _parent.References.Count - 1)
                throw new NotSupportedException(SR.Format(SR.UnexpectedCollectionChangeAction, args.Action));

            ChildDocumentBlock newBlock = new(this, (DocumentReference)item);

            var insertAfter = _doclistTail.PreviousBlock;
            insertAfter.InsertNextBlock(newBlock);
            DocumentSequenceTextPointer changeStart =
                new(insertAfter, insertAfter.End);

            //Update end pointer
            _end = new DocumentSequenceTextPointer(newBlock, newBlock.ChildContainer.End);

            if (newBlock.NextBlock == _doclistTail && newBlock.PreviousBlock == _doclistHead)
                //Update start pointer for the first block
                _start = new DocumentSequenceTextPointer(newBlock, newBlock.ChildContainer.Start);


            // Record Change Notifications
            var container = newBlock.ChildContainer;
            var symbolCount = 1; // takes too long to calculate for large documents, and no one will use this info

            // this does not affect state, only fires event handlers
            AddChange(changeStart, symbolCount, PrecursorTextChangeType.ContentAdded);
        }
        else
        {
            throw new NotSupportedException(SR.Format(SR.UnexpectedCollectionChangeAction, args.Action));
        }
    }


    private void _OnHighlightChanged(object sender, HighlightChangedEventArgs args)
    {
        Debug.Assert(sender != null);
        Debug.Assert(args != null);
        Debug.Assert(args.Ranges != null);
#if DEBUG
        {
            var highlights = Highlights;
            StaticTextPointer highlightTransitionPosition;
            StaticTextPointer highlightRangeStart;
            object selected;

            DocumentsTrace.FixedDocumentSequence.Highlights.Trace("===BeginNewHighlightRange===");
            highlightTransitionPosition = ((ITextContainer)this).CreateStaticPointerAtOffset(0);
            while (true)
            {
                // Move to the next highlight start.
                if (!highlights.IsContentHighlighted(highlightTransitionPosition, LogicalDirection.Forward))
                {
                    highlightTransitionPosition =
                        highlights.GetNextHighlightChangePosition(highlightTransitionPosition,
                            LogicalDirection.Forward);

                    // No more highlights?
                    if (highlightTransitionPosition.IsNull)
                        break;
                }

                // highlightTransitionPosition is at the start of a new highlight run.
                selected = highlights.GetHighlightValue(highlightTransitionPosition, LogicalDirection.Forward,
                    typeof(TextSelection));

                // Save the start position and find the end.
                highlightRangeStart = highlightTransitionPosition;
                highlightTransitionPosition =
                    highlights.GetNextHighlightChangePosition(highlightTransitionPosition, LogicalDirection.Forward);
                Invariant.Assert(!highlightTransitionPosition.IsNull, "Highlight start not followed by highlight end!");

                // Store the highlight.
                if (selected != DependencyProperty.UnsetValue)
                {
                    DocumentsTrace.FixedDocumentSequence.Highlights.Trace(
                        $"HightlightRange {highlightRangeStart}-{highlightTransitionPosition}");
                    if (highlightRangeStart.GetPointerContext(LogicalDirection.Forward) != TextPointerContext.Text)
                    {
                        DocumentsTrace.FixedDocumentSequence.Highlights.Trace("<HighlightNotOnText>");
                    }
                    else
                    {
                        var sb = new char[256];
                        TextPointerBase.GetTextWithLimit(
                            highlightRangeStart.CreateDynamicTextPointer(LogicalDirection.Forward),
                            LogicalDirection.Forward, sb, 0, 256,
                            highlightTransitionPosition.CreateDynamicTextPointer(LogicalDirection.Forward));
                        DocumentsTrace.FixedDocumentSequence.TextOM.Trace($"HightlightContent [{new string(sb)}]");
                    }
                }
            }

            DocumentsTrace.FixedDocumentSequence.TextOM.Trace("===EndNewHighlightRange===");
        }
#endif
        Debug.Assert(args.Ranges.Count > 0 && args.Ranges[0].Start.CompareTo(args.Ranges[0].End) < 0);


        // For each change range we received, we need to figure out
        // affected child TextContainer, and notify it with appropriate
        // ranges that are in the child's address space.
        //
        // We only fire one highlight change notification for any child
        // TextContainer even if there is multiple change ranges fall
        // into the same child TextContainer.
        //
        // We scan the ranges and the child TextContainer in the same loop,
        // moving forward two scanning pointers and at boundary of each
        // TextContainer, we fire a change notification.
        //
        var idxScan = 0;
        DocumentSequenceTextPointer tsScan = null;
        ChildDocumentBlock cdbScan = null;
        List<TextSegment> rangeArray = new(4);
        while (idxScan < args.Ranges.Count)
        {
            var ts = args.Ranges[idxScan];
            var tsEnd = (DocumentSequenceTextPointer)ts.End;
            ITextPointer tpChildStart, tpChildEnd;
            ChildDocumentBlock lastBlock;

            // If tsScan == null, we were done with previous range,
            // so we are going to set tsScan to begining of this range.
            // Otherwise the previous range was split so we will simply
            // start from what was left over from previous loop.
            tsScan ??= (DocumentSequenceTextPointer)ts.Start;
            lastBlock = cdbScan;
            cdbScan = tsScan.ChildBlock;

            if (lastBlock != null && cdbScan != lastBlock && lastBlock.ChildContainer is not NullTextContainer &&
                rangeArray.Count != 0)
            {
                // This range is in a different block, so take care of old blocks first
                lastBlock.ChildHighlightLayer.RaiseHighlightChangedEvent(
                    new ReadOnlyCollection<TextSegment>(rangeArray));
                rangeArray.Clear();
            }

            tpChildStart = tsScan.ChildPointer;

            if (tsEnd.ChildBlock != cdbScan)
            {
                // If this range crosses blocks, we are done with current block
                tpChildEnd = tsScan.ChildPointer.TextContainer.End;
                if (tpChildStart.CompareTo(tpChildEnd) != 0) rangeArray.Add(new TextSegment(tpChildStart, tpChildEnd));
                // Notify child container
                if (cdbScan.ChildContainer is not NullTextContainer && rangeArray.Count != 0)
                    cdbScan.ChildHighlightLayer.RaiseHighlightChangedEvent(
                        new ReadOnlyCollection<TextSegment>(rangeArray));

                // Move on to next block;
                cdbScan = cdbScan.NextBlock;
                tsScan = new DocumentSequenceTextPointer(cdbScan, cdbScan.ChildContainer.Start);
                rangeArray.Clear();
            }
            else
            {
                // Otherwise we need to go on to see if there is more ranges
                // fall withing the same block. Simply add this change range
                tpChildEnd = tsEnd.ChildPointer;
                if (tpChildStart.CompareTo(tpChildEnd) != 0) rangeArray.Add(new TextSegment(tpChildStart, tpChildEnd));

                // Move on to next range
                idxScan++;
                tsScan = null;
            }
        }

        // Fire change notification for the last child block.
        if (rangeArray.Count > 0 && !(cdbScan == null || cdbScan.ChildContainer is NullTextContainer))
            cdbScan.ChildHighlightLayer.RaiseHighlightChangedEvent(new ReadOnlyCollection<TextSegment>(rangeArray));
    }


    private sealed class DocumentSequenceHighlights : Highlights
    {
        internal DocumentSequenceHighlights(DocumentSequenceTextContainer textContainer)
            : base(textContainer)
        {
        }

        internal override object GetHighlightValue(StaticTextPointer textPosition, LogicalDirection direction,
            Type highlightLayerOwnerType)
        {
            if (EnsureParentPosition(textPosition, direction, out var parentPosition))
                return base.GetHighlightValue(parentPosition, direction, highlightLayerOwnerType);

            return DependencyProperty.UnsetValue;
        }

        internal override bool IsContentHighlighted(StaticTextPointer textPosition, LogicalDirection direction)
        {
            if (EnsureParentPosition(textPosition, direction, out var parentPosition))
                return base.IsContentHighlighted(parentPosition, direction);

            return false;
        }

        internal override StaticTextPointer GetNextHighlightChangePosition(StaticTextPointer textPosition,
            LogicalDirection direction)
        {
            var returnPointer = StaticTextPointer.Null;

            if (EnsureParentPosition(textPosition, direction, out var parentPosition))
            {
                returnPointer = base.GetNextHighlightChangePosition(parentPosition, direction);

                // If we were passed a child position, we need to convert the result back to a child position
                if (textPosition.TextContainer.Highlights != this)
                    returnPointer = GetStaticPositionInChildContainer(returnPointer, direction, textPosition);
            }

            return returnPointer;
        }

        internal override StaticTextPointer GetNextPropertyChangePosition(StaticTextPointer textPosition,
            LogicalDirection direction)
        {
            var returnPointer = StaticTextPointer.Null;

            if (EnsureParentPosition(textPosition, direction, out var parentPosition))
            {
                returnPointer = base.GetNextPropertyChangePosition(parentPosition, direction);

                // If we were passed a child position, we need to convert the result back to a child position
                if (textPosition.TextContainer.Highlights != this)
                    returnPointer = GetStaticPositionInChildContainer(returnPointer, direction, textPosition);
            }

            return returnPointer;
        }

        private bool EnsureParentPosition(StaticTextPointer textPosition, LogicalDirection direction,
            out StaticTextPointer parentPosition)
        {
            // Simple case - textPosition is already in the parent TextContainer
            parentPosition = textPosition;

            // If textPosition is on a child TextContainer, we convert it
            if (textPosition.TextContainer.Highlights != this)
            {
                // This case can't be converted so return false, out parameter should not be used
                if (textPosition.GetPointerContext(direction) == TextPointerContext.None)
                    return false;

                // Turn the textPosition (which should be in the scope of a FixedDocument)
                // into a position in the scope of the DocumentSequence.
                var dynamicTextPointer = textPosition.CreateDynamicTextPointer(LogicalDirection.Forward);
                ITextPointer parentTextPointer =
                    ((DocumentSequenceTextContainer)TextContainer).MapChildPositionToParent(dynamicTextPointer);
                Debug.Assert(parentTextPointer != null);
                parentPosition = parentTextPointer.CreateStaticPointer();
            }

            // Returning true - either we started with a parent position or we converted to one
            return true;
        }

        private StaticTextPointer GetStaticPositionInChildContainer(StaticTextPointer textPosition,
            LogicalDirection direction, StaticTextPointer originalPosition)
        {
            var parentTextPointer = StaticTextPointer.Null;

            if (!textPosition.IsNull)
            {
                var parentChangePosition =
                    textPosition.CreateDynamicTextPointer(LogicalDirection.Forward) as DocumentSequenceTextPointer;
                Debug.Assert(parentChangePosition != null);

                // If the DocSequence position translates into a position in a different FixedDocument than
                // the original request, we return an end of the original FixedDocument (which end depends on direction)
                var childTp = parentChangePosition.ChildPointer;
                if (childTp.TextContainer != originalPosition.TextContainer)
                {
                    // If the position we started searching from is highlighted, cut the highlight
                    // at the end of the text container.  Otherwise return null (the highlight must
                    // start in the next document).
                    if (IsContentHighlighted(originalPosition, direction))
                    {
                        childTp = direction == LogicalDirection.Forward
                            ? originalPosition.TextContainer.End
                            : originalPosition.TextContainer.Start;
                        parentTextPointer = childTp.CreateStaticPointer();
                    }
                    else
                    {
                        parentTextPointer = StaticTextPointer.Null;
                    }
                }
                else
                {
                    parentTextPointer = childTp.CreateStaticPointer();
                }
            }

            return parentTextPointer;
        }
    }

#if DEBUG
    // The container generation, increamented whenever container content changes.
    private uint _generation;
    private static uint _debugIdCounter;
#endif
}