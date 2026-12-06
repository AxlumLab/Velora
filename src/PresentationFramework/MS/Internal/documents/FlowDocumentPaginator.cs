// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: DynamicDocumentPaginator associated with FlowDocument.
//

using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;
using MS.Internal.PtsHost;
// Size
// DocumentPaginator
// Visual
// DispatcherOperationCallback

// BreakRecordTable, FlowDocumentPage

namespace MS.Internal.Documents;

internal delegate void BreakRecordTableInvalidatedEventHandler(object sender, EventArgs e);

internal class FlowDocumentPaginator : DynamicDocumentPaginator, IServiceProvider, IFlowDocumentFormatter
{
    private const int _paginationTimeout = 30;

    private static Size _defaultPageSize = new(8.5d * 96d, 11.0d * 96d);

    private readonly List<AsyncRequest> _asyncRequests = new(0);

    private readonly BreakRecordTable _brt;

    private readonly CustomDispatcherObject _dispatcherObject;


    private readonly FlowDocument _document;

    private bool _backgroundPagination;

    private DispatcherOperation _backgroundPaginationOperation;

    private Size _pageSize;


    internal FlowDocumentPaginator(FlowDocument document)
    {
        _pageSize = _defaultPageSize;
        _document = document;
        _brt = new BreakRecordTable(this);
        _dispatcherObject = new CustomDispatcherObject();

        // Background pagination by default is enabled.
        _backgroundPagination = true;
        InitiateNextAsyncOperation();
    }


    public override bool IsPageCountValid
    {
        get
        {
            // Ensure usage from just one Dispatcher object.
            // FlowDocumentPaginator runs its own layout, hence there is a need
            // to protect it from random access from other threads.
            _dispatcherObject.VerifyAccess();

            return _brt.IsClean;
        }
    }

    public override int PageCount
    {
        get
        {
            // Ensure usage from just one Dispatcher object.
            // FlowDocumentPaginator runs its own layout, hence there is a need
            // to protect it from random access from other threads.
            _dispatcherObject.VerifyAccess();

            return _brt.Count;
        }
    }

    public override Size PageSize
    {
        get => _pageSize;
        set
        {
            // Ensure usage from just one Dispatcher object.
            // FlowDocumentPaginator runs its own layout, hence there is a need
            // to protect it from random access from other threads.
            _dispatcherObject.VerifyAccess();

            var newPageSize = value;
            if (double.IsNaN(newPageSize.Width)) newPageSize.Width = _defaultPageSize.Width;
            if (double.IsNaN(newPageSize.Height)) newPageSize.Height = _defaultPageSize.Height;
            var oldActualSize = ComputePageSize();
            _pageSize = newPageSize;
            var newActualSize = ComputePageSize();
            if (!DoubleUtil.AreClose(oldActualSize, newActualSize))
            {
                // Detect invalid content change operations.
                if (_document.StructuralCache.IsFormattingInProgress)
                {
                    _document.StructuralCache.OnInvalidOperationDetected();
                    throw new InvalidOperationException(SR.FlowDocumentInvalidContnetChange);
                }

                // Any change of page metrics invalidates entire break record table.
                // Hence page metrics change is treated in the same way as ContentChanged
                // spanning entire content.
                // NOTE: May execute external code, so it is possible to get
                //       an exception here.
                InvalidateBRT();
            }
        }
    }

    public override bool IsBackgroundPaginationEnabled
    {
        get => _backgroundPagination;
        set
        {
            // Ensure usage from just one Dispatcher object.
            // FlowDocumentPaginator runs its own layout, hence there is a need
            // to protect it from random access from other threads.
            _dispatcherObject.VerifyAccess();

            if (value != _backgroundPagination)
            {
                _backgroundPagination = value;
                InitiateNextAsyncOperation();
            }

            if (!_backgroundPagination) CancelAllAsyncOperations();
        }
    }

