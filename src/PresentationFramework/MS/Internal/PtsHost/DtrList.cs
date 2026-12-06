// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Definition for DtrLits (Dirty Text Range List) which 
//              contains information about tree changes.
//

namespace MS.Internal.PtsHost;

internal sealed class DtrList
{
    private const int _defaultCapacity = 4;

    private DirtyTextRange[] _dtrs;

    internal DtrList()
    {
        _dtrs = new DirtyTextRange[_defaultCapacity];
        Length = 0;
    }

    internal int Length { get; private set; }

    internal DirtyTextRange this[int index] => _dtrs[index];

    internal void Merge(DirtyTextRange dtr)
    {
        var merge = false;
        var i = 0;
        var startIndexOld = dtr.StartIndex;

        // 1) Convert StartIndex to index reflecting position before any changes.
        //    And find out if there is a need to merge DTRs
        if (Length > 0)
        {
            while (i < Length)
            {
                // a) New DTR starts before the next one. In this case there are
                //    two possibilities:
                //    * new DTR does not intersect with the beginning of the next DTR,
                //      in this case insert new DTR before the next one.
                //    * new DTR does intersect with the beginning of the next DTR,
                //      in this case merge these 2 DTRs
                if (startIndexOld < _dtrs[i].StartIndex)
                {
                    if (startIndexOld + dtr.PositionsRemoved > _dtrs[i].StartIndex) merge = true;
                    // else new dtr has to be inserted at position 'i'
                    break;
                }
                // b) New DTR starts in the range of the previous DTR. In this case
                //    merge these 2 DTRs

                if (startIndexOld <= _dtrs[i].StartIndex + _dtrs[i].PositionsAdded)
                {
                    // merge with existing dtr at position 'i'
                    merge = true;
                    break;
                }

                // c) No intersection has been found, go to the next DTR in the list.
                startIndexOld -= _dtrs[i].PositionsAdded - _dtrs[i].PositionsRemoved;
                ++i;
            }

            // Update dcp of the new DTR, to reflect position before any tree changes.
            dtr.StartIndex = startIndexOld;
        }

        // 2) Insert new DTR into the list, merge if necessary
        if (i < Length)
        {
            if (merge)
            {
                // The simplest way to merge these two DTRs is to add together 
                // cchAdded/cchDeleted form both DTRs, but it will invalidate more
                // than required. Formula used below is more accurate.

                // a) New DTR does intersect with the beginning of the next DTR,
                //    in this case merge these 2 DTRs.
                // * dcp = dcpN (since it starts before dcpO)
                // * add = addN + addO - min(addO, delN - (dcpO - dcpN))
                // * del = delN + delO - min(addO, delN - (dcpO - dcpN))
                // NOTE: dcpO - dcpN is always <= delN
                if (dtr.StartIndex < _dtrs[i].StartIndex)
                {
                    var delta = _dtrs[i].StartIndex - dtr.StartIndex;
                    var adjust = Math.Min(_dtrs[i].PositionsAdded, dtr.PositionsRemoved - delta);
                    _dtrs[i].StartIndex = dtr.StartIndex;
                    _dtrs[i].PositionsAdded += dtr.PositionsAdded - adjust;
                    _dtrs[i].PositionsRemoved += dtr.PositionsRemoved - adjust;
                }
                // b) New DTR starts in the range of the previous DTR. In this case
                //    merge these 2 DTRs.
                // * dcp = dcpO (since it starts before dcpN)
                // * add = addN + addO - min(delN, addO - (dcpN - dcpO))
                // * del = delN + delO - min(delN, addO - (dcpN - dcpO))
                // NOTE: dcpN - dcpO is always <= addO
                else
                {
                    var delta = dtr.StartIndex - _dtrs[i].StartIndex;
                    var adjust = Math.Min(dtr.PositionsRemoved, _dtrs[i].PositionsAdded - delta);
                    //_dtrs[i].dcp: no need to change it
                    _dtrs[i].PositionsAdded += dtr.PositionsAdded - adjust;
                    _dtrs[i].PositionsRemoved += dtr.PositionsRemoved - adjust;
                }

                // Prefer not highlight layer change when merging
                _dtrs[i].FromHighlightLayer &= dtr.FromHighlightLayer;
            }
            else
            {
                // The new DTR has to be inserted before DTR at position 'i'.
                if (Length == _dtrs.Length) Resize();
                Array.Copy(_dtrs, i, _dtrs, i + 1, Length - i);
                _dtrs[i] = dtr;
                ++Length;
            }

            MergeWithNext(i);
        }
        else
        {
            // The new DTR has to be appended to the end of the list.
            if (Length == _dtrs.Length) Resize();
            _dtrs[Length] = dtr;
            ++Length;
        }

#if TEXTPANELLAYOUTDEBUG
        System.Text.StringBuilder msg = new System.Text.StringBuilder();
        msg.Append("Merge DTR (" + dtr.StartIndex + "," + dtr.PositionsAdded + "," + dtr.PositionsRemoved + ") ->");
        for (i = 0; i < _count; i++)
        {
            msg.Append(" (" + _dtrs[i].StartIndex + "," + _dtrs[i].PositionsAdded + "," + _dtrs[i].PositionsRemoved + ")");
        }
        TextPanelDebug.Log(msg.ToString(), TextPanelDebug.Category.ContentChange);
#endif
    }

