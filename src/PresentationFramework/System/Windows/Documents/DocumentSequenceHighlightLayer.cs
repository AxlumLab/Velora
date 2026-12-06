// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using MS.Internal.Documents;

//
// Description: DocumentSequence's HighlightLayer for TextSelection.
//

namespace System.Windows.Documents;

// A special HighlightLayer that exists only to notify a FixedDocument
// of changes to its highlights when the highlights are stored on a
// DocumentSequenceTextContainer.
// This layer is set on a FixedDocumentTextContainer that's part of a
// DocumentSequence.  When the DocumentSequence's highlight layer changes
// it determines which sub-documents need to be notified and uses the
// instance of this class for each of those documents to notify it.
// The FixedDoc then uses the DocumentSequence's Highlights directly to
// get the highlight information.
// Note: Some of the methods below are used in constructing the event args
// but others are not. This class is not intended to be used directly as an
// actual highlight layer.
internal class DocumentSequenceHighlightLayer : HighlightLayer
{
    private readonly DocumentSequenceTextContainer _docSeqContainer;

    internal DocumentSequenceHighlightLayer(DocumentSequenceTextContainer docSeqContainer)
    {
        _docSeqContainer = docSeqContainer;
    }


    internal override Type OwnerType => typeof(TextSelection);


    // Method is not implemented.  Should not need to be called for constructing the event args.
    internal override object GetHighlightValue(StaticTextPointer staticTextPointer, LogicalDirection direction)
    {
        Debug.Fail("This method is not implemented and not expected to be called.");
        return null;
    }

    // Returns whether or not this text pointer has a highlight on it.  Determines this by checking
    // the highlights of the DocumentSequence.
    internal override bool IsContentHighlighted(StaticTextPointer staticTextPointer, LogicalDirection direction)
    {
        return _docSeqContainer.Highlights.IsContentHighlighted(staticTextPointer, direction);
    }

    // Returns the next change position starting from the passed in StaticTextPointer.  Determines this by checking
    // the highlights of the DocumentSequence.
    internal override StaticTextPointer GetNextChangePosition(StaticTextPointer staticTextPointer,
        LogicalDirection direction)
    {
        return _docSeqContainer.Highlights.GetNextHighlightChangePosition(staticTextPointer, direction);
    }

    // Called by the DocumentSequenceTextContainer to communicate changes to its highlight layer
    // to the FixedDocumentTextContainer which contains this layer.
    internal void RaiseHighlightChangedEvent(IList<TextSegment> ranges)
    {
        DocumentsTrace.FixedDocumentSequence.Highlights.Trace($"DSHL.RaiseHighlightChangedEvent ranges={ranges.Count}");
        Debug.Assert(ranges.Count > 0);
        if (Changed != null)
        {
            DocumentSequenceHighlightChangedEventArgs args;
            args = new DocumentSequenceHighlightChangedEventArgs(ranges);
            Changed(this, args);
        }
    }


    // Event raised when a highlight range is inserted, removed, moved, or
    // has a local property value change.
    internal override event HighlightChangedEventHandler Changed;


    // Argument for the Changed event, encapsulates a highlight change.
    private sealed class DocumentSequenceHighlightChangedEventArgs : HighlightChangedEventArgs
    {
        // Collection of changed content ranges.

        // Constructor.
        internal DocumentSequenceHighlightChangedEventArgs(IList<TextSegment> ranges)
        {
            Ranges = ranges;
        }

        // Collection of changed content ranges.
        internal override IList<TextSegment> Ranges { get; }

        // Type identifying the owner of the changed layer.
        internal override Type OwnerType => typeof(TextSelection);
    }
}