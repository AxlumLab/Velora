// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: DocumentGrid displays DocumentPaginator content in a grid-like
//              arrangement and is used by DocumentViewer to display documents.
//


using System.Collections;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using MS.Utility;

namespace MS.Internal.Documents;

internal class DocumentGrid : FrameworkElement, IDocumentScrollInfo
{
    private const int _backgroundVisualIndex = 0;
    private const int _firstPageVisualIndex = 1;

    //Constants for line scrolling amounts
    private const double _verticalLineScrollAmount = 16.0;
    private const double _horizontalLineScrollAmount = 16.0;

    //Constants for MeasureCore constraints
    //We use this size if we're placed inside a "Size-To-Parent" container like
    //ScrollViewer or StackPanel and are given Infinite constraints.
    private readonly Size _defaultConstraint = new(250.0, 250.0);

    // Data for Properties

    //Store all our visual children (pages) here
    private VisualCollection _childrenCollection;

    // We create a Border with a transparent background so that it can
    // participate in Hit-Testing (which allows click events like those
    // for our Context Menu to work).  This border is displayed behind
    // the displayed pages so that "dead space" surrounding the pages can
    // be clicked on.
    private Border _documentGridBackground;

    // The viewing mode (columns, fit, etc...) last used to request a layout.
    private DocumentLayout _documentLayout =
        new(1, ViewMode.SetColumns);

    private int _documentLayoutsPending;
    private bool _firstRowLayout = true;
    private int _firstVisibleRow;
    private double _horizontalOffset;

    // Flags
    private bool _isLayoutRequested; //Whether we have requested a layout from the RowCache.

    // The last ExtentWidth and VerticalOffsets encountered in
    // OnRowCacheChanged, used to determine whether to tweak the HorizontalOffset.
    private double _lastRowChangeExtentWidth;
    private double _lastRowChangeVerticalOffset;
    private int _lastVisiblePageNumber;
    private DispatcherOperation _makeVisibleDispatcher;

    //Information for MakeVisible operations involving pages that are not
    //yet visible.
    private int _makeVisiblePageNeeded = -1;


    // Our Caches
    private PageCache _pageCache;
    private bool _pageJumpAfterLayout; //Whether we need to bring a page into view after layout
    private int _pageJumpAfterLayoutPageNumber; //The page to jump to after layout

    // Our collection of currently-displayed pages.

    // The previous constraint passed to ArrangeCore.
    private Size _previousConstraint;
    private RowCache _rowCache;

    // RubberBand selector used for rubberband selection.
    private RubberbandSelector _rubberBandSelector;

    // The pivot rows last used to form the basis of a layout.
    private RowInfo _savedPivotRow;
    private bool _scrollChangedEventAttached; //Whether or not we've attached a ScrollChanged event to our ScrollViewer.
    private ScrollViewer _scrollOwner;

    //DispatcherOperations used for executing time-consuming property changes in the background.
    private DispatcherOperation _setScaleOperation;
    private bool _showPageBorders = true;

    // Editing
    private ITextContainer _textContainer;
    private double _verticalOffset;
    private int _visibleRowCount;

    static DocumentGrid()
    {
        //Register for the RequestBringIntoView event so we can get BIV events for
        //TextEditor IP movements.
        EventManager.RegisterClassHandler(typeof(DocumentGrid),
            RequestBringIntoViewEvent,
            new RequestBringIntoViewEventHandler(OnRequestBringIntoView));
        //Register the default ContextMenu
        DocumentGridContextMenu.RegisterClassHandler();
    }

    public DocumentGrid()
    {
        Initialize();
    }

    protected override int VisualChildrenCount =>
        // _childrenCollection cannot be null since its initialized in the constructor
        _childrenCollection.Count;


    private bool IsViewportNonzero => ViewportWidth != 0.0 && ViewportHeight != 0.0;

    private TextEditor TextEditor
    {
        get
        {
            if (DocumentViewerOwner != null) return DocumentViewerOwner.TextEditor;

            return null;
        }
    }

    private double MouseWheelVerticalScrollAmount =>
        //SystemParameters.WheelScrollLines indicates the number of lines to
        //scroll when the wheel is moved one "click," we multiply this by
        //our scroll amount to get the number of pixels to move.
        _verticalLineScrollAmount * SystemParameters.WheelScrollLines;

    private bool CanMouseWheelVerticallyScroll => CanVerticallyScroll && SystemParameters.WheelScrollLines > 0;

    private double MouseWheelHorizontalScrollAmount =>
        //SystemParameters.WheelScrollLines indicates the number of lines to
        //scroll when the wheel is moved one "click," we multiply this by
        //our scroll amount to get the number of pixels to move.
        _horizontalLineScrollAmount * SystemParameters.WheelScrollLines;

    private bool CanMouseWheelHorizontallyScroll => CanHorizontallyScroll && SystemParameters.WheelScrollLines > 0;

    private double CurrentMinimumScale =>
        _documentLayout.ViewMode == ViewMode.Thumbnails
            ? DocumentViewerConstants.MinimumThumbnailsScale
            : DocumentViewerConstants.MinimumScale;


    public void LineUp()
    {
        if (CanVerticallyScroll) SetVerticalOffsetInternal(VerticalOffset - _verticalLineScrollAmount);
    }

