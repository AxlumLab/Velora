// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: A group of non-overlapping text highlights with a single owner.
//

namespace System.Windows.Documents;

internal abstract class HighlightLayer
{
    internal abstract Type OwnerType { get; }


    internal abstract object GetHighlightValue(StaticTextPointer textPosition, LogicalDirection direction);

    internal abstract bool IsContentHighlighted(StaticTextPointer textPosition, LogicalDirection direction);

    internal abstract StaticTextPointer GetNextChangePosition(StaticTextPointer textPosition,
        LogicalDirection direction);


    internal abstract event HighlightChangedEventHandler Changed;
}