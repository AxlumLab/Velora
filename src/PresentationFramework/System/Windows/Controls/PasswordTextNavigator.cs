// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Documents;

//
// Description: An override class representing a movable
//              position within a PasswordTextContainer.
//

namespace System.Windows.Controls;

// TextNavigator implementation for the PasswordTextContainer.
internal sealed class PasswordTextPointer : ITextPointer
{
    // The PasswordTextContainer associated with this PasswordTextPointer.

    // This position's gravity.

    // True if Freeze has been called, in which case
    // this TextPointer is immutable and may not be repositioned.
    private bool _isFrozen;

    // The offset, in symbols, of this PasswordTextPointer.
    // NB: do not modify this value directly unless you have first removed
    // the positoin from PasswordTextContainer's _positionList with
    // PasswordTextContainter.RemovePosition!  Failure to do so will break
    // the list's sort order.


    // Creates a new PasswordTextPointer instance.
    internal PasswordTextPointer(PasswordTextContainer container, LogicalDirection gravity, int offset)
    {
        Debug.Assert(offset >= 0 && offset <= container.SymbolCount, "Bad PasswordTextPointer offset!");

        Container = container;
        LogicalDirection = gravity;
        Offset = offset;

        container.AddPosition(this);
    }

    // The PasswordTextContainer associated with this PasswordTextPointer.
    internal PasswordTextContainer Container { get; }

    // setter removed (unused internal API).  If needed, recall from history.
    // This PasswordTextPointer's gravity.
    internal LogicalDirection LogicalDirection { get; private set; }

    // setter removed (unused internal API).  If needed, recall from history.
    // The offset, in symbols, of this PasswordTextPointer.
    // NB: do not modify this value directly unless you have first removed
    // the positoin from PasswordTextContainer's _positionList with
    // PasswordTextContainter.RemovePosition!  Failure to do so will break
    // the list's sort order.
    internal int Offset { get; set; }

#if DEBUG
    // Unique debug-only identifier for this instance.
    internal int DebugId { get; } = _debugIdCounter++;
#endif // DEBUG


    void ITextPointer.SetLogicalDirection(LogicalDirection direction)
    {
        Debug.Assert(!_isFrozen, "Can't reposition a frozen pointer!");

        if (direction != LogicalDirection)
        {
            // We need to remove the position from the container since we're
            // going to change its gravity, which changes its internal sort order.
            Container.RemovePosition(this);

            LogicalDirection = direction;

            // Now start tracking the position again, at it's new sort order.
            Container.AddPosition(this);
        }
    }

    int ITextPointer.CompareTo(ITextPointer position)
    {
        int offset;
        int result;

        offset = ((PasswordTextPointer)position).Offset;

        if (Offset < offset)
            result = -1;
        else if (Offset > offset)
            result = +1;
        else
            result = 0;

        return result;
    }

    int ITextPointer.CompareTo(StaticTextPointer position)
    {
        return ((ITextPointer)this).CompareTo((ITextPointer)position.Handle0);
    }

    int ITextPointer.GetOffsetToPosition(ITextPointer position)
    {
        return ((PasswordTextPointer)position).Offset - Offset;
    }

    TextPointerContext ITextPointer.GetPointerContext(LogicalDirection direction)
    {
        TextPointerContext symbolType;

        if ((direction == LogicalDirection.Backward && Offset == 0) ||
            (direction == LogicalDirection.Forward && Offset == Container.SymbolCount))
            symbolType = TextPointerContext.None;
        else
            symbolType = TextPointerContext.Text;

        return symbolType;
    }

    int ITextPointer.GetTextRunLength(LogicalDirection direction)
    {
        int length;

        if (direction == LogicalDirection.Forward)
            length = Container.SymbolCount - Offset;
        else
            length = Offset;

        return length;
    }

    // <see cref="System.Windows.Documents.ITextPointer.GetText"/>
    string ITextPointer.GetTextInRun(LogicalDirection direction)
    {
        return TextPointerBase.GetTextInRun(this, direction);
    }

    int ITextPointer.GetTextInRun(LogicalDirection direction, char[] textBuffer, int startIndex, int count)
    {
        int finalCount;
        int i;

        // Truncate based on document size.
        if (direction == LogicalDirection.Forward)
            finalCount = Math.Min(count, Container.SymbolCount - Offset);
        else
            finalCount = Math.Min(count, Offset);

        // Substitute a placeholder char for the real password text.
        var passwordChar = Container.PasswordChar;
        for (i = 0; i < finalCount; i++) textBuffer[startIndex + i] = passwordChar;

        return finalCount;
    }

    object ITextPointer.GetAdjacentElement(LogicalDirection direction)
    {
        return null;
    }

    Type ITextPointer.GetElementType(LogicalDirection direction)
    {
        return null;
    }

    bool ITextPointer.HasEqualScope(ITextPointer position)
    {
        return true;
    }

