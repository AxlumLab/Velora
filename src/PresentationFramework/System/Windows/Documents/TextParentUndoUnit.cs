// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: 
//
//      See spec at Undo spec.htm 
// 

using MS.Internal.Documents;

namespace System.Windows.Documents;

internal class TextParentUndoUnit : ParentUndoUnit
{
    private readonly ITextSelection _selection;
    private readonly LogicalDirection _undoAnchorPositionDirection;

    private readonly int _undoAnchorPositionOffset;
    private readonly LogicalDirection _undoMovingPositionDirection;

    private readonly int _undoMovingPositionOffset;
    private LogicalDirection _redoAnchorPositionDirection;

    private int _redoAnchorPositionOffset;
    private LogicalDirection _redoMovingPositionDirection;

    private int _redoMovingPositionOffset;

    private TextParentUndoUnit _redoUnit;


    internal TextParentUndoUnit(ITextSelection selection)
        : this(selection, selection.AnchorPosition, selection.MovingPosition)
    {
    }

    internal TextParentUndoUnit(ITextSelection selection, ITextPointer anchorPosition, ITextPointer movingPosition)
        : base(string.Empty)
    {
        _selection = selection;

        _undoAnchorPositionOffset = anchorPosition.Offset;
        _undoAnchorPositionDirection = anchorPosition.LogicalDirection;
        _undoMovingPositionOffset = movingPosition.Offset;
        _undoMovingPositionDirection = movingPosition.LogicalDirection;

        // Bug 1706768: we are seeing unitialized values when the undo
        // undo is pulled off the undo stack. _redoAnchorPositionOffset
        // and _redoMovingPositionOffset are supposed to be initialized
        // with calls to RecordRedoSelectionState before that happens.
        //
        // This code path is being left enabled in DEBUG to help track down
        // the underlying bug post V1.
#if DEBUG
        _redoAnchorPositionOffset = -1;
        _redoMovingPositionOffset = -1;
#else
        _redoAnchorPositionOffset = 0;
        _redoMovingPositionOffset = 0;
#endif
    }

    protected TextParentUndoUnit(TextParentUndoUnit undoUnit)
        : base(string.Empty)
    {
        _selection = undoUnit._selection;

        _undoAnchorPositionOffset = undoUnit._redoAnchorPositionOffset;
        _undoAnchorPositionDirection = undoUnit._redoAnchorPositionDirection;
        _undoMovingPositionOffset = undoUnit._redoMovingPositionOffset;
        _undoMovingPositionDirection = undoUnit._redoMovingPositionDirection;

        // Bug 1706768: we are seeing unitialized values when the undo
        // undo is pulled off the undo stack. _redoAnchorPositionOffset
        // and _redoMovingPositionOffset are supposed to be initialized
        // with calls to RecordRedoSelectionState before that happens.
        //
        // This code path is being left enabled in DEBUG to help track down
        // the underlying bug post V1.
#if DEBUG
        _redoAnchorPositionOffset = -1;
        _redoMovingPositionOffset = -1;
#else
        _redoAnchorPositionOffset = 0;
        _redoMovingPositionOffset = 0;
#endif
    }


    public override void Do()
    {
        base.Do(); // Note: TextParentUndoUnit will be created here by our callback CreateParentUndoUnitForSelf.

        var textContainer = _selection.Start.TextContainer;
        var anchorPosition =
            textContainer.CreatePointerAtOffset(_undoAnchorPositionOffset, _undoAnchorPositionDirection);
        var movingPosition =
            textContainer.CreatePointerAtOffset(_undoMovingPositionOffset, _undoMovingPositionDirection);

        _selection.Select(anchorPosition, movingPosition);

        _redoUnit.RecordRedoSelectionState();
    }


    protected override IParentUndoUnit CreateParentUndoUnitForSelf()
    {
        _redoUnit = CreateRedoUnit();
        return _redoUnit;
    }

    protected virtual TextParentUndoUnit CreateRedoUnit()
    {
        return new TextParentUndoUnit(this);
    }

    protected void MergeRedoSelectionState(TextParentUndoUnit undoUnit)
    {
        _redoAnchorPositionOffset = undoUnit._redoAnchorPositionOffset;
        _redoAnchorPositionDirection = undoUnit._redoAnchorPositionDirection;
        _redoMovingPositionOffset = undoUnit._redoMovingPositionOffset;
        _redoMovingPositionDirection = undoUnit._redoMovingPositionDirection;
    }


    internal void RecordRedoSelectionState()
    {
        RecordRedoSelectionState(_selection.AnchorPosition, _selection.MovingPosition);
    }

    internal void RecordRedoSelectionState(ITextPointer anchorPosition, ITextPointer movingPosition)
    {
        _redoAnchorPositionOffset = anchorPosition.Offset;
        _redoAnchorPositionDirection = anchorPosition.LogicalDirection;
        _redoMovingPositionOffset = movingPosition.Offset;
        _redoMovingPositionDirection = movingPosition.LogicalDirection;
    }

#if DEBUG
    // Debug-only unique identifier for this instance.
    private readonly int _debugId = _debugIdCounter++;

    // Debug-only id counter.
    private static int _debugIdCounter;
#endif
}