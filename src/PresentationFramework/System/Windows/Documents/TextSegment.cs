// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using MS.Internal;

//
// Description: A pair of TextPositions used to denote a run of TextContainer content.
//

namespace System.Windows.Documents;

// make this public when we finish the work for
// grouping TextEditor/TextContainer change events.
internal struct TextSegment
{
    internal TextSegment(ITextPointer startPosition, ITextPointer endPosition) :
        this(startPosition, endPosition, false)
    {
    }

    internal TextSegment(ITextPointer startPosition, ITextPointer endPosition, bool preserveLogicalDirection)
    {
        ValidationHelper.VerifyPositionPair(startPosition, endPosition);

        if (startPosition.CompareTo(endPosition) == 0)
        {
            // To preserve segment emptiness
            // we use the same instance of a pointer
            // for both segment ends.
            Start = startPosition.GetFrozenPointer(startPosition.LogicalDirection);
            End = Start;
        }
        else
        {
            Invariant.Assert(startPosition.CompareTo(endPosition) < 0);
            Start = startPosition.GetFrozenPointer(preserveLogicalDirection
                ? startPosition.LogicalDirection
                : LogicalDirection.Backward);
            End = endPosition.GetFrozenPointer(preserveLogicalDirection
                ? endPosition.LogicalDirection
                : LogicalDirection.Forward);
        }
    }


    // need to accound for position.LogicalDirection.
    internal bool Contains(ITextPointer position)
    {
        return !IsNull && Start.CompareTo(position) <= 0 && position.CompareTo(End) <= 0;
    }


    internal ITextPointer Start { get; }

    internal ITextPointer End { get; }

    internal bool IsNull => Start == null || End == null;


    internal static readonly TextSegment Null = new();


    // Position preceeding the TextSegment's content.

    // Position following the TextSegment's content.
}