// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: DocumentGridPage displays a graphical representation of an
//              DocumentPaginator page including drop-shadow 
//              and is used by DocumentGrid.
//


using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;

namespace MS.Internal.Documents;

internal class DocumentGridPage : FrameworkElement, IDisposable
{
    private bool _disposed;
    private ContentControl _documentContainer;
    private DocumentPageView _documentPageView;
    private bool _loaded;
    private DocumentPaginator _paginator;

    private bool _showPageBorders;


    private bool hasAddedChildren;


    public DocumentGridPage(DocumentPaginator paginator)
    {
        _paginator = paginator;

        //Attach the GetPageCompleted event handler to the paginator so we can
        //use it to keep track of whether our page has been loaded yet.
        _paginator.GetPageCompleted += OnGetPageCompleted;

        //Set up the static elements of our Visual Tree.
        Init();
    }


    public DocumentPage DocumentPage
    {
        get
        {
            CheckDisposed();
            return _documentPageView.DocumentPage;
        }
    }

    public int PageNumber
    {
        get
        {
            CheckDisposed();
            return _documentPageView.PageNumber;
        }
        set
        {
            CheckDisposed();
            if (_documentPageView.PageNumber != value) _documentPageView.PageNumber = value;
        }
    }

    public DocumentPageView DocumentPageView
    {
        get
        {
            CheckDisposed();
            return _documentPageView;
        }
    }

    public bool ShowPageBorders
    {
        get
        {
            CheckDisposed();
            return _showPageBorders;
        }

        set
        {
            CheckDisposed();
            if (_showPageBorders != value)
            {
                _showPageBorders = value;
                InvalidateMeasure();
            }
        }
    }

    public bool IsPageLoaded
    {
        get
        {
            CheckDisposed();
            return _loaded;
        }
    }

    protected override int VisualChildrenCount
    {
        get
        {
            if (!_disposed && hasAddedChildren)
                return 1;
            return 0;
        }
    }


    void IDisposable.Dispose()
    {
        GC.SuppressFinalize(this);

        Dispose();
    }


    public event EventHandler PageLoaded;


    protected override Visual GetVisualChild(int index)
    {
        CheckDisposed();

        // count is either 0 or 1
        if (VisualChildrenCount != 0)
            return index switch
            {
                0 => _documentContainer,
                _ => throw new ArgumentOutOfRangeException(nameof(index), index, SR.Visual_ArgumentOutOfRange)
            };

        throw new ArgumentOutOfRangeException(nameof(index), index, SR.Visual_ArgumentOutOfRange);
    }


    protected sealed override Size MeasureOverride(Size availableSize)
    {
        CheckDisposed();

        if (!hasAddedChildren)
        {
            AddVisualChild(_documentContainer);

            hasAddedChildren = true;
        }

        //Show / hide the border and drop shadow based on the current
        //state of the ShowPageBorders property.
        if (ShowPageBorders)
        {
            var key = new ComponentResourceKey(typeof(FrameworkElement), "DocumentGridPageContainerWithBorder");
            _documentContainer.SetCurrentValue(StyleProperty, TryFindResource(key));
        }
        else
        {
            _documentContainer.SetCurrentValue(StyleProperty, TryFindResource(typeof(ContentControl)));
        }

        //Measure our children.
        _documentContainer.Measure(availableSize);

        //Set the Page Zoom on the DocumentPageView to the ratio between our measure constraint
        //and the actual size of the page; this will cause the DPV to scale our page appropriately.
        if (DocumentPage.Size != Size.Empty && DocumentPage.Size.Width != 0.0)
            _documentPageView.SetPageZoom(availableSize.Width / DocumentPage.Size.Width);

        return availableSize;
    }

    protected sealed override Size ArrangeOverride(Size arrangeSize)
    {
        CheckDisposed();

        //Arrange the page container, no offset.
        _documentContainer.Arrange(new Rect(new Point(0.0, 0.0), arrangeSize));

        base.ArrangeOverride(arrangeSize);
        return arrangeSize;
    }


    private void Init()
    {
        //Create the DocumentPageView, which will display our
        //content.
        _documentPageView = new DocumentPageView
        {
            ClipToBounds = true,
            StretchDirection = StretchDirection.Both,
            PageNumber = int.MaxValue
        };

        //Create the content control that contains the page content.
        _documentContainer = new ContentControl
        {
            Content = _documentPageView
        };

        _loaded = false;
    }

    private void OnGetPageCompleted(object sender, GetPageCompletedEventArgs e)
    {
        //If the GetPageCompleted action completed successfully
        //and is our page then we'll set the flag and fire the event.
        if (!_disposed &&
            e != null &&
            !e.Cancelled &&
            e.Error == null &&
            e.PageNumber != int.MaxValue &&
            e.PageNumber == PageNumber &&
            e.DocumentPage != null &&
            e.DocumentPage != DocumentPage.Missing)
        {
            _loaded = true;

            if (PageLoaded != null) PageLoaded(this, EventArgs.Empty);
        }
    }

    protected void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;

            //Detach the GetPageCompleted event from the content.
            _paginator?.GetPageCompleted -= OnGetPageCompleted;
            _paginator = null;

            //Dispose our DocumentPageView.
            var dpv = _documentPageView as IDisposable;
            dpv?.Dispose();
        }
    }

    private void CheckDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, typeof(DocumentPageView));
    }
}