    internal DirtyTextRange GetMergedRange()
    {
        if (Length > 0)
        {
            var range = _dtrs[0];

            var previousOffset = range.StartIndex;
            var positionsAdded = range.PositionsAdded;
            var positionsRemoved = range.PositionsRemoved;
            var fromHighlightLayer = range.FromHighlightLayer;

            for (var i = 1; i < Length; i++)
            {
                range = _dtrs[i];

                var rangeDistance = range.StartIndex - previousOffset;
                positionsAdded = rangeDistance + range.PositionsAdded;
                positionsRemoved = rangeDistance + range.PositionsRemoved;

                // Prefer not from highlight layer when squashing
                fromHighlightLayer &= range.FromHighlightLayer;

                previousOffset = range.StartIndex;
            }

            return new DirtyTextRange(_dtrs[0].StartIndex, positionsAdded, positionsRemoved, fromHighlightLayer);
        }

        return new DirtyTextRange(0, 0, 0);
    }

    internal DtrList DtrsFromRange(int dcpNew, int cchOld)
    {
        DtrList dtrs = null;
        var i = 0;
        int first, last;
        var positionsAdded = 0;

        // Find the first dtr intersecting with the specified range.
        // Since DTRs store dcp before any changes, during iteration
        // accumulate positionsAdded (number of characters added to the tree
        // up to the current point).
        while (i < Length)
        {
            if (dcpNew <= _dtrs[i].StartIndex + positionsAdded + _dtrs[i].PositionsAdded) break;
            positionsAdded += _dtrs[i].PositionsAdded - _dtrs[i].PositionsRemoved;
            ++i;
        }

        first = i;

        // Find the last dtr intersecting with the specified range.
        // dcpNew-positionsAdded points to position before any tree changes, from
        // where we start counting cchOld.
        // Do not add characters (positionsAdded), since start position has been already found.
        while (i < Length)
        {
            if (dcpNew - positionsAdded + cchOld <= _dtrs[i].StartIndex + _dtrs[i].PositionsRemoved)
            {
                // If there is no intersection with the current DTR, go to the previous one.
                if (dcpNew - positionsAdded + cchOld < _dtrs[i].StartIndex) --i;
                break;
            }

            ++i;
        }

        last = i < Length ? i : Length - 1;

        // If there are DTRs in the specified range, create new DtrList object
        if (last >= first)
        {
            dtrs = new DtrList();
            while (last >= first)
            {
                // Since dcpNew is after tree changes, add positionsAdded to all dtrs
                // to build dtr list relative to dcpNew position.
                var dtr = _dtrs[first];
                dtr.StartIndex += positionsAdded;
                dtrs.Append(dtr);
                ++first;
            }
        }

        return dtrs;
    }

    private void MergeWithNext(int index)
    {
        while (index + 1 < Length)
        {
            var dtrNext = _dtrs[index + 1];

            // DTR starts in the range of the previous DTR. In this case
            // merge these 2 DTRs.
            if (dtrNext.StartIndex <= _dtrs[index].StartIndex + _dtrs[index].PositionsRemoved)
            {
                //_dtrs[index].dcp: no need to change it
                _dtrs[index].PositionsAdded += dtrNext.PositionsAdded;
                _dtrs[index].PositionsRemoved += dtrNext.PositionsRemoved;

                // Prefer not highlight layer change when merging
                _dtrs[index].FromHighlightLayer &= dtrNext.FromHighlightLayer;

                // Remove merged entry
                for (var i = index + 2; i < Length; i++) _dtrs[i - 1] = _dtrs[i];

                --Length;
            }
            else
            {
                break;
            }
        }
    }

    private void Append(DirtyTextRange dtr)
    {
        if (Length == _dtrs.Length) Resize();
        _dtrs[Length] = dtr;
        ++Length;
    }

    private void Resize()
    {
        Debug.Assert(_dtrs.Length > 0);

        // Allocate new array and copy all existing entries into it
        var newdtrs = new DirtyTextRange[_dtrs.Length * 2];
        Array.Copy(_dtrs, newdtrs, _dtrs.Length);
        _dtrs = newdtrs;
    }
}