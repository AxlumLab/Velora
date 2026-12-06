// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using MS.Internal;

//
// Description:
//      FixedTextPointer is an implementation of TextPointer/TextNavigator
//      for Fixed Document. It is the base class for FixedTextPosition and
//      FixedTextPointer.
//

namespace System.Windows.Documents;

internal class FixedTextPointer : ContentPosition, ITextPointer
{
    private LogicalDirection _gravity;

    // True if Freeze has been called, in which case
    // this TextPointer is immutable and may not be repositioned.
    private bool _isFrozen;

    internal FixedTextPointer(bool mutable, LogicalDirection gravity, FlowPosition flow)
    {
        _isFrozen = !mutable;
        _gravity = gravity;
        FlowPosition = flow;
    }


    internal FlowPosition FlowPosition { get; private set; }

    internal FixedTextContainer FixedTextContainer => FlowPosition.TextContainer;

    internal LogicalDirection LogicalDirection
    {
        get => _gravity;

        set
        {
            ValidationHelper.VerifyDirection(value, "value");
            Debug.Assert(!_isFrozen, "Can't reposition a frozen pointer!");
            FlowPosition = FlowPosition.GetClingPosition(value);
            _gravity = value;
        }
    }

#if DEBUG
    internal uint DebugId { get; } = _debugIdCounter++;
#endif

    int ITextPointer.CompareTo(StaticTextPointer position)
    {
        return ((ITextPointer)this).CompareTo((ITextPointer)position.Handle0);
    }


    int ITextPointer.CompareTo(ITextPointer position)
    {
        return CompareTo(position);
    }

    int ITextPointer.GetOffsetToPosition(ITextPointer position)
    {
        var ftp = FixedTextContainer.VerifyPosition(position);

        return FlowPosition.GetDistance(ftp.FlowPosition);
    }

    TextPointerContext ITextPointer.GetPointerContext(LogicalDirection direction)
    {
        ValidationHelper.VerifyDirection(direction, "direction");
        return FlowPosition.GetPointerContext(direction);
    }

    int ITextPointer.GetTextRunLength(LogicalDirection direction)
    {
        ValidationHelper.VerifyDirection(direction, "direction");
        if (FlowPosition.GetPointerContext(direction) != TextPointerContext.Text) return 0;
        return FlowPosition.GetTextRunLength(direction);
    }

    // <see cref="System.Windows.Documents.ITextPointer.GetTextInRun"/>
    string ITextPointer.GetTextInRun(LogicalDirection direction)
    {
        return TextPointerBase.GetTextInRun(this, direction);
    }

    int ITextPointer.GetTextInRun(LogicalDirection direction, char[] textBuffer, int startIndex, int count)
    {
        ValidationHelper.VerifyDirection(direction, "direction");
        ArgumentNullException.ThrowIfNull(textBuffer);
        if (count < 0) throw new ArgumentException(SR.Format(SR.NegativeValue, "count"));

        if (FlowPosition.GetPointerContext(direction) != TextPointerContext.Text) return 0;
        return FlowPosition.GetTextInRun(direction, count, textBuffer, startIndex);
    }

    object ITextPointer.GetAdjacentElement(LogicalDirection direction)
    {
        ValidationHelper.VerifyDirection(direction, "direction");
        var tpc = FlowPosition.GetPointerContext(direction);
        if (tpc is not (TextPointerContext.EmbeddedElement or TextPointerContext.ElementStart
            or TextPointerContext.ElementEnd)) return null;
        return FlowPosition.GetAdjacentElement(direction);
    }

    Type ITextPointer.GetElementType(LogicalDirection direction)
    {
        ValidationHelper.VerifyDirection(direction, "direction");

        var tt = FlowPosition.GetPointerContext(direction);

        if (tt is TextPointerContext.ElementStart or TextPointerContext.ElementEnd)
        {
            var e = FlowPosition.GetElement(direction);
            return e.IsTextElement ? e.Type : null;
        }

        return null;
    }

    bool ITextPointer.HasEqualScope(ITextPointer position)
    {
        var ftp = FixedTextContainer.VerifyPosition(position);

        var thisFE = FlowPosition.GetScopingElement();
        var thatFE = ftp.FlowPosition.GetScopingElement();
        // We retun true even if both scoping elements are the
        // container element.
        return thisFE == thatFE;
    }

    object ITextPointer.GetValue(DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);

