// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Automation.Peers;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Navigation;
using System.Windows.Threading;
using MS.Internal.Documents;
// AutomationPeer
// Dispatcher
// Visual
// IAddChild, ContentProperty

namespace System.Windows.Documents;

[ContentProperty("References")]
public class FixedDocumentSequence : FrameworkContentElement, IDocumentPaginatorSource, IAddChildInternal,
    IServiceProvider, IFixedNavigate, IUriContext
{
    static FixedDocumentSequence()
    {
        FocusableProperty.OverrideMetadata(typeof(FixedDocumentSequence), new FrameworkPropertyMetadata(true));
    }

    public FixedDocumentSequence()
    {
        _Init();
    }


    object IServiceProvider.GetService(Type serviceType)
    {
        ArgumentNullException.ThrowIfNull(serviceType);

        if (serviceType == typeof(ITextContainer)) return TextContainer;

        if (serviceType == typeof(RubberbandSelector))
        {
            // create this on demand, but not through the property, only through the
            // service, so it is only created when it's actually used
            _rubberbandSelector ??= new RubberbandSelector();
            return _rubberbandSelector;
        }

        return null;
    }


    void IAddChild.AddChild(object value)
    {
        ArgumentNullException.ThrowIfNull(value);

        //             Dispatcher.VerifyAccess();


        if (value is not DocumentReference docRef)
            throw new ArgumentException(
                SR.Format(SR.UnexpectedParameterType, value.GetType(), typeof(DocumentReference)), nameof(value));

        if (docRef.IsInitialized)
        {
            References.Add(docRef);
        }
        else
        {
            DocumentsTrace.FixedDocumentSequence.Content.Trace($"Doc {References.Count} Deferred");
            if (_partialRef == null)
            {
                _partialRef = docRef;
                _partialRef.Initialized += _OnDocumentReferenceInitialized;
            }
            else
            {
                throw new InvalidOperationException(SR.PrevoiusUninitializedDocumentReferenceOutstanding);
            }
        }
    }

    void IAddChild.AddText(string text)
    {
        XamlSerializerUtil.ThrowIfNonWhiteSpaceInAddText(text, this);
    }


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

        DynamicDocumentPaginator childPaginator;
        FixedDocument childFixedDoc;

        if (char.IsDigit(elementID[0]))
        {
            //We convert to a page number here.
            var pageNumber = Convert.ToInt32(elementID, CultureInfo.InvariantCulture) - 1;

            if (TranslatePageNumber(pageNumber, out childPaginator, out var childPageNumber))
            {
                childFixedDoc = childPaginator.Source as FixedDocument;
                if (childFixedDoc != null) uiElementRet = childFixedDoc.GetFixedPage(childPageNumber);
            }
        }
        else
        {
            foreach (var docRef in References)
            {
                childPaginator = GetPaginator(docRef);
                childFixedDoc = childPaginator.Source as FixedDocument;
                if (childFixedDoc != null)
                {
                    uiElementRet = ((IFixedNavigate)childFixedDoc).FindElementByID(elementID, out rootFixedPage);
                    if (uiElementRet != null) break;
                }
            }
        }

        return uiElementRet;
    }


    protected internal override IEnumerator LogicalChildren
    {
        get
        {
            //                 Dispatcher.VerifyAccess();

            var docArray = new DocumentReference[References.Count];
            References.CopyTo(docArray, 0);
            return docArray.GetEnumerator();
        }
    }


    public DocumentPaginator DocumentPaginator => _paginator;


    internal DocumentPage GetPage(int pageNumber)
    {
        DocumentsTrace.FixedFormat.IDF.Trace($"IDP.GetPage({pageNumber})");

        // Make sure that the call is in the right context.
        //             Dispatcher.VerifyAccess();

        // Page number cannot be negative.
        if (pageNumber < 0) throw new ArgumentOutOfRangeException(nameof(pageNumber), SR.IDPNegativePageNumber);

        DocumentPage innerDP = null;
        // Find the appropriate inner IDF and BR
        if (TranslatePageNumber(pageNumber, out var innerPaginator, out var innerPageNumber))
        {
            innerDP = innerPaginator.GetPage(innerPageNumber);
            Debug.Assert(innerDP != null);

            // Now warp inner DP and return it
            return new FixedDocumentSequenceDocumentPage(this, innerPaginator, innerDP);
        }

        return DocumentPage.Missing;
    }

    internal DocumentPage GetPage(FixedDocument document, int fixedDocPageNumber)
    {
        if (fixedDocPageNumber < 0)
            throw new ArgumentOutOfRangeException(nameof(fixedDocPageNumber), SR.IDPNegativePageNumber);

        ArgumentNullException.ThrowIfNull(document);

        var innerDP = document.GetPage(fixedDocPageNumber);
        Debug.Assert(innerDP != null);

        // Now wrap inner DP and return it
        return new FixedDocumentSequenceDocumentPage(this, document.DocumentPaginator as DynamicDocumentPaginator,
            innerDP);
    }

    internal void GetPageAsync(int pageNumber, object userState)
    {
        DocumentsTrace.FixedFormat.IDF.Trace($"IDP.GetPageAsync({pageNumber}, {userState})");

        // Make sure that the call is in the right context.
        //             Dispatcher.VerifyAccess();

        // Page number cannot be negative.
        if (pageNumber < 0) throw new ArgumentOutOfRangeException(nameof(pageNumber), SR.IDPNegativePageNumber);

        ArgumentNullException.ThrowIfNull(userState);

        // Add to outstanding AsyncOp list
        GetPageAsyncRequest asyncRequest =
            new(new RequestedPage(pageNumber /*childPaginator, childPageNumber*/), userState);
        _asyncOps[userState] = asyncRequest;
        DispatcherOperationCallback queueTask = _GetPageAsyncDelegate;
        Dispatcher.BeginInvoke(DispatcherPriority.Background, queueTask, asyncRequest);
    }

    internal int GetPageNumber(ContentPosition contentPosition)
    {
        ArgumentNullException.ThrowIfNull(contentPosition);

        // ContentPosition may be only created by DynamicDocumentPaginator.GetObjectPosition or
        // DynamicDocumentPaginator.GetPagePosition.
        // Because of that we are expecting one of 2 types here.
        DynamicDocumentPaginator childPaginator = null;
        ContentPosition childContentPosition = null;
        if (contentPosition is DocumentSequenceTextPointer dsTextPointer)
        {
            childPaginator = GetPaginator(dsTextPointer.ChildBlock.DocRef);
            childContentPosition = dsTextPointer.ChildPointer as ContentPosition;
        }

        if (childContentPosition == null) throw new ArgumentException(SR.IDPInvalidContentPosition);

        var childPageNumber = childPaginator.GetPageNumber(childContentPosition);
        _SynthesizeGlobalPageNumber(childPaginator, childPageNumber, out var pageNumber);
        return pageNumber;
    }

    internal void CancelAsync(object userState)
    {
        DocumentsTrace.FixedFormat.IDF.Trace($"IDP.GetPageAsyncCancel([{userState}])");

        ArgumentNullException.ThrowIfNull(userState);

        if (_asyncOps.ContainsKey(userState))
        {
            var asyncRequest = _asyncOps[userState];
            if (asyncRequest != null)
            {
                asyncRequest.Cancelled = true;
                asyncRequest.Page.ChildPaginator?.CancelAsync(asyncRequest);
            }
        }
    }

    internal ContentPosition GetObjectPosition(object o)
    {
        ArgumentNullException.ThrowIfNull(o);

        foreach (var docRef in References)
        {
            var childPaginator = GetPaginator(docRef);
            if (childPaginator != null)
            {
                var cp = childPaginator.GetObjectPosition(o);
                if (cp != ContentPosition.Missing && cp is ITextPointer)
                {
                    ChildDocumentBlock childBlock = new(TextContainer, docRef);
                    return new DocumentSequenceTextPointer(childBlock, (ITextPointer)cp);
                }
            }
        }

        return ContentPosition.Missing;
    }

    internal ContentPosition GetPagePosition(DocumentPage page)
    {
        if (page is not FixedDocumentSequenceDocumentPage docPage) return ContentPosition.Missing;
        return docPage.ContentPosition;
    }

    internal bool IsPageCountValid
    {
        get
        {
            var documentSequencePageCountFinal = true;
            if (IsInitialized)
                foreach (var docRef in References)
                {
                    var paginator = GetPaginator(docRef);
                    if (paginator == null || !paginator.IsPageCountValid)
                    {
                        documentSequencePageCountFinal = false;
                        break;
                    }
                }
            else
                documentSequencePageCountFinal = false;

            return documentSequencePageCountFinal;
        }
    }

    internal int PageCount
    {
        get
        {
            //
            // This can be optimized if the page count for each IDP won't change
            // && the list of IDP won't change. When each doc.IsPageCountValid is
            // true, then page count won't change.
            //
            var count = 0;

            foreach (var docRef in References)
            {
                var paginator = GetPaginator(docRef);
                if (paginator != null)
                {
                    count += paginator.PageCount;
                    if (!paginator.IsPageCountValid) break;
                }
            }

            return count;
        }
    }

    internal Size PageSize { get; set; }


    Uri IUriContext.BaseUri
    {
        get => (Uri)GetValue(BaseUriHelper.BaseUriProperty);
        set => SetValue(BaseUriHelper.BaseUriProperty, value);
    }

    //-------------------------------------------------------------- ------
    //
    // Public Properties
    //

    [DesignerSerializationVisibilityAttribute(DesignerSerializationVisibility.Content)]
    [CLSCompliant(false)]
    public DocumentReferenceCollection References { get; private set; }

    public static readonly DependencyProperty PrintTicketProperty
        = DependencyProperty.RegisterAttached("PrintTicket", typeof(object), typeof(FixedDocumentSequence),
            new FrameworkPropertyMetadata((object)null));

    public object PrintTicket
    {
        get
        {
            var printTicket = GetValue(PrintTicketProperty);
            return printTicket;
        }
        set => SetValue(PrintTicketProperty, value);
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new DocumentAutomationPeer(this);
    }


    internal DynamicDocumentPaginator GetPaginator(DocumentReference docRef)
    {
        // #966803: Source change won't be a support scenario.
        Debug.Assert(docRef != null);
        DynamicDocumentPaginator paginator = null;
        IDocumentPaginatorSource document = docRef.CurrentlyLoadedDoc;

        if (document != null)
        {
            paginator = document.DocumentPaginator as DynamicDocumentPaginator;
            Debug.Assert(paginator != null);
        }
        else
        {
            document = docRef.GetDocument(false /*forceReload*/);
            if (document != null)
            {
                paginator = document.DocumentPaginator as DynamicDocumentPaginator;
                Debug.Assert(paginator != null);
                // hook up event handlers
                paginator.PaginationCompleted += _OnChildPaginationCompleted;
                paginator.PaginationProgress += _OnChildPaginationProgress;
                paginator.PagesChanged += _OnChildPagesChanged;
            }
        }

        return paginator;
    }


    // Take a global page number and translate it into a child paginator with a child page number.
    // A document will be look at if the previous document has finished pagination.
    internal bool TranslatePageNumber(int pageNumber, out DynamicDocumentPaginator childPaginator,
        out int childPageNumber)
    {
        childPaginator = null;
        childPageNumber = 0;

        foreach (var docRef in References)
        {
            childPaginator = GetPaginator(docRef);
            if (childPaginator != null)
            {
                childPageNumber = pageNumber;
                if (childPaginator.PageCount > childPageNumber)
                    // The page falls inside this paginator.
                    return true;

                if (!childPaginator.IsPageCountValid)
                    // Don't bother look further if this doc has not finished
                    // pagination
                    break;
                pageNumber -= childPaginator.PageCount;
            }
        }

        return false;
    }


    internal DocumentSequenceTextContainer TextContainer
    {
        get
        {
            _textContainer ??= new DocumentSequenceTextContainer(this);
            return _textContainer;
        }
    }


    private void _Init()
    {
        _paginator = new FixedDocumentSequencePaginator(this);
        References = new DocumentReferenceCollection();
        References.CollectionChanged += _OnCollectionChanged;
        _asyncOps = new Dictionary<object, GetPageAsyncRequest>();
        _pendingPages = new List<RequestedPage>();
        PageSize = new Size(8.5d * 96d, 11.0d * 96d);
        Initialized += OnInitialized;
    }

    private void OnInitialized(object sender, EventArgs e)
    {
        var documentSequencePageCountFinal = true;

        foreach (var docRef in References)
        {
            var paginator = GetPaginator(docRef);
            if (paginator == null || !paginator.IsPageCountValid)
            {
                documentSequencePageCountFinal = false;
                break;
            }
        }

        if (documentSequencePageCountFinal) _paginator.NotifyPaginationCompleted(EventArgs.Empty);

        if (PageCount > 0)
        {
            var docPage = GetPage(0);
            if (docPage != null)
                if (docPage.Visual is FixedPage page)
                    Language = page.Language;
        }
    }


    private void _OnDocumentReferenceInitialized(object sender, EventArgs e)
    {
        var docRef = (DocumentReference)sender;

        if (docRef == _partialRef)
        {
            DocumentsTrace.FixedDocumentSequence.Content.Trace($"Loaded DocumentReference {References.Count}");
            _partialRef.Initialized -= _OnDocumentReferenceInitialized;
            _partialRef = null;
            References.Add(docRef);
        }
    }


    private void _OnCollectionChanged(object sender, NotifyCollectionChangedEventArgs args)
    {
        if (args.Action == NotifyCollectionChangedAction.Add)
        {
            if (args.NewItems.Count != 1) throw new NotSupportedException(SR.RangeActionsNotSupported);

            // get the affected item
            var item = args.NewItems[0];

            DocumentsTrace.FixedDocumentSequence.Content.Trace($"_OnCollectionChange: Add {item.GetHashCode()}");
            AddLogicalChild(item);

            var pageCount = PageCount;
            var paginator = GetPaginator((DocumentReference)item);
            if (paginator == null) throw new ApplicationException(SR.DocumentReferenceHasInvalidDocument);

            var addedPages = paginator.PageCount;
            var firstPage = pageCount - addedPages;

            if (addedPages > 0)
            {
                DocumentsTrace.FixedDocumentSequence.Content.Trace(
                    $"_OnCollectionChange: Add with IDP {paginator.GetHashCode()}");
                _paginator.NotifyPaginationProgress(new PaginationProgressEventArgs(firstPage, addedPages));
                _paginator.NotifyPagesChanged(new PagesChangedEventArgs(firstPage, addedPages));
            }
        }
        else
        {
            throw new NotSupportedException(SR.Format(SR.UnexpectedCollectionChangeAction, args.Action));
        }
    }


    // Take a child paginator and a page nubmer, find which global page number it corresponds to
    private bool _SynthesizeGlobalPageNumber(DynamicDocumentPaginator childPaginator, int childPageNumber,
        out int pageNumber)
    {
        pageNumber = 0;
        foreach (var docRef in References)
        {
            var innerPaginator = GetPaginator(docRef);
            if (innerPaginator != null)
            {
                if (innerPaginator == childPaginator)
                {
                    pageNumber += childPageNumber;
                    return true;
                }

                pageNumber += innerPaginator.PageCount;
            }
        }

        return false;
    }

