// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Undo unit for TextContainer.InsertElement calls.
//

using MS.Internal;

namespace System.Windows.Documents;

// Undo unit for TextContainer.InsertElement calls.
internal class TextTreeInsertElementUndoUnit : TextTreeUndoUnit
{
    // If true, this unit tracks a TextElement and its scoped content.
    // Otherwise, this unit only tracks the TextElement.
    private readonly bool _deep;


    // Creates a new undo unit instance.
    // symbolOffset should be just before the start edge of the TextElement to remove.
    // If deep is true, this unit will undo not only the scoping element
    // insert, but also all content scoped by the element.
    internal TextTreeInsertElementUndoUnit(TextContainer tree, int symbolOffset, bool deep) : base(tree, symbolOffset)
    {
        _deep = deep;
    }


    // Called by the undo manager.  Restores tree state to its condition
    // when the unit was created.  Assumes the tree state matches conditions
    // just after the unit was created.
    public override void DoCore()
    {
        TextPointer start;
        TextPointer end;
        TextElement element;

        VerifyTreeContentHashCode();

        start = new TextPointer(TextContainer, SymbolOffset, LogicalDirection.Forward);

        Invariant.Assert(start.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.ElementStart,
            "TextTree undo unit out of sync with TextTree.");

        element = start.GetAdjacentElementFromOuterPosition(LogicalDirection.Forward);

        if (_deep)
        {
            // Extract the element and its content.
            end = new TextPointer(TextContainer, element.TextElementNode, ElementEdge.AfterEnd);
            TextContainer.DeleteContentInternal(start, end);
        }
        else
        {
            // Just extract the element, not its content.
            TextContainer.ExtractElementInternal(element);
        }
    }
}