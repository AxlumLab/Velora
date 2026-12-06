// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Implementation of XmlDataProvider object.
//
// Specs:       Avalon DataProviders.mht
//              XmlDataSource.mht
//

using System.ComponentModel;
using System.IO.Packaging;
using System.Net;
using System.Threading;
using System.Windows.Markup;
using System.Windows.Threading;
using System.Xml;
using System.Xml.Schema;
using System.Xml.Serialization;
using System.Xml.XPath;
using MS.Internal;
using MS.Internal.Data;
using MS.Internal.Utility;
// Stream
// ISupportInitialize, AsyncCompletedEventHandler, [DesignerSerialization*], [DefaultValue]
// PackUriHelper
// WebRequest, IWebRequestCreate
// ThreadPool, WaitCallback
// IXmlSerializable
// Dispatcher*
// IUriContext, [XamlDesignerSerializer]
// CriticalExceptions
// BindUriHelper

// XmlDataCollection

namespace System.Windows.Data;

[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
[ContentProperty("XmlSerializer")]
public class XmlDataProvider : DataSourceProvider, IUriContext
{
    private Uri _baseUri;


    private XmlDocument _document; // the active XML DOM document
    private XmlDocument _domSetDocument; // a DOM set by user
    private bool _inEndInit;
    private bool _isListening;
    private XmlNodeChangedEventHandler _nodeChangedHandler;
    private XmlNamespaceManager _nsMgr;
    private DispatcherOperationCallback _onCompletedCallback;
    private XmlDocument _savedDocument; // stored copy of Inline Xml for rollback
    private Uri _source;
    private bool _tryInlineDoc = true;
    private ManualResetEvent _waitForInlineDoc; // serializer waits on this for inline doc
    private string _xPath = string.Empty;
    private XmlIslandSerializer _xmlSerializer;

    public Uri Source
    {
        get => _source;
        set
        {
            if (_domSetDocument != null || _source != value)
            {
                _domSetDocument = null;
                _source = value;

                OnPropertyChanged(new PropertyChangedEventArgs(nameof(Source)));

                if (!IsRefreshDeferred)
                    Refresh();
            }
        }
    }

    // this property cannot be serialized since the produced XAML/XML wouldn't be parseable anymore;
    // instead, a user-set DOM is serialized as InlineData
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public XmlDocument Document
    {
        get => _document;
        set
        {
            if (_domSetDocument == null || _source != null || _document != value)
            {
                _domSetDocument = value;

                _source = null;
                OnPropertyChanged(new PropertyChangedEventArgs(nameof(Source)));

                ChangeDocument(value); // set immediately so that next get_Document returns this value,
                // even when data provider is in deferred or asynch mode

                if (!IsRefreshDeferred)
                    Refresh();
            }
        }
    }

    [DesignerSerializationOptions(DesignerSerializationOptions.SerializeAsAttribute)]
    public string XPath
    {
        get => _xPath;
        set
        {
            if (_xPath != value)
            {
                _xPath = value;
                OnPropertyChanged(new PropertyChangedEventArgs(nameof(XPath)));

                if (!IsRefreshDeferred)
                    Refresh();
            }
        }
    }

    [DefaultValue(null)]
    public XmlNamespaceManager XmlNamespaceManager
    {
        get => _nsMgr;
        set
        {
            if (_nsMgr != value)
            {
                _nsMgr = value;
                OnPropertyChanged(new PropertyChangedEventArgs(nameof(XmlNamespaceManager)));

                if (!IsRefreshDeferred)
                    Refresh();
            }
        }
    }

    [DefaultValue(true)] public bool IsAsynchronous { get; set; } = true;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public IXmlSerializable XmlSerializer
    {
        get
        {
            _xmlSerializer ??= new XmlIslandSerializer(this);
            return _xmlSerializer;
        }
    }

    protected virtual Uri BaseUri
    {
        get => _baseUri;
        set => _baseUri = value;
    }

    private XmlDocument DocumentForSerialization
    {
        get
        {
            // allow inline serialization only if the original XML data was inline
            // or the user has assigned own DOM to our Document property
            if (_tryInlineDoc || _savedDocument != null || _domSetDocument != null)
            {
                // if inline or assigned doc hasn't been parsed yet, wait for it
                _waitForInlineDoc?.WaitOne();
                return _document;
            }

            return null;
        }
    }


    private XmlDataCollection XmlDataCollection => (XmlDataCollection)Data;

    private DispatcherOperationCallback CompletedCallback
    {
        get
        {
            _onCompletedCallback ??= OnCompletedCallback;
            return _onCompletedCallback;
        }
    }

    private XmlNodeChangedEventHandler NodeChangeHandler
    {
        get
        {
            _nodeChangedHandler ??= OnNodeChanged;
            return _nodeChangedHandler;
        }
    }


    Uri IUriContext.BaseUri
    {
        get => BaseUri;
        set => BaseUri = value;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeSource()
    {
        return _domSetDocument == null && _source != null;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeXPath()
    {
        return _xPath != null && _xPath.Length != 0;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeXmlSerializer()
    {
        // serialize InlineData only if the Xml DOM used was originally a inline Xml data island
        return DocumentForSerialization != null;
    }


    protected override void BeginQuery()
    {
        if (TraceData.IsExtendedTraceEnabled(this, TraceDataLevel.ProviderQuery))
            TraceData.TraceAndNotify(TraceEventType.Warning,
                TraceData.BeginQuery(
                    TraceData.Identify(this),
                    IsAsynchronous ? "asynchronous" : "synchronous"));

        if (_source != null)
        {
            // load DOM from external source
            Debug.Assert(_domSetDocument == null,
                "Should not be possible to be using Source and user-set Doc at the same time.");
            DiscardInline();
            LoadFromSource(); // will execute synch or asycnh, depends on IsAsynchronous
        }
        else
        {
            XmlDocument doc = null;
            if (_domSetDocument != null)
            {
                DiscardInline();
                doc = _domSetDocument;
            }
            else // inline doc
            {
                // Did we already parse the inline DOM?
                // Don't do this during EndInit - it duplicates effort of Parse
                if (_inEndInit)
                    return;

                doc = _savedDocument;
            }

            // Doesn't matter if the doc is set programmatically or from inline,
            // here we create a new collection for it and make it active.
            if (IsAsynchronous && doc != null)
                // process node collection on a worker thread ?
                ThreadPool.QueueUserWorkItem(BuildNodeCollectionAsynch,
                    doc);
            else if (doc != null || Data != null)
                // process the doc synchronously if we're in synchronous mode,
                // or if the doc is empty.  But don't process an empty doc
                // if the data is already null, to avoid unnecessary work
                BuildNodeCollection(doc);
        }
    }


    protected override void EndInit()
    {
        // inhibit re-parsing of inline doc (from BeginQuery)
        try
        {
            _inEndInit = true;
            base.EndInit();
        }
        finally
        {
            _inEndInit = false;
        }
    }


    // Load XML from a URI; this runs on caller thread of BeginQuery (Refresh/InitialLoad)
    private void LoadFromSource()
    {
        // convert the Source into an absolute URI
        var sourceUri = Source;
        if (!sourceUri.IsAbsoluteUri)
        {
            var baseUri = _baseUri ?? BindUriHelper.BaseUri;
            sourceUri = BindUriHelper.GetResolvedUri(baseUri, sourceUri);
        }

        // create a request to load the content
        // Ideally we would want to use RegisterPrefix and WebRequest.Create.
        // However, these two functions regress 700k working set in System.dll and System.xml.dll
        //  which is mostly for logging and config.
        // Call PackWebRequestFactory.CreateWebRequest to bypass the regression if possible
        //  by calling Create on PackWebRequest if uri is pack scheme
        var request = PackWebRequestFactory.CreateWebRequest(sourceUri);

        if (request == null) throw new Exception(SR.WebRequestCreationFailed);

        // load it on a worker thread ?
        if (IsAsynchronous)
            ThreadPool.QueueUserWorkItem(CreateDocFromExternalSourceAsynch,
                request);
        else
            CreateDocFromExternalSource(request);
    }

    private void ParseInline(XmlReader xmlReader)
    {
        if (_source == null && _domSetDocument == null && _tryInlineDoc)
        {
            // load it on a worker thread ?
            if (IsAsynchronous)
            {
                _waitForInlineDoc = new ManualResetEvent(false); // tells serializer to wait until _document is ready
                ThreadPool.QueueUserWorkItem(CreateDocFromInlineXmlAsync,
                    xmlReader);
            }
            else
            {
                CreateDocFromInlineXml(xmlReader);
            }
        }
    }


    // this method can run on a worker thread!
    private void CreateDocFromInlineXmlAsync(object arg)
    {
        var xmlReader = (XmlReader)arg;
        CreateDocFromInlineXml(xmlReader);
    }

    // this method can run on a worker thread!
    private void CreateDocFromInlineXml(XmlReader xmlReader)
    {
        // Maybe things have changed and we don't want to use inline doc anymore
        if (!_tryInlineDoc)
        {
            _savedDocument = null;
            _waitForInlineDoc?.Set();
            return;
        }

        XmlDocument doc;
        Exception ex = null;

        try
        {
            doc = new XmlDocument();
            try
            {
                if (TraceData.IsExtendedTraceEnabled(this, TraceDataLevel.XmlProvider))
                    TraceData.TraceAndNotify(TraceEventType.Warning,
                        TraceData.XmlLoadInline(
                            TraceData.Identify(this),
                            Dispatcher.CheckAccess() ? "synchronous" : "asynchronous"));

                // Load the inline doc from the reader
                doc.Load(xmlReader);
            }
            catch (XmlException xmle)
            {
                if (TraceData.IsEnabled)
                    TraceData.TraceAndNotify(TraceEventType.Error, TraceData.XmlDPInlineDocError, xmle);
                ex = xmle;
            }

            if (ex == null)
                // Save a copy of the inline document to be used in future
                // queries, and by serialization.
                _savedDocument = (XmlDocument)doc.Clone();
        }
        finally
        {
            xmlReader.Close();
            // Whether or not parsing was successful, unblock the serializer thread.

            // If serializer had to wait for the inline doc, it's available now.
            // If there was an error, null will be returned for DocumentForSerialization.
            _waitForInlineDoc?.Set();
        }

        // warn the user if the default xmlns wasn't set explicitly (bug 1006946)
        if (TraceData.IsEnabled)
        {
            XmlNode root = doc.DocumentElement;
            if (root != null && root.NamespaceURI == xmlReader.LookupNamespace(string.Empty))
                TraceData.TraceAndNotify(TraceEventType.Error, TraceData.XmlNamespaceNotSet);
        }

        if (ex == null)
        {
            // Load succeeded.  Create the node collection.  (This calls
            // OnQueryFinished to reset the Document and Data properties).
            BuildNodeCollection(doc);
        }
        else
        {
            if (TraceData.IsExtendedTraceEnabled(this, TraceDataLevel.ProviderQuery))
                TraceData.TraceAndNotify(TraceEventType.Warning,
                    TraceData.QueryFinished(
                        TraceData.Identify(this),
                        Dispatcher.CheckAccess() ? "synchronous" : "asynchronous",
                        TraceData.Identify(null),
                        TraceData.IdentifyException(ex)),
                    ex);

            // Load failed.  Report the error, and reset
            // Data and Document properties to null.
            OnQueryFinished(null, ex, CompletedCallback, null);
        }
    }

    // this method can run on a worker thread!
    private void CreateDocFromExternalSourceAsynch(object arg)
    {
        var request = (WebRequest)arg;
        CreateDocFromExternalSource(request);
    }

    // this method can run on a worker thread!
    private void CreateDocFromExternalSource(WebRequest request)
    {
        var isExtendedTraceEnabled = TraceData.IsExtendedTraceEnabled(this, TraceDataLevel.XmlProvider);

        XmlDocument doc = new();
        Exception ex = null;
        // request the content from the URI
        try
        {
            if (isExtendedTraceEnabled)
                TraceData.TraceAndNotify(TraceEventType.Warning,
                    TraceData.XmlLoadSource(
                        TraceData.Identify(this),
                        Dispatcher.CheckAccess() ? "synchronous" : "asynchronous",
                        TraceData.Identify(request.RequestUri.ToString())));

            var response = WpfWebRequestHelper.GetResponse(request);
            if (response == null) throw new InvalidOperationException(SR.GetResponseFailed);

            // Get Stream and content type from WebResponse.
            var stream = response.GetResponseStream();

            if (isExtendedTraceEnabled)
                TraceData.TraceAndNotify(TraceEventType.Warning,
                    TraceData.XmlLoadDoc(
                        TraceData.Identify(this)));

            // load the XML from the stream
            doc.Load(stream);
            stream.Close();
        }
        catch (Exception e)
        {
            if (CriticalExceptions.IsCriticalException(e)) throw;
            ex = e;
            if (TraceData.IsEnabled)
                TraceData.TraceAndNotify(TraceEventType.Error, TraceData.XmlDPAsyncDocError, null,
                    [Source, ex],
                    [ex]);
        }
        //FXCop Fix: CatchNonClsCompliantExceptionsInGeneralHandlers

        if (ex != null)
        {
            if (TraceData.IsExtendedTraceEnabled(this, TraceDataLevel.ProviderQuery))
                TraceData.TraceAndNotify(TraceEventType.Warning,
                    TraceData.QueryFinished(
                        TraceData.Identify(this),
                        Dispatcher.CheckAccess() ? "synchronous" : "asynchronous",
                        TraceData.Identify(null),
                        TraceData.IdentifyException(ex)),
                    ex);

            // we're done if we got an error up to this point
            // both .Data and .Document properties will be reset to null
            OnQueryFinished(null, ex, CompletedCallback, null);
            return; // have an error, no processing of DOM
        }

        BuildNodeCollection(doc);
        // above method also calls OnQueryFinished to push new property values
    }


    // this method can run on a worker thread!
    private void BuildNodeCollectionAsynch(object arg)
    {
        var doc = (XmlDocument)arg;
        BuildNodeCollection(doc);
    }


    // this method can run on a worker thread!
    private void BuildNodeCollection(XmlDocument doc)
    {
        XmlDataCollection collection = null;
        if (doc != null)
        {
            if (TraceData.IsExtendedTraceEnabled(this, TraceDataLevel.XmlBuildCollection))
                TraceData.TraceAndNotify(TraceEventType.Warning,
                    TraceData.XmlBuildCollection(
                        TraceData.Identify(this)));

            var nodes = GetResultNodeList(doc);

            //we always create a new DataCollection
            collection = new XmlDataCollection(this);

            if (nodes != null) collection.SynchronizeCollection(nodes);
        }

        if (TraceData.IsExtendedTraceEnabled(this, TraceDataLevel.ProviderQuery))
            TraceData.TraceAndNotify(TraceEventType.Warning,
                TraceData.QueryFinished(
                    TraceData.Identify(this),
                    Dispatcher.CheckAccess() ? "synchronous" : "asynchronous",
                    TraceData.Identify(collection),
                    TraceData.IdentifyException(null)));

        OnQueryFinished(collection, null, CompletedCallback, doc);
    }

    // this callback will execute on the UI thread;
    // OnQueryFinished marshals back to UI thread if necessary
    private object OnCompletedCallback(object arg)
    {
        if (TraceData.IsExtendedTraceEnabled(this, TraceDataLevel.ProviderQuery))
            TraceData.TraceAndNotify(TraceEventType.Warning,
                TraceData.QueryResult(
                    TraceData.Identify(this),
                    TraceData.Identify(Data)));

        ChangeDocument((XmlDocument)arg);
        return null;
    }

    // change Document property, and update event listeners accordingly
    private void ChangeDocument(XmlDocument doc)
    {
        if (_document != doc)
        {
            if (_document != null)
                UnHook();

            _document = doc;

            if (_document != null)
                Hook();

            OnPropertyChanged(new PropertyChangedEventArgs(nameof(Document)));
        }
    }


    // Point of no return: do not ever try to use the inline XML again.
    private void DiscardInline()
    {
        _tryInlineDoc = false;
        _savedDocument = null;
        _waitForInlineDoc?.Set();
    }

    private void Hook()
    {
        if (!_isListening)
        {
            _document.NodeInserted += NodeChangeHandler;
            _document.NodeRemoved += NodeChangeHandler;
            _document.NodeChanged += NodeChangeHandler;
            _isListening = true;
        }
    }

    private void UnHook()
    {
        if (_isListening)
        {
            _document.NodeInserted -= NodeChangeHandler;
            _document.NodeRemoved -= NodeChangeHandler;
            _document.NodeChanged -= NodeChangeHandler;
            _isListening = false;
        }
    }

    private void OnNodeChanged(object sender, XmlNodeChangedEventArgs e)
    {
        if (XmlDataCollection == null)
            return;

        UnHook();

        var nodes = GetResultNodeList((XmlDocument)sender);

        // Compare the entire new list with the old,
        // and make all the necessary insert/remove changes.
        XmlDataCollection.SynchronizeCollection(nodes);

        Hook();
    }

    private XmlNodeList GetResultNodeList(XmlDocument doc)
    {
        Debug.Assert(doc != null);

        XmlNodeList nodes = null;
        if (doc.DocumentElement != null)
        {
            // if no XPath is specified, use the root node by default
            var xpath = string.IsNullOrEmpty(XPath) ? "/" : XPath;

            try
            {
                if (XmlNamespaceManager != null)
                    nodes = doc.SelectNodes(xpath, XmlNamespaceManager);
                else
                    nodes = doc.SelectNodes(xpath);
            }
            catch (XPathException xe)
            {
                if (TraceData.IsEnabled)
                    TraceData.TraceAndNotify(TraceEventType.Error, TraceData.XmlDPSelectNodesFailed, null,
                        [xpath, xe],
                        [xe]);
            }
        }

        return nodes;
    }


    private class XmlIslandSerializer : IXmlSerializable
    {
        private readonly XmlDataProvider _host;

        internal XmlIslandSerializer(XmlDataProvider host)
        {
            _host = host;
        }

        public XmlSchema GetSchema()
        {
            // IXmlSerializable spec unclear what to return if no schema known
            return null;
        }

        public void WriteXml(XmlWriter writer)
        {
            var doc = _host.DocumentForSerialization;
            doc?.Save(writer);
        }

        public void ReadXml(XmlReader reader)
        {
            _host.ParseInline(reader);
        }
    }
}