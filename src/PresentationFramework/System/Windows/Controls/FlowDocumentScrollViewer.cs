// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;
using System.Collections.ObjectModel;
using System.Printing;
using System.Windows.Annotations;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Documents.Serialization;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Xps;
using MS.Internal;
using MS.Internal.Annotations.Anchoring;
using MS.Internal.AppModel;
using MS.Internal.Commands;
using MS.Internal.Controls;
using MS.Internal.Documents;
using MS.Internal.KnownBoxes;
// IEnumerator
// ReadOnlyCollection<T>
// AnnotationService
// AutomationPeer
// BindingOperations
// IScrollInfo
// FlowDocument
// WritingCompletedEventArgs
// KeyEventArgs
// ScaleTransform, VisualTreeHelper
// IAddChild
// Dispatcher
// Invariant, DoubleUtil
// CommandHelpers
// EmptyEnumerator
// FindToolBar
// BooleanBoxes

// IJournalState

namespace System.Windows.Controls;

[TemplatePart(Name = "PART_ContentHost", Type = typeof(ScrollViewer))]
[TemplatePart(Name = "PART_FindToolBarHost", Type = typeof(Decorator))]
[TemplatePart(Name = "PART_ToolBarHost", Type = typeof(Decorator))]
[ContentProperty("Document")]
public class FlowDocumentScrollViewer : Control, IAddChild, IServiceProvider, IJournalState
{
    private const string _contentHostTemplateName = "PART_ContentHost"; // Name for ContentHost
    private const string _findToolBarHostTemplateName = "PART_FindToolBarHost"; // Name for the Find ToolBar host
    private const string _toolBarHostTemplateName = "PART_ToolBarHost"; // Name for the ToolBar host


    public static readonly DependencyProperty DocumentProperty =
        DependencyProperty.Register(
            "Document",
            typeof(FlowDocument),
            typeof(FlowDocumentScrollViewer),
            new FrameworkPropertyMetadata(
                null,
                DocumentChanged));

    public static readonly DependencyProperty ZoomProperty =
        FlowDocumentPageViewer.ZoomProperty.AddOwner(
            typeof(FlowDocumentScrollViewer),
            new FrameworkPropertyMetadata(
                100d,
                ZoomChanged,
                CoerceZoom));

    public static readonly DependencyProperty MaxZoomProperty =
        FlowDocumentPageViewer.MaxZoomProperty.AddOwner(
            typeof(FlowDocumentScrollViewer),
            new FrameworkPropertyMetadata(
                200d,
                MaxZoomChanged,
                CoerceMaxZoom));

    public static readonly DependencyProperty MinZoomProperty =
        FlowDocumentPageViewer.MinZoomProperty.AddOwner(
            typeof(FlowDocumentScrollViewer),
            new FrameworkPropertyMetadata(
                80d,
                MinZoomChanged));

    public static readonly DependencyProperty ZoomIncrementProperty =
        FlowDocumentPageViewer.ZoomIncrementProperty.AddOwner(
            typeof(FlowDocumentScrollViewer));

