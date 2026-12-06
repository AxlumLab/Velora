// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
// Description: Access to calculated information of a line of text created
//              by TextBlock. 
//


using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using MS.Internal.Documents;

namespace MS.Internal.Text;

internal sealed class TextLineResult : LineResult
{
    private readonly int _cch;

    private readonly int _index;


    private readonly TextBlock _owner;

    private int _cchContent;

    private int _cchEllipses;

    private ITextPointer _endPosition;

    private ITextPointer _startPosition;


    internal TextLineResult(TextBlock owner, int dcp, int cch, Rect layoutBox, double baseline, int index)
    {
        _owner = owner;
        StartPositionCP = dcp;
        _cch = cch;
        LayoutBox = layoutBox;
        Baseline = baseline;
        _index = index;
        _cchContent = _cchEllipses = -1;
    }


    internal override ITextPointer StartPosition
    {
        get
        {
            _startPosition ??= _owner.TextContainer.CreatePointerAtOffset(StartPositionCP, LogicalDirection.Forward);
            return _startPosition;
        }
    }

    internal override ITextPointer EndPosition
    {
        get
        {
            _endPosition ??=
                _owner.TextContainer.CreatePointerAtOffset(StartPositionCP + _cch, LogicalDirection.Backward);
            return _endPosition;
        }
    }

    internal override int StartPositionCP { get; }

    internal override int EndPositionCP => StartPositionCP + _cch;

    internal override Rect LayoutBox { get; }

    internal override double Baseline { get; }


    internal override ITextPointer GetTextPositionFromDistance(double distance)
    {
        return _owner.GetTextPositionFromDistance(StartPositionCP, distance, LayoutBox.Top, _index);
    }

    internal override bool IsAtCaretUnitBoundary(ITextPointer position)
    {
        Debug.Assert(false);
        return false;
    }

    internal override ITextPointer GetNextCaretUnitPosition(ITextPointer position, LogicalDirection direction)
    {
        Debug.Assert(false);
        return null;
    }

    internal override ITextPointer GetBackspaceCaretUnitPosition(ITextPointer position)
    {
        Debug.Assert(false);
        return null;
    }

    internal override ReadOnlyCollection<GlyphRun> GetGlyphRuns(ITextPointer start, ITextPointer end)
    {
        Debug.Assert(false);
        return null;
    }

    internal override ITextPointer GetContentEndPosition()
    {
        EnsureComplexData();
        return _owner.TextContainer.CreatePointerAtOffset(StartPositionCP + _cchContent, LogicalDirection.Backward);
    }

    internal override ITextPointer GetEllipsesPosition()
    {
        EnsureComplexData();
        if (_cchEllipses != 0)
            return _owner.TextContainer.CreatePointerAtOffset(StartPositionCP + _cch - _cchEllipses,
                LogicalDirection.Forward);
        return null;
    }

    internal override int GetContentEndPositionCP()
    {
        EnsureComplexData();
        return StartPositionCP + _cchContent;
    }

    internal override int GetEllipsesPositionCP()
    {
        EnsureComplexData();
        return StartPositionCP + _cch - _cchEllipses;
    }


    private void EnsureComplexData()
    {
        if (_cchContent == -1)
            _owner.GetLineDetails(StartPositionCP, _index, LayoutBox.Top, out _cchContent, out _cchEllipses);
    }
}