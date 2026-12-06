// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Windows.Markup;
using System.Windows.Navigation;
using System.Windows.Threading;
using MS.Internal;
using MS.Internal.Documents;
using MS.Utility;
using MS.Internal.Utility;
// Dispatcher

//
// Description:
//      Implements the PageContent element
//

namespace System.Windows.Documents;

[ContentProperty("Child")]
public sealed class PageContent : FrameworkElement, IAddChildInternal, IUriContext
{
    public static readonly DependencyProperty SourceProperty =
        DependencyProperty.Register(
            "Source",
            typeof(Uri),
            typeof(PageContent),
            new FrameworkPropertyMetadata(
                null,
                OnSourceChanged));

    private PageContentAsyncResult _asyncOp;
    private LinkTargetCollection _linkTargets;


    private WeakReference _pageRef; // weak ref to page's root visual
    private HybridDictionary _pendingStreams;

    public PageContent()
    {
        _Init();
    }

    public Uri Source
    {
        get => (Uri)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    public LinkTargetCollection LinkTargets
    {
        get
        {
            _linkTargets ??= new LinkTargetCollection();
            return _linkTargets;
        }
    }

    [DefaultValue(null)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public FixedPage Child
    {
        get => PageStream;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            if (PageStream != null)
                throw new InvalidOperationException(SR.Format(SR.CanOnlyHaveOneChild, typeof(PageContent), value));

            _pageRef = null;
            PageStream = value;
            LogicalTreeHelper.AddLogicalChild(this, PageStream);
        }
    }


    // return nested PageStream
    internal FixedPage PageStream { get; private set; }

    protected internal override IEnumerator LogicalChildren
    {
        get
        {
            FixedPage[] children;
            var child = PageStream;
            child ??= _GetLoadedPage();

            // Should this trigger a load?  We are not doing so, but if the
            // page has been loaded it has the page content as its logical
            // parent, so this must be consistent.

            if (child == null)
                children = [];
            else
                children = [child];

            return children.GetEnumerator();
        }
    }

    void IAddChild.AddChild(object value)
    {
        //             VerifyAccess();

        ArgumentNullException.ThrowIfNull(value);


        if (value is not FixedPage fp)
            throw new ArgumentException(SR.Format(SR.UnexpectedParameterType, value.GetType(), typeof(FixedPage)),
                nameof(value));

        if (PageStream != null)
            throw new InvalidOperationException(SR.Format(SR.CanOnlyHaveOneChild, typeof(PageContent), value));

        _pageRef = null;
        PageStream = fp;
        LogicalTreeHelper.AddLogicalChild(this, PageStream);
    }

    void IAddChild.AddText(string text)
    {
        XamlSerializerUtil.ThrowIfNonWhiteSpaceInAddText(text, this);
    }


    Uri IUriContext.BaseUri
    {
        get => (Uri)GetValue(BaseUriHelper.BaseUriProperty);
        set => SetValue(BaseUriHelper.BaseUriProperty, value);
    }


    public FixedPage GetPageRoot(bool forceReload)
    {
#if DEBUG
        DocumentsTrace.FixedFormat.PageContent.Trace(
            $"PageContent.GetPageRoot Source={Source ?? new Uri("", UriKind.RelativeOrAbsolute)}");
#endif

        //             VerifyAccess();
        _asyncOp?.Wait();

        FixedPage p = null;

        if (!forceReload)
            // If page was previously loaded, return the loaded page.
            p = _GetLoadedPage();

        p ??= _LoadPage();

        return p;
    }

    public void GetPageRootAsync(bool forceReload)
    {
#if DEBUG
        DocumentsTrace.FixedFormat.PageContent.Trace(
            $"PageContent.GetPageRootAsync Source={Source ?? new Uri("", UriKind.RelativeOrAbsolute)}");
#endif

        //             VerifyAccess();

        if (_asyncOp != null) return;

        FixedPage p = null;
        if (!forceReload) p = _GetLoadedPage();


        if (p != null)
        {
            _NotifyPageCompleted(p, null, false, null);
        }
        else
        {
            var dispatcher = Dispatcher;
            var baseUri = ((IUriContext)this).BaseUri;
            var uriToLoad = _ResolveUri();

            if (uriToLoad != null || PageStream != null)
            {
                _asyncOp = new PageContentAsyncResult(_RequestPageCallback, null, dispatcher, baseUri, uriToLoad,
                    PageStream);
                _asyncOp.DispatcherOperation = dispatcher.BeginInvoke(DispatcherPriority.Normal,
                    new DispatcherOperationCallback(_asyncOp.Dispatch), null);
            }
        }
    }

    public void GetPageRootAsyncCancel()
    {
#if DEBUG
        DocumentsTrace.FixedFormat.PageContent.Trace(
            $"PageContent.GetPageRootAsyncCancel Source={Source ?? new Uri("", UriKind.RelativeOrAbsolute)}");
#endif
        //             VerifyAccess();
        // Important: do not throw if no outstanding GetPageRootAsyncCall
        _asyncOp?.Cancel();
        _asyncOp = null;
    }

    private static void OnSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var p = (PageContent)d;
        p._pageRef = null;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeChild(XamlDesignerSerializationManager manager)
    {
        var shouldSerialize = false;
        if (manager != null) shouldSerialize = manager.XmlWriter == null;
        return shouldSerialize;
    }


    public event GetPageRootCompletedEventHandler GetPageRootCompleted;


    internal bool IsOwnerOf(FixedPage pageVisual)
    {
        //             VerifyAccess();
        ArgumentNullException.ThrowIfNull(pageVisual);

        if (PageStream == pageVisual) return true;

        if (_pageRef != null)
        {
            var c = (FixedPage)_pageRef.Target;
            if (c == pageVisual) return true;
        }

        return false;
    }

    internal Stream GetPageStream()
    {
        var uriToLoad = _ResolveUri();
        Stream pageStream = null;

        if (uriToLoad != null)
        {
            // Package-boundary guard. Reject any uriToLoad that is not
            // an absolute pack:// reference inside the same package as
            // the parent (this PageContent's BaseUri). This enforces
            // XPS specification containment requirements.
            XpsLoadingContext.EnforcePackageRelativeUri(((IUriContext)this).BaseUri, uriToLoad);
            pageStream = WpfWebRequestHelper.CreateRequestAndGetResponseStream(uriToLoad);
            if (pageStream == null) throw new ApplicationException(SR.PageContentNotFound);
        }

        return pageStream;
    }

    internal bool ContainsID(string elementID)
    {
        var boolRet = false;
        foreach (LinkTarget item in LinkTargets)
            if (elementID.Equals(item.Name))
            {
                boolRet = true;
                break;
            }

        return boolRet;
    }


    private void _Init()
    {
        InheritanceBehavior = InheritanceBehavior.SkipToAppNow;
        _pendingStreams = new HybridDictionary();
    }

    private void _NotifyPageCompleted(FixedPage result, Exception error, bool cancelled, object userToken)
    {
        if (GetPageRootCompleted != null)
        {
            GetPageRootCompletedEventArgs e = new(result, error, cancelled, userToken);
            GetPageRootCompleted(this, e);
        }
    }

    private Uri _ResolveUri()
    {
        var uriToNavigate = Source;

        if (uriToNavigate != null)
            uriToNavigate = BindUriHelper.GetUriToNavigate(this, ((IUriContext)this).BaseUri, uriToNavigate);
        return uriToNavigate;
    }

    private void _RequestPageCallback(IAsyncResult ar)
    {
        var par = (PageContentAsyncResult)ar;
        if (par == _asyncOp && par.Result != null)
        {
            //par.Result.IsTreeSeparator = true;
            LogicalTreeHelper.AddLogicalChild(this, par.Result);
            _pageRef = new WeakReference(par.Result);
        }

        // Set outstanding async op to null to allow for reentrancy during callback.
        _asyncOp = null;
        _NotifyPageCompleted(par.Result, par.Exception, par.IsCancelled, par.AsyncState);
    }


    // sync load a page
    private FixedPage _LoadPage()
    {
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordXPS, EventTrace.Event.WClientDRXGetPageBegin);

        FixedPage p = null;
        try
        {
            if (PageStream != null)
            {
                p = PageStream;
            }
            else
            {
                var uriToLoad = _ResolveUri();

                if (uriToLoad != null)
                {
                    _LoadPageImpl(((IUriContext)this).BaseUri, uriToLoad, out p, out var pageStream);

                    if (p == null || p.IsInitialized)
                    {
                        pageStream.Close();
                    }
                    else
                    {
                        _pendingStreams.Add(p, pageStream);
                        p.Initialized += _OnPaserFinished;
                    }
                }
            }

            if (p != null)
            {
                LogicalTreeHelper.AddLogicalChild(this, p);
                _pageRef = new WeakReference(p);
            }
            else
            {
                _pageRef = null;
            }
        }
        finally
        {
            EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordXPS, EventTrace.Event.WClientDRXGetPageEnd);
        }

