// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: TextView implementation for DocumentPageView.
// 

using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
// ReadOnlyCollection
// Point, Rect, ...
// DocumentPageView
// ITextView, ITextContainer
// VisualTreeHelper

// BackgroundFormatInfo

namespace MS.Internal.Documents;

internal class DocumentPageTextView : TextViewBase
{
    private readonly UIElement _owner;

    private readonly ITextContainer _textContainer;

    private DocumentPage _page;

    private ITextView _pageTextView;


    internal DocumentPageTextView(DocumentPageView owner, ITextContainer textContainer)
    {
        Invariant.Assert(owner != null && textContainer != null);
        _owner = owner;
        _page = owner.DocumentPageInternal;
        _textContainer = textContainer;
        // Retrive inner TextView
        if (_page is IServiceProvider)
            _pageTextView = ((IServiceProvider)_page).GetService(typeof(ITextView)) as ITextView;
        _pageTextView?.Updated += HandlePageTextViewUpdated;
    }

    internal DocumentPageTextView(FlowDocumentView owner, ITextContainer textContainer)
    {
        Invariant.Assert(owner != null && textContainer != null);
        _owner = owner;
        _page = owner.DocumentPage;
        _textContainer = textContainer;
        // Retrive inner TextView
        if (_page is IServiceProvider)
            _pageTextView = ((IServiceProvider)_page).GetService(typeof(ITextView)) as ITextView;
        _pageTextView?.Updated += HandlePageTextViewUpdated;
    }


    internal override UIElement RenderScope => _owner;

    internal override ITextContainer TextContainer => _textContainer;

    internal override bool IsValid
    {
        get
        {
            if (!_owner.IsMeasureValid || !_owner.IsArrangeValid || _page == null) return false;
            if (IsPageMissing) return true;
            return _pageTextView != null && _pageTextView.IsValid;
        }
    }

    internal override bool RendersOwnSelection
    {
        get
        {
            if (_pageTextView != null) return _pageTextView.RendersOwnSelection;
            return false;
        }
    }


    internal override ReadOnlyCollection<TextSegment> TextSegments
    {
        get
        {
            if (!IsValid || IsPageMissing) return [];
            return _pageTextView.TextSegments;
        }
    }

    internal DocumentPageView DocumentPageView => _owner as DocumentPageView;


    private bool IsPageMissing => _page == DocumentPage.Missing;


