// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Rtf format stack.
//

using System.Collections;
using MS.Internal;

// Invariant

namespace System.Windows.Documents;

internal class RtfFormatStack : ArrayList
{
    internal RtfFormatStack() : base(20)
    {
    }


    internal void Push()
    {
        var previousFormatState = Top();
        FormatState formatState;

        formatState = previousFormatState != null ? new FormatState(previousFormatState) : new FormatState();

        Add(formatState);
    }

    internal void Pop()
    {
        Invariant.Assert(Count != 0);

        if (Count > 0) RemoveAt(Count - 1);
    }

    internal FormatState Top()
    {
        return Count > 0 ? EntryAt(Count - 1) : null;
    }

    internal FormatState PrevTop(int fromTop)
    {
        var index = Count - 1 - fromTop;

        if (index < 0 || index >= Count) return null;

        return EntryAt(index);
    }

    internal FormatState EntryAt(int index)
    {
        return (FormatState)this[index];
    }
}