// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using MS.Internal;

//
// Description: Optimized minimal version of TextPointer that gets stored on the stack.
//

namespace System.Windows.Documents;

internal struct StaticTextPointer
{
    internal StaticTextPointer(ITextContainer textContainer, object handle0) : this(textContainer, handle0, 0)
    {
    }

    internal StaticTextPointer(ITextContainer textContainer, object handle0, int handle1)
    {
        TextContainer = textContainer;
        _generation = textContainer != null ? textContainer.Generation : 0;
        Handle0 = handle0;
        Handle1 = handle1;
    }


    internal ITextPointer CreateDynamicTextPointer(LogicalDirection direction)
    {
        AssertGeneration();

        return TextContainer.CreateDynamicTextPointer(this, direction);
    }

    internal TextPointerContext GetPointerContext(LogicalDirection direction)
    {
        AssertGeneration();

        return TextContainer.GetPointerContext(this, direction);
    }

    internal int GetOffsetToPosition(StaticTextPointer position)
    {
        AssertGeneration();

        return TextContainer.GetOffsetToPosition(this, position);
    }

    internal int GetTextInRun(LogicalDirection direction, char[] textBuffer, int startIndex, int count)
    {
        AssertGeneration();

        return TextContainer.GetTextInRun(this, direction, textBuffer, startIndex, count);
    }

    internal object GetAdjacentElement(LogicalDirection direction)
    {
        AssertGeneration();

        return TextContainer.GetAdjacentElement(this, direction);
    }

    internal StaticTextPointer CreatePointer(int offset)
    {
        AssertGeneration();

        return TextContainer.CreatePointer(this, offset);
    }

    internal StaticTextPointer GetNextContextPosition(LogicalDirection direction)
    {
        AssertGeneration();

        return TextContainer.GetNextContextPosition(this, direction);
    }

    internal int CompareTo(StaticTextPointer position)
    {
        AssertGeneration();

        return TextContainer.CompareTo(this, position);
    }

    internal int CompareTo(ITextPointer position)
    {
        AssertGeneration();

        return TextContainer.CompareTo(this, position);
    }

    internal object GetValue(DependencyProperty formattingProperty)
    {
        AssertGeneration();

        return TextContainer.GetValue(this, formattingProperty);
    }

    internal static StaticTextPointer Min(StaticTextPointer position1, StaticTextPointer position2)
    {
        position2.AssertGeneration();

        return position1.CompareTo(position2) <= 0 ? position1 : position2;
    }

    internal static StaticTextPointer Max(StaticTextPointer position1, StaticTextPointer position2)
    {
        position2.AssertGeneration();

        return position1.CompareTo(position2) >= 0 ? position1 : position2;
    }

    // Asserts this StaticTextPointer is synchronized to the current tree generation.
    internal void AssertGeneration()
    {
        if (TextContainer != null)
            Invariant.Assert(_generation == TextContainer.Generation,
                "StaticTextPointer not synchronized to tree generation!");
    }


    internal ITextContainer TextContainer { get; }

    internal DependencyObject Parent => TextContainer.GetParent(this);

    internal bool IsNull => TextContainer == null;

    internal object Handle0 { get; }

    internal int Handle1 { get; }


    internal static StaticTextPointer Null = new(null, null, 0);


    private readonly uint _generation;
}