    public override IDocumentPaginatorSource Source => _document;


    void IFlowDocumentFormatter.OnContentInvalidated(bool affectsLayout)
    {
        if (affectsLayout)
            InvalidateBRT();
        else
            _brt.OnInvalidateRender();
    }

    void IFlowDocumentFormatter.OnContentInvalidated(bool affectsLayout, ITextPointer start, ITextPointer end)
    {
        if (affectsLayout)
            InvalidateBRTLayout(start, end);
        else
            _brt.OnInvalidateRender(start, end);
    }

    void IFlowDocumentFormatter.Suspend()
    {
        IsBackgroundPaginationEnabled = false;
        InvalidateBRT();
    }

    bool IFlowDocumentFormatter.IsLayoutDataValid => !_document.StructuralCache.IsContentChangeInProgress;


    object IServiceProvider.GetService(Type serviceType)
    {
        return ((IServiceProvider)_document).GetService(serviceType);
    }


    public override void GetPageAsync(int pageNumber, object userState)
    {
        // Page number cannot be negative.
        if (pageNumber < 0) throw new ArgumentOutOfRangeException(nameof(pageNumber), SR.IDPNegativePageNumber);

        // Reentrancy check.
        if (_document.StructuralCache.IsFormattingInProgress)
            throw new InvalidOperationException(SR.FlowDocumentFormattingReentrancy);
        if (_document.StructuralCache.IsContentChangeInProgress)
            throw new InvalidOperationException(SR.TextContainerChangingReentrancyInvalid);

        DocumentPage page = null;

        if (!_backgroundPagination)
        {
            page = GetPage(pageNumber);
        }
        else
        {
            // If entire content has been already pre-paginated (BreakRecordTable is clean)
            // and requesting non-existing page number, return DocumentPage.Missing.
            if (_brt.IsClean && !_brt.HasPageBreakRecord(pageNumber)) page = DocumentPage.Missing;

            if (_brt.HasPageBreakRecord(pageNumber)) page = GetPage(pageNumber);

            if (page == null)
            {
                _asyncRequests.Add(new GetPageAsyncRequest(pageNumber, userState, this));
                InitiateNextAsyncOperation();
            }
        }

        if (page != null) OnGetPageCompleted(new GetPageCompletedEventArgs(page, pageNumber, null, false, userState));
    }

    public override DocumentPage GetPage(int pageNumber)
    {
        DocumentPage page;

        // Ensure usage from just one Dispatcher object.
        // FlowDocumentPaginator runs its own layout, hence there is a need
        // to protect it from random access from other threads.
        _dispatcherObject.VerifyAccess();

        // Page number cannot be negative.
        if (pageNumber < 0) throw new ArgumentOutOfRangeException(nameof(pageNumber), SR.IDPNegativePageNumber);

        // Reentrancy check.
        if (_document.StructuralCache.IsFormattingInProgress)
            throw new InvalidOperationException(SR.FlowDocumentFormattingReentrancy);
        if (_document.StructuralCache.IsContentChangeInProgress)
            throw new InvalidOperationException(SR.TextContainerChangingReentrancyInvalid);

        // Disable processing of the queue during blocking operations to prevent unrelated reentrancy.
        using (_document.Dispatcher.DisableProcessing())
        {
            _document.StructuralCache.IsFormattingInProgress = true; // Set reentrancy flag.
            try
            {
                // If entire content has been already pre-paginated (BreakRecordTable is clean)
                // and requesting non-existing page number, return DocumentPage.Missing.
                if (_brt.IsClean && !_brt.HasPageBreakRecord(pageNumber))
                {
                    page = DocumentPage.Missing;
                }
                else
                {
                    // If the DocumentPage is cached in the BreakRecordTable, use it.
                    page = _brt.GetCachedDocumentPage(pageNumber);
                    if (page == null)
                    {
                        // If requested page number does not have pre-calculated BreakRecord,
                        // do synchronous pagination up to the requested page number.
                        // [Synchronous pagination is done here, because GetPage is a sync operation.]
                        if (!_brt.HasPageBreakRecord(pageNumber))
                            page = FormatPagesTill(pageNumber);
                        // If requested page number does have pre-calculated BreakRecord,
                        // format a single page.
                        else
                            page = FormatPage(pageNumber);
                    }
                }
            }
            finally
            {
                _document.StructuralCache.IsFormattingInProgress = false; // Clear reentrancy flag.
            }
        }

        return page;
    }


