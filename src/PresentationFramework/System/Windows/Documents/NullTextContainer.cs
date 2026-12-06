// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using MS.Internal;
using MS.Internal.Documents;

//
// Description:
//      NullTextContainer is an immutable empty TextContainer that contains 
//      single collapsed Start/End position. This is primarily used internally 
//      so parameter check is mostly replaced with debug assert.  
//

namespace System.Windows.Documents;

internal sealed class NullTextContainer : ITextContainer
{
    private readonly NullTextPointer _end;


    private readonly NullTextPointer _start;


    internal NullTextContainer()
    {
        _start = new NullTextPointer(this, LogicalDirection.Backward);
        _end = new NullTextPointer(this, LogicalDirection.Forward);
    }


    //
    // This is readonly Text OM. All modification methods returns false
    //

    void ITextContainer.BeginChange()
    {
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

    Highlights ITextContainer.Highlights =>
        //agurcan: The following line makes it hard to use debugger on FDS code so I'm commenting it out
        //Debug.Fail("Unexpected Highlights access on NullTextContainer!");
        null;

    DependencyObject ITextContainer.Parent => null;

    // Optional text selection, always null for this ITextContainer.
    ITextSelection ITextContainer.TextSelection
    {
        get => null;
        set => Invariant.Assert(false, "NullTextContainer is never associated with a TextEditor/TextSelection!");
    }

    // Optional undo manager, always null for this ITextContainer.
    UndoManager ITextContainer.UndoManager => null;

    ITextView ITextContainer.TextView
    {
        get => null;

        set => Debug.Fail("Unexpected call to NullTextContainer.set_TextView!");
    }

    // Count of symbols in this tree, equivalent to this.Start.GetOffsetToPosition(this.End),
    // but doesn't necessarily allocate anything.
    int ITextContainer.SymbolCount => 0;

    // Not implemented.
    int ITextContainer.IMECharCount
    {
        get
        {
            Invariant.Assert(false); // Should never be called.
            return 0;
        }
    }


    // 9/15/2004: these don't need to be "public",
    // they're part of the ITextContainer interface.  How do
    // we qualify them with the interface name?  ITextContainer.Changed
    // doesn't compile.
    public event EventHandler Changing
    {
        add { }
        remove { }
    }

    public event TextContainerChangeEventHandler Change
    {
        add { }
        remove { }
    }

    public event TextContainerChangedEventHandler Changed
    {
        add { }
        remove { }
    }
}