// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Printing;
using System.Windows.Annotations;
using System.Windows.Automation.Peers;
using System.Windows.Documents;
using System.Windows.Documents.Serialization;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Xps;
using MS.Internal;
using MS.Internal.Annotations.Anchoring;
using MS.Internal.Commands;
using MS.Internal.Controls;
using MS.Internal.Documents;
using MS.Internal.KnownBoxes;
// IEnumerator
// ReadOnlyCollection<T>
// AnnotationService
// AutomationPeer
// IDocumentPaginatorSource, ...
// WritingCompletedEventArgs
// UICommand
// Visual
// IAddChild, XamlSerializerUtil, ContentPropertyAttribute
// Invariant, DoubleUtil
// BooleanBoxes
// DataIdProcessor, FixedPageProcessor, ...
// MultiPageTextView
// EmptyEnumerator

// CommandHelpers

namespace System.Windows.Controls.Primitives;

[ContentProperty("Document")]
public abstract class DocumentViewerBase : Control, IAddChild, IServiceProvider
{
    public static readonly DependencyProperty DocumentProperty =
        DependencyProperty.Register(
            "Document",
            typeof(IDocumentPaginatorSource),
            typeof(DocumentViewerBase),
            new FrameworkPropertyMetadata(
                null,
                DocumentChanged));

