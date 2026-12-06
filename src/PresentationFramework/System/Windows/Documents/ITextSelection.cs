// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: 
//      A part of TextOM abstraction layer.
//      Contains an extension of ITextRange. 
//

namespace System.Windows.Documents;

internal interface ITextSelection : ITextRange
{
    TextEditor TextEditor { get; }

    ITextView TextView { get; }

    // True if the current seleciton is for interim character.
    // Korean Interim character is now invisilbe selection (no highlight) and the controls needs to 
    // have the block caret to indicate the interim character.
    // This should be updated by TextStore.
    bool IsInterimSelection { get; }

    ITextPointer AnchorPosition { get; }

    ITextPointer MovingPosition { get; }

    // Caret associated with this TextSelection.
    CaretElement CaretElement { get; }

    // Returns true iff there are no additional insertion positions are either
    // end of the selection.
    bool CoversEntireContent { get; }


    //......................................................
    //
    //  Extending via movingEnd movements
    //
    //......................................................

    void SetCaretToPosition(ITextPointer caretPosition, LogicalDirection direction, bool allowStopAtLineEnd,
        bool allowStopNearSpace);

    void ExtendToPosition(ITextPointer textPosition);

    bool ExtendToNextInsertionPosition(LogicalDirection direction);

    // Returns true if the text matching a pixel position falls within
    // the selection.
    bool Contains(Point point);

    //......................................................
    //
    //  Interaction with Selection host
    //
    //......................................................

    // This section must go away when TextEditor merged with TextSelection)

    // Called by TextEditor.OnDetach, when the behavior is shut down.
    void OnDetach();

    // Called by Got/LostKeyboardFocus and LostFocusedElement handlers
    void UpdateCaretAndHighlight();

    // ITextView.Updated event listener.
    // Called by the TextEditor.
    void OnTextViewUpdated();

    // Perform any cleanup necessary when removing the current UiScope
    // from the visual tree (eg, during a template change).
    void DetachFromVisualTree();

    void RefreshCaret();

    void OnInterimSelectionChanged(bool interimSelection);

    //......................................................
    //
    //  Selection Heuristics
    //
    //......................................................

    // Moves the selection to the mouse cursor position.
    // Extends the active end if extend == true, otherwise the selection
    // is collapsed to a caret.
    void SetSelectionByMouse(ITextPointer cursorPosition, Point cursorMousePoint);

    // Extends the selection to the mouse cursor position.
    void ExtendSelectionByMouse(ITextPointer cursorPosition, bool forceWordSelection, bool forceParagraphSelection);

    //......................................................
    //
    //  Table Selection
    //
    //......................................................

    bool ExtendToNextTableRow(LogicalDirection direction);

    // Called after a caret navigation, to signal that the next caret
    // scroll-into-view should include hueristics to include following
    // text.
    void OnCaretNavigation();

    // Forces a synchronous layout validation, up to the selection moving position.
    void ValidateLayout();
}