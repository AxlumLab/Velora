// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using MS.Internal.Documents;

//
// Description:
//      Represent a node in the doubly linked list a DocumentSequenceTextContainer
//      maintains for the child-TextContainers it aggregates.  Each child-TextContainer
//      would have a corresponding entry in the list.
//

namespace System.Windows.Documents;

internal sealed class ChildDocumentBlock
{
    private ITextContainer _container; // Child TextContainer

    private DocumentSequenceHighlightLayer
        _highlightLayer; // Highlight layer used to notify child TextContainer highlight changes.

    private BlockStatus _status; // Status of this block, such as Loaded, etc.


    internal ChildDocumentBlock(DocumentSequenceTextContainer aggregatedContainer, ITextContainer childContainer)
    {
        Debug.Assert(childContainer != null);
        AggregatedContainer = aggregatedContainer;
        _container = childContainer;
    }

    internal ChildDocumentBlock(DocumentSequenceTextContainer aggregatedContainer, DocumentReference docRef)
    {
        Debug.Assert(docRef != null);
        AggregatedContainer = aggregatedContainer;
        DocRef = docRef;
        _SetStatus(BlockStatus.UnloadedBlock);
    }


    // The AggregatedContainer that holds the list of ChildDocumentBlock.
    internal DocumentSequenceTextContainer AggregatedContainer { get; }

    // Reference to the child TextContainer
    internal ITextContainer ChildContainer
    {
        get
        {
            _EnsureBlockLoaded();
            return _container;
        }
    }

    // The highlight layer used to notify child TextContainer
    // about TextSelection highlight change.
    internal DocumentSequenceHighlightLayer ChildHighlightLayer
    {
        get
        {
            if (_highlightLayer == null)
            {
                _highlightLayer = new DocumentSequenceHighlightLayer(AggregatedContainer);
                Debug.Assert(ChildContainer.Highlights.GetLayer(typeof(TextSelection)) == null);
                ChildContainer.Highlights.AddLayer(_highlightLayer);
            }

            return _highlightLayer;
        }
    }


    // Reference to the DocumentReference
    internal DocumentReference DocRef { get; }

    // End TextPointer of the child container
    internal ITextPointer End => ChildContainer.End;

#if DEBUG
    // Get if this entry is non-head/tail block in the linked list
    internal bool IsInsideBlock => PreviousBlock != null && NextBlock != null;
#endif

    // Get if this entry is Head of list
    internal bool IsHead => PreviousBlock == null;


    // Get if this entry is Tail of list
    internal bool IsTail => NextBlock == null;


    // Previous container entry in the link list
    internal ChildDocumentBlock PreviousBlock { get; private set; }

    // Next container entry in the link list
    internal ChildDocumentBlock NextBlock { get; private set; }

#if DEBUG
    internal uint DebugId { get; } = _debugIdCounter++;
#endif


    // Insert a new node into this list.
    internal ChildDocumentBlock InsertNextBlock(ChildDocumentBlock newBlock)
    {
        Debug.Assert(newBlock != null);

        // Setup the new block correctly
        newBlock.NextBlock = NextBlock;
        newBlock.PreviousBlock = this;

        // Link old next block to the new block
        NextBlock?.PreviousBlock = newBlock;

        // Link this block to new block
        NextBlock = newBlock;

        return newBlock;
    }


    private void _EnsureBlockLoaded()
    {
        if (_HasStatus(BlockStatus.UnloadedBlock))
        {
            _ClearStatus(BlockStatus.UnloadedBlock);

            DocumentsTrace.FixedDocumentSequence.TextOM.Trace($"Loading TextContainer {DocRef}");
            // Load the TextContainer
            IDocumentPaginatorSource idp = DocRef.GetDocument(false /*forceReload*/);
            if (idp is IServiceProvider isp)
                if (isp.GetService(typeof(ITextContainer)) is ITextContainer tc)
                {
                    _container = tc;
                    DocumentsTrace.FixedDocumentSequence.TextOM.Trace("Got ITextContainer");
                }

            _container ??= new NullTextContainer();
        }
    }


    private bool _HasStatus(BlockStatus flags)
    {
        return (_status & flags) == flags;
    }

    private void _SetStatus(BlockStatus flags)
    {
        _status |= flags;
    }

    private void _ClearStatus(BlockStatus flags)
    {
        _status &= ~flags;
    }

    [Flags]
    internal enum BlockStatus
    {
        None = 0,
        UnloadedBlock = 1 // Child block has not been loaded
    }

#if DEBUG
    private static uint _debugIdCounter;
#endif
}