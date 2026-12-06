// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Threading;
using MS.Internal.KnownBoxes;
// Rect, Point
// ITextSelection
// FlowDocumentScrollViewer
// Dispatcher

// BooleanBoxes

namespace MS.Internal.Documents;

internal interface IFlowDocumentViewer
{
    ContentPosition ContentPosition { get; set; }

    ITextSelection TextSelection { get; set; }

    bool CanGoToPreviousPage { get; }

    bool CanGoToNextPage { get; }

    int PageNumber { get; }

    int PageCount { get; }
    void PreviousPage();

    void NextPage();

    void FirstPage();

    void LastPage();

    void Print();

    void CancelPrint();

    void ShowFindResult(ITextRange findResult);

    bool CanGoToPage(int pageNumber);

    void GoToPage(int pageNumber);

    void SetDocument(FlowDocument document);

    event EventHandler PageNumberChanged;

    event EventHandler PageCountChanged;

    event EventHandler PrintStarted;

    event EventHandler PrintCompleted;
}

internal class ReaderScrollViewer : FlowDocumentScrollViewer, IFlowDocumentViewer
{
    private EventHandler _pageCountChanged;


    private EventHandler _pageNumberChanged;
    private EventHandler _printCompleted;
    private EventHandler _printStarted;


    void IFlowDocumentViewer.PreviousPage()
    {
        ScrollViewer?.PageUp();
    }

    void IFlowDocumentViewer.NextPage()
    {
        ScrollViewer?.PageDown();
    }

    void IFlowDocumentViewer.FirstPage()
    {
        ScrollViewer?.ScrollToHome();
    }

    void IFlowDocumentViewer.LastPage()
    {
        ScrollViewer?.ScrollToEnd();
    }

    void IFlowDocumentViewer.Print()
    {
        OnPrintCommand();
    }

    void IFlowDocumentViewer.CancelPrint()
    {
        OnCancelPrintCommand();
    }

    void IFlowDocumentViewer.ShowFindResult(ITextRange findResult)
    {
        // If we found something, TextEditor will bring the selection into view.
        // It is possible, because RenderScope is inside ScrollViewer.
    }

    bool IFlowDocumentViewer.CanGoToPage(int pageNumber)
    {
        // FlowDocumentScrollViewer is always a 1 page document, so its page number will always be 1
        return pageNumber == 1;
    }

    void IFlowDocumentViewer.GoToPage(int pageNumber)
    {
        if (pageNumber == 1 && ScrollViewer != null) ScrollViewer.ScrollToHome();
    }

    void IFlowDocumentViewer.SetDocument(FlowDocument document)
    {
        Document = document;
    }

    ContentPosition IFlowDocumentViewer.ContentPosition
    {
        get => ContentPosition;
        set
        {
            if (value != null && Document != null)
                // This need be called because the UI may not be ready when Contentposition is set.
                Dispatcher.BeginInvoke(DispatcherPriority.Input,
                    new DispatcherOperationCallback(BringContentPositionIntoView), value);
        }
    }

    ITextSelection IFlowDocumentViewer.TextSelection
    {
        get => Selection;
        set
        {
            if (value != null && Document != null)
                // This need be called because the UI may not be ready when Contentposition is set.
                Dispatcher.BeginInvoke(DispatcherPriority.Input, new DispatcherOperationCallback(SetTextSelection),
                    value);
        }
    }

    bool IFlowDocumentViewer.CanGoToPreviousPage => false;

    bool IFlowDocumentViewer.CanGoToNextPage => false;

    int IFlowDocumentViewer.PageNumber => Document != null ? 1 : 0;

    int IFlowDocumentViewer.PageCount => Document != null ? 1 : 0;

    event EventHandler IFlowDocumentViewer.PageNumberChanged
    {
        add => _pageNumberChanged += value;
        remove => _pageNumberChanged -= value;
    }

    event EventHandler IFlowDocumentViewer.PageCountChanged
    {
        add => _pageCountChanged += value;
        remove => _pageCountChanged -= value;
    }

    event EventHandler IFlowDocumentViewer.PrintStarted
    {
        add => _printStarted += value;
        remove => _printStarted -= value;
    }

    event EventHandler IFlowDocumentViewer.PrintCompleted
    {
        add => _printCompleted += value;
        remove => _printCompleted -= value;
    }


    protected override void OnPrintCompleted()
    {
        base.OnPrintCompleted();

        if (_printCompleted != null) _printCompleted(this, EventArgs.Empty);
    }

