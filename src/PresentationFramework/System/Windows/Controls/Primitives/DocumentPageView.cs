// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Provides a view port for a page of content for a DocumentPage.
//

using System.Windows.Automation.Peers;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using MS.Internal;
using MS.Internal.Documents;
using MS.Internal.KnownBoxes;
// AutomationPeer
// DocumentPaginator
// Visual
// RenderTargetBitmap
// Dispatcher
// Invariant
// DocumentPageHost, DocumentPageTextView

// BooleanBoxes


namespace System.Windows.Controls.Primitives;

public class DocumentPageView : FrameworkElement, IServiceProvider, IDisposable
{
    public static readonly DependencyProperty PageNumberProperty =
        DependencyProperty.Register(
            "PageNumber",
            typeof(int),
            typeof(DocumentPageView),
            new FrameworkPropertyMetadata(
                0,
                FrameworkPropertyMetadataOptions.AffectsMeasure,
                OnPageNumberChanged));

    public static readonly DependencyProperty StretchProperty =
        Viewbox.StretchProperty.AddOwner(
            typeof(DocumentPageView),
            new FrameworkPropertyMetadata(
                Stretch.Uniform,
                FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty StretchDirectionProperty =
        Viewbox.StretchDirectionProperty.AddOwner(
            typeof(DocumentPageView),
            new FrameworkPropertyMetadata(
                StretchDirection.DownOnly,
                FrameworkPropertyMetadataOptions.AffectsMeasure));

    private DocumentPage _documentPageAsync;


    private DocumentPaginator _documentPaginator;
    private bool _newPageConnected;
    private DocumentPageHost _pageHost;
    private Visual _pageVisualClone;
    private double _pageZoom;
    private bool _suspendLayout;
    private DocumentPageTextView _textView;
    private Size _visualCloneSize;

    static DocumentPageView()
    {
        ClipToBoundsProperty.OverrideMetadata(typeof(DocumentPageView), new PropertyMetadata(BooleanBoxes.TrueBox));
    }


    public DocumentPageView()
    {
        _pageZoom = 1.0;
    }


    public DocumentPaginator DocumentPaginator
    {
        get => _documentPaginator;
        set
        {
            CheckDisposed();
            if (_documentPaginator != value)
            {
                // Cleanup all state associated with old Paginator.
                if (_documentPaginator != null)
                {
                    _documentPaginator.GetPageCompleted -= HandleGetPageCompleted;
                    _documentPaginator.PagesChanged -= HandlePagesChanged;
                    DisposeCurrentPage();
                    DisposeAsyncPage();
                }

                Invariant.Assert(DocumentPageInternal == null);
                Invariant.Assert(_documentPageAsync == null);
                _documentPaginator = value;
                _textView = null;

                // Register for events on new Paginator and invalidate 
                // measure to force content update.
                if (_documentPaginator != null)
                {
                    _documentPaginator.GetPageCompleted += HandleGetPageCompleted;
                    _documentPaginator.PagesChanged += HandlePagesChanged;
                }

                InvalidateMeasure();
            }
        }
    }

    public DocumentPage DocumentPage => DocumentPageInternal ?? DocumentPage.Missing;

    public int PageNumber
    {
        get => (int)GetValue(PageNumberProperty);
        set => SetValue(PageNumberProperty, value);
    }

    public Stretch Stretch
    {
        get => (Stretch)GetValue(StretchProperty);
        set => SetValue(StretchProperty, value);
    }

    public StretchDirection StretchDirection
    {
        get => (StretchDirection)GetValue(StretchDirectionProperty);
        set => SetValue(StretchDirectionProperty, value);
    }


    protected bool IsDisposed { get; private set; }

    protected override int VisualChildrenCount => _pageHost != null ? 1 : 0;


    internal bool UseAsynchronousGetPage { get; set; } = true;

    internal DocumentPage DocumentPageInternal { get; private set; }


    void IDisposable.Dispose()
    {
        Dispose();
    }


    object IServiceProvider.GetService(Type serviceType)
    {
        return GetService(serviceType);
    }


    public event EventHandler PageConnected;

    public event EventHandler PageDisconnected;


    protected override void OnDpiChanged(DpiScale oldDpiScaleInfo, DpiScale newDpiScaleInfo)
    {
        DisposeCurrentPage();
        DisposeAsyncPage();
    }

    protected sealed override Size MeasureOverride(Size availableSize)
    {
        Size newPageSize, pageZoom;
        Size pageSize;
        Size desiredSize = new(); // If no page is available, return (0,0) as size.

        CheckDisposed();

        if (_suspendLayout)
        {
            desiredSize = DesiredSize;
        }
        else if (_documentPaginator != null)
        {
            // Reflow content if needed.
            if (ShouldReflowContent())
                // Reflow is disabled when dealing with infinite size in both directions.
                // If only one dimention is infinte, calculate value based on PageSize of the
                // document and Stretching properties.
                if (!double.IsInfinity(availableSize.Width) || !double.IsInfinity(availableSize.Height))
                {
                    pageSize = _documentPaginator.PageSize;
                    if (double.IsInfinity(availableSize.Width))
                    {
                        newPageSize = new Size
                        {
                            Height = availableSize.Height / _pageZoom
                        };
                        newPageSize.Width =
                            newPageSize.Height * (pageSize.Width / pageSize.Height); // Keep aspect ratio.
                    }
                    else if (double.IsInfinity(availableSize.Height))
                    {
                        newPageSize = new Size
                        {
                            Width = availableSize.Width / _pageZoom
                        };
                        newPageSize.Height =
                            newPageSize.Width * (pageSize.Height / pageSize.Width); // Keep aspect ratio.
                    }
                    else
                    {
                        newPageSize = new Size(availableSize.Width / _pageZoom, availableSize.Height / _pageZoom);
                    }

                    if (!DoubleUtil.AreClose(pageSize, newPageSize)) _documentPaginator.PageSize = newPageSize;
                }

            // If the main page or pending async page are not available yet, 
            // asynchronously request new page from Paginator.
            if (DocumentPageInternal == null && _documentPageAsync == null)
            {
                if (PageNumber >= 0)
                {
                    if (UseAsynchronousGetPage)
                    {
                        _documentPaginator.GetPageAsync(PageNumber, this);
                    }
                    else
                    {
                        _documentPageAsync = _documentPaginator.GetPage(PageNumber);
                        _documentPageAsync ??= DocumentPage.Missing;
                    }
                }
                else
                {
                    DocumentPageInternal = DocumentPage.Missing;
                }
            }

            // If pending async page is available, discard the main page and
            // set _documentPage to _documentPageAsync. 
            if (_documentPageAsync != null)
            {
                // Do cleanup for currently used page, because it gets replaced.
                DisposeCurrentPage();
                // DisposeCurrentPage raises PageDisposed and DocumentPage.PageDestroyed events.
                // Handlers for those events may dispose _documentPageAsync. Treat this situation
                // as missing page.
                _documentPageAsync ??= DocumentPage.Missing;
                if (_pageVisualClone != null) RemoveDuplicateVisual();

                // Replace the main page with cached async page.
                DocumentPageInternal = _documentPageAsync;
                if (DocumentPageInternal != DocumentPage.Missing)
                {
                    DocumentPageInternal.PageDestroyed += HandlePageDestroyed;
                    _documentPageAsync.PageDestroyed -= HandleAsyncPageDestroyed;
                }

                _documentPageAsync = null;

                // Set a flag that will indicate that a PageConnected must be fired in 
                // ArrangeOverride
                _newPageConnected = true;
            }

            // If page is available, return its size as desired size.
            if (DocumentPageInternal != null && DocumentPageInternal != DocumentPage.Missing)
            {
                pageSize = new Size(DocumentPageInternal.Size.Width * _pageZoom,
                    DocumentPageInternal.Size.Height * _pageZoom);
                pageZoom = Viewbox.ComputeScaleFactor(availableSize, pageSize, Stretch, StretchDirection);
                desiredSize = new Size(pageSize.Width * pageZoom.Width, pageSize.Height * pageZoom.Height);
            }

            if (_pageVisualClone != null) desiredSize = _visualCloneSize;
        }

        return desiredSize;
    }

    protected sealed override Size ArrangeOverride(Size finalSize)
    {
        Transform pageTransform;
        ScaleTransform pageScaleTransform;
        Visual pageVisual;
        Size pageSize, pageZoom;

        CheckDisposed();

        if (_pageVisualClone == null)
        {
            if (_pageHost == null)
            {
                _pageHost = new DocumentPageHost();
                AddVisualChild(_pageHost);
            }

            Invariant.Assert(_pageHost != null);

            pageVisual = DocumentPageInternal?.Visual;
            if (pageVisual == null)
            {
                // Remove existing visiual children.
                _pageHost.PageVisual = null;

                // Reset offset and transform on the page host before Arrange
                _pageHost.CachedOffset = new Point();
                _pageHost.RenderTransform = null;

                // Size for the page host needs to be set to finalSize
                _pageHost.Arrange(new Rect(_pageHost.CachedOffset, finalSize));
            }
            else
            {
                // Add visual representing the page contents. For performance reasons
                // first check if it is already insered there.
                if (_pageHost.PageVisual != pageVisual)
                {
                    // There might be a case where a visual associated with a page was 
                    // inserted to a visual tree before. It got removed later, but GC did not
                    // destroy its parent yet. To workaround this case always check for the parent
                    // of page visual and disconnect it, when necessary.
                    DocumentPageHost.DisconnectPageVisual(pageVisual);

                    _pageHost.PageVisual = pageVisual;
                }

                // Compute transform to be applied to the page visual. First take into account
                // mirroring transform, if necessary. Apply also scaling transform.
                pageSize = DocumentPageInternal.Size;
                pageTransform = Transform.Identity;

                // DocumentPage.Visual is always LeftToRight, so if the current
                // FlowDirection is RightToLeft, need to unmirror the child visual.
                if (FlowDirection == FlowDirection.RightToLeft)
                    pageTransform = new MatrixTransform(-1.0, 0.0, 0.0, 1.0, pageSize.Width, 0.0);

                // Apply zooming
                if (!DoubleUtil.IsOne(_pageZoom))
                {
                    pageScaleTransform = new ScaleTransform(_pageZoom, _pageZoom);
                    if (pageTransform == Transform.Identity)
                        pageTransform = pageScaleTransform;
                    else
                        pageTransform = new MatrixTransform(pageTransform.Value * pageScaleTransform.Value);
                    pageSize = new Size(pageSize.Width * _pageZoom, pageSize.Height * _pageZoom);
                }

                // Apply stretch properties
                pageZoom = Viewbox.ComputeScaleFactor(finalSize, pageSize, Stretch, StretchDirection);
                if (!DoubleUtil.IsOne(pageZoom.Width) || !DoubleUtil.IsOne(pageZoom.Height))
                {
                    pageScaleTransform = new ScaleTransform(pageZoom.Width, pageZoom.Height);
                    if (pageTransform == Transform.Identity)
                        pageTransform = pageScaleTransform;
                    else
                        pageTransform = new MatrixTransform(pageTransform.Value * pageScaleTransform.Value);
                    pageSize = new Size(pageSize.Width * pageZoom.Width, pageSize.Height * pageZoom.Height);
                }

                // Set offset and transform on the page host before Arrange
                _pageHost.CachedOffset = new Point((finalSize.Width - pageSize.Width) / 2,
                    (finalSize.Height - pageSize.Height) / 2);
                _pageHost.RenderTransform = pageTransform;

                // Arrange pagehost to original size of the page.
                _pageHost.Arrange(new Rect(_pageHost.CachedOffset, DocumentPageInternal.Size));
            }

            // Fire sync notification if new page was connected.
            if (_newPageConnected) OnPageConnected();

            // Transform for the page has been changed, need to notify TextView about the changes.
            OnTransformChangedAsync();
        }
        else
        {
            if (_pageHost.PageVisual != _pageVisualClone)
            {
                // Remove existing visiual children.
                _pageHost.PageVisual = _pageVisualClone;
                // Size for the page host needs to be set to finalSize

                // Use previous offset and transform
                _pageHost.Arrange(new Rect(_pageHost.CachedOffset, finalSize));
            }
        }

        return base.ArrangeOverride(finalSize);
    }

    protected override Visual GetVisualChild(int index)
    {
        if (index != 0 || _pageHost == null)
            throw new ArgumentOutOfRangeException(nameof(index), index, SR.Visual_ArgumentOutOfRange);
        return _pageHost;
    }

    protected void Dispose()
    {
        if (!IsDisposed)
        {
            IsDisposed = true;

            // Cleanup all state associated with Paginator.
            if (_documentPaginator != null)
            {
                _documentPaginator.GetPageCompleted -= HandleGetPageCompleted;
                _documentPaginator.PagesChanged -= HandlePagesChanged;
                _documentPaginator.CancelAsync(this);
                DisposeCurrentPage();
                DisposeAsyncPage();
            }

            Invariant.Assert(DocumentPageInternal == null);
            Invariant.Assert(_documentPageAsync == null);
            _documentPaginator = null;
            _textView = null;
        }
    }

    protected object GetService(Type serviceType)
    {
        object service = null;
        ArgumentNullException.ThrowIfNull(serviceType);
        CheckDisposed();

        // No service is available if the Content does not provide
        // any services.
        if (_documentPaginator is not null and IServiceProvider)
        {
            // Following services are available:
            // (1) TextView - wrapper for TextView exposed by the current page.
            // (2) TextContainer - the service object is retrieved from DocumentPaginator.
            if (serviceType == typeof(ITextView))
            {
                if (_textView == null)
                    if (((IServiceProvider)_documentPaginator).GetService(typeof(ITextContainer)) is ITextContainer tc)
                        _textView = new DocumentPageTextView(this, tc);

                service = _textView;
            }
            else if (serviceType == typeof(TextContainer) || serviceType == typeof(ITextContainer))
            {
                service = ((IServiceProvider)_documentPaginator).GetService(serviceType);
            }
        }

        return service;
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new DocumentPageViewAutomationPeer(this);
    }


    internal void SetPageZoom(double pageZoom)
    {
        Invariant.Assert(!DoubleUtil.LessThanOrClose(pageZoom, 0d) && !double.IsInfinity(pageZoom));
        Invariant.Assert(!IsDisposed);

        if (!DoubleUtil.AreClose(_pageZoom, pageZoom))
        {
            _pageZoom = pageZoom;
            InvalidateMeasure();
        }
    }

    internal void SuspendLayout()
    {
        _suspendLayout = true;
        _pageVisualClone = DuplicatePageVisual();
        _visualCloneSize = DesiredSize;
    }

    internal void ResumeLayout()
    {
        _suspendLayout = false;
        _pageVisualClone = null;
        InvalidateMeasure();
    }

    internal void DuplicateVisual()
    {
        if (DocumentPageInternal != null && _pageVisualClone == null)
        {
            _pageVisualClone = DuplicatePageVisual();
            _visualCloneSize = DesiredSize;
            InvalidateArrange();
        }
    }

    internal void RemoveDuplicateVisual()
    {
        if (_pageVisualClone != null)
        {
            _pageVisualClone = null;
            InvalidateArrange();
        }
    }


    private void HandlePageDestroyed(object sender, EventArgs e)
    {
        if (!IsDisposed)
        {
            InvalidateMeasure();
            DisposeCurrentPage();
        }
    }

    private void HandleAsyncPageDestroyed(object sender, EventArgs e)
    {
        if (!IsDisposed) DisposeAsyncPage();
    }

    private void HandleGetPageCompleted(object sender, GetPageCompletedEventArgs e)
    {
        if (!IsDisposed && e != null && !e.Cancelled && e.Error == null)
            if (e.PageNumber == PageNumber && e.UserState == this)
            {
                if (_documentPageAsync != null && _documentPageAsync != DocumentPage.Missing)
                    _documentPageAsync.PageDestroyed -= HandleAsyncPageDestroyed;
                _documentPageAsync = e.DocumentPage;
                _documentPageAsync ??= DocumentPage.Missing;
                if (_documentPageAsync != DocumentPage.Missing)
                    _documentPageAsync.PageDestroyed += HandleAsyncPageDestroyed;
                InvalidateMeasure();
            }
        // else; the page is not ours
    }

    private void HandlePagesChanged(object sender, PagesChangedEventArgs e)
    {
        if (!IsDisposed && e != null)
            if (PageNumber >= e.Start &&
                (e.Count == int.MaxValue || PageNumber <= e.Start + e.Count))
                OnPageContentChanged();
    }

    private void OnTransformChangedAsync()
    {
        Dispatcher.BeginInvoke(DispatcherPriority.Normal,
            new DispatcherOperationCallback(OnTransformChanged), null);
    }

    private object OnTransformChanged(object arg)
    {
        if (_textView != null && DocumentPageInternal != null) _textView.OnTransformChanged();
        return null;
    }

    private void OnPageConnected()
    {
        _newPageConnected = false;
        _textView?.OnPageConnected();
        if (PageConnected != null && DocumentPageInternal != null) PageConnected(this, EventArgs.Empty);
    }

    private void OnPageDisconnected()
    {
        _textView?.OnPageDisconnected();
        if (PageDisconnected != null) PageDisconnected(this, EventArgs.Empty);
    }

    private void OnPageContentChanged()
    {
        // Force remeasure which will cause to reget DocumentPage
        InvalidateMeasure();
        // Do cleanup for currently used page, because it gets replaced.
        DisposeCurrentPage();
        DisposeAsyncPage();
    }

    private void DisposeCurrentPage()
    {
        // Do cleanup for currently used page, because it gets replaced.
        if (DocumentPageInternal != null)
        {
            // Remove visual for currently used page.
            _pageHost?.PageVisual = null;

            // Clear TextView & DocumentPage
            if (DocumentPageInternal != DocumentPage.Missing) DocumentPageInternal.PageDestroyed -= HandlePageDestroyed;
            if (DocumentPageInternal is IDisposable) ((IDisposable)DocumentPageInternal).Dispose();
            DocumentPageInternal = null;

            OnPageDisconnected();
        }
    }

    private void DisposeAsyncPage()
    {
        // Do cleanup for cached async page.
        if (_documentPageAsync != null)
        {
            if (_documentPageAsync != DocumentPage.Missing)
                _documentPageAsync.PageDestroyed -= HandleAsyncPageDestroyed;
            if (_documentPageAsync is IDisposable) ((IDisposable)_documentPageAsync).Dispose();
            _documentPageAsync = null;
        }
    }

    private void CheckDisposed()
    {
        ObjectDisposedException.ThrowIf(IsDisposed, typeof(DocumentPageView));
    }

    private bool ShouldReflowContent()
    {
        var shouldReflow = false;
        DocumentViewerBase hostViewer;

        if (DocumentViewerBase.GetIsMasterPage(this))
        {
            hostViewer = GetHostViewer();
            if (hostViewer != null) shouldReflow = hostViewer.IsMasterPageView(this);
        }

        return shouldReflow;
    }

    private DocumentViewerBase GetHostViewer()
    {
        DocumentViewerBase hostViewer = null;
        Visual visualParent;

        // First do quick check for TemplatedParent. It will cover good
        // amount of cases, because static viewers will have their 
        // DocumentPageViews defined in the style.
        // If quick check does not work, do a visual tree walk.
        if (TemplatedParent is DocumentViewerBase)
        {
            hostViewer = (DocumentViewerBase)TemplatedParent;
        }
        else
        {
            // Check if hosted by DocumentViewerBase.
            visualParent = VisualTreeHelper.GetParent(this) as Visual;
            while (visualParent != null)
            {
                if (visualParent is DocumentViewerBase)
                {
                    hostViewer = (DocumentViewerBase)visualParent;
                    break;
                }

                visualParent = VisualTreeHelper.GetParent(visualParent) as Visual;
            }
        }

        return hostViewer;
    }


    private static void OnPageNumberChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        Invariant.Assert(d is not null and DocumentPageView);
        ((DocumentPageView)d).OnPageContentChanged();
    }

    private DrawingVisual DuplicatePageVisual()
    {
        DrawingVisual drawingVisual = null;
        if (_pageHost != null && _pageHost.PageVisual != null && DocumentPageInternal.Size != Size.Empty)
        {
            const double maxWidth = 4096.0;
            const double maxHeight = maxWidth;

            Rect pageVisualRect = new(DocumentPageInternal.Size);

            pageVisualRect.Width = Math.Min(pageVisualRect.Width, maxWidth);
            pageVisualRect.Height = Math.Min(pageVisualRect.Height, maxHeight);

            drawingVisual = new DrawingVisual();

            try
            {
                if (pageVisualRect.Width > 1.0 && pageVisualRect.Height > 1.0)
                {
                    RenderTargetBitmap renderTargetBitmap = new((int)pageVisualRect.Width, (int)pageVisualRect.Height,
                        96.0, 96.0, PixelFormats.Pbgra32);
                    renderTargetBitmap.Render(_pageHost.PageVisual);

                    ImageBrush imageBrush = new(renderTargetBitmap);
                    drawingVisual.Opacity = 0.50;
                    using var dc = drawingVisual.RenderOpen();
                    dc.DrawRectangle(imageBrush, null, pageVisualRect);
                }
            }
            catch (OverflowException)
            {
                // Ignore overflow exception - caused by render target creation not possible under current memory conditions.
            }
        }

        return drawingVisual;
    }
}