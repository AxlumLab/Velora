// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.IO.Packaging;
using System.Net;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Documents.DocumentStructures;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Navigation;
using System.Windows.Threading;
using MS.Internal;
using MS.Internal.Annotations.Component;
using MS.Internal.Documents;
using MS.Internal.IO.Packaging;
// DoubleUtil
// Dispatcher
// AutomationPeer
// Visual
// IAddChild, ContentPropertyAttribute
// DesignerSerializationVisibility
using PackUriHelper = System.IO.Packaging.PackUriHelper;
using Path = System.Windows.Shapes.Path;

//
// Description:
//      Implements the FixedDocument element
//
// FixedPage changes.mht

namespace System.Windows.Documents;

[ContentProperty("Pages")]
public class FixedDocument : FrameworkContentElement, IDocumentPaginatorSource, IAddChildInternal, IServiceProvider,
    IFixedNavigate, IUriContext
{
    private const string _structureRelationshipName = "http://schemas.microsoft.com/xps/2005/06/documentstructure";
    private const string _storyFragmentsRelationshipName = "http://schemas.microsoft.com/xps/2005/06/storyfragments";

    public static readonly DependencyProperty PrintTicketProperty
        = DependencyProperty.RegisterAttached("PrintTicket", typeof(object), typeof(FixedDocument),
            new FrameworkPropertyMetadata((object)null));

    private static readonly ContentType _storyFragmentsContentType =
        new("application/vnd.ms-package.xps-storyfragments+xml");

    private static readonly ContentType _documentStructureContentType =
        new("application/vnd.ms-package.xps-documentstructure+xml");

    // Caches the UIElement's DependencyObjectType
    private static DependencyObjectType UIElementType = DependencyObjectType.FromSystemTypeInternal(typeof(UIElement));


    private IDictionary<object, GetPageAsyncRequest> _asyncOps;
    private FixedTextContainer _fixedTextContainer;
    private bool _navigateAfterPagination;
    private string _navigateFragment;
    private double _pageHeight = 11 * 96.0d; // default page size
    private double _pageWidth = 8.5 * 96.0d;
    private FixedDocumentPaginator _paginator;
    private PageContent _partialPage; // the current partially loaded page.
    private IList<PageContent> _pendingPages;
    private RubberbandSelector _rubberbandSelector;


    static FixedDocument()
    {
        FocusableProperty.OverrideMetadata(typeof(FixedDocument), new FrameworkPropertyMetadata(true));
        NavigationService.NavigationServiceProperty.OverrideMetadata(
            typeof(FixedDocument),
            new FrameworkPropertyMetadata(FixedHyperLink.OnNavigationServiceChanged));
    }

    public FixedDocument()
    {
        _Init();
    }

    internal NavigationService NavigationService
    {
        get => (NavigationService)GetValue(NavigationService.NavigationServiceProperty);
        set => SetValue(NavigationService.NavigationServiceProperty, value);
    }


    protected internal override IEnumerator LogicalChildren =>
        //                 this.Dispatcher.VerifyAccess();
        Pages.GetEnumerator();

    internal bool IsPageCountValid => IsInitialized;

    internal int PageCount => Pages.Count;

    internal Size PageSize
    {
        get => new(_pageWidth, _pageHeight);
        set
        {
            _pageWidth = value.Width;
            _pageHeight = value.Height;
        }
    }

    internal bool HasExplicitStructure { get; private set; }


    //-------------------------------------------------------------- ------
    //
    // Public Properties
    //


    [DesignerSerializationVisibilityAttribute(DesignerSerializationVisibility.Content)]
    public PageContentCollection Pages { get; private set; }

    public object PrintTicket
    {
        get
        {
            var printTicket = GetValue(PrintTicketProperty);
            return printTicket;
        }
        set => SetValue(PrintTicketProperty, value);
    }


    // expose the hosted FixedContainer
    internal FixedTextContainer FixedContainer
    {
        get
        {
            if (_fixedTextContainer == null)
            {
                _fixedTextContainer = new FixedTextContainer(this);
                _fixedTextContainer.Highlights.Changed += OnHighlightChanged;
            }

            return _fixedTextContainer;
        }
    }

    internal Dictionary<FixedPage, ArrayList> Highlights { get; private set; }

    internal DocumentReference DocumentReference { get; set; }

    void IAddChild.AddChild(object value)
    {
        ArgumentNullException.ThrowIfNull(value);

        //             Dispatcher.VerifyAccess();


        if (value is not PageContent fp)
            throw new ArgumentException(SR.Format(SR.UnexpectedParameterType, value.GetType(), typeof(PageContent)),
                nameof(value));

        if (fp.IsInitialized)
        {
            Pages.Add(fp);
        }
        else
        {
            DocumentsTrace.FixedFormat.FixedDocument.Trace($"Page {Pages.Count} Deferred");
            if (_partialPage == null)
            {
                _partialPage = fp;
                _partialPage.ChangeLogicalParent(this);
                _partialPage.Initialized += OnPageLoaded;
            }
            else
            {
                throw new InvalidOperationException(SR.PrevoiusPartialPageContentOutstanding);
            }
        }
    }

    void IAddChild.AddText(string text)
    {
        XamlSerializerUtil.ThrowIfNonWhiteSpaceInAddText(text, this);
    }


    public DocumentPaginator DocumentPaginator => _paginator;

    void IFixedNavigate.NavigateAsync(string elementID)
    {
        if (IsPageCountValid)
        {
            FixedHyperLink.NavigateToElement(this, elementID);
        }
        else
        {
            _navigateAfterPagination = true;
            _navigateFragment = elementID;
        }
    }

    UIElement IFixedNavigate.FindElementByID(string elementID, out FixedPage rootFixedPage)
    {
        UIElement uiElementRet = null;
        rootFixedPage = null;

        if (char.IsDigit(elementID[0]))
        {
            //
            //We convert string to a page number here.
            //
            var pageNumber = Convert.ToInt32(elementID, CultureInfo.InvariantCulture);

            //
            // Metro defines all external page are 1 based. All internals are 0 based.
            //
            pageNumber--;

            uiElementRet = GetFixedPage(pageNumber);
            rootFixedPage = GetFixedPage(pageNumber);
        }
        else
        {
            //
            // We need iterate through the PageContentCollect first.
            //
            var pc = Pages;
            PageContent pageContent;
            FixedPage fixedPage;

            for (int i = 0, n = pc.Count; i < n; i++)
            {
                pageContent = pc[i];
                //
                // If PageStream is non null, it is not PPS. Otherwise, need to check LinkTargets collection
                // of PageContent
                //
                if (pageContent.PageStream != null)
                {
                    fixedPage = GetFixedPage(i);
                    if (fixedPage != null)
                    {
                        uiElementRet = ((IFixedNavigate)fixedPage).FindElementByID(elementID, out rootFixedPage);
                        if (uiElementRet != null) break;
                    }
                }
                else
                {
                    if (pageContent.ContainsID(elementID))
                    {
                        fixedPage = GetFixedPage(i);
                        if (fixedPage != null)
                        {
                            uiElementRet = ((IFixedNavigate)fixedPage).FindElementByID(elementID, out rootFixedPage);
                            uiElementRet ??= fixedPage;
                            //
                            // we always break here because pageContent include the named fragment
                            //
                            break;
                        }
                    }
                }
            }
        }

        return uiElementRet;
    }


    object IServiceProvider.GetService(Type serviceType)
    {
        //             Dispatcher.VerifyAccess();
        ArgumentNullException.ThrowIfNull(serviceType);

        if (serviceType == typeof(ITextContainer)) return FixedContainer;

        if (serviceType == typeof(RubberbandSelector))
        {
            // create this on demand, but not through the property, only through the
            // service, so it is only created when it's actually used
            _rubberbandSelector ??= new RubberbandSelector();
            return _rubberbandSelector;
        }

        return null;
    }

    Uri IUriContext.BaseUri
    {
        get => (Uri)GetValue(BaseUriHelper.BaseUriProperty);
        set => SetValue(BaseUriHelper.BaseUriProperty, value);
    }


    internal DocumentPage GetPage(int pageNumber)
    {
        DocumentsTrace.FixedFormat.IDF.Trace($"IDP.GetPage({pageNumber})");

        // Make sure that the call is in the right context.
        //             Dispatcher.VerifyAccess();

        // Page number cannot be negative.
        if (pageNumber < 0) throw new ArgumentOutOfRangeException(nameof(pageNumber), SR.IDPNegativePageNumber);

        if (pageNumber < Pages.Count)
        {
            //
            // If we are not out of bound, try next page
            //
            var page = SyncGetPage(pageNumber, false /*forceReload*/);

            if (page == null) return DocumentPage.Missing;

            Debug.Assert(page != null);
            var fixedSize = ComputePageSize(page);

            // Always measure with fixed size instead of using constraint
            FixedDocumentPage dp = new(this, page, fixedSize, pageNumber);

            page.Measure(fixedSize);
            page.Arrange(new Rect(new Point(), fixedSize));

            return dp;
        }

        return DocumentPage.Missing;
    }

    internal void GetPageAsync(int pageNumber, object userState)
    {
        DocumentsTrace.FixedFormat.IDF.Trace($"IDP.GetPageAsync({pageNumber}, {userState})");

        // Make sure that the call is in the right context.
        //             Dispatcher.VerifyAccess();

        // Page number cannot be negative.
        if (pageNumber < 0) throw new ArgumentOutOfRangeException(nameof(pageNumber), SR.IDPNegativePageNumber);

        ArgumentNullException.ThrowIfNull(userState);

        if (pageNumber < Pages.Count)
        {
            var pc = Pages[pageNumber];

            // Add to outstanding AsyncOp list
            GetPageAsyncRequest asyncRequest = new(pc, pageNumber, userState);
            _asyncOps[userState] = asyncRequest;

            DispatcherOperationCallback queueTask = GetPageAsyncDelegate;
            Dispatcher.BeginInvoke(DispatcherPriority.Background, queueTask, asyncRequest);
        }
        else
        {
            _NotifyGetPageAsyncCompleted(DocumentPage.Missing, pageNumber, null, false, userState);
        }
    }

    internal int GetPageNumber(ContentPosition contentPosition)
    {
        //             Dispatcher.VerifyAccess();

        ArgumentNullException.ThrowIfNull(contentPosition);

        if (contentPosition is not FixedTextPointer fixedTextPointer)
            throw new ArgumentException(SR.IDPInvalidContentPosition);

        return fixedTextPointer.FixedTextContainer.GetPageNumber(fixedTextPointer);
    }

    internal void CancelAsync(object userState)
    {
        DocumentsTrace.FixedFormat.IDF.Trace($"IDP.GetPageAsyncCancel([{userState}])");
        //             Dispatcher.VerifyAccess();

        ArgumentNullException.ThrowIfNull(userState);

        if (_asyncOps.TryGetValue(userState, out var asyncRequest))
            if (asyncRequest != null)
            {
                asyncRequest.Cancelled = true;
                asyncRequest.PageContent.GetPageRootAsyncCancel();
            }
    }

    internal ContentPosition GetObjectPosition(object o)
    {
        ArgumentNullException.ThrowIfNull(o);


        if (o is not DependencyObject element) throw new ArgumentException(SR.FixedDocumentExpectsDependencyObject);
        DocumentsTrace.FixedFormat.IDF.Trace($"IDF.GetContentPositionForElement({element})");
        // Make sure that the call is in the right context.
        //             Dispatcher.VerifyAccess();


        // walk up the logical parent chain to find the containing page
        FixedPage fixedPage = null;
        var pageIndex = -1;
        if (element != this)
        {
            var el = element;
            while (el != null)
            {
                fixedPage = el as FixedPage;

                if (fixedPage != null)
                {
                    pageIndex = GetIndexOfPage(fixedPage);
                    if (pageIndex >= 0) break;
                    el = fixedPage.Parent;
                }
                else
                {
                    el = LogicalTreeHelper.GetParent(el);
                }
            }
        }
        else if (Pages.Count > 0)
        {
            // if FixedDocument is requested, return ContentPosition for the first page.
            pageIndex = 0;
        }

        // get FixedTextPointer for element or page index
        FixedTextPointer fixedTextPointer = null;
        if (pageIndex >= 0)
        {
            FixedPosition fixedPosition;
            FlowPosition flowPosition = null;
            var p = element as Path;
            if (element is Glyphs || element is Image || (p != null && p.Fill is ImageBrush))
            {
                fixedPosition = new FixedPosition(fixedPage.CreateFixedNode(pageIndex, (UIElement)element), 0);
                flowPosition = FixedContainer.FixedTextBuilder.CreateFlowPosition(fixedPosition);
            }

            flowPosition ??= FixedContainer.FixedTextBuilder.GetPageStartFlowPosition(pageIndex);
            fixedTextPointer = new FixedTextPointer(true, LogicalDirection.Forward, flowPosition);
        }

        return fixedTextPointer ?? ContentPosition.Missing;
    }


    internal ContentPosition GetPagePosition(DocumentPage page)
    {
        if (page is not FixedDocumentPage docPage) return ContentPosition.Missing;
        return docPage.ContentPosition;
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new DocumentAutomationPeer(this);
    }


    internal int GetIndexOfPage(FixedPage p)
    {
        var pc = Pages;
        for (int i = 0, n = pc.Count; i < n; i++)
            if (pc[i].IsOwnerOf(p))
                return i;

        return -1;
    }


    internal bool IsValidPageIndex(int index)
    {
        return index >= 0 && index < Pages.Count;
    }


    // Check index before trying to load page
    internal FixedPage SyncGetPageWithCheck(int index)
    {
        if (IsValidPageIndex(index)) return SyncGetPage(index, false /*forceReload*/);
        DocumentsTrace.FixedFormat.FixedDocument.Trace($"SyncGetPageWithCheck {index} is invalid page");
        return null;
    }


    // Assumes index is valid
    internal FixedPage SyncGetPage(int index, bool forceReload)
    {
        DocumentsTrace.FixedFormat.FixedDocument.Trace($"SyncGetPage {index}");
        Debug.Assert(IsValidPageIndex(index));

        var pc = Pages;
        FixedPage fp;

        try
        {
            fp = pc[index].GetPageRoot(forceReload);
        }
        catch (Exception e)
        {
            if (e is InvalidOperationException or ApplicationException)
            {
                ApplicationException ae = new(string.Format(CultureInfo.CurrentCulture, SR.ExceptionInGetPage, index),
                    e);
                throw ae;
            }

            throw;
        }

        return fp;
    }

    internal void OnPageContentAppended(int index)
    {
        FixedContainer.FixedTextBuilder.AddVirtualPage();

        _paginator.NotifyPaginationProgress(new PaginationProgressEventArgs(index, 1));

        if (IsInitialized) _paginator.NotifyPagesChanged(new PagesChangedEventArgs(index, 1));
    }

    //
    // Make sure page has its width and height.
    // If absoluteOnly is specified, it will overwrite relative size specified
    // on page with default page size.
    //
    internal void EnsurePageSize(FixedPage fp)
    {
        Debug.Assert(fp != null);

        var width = fp.Width;

        if (double.IsNaN(width)) fp.Width = _pageWidth;

        var height = fp.Height;

        if (double.IsNaN(height)) fp.Height = _pageHeight;
    }

    // Note: This code is specifically written for PageViewer.
    // Once PageViewer get away from inquring page size before
    // displaying page, we should remove this function.
    internal bool GetPageSize(ref Size pageSize, int pageNumber)
    {
        DocumentsTrace.FixedFormat.FixedDocument.Trace($"GetPageSize {pageNumber}");
        if (pageNumber < Pages.Count)
        {
            // NOTE: it is wrong to call this method when page is outstanding.
            // Unfortunately PageViewer + DocumentPaginator still is dependent on
            // PageSize, so have to avoid throwing exception in this situation.

            FixedPage p = null;
            if (!_pendingPages.Contains(Pages[pageNumber]))
                p = SyncGetPage(pageNumber, false /*forceReload*/);
#if DEBUG
            else
                DocumentsTrace.FixedFormat.FixedDocument.Trace(
                    $"====== GetPageSize {pageNumber}  Warning sync call made while async outstanding =====");
#endif


            // ComputePageSize will return appropriate value for null page
            pageSize = ComputePageSize(p);

            return true;
        }

        return false;
    }


    //
    // Get absolute page size. If relative page size is specified
    // in the page, it will be overwritten by default page size,
    // which is absolute size.
    //
    internal Size ComputePageSize(FixedPage fp)
    {
        if (fp == null) return new Size(_pageWidth, _pageHeight);
        EnsurePageSize(fp);
        return new Size(fp.Width, fp.Height);
    }


    private void _Init()
    {
        _paginator = new FixedDocumentPaginator(this);
        Pages = new PageContentCollection(this);
        Highlights = new Dictionary<FixedPage, ArrayList>();
        _asyncOps = new Dictionary<object, GetPageAsyncRequest>();
        _pendingPages = new List<PageContent>();
        HasExplicitStructure = false;
        Initialized += OnInitialized;
    }


    private void OnInitialized(object sender, EventArgs e)
    {
        if (_navigateAfterPagination)
        {
            FixedHyperLink.NavigateToElement(this, _navigateFragment);
            _navigateAfterPagination = false;
        }

        //Currently we don't load the DocumentStructure part
        //At least we need to validate if it's there
        ValidateDocStructure();

        if (PageCount > 0)
        {
            var docPage = GetPage(0);
            if (docPage != null)
                if (docPage.Visual is FixedPage page)
                    Language = page.Language;
        }

        _paginator.NotifyPaginationCompleted(e);
    }

    internal void ValidateDocStructure()
    {
        var baseUri = BaseUriHelper.GetBaseUri(this);

        if (baseUri.Scheme.Equals(PackUriHelper.UriSchemePack, StringComparison.OrdinalIgnoreCase))
            // avoid the case of pack://application,,,
            if (!baseUri.Host.Equals(BaseUriHelper.PackAppBaseUri.Host) &&
                !baseUri.Host.Equals(BaseUriHelper.SiteOfOriginBaseUri.Host))
            {
                var structureUri = GetStructureUriFromRelationship(baseUri, _structureRelationshipName);
                if (structureUri != null)
                {
                    ValidateAndLoadPartFromAbsoluteUri(structureUri, true, "DocumentStructure", out var mimeType);
                    if (!_documentStructureContentType.AreTypeAndSubTypeEqual(mimeType))
                        throw new FileFormatException(SR.InvalidDSContentType);
                    HasExplicitStructure = true;
                }
            }
    }


    internal static StoryFragments GetStoryFragments(FixedPage fixedPage)
    {
        object o = null;

        var baseUri = BaseUriHelper.GetBaseUri(fixedPage);

        if (baseUri.Scheme.Equals(PackUriHelper.UriSchemePack, StringComparison.OrdinalIgnoreCase))
            // avoid the case of pack://application,,,
            if (!baseUri.Host.Equals(BaseUriHelper.PackAppBaseUri.Host) &&
                !baseUri.Host.Equals(BaseUriHelper.SiteOfOriginBaseUri.Host))
            {
                var structureUri = GetStructureUriFromRelationship(baseUri, _storyFragmentsRelationshipName);

                if (structureUri != null)
                {
                    o = ValidateAndLoadPartFromAbsoluteUri(structureUri, false, null, out var mimeType);
                    if (!_storyFragmentsContentType.AreTypeAndSubTypeEqual(mimeType))
                        throw new FileFormatException(SR.InvalidSFContentType);
                    if (o is not StoryFragments) throw new FileFormatException(SR.InvalidStoryFragmentsMarkup);
                }
            }

        return o as StoryFragments;
    }


    private static object ValidateAndLoadPartFromAbsoluteUri(Uri AbsoluteUriDoc, bool validateOnly, string rootElement,
        out ContentType mimeType)
    {
        mimeType = null;
        Stream pageStream = null;
        object o = null;

        try
        {
            pageStream = WpfWebRequestHelper.CreateRequestAndGetResponseStream(AbsoluteUriDoc, out mimeType);

            ParserContext pc = new()
            {
                BaseUri = AbsoluteUriDoc
            };

            XpsValidatingLoader loader = new();
            if (validateOnly)
                loader.Validate(pageStream, null, pc, mimeType, rootElement);
            else
                o = loader.Load(pageStream, null, pc, mimeType);
        }
        catch (Exception e)
        {
            //System.Net.WebException will be thrown when the document structure does not exist in a non-container
            //and System.InvalidOperation will be thrown when calling Package.GetPart() in a container.
            //We ignore these but all others need to be rethrown
            if (e is not (WebException or InvalidOperationException)) throw;
        }

        return o;
    }

    private static Uri GetStructureUriFromRelationship(Uri contentUri, string relationshipName)
    {
        Uri absTargetUri = null;
        if (contentUri != null && relationshipName != null)
        {
            var partUri = PackUriHelper.GetPartUri(contentUri);
            if (partUri != null)
            {
                var packageUri = PackUriHelper.GetPackageUri(contentUri);
                var package = PreloadedPackages.GetPackage(packageUri);

                package ??= PackageStore.GetPackage(packageUri);

                if (package != null)
                {
                    var part = package.GetPart(partUri);
                    var resources = part.GetRelationshipsByType(relationshipName);

                    Uri targetUri = null;
                    foreach (var relationShip in resources)
                        targetUri = PackUriHelper.ResolvePartUri(partUri, relationShip.TargetUri);

                    if (targetUri != null) absTargetUri = PackUriHelper.Create(packageUri, targetUri);
                }
            }
        }

        return absTargetUri;
    }

    private void OnPageLoaded(object sender, EventArgs e)
    {
        var pc = (PageContent)sender;
        if (pc == _partialPage)
        {
            DocumentsTrace.FixedFormat.FixedDocument.Trace($"Loaded Page {Pages.Count}");
            _partialPage.Initialized -= OnPageLoaded;
            Pages.Add(_partialPage);
            _partialPage = null;
        }
    }

    internal FixedPage GetFixedPage(int pageNumber)
    {
        FixedPage fp = null;
        if (GetPage(pageNumber) is FixedDocumentPage fdp && fdp != DocumentPage.Missing) fp = fdp.FixedPage;
        return fp;
    }

    private void OnHighlightChanged(object sender, HighlightChangedEventArgs args)
    {
        Debug.Assert(sender != null);
        Debug.Assert(args != null);
        Debug.Assert(args.Ranges != null);

        DocumentsTrace.FixedTextOM.Highlight.Trace($"HightlightMoved From {0}-{0} To {0}-{0}");
        Debug.Assert(args.Ranges.Count > 0 && args.Ranges[0].Start.CompareTo(args.Ranges[0].End) < 0);

        // REVIEW:benwest:7/9/2004: This code is reseting the entire highlight data structure
        // on every highlight delta, which scales horribly.  It should be possible
        // to make incremental changes as new deltas arrive.

        // Add new highlights, if any
        ITextContainer tc = FixedContainer;
        Highlights highlights = null;

        // If this document is part of a FixedDocumentSequence, we should use
        // the highlights that have been set on the sequence.
        if (Parent is FixedDocumentSequence parent)
            highlights = parent.TextContainer.Highlights;
        else
            highlights = FixedContainer.Highlights;

        StaticTextPointer highlightTransitionPosition;
        StaticTextPointer highlightRangeStart;
        object selected;

        //Find out if any highlights have been removed. We need to invalidate those pages
        List<FixedPage> oldHighlightPages = new();
        foreach (var page in Highlights.Keys) oldHighlightPages.Add(page);

        Highlights.Clear();

        highlightTransitionPosition = tc.CreateStaticPointerAtOffset(0);

        while (true)
        {
            // Move to the next highlight start.
            if (!highlights.IsContentHighlighted(highlightTransitionPosition, LogicalDirection.Forward))
            {
                highlightTransitionPosition =
                    highlights.GetNextHighlightChangePosition(highlightTransitionPosition, LogicalDirection.Forward);

                // No more highlights?
                if (highlightTransitionPosition.IsNull)
                    break;
            }

            // highlightTransitionPosition is at the start of a new highlight run.
            // Get the highlight data.
            // NB: this code only recognizes typeof(TextSelection) + AnnotationHighlight.
            // We should add code here to handle other properties: foreground/background/etc.
            selected = highlights.GetHighlightValue(highlightTransitionPosition, LogicalDirection.Forward,
                typeof(TextSelection));

            // Save the start position and find the end.
            highlightRangeStart = highlightTransitionPosition;

            //placeholder for highlight type
            var fixedHighlightType = FixedHighlightType.None;
            Brush foreground = null;
            Brush background = null;

            // Store the highlight.
            if (selected != DependencyProperty.UnsetValue)
            {
                //find next TextSelection change.
                //This is to skip AnnotationHighlight
                //change positions, since Annotation Highlight is invisible under TextSelection
                do
                {
                    highlightTransitionPosition =
                        highlights.GetNextHighlightChangePosition(highlightTransitionPosition,
                            LogicalDirection.Forward);
                    Debug.Assert(!highlightTransitionPosition.IsNull, "Highlight start not followed by highlight end!");
                } while (highlights.GetHighlightValue(highlightTransitionPosition, LogicalDirection.Forward,
                             typeof(TextSelection)) != DependencyProperty.UnsetValue);

                fixedHighlightType = FixedHighlightType.TextSelection;
                foreground = null;
                background = null;
            }
            else
            {
                //look for annotation highlight
                if (highlights.GetHighlightValue(highlightRangeStart,
                        LogicalDirection.Forward,
                        typeof(HighlightComponent)) is AnnotationHighlightLayer.HighlightSegment highlightSegment)
                {
                    //this is a visible annotation highlight
                    highlightTransitionPosition =
                        highlights.GetNextHighlightChangePosition(highlightTransitionPosition,
                            LogicalDirection.Forward);
                    Debug.Assert(!highlightTransitionPosition.IsNull, "Highlight start not followed by highlight end!");
                    fixedHighlightType = FixedHighlightType.AnnotationHighlight;
                    background = highlightSegment.Fill;
                }
            }

            //generate fixed highlight if a highlight was has been found
            if (fixedHighlightType != FixedHighlightType.None)
                FixedContainer.GetMultiHighlights(
                    (FixedTextPointer)highlightRangeStart.CreateDynamicTextPointer(LogicalDirection.Forward),
                    (FixedTextPointer)highlightTransitionPosition.CreateDynamicTextPointer(LogicalDirection.Forward),
                    Highlights, fixedHighlightType, foreground, background);
        }

        List<int> dirtyPages = new();
        var ranges = args.Ranges;

        // Find the dirty page
        for (var i = 0; i < ranges.Count; i++)
        {
            var textSegment = ranges[i];
            var startPage = FixedContainer.GetPageNumber(textSegment.Start);
            var endPage = FixedContainer.GetPageNumber(textSegment.End);

            for (var count = startPage; count <= endPage; count++)
                if (dirtyPages.IndexOf(count) < 0)
                    dirtyPages.Add(count);
        }

        var newHighlightPages = Highlights.Keys as ICollection<FixedPage>;

        //Also dirty the pages that had highlights before but not anymore
        foreach (var page in oldHighlightPages)
            if (!newHighlightPages.Contains(page))
            {
                var pageNo = GetIndexOfPage(page);
                Debug.Assert(pageNo >= 0 && pageNo < PageCount);
                if (pageNo >= 0 && pageNo < PageCount && dirtyPages.IndexOf(pageNo) < 0) dirtyPages.Add(pageNo);
            }

        dirtyPages.Sort();

        foreach (var i in dirtyPages)
        {
            var hv = HighlightVisual.GetHighlightVisual(SyncGetPage(i, false /*forceReload*/));

            hv?.InvalidateHighlights();
        }
    }


    private object GetPageAsyncDelegate(object arg)
    {
        var asyncRequest = (GetPageAsyncRequest)arg;
        var pc = asyncRequest.PageContent;
        DocumentsTrace.FixedFormat.IDF.Trace($"IDP.GetPageAsyncDelegate {Pages.IndexOf(pc)}");
        // Initiate request for page if necessary
        if (!_pendingPages.Contains(pc))
        {
            _pendingPages.Add(pc);
            // Initiate an async loading of the page
            pc.GetPageRootCompleted += OnGetPageRootCompleted;
            pc.GetPageRootAsync(false /*forceReload*/);
            if (asyncRequest.Cancelled) pc.GetPageRootAsyncCancel();
        }

        return null;
    }


    private void OnGetPageRootCompleted(object sender, GetPageRootCompletedEventArgs args)
    {
        DocumentsTrace.FixedFormat.IDF.Trace($"IDP.OnGetPageRootCompleted {Pages.IndexOf((PageContent)sender)}");
        // Mark this page as no longer pending
        var pc = (PageContent)sender;
        pc.GetPageRootCompleted -= OnGetPageRootCompleted;
        _pendingPages.Remove(pc);

        // Notify all outstanding request for this particular page
        ArrayList completedRequests = new();
        var ienum = _asyncOps.GetEnumerator();
        try
        {
            while (ienum.MoveNext())
            {
                var asyncRequest = ienum.Current.Value;
                // Process any outstanding request for this PageContent
                if (asyncRequest.PageContent == pc)
                {
                    completedRequests.Add(ienum.Current.Key);
                    var result = DocumentPage.Missing;
                    if (!asyncRequest.Cancelled)
                        // Do synchronous measure since we have obtained the page
                        if (!args.Cancelled && args.Error == null)
                        {
                            var c = args.Result;
                            var fixedSize = ComputePageSize(c);

                            //                              Measure / Arrange in GetVisual override of FixedDocumentPage, not here
                            result = new FixedDocumentPage(this, c, fixedSize, Pages.IndexOf(pc));
                        }

                    // this could throw
                    _NotifyGetPageAsyncCompleted(result, asyncRequest.PageNumber, args.Error, asyncRequest.Cancelled,
                        asyncRequest.UserState);
                }
            }
        }
        finally
        {
            // Remove completed requests from current async ops list
            foreach (var userState in completedRequests) _asyncOps.Remove(userState);
        }
    }


    // Notify the caller of IDFAsync.MeasurePageAsync
    private void _NotifyGetPageAsyncCompleted(DocumentPage page, int pageNumber, Exception error, bool cancelled,
        object userState)
    {
        DocumentsTrace.FixedFormat.IDF.Trace(
            $"IDP._NotifyGetPageAsyncCompleted {page} {pageNumber} {error} {cancelled} {userState}");
        _paginator.NotifyGetPageCompleted(new GetPageCompletedEventArgs(
            page,
            pageNumber,
            error,
            cancelled,
            userState
        ));
    }


    private class GetPageAsyncRequest
    {
        internal readonly PageContent PageContent;
        internal readonly int PageNumber;
        internal readonly object UserState;
        internal bool Cancelled;

        internal GetPageAsyncRequest(PageContent pageContent, int pageNumber, object userState)
        {
            PageContent = pageContent;
            PageNumber = pageNumber;
            UserState = userState;
            Cancelled = false;
        }
    }
}

