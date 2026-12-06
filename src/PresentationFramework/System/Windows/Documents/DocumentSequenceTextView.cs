// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.ObjectModel;
using System.Windows.Media;
using MS.Internal;
using MS.Internal.Documents;

//
// Description:
//      DocumentSequenceTextView implements TextView for DocumentSequence
//      to support text editing (e.g Selection).
//

namespace System.Windows.Documents;

internal sealed class DocumentSequenceTextView : TextViewBase
{
    // The FixedDocumentSequenceDocumentPage for this TextView
    private readonly FixedDocumentSequenceDocumentPage _docPage;
    private ChildDocumentBlock _childBlock;
    private ITextView _childTextView;
    private ReadOnlyCollection<TextSegment> _textSegments;


    internal DocumentSequenceTextView(FixedDocumentSequenceDocumentPage docPage)
    {
        _docPage = docPage;
    }


    internal override UIElement RenderScope
    {
        get
        {
            var visual = _docPage.Visual;

            while (visual is not null and not UIElement) visual = VisualTreeHelper.GetParent(visual) as Visual;

            return visual as UIElement;
        }
    }

    internal override ITextContainer TextContainer => _docPage.FixedDocumentSequence.TextContainer;

    internal override bool IsValid
    {
        get
        {
            if (ChildTextView != null) return ChildTextView.IsValid;
            return true;
        }
    }

    internal override bool RendersOwnSelection => true;


    internal override ReadOnlyCollection<TextSegment> TextSegments
    {
        get
        {
            if (_textSegments == null)
            {
                var childSegments = ChildTextView.TextSegments;
                if (childSegments != null)
                {
                    List<TextSegment> parentSegments = new(childSegments.Count);
                    foreach (var segment in childSegments)
                    {
                        DocumentSequenceTextPointer ptpStart, ptpEnd;
                        ptpStart = _docPage.FixedDocumentSequence.TextContainer.MapChildPositionToParent(segment.Start);
                        ptpEnd = _docPage.FixedDocumentSequence.TextContainer.MapChildPositionToParent(segment.End);
                        parentSegments.Add(new TextSegment(ptpStart, ptpEnd, true));
                    }

                    _textSegments = new ReadOnlyCollection<TextSegment>(parentSegments);
                }
            }

            return _textSegments;
        }
    }


    private ITextView ChildTextView
    {
        get
        {
            if (_childTextView == null)
                if (_docPage.ChildDocumentPage is IServiceProvider isp)
                    _childTextView = (ITextView)isp.GetService(typeof(ITextView));

            return _childTextView;
        }
    }


    private ChildDocumentBlock ChildBlock
    {
        get
        {
            _childBlock ??=
                _docPage.FixedDocumentSequence.TextContainer.FindChildBlock(_docPage.ChildDocumentReference);
            return _childBlock;
        }
    }

    private DocumentSequenceTextContainer DocumentSequenceTextContainer => _docPage.FixedDocumentSequence.TextContainer;


    internal override ITextPointer GetTextPositionFromPoint(Point point, bool snapToText)
    {
        DocumentsTrace.FixedDocumentSequence.TextOM.Trace($"GetTextPositionFromPoint {point}-{snapToText}");
        DocumentSequenceTextPointer tp = null;
        var edge = LogicalDirection.Forward;

        if (ChildTextView != null)
        {
            var childOTP = ChildTextView.GetTextPositionFromPoint(point, snapToText);
            if (childOTP != null)
            {
                tp = new DocumentSequenceTextPointer(ChildBlock, childOTP);
                edge = childOTP.LogicalDirection;
            }
        }

        // When snapToText is true, ChildTextView.GetTextPositionFromPoint will guranttee to
        // return a non-null position.
        // In current code, ChildTextView can't be null.
        return tp == null ? null : DocumentSequenceTextPointer.CreatePointer(tp, edge);
    }

    internal override Rect GetRawRectangleFromTextPosition(ITextPointer position, out Transform transform)
    {
        DocumentsTrace.FixedDocumentSequence.TextOM.Trace(
            $"GetRawRectangleFromTextPosition {position} {position.LogicalDirection}");
        DocumentSequenceTextPointer tp = null;

        // Initialize transform to identity
        transform = Transform.Identity;

        if (position != null) tp = _docPage.FixedDocumentSequence.TextContainer.VerifyPosition(position);

        if (tp != null)
            if (ChildTextView != null)
                if (ChildTextView.TextContainer == tp.ChildBlock.ChildContainer)
                    return ChildTextView.GetRawRectangleFromTextPosition(
                        tp.ChildPointer.CreatePointer(position.LogicalDirection), out transform);

        return Rect.Empty;
    }

    internal override Geometry GetTightBoundingGeometryFromTextPositions(ITextPointer startPosition,
        ITextPointer endPosition)
    {
        if (startPosition != null && endPosition != null && ChildTextView != null)
        {
            DocumentSequenceTextPointer startTp = null;
            DocumentSequenceTextPointer endTp = null;

            startTp = _docPage.FixedDocumentSequence.TextContainer.VerifyPosition(startPosition);
            endTp = _docPage.FixedDocumentSequence.TextContainer.VerifyPosition(endPosition);

            if (startTp != null && endTp != null)
                return ChildTextView.GetTightBoundingGeometryFromTextPositions(startTp.ChildPointer,
                    endTp.ChildPointer);
        }

        return new PathGeometry();
        ;
    }

