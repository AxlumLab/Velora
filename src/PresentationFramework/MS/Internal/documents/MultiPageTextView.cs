// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: TextView implementation for collection of DocumentPageTextViews. 
//

using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;
// ReadOnlyCollection
// Point, Rect, ...
// FlowDocumentPageViewer, DocumentViewer
// DocumentPageView, DocumentViewerBase
// ITextView, ITextContainer
// VisualTreeHelper

// DispatcherPriority, DispatherOperationCallback

namespace MS.Internal.Documents;

internal class MultiPageTextView : TextViewBase
{
    private readonly List<DocumentPageTextView> _pageTextViews;

    private readonly UIElement _renderScope;

    private readonly ITextContainer _textContainer;


    private readonly DocumentViewerBase _viewer;

    private BringIntoViewRequest _pendingRequest;


    internal MultiPageTextView(DocumentViewerBase viewer, UIElement renderScope, ITextContainer textContainer)
    {
        _viewer = viewer;
        _renderScope = renderScope;
        _textContainer = textContainer;
        _pageTextViews = new List<DocumentPageTextView>();
        OnPagesUpdatedCore();
    }


    internal override UIElement RenderScope => _renderScope;

    internal override ITextContainer TextContainer => _textContainer;

    internal override bool IsValid
    {
        get
        {
            var valid = false;
            if (_pageTextViews != null)
            {
                valid = true;
                for (var i = 0; i < _pageTextViews.Count; i++)
                    if (!_pageTextViews[i].IsValid)
                    {
                        valid = false;
                        break;
                    }
            }

            return valid;
        }
    }


    internal override bool RendersOwnSelection
    {
        get
        {
            if (_pageTextViews != null && _pageTextViews.Count > 0) return _pageTextViews[0].RendersOwnSelection;
            return false;
        }
    }


    internal override ReadOnlyCollection<TextSegment> TextSegments
    {
        get
        {
            List<TextSegment> textSegments = new();
            if (IsValid)
                // Get collection of active TextViews for all PageDocumentViews.
                for (var i = 0; i < _pageTextViews.Count; i++)
                    textSegments.AddRange(_pageTextViews[i].TextSegments);

            return new ReadOnlyCollection<TextSegment>(textSegments);
        }
    }


    protected override void OnUpdated(EventArgs e)
    {
        // Forward the event.
        base.OnUpdated(e);

        // Update.
        if (IsValid)
            OnUpdatedWorker(null);
        else
            _renderScope.Dispatcher.BeginInvoke(DispatcherPriority.Normal,
                new DispatcherOperationCallback(OnUpdatedWorker), EventArgs.Empty);
    }


    internal override ITextPointer GetTextPositionFromPoint(Point point, bool snapToText)
    {
        ITextPointer position = null;
        DocumentPageTextView pageTextView;

        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);

        pageTextView = GetTextViewFromPoint(point, false);
        if (pageTextView != null)
        {
            // Transform to DocumentPageView coordinates and query inner TextView
            point = TransformToDescendant(pageTextView.RenderScope, point);
            position = pageTextView.GetTextPositionFromPoint(point, snapToText);
        }

