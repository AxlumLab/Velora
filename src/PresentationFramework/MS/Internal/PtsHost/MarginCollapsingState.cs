// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: Provides paragraph level margin collapsing support. 
//

namespace MS.Internal.PtsHost;

internal sealed class MarginCollapsingState : UnmanagedHandle
{
    private int _maxPositive;
    private int _minNegative;

    internal MarginCollapsingState(PtsContext ptsContext, int margin) : base(ptsContext)
    {
        _maxPositive = margin >= 0 ? margin : 0;
        _minNegative = margin < 0 ? margin : 0;
    }

    private MarginCollapsingState(MarginCollapsingState mcs) : base(mcs.PtsContext)
    {
        _maxPositive = mcs._maxPositive;
        _minNegative = mcs._minNegative;
    }

    //internal void Collapse(int margin)
    //{
    //    _maxPositive = Math.Max(_maxPositive, margin);
    //    _minNegative = Math.Min(_minNegative, margin);
    //}

    internal int Margin => _maxPositive + _minNegative;

    internal static void CollapseTopMargin(
        PtsContext ptsContext, // Current PTS Context.
        MbpInfo mbp, // MBP information for element entering the scope
        MarginCollapsingState mcsCurrent, // current margin collapsing state (adjacent to the new one).
        out MarginCollapsingState mcsNew, // margin collapsing state for element entering the scope
        out int margin) // collapsed margin value
    {
        margin = 0;
        mcsNew = null;

        // Create new margin collapsing info
        mcsNew = new MarginCollapsingState(ptsContext, mbp.MarginTop);
        // collapse margins, if current margin collapsing exists
        if (mcsCurrent != null) mcsNew.Collapse(mcsCurrent);

        // If border or paddind is specified:
        // (1) get collapsed margin value
        // (2) set new mcs to null, because we don't have one anymore
        if (mbp.BPTop != 0)
        {
            margin = mcsNew.Margin;
            mcsNew.Dispose();
            mcsNew = null;
        }
        else if (mcsCurrent == null && DoubleUtil.IsZero(mbp.Margin.Top))
        {
            // No need to create new margin collapsing info
            mcsNew.Dispose();
            mcsNew = null;
        }
    }

    internal static void CollapseBottomMargin(
        PtsContext ptsContext, // Current PTS Context.
        MbpInfo mbp, // MBP information for element leaving the scope
        MarginCollapsingState mcsCurrent, // current margin collapsing state (adjacent to the new one).
        out MarginCollapsingState mcsNew, // margin collapsing state for element leaving the scope
        out int margin) // collapsed margin value
    {
        margin = 0;
        mcsNew = null;

        // Create new margin collapsing state, if necessary
        if (!DoubleUtil.IsZero(mbp.Margin.Bottom)) mcsNew = new MarginCollapsingState(ptsContext, mbp.MarginBottom);

        // If the current margin collapsing state does not exist, we are done.
        // Otherwise, get current border and padding and decide if to collapse margin.
        if (mcsCurrent != null)
        {
            if (mbp.BPBottom != 0)
            {
                // No collapsing happens, get margin value
                margin = mcsCurrent.Margin;
            }
            else
            {
                // Collapse margins
                mcsNew ??= new MarginCollapsingState(ptsContext, 0);
                mcsNew.Collapse(mcsCurrent);
            }
        }
    }

    internal MarginCollapsingState Clone()
    {
        return new MarginCollapsingState(this);
    }

    internal bool IsEqual(MarginCollapsingState mcs)
    {
        return _maxPositive == mcs._maxPositive && _minNegative == mcs._minNegative;
    }

    internal void Collapse(MarginCollapsingState mcs)
    {
        _maxPositive = Math.Max(_maxPositive, mcs._maxPositive);
        _minNegative = Math.Min(_minNegative, mcs._minNegative);
    }
}