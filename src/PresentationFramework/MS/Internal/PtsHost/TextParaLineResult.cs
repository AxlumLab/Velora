// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
// Description: Access to calculated information of a line of text created
//              by TextParagraph. 
//


using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using MS.Internal.Documents;

namespace MS.Internal.PtsHost;

internal sealed class TextParaLineResult : LineResult
{
    private readonly int _dcp;


    private readonly TextParaClient _owner;

    private int _cch;

    private int _cchContent;

    private int _cchEllipses;

    private ITextPointer _endPosition;

    private ITextPointer _startPosition;


    internal TextParaLineResult(TextParaClient owner, int dcp, int cch, Rect layoutBox, double baseline)
    {
        _owner = owner;
        _dcp = dcp;
        _cch = cch;
        LayoutBox = layoutBox;
        Baseline = baseline;
        _cchContent = _cchEllipses = -1;
    }


    internal override ITextPointer StartPosition
    {
        get
        {
            _startPosition ??= _owner.GetTextPosition(_dcp, LogicalDirection.Forward);
            return _startPosition;
        }
    }

    internal override ITextPointer EndPosition
    {
        get
        {
            _endPosition ??= _owner.GetTextPosition(_dcp + _cch, LogicalDirection.Backward);
            return _endPosition;
        }
    }

    internal override int StartPositionCP => _dcp + _owner.Paragraph.ParagraphStartCharacterPosition;

    internal override int EndPositionCP => _dcp + _cch + _owner.Paragraph.ParagraphStartCharacterPosition;

    internal override Rect LayoutBox { get; }

    internal override double Baseline { get; }


    internal int DcpLast
    {
        get => _dcp + _cch;
        set => _cch = value - _dcp;
    }


    internal override ITextPointer GetTextPositionFromDistance(double distance)
    {
        return _owner.GetTextPositionFromDistance(_dcp, distance);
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
        return _owner.GetTextPosition(_dcp + _cchContent, LogicalDirection.Backward);
    }

    internal override ITextPointer GetEllipsesPosition()
    {
        EnsureComplexData();
        if (_cchEllipses != 0) return _owner.GetTextPosition(_dcp + _cch - _cchEllipses, LogicalDirection.Forward);
        return null;
    }

    internal override int GetContentEndPositionCP()
    {
        EnsureComplexData();
        return _dcp + _cchContent;
    }

    internal override int GetEllipsesPositionCP()
    {
        EnsureComplexData();
        return _dcp + _cch - _cchEllipses;
    }


    private void EnsureComplexData()
    {
        if (_cchContent == -1) _owner.GetLineDetails(_dcp, out _cchContent, out _cchEllipses);
    }
}