    public void LineDown()
    {
        if (CanVerticallyScroll)
        {
            SetVerticalOffsetInternal(VerticalOffset + _verticalLineScrollAmount);

            //Perf Tracing - Mark LineDown Start
            EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordXPS, EventTrace.Event.WClientDRXLineDown);
        }
    }

    public void LineLeft()
    {
        if (CanHorizontallyScroll) SetHorizontalOffsetInternal(HorizontalOffset - _horizontalLineScrollAmount);
    }

    public void LineRight()
    {
        if (CanHorizontallyScroll) SetHorizontalOffsetInternal(HorizontalOffset + _horizontalLineScrollAmount);
    }

    public void PageUp()
    {
        SetVerticalOffsetInternal(VerticalOffset - ViewportHeight);
    }

    public void PageDown()
    {
        SetVerticalOffsetInternal(VerticalOffset + ViewportHeight);

        //Perf Tracing - Mark PageDown Start
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordXPS, EventTrace.Event.WClientDRXPageDown,
            (int)VerticalOffset);
    }

    public void PageLeft()
    {
        SetHorizontalOffsetInternal(HorizontalOffset - ViewportWidth);
    }

    public void PageRight()
    {
        SetHorizontalOffsetInternal(HorizontalOffset + ViewportWidth);
    }

    public void MouseWheelUp()
    {
        if (CanMouseWheelVerticallyScroll)
            SetVerticalOffsetInternal(VerticalOffset - MouseWheelVerticalScrollAmount);
        else
            PageUp();
    }

    public void MouseWheelDown()
    {
        if (CanMouseWheelVerticallyScroll)
            SetVerticalOffsetInternal(VerticalOffset + MouseWheelVerticalScrollAmount);
        else
            PageDown();
    }

    public void MouseWheelLeft()
    {
        if (CanMouseWheelHorizontallyScroll)
            SetHorizontalOffsetInternal(HorizontalOffset - MouseWheelHorizontalScrollAmount);
        else
            PageLeft();
    }

    public void MouseWheelRight()
    {
        if (CanMouseWheelHorizontallyScroll)
            SetHorizontalOffsetInternal(HorizontalOffset + MouseWheelHorizontalScrollAmount);
        else
            PageRight();
    }

    public Rect MakeVisible(Visual v, Rect r)
    {
        if (Content != null && v != null)
        {
            var cp = Content.GetObjectPosition(v);
            MakeContentPositionVisibleAsync(new MakeVisibleData(v, cp, r));
        }

        return r;
    }

    public Rect MakeVisible(object o, Rect r, int pageNumber)
    {
        var cp = Content.GetObjectPosition(o);
        MakeVisibleAsync(new MakeVisibleData(o as Visual, cp, r), pageNumber);
        return r;
    }

    public void MakeSelectionVisible()
    {
        //We can only continue if we have a TextEditor attached...
        if (TextEditor != null && TextEditor.Selection != null)
        {
            //Get the TextPointer for the start of our selection.
            var tp = TextEditor.Selection.Start;

            //Ensure that the TextPointer we use has gravity set to forwards (or into
            //the selection) so that the selected text is always displayed.
            tp = tp.CreatePointer(LogicalDirection.Forward);

            //If the TextPointer is also a ContentPosition, we can
            //make that ContentPosition visible.
            var cp = tp as ContentPosition;
            MakeContentPositionVisibleAsync(new MakeVisibleData(null, cp, Rect.Empty));
        }
    }

    public void MakePageVisible(int pageNumber)
    {
        //If we're moving more than one page then this is a "page jump"
        //and we should log the perf event.
        if (Math.Abs(pageNumber - FirstVisiblePageNumber) > 1)
            //Perf Tracing - Mark Page Jump Start
            EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordXPS, EventTrace.Event.WClientDRXPageJump,
                FirstVisiblePageNumber, pageNumber);

        //Clip the offset into range for out-of-range page numbers
        if (pageNumber < 0)
        {
            //Clip to the top-left of the document
            SetVerticalOffsetInternal(0.0d);
            SetHorizontalOffsetInternal(0.0d);
        }
        else if (pageNumber >= _pageCache.PageCount || _rowCache.RowCount == 0)
        {
            //If the doc is done loading, then this page is out of range.
            if (_pageCache.IsPaginationCompleted && _rowCache.HasValidLayout)
            {
                //Clip to the bottom-right of the document
                SetVerticalOffsetInternal(ExtentHeight);
                SetHorizontalOffsetInternal(ExtentWidth);
            }
            else
            {
                //The doc is not done loading.
                //Wait for the page to be laid out and try again.
                _pageJumpAfterLayout = true;
                _pageJumpAfterLayoutPageNumber = pageNumber;
            }
        }
        else
        {
            //This page is valid, so scroll to it now.
            var scrolledRow = _rowCache.GetRowForPageNumber(pageNumber);
            SetVerticalOffsetInternal(scrolledRow.VerticalOffset);

            //Calculate the Horizontal offset of the page we're bringing into view:
            var horizontalOffset = GetHorizontalOffsetForPage(scrolledRow, pageNumber);
            SetHorizontalOffsetInternal(horizontalOffset);
        }
    }

    public void ScrollToNextRow()
    {
        //We change our vertical offset to be the offset of the next row (if there is one).
        //If there isn't, we do nothing.
        var nextRow = _firstVisibleRow + 1;

        if (nextRow < _rowCache.RowCount)
        {
            //Get the next row.
            var row = _rowCache.GetRow(nextRow);
            SetVerticalOffsetInternal(row.VerticalOffset);
        }
    }

    public void ScrollToPreviousRow()
    {
        //We change our vertical offset to be the offset of the previous row (if there is one).
        var previousRow = _firstVisibleRow - 1;

        if (previousRow >= 0 && previousRow < _rowCache.RowCount)
        {
            //Get the previous row.
            var row = _rowCache.GetRow(previousRow);
            SetVerticalOffsetInternal(row.VerticalOffset);
        }
    }

    public void ScrollToHome()
    {
        //We just set the VerticalOffset to 0.
        SetVerticalOffsetInternal(0);
    }

    public void ScrollToEnd()
    {
        //We just set the VerticalOffset to our document's extent.
        SetVerticalOffsetInternal(ExtentHeight);
    }

    public void SetScale(double scale)
    {
        if (!DoubleUtil.AreClose(scale, Scale))
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(scale, 0.0);

            if (!Helper.IsDoubleValid(scale)) throw new ArgumentOutOfRangeException(nameof(scale));

            QueueSetScale(scale);
        }
    }

    public void SetColumns(int columns)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(columns, 1);

        //Perf Tracing - Mark Layout Change Start
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordXPS, EventTrace.Event.WClientDRXLayoutBegin);

        QueueUpdateDocumentLayout(new DocumentLayout(columns, ViewMode.SetColumns));
    }

    public void FitColumns(int columns)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(columns, 1);

        //Perf Tracing - Mark Layout Change Start
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordXPS, EventTrace.Event.WClientDRXLayoutBegin);

        QueueUpdateDocumentLayout(new DocumentLayout(columns, ViewMode.FitColumns));
    }

    public void FitToPageWidth()
    {
        //Perf Tracing - Mark Layout Change Start
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordXPS, EventTrace.Event.WClientDRXLayoutBegin);

        QueueUpdateDocumentLayout(
            new DocumentLayout(1 /* one column */, ViewMode.PageWidth));
    }

    public void FitToPageHeight()
    {
        //Perf Tracing - Mark Layout Change Start
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordXPS, EventTrace.Event.WClientDRXLayoutBegin);

        QueueUpdateDocumentLayout(
            new DocumentLayout(1 /* one column */, ViewMode.PageHeight));
    }

    public void ViewThumbnails()
    {
        //Perf Tracing - Mark Layout Change Start
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordXPS, EventTrace.Event.WClientDRXLayoutBegin);

        QueueUpdateDocumentLayout(
            new DocumentLayout(1 /* one column, arbitrary */, ViewMode.Thumbnails));
    }


    public bool CanHorizontallyScroll { get; set; }

    public bool CanVerticallyScroll { get; set; }

    public double ExtentWidth => _rowCache.ExtentWidth;

    public double ExtentHeight => _rowCache.ExtentHeight;

    public double ViewportWidth { get; private set; }

    public double ViewportHeight { get; private set; }

    public double HorizontalOffset
    {
        get
        {
            //Clip HorizontalOffset into range.
            var clippedHorizontalOffset = Math.Min(_horizontalOffset, ExtentWidth - ViewportWidth);
            clippedHorizontalOffset = Math.Max(clippedHorizontalOffset, 0.0);

            return clippedHorizontalOffset;
        }
    }

    public void SetHorizontalOffset(double offset)
    {
        if (!DoubleUtil.AreClose(_horizontalOffset, offset))
        {
            if (double.IsNaN(offset)) throw new ArgumentOutOfRangeException(nameof(offset));

            // If there aren't any pending document layout delegates, then change
            // the HorizontalOffset immediately, otherwise schedule a delegate for it.
            if (_documentLayoutsPending == 0)
                SetHorizontalOffsetInternal(offset);
            else
                QueueUpdateDocumentLayout(new DocumentLayout(offset, ViewMode.SetHorizontalOffset));
        }
    }

    public double VerticalOffset
    {
        get
        {
            //Clip VerticalOffset into range.
            var clippedVerticalOffset = Math.Min(_verticalOffset, ExtentHeight - ViewportHeight);
            clippedVerticalOffset = Math.Max(clippedVerticalOffset, 0.0);

            return clippedVerticalOffset;
        }
    }

    public void SetVerticalOffset(double offset)
    {
        if (!DoubleUtil.AreClose(_verticalOffset, offset))
        {
            if (double.IsNaN(offset)) throw new ArgumentOutOfRangeException(nameof(offset));

            // If there aren't any pending document layout delegates, then change
            // the VerticalOffset immediately, otherwise schedule a delegate for it.
            if (_documentLayoutsPending == 0)
                SetVerticalOffsetInternal(offset);
            else
                QueueUpdateDocumentLayout(new DocumentLayout(offset, ViewMode.SetVerticalOffset));
        }
    }

    public DynamicDocumentPaginator Content
    {
        get =>
            //_pageCache is guaranteed to be non-null as it's created in the
            //Constructor.
            _pageCache.Content;
        set
        {
            //_pageCache is guaranteed to be non-null as it's created in the
            //Constructor.
            if (value != _pageCache.Content)
            {
                //Null out our TextContainer.  It will be created as needed.
                _textContainer = null;

                //Remove our old events from the content
                _pageCache.Content?.GetPageNumberCompleted -= OnGetPageNumberCompleted;

                //Remove our ScrollChanged events from our ScrollViewer
                if (ScrollOwner != null)
                {
                    ScrollOwner.ScrollChanged -= OnScrollChanged;
                    _scrollChangedEventAttached = false;
                }

                //Assign the new content
                _pageCache.Content = value;

                //Add our new events to the content
                _pageCache.Content?.GetPageNumberCompleted += OnGetPageNumberCompleted;

                //Clear out our visual collection so that the old pages (pointing to old content)
                //will be replaced with new ones on the next Measure/Arrange pass.
                ResetVisualTree(false /*pruneOnly*/);
                ResetPageViewCollection();

                //Reset our visible pages.
                FirstVisiblePageNumber = 0;
                _lastVisiblePageNumber = 0;

                // Perf Tracing - PageVisible Changed
                EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordXPS, EventTrace.Event.WClientDRXPageVisible,
                    FirstVisiblePageNumber, _lastVisiblePageNumber);

                _lastRowChangeExtentWidth = 0.0;
                _lastRowChangeVerticalOffset = 0.0;

                //Cause the new content to be laid out in the same fashion as
                //the previous content.
                //If the view is Thumbnails we'll change it to SetColumns
                //so that the Column count will be maintained.  This is done
                //because we're getting new content which initially has 0
                //pages and a Thumbnail view only gives decent results after
                //the entire content has been loaded; since we don't want to provide a
                //"jarring" situation (where layout suddenly changes after the content's loaded)
                //we use SetColumns to maintain the same exact layout as the old content.
                //(This is consistent with DocumentViewer's overall behavior -- any view setting is
                //a "one time thing" and isn't recomputed if the content changes.)
                if (_documentLayout.ViewMode == ViewMode.Thumbnails) _documentLayout.ViewMode = ViewMode.SetColumns;
                QueueUpdateDocumentLayout(_documentLayout);

                //Invalidate Measure and our IDSI so that properties changed
                //by the content assignment will be properly updated.
                InvalidateMeasure();
                InvalidateDocumentScrollInfo();
            }
        }
    }

    public int PageCount => _pageCache.PageCount;

    public int FirstVisiblePageNumber { get; private set; }

    public double Scale => _rowCache.Scale;

    public int MaxPagesAcross { get; private set; } = 1;

    public double VerticalPageSpacing
    {
        get => _rowCache.VerticalPageSpacing;

        set
        {
            if (!Helper.IsDoubleValid(value)) throw new ArgumentOutOfRangeException(nameof(value));

            _rowCache.VerticalPageSpacing = value;
        }
    }

    public double HorizontalPageSpacing
    {
        get => _rowCache.HorizontalPageSpacing;

        set
        {
            if (!Helper.IsDoubleValid(value)) throw new ArgumentOutOfRangeException(nameof(value));

            _rowCache.HorizontalPageSpacing = value;
        }
    }

    public bool ShowPageBorders
    {
        get => _showPageBorders;

        set
        {
            if (_showPageBorders != value)
            {
                _showPageBorders = value;

                //Update our pages' ShowPageBorder properties.
                //Get the current Visual Collection, which contains our pages.
                var count = _childrenCollection.Count;
                for (var i = 0; i < count; i++)
                {
                    var dp = _childrenCollection[i] as DocumentGridPage;

                    dp?.ShowPageBorders = _showPageBorders;
                }
            }
        }
    }

    public bool LockViewModes { get; set; }

    public ITextContainer TextContainer
    {
        get
        {
            if (_textContainer == null)
                if (Content != null)
                    if (Content is IServiceProvider isp)
                        _textContainer = (ITextContainer)isp.GetService(typeof(ITextContainer));

            return _textContainer;
        }
    }

    public ITextView TextView
    {
        get
        {
            if (TextEditor != null) return TextEditor.TextView;

            return null;
        }
    }

    public ReadOnlyCollection<DocumentPageView> PageViews { get; private set; }

    public ScrollViewer ScrollOwner
    {
        get => _scrollOwner;

        set
        {
            _scrollOwner = value;
            InvalidateDocumentScrollInfo();
        }
    }

    public DocumentViewer DocumentViewerOwner { get; set; }


    internal DocumentPage GetDocumentPageFromPoint(Point point)
    {
        var dp = GetDocumentPageViewFromPoint(point);

        // if we hit a DocumentPageView we can return its DocumentPage.
        if (dp != null) return dp.DocumentPage;

        //Nothing hit, return null.
        return null;
    }


    protected override Visual GetVisualChild(int index)
    {
        if (_childrenCollection == null || index < 0 || index >= _childrenCollection.Count)
            throw new ArgumentOutOfRangeException(nameof(index), index, SR.Visual_ArgumentOutOfRange);

        return _childrenCollection[index];
    }

    protected override Size MeasureOverride(Size constraint)
    {
        // If layoutSize is infinity, we need to return our absolute smallest size.
        // This might happen if we are inside an element which sizes-to-content.
        // For DocumentGrid, we use a hard coded constraint.
        if (double.IsInfinity(constraint.Width) || double.IsInfinity(constraint.Height))
            constraint = _defaultConstraint;

        //Determine which pages are visible at the current offset given the current constraint.
        RecalculateVisualPages(VerticalOffset, constraint);

        //Get our visual children count...
        var count = _childrenCollection.Count;

        //Now go through our child collection and measure all the pages to their sizes.
        for (var i = 0; i < count; i++)
            //This should be our background.
            if (i == _backgroundVisualIndex)
            {
                if (_childrenCollection[i] is not Border background)
                    throw new InvalidOperationException(SR.DocumentGridVisualTreeContainsNonBorderAsFirstElement);

                //We measure this to the size of our constraint.
                background.Measure(constraint);
            }
            //Otherwise it's a page.
            else
            {
                //Ensure that this is actually a DocumentGridPage.  If it is not,
                //Then someone's been mucking with our VisualTree, so we'll throw.
                if (_childrenCollection[i] is not DocumentGridPage page)
                    throw new InvalidOperationException(SR.DocumentGridVisualTreeContainsNonDocumentGridPage);

                //Get the cached size of this page and scale it to our current scale factor.
                var pageSize = _pageCache.GetPageSize(page.PageNumber);
                pageSize.Width *= Scale;
                pageSize.Height *= Scale;

                //Measure the page if necessary.
                if (!page.IsMeasureValid)
                {
                    page.Measure(pageSize);

                    //See if the cached size has changed since we Measured.
                    //This can happen if in the course of Measuring the page
                    //a GetPageAsync() calls back immediately with the real page size.
                    //If this happens we need to re-measure the page before we finish here,
                    //otherwise we'll end up with a page that's Measured to one size
                    //and Arranged to another, which looks bad.
                    var newPageSize = _pageCache.GetPageSize(page.PageNumber);
                    if (newPageSize != Size.Empty)
                    {
                        newPageSize.Width *= Scale;
                        newPageSize.Height *= Scale;
                        if (newPageSize.Width != pageSize.Width ||
                            newPageSize.Height != pageSize.Height)
                            //Measure again.
                            page.Measure(newPageSize);
                    }
                }
            }

        return constraint;
    }

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        if (ViewportHeight != arrangeSize.Height ||
            ViewportWidth != arrangeSize.Width)
        {
            //Update our Viewport sizes
            ViewportWidth = arrangeSize.Width;
            ViewportHeight = arrangeSize.Height;

            if (LockViewModes && IsViewLoaded())
                if (FirstVisiblePageNumber < _pageCache.PageCount && _rowCache.HasValidLayout)
                {
                    //If we're locking the view modes and we have loaded content, then we need to re-apply
                    //the last mode setting since our constraint has changed
                    ApplyViewParameters(_rowCache.GetRowForPageNumber(FirstVisiblePageNumber));
                    MeasureOverride(arrangeSize);
                }

            UpdateTextView();
        }

        //If we have a non-zero viewport size, we should execute any
        //requests for layout that may have been made but were unable
        //to complete due to a zero viewport size.
        if (IsViewportNonzero)
            if (ExecutePendingLayoutRequests())
                //We need to re-do layout (RowCache has changed), so call measure here
                //to ensure everything's updated accordingly.
                MeasureOverride(arrangeSize);

        //If our constraint size has changed then we need to
        //alert our parents so they can update their ViewportWidth/Height properties.
        if (_previousConstraint != arrangeSize)
        {
            _previousConstraint = arrangeSize;
            InvalidateDocumentScrollInfo();
        }

        //Now we go through the visible rows and arrange the pages within them.
        //Get our visual collection count
        var count = _childrenCollection.Count;

        //If we have no visual children, there's nothing to arrange
        //so quit now.
        if (count == 0) return arrangeSize;

        //Arrange the background first.  This is always child 0.
        //The background takes up the entire constraint.
        var background = _childrenCollection[_backgroundVisualIndex] as UIElement;
        background.Arrange(new Rect(new Point(0, 0), arrangeSize));

        //The offsets for the current page being arranged.

        //The current visual child (aka DocumentGridPage) we're arranging.
        //The first child in our tree is always the background so we start at
        //1 which is our first page.
        var visualChild = _firstPageVisualIndex;

        //Now walk through the visible rows and arrange the pages therein.
        for (var row = _firstVisibleRow; row < _firstVisibleRow + _visibleRowCount; row++)
        {
            //Calculate the position for this row.
            CalculateRowOffsets(row, out var xOffset, out var yOffset);

            //Get the current row.
            var currentRow = _rowCache.GetRow(row);

            //Now we can lay out this row.
            for (var page = currentRow.FirstPage; page < currentRow.FirstPage + currentRow.PageCount; page++)
            {
                //This should never, ever happen so we'll throw if it does.
                if (visualChild > _childrenCollection.Count - 1)
                    throw new InvalidOperationException(SR.DocumentGridVisualTreeOutOfSync);

                //Get the cached size of this page.
                var pageSize = _pageCache.GetPageSize(page);

                //Scale it by our scale factor
                pageSize.Width *= Scale;
                pageSize.Height *= Scale;

                //Arrange the page if necessary
                if (_childrenCollection[visualChild] is UIElement uiPage)
                {
                    Point pageOffset;
                    //Move the page to the right place based on the FlowDirection of the content.
                    if (_pageCache.IsContentRightToLeft)
                        pageOffset = new Point(Math.Max(ViewportWidth, ExtentWidth) - (xOffset + pageSize.Width),
                            yOffset);
                    else
                        pageOffset = new Point(xOffset, yOffset);
                    uiPage.Arrange(new Rect(pageOffset, pageSize));
                }
                else
                {
                    throw new InvalidOperationException(SR.DocumentGridVisualTreeContainsNonUIElement);
                }

                //Increment our horizontal offset to point to where the next page should go.
                xOffset += pageSize.Width + HorizontalPageSpacing;

                //Move to the next page.
                visualChild++;
            }
        }

        // As we scroll we need to keep the AdornerLayer up-to-date.
        // This ensures that annotation components scroll with the content.
        var layer = AdornerLayer.GetAdornerLayer(this);
        if (layer != null && layer.GetAdorners(this) != null)
            layer.Update(this);

        return arrangeSize;
    }

    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        //Determine whether either Alt key is being held at this moment.
        var altKeyDown = Keyboard.IsKeyDown(Key.LeftAlt) || Keyboard.IsKeyDown(Key.RightAlt);

        //If the Alt key is held and we aren't currently in RubberBandSelection mode,
        //we can create and attach our RubberBandSelector now.
        //We'll stay in this mode until the mouse is clicked without the Alt key held.
        if (altKeyDown && _rubberBandSelector == null)
        {
            //See if our content implements IServiceProvider.
            if (Content is IServiceProvider serviceProvider)
            {
                //See if our content supports rubber band selection.
                _rubberBandSelector = serviceProvider.GetService(typeof(RubberbandSelector)) as RubberbandSelector;

                if (_rubberBandSelector != null)
                {
                    DocumentViewerOwner.Focus(); // text editor needs to be focused when cleared
                    ITextRange textRange = TextEditor.Selection;
                    textRange.Select(textRange.Start, textRange.Start); //clear selection
                    DocumentViewerOwner.IsSelectionEnabled = false;

                    _rubberBandSelector.AttachRubberbandSelector(this); //attach the Rubber band selector.
                }
            }
        }
        //We got a mouse-down event and the Alt key is not being held, so we revert back
        //to normal selection mode now.
        else if (!altKeyDown && _rubberBandSelector != null)
        {
            //Detach the Rubberband Selector
            _rubberBandSelector?.DetachRubberbandSelector();
            _rubberBandSelector = null;

            DocumentViewerOwner.IsSelectionEnabled = true;
        }
    }

    protected internal override void OnVisualParentChanged(DependencyObject oldParent)
    {
        base.OnVisualParentChanged(oldParent);

        // No need for a reset if we don't have a parent since there is no AdornerLayer
        // to add HighlightVisuals back to.
        if (VisualTreeHelper.GetParent(this) != null)
            // Do a full reset, we want to ensure even visible pages are reset.
            ResetVisualTree(false);
    }


    private void RecalculateVisualPages(double offset, Size constraint)
    {
        //Do we actually have any rows in the cache?
        //If not, we can just clear our visual collection and return.
        if (_rowCache.RowCount == 0)
        {
            ResetVisualTree(false /*pruneOnly*/);
            ResetPageViewCollection();
            _firstVisibleRow = 0;
            _visibleRowCount = 0;
            FirstVisiblePageNumber = 0;
            _lastVisiblePageNumber = 0;

            // Perf Tracing - PageVisible Changed
            EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordXPS, EventTrace.Event.WClientDRXPageVisible,
                FirstVisiblePageNumber, _lastVisiblePageNumber);

            return;
        }


        //Ask the RowCache for the currently visible rows.
        _rowCache.GetVisibleRowIndices(offset,
            offset + constraint.Height,
            out var newFirstVisibleRow,
            out var newVisibleRowCount);

        //Do we have no visible rows at all?  Then clear the Visual collection and return.
        if (newVisibleRowCount == 0)
        {
            ResetVisualTree(false /*pruneOnly*/);
            ResetPageViewCollection();
            _firstVisibleRow = 0;
            _visibleRowCount = 0;
            FirstVisiblePageNumber = 0;
            _lastVisiblePageNumber = 0;

            // Perf Tracing - PageVisible Changed
            EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordXPS, EventTrace.Event.WClientDRXPageVisible,
                FirstVisiblePageNumber, _lastVisiblePageNumber);

            return;
        }

        //Now walk through each visible row and compare the pages therein
        //with the current set of pages in our Visual Collection.
        //New pages are inserted into the collection, unused pages are removed.

        //Get the current first and last pages visible.
        var firstPage = -1;
        var lastPage = -1;

        //If we have more visuals than just the background (element 0)
        //then we have pages, so get the page numbers from them.
        if (_childrenCollection.Count > _firstPageVisualIndex)
        {
            firstPage = _childrenCollection[1] is DocumentGridPage firstDp ? firstDp.PageNumber : -1;

            lastPage = _childrenCollection[^1] is DocumentGridPage lastDp ? lastDp.PageNumber : -1;
        }


        //Update our First & LastVisiblePage properties
        var firstRow = _rowCache.GetRow(newFirstVisibleRow);
        FirstVisiblePageNumber = firstRow.FirstPage;
        var lastRow = _rowCache.GetRow(newFirstVisibleRow + newVisibleRowCount - 1);
        _lastVisiblePageNumber = lastRow.FirstPage + lastRow.PageCount - 1;

        // Perf Tracing - PageVisible Changed
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordXPS, EventTrace.Event.WClientDRXPageVisible,
            FirstVisiblePageNumber, _lastVisiblePageNumber);

        //Update our cached visible row info (used by Measure/Arrange)
        _firstVisibleRow = newFirstVisibleRow;
        _visibleRowCount = newVisibleRowCount;


        //If IDSI properties have changed (namely the First/LastVisiblePage properties) we invalidate them now.
        if (FirstVisiblePageNumber != firstPage ||
            _lastVisiblePageNumber != lastPage)
        {
            //Create our temporary VisualCollection, which will hold the new list of
            //visible pages.
            ArrayList visiblePages = new();

            //Now walk through the visible rows and add the pages to our temporary list.
            for (var i = _firstVisibleRow; i < _firstVisibleRow + _visibleRowCount; i++)
            {
                //Get the row
                var currentRow = _rowCache.GetRow(i);

                //Walk through the row
                for (var j = currentRow.FirstPage; j < currentRow.FirstPage + currentRow.PageCount; j++)
                    //Is this page new?
                    if (j < firstPage || j > lastPage || _childrenCollection.Count <= _firstPageVisualIndex)
                    {
                        //Create a new page and add it to our temporary visual collection.
                        DocumentGridPage dp = new(Content)
                        {
                            ShowPageBorders = ShowPageBorders,
                            PageNumber = j
                        };

                        //Attach the Loaded event handler
                        dp.PageLoaded += OnPageLoaded;
                        visiblePages.Add(dp);
                    }
                    else
                    {
                        //This page already exists in our visual collection, so we copy that entry over
                        //from the visual collection instead of creating a new page.
                        //(We start at 1 to skip over the background visual.)
                        visiblePages.Add(_childrenCollection[_firstPageVisualIndex + j - Math.Max(0, firstPage)]);
                    }
            }

            //Copy our new visible page collection over to the VisualCollection and update
            //the MultiPageTextView's list of visible DocumentPageViews.
            //First, prune our visual tree so it only contains the set of pages that are visible
            //before and after the layout change.
            ResetVisualTree(true /*pruneOnly*/);

            Collection<DocumentPageView> documentPageViews =
                new();

            //State machine for updating visual collection without removing still-visible pages
            //from the collection:
            //We walk through the set of visible pages that we computed above.
            //We insert new pages before existing pages, and add pages after existing pages.
            //
            //We take advantage of the fact that both the current set of pages in the Visual Collection
            //and the set of to-be-made visible pages in visiblePages are in strictly increasing order
            //with no gaps between pages.
            //To better understand how the below works, refer to Fig. A below:
            //
            //         +-----------------------------+
            //  +------+                             +------+
            //  | new  |  Pruned Visual Collection   |  new |
            //  +------+   (Existing Page Visuals)   +------+
            //         +-----------------------------+
            //  ^      ^                             ^
            //  |      |                             |
            //  A      B                             C
            //
            //                                 [Fig. A: Diagram of states]
            //
            //- The routine starts off in state A (BeforeExisting).
            //  At this point we insert any new pages in the visiblePages collection until we
            //  find a page in the visiblePages collection that is also in the Pruned Visual Collection.
            //  This indicates that the set of common unchanged pages has been reached.
            //  The state machine then transitions to state B (DuringExisting).
            //- The routine stays in B merely iterating through visiblePages until it finds a page
            //  in visiblePages that does not correspond to a page in the Visual Tree.  This indicates
            //  that the end of the set of common unchanged pages has been reached; at this point we
            //  add the new page and transition to state C (AfterExisting).
            //- State C ends when no more pages are left in visiblePages.
            var state = VisualTreeModificationState.BeforeExisting;

            //The index pointing to the first common page still in the visual tree after the above pruning.
            var vcIndex = _firstPageVisualIndex;

            for (var i = 0; i < visiblePages.Count; i++)
            {
                var current = (Visual)visiblePages[i];

                switch (state)
                {
                    case VisualTreeModificationState.BeforeExisting:
                        //Keep inserting until we find a page that already exists
                        if (vcIndex < _childrenCollection.Count && _childrenCollection[vcIndex] == current)
                            //Move to "During" state
                            state = VisualTreeModificationState.DuringExisting;
                        else
                            //Insert this page at the current index.
                            _childrenCollection.Insert(vcIndex, current);
                        //Increment the index into the Visual collection to ensure that it continues
                        //to point to the first common page.
                        vcIndex++;
                        break;

                    case VisualTreeModificationState.DuringExisting:
                        //Leave the visual collection alone until we find a page that isn't in the collection
                        //or run out of pages in the collection.
                        if (vcIndex >= _childrenCollection.Count || _childrenCollection[vcIndex] != current)
                        {
                            //Move to "After" state
                            state = VisualTreeModificationState.AfterExisting;
                            //Append this page to the end.
                            _childrenCollection.Add(current);
                        }

                        //Keep moving through the Visual collection...
                        vcIndex++;
                        break;

                    case VisualTreeModificationState.AfterExisting:
                        //Keep going until the end.
                        _childrenCollection.Add(current);
                        break;
                }

                //Add this to the collection of PageViews.
                documentPageViews.Add(((DocumentGridPage)visiblePages[i]).DocumentPageView);
            }

            //Update our collection of PageViews with the current set.
            PageViews = new ReadOnlyCollection<DocumentPageView>(documentPageViews);

            //Tell our parent DocumentViewer that we've updated our PageView collection.
            InvalidatePageViews();
            InvalidateDocumentScrollInfo();
        }
    }

    private void OnPageLoaded(object sender, EventArgs args)
    {
        var page = sender as DocumentGridPage;
        Invariant.Assert(page != null, "Invalid sender for OnPageLoaded event.");

        //Detach the event handler, we don't need this event any longer.
        page.PageLoaded -= OnPageLoaded;

        //Is there a MakeVisible operation waiting for this page to be loaded?
        //If so, invoke its dispatcher in the background.
        if (_makeVisiblePageNeeded == page.PageNumber)
        {
            _makeVisiblePageNeeded = -1;
            _makeVisibleDispatcher.Priority = DispatcherPriority.Background;
        }

        // Perf Tracing - PageLoaded
        if (EventTrace.IsEnabled(EventTrace.Keyword.KeywordXPS, EventTrace.Level.Info))
            EventTrace.EventProvider.TraceEvent(EventTrace.Event.WClientDRXPageLoaded, EventTrace.Keyword.KeywordXPS,
                EventTrace.Level.Info, page.PageNumber);
    }


    private void CalculateRowOffsets(int row, out double xOffset, out double yOffset)
    {
        xOffset = 0.0;
        yOffset = 0.0;

        //Get the current row.
        var currentRow = _rowCache.GetRow(row);

        //Figure out the width we'll use to center the pages.
        //If the ViewportWidth is wider than the document, we use that.  Otherwise we center
        //the content based on the width of the document.
        var centerWidth = Math.Max(ViewportWidth, ExtentWidth);

        //Figure out the offset of the upper left corner of this row.

        //X Coordinate:
        //If this is the last row in the document and we're viewing
        //uniformly-sized pages then this row is
        //always left-aligned (not centered).
        if (row == _rowCache.RowCount - 1 && !_pageCache.DynamicPageSizes)
            //This is the last row, so we arrange it such that the left edge of the
            //page is flush with the left edge of the document.
            xOffset = (centerWidth - ExtentWidth) / 2.0 +
                HorizontalPageSpacing / 2.0 - HorizontalOffset;
        else
            //Otherwise we center this page inside the document.
            xOffset = (centerWidth - currentRow.RowSize.Width) / 2.0 +
                HorizontalPageSpacing / 2.0 - HorizontalOffset;

        //Y Coordinate:
        if (ExtentHeight > ViewportHeight)
            //The document is taller than the viewport, so we just display
            //the content at the current offset.
            yOffset = currentRow.VerticalOffset +
                VerticalPageSpacing / 2.0 - VerticalOffset;
        else
            //If the document is shorter than the Viewport we're showing it in,
            //we center it vertically within the viewport.  We do not need to factor in
            //VerticalOffset as it is always 0.0 in this scenario.
            yOffset = currentRow.VerticalOffset +
                      (ViewportHeight - ExtentHeight) / 2.0 + VerticalPageSpacing / 2.0;
    }

    private void ResetVisualTree(bool pruneOnly)
    {
        //We need to dispose and remove any pages that will no longer be in the visual tree.
        for (var i = _childrenCollection.Count - 1; i >= _firstPageVisualIndex; i--)
            if (_childrenCollection[i] is DocumentGridPage dp &&
                (!pruneOnly ||
                 _rowCache.RowCount == 0 ||
                 dp.PageNumber < FirstVisiblePageNumber ||
                 dp.PageNumber > _lastVisiblePageNumber))
            {
                //This page will not be visible any longer, so get rid of it.
                //Remove this page from the Visual tree.
                _childrenCollection.Remove(dp);

                //Remove any PageLoaded event handlers
                dp.PageLoaded -= OnPageLoaded;

                //Dispose of the page.
                ((IDisposable)dp).Dispose();
            }

        //Create the background if it does not exist.
        if (_documentGridBackground == null)
        {
            //We create a Border with a transparent background so that it can
            //participate in Hit-Testing (which allows click events like those
            //for our Context Menu to work).
            _documentGridBackground = new Border
            {
                Background = Brushes.Transparent
            };

            //Add the background in.
            _childrenCollection.Add(_documentGridBackground);
        }
    }

    private void ResetPageViewCollection()
    {
        //Null out our collection of PageViews.
        PageViews = null;

        //Tell our parent DocumentViewer that we've updated our PageView collection.
        InvalidatePageViews();
    }


    private void OnGetPageNumberCompleted(object sender, GetPageNumberCompletedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        //Ensure that the UserState passed with this event contains an
        //MakeVisibleData object. If not, we ignore it as this event
        //could have originated from someone else calling GetPageNumberAsync.
        if (e.UserState is MakeVisibleData data) MakeVisibleAsync(data, e.PageNumber);
    }


    private void MakeVisibleAsync(MakeVisibleData data, int pageNumber)
    {
        //This page may not be currently visible.
        //First we need to make the page visible, if necessary.
        //This will be done at background priority to allow currently-loading pages time to
        //finish.  If we do not do this, then in the corner case of:
        // 1) Document has just been loaded (for example, just after a hyperlink navigation to the doc)
        // 2) Document has non 8.5x11-sized pages at the beginning of the document
        // 3) Navigation is to a page past the initially visible pages.
        //In this case, the order of operations is something like this:
        // 1) Initially visible pages start loading
        // 2) MakeVisible is invoked, and MakePageVisible is called, which uses cached
        //    page info to decide where to scroll to.  (8.5x11 is assumed until a page is loaded)
        // 3) Document is scrolled to position computed in #2
        // 4) Pages loading in #1 finish loading, GetPageCompleted is called, PageCache is updated,
        //    and the document layout changes.  This will shift the page we actually want to see up or down,
        //    potentially by a substantial amount.
        // 5) User is now looking at the wrong page, and if the page that the hyperlink target is on isn't
        //    visible at this point then the MakeVisible operation fails in MakeVisibleImpl since the target
        //    isn't in the visual tree.
        // Everyone got that?  So, doing the initial "MakePageVisible" operation at Background priority
        // allows step #4 above to finish _before_ we do steps 2 and 3, so the right page will be visible
        // in 5 and the MakeVisible operation will succeed.
        Dispatcher.BeginInvoke(DispatcherPriority.Background,
            new BringPageIntoViewCallback(BringPageIntoViewDelegate), data, pageNumber);
    }

    private void BringPageIntoViewDelegate(MakeVisibleData data, int pageNumber)
    {
        //Make the page visible if necessary:
        // - If our layout is not yet valid
        // - If the visual being made visible is a FixedPage and
        //   the bring-into-view rect is the entire page
        //   (in which case we always want to move it as close to the top of the
        //   viewport as possible even if it is already partially visible)
        // - If the page isn't currently visible.
        if (!_rowCache.HasValidLayout ||
            (data.Visual is FixedPage &&
             data.Visual.VisualContentBounds == data.Rect) ||
            pageNumber < FirstVisiblePageNumber ||
            pageNumber > _lastVisiblePageNumber)
            MakePageVisible(pageNumber);

        //The page's contents have already been loaded, we can bring the object into view immediately.
        if (IsPageLoaded(pageNumber))
        {
            MakeVisibleImpl(data);
        }
        else
        {
            //Now we have to wait for the page to be loaded so that we can
            //ensure that the object itself is visible.
            //As pages are loaded, this page will be checked for, and the dispatcher below
            //executed as appropriate.
            _makeVisiblePageNeeded = pageNumber;
            _makeVisibleDispatcher = Dispatcher.BeginInvoke(DispatcherPriority.Inactive,
                (DispatcherOperationCallback)delegate(object arg)
                {
                    MakeVisibleImpl((MakeVisibleData)arg);
                    return null;
                }, data);
        }
    }

    private void MakeVisibleImpl(MakeVisibleData data)
    {
        if (data.Visual != null)
        {
            //Ensure that the passed-in visual is a descendant of DocumentGrid.
            if (this.IsAncestorOf(data.Visual))
            {
                //Now we can determine where this visual is relative to the upper left
                //corner of the DocumentGrid and thus make it visible.
                var transform = data.Visual.TransformToAncestor(this);
                var boundingRect = data.Rect != Rect.Empty ? data.Rect : data.Visual.VisualContentBounds;

                var offsetRect = transform.TransformBounds(boundingRect);
                MakeRectVisible(offsetRect, false /* alwaysCenter */);
            }
        }
        else if (data.ContentPosition != null)
        {
            var tp = data.ContentPosition as ITextPointer;

            //If we have a valid TextView and the TextPointer is in that TextView
            //we can make the TextPointer's Rect visible...
            if (TextViewContains(tp))
                MakeRectVisible(TextView.GetRectangleFromTextPosition(tp), false /* alwaysCenter */);
        }
        else
        {
            Invariant.Assert(false, "Invalid object brought into view.");
        }
    }


    private void MakeRectVisible(Rect r, bool alwaysCenter)
    {
        if (r != Rect.Empty)
        {
            //Calculate the real position of the rectangle in the document.
            Rect translatedRect = new(HorizontalOffset + r.X, VerticalOffset + r.Y,
                r.Width, r.Height);

            Rect viewportRect = new(HorizontalOffset, VerticalOffset,
                ViewportWidth,
                ViewportHeight);

            //Unless the alwaysCenter flag is set, if the new position is already
            //visible we don't need to shift the viewport. Otherwise we shift
            //the offsets so the rect is visible, centering if possible.
            if (alwaysCenter || !translatedRect.IntersectsWith(viewportRect))
            {
                SetHorizontalOffsetInternal(translatedRect.X - ViewportWidth / 2.0);
                SetVerticalOffsetInternal(translatedRect.Y - ViewportHeight / 2.0);
            }
        }
    }

    private void MakeIPVisible(Rect r)
    {
        if (r != Rect.Empty && TextEditor != null)
        {
            Rect viewportRect = new(HorizontalOffset, VerticalOffset,
                ViewportWidth,
                ViewportHeight);

            //If the new position is already fully visible, we don't need to shift the viewport,
            //otherwise we shift the offsets so the rect is visible, moving as minimally as possible.
            if (!viewportRect.Contains(r))
            {
                //Scroll left/right if the IP is off the screen Horizontally.
                if (r.X < HorizontalOffset)
                    SetHorizontalOffsetInternal(HorizontalOffset - (HorizontalOffset - r.X));
                else if (r.X > HorizontalOffset + ViewportWidth)
                    SetHorizontalOffsetInternal(HorizontalOffset + (r.X - (HorizontalOffset + ViewportWidth)));

                //Scroll up/down if part of the IP is off the screen Vertically.
                if (r.Y < VerticalOffset)
                    SetVerticalOffsetInternal(VerticalOffset - (VerticalOffset - r.Y));
                else if (r.Y + r.Height > VerticalOffset + ViewportHeight)
                    SetVerticalOffsetInternal(VerticalOffset + (r.Y + r.Height - (VerticalOffset + ViewportHeight)));
            }
        }
    }

    private void MakeContentPositionVisibleAsync(MakeVisibleData data)
    {
        //If the ContentPosition is valid, we can make it visible now.
        if (data.ContentPosition != null && data.ContentPosition != ContentPosition.Missing)
            Content.GetPageNumberAsync(data.ContentPosition, data);
    }


    private void QueueSetScale(double scale)
    {
        //If there's a SetScale operation in the Pending state, then we'll
        //abort it (we only care that the last operation invoked completes.)
        if (_setScaleOperation != null &&
            _setScaleOperation.Status == DispatcherOperationStatus.Pending)
            _setScaleOperation.Abort();
        _setScaleOperation = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Input,
            new DispatcherOperationCallback(SetScaleDelegate),
            scale);
    }

    private object SetScaleDelegate(object scale)
    {
        if (scale is not double) return null;

        var newScale = (double)scale;
        _documentLayout.ViewMode = ViewMode.Zoom;

        //Get the current visible selection, if any.
        //The results of this will determine how we handle the
        //zoom operation.
        var selection = GetVisibleSelection();

        if (selection != null)
        {
            //The visible-IP case:
            //First, we find out what page the IP is on:
            var selectionPage = GetPageNumberForVisibleSelection(selection);

            //Then we scale the document:
            UpdateLayoutScale(newScale);

            //Now we ensure that the selection page is still
            //visible:
            MakePageVisible(selectionPage);

            //The rest of this process is done asynchronously --
            //We wait for LayoutUpdated (which happens after layout
            //but before rendering) and then make the IP visible.
            //This will cause the IP to be centered without any
            //visible flicker.

            //Attach a LayoutUpdated handler.
            LayoutUpdated += OnZoomLayoutUpdated;
        }
        else
        {
            //The non-visible-IP case:
            //This is considerably easier.  The expected behavior is that
            //we zoom in on the upper-left corner of the currently-visible
            //content.  This is accomplished by scaling the Vertical and
            //Horizontal offsets in tandem with the document scale which will
            //put us approximately where we were before.

            //Scale the document:
            UpdateLayoutScale(newScale);
        }

        return null;
    }

    private void UpdateLayoutScale(double scale)
    {
        if (!DoubleUtil.AreClose(scale, Scale))
        {
            var oldExtentHeight = ExtentHeight;
            var oldExtentWidth = ExtentWidth;

            //Tell our RowCache to rescale the layout.
            _rowCache.Scale = scale;

            //Rescale our offsets
            //Divide the old extents by the new to determine the amount to
            //scale the offsets
            var verticalScale = oldExtentHeight == 0.0 ? 1.0 : ExtentHeight / oldExtentHeight;
            var horizontalScale = oldExtentWidth == 0.0 ? 1.0 : ExtentWidth / oldExtentWidth;

            //Now we scale the offsets.
            SetVerticalOffsetInternal(_verticalOffset * verticalScale);
            SetHorizontalOffsetInternal(_horizontalOffset * horizontalScale);

            InvalidateMeasure();

            //Invalidate the measure of our visual children so that they can
            //be resized.
            InvalidateChildMeasure();

            //Invalidate our parents' properties
            InvalidateDocumentScrollInfo();
        }
    }

    private void QueueUpdateDocumentLayout(DocumentLayout layout)
    {
        // Increase the count of pending DocumentLayout delegates
        _documentLayoutsPending++;
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Input,
            new DispatcherOperationCallback(UpdateDocumentLayoutDelegate),
            layout);
    }

    private object UpdateDocumentLayoutDelegate(object layout)
    {
        if (layout is DocumentLayout) UpdateDocumentLayout((DocumentLayout)layout);
        // Decrease the count of pending DocumentLayout delegates
        _documentLayoutsPending--;

        return null;
    }

    private void UpdateDocumentLayout(DocumentLayout layout)
    {
        // Check if the layout is for a Vertical or Horizontal offset update,
        // in which case the value can be changed immediately.
        if (layout.ViewMode == ViewMode.SetHorizontalOffset)
        {
            SetHorizontalOffsetInternal(layout.Offset);
            return;
        }

        if (layout.ViewMode == ViewMode.SetVerticalOffset)
        {
            SetVerticalOffsetInternal(layout.Offset);
            return;
        }

        //Store off the layout in case we need it later.
        //(For example, if our viewport is (0,0).
        _documentLayout = layout;

        //Update MaxPagesAcross
        MaxPagesAcross = _documentLayout.Columns;

        //If we have a non (0,0) Viewport then we can calculate a new layout.
        //Otherwise we set our "Layout Requested" flag so that when we get
        //a non-zero Viewport size we'll compute the requested layout.
        if (IsViewportNonzero)
        {
            //If this is a Thumbnails layout, we need to calculate how many
            //columns we should fit on the pivotRow.
            if (_documentLayout.ViewMode == ViewMode.Thumbnails)
                MaxPagesAcross = _documentLayout.Columns = CalculateThumbnailColumns();

            //We need to determine the page that has the active focus so we know what page
            //to keep visible in the new layout.
            var pivotPage = GetActiveFocusPage();

            //Ask the RowCache to recalculate the layout based
            //on the specified pivot page and the number of columns
            //requested.
            //The RowCache will call us back with a
            //RowLayoutCompleted event when the layout is complete
            //and we'll update the scale and invalidate our layout there.
            _rowCache.RecalcRows(pivotPage, _documentLayout.Columns);

            _isLayoutRequested = false;
        }
        else
        {
            _isLayoutRequested = true;
        }
    }

    private bool ExecutePendingLayoutRequests()
    {
        if (_isLayoutRequested)
        {
            UpdateDocumentLayout(_documentLayout);
            return true;
        }

        return false;
    }

    private void SetHorizontalOffsetInternal(double offset)
    {
        if (!DoubleUtil.AreClose(_horizontalOffset, offset))
        {
            if (double.IsNaN(offset)) throw new ArgumentOutOfRangeException(nameof(offset));

            _horizontalOffset = offset;
            InvalidateMeasure();
            InvalidateDocumentScrollInfo();
            UpdateTextView();
        }
    }

    private void SetVerticalOffsetInternal(double offset)
    {
        if (!DoubleUtil.AreClose(_verticalOffset, offset))
        {
            if (double.IsNaN(offset)) throw new ArgumentOutOfRangeException(nameof(offset));

            _verticalOffset = offset;
            InvalidateMeasure();
            InvalidateDocumentScrollInfo();
            UpdateTextView();
        }
    }

    private void UpdateTextView()
    {
        var tv = TextView as MultiPageTextView;
        tv?.OnPageLayoutChanged();
    }

    private int CalculateThumbnailColumns()
    {
        //If our current Viewport size is zero, we'll just return 1.
        //(because there always needs to be at least 1 page on a row regardless.)
        if (!IsViewportNonzero) return 1;

        //If we have no pages, we'll just return 1
        //(because there always needs to be at least 1 page on a row regardless.)
        if (_pageCache.PageCount == 0) return 1;

        //We use the first page of the document as our basis for our calculations.
        //This means that documents with varying page sizes can potentially have
        //sub-optimal thumbnail views.
        var pageSize = _pageCache.GetPageSize(0);

        //Calculate the viewport's aspect ratio.
        var viewportAspect = ViewportWidth / ViewportHeight;

        //Calculate the maximum number of columns we can lay out on a single row
        //without needing to scale below our floor of 12.5%.
        var maxColumns =
            (int)Math.Floor(ViewportWidth /
                            (CurrentMinimumScale * pageSize.Width + HorizontalPageSpacing));

        //Ensure this value isn't greater than the number of pages in the document,
        //since we can't possibly lay out a row with more than that number of pages in it.
        maxColumns = Math.Min(maxColumns, _pageCache.PageCount);
        maxColumns = Math.Min(maxColumns, DocumentViewerConstants.MaximumMaxPagesAcross);

        //Now we do the following:
        //We iterate through the possible permutations of row and column
        //combinations and choose the arrangement of columns that best fits the current
        //viewport's aspect ratio.
        var minAspectColumns = 1; //The current optimal number of columns found.
        var minAspectDiff = double.MaxValue; //The current optimal aspect ratio match
        for (var columns = 1; columns <= maxColumns; columns++)
        {
            //Calculate the number of rows for this arrangment given the current column count
            var rows = (int)Math.Floor((double)(_pageCache.PageCount / columns));

            //Calculate the approximate dimensions that this layout would
            //have.
            var width = pageSize.Width * columns;
            var height = pageSize.Height * rows;

            //Determine the aspect ratio of this layout.
            var layoutAspect = width / height;

            //See if the aspect ratio of this layout is a closer match for our Viewport
            //than previous attempts.
            var aspectDiff = Math.Abs(layoutAspect - viewportAspect);
            if (aspectDiff < minAspectDiff)
            {
                //It is, so save it.
                minAspectDiff = aspectDiff;
                minAspectColumns = columns;
            }
        }

        return minAspectColumns;
    }

    private void InvalidateChildMeasure()
    {
        //Get the current Visual Collection, which contains our pages.
        var count = _childrenCollection.Count;

        for (var i = 0; i < count; i++)
        {
            var page = _childrenCollection[i] as UIElement;

            page?.InvalidateMeasure();
        }
    }

    private bool RowIsClean(RowInfo row)
    {
        var clean = true;

        for (var i = row.FirstPage; i < row.FirstPage + row.PageCount; i++)
            if (_pageCache.IsPageDirty(i))
            {
                clean = false;
                break;
            }

        return clean;
    }

    private void EnsureFit(RowInfo pivotRow)
    {
        //Get the scale factor necessary to fit this row into view.
        //If the result is not 1.0 (within a certain margin of error)
        //then we need to re-layout, alas.
        var neededScaleFactor = CalculateScaleFactor(pivotRow);
        var newScale = neededScaleFactor * _rowCache.Scale;

        //If the neededScaleFactor would require DocumentGrid scale the pages
        //below the minimum allowed zoom, or above the maximum, then we won't
        //do anything here.
        if (newScale < CurrentMinimumScale ||
            newScale > DocumentViewerConstants.MaximumScale)
            return;

        if (!DoubleUtil.AreClose(1.0, neededScaleFactor))
        {
            //Rescale the row.
            ApplyViewParameters(pivotRow);

            //Make the row visible again -- the offsets may have
            //changed due to the above rescaling.
            SetVerticalOffsetInternal(pivotRow.VerticalOffset);
        }
    }

    private void ApplyViewParameters(RowInfo pivotRow)
    {
        //Update our MaxPagesAcross property to the number of rows on the pivot row
        //if page sizes vary.  (If page sizes are uniform, this value will not change as a result of
        //a layout change)
        if (_pageCache.DynamicPageSizes) MaxPagesAcross = pivotRow.PageCount;

        //Get the scale factor necessary to fit the given row into the Viewport.
        var scaleFactor = CalculateScaleFactor(pivotRow);

        //Calculate the new scale. We multiply our scale factor by the old scale factor to cancel out any
        //previously applied scale.
        var newScale = scaleFactor * _rowCache.Scale;

        //Clip the value into the acceptable range
        newScale = Math.Max(newScale, CurrentMinimumScale);
        newScale = Math.Min(newScale, DocumentViewerConstants.MaximumScale);

        //Update the Row Layout's scale.
        UpdateLayoutScale(newScale);
    }

    private double CalculateScaleFactor(RowInfo pivotRow)
    {
        //Determine the dimensions of this row minus any spacing between the pages.
        //We use this as the baseline for our scale factor as page spacing does not scale.
        double rowWidth;

        //If the page sizes vary, we use the width of the pivot row,
        //otherwise we use the overall width of the document (ExtentWidth).
        //(For uniform page sizes, we always use the width of the document, even
        //for the last row which may not have the same width as the rest of the document).
        if (_pageCache.DynamicPageSizes)
            rowWidth = pivotRow.RowSize.Width - pivotRow.PageCount * HorizontalPageSpacing;
        else
            rowWidth = ExtentWidth - MaxPagesAcross * HorizontalPageSpacing;

        var rowHeight = pivotRow.RowSize.Height - VerticalPageSpacing;

        //If we have row dimensions of zero or less, there's no reason to scale anything.
        //So just return 1.0 to indicate no change.
        if (rowWidth <= 0.0 || rowHeight <= 0.0) return 1.0;

        //The dimensions of our Viewport minus any spacing.  We use this as the baseline for our
        //scale factor as page spacing does not scale.
        double compensatedViewportWidth;

        if (_pageCache.DynamicPageSizes)
            compensatedViewportWidth = ViewportWidth - pivotRow.PageCount * HorizontalPageSpacing;
        else
            compensatedViewportWidth = ViewportWidth - MaxPagesAcross * HorizontalPageSpacing;

        var compensatedViewportHeight = ViewportHeight - VerticalPageSpacing;

        //If we have no space to display pages, there's nothing to scale.
        //So just return 1.0 to indicate no change.
        if (compensatedViewportWidth <= 0.0 ||
            compensatedViewportHeight <= 0.0)
            return 1.0;

        var scaleFactor = 1.0;

        //Based on the previously determined ViewMode (set in SetColumns(), FitToWidth(), etc..
        //scale the pages appropriately.
        switch (_documentLayout.ViewMode)
        {
            case ViewMode.SetColumns:
                //We leave the scale factor as is -- this is not a "page-fit" mode.
                break;

            case ViewMode.FitColumns:
                //Update the scale factor so that the pivot row is completely visible.
                scaleFactor = Math.Min(compensatedViewportWidth / rowWidth, compensatedViewportHeight / rowHeight);
                break;

            case ViewMode.PageWidth:
                //Update the scale factor so that the pivot row is as wide as the viewport.
                scaleFactor = compensatedViewportWidth / rowWidth;
                break;

            case ViewMode.PageHeight:
                //Update the scale factor so that the pivot row is as tall as the viewport.
                scaleFactor = compensatedViewportHeight / rowHeight;
                break;

            case ViewMode.Thumbnails:
                //Update the scale factor so that the _entire layout_ is completely visible.  As in previous
                //cases we must compensate for the fact that the spacing between pages does not scale.
                //However, unlike in previous cases, we must exclude the space between all rows rather
                //merely one space, so we must recalculate the compensated values.  Furthermore we must
                //also compensate for the ExtentHeight as well since it includes the spaces.
                var thumbnailCompensatedExtentHeight = ExtentHeight - VerticalPageSpacing * _rowCache.RowCount;
                var thumbnailCompensatedViewportHeight = ViewportHeight - VerticalPageSpacing * _rowCache.RowCount;
                //If we have no space to display pages, there's nothing to scale.
                //So just return 1.0 to indicate no change.
                if (thumbnailCompensatedViewportHeight <= 0.0)
                    scaleFactor = 1.0;
                else
                    scaleFactor = Math.Min(compensatedViewportWidth / rowWidth,
                        thumbnailCompensatedViewportHeight / thumbnailCompensatedExtentHeight);
                break;

            case ViewMode.Zoom:
                //We will not change the scale here, as this is not a "page-fit" mode.
                break;

            default:
                throw new InvalidOperationException(SR.DocumentGridInvalidViewMode);
        }

        return scaleFactor;
    }

    private void Initialize()
    {
        //Create our caches
        _pageCache = new PageCache();
        _childrenCollection = new VisualCollection(this);

        _rowCache = new RowCache
        {
            PageCache = _pageCache
        };
        _rowCache.RowCacheChanged += OnRowCacheChanged;
        _rowCache.RowLayoutCompleted += OnRowLayoutCompleted;
    }

    private void InvalidateDocumentScrollInfo()
    {
        ScrollOwner?.InvalidateScrollInfo();

        DocumentViewerOwner?.InvalidateDocumentScrollInfo();
    }

    private void InvalidatePageViews()
    {
        Invariant.Assert(DocumentViewerOwner != null, "DocumentViewerOwner cannot be null.");

        if (DocumentViewerOwner != null)
        {
            DocumentViewerOwner.InvalidatePageViewsInternal();
            DocumentViewerOwner.ApplyTemplate();
        }

        //Perf Tracing - InvalidatePageViews
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordXPS, EventTrace.Event.WClientDRXInvalidateView);
    }

    private ITextPointer GetVisibleSelection()
    {
        ITextPointer selection = null;

        if (HasSelection())
        {
            var tp = TextEditor.Selection.Start;

            //If the TextView contains the selection
            //then the selection is on a visible page.
            if (TextViewContains(tp)) selection = tp;
        }

        return selection;
    }

    private bool HasSelection()
    {
        return TextEditor != null && TextEditor.Selection != null;
    }

    private int GetPageNumberForVisibleSelection(ITextPointer selection)
    {
        Invariant.Assert(TextViewContains(selection));

        //Walk through the current DocumentPageViews and see which one contains the selection.
        foreach (var pageView in PageViews)
            //Get the TextView for this page.
            //If this TextView contains the selection, return the page's number.
            if (((IServiceProvider)pageView).GetService(typeof(ITextView)) is DocumentPageTextView textView &&
                textView.IsValid &&
                textView.Contains(selection))
                return pageView.PageNumber;

        Invariant.Assert(false, "Selection was in TextView, but not found in any visible page!");
        return 0;
    }

    private Point GetActiveFocusPoint()
    {
        var tp = GetVisibleSelection();

        if (tp != null && tp.HasValidLayout)
        {
            var selectionRect = TextView.GetRectangleFromTextPosition(tp);

            //If the selection rectangle is not empty, then we have a selection or an IP
            if (selectionRect != Rect.Empty)
                //Return the upper-left corner of the selection.
                return new Point(selectionRect.Left, selectionRect.Top);
        }

        //No selection, so we default to the upper-left of the viewport.
        return new Point(0.0, 0.0);
    }

    private int GetActiveFocusPage()
    {
        var dp = GetDocumentPageViewFromPoint(GetActiveFocusPoint());

        if (dp != null) return dp.PageNumber;

        //No selection, we default to the first visible page.
        return FirstVisiblePageNumber;
    }

    private DocumentPageView GetDocumentPageViewFromPoint(Point point)
    {
        //Hit test to find the DocumentPageView
        var result = VisualTreeHelper.HitTest(this, point);
        var currentVisual = result?.VisualHit;

        DocumentPageView page = null;

        // Traverse the visual parent chain until we encounter a DocumentPageView.
        while (currentVisual != null)
        {
            page = currentVisual as DocumentPageView;
            if (page != null)
                //We found the DocumentPageView.
                return page;
            currentVisual = VisualTreeHelper.GetParent(currentVisual);
        }

        //Didn't find one at this point.
        return null;
    }

    private bool TextViewContains(ITextPointer tp)
    {
        return TextView != null &&
               TextView.IsValid &&
               TextView.Contains(tp);
    }

    private double GetHorizontalOffsetForPage(RowInfo row, int pageNumber)
    {
        ArgumentNullException.ThrowIfNull(row);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageNumber, row.FirstPage);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(pageNumber, row.FirstPage + row.PageCount);

        //Rows are centered if the content has varying page sizes,
        //Left-aligned otherwise.
        var horizontalOffset =
            _pageCache.DynamicPageSizes ? Math.Max(0.0, (ExtentWidth - row.RowSize.Width) / 2.0) : 0.0;

        //Add the widths of the pages (and spacing) prior to this one on the row
        for (var i = row.FirstPage; i < pageNumber; i++)
        {
            var pageSize = _pageCache.GetPageSize(i);
            horizontalOffset += pageSize.Width * Scale + HorizontalPageSpacing;
        }

        return horizontalOffset;
    }

    private bool RowCacheChangeIsVisible(RowCacheChange change)
    {
        var firstVisibleRow = _firstVisibleRow;
        var lastVisibleRow = _firstVisibleRow + _visibleRowCount;

        var firstChangedRow = change.Start;
        var lastChangedRow = change.Start + change.Count;

        //If the first changed row (and hence following changes) are visible OR
        //The last changed row (and hence prior changes) are visible OR
        //if the changes are a super-set of the visible range, then the change is visible.
        if ((firstChangedRow >= firstVisibleRow && firstChangedRow <= lastVisibleRow) ||
            (lastChangedRow >= firstVisibleRow && lastChangedRow <= lastVisibleRow) ||
            (firstChangedRow < firstVisibleRow && lastChangedRow > lastVisibleRow))
            return true;

        return false;
    }

    private bool IsPageLoaded(int pageNumber)
    {
        var page = GetDocumentGridPageForPageNumber(pageNumber);

        if (page != null) return page.IsPageLoaded;

        return false;
    }

    private bool IsViewLoaded()
    {
        var viewIsLoaded = true;

        for (var i = _firstPageVisualIndex; i < _childrenCollection.Count; i++)
            // Check that this page has been loaded; break if not.
            if (_childrenCollection[i] is DocumentGridPage dp && !dp.IsPageLoaded)
            {
                viewIsLoaded = false;
                break;
            }

        return viewIsLoaded;
    }

    private DocumentGridPage GetDocumentGridPageForPageNumber(int pageNumber)
    {
        for (var i = _firstPageVisualIndex; i < _childrenCollection.Count; i++)
            if (_childrenCollection[i] is DocumentGridPage dp && dp.PageNumber == pageNumber)
                return dp;

        return null;
    }


    private static void OnRequestBringIntoView(object sender, RequestBringIntoViewEventArgs args)
    {
        if (sender is DocumentGrid senderGrid && args.TargetObject is DocumentGrid targetGrid &&
            senderGrid == targetGrid)
        {
            //Bring the IP into view and mark the event as handled.
            args.Handled = true;
            targetGrid.MakeIPVisible(args.TargetRect);
        }
        else
        {
            args.Handled = false;
        }
    }

    private void OnScrollChanged(object sender, EventArgs args)
    {
        //Remove our handler.
        if (ScrollOwner != null)
        {
            _scrollChangedEventAttached = false;
            ScrollOwner.ScrollChanged -= OnScrollChanged;
        }

        //Ensure that our fit is good for the currently displayed row if we have any.
        if (_rowCache.HasValidLayout) EnsureFit(_rowCache.GetRowForPageNumber(FirstVisiblePageNumber));
    }

    private void OnZoomLayoutUpdated(object sender, EventArgs args)
    {
        //Remove the event handler so we don't get called again.
        LayoutUpdated -= OnZoomLayoutUpdated;

        var selection = GetVisibleSelection();

        if (selection != null)
            //Now we make the selection visible.
            MakeRectVisible(TextView.GetRectangleFromTextPosition(
                selection), true /* alwaysCenter */);
    }

    private void OnRowCacheChanged(object source, RowCacheChangedEventArgs args)
    {
        //If:
        //1) We have a saved pivot row from a previous RowCacheCompleted event,
        //and
        //2) We've been told to do a "Page-Fit" operation (that is, a non-zoom viewing preference)
        //and
        //3) The pivot row is now "clean" (that is, we know the actual dimensions of all the pages
        //   on the row and we aren't just guessing)
        //Then we can now officially calculate the scale needed in order to fit the given row in the manner
        //chosen.
        if (_savedPivotRow != null &&
            RowIsClean(_savedPivotRow))
        {
            if (_documentLayout.ViewMode is not ViewMode.Zoom and
                not ViewMode.SetColumns
               )
            {
                if (_savedPivotRow.FirstPage < _rowCache.RowCount)
                {
                    var newRow = _rowCache.GetRowForPageNumber(_savedPivotRow.FirstPage);

                    //If the new row's dimensions differ, then we need to rescale, otherwise we do nothing.
                    if (newRow.RowSize.Width != _savedPivotRow.RowSize.Width ||
                        newRow.RowSize.Height != _savedPivotRow.RowSize.Height)
                        //Rescale.
                        ApplyViewParameters(newRow);

                    //Null out the saved Pivot Row -- we've scaled this row properly now
                    //so we don't need to be concerned with it any longer.
                    _savedPivotRow = null;
                }
            }
            else
            {
                // The view is already correct; null out the saved Pivot Row.
                _savedPivotRow = null;
            }
        }

        //If we're viewing a document with varying page size, we've scrolled since the last layout change
        //and the Width of the document has increased
        //then this means that new, wider pages have just been scrolled into view.
        //If we do nothing here, then the content prior to these new pages will appear to "jump"
        //to the right (because we center the pages within the width of the document.)
        //This jump is jarring and not a good user experience.
        //To prevent this, we adjust the HorizontalOffset such that the content that was previously visible
        //appears at the same position when it is rendered.
        if (_pageCache.DynamicPageSizes &&
            _lastRowChangeVerticalOffset != VerticalOffset &&
            _lastRowChangeExtentWidth < ExtentWidth)
        {
            if (_lastRowChangeExtentWidth != 0.0)
                //Tweak the HorizontalOffset so that the content does not appear to move.
                SetHorizontalOffsetInternal(HorizontalOffset + (ExtentWidth - _lastRowChangeExtentWidth) / 2.0);

            _lastRowChangeExtentWidth = ExtentWidth;
        }

        _lastRowChangeVerticalOffset = VerticalOffset;

        //The row cache has been changed.
        //If we're displaying rows that were affected,
        //we need to invalidate our measure so they'll be
        //redrawn.
        for (var i = 0; i < args.Changes.Count; i++)
        {
            var change = args.Changes[i];

            if (RowCacheChangeIsVisible(change))
            {
                InvalidateMeasure();
                InvalidateChildMeasure();
            }
        }

        InvalidateDocumentScrollInfo();
    }

    private void OnRowLayoutCompleted(object source, RowLayoutCompletedEventArgs args)
    {
        if (args == null) return;
        if (args.PivotRowIndex >= _rowCache.RowCount) throw new ArgumentOutOfRangeException(nameof(args));

        //Get the pivot row
        var pivotRow = _rowCache.GetRow(args.PivotRowIndex);

        //If this row is not clean, and we're not applying a
        //Zoom to the content then we need to rescale the layout when the
        //pages on this row are retrieved.
        if (!RowIsClean(pivotRow) && _documentLayout.ViewMode != ViewMode.Zoom)
            //Save off this row in case we need to rescale due to
            //dirty cache entries becoming clean (i.e. page sizes changing
            //due to the cached size being an inaccurate guess.)
            //OnRowCacheChanged will check this row to ensure that it gets scaled
            //properly when all the pages on the row become available.
            _savedPivotRow = pivotRow;
        else
            _savedPivotRow = null;

        //Now rescale.  We do this after checking the cleanliness of the row
        //so that _savedPivotRow is properly set before we apply our view parameters.
        //Otherwise the code that relies on it in OnRowCacheChanged (which may be called
        //as a result of calling ApplyViewParameters) may use the wrong row.
        ApplyViewParameters(pivotRow);

        //Now that we've recalculated the row layout, it's time to make the previously-visible
        //content visible again.
        //We do not do this the first time the content is assigned, for two reasons,
        //(similar to the ones described in DocumentViewer.OnDocumentChanged()):
        //  1) If this is the first assignment, then we're already there by default.
        //  2) The user may have specified vertical or horizontal offsets in markup or
        //     otherwise (<DocumentViewer VerticalOffset="1000">) and we need to honor
        //     those settings.
        if (!_firstRowLayout && !_pageJumpAfterLayout)
        {
            MakePageVisible(pivotRow.FirstPage);
        }
        else if (_pageJumpAfterLayout)
        {
            MakePageVisible(_pageJumpAfterLayoutPageNumber);
            _pageJumpAfterLayout = false;
        }

        _firstRowLayout = false;

        //If our view was of a "Fit" type, we need to ensure that the fit is
        //correct -- if the status of Vertical/Horizontal Scrollbars has changed
        //as a result of our view selection then the Viewport size may have changed.
        //If so, our current fit is probably wrong.  We'll attach a ScrollChanged handler
        //to our ScrollOwner and when the event is invoked (after layout, but before rendering)
        //we'll check.
        //This is "Step 2" of the two-pass layout necessary to do fit properly inside of a
        //ScrollViewer.
        if (!_scrollChangedEventAttached &&
            ScrollOwner != null &&
            _documentLayout.ViewMode != ViewMode.Zoom &&
            _documentLayout.ViewMode != ViewMode.SetColumns)
        {
            _scrollChangedEventAttached = true;
            ScrollOwner.ScrollChanged += OnScrollChanged;
        }
    }

    //Delegate used for BringPageIntoView.
    private delegate void BringPageIntoViewCallback(MakeVisibleData data, int pageNumber);

    private enum VisualTreeModificationState
    {
        BeforeExisting = 0,

        DuringExisting,

        AfterExisting
    }

    private enum ViewMode
    {
        SetColumns = 0,

        FitColumns,

        PageWidth,

        PageHeight,

        Thumbnails,

        Zoom,

        SetHorizontalOffset,

        SetVerticalOffset
    }

    private class DocumentLayout
    {
        public DocumentLayout(int columns, ViewMode viewMode)
            : this(columns, 0.0 /* default */, viewMode)
        {
        }

        public DocumentLayout(double offset, ViewMode viewMode)
            : this(1 /* default */, offset, viewMode)
        {
        }

        public DocumentLayout(int columns, double offset, ViewMode viewMode)
        {
            Columns = columns;
            Offset = offset;
            ViewMode = viewMode;
        }

        public ViewMode ViewMode { get; set; }

        public int Columns { get; set; }

        public double Offset { get; }
    }

    private struct MakeVisibleData
    {
        public MakeVisibleData(Visual visual, ContentPosition contentPosition, Rect rect)
        {
            Visual = visual;
            ContentPosition = contentPosition;
            Rect = rect;
        }

        public Visual Visual { get; }

        public ContentPosition ContentPosition { get; }

        public Rect Rect { get; }
    }
}