    object ITextPointer.GetValue(DependencyProperty formattingProperty)
    {
        return Container.PasswordBox.GetValue(formattingProperty);
    }

    object ITextPointer.ReadLocalValue(DependencyProperty formattingProperty)
    {
        // This method should never be called because we never have a scoping element.
        Debug.Assert(false);
        return DependencyProperty.UnsetValue;
    }

    LocalValueEnumerator ITextPointer.GetLocalValueEnumerator()
    {
        return new DependencyObject().GetLocalValueEnumerator();
    }

    ITextPointer ITextPointer.CreatePointer()
    {
        return new PasswordTextPointer(Container, LogicalDirection, Offset);
    }

    // Unoptimized CreateStaticPointer implementation.
    // Creates a simple wrapper for an ITextPointer instance.
    StaticTextPointer ITextPointer.CreateStaticPointer()
    {
        return new StaticTextPointer(((ITextPointer)this).TextContainer, ((ITextPointer)this).CreatePointer());
    }

    ITextPointer ITextPointer.CreatePointer(int distance)
    {
        return new PasswordTextPointer(Container, LogicalDirection, Offset + distance);
    }

    ITextPointer ITextPointer.CreatePointer(LogicalDirection gravity)
    {
        return new PasswordTextPointer(Container, gravity, Offset);
    }

    ITextPointer ITextPointer.CreatePointer(int distance, LogicalDirection gravity)
    {
        return new PasswordTextPointer(Container, gravity, Offset + distance);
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
        Container.InsertText(this, textData);
    }

    void ITextPointer.DeleteContentToPosition(ITextPointer limit)
    {
        Container.DeleteContent(this, limit);
    }

    bool ITextPointer.MoveToNextContextPosition(LogicalDirection direction)
    {
        int offset;

        Debug.Assert(!_isFrozen, "Can't reposition a frozen pointer!");

        if (direction == LogicalDirection.Backward)
        {
            if (Offset == 0) return false;
            offset = 0;
        }
        else
        {
            if (Offset == Container.SymbolCount) return false;
            offset = Container.SymbolCount;
        }

        Container.RemovePosition(this);

        Offset = offset;

        Container.AddPosition(this);

        return true;
    }

    int ITextPointer.MoveByOffset(int distance)
    {
        int offset;

        Debug.Assert(!_isFrozen, "Can't reposition a frozen pointer!");

        offset = Offset + distance;

        if (offset < 0 || offset > Container.SymbolCount) Debug.Fail("Bad distance!");

        Container.RemovePosition(this);

        Offset = offset;

        Container.AddPosition(this);

        return distance;
    }

    void ITextPointer.MoveToPosition(ITextPointer position)
    {
        Debug.Assert(!_isFrozen, "Can't reposition a frozen pointer!");

        Container.RemovePosition(this);

        Offset = ((PasswordTextPointer)position).Offset;

        Container.AddPosition(this);
    }

    void ITextPointer.MoveToElementEdge(ElementEdge edge)
    {
        Debug.Assert(!_isFrozen, "Can't reposition a frozen pointer!");
        Debug.Fail("No scoping element!");
    }

    // <see cref="TextPointer.MoveToLineBoundary"/>
    int ITextPointer.MoveToLineBoundary(int count)
    {
        return TextPointerBase.MoveToLineBoundary(this, Container.TextView, count);
    }

    // <see cref="TextPointer.GetCharacterRect"/>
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

    bool ITextPointer.ValidateLayout()
    {
        return TextPointerBase.ValidateLayout(this, Container.TextView);
    }


    // <see cref="System.Windows.Documents.ITextPointer.ParentType"/>
    Type ITextPointer.ParentType => null;

    // The PasswordTextContainer associated with this PasswordTextPointer.
    ITextContainer ITextPointer.TextContainer => Container;

    // <see cref="TextPointer.HasValidLayout"/>
    bool ITextPointer.HasValidLayout =>
        Container.TextView != null && Container.TextView.IsValid && Container.TextView.Contains(this);

    // <see cref="ITextPointer.IsAtCaretUnitBoundary"/>
    bool ITextPointer.IsAtCaretUnitBoundary =>
        // Because the PasswordTextContainer only ever contains PasswordChars
        // (as far as the renderer is concerned) all positions are caret
        // unit boundaries.
        true;

    LogicalDirection ITextPointer.LogicalDirection => LogicalDirection;

    bool ITextPointer.IsAtInsertionPosition => TextPointerBase.IsAtInsertionPosition(this);

    // <see cref="TextPointer.IsFrozen"/>
    bool ITextPointer.IsFrozen => _isFrozen;

    // <see cref="ITextPointer.Offset"/>
    int ITextPointer.Offset => TextPointerBase.GetOffset(this);

    // Offset in unicode chars within the document.
    int ITextPointer.CharOffset => Offset;

#if DEBUG
    private static int _debugIdCounter;

    // Unique debug-only identifier for this instance.
#endif
}