    protected override void OnPrintCommand()
    {
        base.OnPrintCommand();

        if (_printStarted != null && IsPrinting) _printStarted(this, EventArgs.Empty);
    }

    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        // PageCount and PageNumber are dependent on Document property value.
        // Hence need to raise changed events when Document property is changing.
        if (e.Property == DocumentProperty)
        {
            if (_pageNumberChanged != null) _pageNumberChanged(this, EventArgs.Empty);
            if (_pageCountChanged != null) _pageCountChanged(this, EventArgs.Empty);
        }
    }


    private bool IsValidTextSelectionForDocument(ITextSelection textSelection, FlowDocument flowDocument)
    {
        if (textSelection.Start != null &&
            textSelection.Start.TextContainer == flowDocument.StructuralCache.TextContainer) return true;

        return false;
    }

    private object SetTextSelection(object arg)
    {
        if (arg is ITextSelection newTextSelection && Document != null &&
            IsValidTextSelectionForDocument(newTextSelection, Document))
        {
            var textSelection = Document.StructuralCache.TextContainer.TextSelection;
            if (textSelection != null)
            {
                textSelection.SetCaretToPosition(newTextSelection.AnchorPosition,
                    newTextSelection.MovingPosition.LogicalDirection, true, true);
                textSelection.ExtendToPosition(newTextSelection.MovingPosition);
            }
        }

        return null;
    }
}

internal class ReaderPageViewer : FlowDocumentPageViewer, IFlowDocumentViewer
{
    private EventHandler _pageCountChanged;


    private EventHandler _pageNumberChanged;
    private EventHandler _printCompleted;
    private EventHandler _printStarted;
    private bool _raisePageCountChanged;
    private bool _raisePageNumberChanged;


    void IFlowDocumentViewer.PreviousPage()
    {
        OnPreviousPageCommand();
    }

    void IFlowDocumentViewer.NextPage()
    {
        OnNextPageCommand();
    }

    void IFlowDocumentViewer.FirstPage()
    {
        OnFirstPageCommand();
    }

    void IFlowDocumentViewer.LastPage()
    {
        OnLastPageCommand();
    }

    void IFlowDocumentViewer.Print()
    {
        OnPrintCommand();
    }

    void IFlowDocumentViewer.CancelPrint()
    {
        OnCancelPrintCommand();
    }

    void IFlowDocumentViewer.ShowFindResult(ITextRange findResult)
    {
        if (findResult.Start is ContentPosition) BringContentPositionIntoView((ContentPosition)findResult.Start);
    }

    bool IFlowDocumentViewer.CanGoToPage(int pageNumber)
    {
        return CanGoToPage(pageNumber);
    }

    void IFlowDocumentViewer.GoToPage(int pageNumber)
    {
        OnGoToPageCommand(pageNumber);
    }

    void IFlowDocumentViewer.SetDocument(FlowDocument document)
    {
        Document = document;
    }

    ContentPosition IFlowDocumentViewer.ContentPosition
    {
        get => ContentPosition;
        set
        {
            if (value != null && Document != null)
                // This need be called because the UI may not be ready when Contentposition is set.
                Dispatcher.BeginInvoke(DispatcherPriority.Input,
                    new DispatcherOperationCallback(BringContentPositionIntoView), value);
        }
    }

    ITextSelection IFlowDocumentViewer.TextSelection
    {
        get => Selection;
        set
        {
            if (value != null && Document != null)
                // This need be called because the UI may not be ready when Contentposition is set.
                Dispatcher.BeginInvoke(DispatcherPriority.Input, new DispatcherOperationCallback(SetTextSelection),
                    value);
        }
    }

    bool IFlowDocumentViewer.CanGoToPreviousPage => CanGoToPreviousPage;

    bool IFlowDocumentViewer.CanGoToNextPage => CanGoToNextPage;

    int IFlowDocumentViewer.PageNumber => MasterPageNumber;

    int IFlowDocumentViewer.PageCount => PageCount;

    event EventHandler IFlowDocumentViewer.PageNumberChanged
    {
        add => _pageNumberChanged += value;
        remove => _pageNumberChanged -= value;
    }

    event EventHandler IFlowDocumentViewer.PageCountChanged
    {
        add => _pageCountChanged += value;
        remove => _pageCountChanged -= value;
    }

    event EventHandler IFlowDocumentViewer.PrintStarted
    {
        add => _printStarted += value;
        remove => _printStarted -= value;
    }

