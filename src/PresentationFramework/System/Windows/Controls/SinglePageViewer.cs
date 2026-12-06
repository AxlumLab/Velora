// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: FlowDocumentPageViewer provides a simple user experience for viewing
//              one page of content at a time. The experience is optimized for
//              FlowDocument scenarios, however any IDocumentPaginatorSource
//              can be viewed using this control.
//

using System.Collections.ObjectModel;
using System.Printing;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Documents.Serialization;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Xps;
using MS.Internal;
using MS.Internal.AppModel;
using MS.Internal.Commands;
using MS.Internal.Documents;
using MS.Internal.KnownBoxes;
// ReadOnlyCollection<T>
// AutomationPeer
// IDocumentPaginatorSouce, ...
// WritingCompletedEventArgs
// UICommand
// VisualTreeHelper
// DocumentViewerBase, DocumentPageView
// Invariant, DoubleUtil
// CommandHelpers
// FindToolBar
// BooleanBoxes

// IJournalState

namespace System.Windows.Controls;

[TemplatePart(Name = "PART_FindToolBarHost", Type = typeof(Decorator))]
public class FlowDocumentPageViewer : DocumentViewerBase, IJournalState
{
    private const string _findToolBarHostTemplateName = "PART_FindToolBarHost"; //Name for the Find Toolbar host.


    public static readonly DependencyProperty ZoomProperty =
        DependencyProperty.Register(
            "Zoom",
            typeof(double),
            typeof(FlowDocumentPageViewer),
            new FrameworkPropertyMetadata(
                100d,
                ZoomChanged,
                CoerceZoom),
            ZoomValidateValue);

    public static readonly DependencyProperty MaxZoomProperty =
        DependencyProperty.Register(
            "MaxZoom",
            typeof(double),
            typeof(FlowDocumentPageViewer),
            new FrameworkPropertyMetadata(
                200d,
                MaxZoomChanged,
                CoerceMaxZoom),
            ZoomValidateValue);

    public static readonly DependencyProperty MinZoomProperty =
        DependencyProperty.Register(
            "MinZoom",
            typeof(double),
            typeof(FlowDocumentPageViewer),
            new FrameworkPropertyMetadata(
                80d,
                MinZoomChanged),
            ZoomValidateValue);

    public static readonly DependencyProperty ZoomIncrementProperty =
        DependencyProperty.Register(
            "ZoomIncrement",
            typeof(double),
            typeof(FlowDocumentPageViewer),
            new FrameworkPropertyMetadata(10d),
            ZoomValidateValue);

