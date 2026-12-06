// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using MS.Internal;

//
// Description:
//      TextNavigator implementation for NullTextContainer
//      This is primarily used by internal code.
//

namespace System.Windows.Documents;

internal sealed class NullTextPointer : ITextPointer
{
    private readonly NullTextContainer _container;


    private LogicalDirection _gravity;

    // True if Freeze has been called, in which case
    // this TextPointer is immutable and may not be repositioned.
    private bool _isFrozen;

    // Ctor always set mutable flag to false
    internal NullTextPointer(NullTextContainer container, LogicalDirection gravity)
    {
        _container = container;
        _gravity = gravity;
    }

    int ITextPointer.CompareTo(ITextPointer position)
    {
        Debug.Assert(position is NullTextPointer or NullTextPointer);
        // There is single position in the container.
        return 0;
    }

    int ITextPointer.CompareTo(StaticTextPointer position)
    {
        // There is single position in the container.
        return 0;
    }

    int ITextPointer.GetOffsetToPosition(ITextPointer position)
    {
        Debug.Assert(position is NullTextPointer or NullTextPointer);
        // There is single position in the container.
        return 0;
    }

    TextPointerContext ITextPointer.GetPointerContext(LogicalDirection direction)
    {
        // There is no content for this container
        return TextPointerContext.None;
    }

    int ITextPointer.GetTextRunLength(LogicalDirection direction)
    {
        // There is no content in this container
        return 0;
    }

    string ITextPointer.GetTextInRun(LogicalDirection direction)
    {
        return TextPointerBase.GetTextInRun(this, direction);
    }

    int ITextPointer.GetTextInRun(LogicalDirection direction, char[] textBuffer, int startIndex, int count)
    {
        // There is no content in this container.
        return 0;
    }

    object ITextPointer.GetAdjacentElement(LogicalDirection direction)
    {
        // There is no content in this container.
        return null;
    }

    Type ITextPointer.GetElementType(LogicalDirection direction)
    {
        // There is no content in this container.
        return null;
    }

    bool ITextPointer.HasEqualScope(ITextPointer position)
    {
        return true;
    }

    object ITextPointer.GetValue(DependencyProperty property)
    {
        return property.DefaultMetadata.DefaultValue;
    }

    object ITextPointer.ReadLocalValue(DependencyProperty property)
    {
        return DependencyProperty.UnsetValue;
    }

    LocalValueEnumerator ITextPointer.GetLocalValueEnumerator()
    {
        return new DependencyObject().GetLocalValueEnumerator();
    }

    ITextPointer ITextPointer.CreatePointer()
    {
        return ((ITextPointer)this).CreatePointer(0, _gravity);
    }

    // Unoptimized CreateStaticPointer implementation.
    // Creates a simple wrapper for an ITextPointer instance.
    StaticTextPointer ITextPointer.CreateStaticPointer()
    {
        return new StaticTextPointer(((ITextPointer)this).TextContainer, ((ITextPointer)this).CreatePointer());
    }

    ITextPointer ITextPointer.CreatePointer(int distance)
    {
        return ((ITextPointer)this).CreatePointer(distance, _gravity);
    }

    ITextPointer ITextPointer.CreatePointer(LogicalDirection gravity)
    {
        return ((ITextPointer)this).CreatePointer(0, gravity);
    }

    ITextPointer ITextPointer.CreatePointer(int distance, LogicalDirection gravity)
    {
        // There is no content in this container
        Debug.Assert(distance == 0);
        return new NullTextPointer(_container, gravity);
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


    void ITextPointer.SetLogicalDirection(LogicalDirection direction)
    {
        ValidationHelper.VerifyDirection(direction, "gravity");
        Debug.Assert(!_isFrozen, "Can't reposition a frozen pointer!");

        _gravity = direction;
    }

    bool ITextPointer.MoveToNextContextPosition(LogicalDirection direction)
    {
        Debug.Assert(!_isFrozen, "Can't reposition a frozen pointer!");

        // Nowhere to move in an empty container
        return false;
    }


    int ITextPointer.MoveByOffset(int distance)
    {
        Debug.Assert(!_isFrozen, "Can't reposition a frozen pointer!");

        Debug.Assert(distance == 0, "Single possible position in this empty container");

        return 0;
    }

    void ITextPointer.MoveToPosition(ITextPointer position)
    {
        Debug.Assert(!_isFrozen, "Can't reposition a frozen pointer!");

        // There is single possible position in this empty container.
    }

    void ITextPointer.MoveToElementEdge(ElementEdge edge)
    {
        Debug.Assert(!_isFrozen, "Can't reposition a frozen pointer!");

        Debug.Fail("No scoping element!");
    }

    int ITextPointer.MoveToLineBoundary(int count)
    {
        Debug.Fail("NullTextPointer does not expect layout dependent method calls!");
        return 0;
    }

    Rect ITextPointer.GetCharacterRect(LogicalDirection direction)
    {
        Debug.Fail("NullTextPointer does not expect layout dependent method calls!");
        return new Rect();
    }

    bool ITextPointer.MoveToInsertionPosition(LogicalDirection direction)
    {
        return TextPointerBase.MoveToInsertionPosition(this, direction);
    }

    bool ITextPointer.MoveToNextInsertionPosition(LogicalDirection direction)
    {
        return TextPointerBase.MoveToNextInsertionPosition(this, direction);
    }

    void ITextPointer.InsertTextInRun(string textData)
    {
        Debug.Assert(false); // must never call this
    }

    void ITextPointer.DeleteContentToPosition(ITextPointer limit)
    {
        Debug.Assert(false); // must never call this
    }

    ITextPointer ITextPointer.GetNextContextPosition(LogicalDirection direction)
    {
        var pointer = ((ITextPointer)this).CreatePointer();
        if (pointer.MoveToNextContextPosition(direction))
            pointer.Freeze();
        else
            pointer = null;
        return pointer;
    }

    ITextPointer ITextPointer.GetInsertionPosition(LogicalDirection direction)
    {
        var pointer = ((ITextPointer)this).CreatePointer();
        pointer.MoveToInsertionPosition(direction);
        pointer.Freeze();
        return pointer;
    }

    ITextPointer ITextPointer.GetFormatNormalizedPosition(LogicalDirection direction)
    {
        var pointer = ((ITextPointer)this).CreatePointer();
        TextPointerBase.MoveToFormatNormalizedPosition(pointer, direction);
        pointer.Freeze();
        return pointer;
    }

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
        return false;
    }


    Type ITextPointer.ParentType =>
        // There is no content in this container.
        // We want to behave consistently with FixedTextPointer so we know
        // we're at the root when the parent is a FixedDocument
        typeof(FixedDocument);

    ITextContainer ITextPointer.TextContainer => _container;

    bool ITextPointer.HasValidLayout =>
        // NullTextContainer's never have a layout.
        false;

    bool ITextPointer.IsAtCaretUnitBoundary
    {
        get
        {
            Invariant.Assert(false, "NullTextPointer never has valid layout!");
            return false;
        }
    }

    LogicalDirection ITextPointer.LogicalDirection => _gravity;

    bool ITextPointer.IsAtInsertionPosition => TextPointerBase.IsAtInsertionPosition(this);

    bool ITextPointer.IsFrozen => _isFrozen;

    int ITextPointer.Offset => 0;

    int ITextPointer.CharOffset => throw new NotImplementedException();
}