    public override void GetPageNumberAsync(ContentPosition contentPosition, object userState)
    {
        // Content position cannot be null.
        ArgumentNullException.ThrowIfNull(contentPosition);
        // Content position cannot be Missing.
        if (contentPosition == ContentPosition.Missing)
            throw new ArgumentException(SR.IDPInvalidContentPosition, nameof(contentPosition));

        // ContentPosition must be of appropriate type and must be part of
        // the content.
        if (contentPosition is not TextPointer flowContentPosition)
            throw new ArgumentException(SR.IDPInvalidContentPosition, nameof(contentPosition));
        if (flowContentPosition.TextContainer != _document.StructuralCache.TextContainer)
            throw new ArgumentException(SR.IDPInvalidContentPosition, nameof(contentPosition));

        var pageNumber = 0;

        if (!_backgroundPagination)
        {
            pageNumber = GetPageNumber(contentPosition);
            OnGetPageNumberCompleted(
                new GetPageNumberCompletedEventArgs(contentPosition, pageNumber, null, false, userState));
        }
        else
        {
            if (_brt.GetPageNumberForContentPosition(flowContentPosition, ref pageNumber))
            {
                OnGetPageNumberCompleted(
                    new GetPageNumberCompletedEventArgs(contentPosition, pageNumber, null, false, userState));
            }
            else
            {
                _asyncRequests.Add(new GetPageNumberAsyncRequest(flowContentPosition, userState, this));
                InitiateNextAsyncOperation();
            }
        }
    }


    public override int GetPageNumber(ContentPosition contentPosition)
    {
        TextPointer flowContentPosition;
        int pageNumber;

        // Ensure usage from just one Dispatcher object.
        // FlowDocumentPaginator runs its own layout, hence there is a need
        // to protect it from random access from other threads.
        _dispatcherObject.VerifyAccess();

        // ContentPosition cannot be null.
        ArgumentNullException.ThrowIfNull(contentPosition);
        // ContentPosition must be of appropriate type and must be part of
        // the content.
        flowContentPosition = contentPosition as TextPointer;
        if (flowContentPosition == null)
            throw new ArgumentException(SR.IDPInvalidContentPosition, nameof(contentPosition));
        if (flowContentPosition.TextContainer != _document.StructuralCache.TextContainer)
            throw new ArgumentException(SR.IDPInvalidContentPosition, nameof(contentPosition));

        // We are about to perform synchronous pagination, so need to check for
        // reentrancy.
        if (_document.StructuralCache.IsFormattingInProgress)
            throw new InvalidOperationException(SR.FlowDocumentFormattingReentrancy);
        if (_document.StructuralCache.IsContentChangeInProgress)
            throw new InvalidOperationException(SR.TextContainerChangingReentrancyInvalid);

        // Disable processing of the queue during blocking operations to prevent unrelated reentrancy.
        using (_document.Dispatcher.DisableProcessing())
        {
            _document.StructuralCache.IsFormattingInProgress = true; // Set reentrancy flag.
            pageNumber = 0;
            try
            {
                while (!_brt.GetPageNumberForContentPosition(flowContentPosition, ref pageNumber))
                {
                    // If failed to get PageNumber and BreakRecordTable is clean,
                    // the input ContentPosition does not belong to the content.
                    // But according to check above, it does belong to the content.
                    // Break and return -1 in this case
                    if (_brt.IsClean)
                    {
                        pageNumber = -1;
                        break;
                    }

                    // Do synchronous pagination for the next missing page number.
                    FormatPage(pageNumber);
                }
            }
            finally
            {
                _document.StructuralCache.IsFormattingInProgress = false; // Clear reentrancy flag.
            }
        }

        return pageNumber;
    }