    protected static readonly DependencyPropertyKey CanIncreaseZoomPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "CanIncreaseZoom",
            typeof(bool),
            typeof(FlowDocumentPageViewer),
            new FrameworkPropertyMetadata(true));

    public static readonly DependencyProperty CanIncreaseZoomProperty = CanIncreaseZoomPropertyKey.DependencyProperty;

    protected static readonly DependencyPropertyKey CanDecreaseZoomPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "CanDecreaseZoom",
            typeof(bool),
            typeof(FlowDocumentPageViewer),
            new FrameworkPropertyMetadata(true));

    public static readonly DependencyProperty CanDecreaseZoomProperty =
        CanDecreaseZoomPropertyKey.DependencyProperty;

    public static readonly DependencyProperty SelectionBrushProperty =
        TextBoxBase.SelectionBrushProperty.AddOwner(typeof(FlowDocumentPageViewer));

    public static readonly DependencyProperty SelectionOpacityProperty =
        TextBoxBase.SelectionOpacityProperty.AddOwner(typeof(FlowDocumentPageViewer));


    public static readonly DependencyProperty IsSelectionActiveProperty =
        TextBoxBase.IsSelectionActiveProperty.AddOwner(typeof(FlowDocumentPageViewer));

    public static readonly DependencyProperty IsInactiveSelectionHighlightEnabledProperty =
        TextBoxBase.IsInactiveSelectionHighlightEnabledProperty.AddOwner(typeof(FlowDocumentPageViewer));

    private static readonly DependencyObjectType _dType;

    // due to lifetime issues.
    private readonly object _bringContentPositionIntoViewToken = new(); // Bring content position into view user state


    private Decorator _findToolBarHost; // Host for FindToolbar

    private IDocumentPaginatorSource
        _oldDocument; // IDocumentPaginatorSource representing Document. Cached separately from DocumentViewerBase

    private FlowDocumentPrintingState _printingState; // Printing state


    static FlowDocumentPageViewer()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(FlowDocumentPageViewer),
            new FrameworkPropertyMetadata(new ComponentResourceKey(typeof(PresentationUIStyleResources),
                "PUIFlowDocumentPageViewer")));

        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(FlowDocumentPageViewer));

        TextBoxBase.SelectionBrushProperty.OverrideMetadata(typeof(FlowDocumentPageViewer),
            new FrameworkPropertyMetadata(UpdateCaretElement));
        TextBoxBase.SelectionOpacityProperty.OverrideMetadata(typeof(FlowDocumentPageViewer),
            new FrameworkPropertyMetadata(TextBoxBase.AdornerSelectionOpacityDefaultValue, UpdateCaretElement));

        // Create our CommandBindings
        CreateCommandBindings();

        EventManager.RegisterClassHandler(typeof(FlowDocumentPageViewer), Keyboard.KeyDownEvent,
            new KeyEventHandler(KeyDownHandler), true);
    }

    public FlowDocumentPageViewer()
    {
        LayoutUpdated += HandleLayoutUpdated;
    }


    public TextSelection Selection
    {
        get
        {
            ITextSelection textSelection = null;
            if (Document is FlowDocument flowDocument)
                textSelection = flowDocument.StructuralCache.TextContainer.TextSelection;
            return textSelection as TextSelection;
        }
    }

    public double Zoom
    {
        get => (double)GetValue(ZoomProperty);
        set => SetValue(ZoomProperty, value);
    }

    public double MaxZoom
    {
        get => (double)GetValue(MaxZoomProperty);
        set => SetValue(MaxZoomProperty, value);
    }

    public double MinZoom
    {
        get => (double)GetValue(MinZoomProperty);
        set => SetValue(MinZoomProperty, value);
    }

    public double ZoomIncrement
    {
        get => (double)GetValue(ZoomIncrementProperty);
        set => SetValue(ZoomIncrementProperty, value);
    }

    public virtual bool CanIncreaseZoom => (bool)GetValue(CanIncreaseZoomProperty);

    public virtual bool CanDecreaseZoom => (bool)GetValue(CanDecreaseZoomProperty);

    public Brush SelectionBrush
    {
        get => (Brush)GetValue(SelectionBrushProperty);
        set => SetValue(SelectionBrushProperty, value);
    }

    public double SelectionOpacity
    {
        get => (double)GetValue(SelectionOpacityProperty);
        set => SetValue(SelectionOpacityProperty, value);
    }

    public bool IsSelectionActive => (bool)GetValue(IsSelectionActiveProperty);

    public bool IsInactiveSelectionHighlightEnabled
    {
        get => (bool)GetValue(IsInactiveSelectionHighlightEnabledProperty);
        set => SetValue(IsInactiveSelectionHighlightEnabledProperty, value);
    }


    internal ContentPosition ContentPosition { get; private set; }

    internal bool CanShowFindToolBar => _findToolBarHost != null && Document != null && TextEditor != null;

    internal bool IsPrinting => _printingState != null;


    private FindToolBar FindToolBar => _findToolBarHost != null ? _findToolBarHost.Child as FindToolBar : null;


    internal override DependencyObjectType DTypeThemeStyleKey => _dType;

    CustomJournalStateInternal IJournalState.GetJournalState(JournalReason journalReason)
    {
        var cp = -1;
        var cpDirection = LogicalDirection.Forward;
        if (ContentPosition is TextPointer contentPosition)
        {
            cp = contentPosition.Offset;
            cpDirection = contentPosition.LogicalDirection;
        }

        return new JournalState(cp, cpDirection, Zoom);
    }

    void IJournalState.RestoreJournalState(CustomJournalStateInternal state)
    {
        var viewerState = state as JournalState;
        if (state != null)
        {
            SetCurrentValueInternal(ZoomProperty, viewerState.Zoom);
            if (viewerState.ContentPosition != -1)
                if (Document is FlowDocument document)
                {
                    var textContainer = document.StructuralCache.TextContainer;
                    if (viewerState.ContentPosition <= textContainer.SymbolCount)
                    {
                        var contentPosition = textContainer.CreatePointerAtOffset(viewerState.ContentPosition,
                            viewerState.ContentPositionDirection);
                        // This need be called because the UI may not be ready when Contentposition is set.
                        Dispatcher.BeginInvoke(DispatcherPriority.Input,
                            new DispatcherOperationCallback(BringContentPositionIntoView), contentPosition);
                    }
                }
        }
    }


    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // Initialize FindTooBar host.
        // If old FindToolBar is enabled, disable it first to ensure appropriate cleanup.
        if (FindToolBar != null) ToggleFindToolBar(false);
        _findToolBarHost = GetTemplateChild(_findToolBarHostTemplateName) as Decorator;
    }

    public void IncreaseZoom()
    {
        OnIncreaseZoomCommand();
    }

    public void DecreaseZoom()
    {
        OnDecreaseZoomCommand();
    }

    public void Find()
    {
        OnFindCommand();
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new FlowDocumentPageViewerAutomationPeer(this);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        // Esc -- Close FindToolBar
        if (e.Key == Key.Escape)
            if (FindToolBar != null)
            {
                ToggleFindToolBar(false);
                e.Handled = true;
            }

        // F3 -- Invoke Find
        if (e.Key == Key.F3)
            if (CanShowFindToolBar)
            {
                if (FindToolBar != null)
                {
                    // If the Shift key is also pressed, then search up.
                    FindToolBar.SearchUp = (e.KeyboardDevice.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift;
                    OnFindInvoked(this, EventArgs.Empty);
                }
                else
                {
                    // Make the FindToolbar visible
                    ToggleFindToolBar(true);
                }

                e.Handled = true;
            }

        // If not handled, do default handling.
        if (!e.Handled) base.OnKeyDown(e);
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        // [Mouse Wheel + Control] - zooming
        // [Mouse Wheel] - page navigation
        if (e.Delta != 0)
        {
            if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                if (e.Delta > 0)
                    IncreaseZoom();
                else
                    DecreaseZoom();
            }
            else
            {
                if (e.Delta > 0)
                    PreviousPage();
                else
                    NextPage();
            }

            e.Handled = false;
        }

        // If not handled, do default handling.
        if (!e.Handled) base.OnMouseWheel(e);
    }

    protected override void OnContextMenuOpening(ContextMenuEventArgs e)
    {
        base.OnContextMenuOpening(e);
        DocumentViewerHelper.OnContextMenuOpening(Document as FlowDocument, this, e);
    }

    protected override void OnPageViewsChanged()
    {
        // Change of DocumentPageView collection resets current ContentPosition.
        // This position is updated when layout process is done.
        ContentPosition = null;

        // Apply zoom value to new DocumentPageViews
        ApplyZoom();

        base.OnPageViewsChanged();
    }

    protected override void OnDocumentChanged()
    {
        // Document change resets current ContentPosition.
        ContentPosition = null;

        // _oldDocument is cached from previous document changed notification.
        if (_oldDocument != null)
        {
            var dynamicDocumentPaginator = _oldDocument.DocumentPaginator as DynamicDocumentPaginator;
            dynamicDocumentPaginator?.GetPageNumberCompleted -= HandleGetPageNumberCompleted;

            var flowDocumentPaginator = _oldDocument.DocumentPaginator as FlowDocumentPaginator;
            flowDocumentPaginator?.BreakRecordTableInvalidated -= HandleAllBreakRecordsInvalidated;
        }

        base.OnDocumentChanged();
        _oldDocument = Document;

        // Validate the new document type
        if (Document is not null and not FlowDocument)
        {
            // Undo new document assignment.
            Document = null;
            // Throw exception.
            throw new NotSupportedException(SR.FlowDocumentPageViewerOnlySupportsFlowDocument);
        }

        if (Document != null)
        {
            var dynamicDocumentPaginator = Document.DocumentPaginator as DynamicDocumentPaginator;
            dynamicDocumentPaginator?.GetPageNumberCompleted += HandleGetPageNumberCompleted;

            var flowDocumentPaginator = Document.DocumentPaginator as FlowDocumentPaginator;
            flowDocumentPaginator?.BreakRecordTableInvalidated += HandleAllBreakRecordsInvalidated;
        }

        // Update the toolbar with our current document state.
        if (!CanShowFindToolBar)
            // Disable FindToolBar, if the content does not support it.
            if (FindToolBar != null)
                ToggleFindToolBar(false);

        // Go to the first page of new content.
        OnGoToPageCommand(1);
    }

    protected virtual void OnPrintCompleted()
    {
        ClearPrintingState();
    }

    protected override void OnPreviousPageCommand()
    {
        if (CanGoToPreviousPage)
        {
            // Page navigation resets current ContentPosition.
            // This position is updated when layout process is done.
            ContentPosition = null;

            base.OnPreviousPageCommand();
        }
    }

    protected override void OnNextPageCommand()
    {
        if (CanGoToNextPage)
        {
            // Page navigation resets current ContentPosition.
            // This position is updated when layout process is done.
            ContentPosition = null;

            base.OnNextPageCommand();
        }
    }

    protected override void OnFirstPageCommand()
    {
        if (CanGoToPreviousPage)
        {
            // Page navigation resets current ContentPosition.
            // This position is updated when layout process is done.
            ContentPosition = null;

            base.OnFirstPageCommand();
        }
    }

    protected override void OnLastPageCommand()
    {
        if (CanGoToNextPage)
        {
            // Page navigation resets current ContentPosition.
            // This position is updated when layout process is done.
            ContentPosition = null;

            base.OnLastPageCommand();
        }
    }

    protected override void OnGoToPageCommand(int pageNumber)
    {
        if (CanGoToPage(pageNumber) && MasterPageNumber != pageNumber)
        {
            // Page navigation resets current ContentPosition.
            // This position is updated when layout process is done.
            ContentPosition = null;

            base.OnGoToPageCommand(pageNumber);
        }
    }

    protected virtual void OnFindCommand()
    {
        if (CanShowFindToolBar)
            // Toggle on the FindToolBar between visible and hidden state.
            ToggleFindToolBar(FindToolBar == null);
    }

    protected override void OnPrintCommand()
    {
#if !DONOTREFPRINTINGASMMETA
        XpsDocumentWriter docWriter;
        PrintDocumentImageableArea ia = null;
        FlowDocumentPaginator paginator;
        Thickness pagePadding;

        // Only one printing job is allowed.
        if (_printingState != null) return;

        // If the document is FlowDocument, do custom printing. Otherwise go through default path.
        if (Document is FlowDocument document)
        {
            // Show print dialog.
            docWriter = PrintQueue.CreateXpsDocumentWriter(ref ia);
            if (docWriter != null && ia != null)
            {
                // Store the current state of the document in the PrintingState
                paginator = ((IDocumentPaginatorSource)document).DocumentPaginator as FlowDocumentPaginator;
                _printingState = new FlowDocumentPrintingState
                {
                    XpsDocumentWriter = docWriter,
                    PageSize = paginator.PageSize,
                    PagePadding = document.PagePadding,
                    IsSelectionEnabled = IsSelectionEnabled
                };

                // Since _printingState value is used to determine CanExecute state, we must invalidate that state.
                CommandManager.InvalidateRequerySuggested();

                // Register for XpsDocumentWriter events.
                docWriter.WritingCompleted += HandlePrintCompleted;
                docWriter.WritingCancelled += HandlePrintCancelled;

                // Add PreviewCanExecute handler to have a chance to disable UI Commands during printing.
                CommandManager.AddPreviewCanExecuteHandler(this, PreviewCanExecuteRoutedEventHandler);

                // Suspend layout on DocumentPageViews.
                var pageViews = PageViews;
                for (var index = 0; index < pageViews.Count; index++) pageViews[index].SuspendLayout();

                // Disable TextSelection, if currently enabled.
                if (IsSelectionEnabled) IsSelectionEnabled = false;

                // Change the PageSize and PagePadding for the document to match the CanvasSize for the printer device.
                paginator.PageSize = new Size(ia.MediaSizeWidth, ia.MediaSizeHeight);
                pagePadding = document.ComputePageMargin();
                document.PagePadding = new Thickness(
                    Math.Max(ia.OriginWidth, pagePadding.Left),
                    Math.Max(ia.OriginHeight, pagePadding.Top),
                    Math.Max(ia.MediaSizeWidth - (ia.OriginWidth + ia.ExtentWidth), pagePadding.Right),
                    Math.Max(ia.MediaSizeHeight - (ia.OriginHeight + ia.ExtentHeight), pagePadding.Bottom));

                // Send DocumentPaginator to the printer.
                docWriter.WriteAsync(paginator);
            }
        }
        else
        {
            base.OnPrintCommand();
        }
#endif // DONOTREFPRINTINGASMMETA
    }

    protected override void OnCancelPrintCommand()
    {
#if !DONOTREFPRINTINGASMMETA
        if (_printingState != null)
            _printingState.XpsDocumentWriter.CancelAsync();
        else
            base.OnCancelPrintCommand();
#endif // DONOTREFPRINTINGASMMETA
    }

    protected virtual void OnIncreaseZoomCommand()
    {
        // If can zoom in, increase zoom by the zoom increment value.
        if (CanIncreaseZoom) SetCurrentValueInternal(ZoomProperty, Math.Min(Zoom + ZoomIncrement, MaxZoom));
    }

    protected virtual void OnDecreaseZoomCommand()
    {
        // If can zoom out, decrease zoom by the zoom increment value.
        if (CanDecreaseZoom) SetCurrentValueInternal(ZoomProperty, Math.Max(Zoom - ZoomIncrement, MinZoom));
    }


    internal override bool BuildRouteCore(EventRoute route, RoutedEventArgs args)
    {
        // If FlowDocumentPageViewer is used as embedded viewer (in FlowDocumentReader),
        // it is not part of logical tree, so default logic in FE to re-add logical
        // tree from branched node does not work here.
        // But before FlowDocumentPageViewer is added to the event route, logical
        // ancestors up to Document need to be added to the route. Otherwise
        // content will not have a chance to react to events first.
        // This breaks navigation cursor management logic, because TextEditor attached
        // to FlowDocumentPageViewer handles those events first.
        if (Document is DependencyObject document && LogicalTreeHelper.GetParent(document) != this)
            if (route.PeekBranchNode() is DependencyObject branchNode &&
                DocumentViewerHelper.IsLogicalDescendent(branchNode, document))
                // Add intermediate ContentElements to the route.
                AddIntermediateElementsToRoute(
                    LogicalTreeHelper.GetParent(document), route, args, LogicalTreeHelper.GetParent(branchNode));

        return base.BuildRouteCore(route, args);
    }

    internal override bool InvalidateAutomationAncestorsCore(Stack<DependencyObject> branchNodeStack,
        out bool continuePastCoreTree)
    {
        var continueInvalidation = true;

        if (Document is DependencyObject document && LogicalTreeHelper.GetParent(document) != this)
        {
            var branchNode = branchNodeStack.Count > 0 ? branchNodeStack.Peek() : null;
            if (branchNode != null && DocumentViewerHelper.IsLogicalDescendent(branchNode, document))
                continueInvalidation = InvalidateAutomationIntermediateElements(LogicalTreeHelper.GetParent(document),
                    LogicalTreeHelper.GetParent(branchNode));
        }

        continueInvalidation &= base.InvalidateAutomationAncestorsCore(branchNodeStack, out continuePastCoreTree);

        return continueInvalidation;
    }

    internal bool BringPointIntoView(Point point)
    {
        int index;
        Rect[] pageRects;
        Rect pageRect;
        var pageViews = PageViews;
        var bringIntoViewPending = false;

        if (pageViews.Count > 0)
        {
            // Calculate rectangles for all pages.
            pageRects = new Rect[pageViews.Count];
            for (index = 0; index < pageViews.Count; index++)
            {
                pageRect = new Rect(pageViews[index].RenderSize);
                pageRect = pageViews[index].TransformToAncestor(this).TransformBounds(pageRect);
                pageRects[index] = pageRect;
            }

            // Try to find exact hit
            for (index = 0; index < pageRects.Length; index++)
                if (pageRects[index].Contains(point))
                    break;

            if (index >= pageRects.Length)
            {
                // Union all rects.
                pageRect = pageRects[0];
                for (index = 1; index < pageRects.Length; index++) pageRect.Union(pageRects[index]);
                //
                if (DoubleUtil.LessThan(point.X, pageRect.Left))
                {
                    if (CanGoToPreviousPage)
                    {
                        OnPreviousPageCommand();
                        bringIntoViewPending = true;
                    }
                }
                else if (DoubleUtil.GreaterThan(point.X, pageRect.Right))
                {
                    if (CanGoToNextPage)
                    {
                        OnNextPageCommand();
                        bringIntoViewPending = true;
                    }
                }
                else if (DoubleUtil.LessThan(point.Y, pageRect.Top))
                {
                    if (CanGoToPreviousPage)
                    {
                        OnPreviousPageCommand();
                        bringIntoViewPending = true;
                    }
                }
                else if (DoubleUtil.GreaterThan(point.Y, pageRect.Bottom))
                {
                    if (CanGoToNextPage)
                    {
                        OnNextPageCommand();
                        bringIntoViewPending = true;
                    }
                }
            }
        }

        return bringIntoViewPending;
    }

    internal object BringContentPositionIntoView(object arg)
    {
        PrivateBringContentPositionIntoView(arg, false);

        return null;
    }


    private void HandleLayoutUpdated(object sender, EventArgs e)
    {
        DocumentPageView masterPageView;
        DynamicDocumentPaginator documentPaginator;

        // Ignore LayoutUpdated during printing.
        if (Document != null && _printingState == null)
        {
            documentPaginator = Document.DocumentPaginator as DynamicDocumentPaginator;
            if (documentPaginator != null)
            {
                // Update ContentPosition, if not cached.
                if (ContentPosition == null)
                {
                    masterPageView = GetMasterPageView();
                    if (masterPageView != null && masterPageView.DocumentPage != null)
                        ContentPosition = documentPaginator.GetPagePosition(masterPageView.DocumentPage);
                    if (ContentPosition == ContentPosition.Missing) ContentPosition = null;
                }
                // Otherwise bring this position into view.
                else
                {
                    PrivateBringContentPositionIntoView(ContentPosition, true);
                }
            }
        }
    }

    private void HandleGetPageNumberCompleted(object sender, GetPageNumberCompletedEventArgs e)
    {
        if (Document != null && sender == Document.DocumentPaginator && e != null)
            if (!e.Cancelled && e.Error == null && e.UserState == _bringContentPositionIntoViewToken)
            {
                var newMasterPageNumber = e.PageNumber + 1;

                OnGoToPageCommand(newMasterPageNumber);
            }
    }

    private void HandleAllBreakRecordsInvalidated(object sender, EventArgs e)
    {
        var pageViews = PageViews;
        for (var index = 0; index < pageViews.Count; index++) pageViews[index].DuplicateVisual();
    }

    private bool IsValidContentPositionForDocument(IDocumentPaginatorSource document, ContentPosition contentPosition)
    {
        if (document is FlowDocument flowDocument && contentPosition is TextPointer textPointer)
            return flowDocument.ContentStart.TextContainer == textPointer.TextContainer;

        return true;
    }

    private void PrivateBringContentPositionIntoView(object arg, bool isAsyncRequest)
    {
        if (arg is ContentPosition contentPosition && Document != null)
            if (Document.DocumentPaginator is DynamicDocumentPaginator documentPaginator &&
                IsValidContentPositionForDocument(Document, contentPosition))
            {
                documentPaginator.CancelAsync(_bringContentPositionIntoViewToken);

                if (isAsyncRequest)
                {
                    documentPaginator.GetPageNumberAsync(contentPosition, _bringContentPositionIntoViewToken);
                }
                else
                {
                    var newMasterPageNumber = documentPaginator.GetPageNumber(contentPosition) + 1;

                    OnGoToPageCommand(newMasterPageNumber);
                }

                ContentPosition = contentPosition;
            }
    }

    private void HandlePrintCompleted(object sender, WritingCompletedEventArgs e)
    {
        OnPrintCompleted();
    }

    private void HandlePrintCancelled(object sender, WritingCancelledEventArgs e)
    {
        ClearPrintingState();
    }

    private void ClearPrintingState()
    {
#if !DONOTREFPRINTINGASMMETA
        if (_printingState != null)
        {
            // Resume layout on DocumentPageViews.
            var pageViews = PageViews;
            for (var index = 0; index < pageViews.Count; index++) pageViews[index].ResumeLayout();

            // Enable TextSelection, if it was previously enabled.
            if (_printingState.IsSelectionEnabled) IsSelectionEnabled = true;

            // Remove PreviewCanExecute handler (added when Print command was executed).
            CommandManager.RemovePreviewCanExecuteHandler(this, PreviewCanExecuteRoutedEventHandler);

            // Unregister for XpsDocumentWriter events.
            _printingState.XpsDocumentWriter.WritingCompleted -= HandlePrintCompleted;
            _printingState.XpsDocumentWriter.WritingCancelled -= HandlePrintCancelled;

            // Restore old page metrics on FlowDocument.
            ((FlowDocument)Document).PagePadding = _printingState.PagePadding;
            Document.DocumentPaginator.PageSize = _printingState.PageSize;

            _printingState = null;
            // Since _documentWriter value is used to determine CanExecute state, we must invalidate that state.
            CommandManager.InvalidateRequerySuggested();
        }
#endif // DONOTREFPRINTINGASMMETA
    }

    private void ApplyZoom()
    {
        int index;
        ReadOnlyCollection<DocumentPageView> pageViews;

        // Apply zoom value to all DocumentPageViews.
        pageViews = PageViews;
        for (index = 0; index < pageViews.Count; index++) pageViews[index].SetPageZoom(Zoom / 100.0);
    }

    private void ToggleFindToolBar(bool enable)
    {
        Invariant.Assert(enable == (FindToolBar == null));
        DocumentViewerHelper.ToggleFindToolBar(_findToolBarHost, OnFindInvoked, enable);
    }

    private void OnFindInvoked(object sender, EventArgs e)
    {
        ITextRange findResult;
        int newMasterPageNumber;
        var findToolBar = FindToolBar;

        if (findToolBar != null && TextEditor != null)
        {
            // In order to show current text selection TextEditor requires Focus to be set on the UIScope.
            // If there embedded controls, it may happen that embedded control currently has focus and find
            // was invoked through hotkeys. To support this case we manually move focus to the appropriate element.
            Focus();

            findResult = Find(findToolBar);

            // If we found something, bring it into the view. Otherwise alert the user.
            if (findResult != null && !findResult.IsEmpty)
            {
                if (findResult.Start is ContentPosition)
                {
                    // Bring find result into view. Set also _contentPosition to the beginning of the
                    // result, so it is visible during resizing.
                    ContentPosition = (ContentPosition)findResult.Start;
                    newMasterPageNumber =
                        ((DynamicDocumentPaginator)Document.DocumentPaginator).GetPageNumber(ContentPosition) + 1;
                    OnBringIntoView(this, Rect.Empty, newMasterPageNumber);
                }
            }
            else
            {
                DocumentViewerHelper.ShowFindUnsuccessfulMessage(findToolBar);
            }
        }
    }

    private void ZoomChanged(double oldValue, double newValue)
    {
        if (!DoubleUtil.AreClose(oldValue, newValue))
        {
            UpdateCanIncreaseZoom();
            UpdateCanDecreaseZoom();

            // Changes to Zoom may potentially cause content reflowing.
            // In such case Paginator will notify DocumentViewerBase
            // about content changes through PagesChanged event and viewer
            // will invalidate appropriate properties.
            // Hence there is no need to invalidate any properties on
            // DocumentViewerBase right now.
            ApplyZoom();
        }
    }

    private void UpdateCanIncreaseZoom()
    {
        SetValue(CanIncreaseZoomPropertyKey, BooleanBoxes.Box(DoubleUtil.GreaterThan(MaxZoom, Zoom)));
    }

    private void UpdateCanDecreaseZoom()
    {
        SetValue(CanDecreaseZoomPropertyKey, BooleanBoxes.Box(DoubleUtil.LessThan(MinZoom, Zoom)));
    }

    private void MaxZoomChanged(double oldValue, double newValue)
    {
        CoerceValue(ZoomProperty);
        UpdateCanIncreaseZoom();
    }

    private void MinZoomChanged(double oldValue, double newValue)
    {
        CoerceValue(MaxZoomProperty);
        CoerceValue(ZoomProperty);
        UpdateCanIncreaseZoom();
        UpdateCanDecreaseZoom();
    }


    private static void CreateCommandBindings()
    {
        ExecutedRoutedEventHandler executedHandler;
        CanExecuteRoutedEventHandler canExecuteHandler;

        // Create our generic ExecutedRoutedEventHandler.
        executedHandler = ExecutedRoutedEventHandler;
        // Create our generic CanExecuteRoutedEventHandler
        canExecuteHandler = CanExecuteRoutedEventHandler;

        // Command: ApplicationCommands.Find
        CommandHelpers.RegisterCommandHandler(typeof(FlowDocumentPageViewer), ApplicationCommands.Find,
            executedHandler, canExecuteHandler);

        // Command: NavigationCommands.IncreaseZoom
        CommandHelpers.RegisterCommandHandler(typeof(FlowDocumentPageViewer), NavigationCommands.IncreaseZoom,
            executedHandler, canExecuteHandler, new KeyGesture(Key.OemPlus, ModifierKeys.Control));

        // Command: NavigationCommands.DecreaseZoom
        CommandHelpers.RegisterCommandHandler(typeof(FlowDocumentPageViewer), NavigationCommands.DecreaseZoom,
            executedHandler, canExecuteHandler, new KeyGesture(Key.OemMinus, ModifierKeys.Control));

        // Register input bindings
        CommandManager.RegisterClassInputBinding(typeof(FlowDocumentPageViewer),
            new InputBinding(NavigationCommands.PreviousPage, new KeyGesture(Key.Left)));
        CommandManager.RegisterClassInputBinding(typeof(FlowDocumentPageViewer),
            new InputBinding(NavigationCommands.PreviousPage, new KeyGesture(Key.Up)));
        CommandManager.RegisterClassInputBinding(typeof(FlowDocumentPageViewer),
            new InputBinding(NavigationCommands.PreviousPage, new KeyGesture(Key.PageUp)));
        CommandManager.RegisterClassInputBinding(typeof(FlowDocumentPageViewer),
            new InputBinding(NavigationCommands.NextPage, new KeyGesture(Key.Right)));
        CommandManager.RegisterClassInputBinding(typeof(FlowDocumentPageViewer),
            new InputBinding(NavigationCommands.NextPage, new KeyGesture(Key.Down)));
        CommandManager.RegisterClassInputBinding(typeof(FlowDocumentPageViewer),
            new InputBinding(NavigationCommands.NextPage, new KeyGesture(Key.PageDown)));
        CommandManager.RegisterClassInputBinding(typeof(FlowDocumentPageViewer),
            new InputBinding(NavigationCommands.FirstPage, new KeyGesture(Key.Home)));
        CommandManager.RegisterClassInputBinding(typeof(FlowDocumentPageViewer),
            new InputBinding(NavigationCommands.FirstPage, new KeyGesture(Key.Home, ModifierKeys.Control)));
        CommandManager.RegisterClassInputBinding(typeof(FlowDocumentPageViewer),
            new InputBinding(NavigationCommands.LastPage, new KeyGesture(Key.End)));
        CommandManager.RegisterClassInputBinding(typeof(FlowDocumentPageViewer),
            new InputBinding(NavigationCommands.LastPage, new KeyGesture(Key.End, ModifierKeys.Control)));
    }

    private static void CanExecuteRoutedEventHandler(object target, CanExecuteRoutedEventArgs args)
    {
        var fdpv = target as FlowDocumentPageViewer;
        Invariant.Assert(fdpv != null, "Target of QueryEnabledEvent must be FlowDocumentPageViewer.");
        Invariant.Assert(args != null, "args cannot be null.");

        // DocumentViewerBase is capable of execution of the majority of its commands.
        // Special rules:
        // a) Find command is enabled when Document is attached and printing is not in progress.
        if (args.Command == ApplicationCommands.Find)
            args.CanExecute = fdpv.CanShowFindToolBar;
        else
            args.CanExecute = true;
    }

    private static void ExecutedRoutedEventHandler(object target, ExecutedRoutedEventArgs args)
    {
        var fdpv = target as FlowDocumentPageViewer;
        Invariant.Assert(fdpv != null, "Target of ExecuteEvent must be FlowDocumentPageViewer.");
        Invariant.Assert(args != null, "args cannot be null.");

        // Now we execute the method corresponding to the Command that fired this event;
        // each Command has its own protected virtual method that performs the operation
        // corresponding to the Command.
        if (args.Command == NavigationCommands.IncreaseZoom)
            fdpv.OnIncreaseZoomCommand();
        else if (args.Command == NavigationCommands.DecreaseZoom)
            fdpv.OnDecreaseZoomCommand();
        else if (args.Command == ApplicationCommands.Find)
            fdpv.OnFindCommand();
        else
            Invariant.Assert(false, "Command not handled in ExecutedRoutedEventHandler.");
    }

    private void PreviewCanExecuteRoutedEventHandler(object target, CanExecuteRoutedEventArgs args)
    {
        var fdpv = target as FlowDocumentPageViewer;
        Invariant.Assert(fdpv != null, "Target of PreviewCanExecuteRoutedEventHandler must be FlowDocumentPageViewer.");
        Invariant.Assert(args != null, "args cannot be null.");

        // Disable UI commands, if printing is in progress.
        if (fdpv._printingState != null)
            if (args.Command != ApplicationCommands.CancelPrint)
            {
                args.CanExecute = false;
                args.Handled = true;
            }
    }

    private static void KeyDownHandler(object sender, KeyEventArgs e)
    {
        DocumentViewerHelper.KeyDownHelper(e, ((FlowDocumentPageViewer)sender)._findToolBarHost);
    }


    private static object CoerceZoom(DependencyObject d, object value)
    {
        Invariant.Assert(d is not null and FlowDocumentPageViewer);

        double maxZoom, minZoom;
        var v = (FlowDocumentPageViewer)d;
        var zoom = (double)value;

        maxZoom = v.MaxZoom;
        if (DoubleUtil.LessThan(maxZoom, zoom)) return maxZoom;

        minZoom = v.MinZoom;
        if (DoubleUtil.GreaterThan(minZoom, zoom)) return minZoom;

        return value;
    }

    private static object CoerceMaxZoom(DependencyObject d, object value)
    {
        Invariant.Assert(d is not null and FlowDocumentPageViewer);

        var v = (FlowDocumentPageViewer)d;
        var minZoom = v.MinZoom;
        if (DoubleUtil.LessThan((double)value, minZoom)) return minZoom;
        return value;
    }

    private static void ZoomChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        Invariant.Assert(d is not null and FlowDocumentPageViewer);
        ((FlowDocumentPageViewer)d).ZoomChanged((double)e.OldValue, (double)e.NewValue);
    }

    private static void MaxZoomChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        Invariant.Assert(d is not null and FlowDocumentPageViewer);
        ((FlowDocumentPageViewer)d).MaxZoomChanged((double)e.OldValue, (double)e.NewValue);
    }

    private static void MinZoomChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        Invariant.Assert(d is not null and FlowDocumentPageViewer);
        ((FlowDocumentPageViewer)d).MinZoomChanged((double)e.OldValue, (double)e.NewValue);
    }

    private static bool ZoomValidateValue(object o)
    {
        var value = (double)o;
        return !double.IsNaN(value) && !double.IsInfinity(value) && DoubleUtil.GreaterThanZero(value);
    }

    private static void UpdateCaretElement(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var viewer = (FlowDocumentPageViewer)d;

        if (viewer.Selection != null)
        {
            var caretElement = viewer.Selection.CaretElement;
            caretElement?.InvalidateVisual();
        }
    }


    [Serializable]
    private class JournalState : CustomJournalStateInternal
    {
        public int ContentPosition;
        public LogicalDirection ContentPositionDirection;
        public double Zoom;

        public JournalState(int contentPosition, LogicalDirection contentPositionDirection, double zoom)
        {
            ContentPosition = contentPosition;
            ContentPositionDirection = contentPositionDirection;
            Zoom = zoom;
        }
    }
}