        var e = FlowPosition.GetScopingElement();
        return e.GetValue(property);
    }

    object ITextPointer.ReadLocalValue(DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);

        var e = FlowPosition.GetScopingElement();
        if (!e.IsTextElement) throw new InvalidOperationException(SR.NoElementObject);

        return e.ReadLocalValue(property);
    }

    LocalValueEnumerator ITextPointer.GetLocalValueEnumerator()
    {
        var e = FlowPosition.GetScopingElement();

        if (!e.IsTextElement) return new DependencyObject().GetLocalValueEnumerator();

        return e.GetLocalValueEnumerator();
    }

    ITextPointer ITextPointer.CreatePointer()
    {
        return ((ITextPointer)this).CreatePointer(0, ((ITextPointer)this).LogicalDirection);
    }

    // Unoptimized CreateStaticPointer implementation.
    // Creates a simple wrapper for an ITextPointer instance.
    StaticTextPointer ITextPointer.CreateStaticPointer()
    {
        return new StaticTextPointer(((ITextPointer)this).TextContainer, ((ITextPointer)this).CreatePointer());
    }

    ITextPointer ITextPointer.CreatePointer(int distance)
    {
        return ((ITextPointer)this).CreatePointer(distance, ((ITextPointer)this).LogicalDirection);
    }

    ITextPointer ITextPointer.CreatePointer(LogicalDirection gravity)
    {
        return ((ITextPointer)this).CreatePointer(0, gravity);
    }

    ITextPointer ITextPointer.CreatePointer(int distance, LogicalDirection gravity)
    {
        ValidationHelper.VerifyDirection(gravity, "gravity");

        var fp = (FlowPosition)FlowPosition.Clone();
        if (!fp.Move(distance)) throw new ArgumentException(SR.BadDistance, nameof(distance));

        return new FixedTextPointer(true, gravity, fp);
    }

    void ITextPointer.Freeze()
    {
        _isFrozen = true;
    }

    ITextPointer ITextPointer.GetFrozenPointer(LogicalDirection logicalDirection)
    {
        return TextPointerBase.GetFrozenPointer(this, logicalDirection);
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


    void ITextPointer.SetLogicalDirection(LogicalDirection direction)
    {
        LogicalDirection = direction;
    }


    bool ITextPointer.MoveToNextContextPosition(LogicalDirection direction)
    {
        Debug.Assert(!_isFrozen, "Can't reposition a frozen pointer!");

        ValidationHelper.VerifyDirection(direction, "direction");
        Debug.Assert(!_isFrozen, "Can't reposition a frozen pointer!");

        return FlowPosition.Move(direction);
    }


    int ITextPointer.MoveByOffset(int offset)
    {
        if (_isFrozen) throw new InvalidOperationException(SR.TextPositionIsFrozen);

        if (!FlowPosition.Move(offset)) throw new ArgumentException(SR.BadDistance, nameof(offset));

        return offset;
    }

    void ITextPointer.MoveToPosition(ITextPointer position)
    {
        var ftp = FixedTextContainer.VerifyPosition(position);

        Debug.Assert(!_isFrozen, "Can't reposition a frozen pointer!");

        FlowPosition.MoveTo(ftp.FlowPosition);
    }

    void ITextPointer.MoveToElementEdge(ElementEdge edge)
    {
        ValidationHelper.VerifyElementEdge(edge, "edge");
        Debug.Assert(!_isFrozen, "Can't reposition a frozen pointer!");

        var e = FlowPosition.GetScopingElement();
        if (!e.IsTextElement) throw new InvalidOperationException(SR.NoElementObject);

        switch (edge)
        {
            case ElementEdge.BeforeStart:
                FlowPosition = (FlowPosition)e.Start.FlowPosition.Clone();
                FlowPosition.Move(-1);
                break;

            case ElementEdge.AfterStart:
                FlowPosition = (FlowPosition)e.Start.FlowPosition.Clone();
                break;

            case ElementEdge.BeforeEnd:
                FlowPosition = (FlowPosition)e.End.FlowPosition.Clone();
                break;

            case ElementEdge.AfterEnd:
                FlowPosition = (FlowPosition)e.End.FlowPosition.Clone();
                FlowPosition.Move(1);
                break;
        }
    }

    int ITextPointer.MoveToLineBoundary(int count)
    {
        return TextPointerBase.MoveToLineBoundary(this, ((ITextPointer)this).TextContainer.TextView, count, true);
    }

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

    //
    // TextContainer modification methods. Disabled by design.
    //
    // This is readonly Text OM. All modification methods returns false
    //

    void ITextPointer.InsertTextInRun(string textData)
    {
        ArgumentNullException.ThrowIfNull(textData);

        throw new InvalidOperationException(SR.FixedDocumentReadonly);
    }

    void ITextPointer.DeleteContentToPosition(ITextPointer limit)
    {
        throw new InvalidOperationException(SR.FixedDocumentReadonly);
    }

    bool ITextPointer.ValidateLayout()
    {
        return TextPointerBase.ValidateLayout(this, ((ITextPointer)this).TextContainer.TextView);
    }


    Type ITextPointer.ParentType
    {
        get
        {
            var e = FlowPosition.GetScopingElement();
            return e.IsTextElement ? e.Type : ((ITextContainer)FlowPosition.TextContainer).Parent.GetType();
        }
    }

    ITextContainer ITextPointer.TextContainer => FixedTextContainer;

    bool ITextPointer.HasValidLayout =>
        ((ITextPointer)this).TextContainer.TextView != null &&
        ((ITextPointer)this).TextContainer.TextView.IsValid &&
        ((ITextPointer)this).TextContainer.TextView.Contains(this);

    bool ITextPointer.IsAtCaretUnitBoundary
    {
        get
        {
            Invariant.Assert(((ITextPointer)this).HasValidLayout);
            var textView = ((ITextPointer)this).TextContainer.TextView;
            var isAtCaretUnitBoundary = textView.IsAtCaretUnitBoundary(this);

            if (!isAtCaretUnitBoundary && LogicalDirection == LogicalDirection.Backward)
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

    LogicalDirection ITextPointer.LogicalDirection => LogicalDirection;

    bool ITextPointer.IsAtInsertionPosition => TextPointerBase.IsAtInsertionPosition(this);

    bool ITextPointer.IsFrozen => _isFrozen;

    int ITextPointer.Offset => TextPointerBase.GetOffset(this);

    int ITextPointer.CharOffset => throw new NotImplementedException();


#if DEBUG
    public override string ToString()
    {
        return $"FTP{DebugId} {(_isFrozen ? "NV " : "PO ")}{FlowPosition} {_gravity}";
    }
#endif // DEBUG

    internal int CompareTo(ITextPointer position)
    {
        var ftp = FixedTextContainer.VerifyPosition(position);

        return FlowPosition.CompareTo(ftp.FlowPosition);
    }

#if DEBUG
    private static uint _debugIdCounter;
#endif
}