        return position;
    }

    internal override Rect GetRawRectangleFromTextPosition(ITextPointer position, out Transform transform)
    {
        var rect = Rect.Empty;
        DocumentPageTextView pageTextView;

        // Initialize transform to Identity
        transform = Transform.Identity;

        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);

        pageTextView = GetTextViewFromPosition(position);
        if (pageTextView != null)
        {
            // Query nested TextView and transform from DocumentPageView coordinates.
            Transform ancestorTransform;
            rect = pageTextView.GetRawRectangleFromTextPosition(position, out var pageTextViewTransform);
            ancestorTransform = GetTransformToAncestor(pageTextView.RenderScope);
            transform = GetAggregateTransform(pageTextViewTransform, ancestorTransform);
        }

        return rect;
    }

    internal override Geometry GetTightBoundingGeometryFromTextPositions(ITextPointer startPosition,
        ITextPointer endPosition)
    {
        //  verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);

        Geometry geometry = null;

        for (int i = 0, count = _pageTextViews.Count; i < count; ++i)
        {
            var textSegments = _pageTextViews[i].TextSegments;

            for (var segmentIndex = 0; segmentIndex < textSegments.Count; segmentIndex++)
            {
                var textSegment = textSegments[segmentIndex];

                var startPositionInTextSegment =
                    startPosition.CompareTo(textSegment.Start) > 0 ? startPosition : textSegment.Start;
                var endPositionInTextSegment =
                    endPosition.CompareTo(textSegment.End) < 0 ? endPosition : textSegment.End;

                if (startPositionInTextSegment.CompareTo(endPositionInTextSegment) >= 0) continue;

                var pageGeometry = _pageTextViews[i]
                    .GetTightBoundingGeometryFromTextPositions(startPositionInTextSegment, endPositionInTextSegment);
                if (pageGeometry != null)
                {
                    var transform = _pageTextViews[i].RenderScope.TransformToAncestor(_renderScope).AffineTransform;
                    CaretElement.AddTransformToGeometry(pageGeometry, transform);

                    CaretElement.AddGeometry(ref geometry, pageGeometry);
                }
            }
        }

        return geometry;
    }

    internal override ITextPointer GetPositionAtNextLine(ITextPointer position, double suggestedX, int count,
        out double newSuggestedX, out int linesMoved)
    {
        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);
        return GetPositionAtNextLineCore(position, suggestedX, count, out newSuggestedX, out linesMoved,
            out var pageNumber);
    }

    internal override ITextPointer GetPositionAtNextPage(ITextPointer position, Point suggestedOffset, int count,
        out Point newSuggestedOffset, out int pagesMoved)
    {
        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);
        return GetPositionAtNextPageCore(position, suggestedOffset, count, out newSuggestedOffset, out pagesMoved,
            out var pageNumber);
    }

    internal override bool IsAtCaretUnitBoundary(ITextPointer position)
    {
        var atCaretUnitBoundary = false;
        DocumentPageTextView pageTextView;

        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);

        pageTextView = GetTextViewFromPosition(position);
        if (pageTextView != null) atCaretUnitBoundary = pageTextView.IsAtCaretUnitBoundary(position);
        return atCaretUnitBoundary;
    }

    internal override ITextPointer GetNextCaretUnitPosition(ITextPointer position, LogicalDirection direction)
    {
        ITextPointer positionOut = null;
        DocumentPageTextView pageTextView;

        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);

        pageTextView = GetTextViewFromPosition(position);
        if (pageTextView != null) positionOut = pageTextView.GetNextCaretUnitPosition(position, direction);
        return positionOut;
    }

    internal override ITextPointer GetBackspaceCaretUnitPosition(ITextPointer position)
    {
        ITextPointer positionOut = null;
        DocumentPageTextView pageTextView;

        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);

        pageTextView = GetTextViewFromPosition(position);
        if (pageTextView != null) positionOut = pageTextView.GetBackspaceCaretUnitPosition(position);
        return positionOut;
    }

    internal override TextSegment GetLineRange(ITextPointer position)
    {
        var textSegment = TextSegment.Null;
        DocumentPageTextView pageTextView;

        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);

        pageTextView = GetTextViewFromPosition(position);
        if (pageTextView != null) textSegment = pageTextView.GetLineRange(position);
        return textSegment;
    }

    internal override bool Contains(ITextPointer position)
    {
        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);
        return GetTextViewFromPosition(position) != null;
    }

    internal override void BringPositionIntoViewAsync(ITextPointer position, object userState)
    {
        DocumentPageTextView pageTextView;
        int pageNumber;
        BringPositionIntoViewRequest pendingRequest;

        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);
        if (_pendingRequest != null)
            // Ignore new request if the previous is not completed yet.
            OnBringPositionIntoViewCompleted(new BringPositionIntoViewCompletedEventArgs(
                position, false, null, false, userState));

        pendingRequest = new BringPositionIntoViewRequest(position, userState);
        _pendingRequest = pendingRequest;

        pageTextView = GetTextViewFromPosition(position);
        // If the position is currently in the view, do nothing.
        // Otherwise, let the viewer handle the request.
        if (pageTextView != null)
        {
            pendingRequest.Succeeded = true;
            OnBringPositionIntoViewCompleted(pendingRequest);
        }
        else
        {
            if (position is ContentPosition)
            {
                if (_viewer.Document.DocumentPaginator is DynamicDocumentPaginator documentPaginator)
                {
                    pageNumber = documentPaginator.GetPageNumber((ContentPosition)position) + 1;
                    if (_viewer.CanGoToPage(pageNumber))
                        _viewer.GoToPage(pageNumber);
                    else
                        OnBringPositionIntoViewCompleted(pendingRequest);
                }
                else
                {
                    OnBringPositionIntoViewCompleted(pendingRequest);
                }
            }
            else
            {
                OnBringPositionIntoViewCompleted(pendingRequest);
            }
        }
    }

    internal override void BringPointIntoViewAsync(Point point, object userState)
    {
        DocumentPageTextView pageTextView;
        ITextPointer position;
        BringPointIntoViewRequest pendingRequest;
        bool bringIntoViewPending;

        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);
        if (_pendingRequest != null)
        {
            // Ignore new request if the previous is not completed yet.
            OnBringPointIntoViewCompleted(new BringPointIntoViewCompletedEventArgs(
                point, null, false, null, false, userState));
        }
        else
        {
            pendingRequest = new BringPointIntoViewRequest(point, userState);
            _pendingRequest = pendingRequest;

            pageTextView = GetTextViewFromPoint(point, false);
            // If the point is currently in the view, use existing TextView to retrieve the position.
            // Otherwise, let the viewer handle the request.
            if (pageTextView != null)
            {
                // Transform to DocumentPageView coordinates and query inner TextView
                point = TransformToDescendant(pageTextView.RenderScope, point);
                position = pageTextView.GetTextPositionFromPoint(point, true);

                pendingRequest.Position = position;
                OnBringPointIntoViewCompleted(pendingRequest);
            }
            else
            {
                // Request to bring point into view in the Viewer.
                // This code is specific to known viewers. Since text selection is not
                // exposed in a public way, it should not cause any "extensibility" problems.
                var transform = _renderScope.TransformToAncestor(_viewer);

                // REVIEW: should we do anything special if the point could not be
                // transformed completely?
                transform.TryTransform(point, out point);
                bringIntoViewPending = false;
                if (_viewer is FlowDocumentPageViewer)
                {
                    // Special handling for FlowDocumentPageViewer
                    bringIntoViewPending = ((FlowDocumentPageViewer)_viewer).BringPointIntoView(point);
                }
                else if (_viewer is DocumentViewer)
                {
                    // Special handling for DocumentViewer
                    bringIntoViewPending = ((DocumentViewer)_viewer).BringPointIntoView(point);
                }
                else
                {
                    if (DoubleUtil.LessThan(point.X, 0))
                    {
                        if (_viewer.CanGoToPreviousPage)
                        {
                            _viewer.PreviousPage();
                            bringIntoViewPending = true;
                        }
                    }
                    else if (DoubleUtil.GreaterThan(point.X, _viewer.RenderSize.Width))
                    {
                        if (_viewer.CanGoToNextPage)
                        {
                            _viewer.NextPage();
                            bringIntoViewPending = true;
                        }
                    }
                    else if (DoubleUtil.LessThan(point.Y, 0))
                    {
                        if (_viewer.CanGoToPreviousPage)
                        {
                            _viewer.PreviousPage();
                            bringIntoViewPending = true;
                        }
                    }
                    else if (DoubleUtil.GreaterThan(point.Y, _viewer.RenderSize.Height))
                    {
                        if (_viewer.CanGoToNextPage)
                        {
                            _viewer.NextPage();
                            bringIntoViewPending = true;
                        }
                    }
                }

                if (!bringIntoViewPending) OnBringPointIntoViewCompleted(pendingRequest);
            }
        }
    }

    internal override void BringLineIntoViewAsync(ITextPointer position, double suggestedX, int count, object userState)
    {
        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);
        if (_pendingRequest != null)
        {
            // Ignore new request if the previous is not completed yet.
            OnBringLineIntoViewCompleted(new BringLineIntoViewCompletedEventArgs(
                position, suggestedX, count, position, suggestedX, 0, false, null, false, userState));
        }
        else
        {
            _pendingRequest = new BringLineIntoViewRequest(position, suggestedX, count, userState);
            BringLineIntoViewCore((BringLineIntoViewRequest)_pendingRequest);
        }
    }

    internal override void BringPageIntoViewAsync(ITextPointer position, Point suggestedOffset, int count,
        object userState)
    {
        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);
        if (_pendingRequest != null)
        {
            // Ignore new request if the previous is not completed yet.
            OnBringPageIntoViewCompleted(new BringPageIntoViewCompletedEventArgs(
                position, suggestedOffset, count, position, suggestedOffset, 0, false, null, false, userState));
        }
        else
        {
            _pendingRequest = new BringPageIntoViewRequest(position, suggestedOffset, count, userState);
            BringPageIntoViewCore((BringPageIntoViewRequest)_pendingRequest);
        }
    }


    internal override void CancelAsync(object userState)
    {
        BringLineIntoViewRequest lineRequest;
        BringPageIntoViewRequest pageRequest;
        BringPointIntoViewRequest pointRequest;
        BringPositionIntoViewRequest positionRequest;

        if (_pendingRequest != null)
        {
            if (_pendingRequest is BringLineIntoViewRequest)
            {
                lineRequest = (BringLineIntoViewRequest)_pendingRequest;
                OnBringLineIntoViewCompleted(new BringLineIntoViewCompletedEventArgs(
                    lineRequest.Position, lineRequest.SuggestedX, lineRequest.Count,
                    lineRequest.NewPosition, lineRequest.NewSuggestedX, lineRequest.Count - lineRequest.NewCount,
                    false, null, true, lineRequest.UserState));
            }
            else if (_pendingRequest is BringPageIntoViewRequest)
            {
                pageRequest = (BringPageIntoViewRequest)_pendingRequest;
                OnBringPageIntoViewCompleted(new BringPageIntoViewCompletedEventArgs(
                    pageRequest.Position, pageRequest.SuggestedOffset, pageRequest.Count,
                    pageRequest.NewPosition, pageRequest.NewSuggestedOffset, pageRequest.Count - pageRequest.NewCount,
                    false, null, true, pageRequest.UserState));
            }
            else if (_pendingRequest is BringPointIntoViewRequest)
            {
                pointRequest = (BringPointIntoViewRequest)_pendingRequest;
                OnBringPointIntoViewCompleted(new BringPointIntoViewCompletedEventArgs(
                    pointRequest.Point, pointRequest.Position, false, null, true, pointRequest.UserState));
            }
            else if (_pendingRequest is BringPositionIntoViewRequest)
            {
                positionRequest = (BringPositionIntoViewRequest)_pendingRequest;
                OnBringPositionIntoViewCompleted(new BringPositionIntoViewCompletedEventArgs(
                    positionRequest.Position, false, null, true, positionRequest.UserState));
            }

            _pendingRequest = null;
        }
    }

    internal void OnPagesUpdated()
    {
        OnPagesUpdatedCore();
        if (IsValid) OnUpdated(EventArgs.Empty);
    }

    internal void OnPageLayoutChanged()
    {
        if (IsValid) OnUpdated(EventArgs.Empty);
    }


    internal ITextView GetPageTextViewFromPosition(ITextPointer position)
    {
        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);
        return GetTextViewFromPosition(position);
    }


    private void OnPagesUpdatedCore()
    {
        ReadOnlyCollection<DocumentPageView> pageViews;
        DocumentPageTextView pageTextView;
        int index;

        // Drop old collection of DocumentPageTextView objects.
        for (index = 0; index < _pageTextViews.Count; index++)
            _pageTextViews[index].Updated -= HandlePageTextViewUpdated;

        _pageTextViews.Clear();
        pageViews = _viewer.PageViews;
        if (pageViews != null)
            for (index = 0; index < pageViews.Count; index++)
            {
                pageTextView =
                    ((IServiceProvider)pageViews[index]).GetService(typeof(ITextView)) as DocumentPageTextView;
                if (pageTextView != null)
                {
                    _pageTextViews.Add(pageTextView);
                    pageTextView.Updated += HandlePageTextViewUpdated;
                }
            }
    }

    private void HandlePageTextViewUpdated(object sender, EventArgs e)
    {
        OnUpdated(EventArgs.Empty);
    }

    private void BringLineIntoViewCore(BringLineIntoViewRequest request)
    {
        ITextPointer newPosition;

        // Try to use existing TextViews to handle this request.
        newPosition = GetPositionAtNextLineCore(request.NewPosition, request.NewSuggestedX, request.NewCount,
            out var newSuggestedX, out var linesMoved, out var pageNumber);
        Invariant.Assert(Math.Abs(request.NewCount) >= Math.Abs(linesMoved));
        request.NewPosition = newPosition;
        request.NewSuggestedX = newSuggestedX;
        request.NewCount -= linesMoved;
        request.NewPageNumber = pageNumber;

        if (request.NewCount == 0)
        {
            OnBringLineIntoViewCompleted(request);
        }
        else
        {
            if (newPosition is DocumentSequenceTextPointer or FixedTextPointer)
            {
                //Fixed generally uses a stitched viewing mechanism and the approach used for Flow does not work properly for Fixed
                //NextPage() call in DocumentViewer results in DocumentGrid.ScrollToNextRow() which scrolls to firstVisibleRow + 1
                //E.g. if there are two views on the screen and we need to navigate to the third, this makes it impossible to achieve
                if (_viewer.CanGoToPage(pageNumber + 1))
                    _viewer.GoToPage(pageNumber + 1);
                else
                    OnBringLineIntoViewCompleted(request);
            }
            else
            {
                if (request.NewCount > 0)
                {
                    // If the viewer can navigate to the next page, request navigation and wait for 
                    // Updated event for the TextView.
                    // If cannot to the next page, raise BringLineIntoViewCompleted with success = 'False'.
                    if (_viewer.CanGoToNextPage)
                        _viewer.NextPage();
                    else
                        OnBringLineIntoViewCompleted(request);
                }
                else
                {
                    // If the viewer can navigate to the previous page, request navigation and wait for 
                    // Updated event fo the TextView.
                    // If cannot to the previous page, raise BringLineIntoViewCompleted with success = 'False'.
                    if (_viewer.CanGoToPreviousPage)
                        _viewer.PreviousPage();
                    else
                        OnBringLineIntoViewCompleted(request);
                }
            }
        }
    }

    private void BringPageIntoViewCore(BringPageIntoViewRequest request)
    {
        ITextPointer newPosition;

        // Try to use existing TextViews to handle this request.
        newPosition = GetPositionAtNextPageCore(request.NewPosition, request.NewSuggestedOffset, request.NewCount,
            out var newSuggestedOffset, out var pagesMoved, out var newPageNumber);
        Invariant.Assert(Math.Abs(request.NewCount) >= Math.Abs(pagesMoved));
        request.NewPosition = newPosition;
        request.NewSuggestedOffset = newSuggestedOffset;
        request.NewCount -= pagesMoved;

        if (request.NewCount == 0 || newPageNumber == -1)
        {
            OnBringPageIntoViewCompleted(request);
        }
        else
        {
            // If the viewer can navigate to the next page, request navigation and wait for 
            // Updated event for the TextView.
            // If cannot to the next page, raise BringLineIntoViewCompleted with success = 'False'.
            newPageNumber += request.NewCount > 0 ? 1 : -1;
            if (_viewer.CanGoToPage(newPageNumber + 1))
            {
                request.NewPageNumber = newPageNumber;
                _viewer.GoToPage(newPageNumber + 1);
            }
            else
            {
                OnBringPageIntoViewCompleted(request);
            }
        }
    }

    private ITextPointer GetPositionAtNextLineCore(ITextPointer position, double suggestedX, int count,
        out double newSuggestedX, out int linesMoved, out int pageNumber)
    {
        ITextPointer positionOut;
        DocumentPageTextView pageTextView;
        int originalCount;
        Point offset;
        int newLinesMoved;
        int previousCount;
        ReadOnlyCollection<TextSegment> segments;

        pageTextView = GetTextViewFromPosition(position);
        if (pageTextView != null)
        {
            originalCount = count;

            // Transform to DocumentPageView coordinates
            offset = TransformToDescendant(pageTextView.RenderScope, new Point(suggestedX, 0));
            suggestedX = offset.X;

            // Query inner TextView
            positionOut =
                pageTextView.GetPositionAtNextLine(position, suggestedX, count, out newSuggestedX, out linesMoved);
            pageNumber = ((DocumentPageView)pageTextView.RenderScope).PageNumber;

            // Transform from DocumentPageView coordinates
            offset = TransformToAncestor(pageTextView.RenderScope, new Point(newSuggestedX, 0));
            newSuggestedX = offset.X;

            // If number of lines moved is different than requested number of lines,
            // try to find query the previous/next page.
            while (originalCount != linesMoved)
            {
                newLinesMoved = 0;
                count = originalCount - linesMoved;

                // Try to find TextView for DocumentPageView with the next/previous page number.
                pageNumber += count > 0 ? 1 : -1;
                pageTextView = GetTextViewFromPageNumber(pageNumber);
                if (pageTextView != null)
                {
                    // All positions have to be in the TextView boundary.
                    // Since we are quering another TextView, move requested position to its range.
                    segments = pageTextView.TextSegments;
                    previousCount = count;
                    if (count > 0)
                    {
                        position = pageTextView.GetTextPositionFromPoint(new Point(suggestedX, 0), true);
                        if (position != null)
                        {
                            --count;
                            ++linesMoved;
                        }
                    }
                    else
                    {
                        position = pageTextView.GetTextPositionFromPoint(
                            new Point(suggestedX, pageTextView.RenderScope.RenderSize.Height), true);
                        if (position != null)
                        {
                            ++count;
                            --linesMoved;
                        }
                    }

                    if (position != null)
                    {
                        // If moving to the first/last line of the next/previous TextView, there is
                        // special handling needed to position at the right suggestedX. Otherwise, TextView
                        // will return the same position.
                        if (count == 0)
                        {
                            positionOut =
                                GetPositionAtPageBoundary(previousCount > 0, pageTextView, position, suggestedX);
                            newSuggestedX = suggestedX;
                        }
                        else
                        {
                            // Query nested TextView.
                            // Use the same logical 'suggestedX' as for previous DocumentPageView.
                            positionOut = pageTextView.GetPositionAtNextLine(position, suggestedX, count,
                                out newSuggestedX, out newLinesMoved);
                            linesMoved += newLinesMoved;
                        }

                        // Transform from DocumentPageView coordinates
                        offset = TransformToAncestor(pageTextView.RenderScope, new Point(newSuggestedX, 0));
                        newSuggestedX = offset.X;
                    }
                }
                else
                {
                    // If DocumentPageView has not been found, there is no point
                    // to continue.
                    // 'positionOut' contains the closes position we can return.
                    break;
                }
            }
        }
        else
        {
            positionOut = position;
            linesMoved = 0;
            newSuggestedX = suggestedX;
            pageNumber = -1;
        }

        return positionOut;
    }

    private ITextPointer GetPositionAtNextPageCore(ITextPointer position, Point suggestedOffset, int count,
        out Point newSuggestedOffset, out int pagesMoved, out int pageNumber)
    {
        // Initialize output 
        var positionOut = position;
        pagesMoved = 0;
        newSuggestedOffset = suggestedOffset;
        pageNumber = -1;

        var pageTextView = GetTextViewFromPosition(position);
        if (pageTextView != null)
        {
            var currentPageNumber = ((DocumentPageView)pageTextView.RenderScope).PageNumber;
            var newPageTextView = GetTextViewForNextPage(currentPageNumber, count, out pageNumber);
            pagesMoved = pageNumber - currentPageNumber;
            Invariant.Assert(Math.Abs(pagesMoved) <= Math.Abs(count));

            if (pageNumber != currentPageNumber && newPageTextView != null)
            {
                // Transform suggested offset to to DocumentPageView coordinates to use as X-coordinate
                var point = TransformToDescendant(pageTextView.RenderScope, suggestedOffset);

                // Query inner TextView for requested page to find position at that point. 
                positionOut = newPageTextView.GetTextPositionFromPoint(point, /*snapToText*/true);
                if (positionOut != null)
                {
                    var rect = newPageTextView.GetRectangleFromTextPosition(positionOut);
                    point = TransformToAncestor(pageTextView.RenderScope, new Point(rect.X, rect.Y));
                    newSuggestedOffset = point;
                }
                else
                {
                    positionOut = position;
                    pagesMoved = 0;
                    pageNumber = currentPageNumber;
                }
            }
            else
            {
                pagesMoved = 0;
                pageNumber = currentPageNumber;
            }
        }

        return positionOut;
    }

    private ITextPointer GetPositionAtPageBoundary(bool pageTop, ITextView pageTextView, ITextPointer position,
        double suggestedX)
    {
        double newSuggestedX;
        int newLinesMoved;
        ITextPointer positionOut;

        // If moving to the first/last line of the next/previous TextView, there is
        // special handling needed to position at the right suggestedX. Otherwise, TextView
        // will return the same position.
        if (pageTop)
        {
            // Move line down and line up.
            positionOut =
                pageTextView.GetPositionAtNextLine(position, suggestedX, 1, out newSuggestedX, out newLinesMoved);
            if (newLinesMoved == 1)
                positionOut = pageTextView.GetPositionAtNextLine(positionOut, newSuggestedX, -1, out newSuggestedX,
                    out newLinesMoved);
            else
                // Line down failed, so use the first position of TextView.
                positionOut = position;
        }
        else
        {
            // Move line up and line down.
            positionOut =
                pageTextView.GetPositionAtNextLine(position, suggestedX, -1, out newSuggestedX, out newLinesMoved);
            if (newLinesMoved == -1)
                positionOut = pageTextView.GetPositionAtNextLine(positionOut, newSuggestedX, 1, out newSuggestedX,
                    out newLinesMoved);
            else
                // Line up failed, so use the last position of TextView.
                positionOut = position;
        }

        return positionOut;
    }

    private DocumentPageTextView GetTextViewFromPoint(Point point, bool snap)
    {
        DocumentPageTextView textView = null;
        Rect textViewBounds;
        int i;

        // Try to find pageElement with exact hit.
        // Enumerate all inner TextViews and try to find exact hit for given Point.
        for (i = 0; i < _pageTextViews.Count; i++)
        {
            textViewBounds = TransformToAncestor(_pageTextViews[i].RenderScope,
                new Rect(_pageTextViews[i].RenderScope.RenderSize));
            if (textViewBounds.Contains(point))
            {
                textView = _pageTextViews[i];
                break;
            }
        }

        if (textView == null && snap)
        {
            // For each TextView calculate 'proximity' function.
            var textViewProximities = new double[_pageTextViews.Count];
            for (i = 0; i < _pageTextViews.Count; i++)
            {
                textViewBounds = TransformToAncestor(_pageTextViews[i].RenderScope,
                    new Rect(_pageTextViews[i].RenderScope.RenderSize));
                double horz, vert;
                if (point.X >= textViewBounds.Left && point.X <= textViewBounds.Right)
                    horz = 0;
                else
                    horz = Math.Min(Math.Abs(point.X - textViewBounds.Left), Math.Abs(point.X - textViewBounds.Right));
                if (point.Y >= textViewBounds.Top && point.Y <= textViewBounds.Bottom)
                    vert = 0;
                else
                    vert = Math.Min(Math.Abs(point.Y - textViewBounds.Top), Math.Abs(point.Y - textViewBounds.Bottom));
                textViewProximities[i] = Math.Sqrt(Math.Pow(horz, 2) + Math.Pow(vert, 2));
            }

            // Get the closest TextView according to 'proximity' function.
            var proximity = double.MaxValue;
            for (i = 0; i < textViewProximities.Length; i++)
                if (proximity > textViewProximities[i])
                {
                    proximity = textViewProximities[i];
                    textView = _pageTextViews[i];
                }
        }

        return textView;
    }

    private DocumentPageTextView GetTextViewFromPosition(ITextPointer position)
    {
        DocumentPageTextView textView = null;
        int i;

        // Try to find pageElement with exact hit.
        for (i = 0; i < _pageTextViews.Count; i++)
            if (_pageTextViews[i].Contains(position))
            {
                textView = _pageTextViews[i];
                break;
            }

        return textView;
    }

    private DocumentPageTextView GetTextViewFromPageNumber(int pageNumber)
    {
        DocumentPageTextView textView = null;
        int i;

        // Try to find pageElement with exact hit.
        for (i = 0; i < _pageTextViews.Count; i++)
            if (_pageTextViews[i].DocumentPageView.PageNumber == pageNumber)
            {
                textView = _pageTextViews[i];
                break;
            }

        return textView;
    }

    private DocumentPageTextView GetTextViewForNextPage(int pageNumber, int count, out int newPageNumber)
    {
        Invariant.Assert(count != 0);
        newPageNumber = pageNumber + count;
        var closestPageNumber = newPageNumber;
        DocumentPageTextView textView = null;
        var closestDistance = Math.Abs(count);

        for (var i = 0; i < _pageTextViews.Count; i++)
        {
            if (_pageTextViews[i].DocumentPageView.PageNumber == newPageNumber)
            {
                textView = _pageTextViews[i];
                closestPageNumber = newPageNumber;
                break;
            }

            var currentPageNumber = _pageTextViews[i].DocumentPageView.PageNumber;
            if (count > 0 && currentPageNumber > pageNumber)
            {
                var distance = currentPageNumber - pageNumber;
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    textView = _pageTextViews[i];
                    closestPageNumber = currentPageNumber;
                }
            }
            else if (count < 0 && currentPageNumber < pageNumber)
            {
                var distance = Math.Abs(currentPageNumber - pageNumber);
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    textView = _pageTextViews[i];
                    closestPageNumber = currentPageNumber;
                }
            }
        }

        if (textView != null)
        {
            newPageNumber = closestPageNumber;
        }
        else
        {
            newPageNumber = pageNumber;
            textView = GetTextViewFromPageNumber(pageNumber);
        }

        Invariant.Assert(newPageNumber >= 0);
        return textView;
    }


    private Transform GetTransformToAncestor(Visual innerScope)
    {
        // NOTE: TransformToAncestor is safe (will never throw an exception).
        var transform = innerScope.TransformToAncestor(_renderScope) as Transform;
        transform ??= Transform.Identity;
        return transform;
    }

    private Rect TransformToAncestor(Visual innerScope, Rect rect)
    {
        if (rect != Rect.Empty)
        {
            // NOTE: TransformToAncestor is safe (will never throw an exception).
            var transform = innerScope.TransformToAncestor(_renderScope);
            if (transform != null) rect = transform.TransformBounds(rect);
        }

        return rect;
    }

    private Point TransformToAncestor(Visual innerScope, Point point)
    {
        // NOTE: TransformToAncestor is safe (will never throw an exception).
        var transform = innerScope.TransformToAncestor(_renderScope);
        if (transform != null) point = transform.Transform(point);
        return point;
    }

    private Point TransformToDescendant(Visual innerScope, Point point)
    {
        // NOTE: TransformToAncestor is safe (will never throw an exception).
        var transform = innerScope.TransformToAncestor(_renderScope);
        if (transform != null)
        {
            transform = transform.Inverse;
            if (transform != null) point = transform.Transform(point);
        }

        return point;
    }

    private void OnBringPositionIntoViewCompleted(BringPositionIntoViewRequest request)
    {
        _pendingRequest = null;
        OnBringPositionIntoViewCompleted(new BringPositionIntoViewCompletedEventArgs(
            request.Position, request.Succeeded, null, false, request.UserState));
    }

    private void OnBringPointIntoViewCompleted(BringPointIntoViewRequest request)
    {
        _pendingRequest = null;
        OnBringPointIntoViewCompleted(new BringPointIntoViewCompletedEventArgs(
            request.Point, request.Position,
            request.Position != null, null, false, request.UserState));
    }

    private void OnBringLineIntoViewCompleted(BringLineIntoViewRequest request)
    {
        _pendingRequest = null;
        OnBringLineIntoViewCompleted(new BringLineIntoViewCompletedEventArgs(
            request.Position, request.SuggestedX, request.Count,
            request.NewPosition, request.NewSuggestedX, request.Count - request.NewCount,
            request.NewCount == 0, null, false, request.UserState));
    }

    private void OnBringPageIntoViewCompleted(BringPageIntoViewRequest request)
    {
        _pendingRequest = null;
        OnBringPageIntoViewCompleted(new BringPageIntoViewCompletedEventArgs(
            request.Position, request.SuggestedOffset, request.Count,
            request.NewPosition, request.NewSuggestedOffset, request.Count - request.NewCount,
            request.NewCount == 0, null, false, request.UserState));
    }

    private object OnUpdatedWorker(object o)
    {
        BringLineIntoViewRequest lineRequest;
        BringPageIntoViewRequest pageRequest;
        BringPointIntoViewRequest pointRequest;
        BringPositionIntoViewRequest positionRequest;
        ITextView pageTextView;
        ITextPointer newPosition;
        Point point;
        double suggestedX;

        if (IsValid && _pendingRequest != null)
        {
            if (_pendingRequest is BringLineIntoViewRequest)
            {
                lineRequest = (BringLineIntoViewRequest)_pendingRequest;

                // Try to find TextView for DocumentPageView with stored page number.
                pageTextView = GetTextViewFromPageNumber(lineRequest.NewPageNumber);
                if (pageTextView != null)
                {
                    // Transform to DocumentPageView coordinates
                    point = TransformToDescendant(pageTextView.RenderScope, new Point(lineRequest.NewSuggestedX, 0));
                    suggestedX = point.X;

                    // All positions have to be in the TextView boundary.
                    // Since we are quering another TextView, move requested position to its range.
                    if (lineRequest.Count > 0)
                    {
                        // Search for a point just outside the limits so that GetTextView.GetTextPositionFromPoint will not hit test
                        // inside anchored blocks unless they are offset out of the page.
                        newPosition = pageTextView.GetTextPositionFromPoint(new Point(-1, -1), true);
                        if (newPosition != null) lineRequest.NewCount -= 1;
                    }
                    else
                    {
                        newPosition =
                            pageTextView.GetTextPositionFromPoint((Point)pageTextView.RenderScope.RenderSize, true);
                        if (newPosition != null) lineRequest.NewCount += 1;
                    }

                    // If still have some lines to be moved, do another BringLineIntoView request.
                    // Otherwise the goal has been reached and fire completed event.
                    if (newPosition == null)
                    {
                        // New position cannot be found, return best result so far.
                        if (lineRequest.NewPosition == null)
                        {
                            lineRequest.NewPosition = lineRequest.Position;
                            lineRequest.NewCount = lineRequest.Count;
                        }

                        OnBringLineIntoViewCompleted(lineRequest);
                    }
                    else if (lineRequest.NewCount != 0)
                    {
                        lineRequest.NewPosition = newPosition;
                        BringLineIntoViewCore(lineRequest);
                    }
                    else
                    {
                        lineRequest.NewPosition = GetPositionAtPageBoundary(lineRequest.Count > 0, pageTextView,
                            newPosition, lineRequest.NewSuggestedX);
                        OnBringLineIntoViewCompleted(lineRequest);
                    }
                }
                else if (IsPageNumberOutOfRange(lineRequest.NewPageNumber))
                {
                    OnBringLineIntoViewCompleted(lineRequest);
                }
            }
            else if (_pendingRequest is BringPageIntoViewRequest)
            {
                pageRequest = (BringPageIntoViewRequest)_pendingRequest;

                // Try to find TextView for DocumentPageView with stored page number.
                pageTextView = GetTextViewFromPageNumber(pageRequest.NewPageNumber);
                if (pageTextView != null)
                {
                    // Transform to DocumentPageView coordinates
                    point = TransformToDescendant(pageTextView.RenderScope, pageRequest.NewSuggestedOffset);
                    var suggestedOffset = point;

                    Invariant.Assert(pageRequest.NewCount != 0);
                    newPosition = pageTextView.GetTextPositionFromPoint(suggestedOffset, true);
                    if (newPosition != null)
                        pageRequest.NewCount =
                            pageRequest.Count > 0 ? pageRequest.NewCount - 1 : pageRequest.NewCount + 1;

                    // If still have some lines to be moved, do another BringLineIntoView request.
                    // Otherwise the goal has been reached and fire completed event.
                    if (newPosition == null)
                    {
                        // New position cannot be found, return best result so far.
                        if (pageRequest.NewPosition == null)
                        {
                            pageRequest.NewPosition = pageRequest.Position;
                            pageRequest.NewCount = pageRequest.Count;
                        }

                        OnBringPageIntoViewCompleted(pageRequest);
                    }
                    else if (pageRequest.NewCount != 0)
                    {
                        pageRequest.NewPosition = newPosition;
                        BringPageIntoViewCore(pageRequest);
                    }
                    else
                    {
                        pageRequest.NewPosition = newPosition;
                        OnBringPageIntoViewCompleted(pageRequest);
                    }
                }
                else if (IsPageNumberOutOfRange(pageRequest.NewPageNumber))
                {
                    OnBringPageIntoViewCompleted(pageRequest);
                }
            }
            else if (_pendingRequest is BringPointIntoViewRequest)
            {
                pointRequest = (BringPointIntoViewRequest)_pendingRequest;

                pageTextView = GetTextViewFromPoint(pointRequest.Point, true);
                if (pageTextView != null)
                {
                    // Transform to DocumentPageView coordinates and query inner TextView
                    point = TransformToDescendant(pageTextView.RenderScope, pointRequest.Point);
                    pointRequest.Position = pageTextView.GetTextPositionFromPoint(point, true);
                }

                OnBringPointIntoViewCompleted(pointRequest);
            }
            else if (_pendingRequest is BringPositionIntoViewRequest)
            {
                positionRequest = (BringPositionIntoViewRequest)_pendingRequest;
                positionRequest.Succeeded = positionRequest.Position.HasValidLayout;
                OnBringPositionIntoViewCompleted(positionRequest);
            }
        }

        return null;
    }

    private bool IsPageNumberOutOfRange(int pageNumber)
    {
        if (pageNumber < 0) return true;

        var document = _viewer.Document;
        if (document == null) return true;

        var documentPaginator = document.DocumentPaginator;

        if (documentPaginator == null) return true;

        if (documentPaginator.IsPageCountValid && pageNumber >= documentPaginator.PageCount) return true;

        return false;
    }


    private class BringIntoViewRequest
    {
        internal readonly object UserState;

        internal BringIntoViewRequest(object userState)
        {
            UserState = userState;
        }
    }

    private class BringPositionIntoViewRequest : BringIntoViewRequest
    {
        internal readonly ITextPointer Position;
        internal bool Succeeded;

        internal BringPositionIntoViewRequest(ITextPointer position, object userState)
            : base(userState)
        {
            Position = position;
            Succeeded = false;
        }
    }

    private class BringPointIntoViewRequest : BringIntoViewRequest
    {
        internal readonly Point Point;
        internal ITextPointer Position;

        internal BringPointIntoViewRequest(Point point, object userState)
            : base(userState)
        {
            Point = point;
            Position = null;
        }
    }

    private class BringLineIntoViewRequest : BringIntoViewRequest
    {
        internal readonly int Count;
        internal readonly ITextPointer Position;
        internal readonly double SuggestedX;
        internal int NewCount;
        internal int NewPageNumber;
        internal ITextPointer NewPosition;
        internal double NewSuggestedX;

        internal BringLineIntoViewRequest(ITextPointer position, double suggestedX, int count, object userState)
            : base(userState)
        {
            Position = position;
            SuggestedX = suggestedX;
            Count = count;
            NewPosition = position;
            NewSuggestedX = suggestedX;
            NewCount = count;
        }
    }

    private class BringPageIntoViewRequest : BringIntoViewRequest
    {
        internal readonly int Count;
        internal readonly ITextPointer Position;
        internal readonly Point SuggestedOffset;
        internal int NewCount;
        internal int NewPageNumber;
        internal ITextPointer NewPosition;
        internal Point NewSuggestedOffset;

        internal BringPageIntoViewRequest(ITextPointer position, Point suggestedOffset, int count, object userState)
            : base(userState)
        {
            Position = position;
            SuggestedOffset = suggestedOffset;
            Count = count;
            NewPosition = position;
            NewSuggestedOffset = suggestedOffset;
            NewCount = count;
        }
    }
}