#if PAYLOADCODECOVERAGE
    // Get total page count before a given child document index.
    private int _GetPageCountBefore(int childIndex)
    {
        int count = 0;
        for(int i = 0; i < childIndex && i < References.Count; i++)
        {
            DocumentPaginator childDoc = GetPaginator(References[i]);
            if (childDoc != null)
            {
                count += childDoc.PageCount;
                if (!childDoc.IsPageCountValid)
                    break;
            }
        }
        return count;
    }
#endif

    private void _OnChildPaginationCompleted(object sender, EventArgs args)
    {
        DocumentsTrace.FixedDocumentSequence.IDF.Trace("_OnChildPaginationCompleted");
        if (IsPageCountValid)
        {
            _paginator.NotifyPaginationCompleted(EventArgs.Empty);

            if (_navigateAfterPagination)
            {
                FixedHyperLink.NavigateToElement(this, _navigateFragment);
                _navigateAfterPagination = false;
            }
        }
    }

    private void _OnChildPaginationProgress(object sender, PaginationProgressEventArgs args)
    {
        DocumentsTrace.FixedDocumentSequence.IDF.Trace("_OnChildPaginationProgress");
        if (_SynthesizeGlobalPageNumber((DynamicDocumentPaginator)sender, args.Start, out var pageNumber))
            _paginator.NotifyPaginationProgress(new PaginationProgressEventArgs(pageNumber, args.Count));
    }

    private void _OnChildPagesChanged(object sender, PagesChangedEventArgs args)
    {
        DocumentsTrace.FixedDocumentSequence.IDF.Trace("_OnChildPagesChanged");
        if (_SynthesizeGlobalPageNumber((DynamicDocumentPaginator)sender, args.Start, out var pageNumber))
            _paginator.NotifyPagesChanged(new PagesChangedEventArgs(pageNumber, args.Count));
        else
            _paginator.NotifyPagesChanged(new PagesChangedEventArgs(PageCount, int.MaxValue));
    }


    // An async request from the client code
    // It is translated into an async request into child paginator
    private object _GetPageAsyncDelegate(object arg)
    {
        DocumentsTrace.FixedDocumentSequence.IDF.Trace("_GetPageAsyncDelegate");

        var asyncRequest = (GetPageAsyncRequest)arg;
        var pageNumber = asyncRequest.Page.PageNumber;

        if (asyncRequest.Cancelled
            || !TranslatePageNumber(pageNumber, out asyncRequest.Page.ChildPaginator,
                out asyncRequest.Page.ChildPageNumber)
            || asyncRequest
                .Cancelled // Check again for cancellation, as previous line may have loaded FixedDocument and taken a while
           )
        {
            _NotifyGetPageAsyncCompleted(DocumentPage.Missing, pageNumber, null, true, asyncRequest.UserState);
            _asyncOps.Remove(asyncRequest.UserState);
            return null;
        }

        if (!_pendingPages.Contains(asyncRequest.Page))
        {
            // Initiate an async request to child paginator only if this page has not been requested.
            _pendingPages.Add(asyncRequest.Page);
            asyncRequest.Page.ChildPaginator.GetPageCompleted += _OnGetPageCompleted;
            // use this asyncRequest as UserState
            asyncRequest.Page.ChildPaginator.GetPageAsync(asyncRequest.Page.ChildPageNumber, asyncRequest);
        }

        return null;
    }


    // Callback from inner IDP.GetPageAsync
    private void _OnGetPageCompleted(object sender, GetPageCompletedEventArgs args)
    {
        DocumentsTrace.FixedDocumentSequence.IDF.Trace("_OnGetPageCompleted");

        // this job is complete
        var completedRequest = (GetPageAsyncRequest)args.UserState;
        _pendingPages.Remove(completedRequest.Page);

        // wrap the returned result into FixedDocumentSequenceDocumentPage
        var sdp = DocumentPage.Missing;
        var pageNumber = completedRequest.Page.PageNumber;
        if (!args.Cancelled && args.Error == null && args.DocumentPage != DocumentPage.Missing)
        {
            sdp = new FixedDocumentSequenceDocumentPage(this, (DynamicDocumentPaginator)sender, args.DocumentPage);
            _SynthesizeGlobalPageNumber((DynamicDocumentPaginator)sender, args.PageNumber, out pageNumber);
        }

        if (!args.Cancelled)
        {
            // Notify all outstanding request for this particular page
            ArrayList notificationList = new();
            var ienum = _asyncOps.GetEnumerator();
            try
            {
                while (ienum.MoveNext())
                {
                    var asyncRequest = ienum.Current.Value;

                    // Process any outstanding request for this PageContent
                    if (completedRequest.Page.Equals(asyncRequest.Page))
                    {
                        notificationList.Add(ienum.Current.Key);
                        // this could throw depending on event handlers that are added
                        _NotifyGetPageAsyncCompleted(sdp, pageNumber, args.Error, asyncRequest.Cancelled,
                            asyncRequest.UserState);
                    }
                }
            }
            finally
            {
                // Remove completed requests from current async ops list
                foreach (var userState in notificationList) _asyncOps.Remove(userState);
            }
        }
    }

    // Notify the caller of IDFAsync.MeasurePageAsync
    private void _NotifyGetPageAsyncCompleted(DocumentPage page, int pageNumber, Exception error, bool cancelled,
        object userState)
    {
        DocumentsTrace.FixedDocumentSequence.IDF.Trace("_NotifyGetPageAsyncCompleted");
        _paginator.NotifyGetPageCompleted(new GetPageCompletedEventArgs(page, pageNumber, error, cancelled, userState));
    }


    private DocumentReference _partialRef; // uninitialized doc that is currently parsed.

    // IDP
    private FixedDocumentSequencePaginator _paginator;
    private IDictionary<object, GetPageAsyncRequest> _asyncOps; // pending request from client code
    private IList<RequestedPage> _pendingPages; // pending request to child page
    private bool _navigateAfterPagination;
    private string _navigateFragment;

    // Text OM
    private DocumentSequenceTextContainer _textContainer;

    // Rubber band selection
    private RubberbandSelector _rubberbandSelector;


    // Represent a page that is being requested.
    private struct RequestedPage
    {
        internal DynamicDocumentPaginator ChildPaginator;
        internal int ChildPageNumber;
        internal readonly int PageNumber;

        internal RequestedPage(int pageNumber)
        {
            PageNumber = pageNumber;
            ChildPageNumber = 0;
            ChildPaginator = null;
        }

        public override int GetHashCode()
        {
            return PageNumber;
        }

        // override Equals semantic
        public override bool Equals(object obj)
        {
            if (obj is not RequestedPage) return false;
            return Equals((RequestedPage)obj);
        }


        // Strongly typed version of Equals
        public bool Equals(RequestedPage obj)
        {
            return PageNumber == obj.PageNumber;
        }

        public static bool operator ==(RequestedPage obj1, RequestedPage obj2)
        {
            return obj1.Equals(obj2);
        }

        public static bool operator !=(RequestedPage obj1, RequestedPage obj2)
        {
            return !obj1.Equals(obj2);
        }
    }


    // Represents an outstanding async request
    private class GetPageAsyncRequest
    {
        internal readonly object UserState;
        internal bool Cancelled;

        internal RequestedPage Page;

        internal GetPageAsyncRequest(RequestedPage page, object userState)
        {
            Page = page;
            UserState = userState;
            Cancelled = false;
        }
    }
}