        return p;
    }

    private FixedPage _GetLoadedPage()
    {
        FixedPage p = null;
        if (_pageRef != null) p = (FixedPage)_pageRef.Target;

        return p;
    }

    private void _OnPaserFinished(object sender, EventArgs args)
    {
        if (_pendingStreams.Contains(sender))
        {
            var pageStream = (Stream)_pendingStreams[sender];
            pageStream.Close();
            _pendingStreams.Remove(sender);
        }
    }

    internal static void _LoadPageImpl(Uri baseUri, Uri uriToLoad, out FixedPage fixedPage, out Stream pageStream)
    {
        // Package-boundary guard. Reject any uriToLoad that is not
        // an absolute pack:// reference inside the same package as
        // the parent (this PageContent's BaseUri). This enforces
        // XPS specification containment requirements.
        XpsLoadingContext.EnforcePackageRelativeUri(baseUri, uriToLoad);
        pageStream = WpfWebRequestHelper.CreateRequestAndGetResponseStream(uriToLoad, out var mimeType);
        object o = null;
        if (pageStream == null) throw new ApplicationException(SR.PageContentNotFound);

        ParserContext pc = new()
        {
            BaseUri = uriToLoad
        };

        if (BindUriHelper.IsXamlMimeType(mimeType))
        {
            XpsValidatingLoader loader = new();
            try
            {
                o = loader.Load(pageStream, baseUri, pc, mimeType);
            }
            catch (NullReferenceException) when (
                !FrameworkAppContextSwitches.OptOutOfNavigationTypeRestrictiveXamlBlock)
            {
                // A dangerous type (e.g. MediaElement, WebBrowser, Frame) was stripped
                // from the XAML node stream by RestrictiveXamlXmlReader, leaving a null
                // child that the XAML object writer cannot add to the parent collection.
                // Treat the page as unloadable rather than crashing the application.
                o = null;
            }
        }
        else if (MimeTypeMapper.BamlMime.AreTypeAndSubTypeEqual(mimeType))
        {
            o = XamlReader.LoadBaml(pageStream, pc, null, true);
        }
        else
        {
            throw new ApplicationException(SR.PageContentUnsupportedMimeType);
        }

        if (o is not null and not FixedPage)
            throw new ApplicationException(SR.Format(SR.PageContentUnsupportedPageType, o.GetType()));

        fixedPage = (FixedPage)o;
    }
}

public sealed class GetPageRootCompletedEventArgs : AsyncCompletedEventArgs
{
    private readonly FixedPage _page;

    internal GetPageRootCompletedEventArgs(FixedPage page, Exception error, bool cancelled, object userToken)
        : base(error, cancelled, userToken)
    {
        _page = page;
    }

    public FixedPage Result
    {
        get
        {
            RaiseExceptionIfNecessary();
            return _page;
        }
    }
}

public delegate void GetPageRootCompletedEventHandler(object sender, GetPageRootCompletedEventArgs e);