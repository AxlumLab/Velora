// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: The arguments sent when a Change event is fired in a TextContainer.
//

namespace System.Windows.Documents;

internal class TextContainerChangeEventArgs : EventArgs
{
    // Number of chars covered by this segment.

    // Number of symbols covered by this segment.

    // Type of change.


    // Position of the segment start, expressed as an ITextPointer.


    internal TextContainerChangeEventArgs(ITextPointer textPosition, int count, int charCount,
        TextChangeType textChange) :
        this(textPosition, count, charCount, textChange, null, false)
    {
    }

    internal TextContainerChangeEventArgs(ITextPointer textPosition, int count, int charCount,
        TextChangeType textChange, DependencyProperty property, bool affectsRenderOnly)
    {
        ITextPosition = textPosition.GetFrozenPointer(LogicalDirection.Forward);
        Count = count;
        IMECharCount = charCount;
        TextChange = textChange;
        Property = property;
        AffectsRenderOnly = affectsRenderOnly;
    }


    // Position of the segment start, expressed as an ITextPointer.
    internal ITextPointer ITextPosition { get; }

    // Number of chars covered by this segment.
    internal int IMECharCount { get; }

    internal bool AffectsRenderOnly { get; }

    internal int Count { get; }

    internal TextChangeType TextChange { get; }

    internal DependencyProperty Property { get; }
}