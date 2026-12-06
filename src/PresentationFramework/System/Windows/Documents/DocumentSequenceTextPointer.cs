// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using MS.Internal;

//
// Description:
//      DocumentSequenceTextPointer is an implementation of ITextPointer/ITextPointer
//      for FixedDocumentSequence. It is the base class for DocumentSequenceTextPointer and
//      DocumentSequenceTextPointer.
//

namespace System.Windows.Documents;

internal sealed class DocumentSequenceTextPointer : ContentPosition, ITextPointer
{
    private ITextPointer _childTp;

    // True if Freeze has been called, in which case
    // this TextPointer is immutable and may not be repositioned.
    private bool _isFrozen;

    // Ctor always set mutable flag to false
    internal DocumentSequenceTextPointer(ChildDocumentBlock childBlock, ITextPointer childPosition)
    {
        Debug.Assert(childBlock != null);
        Debug.Assert(childPosition != null);
        ChildBlock = childBlock;
        _childTp = childPosition;
    }


    internal DocumentSequenceTextContainer AggregatedContainer => ChildBlock.AggregatedContainer;


    // Accessor to base class ChildBlock.
    internal ChildDocumentBlock ChildBlock { get; set; }

    // Helper exposing base classes ChildPointer as an ITextPointer,
    // which is guaranteed safe, since we set its value in the ctor
    // for this class.
    internal ITextPointer ChildPointer
    {
        get => _childTp;
        set
        {
            _childTp = value;
            Debug.Assert(_childTp != null);
        }
    }

#if DEBUG
    // Debug-only identifier.
    private uint DebugId { get; } = GetDebugId();
#endif // DEBUG


    void ITextPointer.SetLogicalDirection(LogicalDirection direction)
    {
        Debug.Assert(!_isFrozen, "Can't reposition a frozen pointer!");
        _childTp.SetLogicalDirection(direction);
    }

    int ITextPointer.CompareTo(ITextPointer position)
    {
        return CompareTo(this, position);
    }

    int ITextPointer.CompareTo(StaticTextPointer position)
    {
        return ((ITextPointer)this).CompareTo((ITextPointer)position.Handle0);
    }

    int ITextPointer.GetOffsetToPosition(ITextPointer position)
    {
        return GetOffsetToPosition(this, position);
    }

    TextPointerContext ITextPointer.GetPointerContext(LogicalDirection direction)
    {
        return GetPointerContext(this, direction);
    }

    int ITextPointer.GetTextRunLength(LogicalDirection direction)
    {
        return GetTextRunLength(this, direction);
    }

    // <see cref="ITextPointer.GetTextInRun(LogicalDirection)"/>
    string ITextPointer.GetTextInRun(LogicalDirection direction)
    {
        return TextPointerBase.GetTextInRun(this, direction);
    }

    int ITextPointer.GetTextInRun(LogicalDirection direction, char[] textBuffer, int startIndex, int count)
    {
        return GetTextInRun(this, direction, textBuffer, startIndex, count);
    }

    object ITextPointer.GetAdjacentElement(LogicalDirection direction)
    {
        return GetAdjacentElement(this, direction);
    }

    Type ITextPointer.GetElementType(LogicalDirection direction)
    {
        return GetElementType(this, direction);
    }

    bool ITextPointer.HasEqualScope(ITextPointer position)
    {
        return HasEqualScope(this, position);
    }


    object ITextPointer.GetValue(DependencyProperty property)
    {
        return GetValue(this, property);
    }

    object ITextPointer.ReadLocalValue(DependencyProperty property)
    {
        return ReadLocalValue(this, property);
    }

    LocalValueEnumerator ITextPointer.GetLocalValueEnumerator()
    {
        return GetLocalValueEnumerator(this);
    }

    ITextPointer ITextPointer.CreatePointer()
    {
        return CreatePointer(this);
    }

