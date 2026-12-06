// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows.Annotations.Storage;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using MS.Internal;
using MS.Internal.Annotations;
using MS.Internal.Annotations.Anchoring;
using MS.Internal.Annotations.Component;
using MS.Internal.Documents;

namespace System.Windows.Annotations;

public sealed class AnnotationDocumentPaginator : DocumentPaginator
{
    // Store used to retrieve annotations from
    private readonly AnnotationStore _annotationStore;

    // FlowDirection to use when laying the annotations out
    private readonly FlowDirection _flowDirection;

    // Specifies whether the paginator is for fixed content
    private readonly bool _isFixedContent;

    // LocatorManager used to generate and resolve locators
    private readonly LocatorManager _locatorManager;

    // Document we are loading annotations for
    private readonly DocumentPaginator _originalPaginator;

    public AnnotationDocumentPaginator(DocumentPaginator originalPaginator, Stream annotationStore) : this(
        originalPaginator, new XmlStreamStore(annotationStore), FlowDirection.LeftToRight)
    {
    }

    public AnnotationDocumentPaginator(DocumentPaginator originalPaginator, Stream annotationStore,
        FlowDirection flowDirection) : this(originalPaginator, new XmlStreamStore(annotationStore), flowDirection)
    {
    }

    public AnnotationDocumentPaginator(DocumentPaginator originalPaginator, AnnotationStore annotationStore) : this(
        originalPaginator, annotationStore, FlowDirection.LeftToRight)
    {
    }

    public AnnotationDocumentPaginator(DocumentPaginator originalPaginator, AnnotationStore annotationStore,
        FlowDirection flowDirection)
    {
        _isFixedContent = originalPaginator is FixedDocumentPaginator or FixedDocumentSequencePaginator;

        if (!_isFixedContent && originalPaginator is not FlowDocumentPaginator)
            throw new ArgumentException(SR.OnlyFlowAndFixedSupported);

        _originalPaginator = originalPaginator;
        _annotationStore = annotationStore;
        _locatorManager = new LocatorManager(_annotationStore);
        _flowDirection = flowDirection;

        // Register for events
        _originalPaginator.GetPageCompleted += HandleGetPageCompleted;
        _originalPaginator.ComputePageCountCompleted += HandleComputePageCountCompleted;
        _originalPaginator.PagesChanged += HandlePagesChanged;
    }


    public override bool IsPageCountValid => _originalPaginator.IsPageCountValid;

    public override int PageCount => _originalPaginator.PageCount;

    public override Size PageSize
    {
        get => _originalPaginator.PageSize;
        set => _originalPaginator.PageSize = value;
    }

    public override IDocumentPaginatorSource Source => _originalPaginator.Source;


    public override DocumentPage GetPage(int pageNumber)
    {
        var documentPage = _originalPaginator.GetPage(pageNumber);

        if (documentPage != DocumentPage.Missing)
            documentPage = ComposePageWithAnnotationVisuals(pageNumber, documentPage);

        return documentPage;
    }

    public override void GetPageAsync(int pageNumber, object userState)
    {
        _originalPaginator.GetPageAsync(pageNumber, userState);
    }

    public override void ComputePageCount()
    {
        _originalPaginator.ComputePageCount();
    }

    public override void ComputePageCountAsync(object userState)
    {
        _originalPaginator.ComputePageCountAsync(userState);
    }

    public override void CancelAsync(object userState)
    {
        _originalPaginator.CancelAsync(userState);
    }


    private void HandleGetPageCompleted(object sender, GetPageCompletedEventArgs e)
    {
        // If no errors, not cancelled, and page isn't missing, create a new page
        // with annotations and create a new event args for that page.
        if (!e.Cancelled && e.Error == null && e.DocumentPage != DocumentPage.Missing)
        {
            // Since we can't change the page the args is holding we create a new
            // args object with the page we produce.
            var documentPage = ComposePageWithAnnotationVisuals(e.PageNumber, e.DocumentPage);

            e = new GetPageCompletedEventArgs(documentPage, e.PageNumber, e.Error, e.Cancelled, e.UserState);
        }

        // Fire the event
        OnGetPageCompleted(e);
    }

    private void HandleComputePageCountCompleted(object sender, AsyncCompletedEventArgs e)
    {
        // Fire the event
        OnComputePageCountCompleted(e);
    }

    private void HandlePagesChanged(object sender, PagesChangedEventArgs e)
    {
        // Fire the event
        OnPagesChanged(e);
    }