    event EventHandler IFlowDocumentViewer.PrintCompleted
    {
        add => _printCompleted += value;
        remove => _printCompleted -= value;
    }


    protected override void OnPrintCompleted()
    {
        base.OnPrintCompleted();

        if (_printCompleted != null) _printCompleted(this, EventArgs.Empty);
    }

    protected override void OnPrintCommand()
    {
        base.OnPrintCommand();

        if (_printStarted != null && IsPrinting) _printStarted(this, EventArgs.Empty);
    }

    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        // Reader control depends on the actual value of PageCount, PageNumber
        // CanGoToPreviousPage and CanGoToNextPage. So when values of those 
        // properties are changing, schedule async update of the viewer.
        if (e.Property == PageCountProperty || e.Property == MasterPageNumberProperty ||
            e.Property == CanGoToPreviousPageProperty || e.Property == CanGoToNextPageProperty)
        {
            // If there is already pending update request, do nothng. Otherwise schedule a dispatcher task.
            if (!_raisePageNumberChanged && !_raisePageCountChanged)
                Dispatcher.BeginInvoke(DispatcherPriority.Input,
                    new DispatcherOperationCallback(RaisePropertyChangedAsync), null);
            // Treat CanGoToPage properties as PageNumber. Becasuse PageNumber change affects 
            // those properties, the reader control will update them.
            if (e.Property == PageCountProperty)
            {
                _raisePageCountChanged = true;
                CoerceValue(CanGoToNextPageProperty);
            }
            else if (e.Property == MasterPageNumberProperty)
            {
                _raisePageNumberChanged = true;
                CoerceValue(CanGoToNextPageProperty);
            }
            else
            {
                _raisePageNumberChanged = true;
            }
        }
    }


    private object SetTextSelection(object arg)
    {
        if (arg is ITextSelection newTextSelection && Document is FlowDocument flowDocument &&
            newTextSelection.AnchorPosition != null &&
            newTextSelection.AnchorPosition.TextContainer == flowDocument.StructuralCache.TextContainer)
        {
            var textSelection = flowDocument.StructuralCache.TextContainer.TextSelection;
            if (textSelection != null)
            {
                textSelection.SetCaretToPosition(newTextSelection.AnchorPosition,
                    newTextSelection.MovingPosition.LogicalDirection, true, true);
                textSelection.ExtendToPosition(newTextSelection.MovingPosition);
            }
        }

        return null;
    }

    private object RaisePropertyChangedAsync(object arg)
    {
        // PageCount and PageNumber are dependent on associated DP values.
        // Hence need to raise changed events when those DPs are changing.
        if (_raisePageCountChanged)
        {
            if (_pageCountChanged != null) _pageCountChanged(this, EventArgs.Empty);
            _raisePageCountChanged = false;
        }

        if (_raisePageNumberChanged)
        {
            if (_pageNumberChanged != null) _pageNumberChanged(this, EventArgs.Empty);
            _raisePageNumberChanged = false;
        }

        return null;
    }
}

internal class ReaderTwoPageViewer : ReaderPageViewer
{
    static ReaderTwoPageViewer()
    {
        CanGoToNextPagePropertyKey.OverrideMetadata(typeof(ReaderTwoPageViewer),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox, null, CoerceCanGoToNextPage));
    }


    protected override void OnPreviousPageCommand()
    {
        GoToPage(Math.Max(1, MasterPageNumber - 2));
    }

    protected override void OnNextPageCommand()
    {
        GoToPage(Math.Min(PageCount, MasterPageNumber + 2));
    }

    protected override void OnLastPageCommand()
    {
        // Always navigate to odd PageNumber
        GoToPage(PageCount);
    }

    protected override void OnGoToPageCommand(int pageNumber)
    {
        // Go to only odd page numbers. 
        base.OnGoToPageCommand((pageNumber - 1) / 2 * 2 + 1);
    }

    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        if (e.Property == MasterPageNumberProperty)
        {
            // Only odd page numbers are allowed. 
            var pageNumber = (int)e.NewValue;
            pageNumber = (pageNumber - 1) / 2 * 2 + 1;
            if (pageNumber != (int)e.NewValue) GoToPage(pageNumber);
        }
    }

    private static object CoerceCanGoToNextPage(DependencyObject d, object value)
    {
        Invariant.Assert(d is not null and ReaderTwoPageViewer);

        var viewer = (ReaderTwoPageViewer)d;
        return viewer.MasterPageNumber < viewer.PageCount - 1;
    }
}