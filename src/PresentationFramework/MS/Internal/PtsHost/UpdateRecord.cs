// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: Contains information about current state of upate process 
//              in the current container paragraph. 
//


using MS.Internal.PtsHost.UnsafeNativeMethods;

namespace MS.Internal.PtsHost;

internal sealed class UpdateRecord
{
    internal PTS.FSKCHANGE ChangeType;

    internal DirtyTextRange Dtr;

    internal BaseParagraph FirstPara;

    internal bool InProcessing;

    internal UpdateRecord Next;

    internal BaseParagraph SyncPara;

    internal UpdateRecord()
    {
        Dtr = new DirtyTextRange(0, 0, 0);
        FirstPara = SyncPara = null;
        ChangeType = PTS.FSKCHANGE.fskchNone;
        Next = null;
        InProcessing = false;
    }

    internal void MergeWithNext()
    {
        Debug.Assert(Next != null); // This is the last UR, cannot merge with next.

        // Merge DTRs
        var delta = Next.Dtr.StartIndex - Dtr.StartIndex;

        // Dtr.StartIndex is not changing
        Dtr.PositionsAdded += delta + Next.Dtr.PositionsAdded;
        Dtr.PositionsRemoved += delta + Next.Dtr.PositionsRemoved;

        // Reasign sync point and next UpdateRecord
        SyncPara = Next.SyncPara;
        Next = Next.Next;
    }
}