    // Unoptimized CreateStaticPointer implementation.
    // Creates a simple wrapper for an ITextPointer instance.
    StaticTextPointer ITextPointer.CreateStaticPointer()
    {
        return new StaticTextPointer(((ITextPointer)this).TextContainer, ((ITextPointer)this).CreatePointer());
    }

    ITextPointer ITextPointer.CreatePointer(int distance)
    {
        return CreatePointer(this, distance);
    }

    ITextPointer ITextPointer.CreatePointer(LogicalDirection gravity)
    {
        return CreatePointer(this, gravity);
    }

    ITextPointer ITextPointer.CreatePointer(int distance, LogicalDirection gravity)
    {
        return CreatePointer(this, distance, gravity);
    }

    // <see cref="ITextPointer.Freeze"/>
    void ITextPointer.Freeze()
    {
        _isFrozen = true;
    }

    ITextPointer ITextPointer.GetFrozenPointer(LogicalDirection logicalDirection)
    {
        return TextPointerBase.GetFrozenPointer(this, logicalDirection);
    }

    void ITextPointer.InsertTextInRun(string textData)
    {
        throw new InvalidOperationException(SR.DocumentReadOnly);
    }

    void ITextPointer.DeleteContentToPosition(ITextPointer limit)
    {
        throw new InvalidOperationException(SR.DocumentReadOnly);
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

    bool ITextPointer.ValidateLayout()
    {
        return TextPointerBase.ValidateLayout(this, ((ITextPointer)this).TextContainer.TextView);
    }


    // <see cref="ITextPointer.ParentType"/>
    Type ITextPointer.ParentType => GetElementType(this);

    ITextContainer ITextPointer.TextContainer => AggregatedContainer;

    // <see cref="ITextPointer.HadValidLayout"/>
    bool ITextPointer.HasValidLayout =>
        ((ITextPointer)this).TextContainer.TextView != null &&
        ((ITextPointer)this).TextContainer.TextView.IsValid &&
        ((ITextPointer)this).TextContainer.TextView.Contains(this);

    // <see cref="ITextPointer.IsAtCaretUnitBoundary"/>
    bool ITextPointer.IsAtCaretUnitBoundary
    {
        get
        {
            Invariant.Assert(((ITextPointer)this).HasValidLayout);
            var textView = ((ITextPointer)this).TextContainer.TextView;
            var isAtCaretUnitBoundary = textView.IsAtCaretUnitBoundary(this);

            if (!isAtCaretUnitBoundary && ((ITextPointer)this).LogicalDirection == LogicalDirection.Backward)
            {
                // In MIL Text and TextView worlds, a position at trailing edge of a newline (with backward gravity)
                // is not an allowed caret stop.
                // However, in TextPointer world we must allow such a position to be a valid insertion position,
                // since it breaks textrange normalization for empty ranges.
                // Hence, we need to check for TextView.IsAtCaretUnitBoundary in reverse direction below.

                var positionForwardGravity = ((ITextPointer)this).CreatePointer(LogicalDirection.Forward);
                isAtCaretUnitBoundary = textView.IsAtCaretUnitBoundary(positionForwardGravity);
            }

            return isAtCaretUnitBoundary;
        }
    }

    LogicalDirection ITextPointer.LogicalDirection => _childTp.LogicalDirection;

    bool ITextPointer.IsAtInsertionPosition => TextPointerBase.IsAtInsertionPosition(this);

    // <see cref="ITextPointer.IsFrozen"/>
    bool ITextPointer.IsFrozen => _isFrozen;

    // <see cref="ITextPointer.Offset"/>
    int ITextPointer.Offset => TextPointerBase.GetOffset(this);

    // Not implemented.
    int ITextPointer.CharOffset => throw new NotImplementedException();


    bool ITextPointer.MoveToNextContextPosition(LogicalDirection direction)
    {
        Debug.Assert(!_isFrozen, "Can't reposition a frozen pointer!");
        return iScan(this, direction);
    }


    int ITextPointer.MoveByOffset(int offset)
    {
        if (_isFrozen) throw new InvalidOperationException(SR.TextPositionIsFrozen);

        if (iScan(this, offset)) return offset;

        return 0;
    }

    void ITextPointer.MoveToPosition(ITextPointer position)
    {
        var tp = AggregatedContainer.VerifyPosition(position);

        Debug.Assert(!_isFrozen, "Can't reposition a frozen pointer!");

        var gravity = ChildPointer.LogicalDirection;
        ChildBlock = tp.ChildBlock;
        if (ChildPointer.TextContainer == tp.ChildPointer.TextContainer)
        {
            ChildPointer.MoveToPosition(tp.ChildPointer);
        }
        else
        {
            ChildPointer = tp.ChildPointer.CreatePointer();
            ChildPointer.SetLogicalDirection(gravity);
        }
    }

    void ITextPointer.MoveToElementEdge(ElementEdge edge)
    {
        Debug.Assert(!_isFrozen, "Can't reposition a frozen pointer!");

        ChildPointer.MoveToElementEdge(edge);
    }

    // <see cref="ITextPointer.MoveToLineBoundary"/>
    int ITextPointer.MoveToLineBoundary(int count)
    {
        return TextPointerBase.MoveToLineBoundary(this, ((ITextPointer)this).TextContainer.TextView, count, true);
    }

    // <see cref="ITextPointer.GetCharacterRect"/>
    Rect ITextPointer.GetCharacterRect(LogicalDirection direction)
    {
        return TextPointerBase.GetCharacterRect(this, direction);
    }

    bool ITextPointer.MoveToInsertionPosition(LogicalDirection direction)
    {
        return TextPointerBase.MoveToInsertionPosition(this, direction);
    }

    bool ITextPointer.MoveToNextInsertionPosition(LogicalDirection direction)
    {
        return TextPointerBase.MoveToNextInsertionPosition(this, direction);
    }


#if DEBUG
    public override string ToString()
    {
        return ToString(this);
    }
#endif // DEBUG


    // Static part of a class

    // <summary>
    // DocumentSequenceTextPointer is a static  class that is provided all the
    // common functions of ITextPointer/ITextNavigaor for DocumentSequence.
    // Since we don't have multiple inheritance, this is a way to share code between
    // DocumentSequenceTextPointer and DocumentSequenceTextPointer.
    // </summary>

    public static int CompareTo(DocumentSequenceTextPointer thisTp, ITextPointer position)
    {
        var tp = thisTp.AggregatedContainer.VerifyPosition(position);

        // Now do compare
        return xGapAwareCompareTo(thisTp, tp);
    }


    public static int GetOffsetToPosition(DocumentSequenceTextPointer thisTp, ITextPointer position)
    {
        var tp = thisTp.AggregatedContainer.VerifyPosition(position);

        var comp = xGapAwareCompareTo(thisTp, tp);
        if (comp == 0) return 0;

        if (comp <= 0) return xGapAwareGetDistance(thisTp, tp);

        return -1 * xGapAwareGetDistance(tp, thisTp);
    }

    public static TextPointerContext GetPointerContext(DocumentSequenceTextPointer thisTp, LogicalDirection direction)
    {
        ValidationHelper.VerifyDirection(direction, "direction");

        return xGapAwareGetSymbolType(thisTp, direction);
    }

    public static int GetTextRunLength(DocumentSequenceTextPointer thisTp, LogicalDirection direction)
    {
        ValidationHelper.VerifyDirection(direction, "direction");

        return thisTp.ChildPointer.GetTextRunLength(direction);
    }

    public static int GetTextInRun(DocumentSequenceTextPointer thisTp, LogicalDirection direction, char[] textBuffer,
        int startIndex, int count)
    {
        ValidationHelper.VerifyDirection(direction, "direction");

        ArgumentNullException.ThrowIfNull(textBuffer);
        if (startIndex < 0) throw new ArgumentException(SR.Format(SR.NegativeValue, "startIndex"));
        if (startIndex > textBuffer.Length)
            throw new ArgumentException(SR.Format(SR.StartIndexExceedsBufferSize, startIndex, textBuffer.Length));
        if (count < 0) throw new ArgumentException(SR.Format(SR.NegativeValue, "count"));
        if (count > textBuffer.Length - startIndex)
            throw new ArgumentException(SR.Format(SR.MaxLengthExceedsBufferSize, count, textBuffer.Length, startIndex));

        return thisTp.ChildPointer.GetTextInRun(direction, textBuffer, startIndex, count);
    }

    public static object GetAdjacentElement(DocumentSequenceTextPointer thisTp, LogicalDirection direction)
    {
        ValidationHelper.VerifyDirection(direction, "direction");

        return xGapAwareGetEmbeddedElement(thisTp, direction);
    }

    public static Type GetElementType(DocumentSequenceTextPointer thisTp, LogicalDirection direction)
    {
        ValidationHelper.VerifyDirection(direction, "direction");

        var tp = xGetClingDSTP(thisTp, direction);

        return tp.ChildPointer.GetElementType(direction);
    }

    public static Type GetElementType(DocumentSequenceTextPointer thisTp)
    {
        return thisTp.ChildPointer.ParentType;
    }

    public static bool HasEqualScope(DocumentSequenceTextPointer thisTp, ITextPointer position)
    {
        var tp = thisTp.AggregatedContainer.VerifyPosition(position);

        if (thisTp.ChildPointer.TextContainer == tp.ChildPointer.TextContainer)
            return thisTp.ChildPointer.HasEqualScope(tp.ChildPointer);
        // The TextOM speced behavior is if both scopes are null, return true.
        return thisTp.ChildPointer.ParentType == typeof(FixedDocument) &&
               tp.ChildPointer.ParentType == typeof(FixedDocument);
    }

    public static object GetValue(DocumentSequenceTextPointer thisTp, DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);

        return thisTp.ChildPointer.GetValue(property);
    }