    public override ContentPosition GetPagePosition(DocumentPage page)
    {
        FlowDocumentPage flowDocumentPage;
        ITextView textView;
        ITextPointer position;
        Point point;
        MatrixTransform transform;

        // Ensure usage from just one Dispatcher object.
        // FlowDocumentPaginator runs its own layout, hence there is a need
        // to protect it from random access from other threads.
        _dispatcherObject.VerifyAccess();

        // ContentPosition cannot be null.
        ArgumentNullException.ThrowIfNull(page);
        // DocumentPage must be of appropriate type.
        flowDocumentPage = page as FlowDocumentPage;
        if (flowDocumentPage == null || flowDocumentPage.IsDisposed) return ContentPosition.Missing;

        // DocumentPage.Visual for printing scenarions needs to be always returned
        // in LeftToRight FlowDirection. Hence, if the document is RightToLeft,
        // mirroring transform need to be applied to the content of DocumentPage.Visual.
        point = new Point(0, 0);
        if (_document.FlowDirection == FlowDirection.RightToLeft)
        {
            transform = new MatrixTransform(-1.0, 0.0, 0.0, 1.0, flowDocumentPage.Size.Width, 0.0);
            transform.TryTransform(point, out var newPoint);
            point = newPoint;
        }

        // Get TextView for DocumentPage. Position of the page is calculated through hittesting
        // the top-left of the page. If position cannot be found, the start position of
        // the first range for TextView is treated as ContentPosition for the page.
        textView = (ITextView)((IServiceProvider)flowDocumentPage).GetService(typeof(ITextView));
        Invariant.Assert(textView != null, "Cannot access ITextView for FlowDocumentPage.");

        //Invariant.Assert(textView.TextSegments.Count > 0, "Page cannot be empty.");
        // It is not necessarily WPF's fault if there are no TextSegments.  
        // We have seen examples where PTS aborts the formatting because the content
        // exceeds its capacity.  Rather than crashing in this case, limp along
        // as if the position couldn't be determined.
        if (textView.TextSegments.Count == 0) return ContentPosition.Missing;

        position = textView.GetTextPositionFromPoint(point, true);
        position ??= textView.TextSegments[0].Start;
        return position is TextPointer ? (ContentPosition)position : ContentPosition.Missing;
    }

    public override ContentPosition GetObjectPosition(object o)
    {
        // Ensure usage from just one Dispatcher object.
        // FlowDocumentPaginator runs its own layout, hence there is a need
        // to protect it from random access from other threads.
        _dispatcherObject.VerifyAccess();

        // Object cannot be null.
        ArgumentNullException.ThrowIfNull(o);
        return _document.GetObjectPosition(o);
    }

    public override void CancelAsync(object userState)
    {
        if (userState == null)
            CancelAllAsyncOperations();
        else
            for (var index = 0; index < _asyncRequests.Count; index++)
            {
                var asyncRequest = _asyncRequests[index];

                if (asyncRequest.UserState == userState)
                {
                    asyncRequest.Cancel();
                    _asyncRequests.RemoveAt(index);
                    index--;
                }
            }
    }


    internal void InitiateNextAsyncOperation()
    {
        // Do background pagination if it is enabled and BreakRecordTable is not clean or async requests are pending
        if (_backgroundPagination && _backgroundPaginationOperation == null &&
            (!_brt.IsClean || _asyncRequests.Count > 0))
            _backgroundPaginationOperation = _document.Dispatcher.BeginInvoke(DispatcherPriority.Background,
                new DispatcherOperationCallback(OnBackgroundPagination), this);
    }