    internal override ITextPointer GetTextPositionFromPoint(Point point, bool snapToText)
    {
        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);
        if (IsPageMissing) return null;
        // Transform to page coordinates.
        point = TransformToDescendant(point);
        return _pageTextView.GetTextPositionFromPoint(point, snapToText);
    }

    internal override Rect GetRawRectangleFromTextPosition(ITextPointer position, out Transform transform)
    {
        Rect rect;
        Transform ancestorTransform;

        // Initialize transform to identity
        transform = Transform.Identity;

        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);
        if (IsPageMissing) return Rect.Empty;

        rect = _pageTextView.GetRawRectangleFromTextPosition(position, out var pageTextViewTransform);
        Invariant.Assert(pageTextViewTransform != null);
        ancestorTransform = GetTransformToAncestor();
        transform = GetAggregateTransform(pageTextViewTransform, ancestorTransform);
        return rect;
    }

    internal override Geometry GetTightBoundingGeometryFromTextPositions(ITextPointer startPosition,
        ITextPointer endPosition)
    {
        //  verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);

        Geometry geometry = null;

        if (!IsPageMissing)
        {
            geometry = _pageTextView.GetTightBoundingGeometryFromTextPositions(startPosition, endPosition);
            if (geometry != null)
            {
                var transform = GetTransformToAncestor().AffineTransform;
                CaretElement.AddTransformToGeometry(geometry, transform);
            }
        }

        return geometry;
    }

    internal override ITextPointer GetPositionAtNextLine(ITextPointer position, double suggestedX, int count,
        out double newSuggestedX, out int linesMoved)
    {
        ITextPointer positionOut;
        Point offset;

        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);
        if (IsPageMissing)
        {
            newSuggestedX = suggestedX;
            linesMoved = 0;
            return position;
        }

        offset = TransformToDescendant(new Point(suggestedX, 0));
        suggestedX = offset.X;
        positionOut =
            _pageTextView.GetPositionAtNextLine(position, suggestedX, count, out newSuggestedX, out linesMoved);
        offset = TransformToAncestor(new Point(newSuggestedX, 0));
        newSuggestedX = offset.X;

        return positionOut;
    }

    internal override ITextPointer GetPositionAtNextPage(ITextPointer position, Point suggestedOffset, int count,
        out Point newSuggestedOffset, out int pagesMoved)
    {
        var positionOut = position;
        newSuggestedOffset = suggestedOffset;
        var offset = suggestedOffset;
        pagesMoved = 0;

        if (count == 0) return positionOut;

        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);
        if (IsPageMissing) return position;

        // Calculate distance from current position
        offset.Y = GetYOffsetAtNextPage(offset.Y, count, out pagesMoved);

        if (pagesMoved != 0)
        {
            // Transfrom offset to _pageTextView's coordinate position, obtain position from _pageTextView and convert back
            offset = TransformToDescendant(offset);
            positionOut = _pageTextView.GetTextPositionFromPoint(offset, true);
            Invariant.Assert(positionOut != null);
            var rect = _pageTextView.GetRectangleFromTextPosition(position);
            newSuggestedOffset = TransformToAncestor(new Point(rect.X, rect.Y));
        }

        return positionOut;
    }

    internal override bool IsAtCaretUnitBoundary(ITextPointer position)
    {
        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);
        if (IsPageMissing) return false;
        return _pageTextView.IsAtCaretUnitBoundary(position);
    }

    internal override ITextPointer GetNextCaretUnitPosition(ITextPointer position, LogicalDirection direction)
    {
        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);
        if (IsPageMissing) return null;
        return _pageTextView.GetNextCaretUnitPosition(position, direction);
    }

    internal override ITextPointer GetBackspaceCaretUnitPosition(ITextPointer position)
    {
        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);
        if (IsPageMissing) return null;
        return _pageTextView.GetBackspaceCaretUnitPosition(position);
    }

    internal override TextSegment GetLineRange(ITextPointer position)
    {
        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);
        if (IsPageMissing) return TextSegment.Null;
        return _pageTextView.GetLineRange(position);
    }

    internal override ReadOnlyCollection<GlyphRun> GetGlyphRuns(ITextPointer start, ITextPointer end)
    {
        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);
        if (IsPageMissing) return [];
        return _pageTextView.GetGlyphRuns(start, end);
    }

    internal override bool Contains(ITextPointer position)
    {
        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);
        if (IsPageMissing) return false;
        return _pageTextView.Contains(position);
    }

    internal void OnPageConnected()
    {
        OnPageDisconnected();
        if (_owner is DocumentPageView)
            _page = ((DocumentPageView)_owner).DocumentPageInternal;
        else if (_owner is FlowDocumentView) _page = ((FlowDocumentView)_owner).DocumentPage;

        if (_page is IServiceProvider)
            _pageTextView = ((IServiceProvider)_page).GetService(typeof(ITextView)) as ITextView;

        _pageTextView?.Updated += HandlePageTextViewUpdated;

        if (IsValid) OnUpdated(EventArgs.Empty);
    }

    internal void OnPageDisconnected()
    {
        _pageTextView?.Updated -= HandlePageTextViewUpdated;
        _pageTextView = null;
        _page = null;
    }

    internal void OnTransformChanged()
    {
        if (IsValid) OnUpdated(EventArgs.Empty);
    }

    internal override bool Validate()
    {
        if (!_owner.IsMeasureValid || !_owner.IsArrangeValid) _owner.UpdateLayout();
        return _pageTextView != null && _pageTextView.Validate();
    }

    internal override bool Validate(ITextPointer position)
    {
        bool isValid;

        if (_owner is not FlowDocumentView owner || owner.Document == null)
        {
            isValid = base.Validate(position);
        }
        else
        {
            if (Validate())
            {
                var backgroundFormatInfo = owner.Document.StructuralCache.BackgroundFormatInfo;
                var formatter = owner.Document.BottomlessFormatter;

                var lastCPInterrupted = -1;

                while (IsValid && !Contains(position))
                {
                    backgroundFormatInfo.BackgroundFormat(formatter, true /* ignoreThrottle */);
                    _owner.UpdateLayout(); // May invalidate the view.

                    // Break if background layout is not progressing.
                    // There are some edge cases where Validate() == true, but background
                    // layout will not progress (such as collapsed text in a tree view).
                    if (backgroundFormatInfo.CPInterrupted <= lastCPInterrupted)
                        // CPInterrupted is reset to -1 when background layout finishes, so
                        // check explicitly below to see if the position is valid or not.
                        break;
                    lastCPInterrupted = backgroundFormatInfo.CPInterrupted;
                }
            }

            isValid = IsValid && Contains(position);
        }

        return isValid;
    }

    internal override void ThrottleBackgroundTasksForUserInput()
    {
        if (_owner is FlowDocumentView owner && owner.Document != null)
            owner.Document.StructuralCache.ThrottleBackgroundFormatting();
    }


    private void HandlePageTextViewUpdated(object sender, EventArgs e)
    {
        Invariant.Assert(_pageTextView != null);
        if (sender == _pageTextView) OnUpdated(EventArgs.Empty);
    }

    private Transform GetTransformToAncestor()
    {
        Invariant.Assert(IsValid && !IsPageMissing);
        // NOTE: TransformToAncestor is safe (will never throw an exception).
        var transform = _page.Visual.TransformToAncestor(_owner) as Transform;
        transform ??= Transform.Identity;
        return transform;
    }

    private Point TransformToAncestor(Point point)
    {
        Invariant.Assert(IsValid && !IsPageMissing);
        // NOTE: TransformToAncestor is safe (will never throw an exception).
        var transform = _page.Visual.TransformToAncestor(_owner);
        if (transform != null) point = transform.Transform(point);
        return point;
    }

    private Point TransformToDescendant(Point point)
    {
        Invariant.Assert(IsValid && !IsPageMissing);
        // NOTE: TransformToAncestor is safe (will never throw an exception).
        var transform = _page.Visual.TransformToAncestor(_owner);
        if (transform != null)
        {
            transform = transform.Inverse;
            if (transform != null) point = transform.Transform(point);
        }

        return point;
    }

    private double GetYOffsetAtNextPage(double offset, int count, out int pagesMoved)
    {
        var newOffset = offset;
        pagesMoved = 0;
        if (_owner is IScrollInfo && ((IScrollInfo)_owner).ScrollOwner != null)
        {
            var scrollInfo = (IScrollInfo)_owner;
            var viewportHeight = scrollInfo.ViewportHeight;
            var extentHeight = scrollInfo.ExtentHeight;
            if (count > 0)
                while (pagesMoved < count)
                    if (DoubleUtil.LessThanOrClose(offset + viewportHeight, extentHeight))
                    {
                        newOffset += viewportHeight;
                        pagesMoved++;
                    }
                    else
                    {
                        break;
                    }
            else
                while (Math.Abs(pagesMoved) < Math.Abs(count))
                    if (DoubleUtil.GreaterThanOrClose(offset - viewportHeight, 0))
                    {
                        newOffset -= viewportHeight;
                        pagesMoved--;
                    }
                    else
                    {
                        break;
                    }
        }

        return newOffset;
    }
}