    public static object ReadLocalValue(DocumentSequenceTextPointer thisTp, DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);

        return thisTp.ChildPointer.ReadLocalValue(property);
    }

    public static LocalValueEnumerator GetLocalValueEnumerator(DocumentSequenceTextPointer thisTp)
    {
        return thisTp.ChildPointer.GetLocalValueEnumerator();
    }

    public static ITextPointer CreatePointer(DocumentSequenceTextPointer thisTp)
    {
        return CreatePointer(thisTp, 0, thisTp.ChildPointer.LogicalDirection);
    }

    public static ITextPointer CreatePointer(DocumentSequenceTextPointer thisTp, int distance)
    {
        return CreatePointer(thisTp, distance, thisTp.ChildPointer.LogicalDirection);
    }

    public static ITextPointer CreatePointer(DocumentSequenceTextPointer thisTp, LogicalDirection gravity)
    {
        return CreatePointer(thisTp, 0, gravity);
    }

    public static ITextPointer CreatePointer(DocumentSequenceTextPointer thisTp, int distance, LogicalDirection gravity)
    {
        ValidationHelper.VerifyDirection(gravity, "gravity");

        // Special case for common case of distance == 0
        // to avoid calculating child container size, which
        // could be expansive especially in case where child
        // container requires virtualization.
        DocumentSequenceTextPointer newTp = new(thisTp.ChildBlock, thisTp.ChildPointer.CreatePointer(gravity));
        if (distance != 0)
            if (!xGapAwareScan(newTp, distance))
                throw new ArgumentException(SR.BadDistance, nameof(distance));

        return newTp;
    }


    // Internal Method, input parameter contains TP that is not synced to generation
    internal static bool iScan(DocumentSequenceTextPointer thisTp, LogicalDirection direction)
    {
        var moved = thisTp.ChildPointer.MoveToNextContextPosition(direction);
        if (!moved) moved = xGapAwareScan(thisTp, direction == LogicalDirection.Forward ? 1 : -1);
        return moved;
    }


    // Internal Method, input parameter contains TP that is not synced to generation
    internal static bool iScan(DocumentSequenceTextPointer thisTp, int distance)
    {
        return xGapAwareScan(thisTp, distance);
    }


    private static DocumentSequenceTextPointer xGetClingDSTP(DocumentSequenceTextPointer thisTp,
        LogicalDirection direction)
    {
        var context = thisTp.ChildPointer.GetPointerContext(direction);

        if (context != TextPointerContext.None) return thisTp;

        var block = thisTp.ChildBlock;
        var pointer = thisTp.ChildPointer;

        if (direction == LogicalDirection.Forward)
        {
            while (context == TextPointerContext.None && !block.IsTail)
            {
                // get next block
                block = block.NextBlock;
                // get start
                pointer = block.ChildContainer.Start;
                context = pointer.GetPointerContext(direction);
            }
        }
        else
        {
            Debug.Assert(direction == LogicalDirection.Backward);
            while (context == TextPointerContext.None && !block.IsHead)
            {
                // get next block
                block = block.PreviousBlock;
                // get start
                pointer = block.ChildContainer.End;
                context = pointer.GetPointerContext(direction);
            }
        }

        return new DocumentSequenceTextPointer(block, pointer);
    }


    private static TextPointerContext xGapAwareGetSymbolType(DocumentSequenceTextPointer thisTp,
        LogicalDirection direction)
    {
        var tp = xGetClingDSTP(thisTp, direction);
        return tp.ChildPointer.GetPointerContext(direction);
    }


    private static object xGapAwareGetEmbeddedElement(DocumentSequenceTextPointer thisTp, LogicalDirection direction)
    {
        var tp = xGetClingDSTP(thisTp, direction);
        return tp.ChildPointer.GetAdjacentElement(direction);
    }


    //  Intelligent compare routine that understands block gap
    //  Since there it is assumed that there is an invisible Gap
    //  object between adjancent two blocks, there is no position
    //  overlap.
    private static int xGapAwareCompareTo(DocumentSequenceTextPointer thisTp, DocumentSequenceTextPointer tp)
    {
        Debug.Assert(tp != null);
        if (thisTp == tp) return 0;

        var thisBlock = thisTp.ChildBlock;
        var tpBlock = tp.ChildBlock;

        var comp = thisTp.AggregatedContainer.GetChildBlockDistance(thisBlock, tpBlock);
        if (comp == 0)
        {
            Debug.Assert(thisTp.ChildBlock.ChildContainer == tp.ChildBlock.ChildContainer);
            return thisTp.ChildPointer.CompareTo(tp.ChildPointer);
        }

        if (comp < 0)
            // thisBlock is after tpBlock
            return xUnseparated(tp, thisTp) ? 0 : 1;

        // thisBlock is before tpBlock
        return xUnseparated(thisTp, tp) ? 0 : -1;
    }

    private static bool xUnseparated(DocumentSequenceTextPointer tp1, DocumentSequenceTextPointer tp2)
    {
        // tp1 is before tp2, check both are at edge of documents
        //check nothing of any length between them
        if (tp1.ChildPointer.GetPointerContext(LogicalDirection.Forward) != TextPointerContext.None ||
            tp2.ChildPointer.GetPointerContext(LogicalDirection.Backward) != TextPointerContext.None)
            return false;

        var block = tp1.ChildBlock.NextBlock;

        while (block != tp2.ChildBlock)
        {
            if (block.ChildContainer.Start.GetPointerContext(LogicalDirection.Forward) !=
                TextPointerContext.None) return false;

            block = block.NextBlock;
        }

        return true;
    }

    // Get the count of symbols between two TP.
    // Gap aware
    // TP1 <= TP2
    private static int xGapAwareGetDistance(DocumentSequenceTextPointer tp1, DocumentSequenceTextPointer tp2)
    {
        Debug.Assert(xGapAwareCompareTo(tp1, tp2) <= 0);
        if (tp1 == tp2) return 0;

        var count = 0;
        DocumentSequenceTextPointer tpScan = new(tp1.ChildBlock, tp1.ChildPointer);
        while (tpScan.ChildBlock != tp2.ChildBlock)
        {
            // Skip the entire block to the end
            count += tpScan.ChildPointer.GetOffsetToPosition(tpScan.ChildPointer.TextContainer.End);

            // Move on to next block
            var nextBlock = tpScan.ChildBlock.NextBlock;
            tpScan.ChildBlock = nextBlock;
            tpScan.ChildPointer = nextBlock.ChildContainer.Start;
        }

        count += tpScan.ChildPointer.GetOffsetToPosition(tp2.ChildPointer);
        return count;
    }

    // Move this TP by distance, and respect virtualization of child TextContainer
    // Return true if distance is within boundary of the aggregated container, false otherwise
    private static bool xGapAwareScan(DocumentSequenceTextPointer thisTp, int distance)
    {
        //
        // Note: To calculate distance between thisTp.ChildPointer to
        // it container Start/End position would have been devastating
        // for those who implemented vitualization.
        // Ideally we would need a new API on ITextPointer
        //      ITextPointer.IsDistanceOutOfRange
        var cdb = thisTp.ChildBlock;
        var isNavigator = true;
        var childTn = thisTp.ChildPointer;
        if (childTn == null)
        {
            isNavigator = false;
            childTn = thisTp.ChildPointer.CreatePointer();
        }

        var scanDir = distance > 0 ? LogicalDirection.Forward : LogicalDirection.Backward;
        distance = Math.Abs(distance);
        while (distance > 0)
        {
            var tst = childTn.GetPointerContext(scanDir);
            switch (tst)
            {
                case TextPointerContext.ElementStart:
                    childTn.MoveToNextContextPosition(scanDir);
                    distance--;
                    break;

                case TextPointerContext.ElementEnd:
                    childTn.MoveToNextContextPosition(scanDir);
                    distance--;
                    break;

                case TextPointerContext.EmbeddedElement:
                    childTn.MoveToNextContextPosition(scanDir);
                    distance--;
                    break;

                case TextPointerContext.Text:
                    var runLength = childTn.GetTextRunLength(scanDir);
                    var moveLength = runLength < distance ? runLength : distance;
                    distance -= moveLength;
                    //agurcan: Fix for 1098225
                    //We need to propagate direction info to MoveByOffset
                    if (scanDir == LogicalDirection.Backward) moveLength *= -1;
                    childTn.MoveByOffset(moveLength);
                    break;

                case TextPointerContext.None:
                    if (!((cdb.IsHead && scanDir == LogicalDirection.Backward)
                          || (cdb.IsTail && scanDir == LogicalDirection.Forward)
                        )
                       )
                    {
                        cdb = scanDir == LogicalDirection.Forward ? cdb.NextBlock : cdb.PreviousBlock;
                        childTn = scanDir == LogicalDirection.Forward
                            ? cdb.ChildContainer.Start.CreatePointer(childTn.LogicalDirection)
                            : cdb.ChildContainer.End.CreatePointer(childTn.LogicalDirection);
                    }
                    else
                    {
                        return false;
                    }

                    break;

                default:
                    Debug.Fail("invalid TextPointerContext");
                    break;
            }
        }

        // Re-position thisTp to the new location.
        thisTp.ChildBlock = cdb;
        if (isNavigator)
            thisTp.ChildPointer = childTn;
        else
            thisTp.ChildPointer = childTn.CreatePointer();
        return true;
    }

#if DEBUG
    // Allocate a unique debug-only ID as identifier.
    internal static uint GetDebugId()
    {
        return _debugIdCounter++;
    }

    internal static string ToString(DocumentSequenceTextPointer thisTp)
    {
        return
            $"{(thisTp is not null ? "DSTP" : "DSTN")} Id={thisTp.DebugId} B={thisTp.ChildBlock.DebugId} G={thisTp.ChildPointer.LogicalDirection}";
    }
#endif

#if DEBUG
    private static uint _debugIdCounter;
#endif
}