    internal void CancelAllAsyncOperations()
    {
        for (var index = 0; index < _asyncRequests.Count; index++) _asyncRequests[index].Cancel();

        _asyncRequests.Clear();
    }

    internal void OnPagesChanged(int pageStart, int pageCount)
    {
        OnPagesChanged(new PagesChangedEventArgs(pageStart, pageCount));
    }

    internal void OnPaginationProgress(int pageStart, int pageCount)
    {
        OnPaginationProgress(new PaginationProgressEventArgs(pageStart, pageCount));
    }

    internal void OnPaginationCompleted()
    {
        OnPaginationCompleted(EventArgs.Empty);
    }


    internal event BreakRecordTableInvalidatedEventHandler BreakRecordTableInvalidated;


    private void InvalidateBRT()
    {
        if (BreakRecordTableInvalidated != null) BreakRecordTableInvalidated(this, EventArgs.Empty);

        _brt.OnInvalidateLayout();
    }

    private void InvalidateBRTLayout(ITextPointer start, ITextPointer end)
    {
        _brt.OnInvalidateLayout(start, end);
    }


    private DocumentPage FormatPagesTill(int pageNumber)
    {
        // Pre-calculate all BreakRecords up to the point where the input
        // BreakRecord for specified pageNumber is available.
        // Stop when required BreakRecord is available or entire BreakRecordTable is clean.
        while (!_brt.HasPageBreakRecord(pageNumber) && !_brt.IsClean)
            // Get the first invalid entry in the BreakRecordTable, calculate
            // BreakRecord for it and update BreakRecordTable with the calculated
            // value.
            FormatPage(_brt.Count);

        // If entire BreakRecordTable is clean, the page is not available.
        if (_brt.IsClean) return DocumentPage.Missing;

        // The input BreakRecord for the specified page number is already available.
        // Format the requested page.
        return FormatPage(pageNumber);
    }

    private DocumentPage FormatPage(int pageNumber)
    {
        FlowDocumentPage page;
        PageBreakRecord breakRecordIn, breakRecordOut;
        Thickness pageMargin;
        Size pageSize;

        Invariant.Assert(_brt.HasPageBreakRecord(pageNumber), "BreakRecord for specified page number does not exist.");

        breakRecordIn = _brt.GetPageBreakRecord(pageNumber);
        page = new FlowDocumentPage(_document.StructuralCache);
        pageSize = ComputePageSize();
        pageMargin = _document.ComputePageMargin();

        breakRecordOut = page.FormatFinite(pageSize, pageMargin, breakRecordIn);
        page.Arrange(pageSize);

        // NOTE: May execute external code, so it is possible to get
        //       an exception here.
        _brt.UpdateEntry(pageNumber, page, breakRecordOut, page.DependentMax);
        return page;
    }

    private object OnBackgroundPagination(object arg)
    {
        var dtStart = DateTime.Now;
        DateTime dtStop;

        _backgroundPaginationOperation = null; // Clear out pending request.

        // Ensure usage from just one Dispatcher object.
        // FlowDocumentPaginator runs its own layout, hence there is a need
        // to protect it from random access from other threads.
        _dispatcherObject.VerifyAccess();

        // Detect reentrancy.
        if (_document.StructuralCache.IsFormattingInProgress)
            throw new InvalidOperationException(SR.FlowDocumentFormattingReentrancy);

        // Ignore this formatting request, if the element was already disposed.
        if (_document.StructuralCache.PtsContext.Disposed) return null;