    internal override ITextPointer GetPositionAtNextLine(ITextPointer position, double suggestedX, int count,
        out double newSuggestedX, out int linesMoved)
    {
        newSuggestedX = suggestedX;
        linesMoved = count;

        DocumentsTrace.FixedDocumentSequence.TextOM.Trace(
            $"GetPositionAtNextLine {position} {position.LogicalDirection} {suggestedX} {count} ");
        DocumentSequenceTextPointer newTp = null;
        var newEdge = LogicalDirection.Forward;
        DocumentSequenceTextPointer tp = null;
        if (position != null) tp = _docPage.FixedDocumentSequence.TextContainer.VerifyPosition(position);

        // Note we do not handle cross page navigation
        if (tp != null)
            if (ChildTextView != null)
                if (ChildTextView.TextContainer == tp.ChildBlock.ChildContainer)
                {
                    var childOTP = ChildTextView.GetPositionAtNextLine(
                        tp.ChildPointer.CreatePointer(position.LogicalDirection), suggestedX, count, out newSuggestedX,
                        out linesMoved);
                    if (childOTP != null)
                    {
                        newTp = new DocumentSequenceTextPointer(ChildBlock, childOTP);
                        newEdge = childOTP.LogicalDirection;
                    }
                }

        return DocumentSequenceTextPointer.CreatePointer(newTp, newEdge);
    }

    internal override bool IsAtCaretUnitBoundary(ITextPointer position)
    {
        Invariant.Assert(position != null);
        ArgumentNullException.ThrowIfNull(position);

        //Verify the position and propagate the call to the child text view
        Invariant.Assert(ChildTextView != null);
        var ftp = DocumentSequenceTextContainer.VerifyPosition(position);

        return ChildTextView.IsAtCaretUnitBoundary(ftp.ChildPointer);
    }

    internal override ITextPointer GetNextCaretUnitPosition(ITextPointer position, LogicalDirection direction)
    {
        Invariant.Assert(position != null);
        ArgumentNullException.ThrowIfNull(position);

        //Verify the position and propagate the call to the child text view
        Invariant.Assert(ChildTextView != null);
        var ftp = DocumentSequenceTextContainer.VerifyPosition(position);

        return ChildTextView.GetNextCaretUnitPosition(ftp.ChildPointer, direction);
    }

    internal override ITextPointer GetBackspaceCaretUnitPosition(ITextPointer position)
    {
        Invariant.Assert(position != null);
        ArgumentNullException.ThrowIfNull(position);

        //Verify the position and propagate the call to the child text view
        Invariant.Assert(ChildTextView != null);
        var ftp = DocumentSequenceTextContainer.VerifyPosition(position);

        return ChildTextView.GetBackspaceCaretUnitPosition(ftp.ChildPointer);
    }

    internal override TextSegment GetLineRange(ITextPointer position)
    {
        DocumentsTrace.FixedDocumentSequence.TextOM.Trace($"GetLineRange {position} {position.LogicalDirection}");
        DocumentSequenceTextPointer tpStart = null;
        DocumentSequenceTextPointer tpEnd = null;
        DocumentSequenceTextPointer tpLine = null;

        if (position != null)
            if (ChildTextView != null)
            {
                tpLine = _docPage.FixedDocumentSequence.TextContainer.VerifyPosition(position);

                if (ChildTextView.TextContainer == tpLine.ChildBlock.ChildContainer)
                {
                    var childTR =
                        ChildTextView.GetLineRange(tpLine.ChildPointer.CreatePointer(position.LogicalDirection));
                    if (!childTR.IsNull)
                    {
                        tpStart = new DocumentSequenceTextPointer(ChildBlock, childTR.Start);
                        tpEnd = new DocumentSequenceTextPointer(ChildBlock, childTR.End);
                        return new TextSegment(tpStart, tpEnd, true);
                    }
                }
            }

        return TextSegment.Null;
    }

    internal override ReadOnlyCollection<GlyphRun> GetGlyphRuns(ITextPointer start, ITextPointer end)
    {
        throw new NotImplementedException();
    }

    internal override bool Contains(ITextPointer position)
    {
        DocumentsTrace.FixedDocumentSequence.TextOM.Trace($"Contains {position} {position.LogicalDirection}");
        DocumentSequenceTextPointer tp = null;
        if (position != null) tp = _docPage.FixedDocumentSequence.TextContainer.VerifyPosition(position);

        // Note we do not handle cross page navigation
        if (tp != null)
            if (ChildTextView != null)
                if (ChildTextView.TextContainer == tp.ChildBlock.ChildContainer)
                    return ChildTextView.Contains(tp.ChildPointer.CreatePointer(position.LogicalDirection));

        return false;
    }

    internal override bool Validate()
    {
        ChildTextView?.Validate();

        return ((ITextView)this).IsValid;
    }

    internal override bool Validate(Point point)
    {
        ChildTextView?.Validate(point);

        return ((ITextView)this).IsValid;
    }
}