    protected static readonly DependencyPropertyKey PageCountPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "PageCount",
            typeof(int),
            typeof(DocumentViewerBase),
            new FrameworkPropertyMetadata(0));

    public static readonly DependencyProperty PageCountProperty =
        PageCountPropertyKey.DependencyProperty;

    protected static readonly DependencyPropertyKey MasterPageNumberPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "MasterPageNumber",
            typeof(int),
            typeof(DocumentViewerBase),
            new FrameworkPropertyMetadata(0));

    public static readonly DependencyProperty MasterPageNumberProperty =
        MasterPageNumberPropertyKey.DependencyProperty;

    protected static readonly DependencyPropertyKey CanGoToPreviousPagePropertyKey =
        DependencyProperty.RegisterReadOnly(
            "CanGoToPreviousPage",
            typeof(bool),
            typeof(DocumentViewerBase),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

    public static readonly DependencyProperty CanGoToPreviousPageProperty =
        CanGoToPreviousPagePropertyKey.DependencyProperty;

    protected static readonly DependencyPropertyKey CanGoToNextPagePropertyKey =
        DependencyProperty.RegisterReadOnly(
            "CanGoToNextPage",
            typeof(bool),
            typeof(DocumentViewerBase),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

    public static readonly DependencyProperty CanGoToNextPageProperty =
        CanGoToNextPagePropertyKey.DependencyProperty;

    public static readonly DependencyProperty IsMasterPageProperty =
        DependencyProperty.RegisterAttached(
            "IsMasterPage",
            typeof(bool),
            typeof(DocumentViewerBase),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

    private static readonly bool IsEditingEnabled = false; // A flag enabling text editing within a document viewer
    private IDocumentPaginatorSource _document; // IDocumentPaginatorSource representing Document.
#if !DONOTREFPRINTINGASMMETA
    private XpsDocumentWriter _documentWriter; // DocumentWriter used for printing.
#endif // DONOTREFPRINTINGASMMETA
    private Flags _flags; // Flags reflecting various aspects of object's state.


    private FrameworkElement _textEditorRenderScope; // RenderScope associated with the TextEditor.
    private MultiPageTextView _textView; // ITextView associated with DocumentViewer.


    static DocumentViewerBase()
    {
        // Create our CommandBindings
        CreateCommandBindings();

        // Register event handlers
        EventManager.RegisterClassHandler(typeof(DocumentViewerBase), RequestBringIntoViewEvent,
            new RequestBringIntoViewEventHandler(HandleRequestBringIntoView));

        // Default value for AutoWordSelection is false.  We want true.
        TextBoxBase.AutoWordSelectionProperty.OverrideMetadata(typeof(DocumentViewerBase),
            new FrameworkPropertyMetadata(true));
    }

    protected DocumentViewerBase()
    {
        PageViews = [];
        // By default text selection is enabled.
        SetFlags(true, Flags.IsSelectionEnabled);
    }


    public IDocumentPaginatorSource Document
    {
        get => _document;
        set => SetValue(DocumentProperty, value);
    }

    public int PageCount => (int)GetValue(PageCountProperty);

    public virtual int MasterPageNumber => (int)GetValue(MasterPageNumberProperty);

    public virtual bool CanGoToPreviousPage => (bool)GetValue(CanGoToPreviousPageProperty);

    public virtual bool CanGoToNextPage => (bool)GetValue(CanGoToNextPageProperty);

    [CLSCompliant(false)] public ReadOnlyCollection<DocumentPageView> PageViews { get; private set; }


    protected internal override IEnumerator LogicalChildren
    {
        get
        {
            if (HasLogicalChildren && _document != null) return new SingleChildEnumerator(_document);
            return EmptyEnumerator.Instance;
        }
    }


    internal bool IsSelectionEnabled
    {
        get => CheckFlags(Flags.IsSelectionEnabled);
        set
        {
            SetFlags(value, Flags.IsSelectionEnabled);
            AttachTextEditor();
        }
    }

    internal TextEditor TextEditor { get; private set; }

    internal FrameworkElement TextEditorRenderScope
    {
        get => _textEditorRenderScope;
        set
        {
            _textEditorRenderScope = value;
            AttachTextEditor();
        }
    }


    private ITextContainer TextContainer
    {
        get
        {
            ITextContainer textContainer = null;
            if (_document != null)
                if (_document is IServiceProvider && CheckFlags(Flags.IsSelectionEnabled))
                    textContainer = ((IServiceProvider)_document).GetService(typeof(ITextContainer)) as ITextContainer;

            return textContainer;
        }
    }


    void IAddChild.AddChild(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        // Check if Content has already been set.
        if (Document != null) throw new InvalidOperationException(SR.DocumentViewerCanHaveOnlyOneChild);
        // Only IDocumentPaginatorSource is a valid content.
        if (value is not IDocumentPaginatorSource document)
            throw new ArgumentException(SR.DocumentViewerChildMustImplementIDocumentPaginatorSource, nameof(value));
        Document = document;
    }

    void IAddChild.AddText(string text)
    {
        XamlSerializerUtil.ThrowIfNonWhiteSpaceInAddText(text, this);
    }


    object IServiceProvider.GetService(Type serviceType)
    {
        object service = null;
        ArgumentNullException.ThrowIfNull(serviceType);

        // Following services are available:
        // (1) TextView - wrapper for TextViews exposed by PageViews.
        // (2) TextContainer - the service object is retrieved from Document.
        if (serviceType == typeof(ITextView))
            service = _textView;
        else if (serviceType == typeof(TextContainer) || serviceType == typeof(ITextContainer)) service = TextContainer;
        return service;
    }


    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // Update collection of DocumentPageViews if the Visual tree has
        // been updated through control template
        UpdatePageViews();
    }

    public void PreviousPage()
    {
        OnPreviousPageCommand();
    }

    public void NextPage()
    {
        OnNextPageCommand();
    }

    public void FirstPage()
    {
        OnFirstPageCommand();
    }

    public void LastPage()
    {
        OnLastPageCommand();
    }

    public void GoToPage(int pageNumber)
    {
        OnGoToPageCommand(pageNumber);
    }

    public void Print()
    {
        OnPrintCommand();
    }

    public void CancelPrint()
    {
        OnCancelPrintCommand();
    }

    public virtual bool CanGoToPage(int pageNumber)
    {
        // Can navigate to a page, if:
        // a) the number is in valid range between 1 and PageCount, or
        // b) Paginator is set and pageNumber is PageCount+1.
        return (pageNumber > 0 && pageNumber <= PageCount) ||
               (_document != null && pageNumber - 1 == PageCount && !_document.DocumentPaginator.IsPageCountValid);
    }

    public static bool GetIsMasterPage(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IsMasterPageProperty);
    }

    public static void SetIsMasterPage(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(IsMasterPageProperty, value);
    }


    public event EventHandler PageViewsChanged;


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new DocumentViewerBaseAutomationPeer(this);
    }

    protected override void OnDpiChanged(DpiScale oldDpiScaleInfo, DpiScale newDpiScaleInfo)
    {
        var flowDocument = _document as FlowDocument;
        flowDocument?.SetDpi(newDpiScaleInfo);
    }

    protected void InvalidatePageViews()
    {
        // Update collection of DocumentPageViews if  the collection has
        // been explicitly invalidated.
        UpdatePageViews();
        InvalidateMeasure();
    }

    protected DocumentPageView GetMasterPageView()
    {
        int index;
        DocumentPageView masterPageView = null;

        // Search for the first element with IsMasterPage property set.
        for (index = 0; index < PageViews.Count; index++)
            if (GetIsMasterPage(PageViews[index]))
            {
                masterPageView = PageViews[index];
                break;
            }

        // If none of the DocumentPageViews have this property set,
        // then use the first one in the collection.
        masterPageView ??= PageViews.Count > 0 ? PageViews[0] : null;
        return masterPageView;
    }

    protected virtual ReadOnlyCollection<DocumentPageView> GetPageViewsCollection(out bool changed)
    {
        List<DocumentPageView> pageViewList;
        AdornerDecorator adornerDecorator;

        // By default retrieve all DocumentPageViews from style.
        pageViewList = new List<DocumentPageView>(1 /* simplest case has just one element */);
        FindDocumentPageViews(this, pageViewList);

        // By default use AdornerDecorator.Child as RenderScope for TextEditor. Retieve
        // AdornerDecorator from the style.
        adornerDecorator = FindAdornerDecorator(this);
        TextEditorRenderScope = adornerDecorator != null ? adornerDecorator.Child as FrameworkElement : null;

        // Since existing DocumentPageViews are being replaced, need to disconnect
        // them from the Document.
        for (var index = 0; index < PageViews.Count; index++) PageViews[index].DocumentPaginator = null;

        changed = true;
        return new ReadOnlyCollection<DocumentPageView>(pageViewList);
    }

    protected virtual void OnPageViewsChanged()
    {
        // Raise notification about change to DocumentPageView collection.
        if (PageViewsChanged != null) PageViewsChanged(this, EventArgs.Empty);
        // Change of DocumentPageView collection may cause invalidation of content
        // represented by DocumentPageViews.
        OnMasterPageNumberChanged();
    }

    protected virtual void OnMasterPageNumberChanged()
    {
        // Invalidation of MasterPage invalidates following properties:
        //      - MasterPageNumber
        //      - CanGoToPreviousPage
        //      - CanGoToNextPage
        UpdateReadOnlyProperties(true, true);
    }

    protected virtual void OnBringIntoView(DependencyObject element, Rect rect, int pageNumber)
    {
        ArgumentNullException.ThrowIfNull(element);
        OnGoToPageCommand(pageNumber);
    }

    protected virtual void OnPreviousPageCommand()
    {
        // If can go to the previous page, shift all pages
        // by decrementing page number by 1.
        if (CanGoToPreviousPage) ShiftPagesByOffset(-1);
    }

    protected virtual void OnNextPageCommand()
    {
        // If can go to the next page, shift all pages
        // by incrementing page number by 1.
        if (CanGoToNextPage) ShiftPagesByOffset(1);
    }

    protected virtual void OnFirstPageCommand()
    {
        // Navigate the master page to the first one and shift
        // all remaining pages by delta.
        ShiftPagesByOffset(1 - MasterPageNumber);
    }

    protected virtual void OnLastPageCommand()
    {
        // Navigate the master page to the last one and shift
        // all remaining pages by delta.
        ShiftPagesByOffset(PageCount - MasterPageNumber);
    }

    protected virtual void OnGoToPageCommand(int pageNumber)
    {
        // Check if can go to the specified page.
        // Navigate the master page to specified page number and shift
        // all remaining pages by delta.
        if (CanGoToPage(pageNumber)) ShiftPagesByOffset(pageNumber - MasterPageNumber);
    }

    protected virtual void OnPrintCommand()
    {
#if !DONOTREFPRINTINGASMMETA
        XpsDocumentWriter docWriter;
        PrintDocumentImageableArea ia = null;

        // Only one printing job is allowed.
        if (_documentWriter != null) return;

        if (_document != null)
        {
            // Show print dialog.
            docWriter = PrintQueue.CreateXpsDocumentWriter(ref ia);
            if (docWriter != null && ia != null)
            {
                // Register for WritingCompleted event.
                _documentWriter = docWriter;
                _documentWriter.WritingCompleted += HandlePrintCompleted;
                _documentWriter.WritingCancelled += HandlePrintCancelled;

                // Since _documentWriter value is used to determine CanExecute state, we must invalidate that state.
                CommandManager.InvalidateRequerySuggested();

                // Write to the PrintQueue
                if (_document is FixedDocumentSequence)
                    docWriter.WriteAsync(_document as FixedDocumentSequence);
                else if (_document is FixedDocument)
                    docWriter.WriteAsync(_document as FixedDocument);
                else
                    docWriter.WriteAsync(_document.DocumentPaginator);
            }
        }
#endif // DONOTREFPRINTINGASMMETA
    }

    protected virtual void OnCancelPrintCommand()
    {
#if !DONOTREFPRINTINGASMMETA
        _documentWriter?.CancelAsync();
#endif // DONOTREFPRINTINGASMMETA
    }

    protected virtual void OnDocumentChanged()
    {
        int index;

        // Document has been changed. Update existing DocumentPageViews to point them to the new Document.
        for (index = 0; index < PageViews.Count; index++)
            PageViews[index].DocumentPaginator = _document?.DocumentPaginator;

        // Document invalidation invalidates following properties:
        //      - PageCount
        //      - MasterPageNumber
        //      - CanGoToPreviousPage
        //      - CanGoToNextPage
        UpdateReadOnlyProperties(true, true);

        // Attach TextEditor, if content supports it. This method will also
        // detach TextEditor from old content.
        AttachTextEditor();
    }


    internal bool IsMasterPageView(DocumentPageView pageView)
    {
        Invariant.Assert(pageView != null);
        return pageView == GetMasterPageView();
    }

    internal ITextRange Find(FindToolBar findToolBar)
    {
        ITextView masterPageTextView = null;
        var masterPage = GetMasterPageView();
        if (masterPage is not null and IServiceProvider)
            masterPageTextView = ((IServiceProvider)masterPage).GetService(typeof(ITextView)) as ITextView;
        return DocumentViewerHelper.Find(findToolBar, TextEditor, _textView, masterPageTextView);
    }


    private ITextPointer GetMasterPageTextPointer(bool startOfPage)
    {
        ITextPointer masterPointer = null;
        ITextView textView = null;
        var masterPage = GetMasterPageView();

        if (masterPage is not null and IServiceProvider)
        {
            textView = ((IServiceProvider)masterPage).GetService(typeof(ITextView)) as ITextView;
            if (textView != null && textView.IsValid)
                // Find the very first/(last) text pointer in this textView.
                foreach (var textSegment in textView.TextSegments)
                {
                    if (textSegment.IsNull) continue;

                    if (masterPointer == null)
                    {
                        // Set initial masterPointer value.
                        masterPointer = startOfPage ? textSegment.Start : textSegment.End;
                    }
                    else
                    {
                        if (startOfPage)
                        {
                            if (textSegment.Start.CompareTo(masterPointer) < 0)
                                // Start is before the current masterPointer
                                masterPointer = textSegment.Start;
                        }
                        else
                        {
                            // end is after than the current masterPointer
                            if (textSegment.End.CompareTo(masterPointer) > 0) masterPointer = textSegment.End;
                        }
                    }
                }
        }

        return masterPointer;
    }

    private void UpdatePageViews()
    {
        int index;
        ReadOnlyCollection<DocumentPageView> pageViews;

        // Get collection of new DocumentPageViews.
        pageViews = GetPageViewsCollection(out var changed);

        // If DocumentPageViews collection has not been changed, there is nothing to update.
        if (changed)
        {
            // Verify collection of DocumentPageViews. It needs to meet following conditions:
            // a) at least one DocumentPageView,
            // b) only one page has IsMasterPage property set to true,
            // c) unique PageNumbers for each active DocumentPageView,
            VerifyDocumentPageViews(pageViews);

            // New collection of DocumentPageViews is replacing the old one. Point new
            // DocumentPageViews to the Document.
            PageViews = pageViews;
            for (index = 0; index < PageViews.Count; index++)
                PageViews[index].DocumentPaginator = _document?.DocumentPaginator;

            // Collection of DocumentPageView has been changed. Need to update
            // TextView, if one already exists.
            _textView?.OnPagesUpdated();

            // DocumentPageViews collection has been changed. Notify all listeners
            // and/or derived classes about this fact.
            OnPageViewsChanged();
        }
    }

    private void VerifyDocumentPageViews(ReadOnlyCollection<DocumentPageView> pageViews)
    {
        int index;
        var hasMasterPage = false;

        // At least one DocumentPageView is required.
        if (pageViews == null) throw new ArgumentException(SR.DocumentViewerPageViewsCollectionEmpty);

        // Expecting only one DocumentPageView with IsMasterPage property set to true.
        for (index = 0; index < pageViews.Count; index++)
            if (GetIsMasterPage(pageViews[index]))
            {
                if (hasMasterPage) throw new ArgumentException(SR.DocumentViewerOneMasterPage);
                hasMasterPage = true;
            }

        // Unique PageNumbers for each active DocumentPageView.
    }

    private void FindDocumentPageViews(Visual root, List<DocumentPageView> pageViews)
    {
        Invariant.Assert(root != null);
        Invariant.Assert(pageViews != null);

        FrameworkElement fe;
        // Do deep tree walk to retrieve all DocumentPageViews.
        // It stops recursing down into visual tree in following situations:
        // a) Visual is UIElement and it is not part of Contol Template,
        // b) Visual is DocumentPageView.
        // Add to collection any DocumentPageViews found in the Control Template.
        var count = root.InternalVisualChildrenCount;
        for (var i = 0; i < count; i++)
        {
            var child = root.InternalGetVisualChild(i);
            fe = child as FrameworkElement;
            if (fe != null)
            {
                if (fe.TemplatedParent != null)
                {
                    if (fe is DocumentPageView)
                        pageViews.Add(fe as DocumentPageView);
                    else
                        FindDocumentPageViews(fe, pageViews);
                }
            }
            else
            {
                FindDocumentPageViews(child, pageViews);
            }
        }
    }

    private AdornerDecorator FindAdornerDecorator(Visual root)
    {
        Invariant.Assert(root != null);

        FrameworkElement fe;
        AdornerDecorator adornerDecorator = null;

        // Do deep Visual tree walk to retrieve an AdornerDecorator. Because
        // AdornerDecorator is supposed to cover all DocumentPageViews, it stops
        // recursing down into visual tree in following situations:
        // a) Visual is UIElement and it is not part of Contol Template,
        // b) Visual is DocumentPageView.
        // c) Visual is AdornerDecorator.
        var count = root.InternalVisualChildrenCount;
        for (var i = 0; i < count; i++)
        {
            var child = root.InternalGetVisualChild(i);
            fe = child as FrameworkElement;
            if (fe != null)
            {
                if (fe.TemplatedParent != null)
                {
                    if (fe is AdornerDecorator)
                        adornerDecorator = (AdornerDecorator)fe;
                    else if (fe is not DocumentPageView) adornerDecorator = FindAdornerDecorator(fe);
                    // else stop on DocumentPageView
                }
            }
            else
            {
                adornerDecorator = FindAdornerDecorator(child);
            }

            if (adornerDecorator != null) break;
        }

        return adornerDecorator;
    }

    private void AttachTextEditor()
    {
        var service = AnnotationService.GetService(this);
        ITextContainer textContainer;

        // This method is called when Document is changing, so need
        // to clear old TextEditor data.
        if (TextEditor != null)
        {
            TextEditor.OnDetach();
            TextEditor = null;
            if (_textView.TextContainer.TextView == _textView) _textView.TextContainer.TextView = null;
            _textView = null;
        }

        // Must be enabled - otherwise it won't be on the tree
        service?.Disable();

        // If new Document supports TextEditor, create one.
        // If the Document is already attached to TextEditor (TextSelection != null), 
        // do not create TextEditor for this instance of the viewer. (This situation may happen 
        // when the same instance of Document is attached to more than one viewer).
        textContainer = TextContainer;
        if (textContainer != null && TextEditorRenderScope != null && textContainer.TextSelection == null)
        {
            _textView = new MultiPageTextView(this, TextEditorRenderScope, textContainer);
            TextEditor = new TextEditor(textContainer, this, false)
            {
                IsReadOnly = !IsEditingEnabled,
                TextView = _textView
            };
            textContainer.TextView = _textView;
        }

        // Re-enable the service in order to register on the new TextView
        service?.Enable(service.Store);
    }

    private void HandlePrintCompleted(object sender, WritingCompletedEventArgs e)
    {
        CleanUpPrintOperation();
    }

    private void HandlePrintCancelled(object sender, WritingCancelledEventArgs e)
    {
        CleanUpPrintOperation();
    }

    private void HandlePaginationCompleted(object sender, EventArgs e)
    {
        // PaginationCompleted may invalidate following properties:
        //      - PageCount
        //      - CanGoToNextPage
        UpdateReadOnlyProperties(true, false);
    }

    private void HandlePaginationProgress(object sender, EventArgs e)
    {
        // PaginationProgress may invalidate following properties:
        //      - PageCount
        //      - CanGoToNextPage
        UpdateReadOnlyProperties(true, false);
    }

    private void HandleGetPageNumberCompleted(object sender, GetPageNumberCompletedEventArgs e)
    {
        BringIntoViewState bringIntoViewState;

        // At this point the Document's page count might have changed,
        // so update properties accordingly.
        UpdateReadOnlyProperties(true, false);

        if (_document != null && sender == _document.DocumentPaginator && e != null)
            if (!e.Cancelled && e.Error == null)
            {
                bringIntoViewState = e.UserState as BringIntoViewState;
                if (bringIntoViewState != null && bringIntoViewState.Source == this)
                    OnBringIntoView(bringIntoViewState.TargetObject, bringIntoViewState.TargetRect, e.PageNumber + 1);
            }
    }

    private void HandleRequestBringIntoView(RequestBringIntoViewEventArgs args)
    {
        DependencyObject child;
        DependencyObject parent;
        ContentPosition contentPosition;
        BringIntoViewState bringIntoViewState;
        DynamicDocumentPaginator documentPaginator;
        var targetRect = Rect.Empty;

        if (args != null && args.TargetObject != null && _document is DependencyObject)
        {
            // If the passed in object is a logical child of DocumentViewer's Document,
            // attempt to make it visible now.
            // Special case: TargetObject is the document itself. Then scroll to the top (page 1).
            // This supports navigating from baseURI#anchor to just baseURI.
            parent = _document as DependencyObject;
            if (args.TargetObject == _document)
            {
                OnGoToPageCommand(1);
                args.Handled = true; // Mark the event as handled.
            }
            else
            {
                // Verify if TargetObject is in fact a child of Document.
                child = args.TargetObject;
                while (child != null && child != parent)
                    // Skip elements in the control's template (if such exists) and 
                    // walk up logical tree to find if the focused element is within
                    // the document.
                    if (child is FrameworkElement fe && fe.TemplatedParent != null)
                        child = fe.TemplatedParent;
                    else
                        child = LogicalTreeHelper.GetParent(child);

                if (child != null)
                {
                    // Special case UIElements already connected to visual tree.
                    if (args.TargetObject is UIElement targetObject)
                        if (VisualTreeHelper.IsAncestorOf(this, targetObject))
                        {
                            targetRect = args.TargetRect;
                            if (targetRect.IsEmpty) targetRect = new Rect(targetObject.RenderSize);
                            var transform = targetObject.TransformToAncestor(this);
                            targetRect = transform.TransformBounds(targetRect);
                            targetRect.IntersectsWith(new Rect(RenderSize));
                        }

                    // If target is not already visible, bring appropriate page into view.
                    if (targetRect.IsEmpty)
                    {
                        // Get content position for given target.
                        documentPaginator = _document.DocumentPaginator as DynamicDocumentPaginator;
                        if (documentPaginator != null)
                        {
                            contentPosition = documentPaginator.GetObjectPosition(args.TargetObject);
                            if (contentPosition != null && contentPosition != ContentPosition.Missing)
                            {
                                // Asynchronously retrieve PageNumber for given ContentPosition.
                                bringIntoViewState = new BringIntoViewState(this, contentPosition, args.TargetObject,
                                    args.TargetRect);
                                documentPaginator.GetPageNumberAsync(contentPosition, bringIntoViewState);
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

    private void UpdateReadOnlyProperties(bool pageCountChanged, bool masterPageChanged)
    {
        if (pageCountChanged)
            SetValue(PageCountPropertyKey, _document != null ? _document.DocumentPaginator.PageCount : 0);

        var invalidateRequery = false;

        if (masterPageChanged)
        {
            var masterPageNumber = 0;
            DocumentPageView masterPageView;
            if (_document != null && PageViews.Count > 0)
            {
                masterPageView = GetMasterPageView();
                if (masterPageView != null) masterPageNumber = masterPageView.PageNumber + 1;
            }

            SetValue(MasterPageNumberPropertyKey, masterPageNumber);
            SetValue(CanGoToPreviousPagePropertyKey, MasterPageNumber > 1);

            invalidateRequery = true;
        }

        if (pageCountChanged || masterPageChanged)
        {
            var canGoToNextPage = false;
            if (_document != null)
                canGoToNextPage = MasterPageNumber < _document.DocumentPaginator.PageCount ||
                                  !_document.DocumentPaginator.IsPageCountValid;
            SetValue(CanGoToNextPagePropertyKey, canGoToNextPage);

            invalidateRequery = true;
        }

        if (invalidateRequery) CommandManager.InvalidateRequerySuggested();
    }

    private void ShiftPagesByOffset(int offset)
    {
        int index;
        if (offset != 0)
        {
            for (index = 0; index < PageViews.Count; index++) PageViews[index].PageNumber += offset;
            // Change of PageNumber property on DocumentPageViews will cause
            // invalidation of content represented by DocumentPageViews.
            OnMasterPageNumberChanged();
        }
    }

    private void SetFlags(bool value, Flags flags)
    {
        _flags = value ? _flags | flags : _flags & ~flags;
    }

    private bool CheckFlags(Flags flags)
    {
        return (_flags & flags) == flags;
    }

    private void DocumentChanged(IDocumentPaginatorSource oldDocument, IDocumentPaginatorSource newDocument)
    {
        DependencyObject doDocument;
        DynamicDocumentPaginator dynamicDocumentPaginator;
        _document = newDocument;

        // Cleanup state associated with the old document.
        if (oldDocument != null)
        {
            // If Document was added to logical tree of DocumentViewer before, remove it.
            if (CheckFlags(Flags.DocumentAsLogicalChild)) RemoveLogicalChild(oldDocument);
            // Unregister from PaginationProgress and PaginationCompleted events.
            dynamicDocumentPaginator = oldDocument.DocumentPaginator as DynamicDocumentPaginator;
            if (dynamicDocumentPaginator != null)
            {
                dynamicDocumentPaginator.PaginationProgress -= HandlePaginationProgress;
                dynamicDocumentPaginator.PaginationCompleted -= HandlePaginationCompleted;
                dynamicDocumentPaginator.GetPageNumberCompleted -= HandleGetPageNumberCompleted;
            }

            var depObj = oldDocument as DependencyObject;
            depObj?.ClearValue(PathNode.HiddenParentProperty);
        }

        // If DocumentViewer was created through style, then do not modify
        // the logical tree. Instead, set "core parent" for the Document.
        doDocument = _document as DependencyObject;
        if (doDocument != null && LogicalTreeHelper.GetParent(doDocument) != null && doDocument is ContentElement)
        {
            // Set the "core parent" back to us.
            ContentOperations.SetParent((ContentElement)doDocument, this);
            SetFlags(false, Flags.DocumentAsLogicalChild);
        }
        else
        {
            SetFlags(true, Flags.DocumentAsLogicalChild);
        }

        // Initialize state associated with the new document.
        if (_document != null)
        {
            // If Document should be part of DocumentViewer's logical tree, add it.
            if (CheckFlags(Flags.DocumentAsLogicalChild)) AddLogicalChild(_document);
            // Register for PaginationProgress and PaginationCompleted events.
            dynamicDocumentPaginator = _document.DocumentPaginator as DynamicDocumentPaginator;
            if (dynamicDocumentPaginator != null)
            {
                dynamicDocumentPaginator.PaginationProgress += HandlePaginationProgress;
                dynamicDocumentPaginator.PaginationCompleted += HandlePaginationCompleted;
                dynamicDocumentPaginator.GetPageNumberCompleted += HandleGetPageNumberCompleted;
            }

            // Setup DPs and processors for annotation handling.  If the service isn't already
            // enabled the processors will be registered by the service when it is enabled.
            var doc = _document as DependencyObject;
            if (_document is FixedDocument or FixedDocumentSequence)
            {
                // Clear properties that aren't needed for FixedDocument
                ClearValue(AnnotationService.DataIdProperty);
                // Setup service to look for FixedPages in the content
                AnnotationService.SetSubTreeProcessorId(this, FixedPageProcessor.Id);
                // Tell the content how to get to its parent DocumentViewer
                doc.SetValue(PathNode.HiddenParentProperty, this);
                // If the service is already registered, set it up for fixed content
                var service = AnnotationService.GetService(this);
                if (service != null)
                {
                    service.LocatorManager.RegisterSelectionProcessor(new FixedTextSelectionProcessor(),
                        typeof(TextRange));
                    service.LocatorManager.RegisterSelectionProcessor(new FixedTextSelectionProcessor(),
                        typeof(TextAnchor));
                }
            }
            else if (_document is FlowDocument flowDocument)
            {
                flowDocument.SetDpi(GetDpi());
                // Tell the content how to get to its parent DocumentViewer
                flowDocument.SetValue(PathNode.HiddenParentProperty, this);
                // If the service is already registered, set it up for fixed content
                var service = AnnotationService.GetService(this);
                if (service != null)
                {
                    service.LocatorManager.RegisterSelectionProcessor(new TextSelectionProcessor(), typeof(TextRange));
                    service.LocatorManager.RegisterSelectionProcessor(new TextSelectionProcessor(), typeof(TextAnchor));
                    service.LocatorManager.RegisterSelectionProcessor(new TextViewSelectionProcessor(),
                        typeof(DocumentViewerBase));
                }

                // Setup service to use DataID processor
                AnnotationService.SetDataId(this, "FlowDocument");
            }
            else
            {
                // Clear values that were set directly on the tree - only valid for Fixed or Flow Documents
                ClearValue(AnnotationService.SubTreeProcessorIdProperty);
                ClearValue(AnnotationService.DataIdProperty);
            }
        }

        // Document is also represented as Automation child. Need to invalidate peer to force update.
        var peer = UIElementAutomationPeer.FromElement(this) as DocumentViewerBaseAutomationPeer;
        peer?.InvalidatePeer();

        // Respond to Document change - update state that is affected by this change.
        OnDocumentChanged();
    }

    private void CleanUpPrintOperation()
    {
#if !DONOTREFPRINTINGASMMETA
        if (_documentWriter != null)
        {
            _documentWriter.WritingCompleted -= HandlePrintCompleted;
            _documentWriter.WritingCancelled -= HandlePrintCancelled;
            _documentWriter = null;

            // Since _documentWriter value is used to determine CanExecute state, we must invalidate that state.
            CommandManager.InvalidateRequerySuggested();
        }
#endif // DONOTREFPRINTINGASMMETA
    }


    private static void CreateCommandBindings()
    {
        ExecutedRoutedEventHandler executedHandler;
        CanExecuteRoutedEventHandler canExecuteHandler;

        // Create our generic ExecutedRoutedEventHandler.
        executedHandler = ExecutedRoutedEventHandler;
        // Create our generic QueryEnabledStatusHandler
        canExecuteHandler = CanExecuteRoutedEventHandler;

        // Command: NavigationCommands.PreviousPage
        CommandHelpers.RegisterCommandHandler(typeof(DocumentViewerBase), NavigationCommands.PreviousPage,
            executedHandler, canExecuteHandler); // no key gesture

        // Command: NavigationCommands.NextPage
        CommandHelpers.RegisterCommandHandler(typeof(DocumentViewerBase), NavigationCommands.NextPage,
            executedHandler, canExecuteHandler); // no key gesture

        // Command: NavigationCommands.FirstPage
        CommandHelpers.RegisterCommandHandler(typeof(DocumentViewerBase), NavigationCommands.FirstPage,
            executedHandler, canExecuteHandler); // no key gesture

        // Command: NavigationCommands.LastPage
        CommandHelpers.RegisterCommandHandler(typeof(DocumentViewerBase), NavigationCommands.LastPage,
            executedHandler, canExecuteHandler); // no key gesture

        // Command: NavigationCommands.GoToPage
        CommandHelpers.RegisterCommandHandler(typeof(DocumentViewerBase), NavigationCommands.GoToPage,
            executedHandler, canExecuteHandler); // no key gesture

        // Command: ApplicationCommands.Print
        CommandHelpers.RegisterCommandHandler(typeof(DocumentViewerBase), ApplicationCommands.Print,
            executedHandler, canExecuteHandler, new KeyGesture(Key.P, ModifierKeys.Control));

        // Command: ApplicationCommands.CancelPrint
        CommandHelpers.RegisterCommandHandler(typeof(DocumentViewerBase), ApplicationCommands.CancelPrint,
            executedHandler, canExecuteHandler); // no key gesture

        // Register editing command handlers - After our commands to let editor handle them first
        TextEditor.RegisterCommandHandlers(typeof(DocumentViewerBase), /*acceptsRichContent:*/true, /*readOnly:*/
            !IsEditingEnabled, /*registerEventListeners*/true);
    }

    private static void CanExecuteRoutedEventHandler(object target, CanExecuteRoutedEventArgs args)
    {
        var dv = target as DocumentViewerBase;
        Invariant.Assert(dv != null, "Target of CanExecuteRoutedEventHandler must be DocumentViewerBase.");
        Invariant.Assert(args != null, "args cannot be null.");

        // DocumentViewerBase is capable of execution of the majority of its commands.
        // Special rules:
        // a) Print command is enabled when Document is attached and printing is not in progress.
        // b) CancelPrint command is enabled only during printing.
        if (args.Command == ApplicationCommands.Print)
        {
            args.CanExecute = dv.Document != null && dv._documentWriter == null;
            args.Handled = true;
        }
        else if (args.Command == ApplicationCommands.CancelPrint)
        {
            args.CanExecute = dv._documentWriter != null;
        }
        else
        {
            args.CanExecute = true;
        }
    }

    private static void ExecutedRoutedEventHandler(object target, ExecutedRoutedEventArgs args)
    {
        var dv = target as DocumentViewerBase;
        Invariant.Assert(dv != null, "Target of ExecuteEvent must be DocumentViewerBase.");
        Invariant.Assert(args != null, "args cannot be null.");

        // Now we execute the method corresponding to the Command that fired this event;
        // each Command has its own protected virtual method that performs the operation
        // corresponding to the Command.
        if (args.Command == NavigationCommands.PreviousPage)
        {
            dv.OnPreviousPageCommand();
        }
        else if (args.Command == NavigationCommands.NextPage)
        {
            dv.OnNextPageCommand();
        }
        else if (args.Command == NavigationCommands.FirstPage)
        {
            dv.OnFirstPageCommand();
        }
        else if (args.Command == NavigationCommands.LastPage)
        {
            dv.OnLastPageCommand();
        }
        else if (args.Command == NavigationCommands.GoToPage)
        {
            // Ignore GoToPageCommand, if:
            //  a) there is no value for the page number.
            //  b) the value cannot be converted to Int32.
            if (args.Parameter != null)
            {
                var pageNumber = -1;
                try
                {
                    pageNumber = Convert.ToInt32(args.Parameter, CultureInfo.CurrentCulture);
                }
                catch (InvalidCastException)
                {
                }
                catch (OverflowException)
                {
                }
                catch (FormatException)
                {
                }

                if (pageNumber >= 0) dv.OnGoToPageCommand(pageNumber);
            }
        }
        else if (args.Command == ApplicationCommands.Print)
        {
            dv.OnPrintCommand();
        }
        else if (args.Command == ApplicationCommands.CancelPrint)
        {
            dv.OnCancelPrintCommand();
        }
        else
        {
            Invariant.Assert(false, "Command not handled in ExecutedRoutedEventHandler.");
        }
    }


    private static void HandleRequestBringIntoView(object sender, RequestBringIntoViewEventArgs args)
    {
        if (sender is not null and DocumentViewerBase) ((DocumentViewerBase)sender).HandleRequestBringIntoView(args);
    }

    private static void DocumentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        Invariant.Assert(d is not null and DocumentViewerBase);
        ((DocumentViewerBase)d).DocumentChanged((IDocumentPaginatorSource)e.OldValue,
            (IDocumentPaginatorSource)e.NewValue);

        // Since Document state is used to determine CanExecute state, we must invalidate that state.
        CommandManager.InvalidateRequerySuggested();
    }
    // accessible only through reflection.


    [Flags]
    private enum Flags
    {
        // free bit                 = 0x10,
        IsSelectionEnabled = 0x20, // Is text selection enabled.
        DocumentAsLogicalChild = 0x40 // Is Document part of logical tree.
    }

    private class BringIntoViewState
    {
        internal readonly DocumentViewerBase Source;
        internal readonly DependencyObject TargetObject;
        internal readonly Rect TargetRect;
        internal ContentPosition ContentPosition;

        internal BringIntoViewState(DocumentViewerBase source, ContentPosition contentPosition,
            DependencyObject targetObject, Rect targetRect)
        {
            Source = source;
            ContentPosition = contentPosition;
            TargetObject = targetObject;
            TargetRect = targetRect;
        }
    }
}