    private DocumentPage ComposePageWithAnnotationVisuals(int pageNumber, DocumentPage page)
    {
        // Need to store these because our current highlight mechanism
        // causes the page to be disposed
        var tempSize = page.Size;

        AdornerDecorator decorator = new()
        {
            FlowDirection = _flowDirection
        };
        DocumentPageView dpv = new()
        {
            UseAsynchronousGetPage = false,
            DocumentPaginator = _originalPaginator,
            PageNumber = pageNumber
        };
        decorator.Child = dpv;

        // Arrange the first time to get the DPV setup right
        decorator.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        decorator.Arrange(new Rect(decorator.DesiredSize));
        decorator.UpdateLayout();

        // Create a new one for each page because it keeps a cache of annotation components
        // and we don't want to be holding them in memory once the page is no longer used
        AnnotationComponentManager manager = new(null);

        // Setup DPs and processors for annotation handling.  If the service isn't already
        // enabled the processors will be registered by the service when it is enabled.
        if (_isFixedContent)
        {
            // Setup service to look for FixedPages in the content
            AnnotationService.SetSubTreeProcessorId(decorator, FixedPageProcessor.Id);
            // If the service is already registered, set it up for fixed content
            _locatorManager.RegisterSelectionProcessor(new FixedTextSelectionProcessor(), typeof(TextRange));
        }
        else
        {
            // Setup up an initial DataId used to identify the document
            AnnotationService.SetDataId(decorator, "FlowDocument");
            _locatorManager.RegisterSelectionProcessor(new TextViewSelectionProcessor(), typeof(DocumentPageView));
            // Setup the selection processor, pre-targeting it at a specific DocumentPageView
            TextSelectionProcessor textSelectionProcessor = new();
            textSelectionProcessor.SetTargetDocumentPageView(dpv);
            _locatorManager.RegisterSelectionProcessor(textSelectionProcessor, typeof(TextRange));
        }

        // Get attached annotations for the page
        var attachedAnnotations = ProcessAnnotations(dpv);

        // Now make sure they have a visual component added to the DPV via the component manager
        foreach (var attachedAnnotation in attachedAnnotations)
            if (attachedAnnotation.AttachmentLevel is not AttachmentLevel.Unresolved and not AttachmentLevel.Incomplete)
                manager.AddAttachedAnnotation(attachedAnnotation, false);

        // Update layout a second time to get the annotations layed out correctly
        decorator.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        decorator.Arrange(new Rect(decorator.DesiredSize));
        decorator.UpdateLayout();

        /*          Look into using the VisualBrush in order to get a dead page instead of a live one...
                    VisualBrush visualBrush = new VisualBrush(decorator);
                    Rectangle rectangle = new Rectangle();
                    rectangle.Fill = visualBrush;
                    rectangle.Margin = new Thickness(0);
        */

        return new AnnotatedDocumentPage(page, decorator, tempSize, new Rect(tempSize), new Rect(tempSize));
    }

    private IList<IAttachedAnnotation> ProcessAnnotations(DocumentPageView dpv)
    {
        ArgumentNullException.ThrowIfNull(dpv);

        IList<IAttachedAnnotation> attachedAnnotations = new List<IAttachedAnnotation>();
        var locators = _locatorManager.GenerateLocators(dpv);
        if (locators.Count > 0)
        {
            // LocatorBases for a single node should always be Locators
            var lists = new ContentLocator[locators.Count];
            locators.CopyTo(lists, 0);

            var annotations = _annotationStore.GetAnnotations(lists[0]);

            foreach (ContentLocator locator in locators)
                if (locator.Parts[^1].NameValuePairs.ContainsKey(TextSelectionProcessor.IncludeOverlaps))
                    locator.Parts.RemoveAt(locator.Parts.Count - 1);

            foreach (var annotation in annotations)
            foreach (var anchor in annotation.Anchors)
            foreach (var locator in anchor.ContentLocators)
            {
                var attachedAnchor = _locatorManager.FindAttachedAnchor(dpv, lists, locator, out var attachmentLevel);

                if (attachmentLevel != AttachmentLevel.Unresolved)
                {
                    Invariant.Assert(VisualTreeHelper.GetChildrenCount(dpv) == 1,
                        "DocumentPageView has no visual children.");
                    var firstElement = VisualTreeHelper.GetChild(dpv, 0);

                    attachedAnnotations.Add(new AttachedAnnotation(_locatorManager, annotation, anchor, attachedAnchor,
                        attachmentLevel, firstElement as DocumentPageHost));

                    // Only process one locator per resource
                    break;
                }
            }
        }

        return attachedAnnotations;
    }


    private class AnnotatedDocumentPage : DocumentPage, IContentHost
    {
        // DocumentPage being wrapped by this DocumentPage
        private readonly IContentHost _basePage;

        public AnnotatedDocumentPage(DocumentPage basePage, Visual visual, Size pageSize, Rect bleedBox,
            Rect contentBox)
            : base(visual, pageSize, bleedBox, contentBox)
        {
            _basePage = basePage as IContentHost;
        }

        public IEnumerator<IInputElement> HostedElements
        {
            get
            {
                if (_basePage != null) return _basePage.HostedElements;

                return new HostedElements([]);
            }
        }

        public ReadOnlyCollection<Rect> GetRectangles(ContentElement child)
        {
            if (_basePage != null) return _basePage.GetRectangles(child);

            return [];
        }

        public IInputElement InputHitTest(Point point)
        {
            if (_basePage != null) return _basePage.InputHitTest(point);

            return null;
        }

        public void OnChildDesiredSizeChanged(UIElement child)
        {
            _basePage?.OnChildDesiredSizeChanged(child);
        }
    }
}