//
// FixedDocumentSequence's implemenation of DocumentPage
//
internal sealed class FixedDocumentSequenceDocumentPage : DocumentPage, IServiceProvider
{
    private readonly DynamicDocumentPaginator _documentPaginator;


    private bool _layedOut;

    // Text OM
    private DocumentSequenceTextView _textView;

    internal FixedDocumentSequenceDocumentPage(FixedDocumentSequence documentSequence,
        DynamicDocumentPaginator documentPaginator, DocumentPage documentPage)
        : base(documentPage is FixedDocumentPage ? ((FixedDocumentPage)documentPage).FixedPage : documentPage.Visual,
            documentPage.Size, documentPage.BleedBox, documentPage.ContentBox)
    {
        Debug.Assert(documentSequence != null);
        Debug.Assert(documentPaginator != null);
        Debug.Assert(documentPage != null);
        FixedDocumentSequence = documentSequence;
        _documentPaginator = documentPaginator;
        ChildDocumentPage = documentPage;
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
            if (_documentPaginator.GetPagePosition(ChildDocumentPage) is ITextPointer childPosition)
            {
                ChildDocumentBlock childBlock = new(FixedDocumentSequence.TextContainer,
                    ChildDocumentReference);
                return new DocumentSequenceTextPointer(childBlock, childPosition);
            }

            return null;
        }
    }

    internal DocumentReference ChildDocumentReference
    {
        get
        {
            foreach (var docRef in FixedDocumentSequence.References)
                if (docRef.CurrentlyLoadedDoc == _documentPaginator.Source)
                    return docRef;

            Debug.Assert(false);
            return null;
        }
    }

    internal DocumentPage ChildDocumentPage { get; }

    internal FixedDocumentSequence FixedDocumentSequence { get; }


#if DEBUG
    private int _DocumentIndex
    {
        get
        {
            var docIndex = 0;
            foreach (var docRef in FixedDocumentSequence.References)
            {
                docIndex++;
                if (docRef.CurrentlyLoadedDoc == _documentPaginator.Source) break;
            }

            return docIndex;
        }
    }
#endif


    object IServiceProvider.GetService(Type serviceType)
    {
        ArgumentNullException.ThrowIfNull(serviceType);

        if (serviceType == typeof(ITextView))
        {
            _textView ??= new DocumentSequenceTextView(this);
            return _textView;
        }

        return null;
    }

#if DEBUG
    public override string ToString()
    {
        return string.Create(CultureInfo.InvariantCulture, $"SDP:D{_DocumentIndex}");
    }
#endif
}