        // Disable processing of the queue during blocking operations to prevent unrelated reentrancy.
        using (_document.Dispatcher.DisableProcessing())
        {
            _document.StructuralCache.IsFormattingInProgress = true; // Set reentrancy flag
            try
            {
                for (var index = 0; index < _asyncRequests.Count; index++)
                {
                    var asyncRequest = _asyncRequests[index];

                    if (asyncRequest.Process())
                    {
                        _asyncRequests.RemoveAt(index);
                        index--; // Offset the index add
                    }
                }

                dtStop = DateTime.Now;

                if (_backgroundPagination && !_brt.IsClean)
                {
                    // Calculate BreakRecords until entire content is calculated or
                    // specific time span has been exceeded (_paginationTimeout).
                    while (!_brt.IsClean)
                    {
                        // Get the first invalid entry in the BreakRecordTable, calculate
                        // BreakRecord for it and update BreakRecordTable with the calculated
                        // value.
                        FormatPage(_brt.Count);

                        // Update time span.
                        dtStop = DateTime.Now;
                        var timeSpan = (dtStop.Ticks - dtStart.Ticks) / TimeSpan.TicksPerMillisecond;

                        if (timeSpan > _paginationTimeout) break;
                    }

                    // Initiate the next async operation.
                    InitiateNextAsyncOperation();
                }
            }
            finally
            {
                _document.StructuralCache.IsFormattingInProgress = false; // Clear reentrancy flag.
            }
        }

        return null;
    }

    private Size ComputePageSize()
    {
        double max, min;
        Size pageSize = new(_document.PageWidth, _document.PageHeight);
        if (double.IsNaN(pageSize.Width))
        {
            pageSize.Width = _pageSize.Width;
            max = _document.MaxPageWidth;
            if (pageSize.Width > max) pageSize.Width = max;
            min = _document.MinPageWidth;
            if (pageSize.Width < min) pageSize.Width = min;
        }

        if (double.IsNaN(pageSize.Height))
        {
            pageSize.Height = _pageSize.Height;
            max = _document.MaxPageHeight;
            if (pageSize.Height > max) pageSize.Height = max;
            min = _document.MinPageHeight;
            if (pageSize.Height < min) pageSize.Height = min;
        }

        return pageSize;
    }


    private abstract class AsyncRequest
    {
        protected readonly FlowDocumentPaginator Paginator;


        internal readonly object UserState;

        internal AsyncRequest(object userState, FlowDocumentPaginator paginator)
        {
            UserState = userState;
            Paginator = paginator;
        }

        internal abstract void Cancel();

        internal abstract bool Process();
    }


    private class GetPageAsyncRequest : AsyncRequest
    {
        internal readonly int PageNumber;

        internal GetPageAsyncRequest(int pageNumber, object userState, FlowDocumentPaginator paginator) : base(
            userState, paginator)
        {
            PageNumber = pageNumber;
        }

        internal override void Cancel()
        {
            Paginator.OnGetPageCompleted(new GetPageCompletedEventArgs(null, PageNumber, null, true, UserState));
        }

        internal override bool Process()
        {
            if (!Paginator._brt.HasPageBreakRecord(PageNumber)) return false;

            var page = Paginator.FormatPage(PageNumber);

            Paginator.OnGetPageCompleted(new GetPageCompletedEventArgs(page, PageNumber, null, false, UserState));

            return true;
        }
    }

    private class GetPageNumberAsyncRequest : AsyncRequest
    {
        internal readonly TextPointer TextPointer;

        internal GetPageNumberAsyncRequest(TextPointer textPointer, object userState, FlowDocumentPaginator paginator) :
            base(userState, paginator)
        {
            TextPointer = textPointer;
        }

        internal override void Cancel()
        {
            Paginator.OnGetPageNumberCompleted(
                new GetPageNumberCompletedEventArgs(TextPointer, -1, null, true, UserState));
        }

        internal override bool Process()
        {
            var pageNumber = 0;

            if (!Paginator._brt.GetPageNumberForContentPosition(TextPointer, ref pageNumber)) return false;

            Paginator.OnGetPageNumberCompleted(
                new GetPageNumberCompletedEventArgs(TextPointer, pageNumber, null, false, UserState));

            return true;
        }
    }


    private class CustomDispatcherObject : DispatcherObject
    {
    }
}