//
// FixedDocument's implemenation of DocumentPage
//
internal sealed class FixedDocumentPage : DocumentPage, IServiceProvider
{
    private readonly int _index;


    private bool _layedOut;

    // Text OM
    private FixedTextView _textView;

    internal FixedDocumentPage(FixedDocument panel, FixedPage page, Size fixedSize, int index) :
        base(page, fixedSize, new Rect(fixedSize), new Rect(fixedSize))
    {
        Debug.Assert(panel != null && page != null);
        Owner = panel;
        FixedPage = page;
        _index = index;
    }


    public override Visual Visual
    {
        get
        {
            if (!_layedOut)
            {
                _layedOut = true;

                if ((object)base.Visual is UIElement e)
                {
                    e.Measure(Size);
                    e.Arrange(new Rect(Size));
                }
            }

            return base.Visual;
        }
    }


    internal ContentPosition ContentPosition
    {
        get
        {
            var flowPosition = Owner.FixedContainer.FixedTextBuilder.GetPageStartFlowPosition(_index);
            return new FixedTextPointer(true, LogicalDirection.Forward, flowPosition);
        }
    }

    internal FixedPage FixedPage { get; }

    internal int PageIndex => Owner.GetIndexOfPage(FixedPage);

    internal FixedTextView TextView
    {
        get
        {
            _textView ??= new FixedTextView(this);
            return _textView;
        }
    }

    internal FixedDocument Owner { get; }

    internal FixedTextContainer TextContainer => Owner.FixedContainer;


    object IServiceProvider.GetService(Type serviceType)
    {
        ArgumentNullException.ThrowIfNull(serviceType);

        if (serviceType == typeof(ITextView)) return TextView;

        return null;
    }
}