    private static readonly DependencyPropertyKey CanIncreaseZoomPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "CanIncreaseZoom",
            typeof(bool),
            typeof(FlowDocumentScrollViewer),
            new FrameworkPropertyMetadata(BooleanBoxes.TrueBox));

    public static readonly DependencyProperty CanIncreaseZoomProperty = CanIncreaseZoomPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey CanDecreaseZoomPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "CanDecreaseZoom",
            typeof(bool),
            typeof(FlowDocumentScrollViewer),
            new FrameworkPropertyMetadata(BooleanBoxes.TrueBox));

    public static readonly DependencyProperty CanDecreaseZoomProperty = CanDecreaseZoomPropertyKey.DependencyProperty;

    public static readonly DependencyProperty IsSelectionEnabledProperty =
        DependencyProperty.Register(
            "IsSelectionEnabled",
            typeof(bool),
            typeof(FlowDocumentScrollViewer),
            new FrameworkPropertyMetadata(
                BooleanBoxes.TrueBox,
                IsSelectionEnabledChanged));

    public static readonly DependencyProperty IsToolBarVisibleProperty =
        DependencyProperty.Register(
            "IsToolBarVisible",
            typeof(bool),
            typeof(FlowDocumentScrollViewer),
            new FrameworkPropertyMetadata(
                BooleanBoxes.FalseBox,
                IsToolBarVisibleChanged));

    public static readonly DependencyProperty HorizontalScrollBarVisibilityProperty =
        ScrollViewer.HorizontalScrollBarVisibilityProperty.AddOwner(
            typeof(FlowDocumentScrollViewer),
            new FrameworkPropertyMetadata(ScrollBarVisibility.Auto));

    public static readonly DependencyProperty VerticalScrollBarVisibilityProperty =
        ScrollViewer.VerticalScrollBarVisibilityProperty.AddOwner(
            typeof(FlowDocumentScrollViewer),
            new FrameworkPropertyMetadata(ScrollBarVisibility.Visible));

    public static readonly DependencyProperty SelectionBrushProperty =
        TextBoxBase.SelectionBrushProperty.AddOwner(typeof(FlowDocumentScrollViewer));

    public static readonly DependencyProperty SelectionOpacityProperty =
        TextBoxBase.SelectionOpacityProperty.AddOwner(typeof(FlowDocumentScrollViewer));

    public static readonly DependencyProperty IsSelectionActiveProperty =
        TextBoxBase.IsSelectionActiveProperty.AddOwner(typeof(FlowDocumentScrollViewer));

    public static readonly DependencyProperty IsInactiveSelectionHighlightEnabledProperty =
        TextBoxBase.IsInactiveSelectionHighlightEnabledProperty.AddOwner(typeof(FlowDocumentScrollViewer));

    private static readonly bool IsEditingEnabled = false; // A flag enabling text editing within the viewer

    // accessible only through reflection.
    private static RoutedUICommand _commandLineDown; // Private LineDown command
    private static RoutedUICommand _commandLineUp; // Private LineUp command
    private static RoutedUICommand _commandLineLeft; // Private LineLeft command
    private static RoutedUICommand _commandLineRight; // Private LineRight command

    private static readonly DependencyObjectType _dType;
    private bool _documentAsLogicalChild; // Is Document part of logical tree
    private Decorator _findToolBarHost; // Host for FindToolBar
    private FlowDocumentPrintingState _printingState; // Printing state


    private TextEditor _textEditor; // Text editor (enables text selection)
    private Decorator _toolBarHost; // Host for ToolBar


    static FlowDocumentScrollViewer()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(FlowDocumentScrollViewer),
            new FrameworkPropertyMetadata(new ComponentResourceKey(typeof(PresentationUIStyleResources),
                "PUIFlowDocumentScrollViewer")));

        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(FlowDocumentScrollViewer));

        TextBoxBase.SelectionBrushProperty.OverrideMetadata(typeof(FlowDocumentScrollViewer),
            new FrameworkPropertyMetadata(UpdateCaretElement));
        TextBoxBase.SelectionOpacityProperty.OverrideMetadata(typeof(FlowDocumentScrollViewer),
            new FrameworkPropertyMetadata(TextBoxBase.AdornerSelectionOpacityDefaultValue, UpdateCaretElement));

        CreateCommandBindings();

        EventManager.RegisterClassHandler(typeof(FlowDocumentScrollViewer), RequestBringIntoViewEvent,
            new RequestBringIntoViewEventHandler(HandleRequestBringIntoView));
        EventManager.RegisterClassHandler(typeof(FlowDocumentScrollViewer), Keyboard.KeyDownEvent,
            new KeyEventHandler(KeyDownHandler), true);
    }

    public FlowDocumentScrollViewer()
    {
        // Set data ID which will be used to identify annotations on content in this viewer
        AnnotationService.SetDataId(this, "FlowDocument");
    }


    public FlowDocument Document
    {
        get => (FlowDocument)GetValue(DocumentProperty);
        set => SetValue(DocumentProperty, value);
    }

    public TextSelection Selection
    {
        get
        {
            ITextSelection textSelection = null;
            var flowDocument = Document;
            if (flowDocument != null) textSelection = flowDocument.StructuralCache.TextContainer.TextSelection;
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

    public bool CanIncreaseZoom => (bool)GetValue(CanIncreaseZoomProperty);

    public bool CanDecreaseZoom => (bool)GetValue(CanDecreaseZoomProperty);

    public bool IsSelectionEnabled
    {
        get => (bool)GetValue(IsSelectionEnabledProperty);
        set => SetValue(IsSelectionEnabledProperty, value);
    }

    public bool IsToolBarVisible
    {
        get => (bool)GetValue(IsToolBarVisibleProperty);
        set => SetValue(IsToolBarVisibleProperty, value);
    }

    public ScrollBarVisibility HorizontalScrollBarVisibility
    {
        get => (ScrollBarVisibility)GetValue(HorizontalScrollBarVisibilityProperty);
        set => SetValue(HorizontalScrollBarVisibilityProperty, value);
    }

    public ScrollBarVisibility VerticalScrollBarVisibility
    {
        get => (ScrollBarVisibility)GetValue(VerticalScrollBarVisibilityProperty);
        set => SetValue(VerticalScrollBarVisibilityProperty, value);
    }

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


    protected internal override IEnumerator LogicalChildren
    {
        get
        {
            if (HasLogicalChildren && Document != null) return new SingleChildEnumerator(Document);
            return EmptyEnumerator.Instance;
        }
    }


    internal ScrollViewer ScrollViewer { get; private set; }

    internal bool CanShowFindToolBar => _findToolBarHost != null && Document != null && _textEditor != null;

    internal bool IsPrinting => _printingState != null;

    internal TextPointer ContentPosition
    {
        get
        {
            TextPointer contentPosition = null;
            var textView = GetTextView();
            if (textView != null && textView.IsValid && textView.RenderScope is IScrollInfo)
                contentPosition = textView.GetTextPositionFromPoint(new Point(), true) as TextPointer;
            return contentPosition;
        }
    }


    private FindToolBar FindToolBar => _findToolBarHost != null ? _findToolBarHost.Child as FindToolBar : null;

    private FlowDocumentView RenderScope => ScrollViewer != null ? ScrollViewer.Content as FlowDocumentView : null;


    internal override DependencyObjectType DTypeThemeStyleKey => _dType;


    void IAddChild.AddChild(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        // Check if Content has already been set.
        if (Document != null) throw new ArgumentException(SR.FlowDocumentScrollViewerCanHaveOnlyOneChild);
        if (value is not FlowDocument)
            throw new ArgumentException(SR.Format(SR.UnexpectedParameterType, value.GetType(), typeof(FlowDocument)),
                nameof(value));
        Document = value as FlowDocument;
    }

    void IAddChild.AddText(string text)
    {
        XamlSerializerUtil.ThrowIfNonWhiteSpaceInAddText(text, this);
    }

    CustomJournalStateInternal IJournalState.GetJournalState(JournalReason journalReason)
    {
        var cp = -1;
        var cpDirection = LogicalDirection.Forward;
        var contentPosition = ContentPosition;
        if (contentPosition != null)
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
            Zoom = viewerState.Zoom;
            if (viewerState.ContentPosition != -1)
            {
                var document = Document;
                if (document != null)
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
    }


    object IServiceProvider.GetService(Type serviceType)
    {
        object service = null;
        ArgumentNullException.ThrowIfNull(serviceType);

        // Following services are available:
        // (1) TextView
        // (2) TextContainer
        if (serviceType == typeof(ITextView))
            service = GetTextView();
        else if (serviceType == typeof(TextContainer) || serviceType == typeof(ITextContainer))
            if (Document != null)
                service = ((IServiceProvider)Document).GetService(serviceType);

        return service;
    }


    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // Initialize FindTooBar host.
        // If old FindToolBar is enabled, disable it first to ensure appropriate cleanup.
        if (FindToolBar != null) ToggleFindToolBar(false);
        _findToolBarHost = GetTemplateChild(_findToolBarHostTemplateName) as Decorator;

        // Initialize TooBar host.
        _toolBarHost = GetTemplateChild(_toolBarHostTemplateName) as Decorator;
        _toolBarHost?.Visibility = IsToolBarVisible ? Visibility.Visible : Visibility.Collapsed;

        // Initialize ContentHost.
        // If old ContentHost is enabled, disable it first to ensure appropriate cleanup.
        if (ScrollViewer != null)
        {
            BindingOperations.ClearBinding(ScrollViewer, HorizontalScrollBarVisibilityProperty);
            BindingOperations.ClearBinding(ScrollViewer, VerticalScrollBarVisibilityProperty);
            ScrollViewer.ScrollChanged -= OnScrollChanged;
            RenderScope.Document = null;
            ClearValue(TextEditor.PageHeightProperty);
            ScrollViewer.Content = null;
        }

        ScrollViewer = GetTemplateChild(_contentHostTemplateName) as ScrollViewer;
        if (ScrollViewer != null)
        {
            if (ScrollViewer.Content != null)
                throw new NotSupportedException(SR.FlowDocumentScrollViewerMarkedAsContentHostMustHaveNoContent);
            ScrollViewer.ScrollChanged += OnScrollChanged;
            CreateTwoWayBinding(ScrollViewer, HorizontalScrollBarVisibilityProperty, "HorizontalScrollBarVisibility");
            CreateTwoWayBinding(ScrollViewer, VerticalScrollBarVisibilityProperty, "VerticalScrollBarVisibility");

            // Need to make ScrollViewer non-focusable, otherwise it will eat keyboard navigation from editor.
            ScrollViewer.Focusable = false;

            // Initialize the content of the ScrollViewer.
            ScrollViewer.Content = new FlowDocumentView();
            RenderScope.Document = Document;
        }

        // Initialize TextEditor.
        AttachTextEditor();

        // Apply the current zoom to the content host.
        ApplyZoom();
    }

    public void Find()
    {
        OnFindCommand();
    }

    public void Print()
    {
        OnPrintCommand();
    }

    public void CancelPrint()
    {
        OnCancelPrintCommand();
    }

    public void IncreaseZoom()
    {
        OnIncreaseZoomCommand();
    }

    public void DecreaseZoom()
    {
        OnDecreaseZoomCommand();
    }


    protected virtual void OnPrintCompleted()
    {
        ClearPrintingState();
    }

    protected virtual void OnFindCommand()
    {
        if (CanShowFindToolBar)
            // Toggle on the FindToolBar between visible and hidden state.
            ToggleFindToolBar(FindToolBar == null);
    }

    protected virtual void OnPrintCommand()
    {
#if !DONOTREFPRINTINGASMMETA
        XpsDocumentWriter docWriter;
        PrintDocumentImageableArea ia = null;
        FlowDocumentPaginator paginator;
        Thickness pagePadding;

        // Only one printing job is allowed.
        if (_printingState != null) return;

        // If the document is FlowDocument, do custom printing. Otherwise go through default path.
        if (Document != null)
        {
            // Show print dialog.
            docWriter = PrintQueue.CreateXpsDocumentWriter(ref ia);
            if (docWriter != null && ia != null)
            {
                // Suspend layout on FlowDocumentView.
                RenderScope?.SuspendLayout();

                // Store the current state of the document in the PrintingState
                paginator = ((IDocumentPaginatorSource)Document).DocumentPaginator as FlowDocumentPaginator;
                _printingState = new FlowDocumentPrintingState
                {
                    XpsDocumentWriter = docWriter,
                    PageSize = paginator.PageSize,
                    PagePadding = Document.PagePadding,
                    IsSelectionEnabled = IsSelectionEnabled,
                    ColumnWidth = Document.ColumnWidth
                };

                // Since _printingState value is used to determine CanExecute state, we must invalidate that state.
                CommandManager.InvalidateRequerySuggested();

                // Register for XpsDocumentWriter events.
                docWriter.WritingCompleted += HandlePrintCompleted;
                docWriter.WritingCancelled += HandlePrintCancelled;

                // Add PreviewCanExecute handler to have a chance to disable UI Commands during printing.
                if (ScrollViewer != null)
                    CommandManager.AddPreviewCanExecuteHandler(ScrollViewer, PreviewCanExecuteRoutedEventHandler);

                // Disable TextSelection, if currently enabled.
                if (IsSelectionEnabled) SetCurrentValueInternal(IsSelectionEnabledProperty, BooleanBoxes.FalseBox);

                // Change the PageSize and PagePadding for the document to match the CanvasSize for the printer device.
                paginator.PageSize = new Size(ia.MediaSizeWidth, ia.MediaSizeHeight);
                pagePadding = Document.ComputePageMargin();
                Document.PagePadding = new Thickness(
                    Math.Max(ia.OriginWidth, pagePadding.Left),
                    Math.Max(ia.OriginHeight, pagePadding.Top),
                    Math.Max(ia.MediaSizeWidth - (ia.OriginWidth + ia.ExtentWidth), pagePadding.Right),
                    Math.Max(ia.MediaSizeHeight - (ia.OriginHeight + ia.ExtentHeight), pagePadding.Bottom));
                Document.ColumnWidth = double.PositiveInfinity;

                // Send DocumentPaginator to the printer.
                docWriter.WriteAsync(paginator);
            }
            else
            {
                OnPrintCompleted();
            }
        }
        else
        {
            OnPrintCompleted();
        }
#endif // DONOTREFPRINTINGASMMETA
    }

    protected virtual void OnCancelPrintCommand()
    {
#if !DONOTREFPRINTINGASMMETA
        _printingState?.XpsDocumentWriter.CancelAsync();
#endif // DONOTREFPRINTINGASMMETA
    }

    protected virtual void OnIncreaseZoomCommand()
    {
        // If can zoom in, increase zoom by the zoom increment value.
        if (CanIncreaseZoom) Zoom = Math.Min(Zoom + ZoomIncrement, MaxZoom);
    }

    protected virtual void OnDecreaseZoomCommand()
    {
        // If can zoom out, decrease zoom by the zoom increment value.
        if (CanDecreaseZoom) Zoom = Math.Max(Zoom - ZoomIncrement, MinZoom);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Handled) return;

        switch (e.Key)
        {
            // Esc -- Close FindToolBar
            case Key.Escape:
                if (FindToolBar != null)
                {
                    ToggleFindToolBar(false);
                    e.Handled = true;
                }

                break;

            // F3 -- Invoke Find
            case Key.F3:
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
                        // Make the FindToolBar visible
                        ToggleFindToolBar(true);
                    }

                    e.Handled = true;
                }

                break;
        }

        // If not handled, do default handling.
        if (!e.Handled) base.OnKeyDown(e);
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        if (e.Handled) return;

        if (ScrollViewer != null)
        {
            //Press Ctrl and scroll mouse wheel will zoom in/out the document
            if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                // If can zoom in, increase zoom by the zoom increment value.
                if (e.Delta > 0 && CanIncreaseZoom)
                    SetCurrentValueInternal(ZoomProperty, Math.Min(Zoom + ZoomIncrement, MaxZoom));
                else if (e.Delta < 0 && CanDecreaseZoom)
                    SetCurrentValueInternal(ZoomProperty, Math.Max(Zoom - ZoomIncrement, MinZoom));
            }
            else
            {
                if (e.Delta < 0)
                    ScrollViewer.LineDown();
                else
                    ScrollViewer.LineUp();
            }

            e.Handled = true;
        }

        // If not handled, do default handling.
        if (!e.Handled) base.OnMouseWheel(e);
    }

    protected override void OnContextMenuOpening(ContextMenuEventArgs e)
    {
        base.OnContextMenuOpening(e);
        DocumentViewerHelper.OnContextMenuOpening(Document, this, e);
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new FlowDocumentScrollViewerAutomationPeer(this);
    }


    internal override bool BuildRouteCore(EventRoute route, RoutedEventArgs args)
    {
        // If FlowDocumentScrollViewer is used as embedded viewer (in FlowDocumentReader),
        // it is not part of logical tree, so default logic in FE to re-add logical
        // tree from branched node does not work here.
        // But before FlowDocumentScrollViewer is added to the event route, logical
        // ancestors up to Document need to be added to the route. Otherwise
        // content will not have a chance to react to events first.
        // This breaks navigation cursor management logic, because TextEditor attached
        // to FlowDocumentScrollViewer handles those events first.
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

    internal object BringContentPositionIntoView(object arg)
    {
        if (arg is ITextPointer contentPosition)
        {
            var textView = GetTextView();
            if (textView != null && textView.IsValid && textView.RenderScope is IScrollInfo &&
                contentPosition.TextContainer == textView.TextContainer)
            {
                if (textView.Contains(contentPosition))
                {
                    var rect = textView.GetRectangleFromTextPosition(contentPosition);
                    if (rect != Rect.Empty)
                    {
                        var isi = (IScrollInfo)textView.RenderScope;
                        isi.SetVerticalOffset(rect.Top + isi.VerticalOffset);
                    }
                }
                else
                {
                    // Wait until ContentPosition in in the view.
                    Dispatcher.BeginInvoke(DispatcherPriority.Background,
                        new DispatcherOperationCallback(BringContentPositionIntoView), contentPosition);
                }
            }
        }

        return null;
    }


    private void ToggleFindToolBar(bool enable)
    {
        Invariant.Assert(enable == (FindToolBar == null));
        DocumentViewerHelper.ToggleFindToolBar(_findToolBarHost, OnFindInvoked, enable);
        // FindToolBar is embedded inside the toolbar, so event if the ToolBar is not visible
        // it needs to be shown when showing FindToolBar.
        if (!IsToolBarVisible && _toolBarHost != null)
            _toolBarHost.Visibility = enable ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ApplyZoom()
    {
        RenderScope?.LayoutTransform = new ScaleTransform(Zoom / 100, Zoom / 100);
    }

    private void AttachTextEditor()
    {
        //get annotation service and state so we can restore it
        var service = AnnotationService.GetService(this);
        var serviceOldState = false;

        //disable the service if enabled
        if (service != null && service.IsEnabled)
        {
            serviceOldState = true;
            service.Disable();
        }

        // This method is called when Document is changing or control template
        // is replaced, so need to drop old TextEditor data.
        if (_textEditor != null)
        {
            _textEditor.TextContainer.TextView = null;
            _textEditor.OnDetach();
            _textEditor = null;
        }

        ITextView textView = null;
        if (Document != null)
        {
            textView = GetTextView();
            Document.StructuralCache.TextContainer.TextView = textView;
        }

        // If new Document supports TextEditor, create one.
        // If the Document is already attached to TextEditor (TextSelection != null),
        // do not create TextEditor for this instance of the viewer. (This situation may happen
        // when the same instance of Document is attached to more than one viewer).
        if (IsSelectionEnabled &&
            Document != null &&
            RenderScope != null &&
            Document.StructuralCache.TextContainer.TextSelection == null)
            _textEditor = new TextEditor(Document.StructuralCache.TextContainer, this, false)
            {
                IsReadOnly = !IsEditingEnabled,
                TextView = textView
            };

        //restore AnnotationsService state
        if (service != null && serviceOldState) service.Enable(service.Store);

        // If TextEditor is not enabled, FindToolBar cannot be visible.
        if (_textEditor == null && FindToolBar != null) ToggleFindToolBar(false);
    }

    private void OnScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (e.OriginalSource == ScrollViewer)
            // If ScrollViewer.ViewportHeight has been changed, TextEditor.PageHeight must be updated
            if (!DoubleUtil.IsZero(e.ViewportHeightChange))
                SetValue(TextEditor.PageHeightProperty, e.ViewportHeight);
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
            // Resume layout on FlowDocumentView.
            RenderScope?.ResumeLayout();

            // Enable TextSelection, if it was previously enabled.
            if (_printingState.IsSelectionEnabled)
                SetCurrentValueInternal(IsSelectionEnabledProperty, BooleanBoxes.TrueBox);

            // Remove PreviewCanExecute handler (added when Print command was executed).
            if (ScrollViewer != null)
                CommandManager.RemovePreviewCanExecuteHandler(ScrollViewer, PreviewCanExecuteRoutedEventHandler);

            // Unregister for XpsDocumentWriter events.
            _printingState.XpsDocumentWriter.WritingCompleted -= HandlePrintCompleted;
            _printingState.XpsDocumentWriter.WritingCancelled -= HandlePrintCancelled;

            // Restore old page metrics on FlowDocument.
            Document.PagePadding = _printingState.PagePadding;
            Document.ColumnWidth = _printingState.ColumnWidth;
            ((IDocumentPaginatorSource)Document).DocumentPaginator.PageSize = _printingState.PageSize;

            _printingState = null;
            // Since _documentWriter value is used to determine CanExecute state, we must invalidate that state.
            CommandManager.InvalidateRequerySuggested();
        }
#endif // DONOTREFPRINTINGASMMETA
    }

    private void HandleRequestBringIntoView(RequestBringIntoViewEventArgs args)
    {
        DependencyObject child;
        DependencyObject document;
        IContentHost ich;
        ReadOnlyCollection<Rect> rects;
        UIElement targetUIElement;
        var targetRect = Rect.Empty;

        if (args != null && args.TargetObject != null && Document != null)
        {
            document = Document;

            // If the passed in object is a logical child of FlowDocumentScrollViewer's Document,
            // attempt to make it visible now.
            // Special case: TargetObject is the document itself. Then scroll to the top (page 1).
            // This supports navigating from baseURI#anchor to just baseURI.
            if (args.TargetObject == document)
            {
                ScrollViewer?.ScrollToHome();
                args.Handled = true; // Mark the event as handled.
            }
            else if (args.TargetObject is UIElement)
            {
                targetUIElement = (UIElement)args.TargetObject;
                // Since entire content of FlowDocument is represented by
                // bottomless page, the target has to be connected to visual tree.
                // Otherwise, it is not descendant of FlowDocument.
                if (RenderScope != null && RenderScope.IsAncestorOf(targetUIElement))
                {
                    targetRect = args.TargetRect;
                    if (targetRect.IsEmpty) targetRect = new Rect(targetUIElement.RenderSize);

                    targetRect = MakeVisible(RenderScope, targetUIElement, targetRect);

                    if (!targetRect.IsEmpty)
                    {
                        var t = RenderScope.TransformToAncestor(this);
                        targetRect = t.TransformBounds(targetRect);
                    }

                    args.Handled = true; // Mark the event as handled.
                }
            }
            else if (args.TargetObject is ContentElement)
            {
                // Verify if TargetObject is in fact a child of Document.
                child = args.TargetObject;
                while (child != null && child != document) child = LogicalTreeHelper.GetParent(child);

                if (child != null)
                {
                    ich = GetIContentHost();
                    if (ich != null)
                    {
                        // Get the position of the content.
                        rects = ich.GetRectangles((ContentElement)args.TargetObject);
                        if (rects.Count > 0)
                        {
                            targetRect = MakeVisible(RenderScope, (Visual)ich, rects[0]);

                            if (!targetRect.IsEmpty)
                            {
                                var t = RenderScope.TransformToAncestor(this);
                                targetRect = t.TransformBounds(targetRect);
                            }
                        }
                    }

                    args.Handled = true; // Mark the event as handled.
                }
            }

            if (args.Handled)
            {
                // Create new BringIntoView request for this element, so
                // if there is an ancestor handling BringIntoView, it can
                // react appropriately and bring this element into view.
                if (targetRect.IsEmpty)
                    BringIntoView();
                else
                    BringIntoView(targetRect);
            }
        }
    }

    private void DocumentChanged(FlowDocument oldDocument, FlowDocument newDocument)
    {
        // Use TextSelection to determine whether the new document belongs to another
        // control or not.
        if (newDocument != null &&
            newDocument.StructuralCache.TextContainer != null &&
            newDocument.StructuralCache.TextContainer.TextSelection != null)
            throw new ArgumentException(SR
                .FlowDocumentScrollViewerDocumentBelongsToAnotherFlowDocumentScrollViewerAlready);

        // Cleanup state associated with the old document.
        if (oldDocument != null)
        {
            // If Document was added to logical tree of FlowDocumentScrollViewer before, remove it.
            if (_documentAsLogicalChild) RemoveLogicalChild(oldDocument);
            // Remove the document from the ContentHost.
            RenderScope?.Document = null;

            oldDocument.ClearValue(PathNode.HiddenParentProperty);
            oldDocument.StructuralCache.ClearUpdateInfo(true);
        }

        // If FlowDocumentScrollViewer was created through style, then do not modify
        // the logical tree. Instead, set "core parent" for the Document.
        if (newDocument != null && LogicalTreeHelper.GetParent(newDocument) != null)
        {
            // Set the "core parent" back to us.
            ContentOperations.SetParent(newDocument, this);
            _documentAsLogicalChild = false;
        }
        else
        {
            _documentAsLogicalChild = true;
        }

        // Initialize state associated with the new document.
        if (newDocument != null)
        {
            // Set the document on the ContentHost.
            RenderScope?.Document = newDocument;
            // If Document should be part of FlowDocumentScrollViewer's logical tree, add it.
            if (_documentAsLogicalChild) AddLogicalChild(newDocument);

            // Set the hidden parent of the document
            newDocument.SetValue(PathNode.HiddenParentProperty, this);
            newDocument.StructuralCache.ClearUpdateInfo(true);
        }

        // Attach TextEditor, if content supports it. This method will also
        // detach TextEditor from old content.
        AttachTextEditor();

        // Update the toolbar with our current document state.
        if (!CanShowFindToolBar)
            // Disable FindToolBar, if the content does not support it.
            if (FindToolBar != null)
                ToggleFindToolBar(false);

        // Document is also represented as Automation child. Need to invalidate peer to force update.
        var peer = UIElementAutomationPeer.FromElement(this) as FlowDocumentScrollViewerAutomationPeer;
        peer?.InvalidatePeer();
    }

    private ITextView GetTextView()
    {
        ITextView textView = null;
        if (RenderScope is IServiceProvider)
            textView = (ITextView)((IServiceProvider)RenderScope).GetService(typeof(ITextView));
        return textView;
    }

    private IContentHost GetIContentHost()
    {
        IContentHost ich = null;
        if (RenderScope != null && VisualTreeHelper.GetChildrenCount(RenderScope) > 0)
            ich = VisualTreeHelper.GetChild(RenderScope, 0) as IContentHost;
        return ich;
    }

    private void CreateTwoWayBinding(FrameworkElement fe, DependencyProperty dp, string propertyPath)
    {
        Binding binding = new(propertyPath)
        {
            Mode = BindingMode.TwoWay,
            Source = this
        };
        fe.SetBinding(dp, binding);
    }


    private static void CreateCommandBindings()
    {
        ExecutedRoutedEventHandler executedHandler;
        CanExecuteRoutedEventHandler canExecuteHandler;

        // Create our generic ExecutedRoutedEventHandler.
        executedHandler = ExecutedRoutedEventHandler;
        // Create our generic QueryEnabledStatusHandler
        canExecuteHandler = CanExecuteRoutedEventHandler;

        // Create private commands to control content scrolling. It is required because TextEditor binds
        // those Keys to its own commands (caret navigation), which are useless in viewing scenarios.
        // Since following commands are private, it is OK to pass String.Empty as descriptive text for the command.
        _commandLineDown = new RoutedUICommand(string.Empty, "FDSV_LineDown", typeof(FlowDocumentScrollViewer));
        _commandLineUp = new RoutedUICommand(string.Empty, "FDSV_LineUp", typeof(FlowDocumentScrollViewer));
        _commandLineLeft = new RoutedUICommand(string.Empty, "FDSV_LineLeft", typeof(FlowDocumentScrollViewer));
        _commandLineRight = new RoutedUICommand(string.Empty, "FDSV_LineRight", typeof(FlowDocumentScrollViewer));

        // Register editing command handlers
        TextEditor.RegisterCommandHandlers(typeof(FlowDocumentScrollViewer), /*acceptsRichContent:*/true, /*readOnly:*/
            !IsEditingEnabled, /*registerEventListeners*/true);

        // Command: ApplicationCommands.Find
        CommandHelpers.RegisterCommandHandler(typeof(FlowDocumentScrollViewer), ApplicationCommands.Find,
            executedHandler, canExecuteHandler);

        // Command: ApplicationCommands.Print
        CommandHelpers.RegisterCommandHandler(typeof(FlowDocumentScrollViewer), ApplicationCommands.Print,
            executedHandler, canExecuteHandler);

        // Command: ApplicationCommands.CancelPrint
        CommandHelpers.RegisterCommandHandler(typeof(FlowDocumentScrollViewer), ApplicationCommands.CancelPrint,
            executedHandler, canExecuteHandler); // no key gesture

        // Command: NavigationCommands.PreviousPage
        CommandHelpers.RegisterCommandHandler(typeof(FlowDocumentScrollViewer), NavigationCommands.PreviousPage,
            executedHandler, canExecuteHandler, Key.PageUp);

        // Command: NavigationCommands.NextPage
        CommandHelpers.RegisterCommandHandler(typeof(FlowDocumentScrollViewer), NavigationCommands.NextPage,
            executedHandler, canExecuteHandler, Key.PageDown);

        // Command: NavigationCommands.FirstPage
        CommandHelpers.RegisterCommandHandler(typeof(FlowDocumentScrollViewer), NavigationCommands.FirstPage,
            executedHandler, canExecuteHandler, new KeyGesture(Key.Home),
            new KeyGesture(Key.Home, ModifierKeys.Control));

        // Command: NavigationCommands.LastPage
        CommandHelpers.RegisterCommandHandler(typeof(FlowDocumentScrollViewer), NavigationCommands.LastPage,
            executedHandler, canExecuteHandler, new KeyGesture(Key.End), new KeyGesture(Key.End, ModifierKeys.Control));

        // Command: NavigationCommands.IncreaseZoom
        CommandHelpers.RegisterCommandHandler(typeof(FlowDocumentScrollViewer), NavigationCommands.IncreaseZoom,
            executedHandler, canExecuteHandler, new KeyGesture(Key.OemPlus, ModifierKeys.Control));

        // Command: NavigationCommands.DecreaseZoom
        CommandHelpers.RegisterCommandHandler(typeof(FlowDocumentScrollViewer), NavigationCommands.DecreaseZoom,
            executedHandler, canExecuteHandler, new KeyGesture(Key.OemMinus, ModifierKeys.Control));

        // Command: FDSV_LineDown
        CommandHelpers.RegisterCommandHandler(typeof(FlowDocumentScrollViewer), _commandLineDown,
            executedHandler, canExecuteHandler, Key.Down);

        // Command: FDSV_LineUp
        CommandHelpers.RegisterCommandHandler(typeof(FlowDocumentScrollViewer), _commandLineUp,
            executedHandler, canExecuteHandler, Key.Up);

        // Command: FDSV_LineLeft
        CommandHelpers.RegisterCommandHandler(typeof(FlowDocumentScrollViewer), _commandLineLeft,
            executedHandler, canExecuteHandler, Key.Left);

        // Command: FDSV_LineRight
        CommandHelpers.RegisterCommandHandler(typeof(FlowDocumentScrollViewer), _commandLineRight,
            executedHandler, canExecuteHandler, Key.Right);
    }

    private static void CanExecuteRoutedEventHandler(object target, CanExecuteRoutedEventArgs args)
    {
        var viewer = target as FlowDocumentScrollViewer;
        Invariant.Assert(viewer != null, "Target of QueryEnabledEvent must be FlowDocumentScrollViewer.");
        Invariant.Assert(args != null, "args cannot be null.");

        // FlowDocumentScrollViewer is capable of execution of the majority of its commands.
        // Special rules:
        // a) during printing only CancelPrint is enabled.
        // b) Find command is enabled only when FindToolBar is enabled.
        // c) Print command is enabled when Document is attached.
        // d) CancelPrint command is enabled only during printing.
        if (viewer._printingState == null)
        {
            if (args.Command == ApplicationCommands.Find)
                args.CanExecute = viewer.CanShowFindToolBar;
            else if (args.Command == ApplicationCommands.Print)
                args.CanExecute = viewer.Document != null;
            else if (args.Command == ApplicationCommands.CancelPrint)
                args.CanExecute = false;
            else
                args.CanExecute = true;
        }
        else
        {
            args.CanExecute = args.Command == ApplicationCommands.CancelPrint;
        }
    }

    private static void ExecutedRoutedEventHandler(object target, ExecutedRoutedEventArgs args)
    {
        var viewer = target as FlowDocumentScrollViewer;
        Invariant.Assert(viewer != null, "Target of ExecuteEvent must be FlowDocumentScrollViewer.");
        Invariant.Assert(args != null, "args cannot be null.");

        // Now we execute the method corresponding to the Command that fired this event;
        // each Command has its own protected virtual method that performs the operation
        // corresponding to the Command.
        if (args.Command == ApplicationCommands.Find)
            viewer.OnFindCommand();
        else if (args.Command == ApplicationCommands.Print)
            viewer.OnPrintCommand();
        else if (args.Command == ApplicationCommands.CancelPrint)
            viewer.OnCancelPrintCommand();
        else if (args.Command == NavigationCommands.IncreaseZoom)
            viewer.OnIncreaseZoomCommand();
        else if (args.Command == NavigationCommands.DecreaseZoom)
            viewer.OnDecreaseZoomCommand();
        else if (args.Command == _commandLineDown)
            viewer.ScrollViewer?.LineDown();
        else if (args.Command == _commandLineUp)
            viewer.ScrollViewer?.LineUp();
        else if (args.Command == _commandLineLeft)
            viewer.ScrollViewer?.LineLeft();
        else if (args.Command == _commandLineRight)
            viewer.ScrollViewer?.LineRight();
        else if (args.Command == NavigationCommands.NextPage)
            viewer.ScrollViewer?.PageDown();
        else if (args.Command == NavigationCommands.PreviousPage)
            viewer.ScrollViewer?.PageUp();
        else if (args.Command == NavigationCommands.FirstPage)
            viewer.ScrollViewer?.ScrollToHome();
        else if (args.Command == NavigationCommands.LastPage)
            viewer.ScrollViewer?.ScrollToEnd();
        else
            Invariant.Assert(false, "Command not handled in ExecutedRoutedEventHandler.");
    }

    private void OnFindInvoked(object sender, EventArgs e)
    {
        ITextRange findResult;
        var findToolBar = FindToolBar;

        if (findToolBar != null && _textEditor != null)
        {
            // In order to show current text selection TextEditor requires Focus to be set on the UIScope.
            // If there embedded controls, it may happen that embedded control currently has focus and find
            // was invoked through hotkeys. To support this case we manually move focus to the appropriate element.
            Focus();

            findResult =
                DocumentViewerHelper.Find(findToolBar, _textEditor, _textEditor.TextView, _textEditor.TextView);

            // If we found something, TextEditor will bring the selection into view.
            // It is possible, because RenderScope is inside ScrollViewer.

            // If we did not find anything, alert the user.
            if (findResult == null || findResult.IsEmpty) DocumentViewerHelper.ShowFindUnsuccessfulMessage(findToolBar);
        }
    }

    private void PreviewCanExecuteRoutedEventHandler(object target, CanExecuteRoutedEventArgs args)
    {
        var sv = target as ScrollViewer;
        Invariant.Assert(sv != null, "Target of PreviewCanExecuteRoutedEventHandler must be ScrollViewer.");
        Invariant.Assert(args != null, "args cannot be null.");

        // Disable UI commands, if printing is in progress.
        if (_printingState != null)
        {
            args.CanExecute = false;
            args.Handled = true;
        }
    }

    private static void KeyDownHandler(object sender, KeyEventArgs e)
    {
        DocumentViewerHelper.KeyDownHelper(e, ((FlowDocumentScrollViewer)sender)._findToolBarHost);
    }


    private static Rect MakeVisible(IScrollInfo scrollInfo, Visual visual, Rect rectangle)
    {
        // ScrollContentPresenter.MakeVisible can cause an exception when encountering an empty rectangle
        // Workaround for ScrollContentPresenter.MakeVisible
        // The method throws InvalidOperationException in some scenarios where it should return Rect.Empty
        // Do not workaround for derived classes

        Rect result;

        if (scrollInfo.GetType() == typeof(ScrollContentPresenter))
            result = ((ScrollContentPresenter)scrollInfo).MakeVisible(visual, rectangle, false);
        else
            result = scrollInfo.MakeVisible(visual, rectangle);

        return result;
    }

    private static void DocumentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        Invariant.Assert(d is not null and FlowDocumentScrollViewer);
        ((FlowDocumentScrollViewer)d).DocumentChanged((FlowDocument)e.OldValue, (FlowDocument)e.NewValue);

        // Since Document state is used to determine CanExecute state, we must invalidate that state.
        CommandManager.InvalidateRequerySuggested();
    }

    private static void ZoomChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        Invariant.Assert(d is not null and FlowDocumentScrollViewer);
        var viewer = (FlowDocumentScrollViewer)d;
        if (!DoubleUtil.AreClose((double)e.OldValue, (double)e.NewValue))
        {
            // If zoom has been changed, CanIncrease/DecreaseZoom property need to be updated.
            viewer.SetValue(CanIncreaseZoomPropertyKey,
                BooleanBoxes.Box(DoubleUtil.GreaterThan(viewer.MaxZoom, viewer.Zoom)));
            viewer.SetValue(CanDecreaseZoomPropertyKey,
                BooleanBoxes.Box(DoubleUtil.LessThan(viewer.MinZoom, viewer.Zoom)));

            // Apply the new zoom value.
            viewer.ApplyZoom();
        }
    }

    private static object CoerceZoom(DependencyObject d, object value)
    {
        Invariant.Assert(d is not null and FlowDocumentScrollViewer);
        var viewer = (FlowDocumentScrollViewer)d;

        var zoom = (double)value;

        var maxZoom = viewer.MaxZoom;
        if (DoubleUtil.LessThan(maxZoom, zoom)) return maxZoom;

        var minZoom = viewer.MinZoom;
        if (DoubleUtil.GreaterThan(minZoom, zoom)) return minZoom;

        return value;
    }

    private static void MaxZoomChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        Invariant.Assert(d is not null and FlowDocumentScrollViewer);
        var viewer = (FlowDocumentScrollViewer)d;

        viewer.CoerceValue(ZoomProperty);
        viewer.SetValue(CanIncreaseZoomPropertyKey,
            BooleanBoxes.Box(DoubleUtil.GreaterThan(viewer.MaxZoom, viewer.Zoom)));
    }

    private static object CoerceMaxZoom(DependencyObject d, object value)
    {
        Invariant.Assert(d is not null and FlowDocumentScrollViewer);
        var viewer = (FlowDocumentScrollViewer)d;

        var min = viewer.MinZoom;
        return (double)value < min ? min : value;
    }

    private static void MinZoomChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        Invariant.Assert(d is not null and FlowDocumentScrollViewer);
        var viewer = (FlowDocumentScrollViewer)d;

        viewer.CoerceValue(MaxZoomProperty);
        viewer.CoerceValue(ZoomProperty);
        viewer.SetValue(CanDecreaseZoomPropertyKey, BooleanBoxes.Box(DoubleUtil.LessThan(viewer.MinZoom, viewer.Zoom)));
    }

    private static bool ZoomValidateValue(object o)
    {
        var value = (double)o;
        return !double.IsNaN(value) && !double.IsInfinity(value) && DoubleUtil.GreaterThanZero(value);
    }

    private static void HandleRequestBringIntoView(object sender, RequestBringIntoViewEventArgs args)
    {
        if (sender is not null and FlowDocumentScrollViewer)
            ((FlowDocumentScrollViewer)sender).HandleRequestBringIntoView(args);
    }

    private static void IsSelectionEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        Invariant.Assert(d is not null and FlowDocumentScrollViewer);
        var viewer = (FlowDocumentScrollViewer)d;

        viewer.AttachTextEditor();
    }

    private static void IsToolBarVisibleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        Invariant.Assert(d is not null and FlowDocumentScrollViewer);
        var viewer = (FlowDocumentScrollViewer)d;

        viewer._toolBarHost?.Visibility = (bool)e.NewValue ? Visibility.Visible : Visibility.Collapsed;
    }

    private static void UpdateCaretElement(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var viewer = (FlowDocumentScrollViewer)d;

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