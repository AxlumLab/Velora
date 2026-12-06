// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//     An AnnotationStore subclass based on XML streams.  Processes XML
//     streams and returns CAF 2.0 OM objects.  Useful to other
//     AnnotationStore subclass who can get an XML stream of their
//     content.
//     Spec: CAF Storage Spec.doc
//


using System.IO;
using System.Windows.Markup;
using System.Xml;
using System.Xml.XPath;
using MS.Internal;
using MS.Internal.Annotations;
using MS.Internal.Annotations.Storage;
using MS.Utility;

namespace System.Windows.Annotations.Storage;

public sealed class XmlStreamStore : AnnotationStore
{
    //predefined namespaces
    private static readonly Dictionary<Uri, IList<Uri>> _predefinedNamespaces;

    // Serializer for Annotations
    private static readonly Serializer _serializer = new(typeof(Annotation));

    // Boolean flag represents whether the store should perform a flush
    // after every operation or not
    private bool _autoFlush;


    // Dirty bit for the store's in-memory cache
    private bool _dirty;

    // XmlDocument used as an in-memory cache of the stream's XML content
    private XmlDocument _document;

    //list of ignored namespaces during XmlLoad
    private List<Uri> _ignoredNamespaces = new();

    // Namespace manager used for all queries.
    private XmlNamespaceManager _namespaceManager;

    // The xpath navigator used to navigate the annotations Xml stream
    private XPathNavigator _rootNavigator;

    // map that holds AnnotationId->Annotation
    private StoreAnnotationsMap _storeAnnotationsMap;

    // Stream passed in by the creator of this instance.
    private Stream _stream;

    // XmlCompatibilityReader - we need to hold that one open, so the underlying stream stays open too
    // if the store is disposed the reader will be disposed and the stream will be closed too.
    private XmlCompatibilityReader _xmlCompatibilityReader;


    static XmlStreamStore()
    {
        _predefinedNamespaces = new Dictionary<Uri, IList<Uri>>(6);
        _predefinedNamespaces.Add(new Uri(AnnotationXmlConstants.Namespaces.CoreSchemaNamespace), null);
        _predefinedNamespaces.Add(new Uri(AnnotationXmlConstants.Namespaces.BaseSchemaNamespace), null);
        _predefinedNamespaces.Add(new Uri(XamlReaderHelper.DefaultNamespaceURI), null);
    }

    public XmlStreamStore(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        if (!stream.CanSeek)
            throw new ArgumentException(SR.StreamDoesNotSupportSeek);

        SetStream(stream, null);
    }

    public XmlStreamStore(Stream stream, IDictionary<Uri, IList<Uri>> knownNamespaces)
    {
        ArgumentNullException.ThrowIfNull(stream);

        SetStream(stream, knownNamespaces);
    }


    public override bool AutoFlush
    {
        get
        {
            lock (SyncRoot)
            {
                return _autoFlush;
            }
        }
        set
        {
            lock (SyncRoot)
            {
                _autoFlush = value;

                // Commit anything that needs to be committed up to this point
                if (_autoFlush) Flush();
            }
        }
    }

    public IList<Uri> IgnoredNamespaces => _ignoredNamespaces;

    public static IList<Uri> WellKnownNamespaces
    {
        get
        {
            var res = new Uri[_predefinedNamespaces.Keys.Count];
            _predefinedNamespaces.Keys.CopyTo(res, 0);
            return res;
        }
    }


    public override void AddAnnotation(Annotation newAnnotation)
    {
        ArgumentNullException.ThrowIfNull(newAnnotation);

        // We are going to modify internal data. Lock the object
        // to avoid modifications from other threads
        lock (SyncRoot)
        {
            //fire trace event
            EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.AddAnnotationBegin);
            try
            {
                CheckStatus();

                var editor = GetAnnotationNodeForId(newAnnotation.Id);

                // we are making sure that the newAnnotation doesn't already exist in the store
                if (editor != null)
                    throw new ArgumentException(SR.AnnotationAlreadyExists, nameof(newAnnotation));

                // we are making sure that the newAnnotation doesn't already exist in the store map
                if (_storeAnnotationsMap.FindAnnotation(newAnnotation.Id) != null)
                    throw new ArgumentException(SR.AnnotationAlreadyExists, nameof(newAnnotation));

                // simply add the annotation to the map to save on performance
                // notice that we need to tell the map that this instance of the annotation is dirty
                _storeAnnotationsMap.AddAnnotation(newAnnotation, true);
            }
            finally
            {
                //fire trace event
                EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.AddAnnotationEnd);
            }
        }

        OnStoreContentChanged(new StoreContentChangedEventArgs(StoreContentAction.Added, newAnnotation));
    }

    public override Annotation DeleteAnnotation(Guid annotationId)
    {
        Annotation annotation = null;

        // We are now going to modify internal data. Lock the object
        // to avoid modifications from other threads
        lock (SyncRoot)
        {
            //fire trace event
            EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.DeleteAnnotationBegin);

            try
            {
                CheckStatus();

                annotation = _storeAnnotationsMap.FindAnnotation(annotationId);

                var editor = GetAnnotationNodeForId(annotationId);
                if (editor != null)
                {
                    // Only deserialize the annotation if its not already in our map
                    annotation ??= (Annotation)_serializer.Deserialize(editor.ReadSubtree());
                    editor.DeleteSelf();
                }

                // Remove the instance from the map
                _storeAnnotationsMap.RemoveAnnotation(annotationId);

                // notice that in Add we add the annotation to the map only
                // but in delete we delete it from both to the Xml and the map
            }
            finally
            {
                //fire trace event
                EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.DeleteAnnotationEnd);
            }
        }

        // Only fire notification if we actually removed an annotation
        if (annotation != null)
            OnStoreContentChanged(new StoreContentChangedEventArgs(StoreContentAction.Deleted, annotation));

        return annotation;
    }

    public override IList<Annotation> GetAnnotations(ContentLocator anchorLocator)
    {
        // First we generate the XPath expression
        ArgumentNullException.ThrowIfNull(anchorLocator);

        if (anchorLocator.Parts == null)
            throw new ArgumentNullException("anchorLocator.Parts");

        //fire trace event
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.GetAnnotationByLocBegin);
        IList<Annotation> annotations = null;
        try
        {
            var query =
                $@"//{AnnotationXmlConstants.Prefixes.CoreSchemaPrefix}:{AnnotationXmlConstants.Elements.ContentLocator}";

            if (anchorLocator.Parts.Count > 0)
            {
                query += @"/child::*[1]/self::";
                for (var i = 0; i < anchorLocator.Parts.Count; i++)
                    if (anchorLocator.Parts[i] != null)
                    {
                        if (i > 0) query += @"/following-sibling::";

                        var fragment = anchorLocator.Parts[i].GetQueryFragment(_namespaceManager);

                        if (fragment != null)
                            query += fragment;
                        else
                            query += "*";
                    }
            }

            query +=
                $@"/ancestor::{AnnotationXmlConstants.Prefixes.CoreSchemaPrefix}:Anchors/ancestor::{AnnotationXmlConstants.Prefixes.CoreSchemaPrefix}:Annotation";

            annotations = InternalGetAnnotations(query, anchorLocator);
        }
        finally
        {
            //fire trace event
            EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.GetAnnotationByLocEnd);
        }

        return annotations;
    }

    public override IList<Annotation> GetAnnotations()
    {
        IList<Annotation> annotations = null;
        //fire trace event
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.GetAnnotationsBegin);
        try
        {
            var query = $"//{AnnotationXmlConstants.Prefixes.CoreSchemaPrefix}:Annotation";

            annotations = InternalGetAnnotations(query, null);
        }
        finally
        {
            EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.GetAnnotationsEnd);
        }

        return annotations;
    }

    public override Annotation GetAnnotation(Guid annotationId)
    {
        lock (SyncRoot)
        {
            Annotation annotation = null;
            //fire trace event
            EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.GetAnnotationByIdBegin);
            try
            {
                CheckStatus();

                annotation = _storeAnnotationsMap.FindAnnotation(annotationId);

                // If there is no pre-existing instance, we deserialize and create an instance.
                if (annotation != null) return annotation;

                var editor = GetAnnotationNodeForId(annotationId);
                if (editor != null)
                {
                    annotation = (Annotation)_serializer.Deserialize(editor.ReadSubtree());

                    // Add the new instance to the map
                    _storeAnnotationsMap.AddAnnotation(annotation, false);
                }
            }
            finally
            {
                //fire trace event
                EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.GetAnnotationByIdEnd);
            }

            return annotation;
        }
    }

    public override void Flush()
    {
        lock (SyncRoot)
        {
            CheckStatus();
            if (!_stream.CanWrite) throw new UnauthorizedAccessException(SR.StreamCannotBeWritten);

            if (_dirty)
            {
                SerializeAnnotations();
                _stream.Position = 0;
                _stream.SetLength(0);
                _document.PreserveWhitespace = true;
                _document.Save(_stream);
                _stream.Flush();
                _dirty = false;
            }
        }
    }

    public static IList<Uri> GetWellKnownCompatibleNamespaces(Uri name)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (_predefinedNamespaces.ContainsKey(name))
            return _predefinedNamespaces[name];
        return null;
    }


    protected override void Dispose(bool disposing)
    {
        //call the base class first to set _disposed to false
        //in order to avoid working with the store when the resources
        //are released
        base.Dispose(disposing);

        if (disposing) Cleanup();
    }

    protected override void OnStoreContentChanged(StoreContentChangedEventArgs e)
    {
        lock (SyncRoot)
        {
            _dirty = true;
        }

        base.OnStoreContentChanged(e);
    }


    private List<Guid> FindAnnotationIds(string queryExpression)
    {
        Invariant.Assert(queryExpression != null && queryExpression.Length > 0,
            "Invalid query expression");

        Guid annId;
        List<Guid> retObj = null;

        // Lock the object so nobody can change the document
        // while the query is executed
        lock (SyncRoot)
        {
            CheckStatus();

            var navigator = _document.CreateNavigator();
            var iterator = navigator.Select(queryExpression, _namespaceManager);

            if (iterator != null && iterator.Count > 0)
            {
                retObj = new List<Guid>(iterator.Count);
                foreach (XPathNavigator node in iterator)
                {
                    var nodeId = node.GetAttribute("Id", "");
                    if (string.IsNullOrEmpty(nodeId))
                        throw new XmlException(SR.Format(SR.RequiredAttributeMissing,
                            AnnotationXmlConstants.Attributes.Id, AnnotationXmlConstants.Elements.Annotation));

                    try
                    {
                        annId = XmlConvert.ToGuid(nodeId);
                    }
                    catch (FormatException fe)
                    {
                        throw new InvalidOperationException(SR.CannotParseId, fe);
                    }

                    retObj.Add(annId);
                }
            }
            else
            {
                retObj = new List<Guid>(0);
            }
        }

        return retObj;
    }

    private void HandleAuthorChanged(object sender, AnnotationAuthorChangedEventArgs e)
    {
        lock (SyncRoot)
        {
            _dirty = true;
        }

        OnAuthorChanged(e);
    }

    private void HandleAnchorChanged(object sender, AnnotationResourceChangedEventArgs e)
    {
        lock (SyncRoot)
        {
            _dirty = true;
        }

        OnAnchorChanged(e);
    }

    private void HandleCargoChanged(object sender, AnnotationResourceChangedEventArgs e)
    {
        lock (SyncRoot)
        {
            _dirty = true;
        }

        OnCargoChanged(e);
    }

    private IList<Annotation> MergeAndCacheAnnotations(Dictionary<Guid, Annotation> mapAnnotations,
        List<Guid> storeAnnotationsId)
    {
        // first put all annotations from the map in the return list
        List<Annotation> annotations = new(mapAnnotations.Values);

        // there three possible conditions
        // 1- An annotation exists in xml and in the store map results
        // 2- An annotation exists in xml and not in the store map results
        //      2-1- The annotation is found in the map
        //      2-2- The annotation is not found in the map

        // Now, we need to find annotations in the store that are not in the map results
        // and verify that they should be serialized
        foreach (var annotationId in storeAnnotationsId)
        {
            var foundInMapResults = mapAnnotations.TryGetValue(annotationId, out var annot);
            if (!foundInMapResults)
            {
                // it is not in the map - get it from the store
                annot = GetAnnotation(annotationId);
                annotations.Add(annot);
            }
        }

        return annotations;
    }

    private IList<Annotation> InternalGetAnnotations(string query, ContentLocator anchorLocator)
    {
        // anchorLocator being null is handled appropriately below
        Invariant.Assert(query != null, "Parameter 'query' is null.");

        lock (SyncRoot)
        {
            CheckStatus();

            var annotationIds = FindAnnotationIds(query);
            Dictionary<Guid, Annotation> annotations = null;

            // Now, get the annotations in the map that satisfies the query criterion
            if (anchorLocator == null)
                annotations = _storeAnnotationsMap.FindAnnotations();
            else
                annotations = _storeAnnotationsMap.FindAnnotations(anchorLocator);

            // merge both query results
            return MergeAndCacheAnnotations(annotations, annotationIds);
        }
    }


    private void LoadStream(IDictionary<Uri, IList<Uri>> knownNamespaces)
    {
        //check input data first
        CheckKnownNamespaces(knownNamespaces);

        lock (SyncRoot)
        {
            _document = new XmlDocument
            {
                PreserveWhitespace = false
            };
            if (_stream.Length == 0)
            {
                _document.LoadXml(
                    $"<?xml version=\"1.0\" encoding=\"utf-8\"?> <{AnnotationXmlConstants.Prefixes.CoreSchemaPrefix}:Annotations xmlns:{AnnotationXmlConstants.Prefixes.CoreSchemaPrefix}=\"{AnnotationXmlConstants.Namespaces.CoreSchemaNamespace}\" xmlns:{AnnotationXmlConstants.Prefixes.BaseSchemaPrefix}=\"{AnnotationXmlConstants.Namespaces.BaseSchemaNamespace}\" />");
            }
            else
            {
                _xmlCompatibilityReader = SetupReader(knownNamespaces);
                _document.Load(_xmlCompatibilityReader);
            }

            _namespaceManager = new XmlNamespaceManager(_document.NameTable);
            _namespaceManager.AddNamespace(AnnotationXmlConstants.Prefixes.CoreSchemaPrefix,
                AnnotationXmlConstants.Namespaces.CoreSchemaNamespace);
            _namespaceManager.AddNamespace(AnnotationXmlConstants.Prefixes.BaseSchemaPrefix,
                AnnotationXmlConstants.Namespaces.BaseSchemaNamespace);

            // This use of an iterator is necessary because SelectSingleNode isn't available in the PD3
            // drop of the CLR.  Eventually we should be able to call SelectSingleNode and not have to
            // use an iterator to get a single node.

            var navigator = _document.CreateNavigator();
            var iterator = navigator.Select($"//{AnnotationXmlConstants.Prefixes.CoreSchemaPrefix}:Annotations",
                _namespaceManager);
            Invariant.Assert(iterator.Count == 1, "More than one annotation returned for the query");

            iterator.MoveNext();
            _rootNavigator = iterator.Current;
        }
    }

    private void CheckKnownNamespaces(IDictionary<Uri, IList<Uri>> knownNamespaces)
    {
        if (knownNamespaces == null)
            return;

        IList<Uri> allNamespaces = new List<Uri>();

        //add AnnotationFramework namespaces
        foreach (var name in _predefinedNamespaces.Keys) allNamespaces.Add(name);

        //add external namespaces
        foreach (var knownNamespace in knownNamespaces.Keys)
        {
            if (knownNamespace == null) throw new ArgumentException(SR.NullUri, nameof(knownNamespaces));
            if (allNamespaces.Contains(knownNamespace))
                throw new ArgumentException(SR.DuplicatedUri, nameof(knownNamespaces));
            allNamespaces.Add(knownNamespace);
        }

        // check compatible namespaces
        foreach (var item in knownNamespaces)
            if (item.Value != null)
                foreach (var name in item.Value)
                {
                    if (name == null) throw new ArgumentException(SR.NullUri, nameof(knownNamespaces));

                    if (allNamespaces.Contains(name))
                        throw new ArgumentException(SR.DuplicatedCompatibleUri, nameof(knownNamespaces));
                    allNamespaces.Add(name);
                } //foreach
        //if
        //foreach
    }

    private XmlCompatibilityReader SetupReader(IDictionary<Uri, IList<Uri>> knownNamespaces)
    {
        IList<string> supportedNamespaces = new List<string>();

        //add AnnotationFramework namespaces
        foreach (var name in _predefinedNamespaces.Keys) supportedNamespaces.Add(name.ToString());

        //add external namespaces
        if (knownNamespaces != null)
            foreach (var knownNamespace in knownNamespaces.Keys)
            {
                Debug.Assert(knownNamespace != null, "null knownNamespace");
                supportedNamespaces.Add(knownNamespace.ToString());
            }

        //create XmlCompatibilityReader first
        XmlCompatibilityReader reader = new(new XmlTextReader(_stream),
            IsXmlNamespaceSupported, supportedNamespaces);

        // Declare compatibility.
        // Skip the Framework ones because they are all null in this version
        if (knownNamespaces != null)
            foreach (var item in knownNamespaces)
                if (item.Value != null)
                    foreach (var name in item.Value)
                    {
                        Debug.Assert(name != null, "null compatible namespace");
                        reader.DeclareNamespaceCompatibility(item.Key.ToString(), name.ToString());
                    } //foreach
        //if
        //foreach

        //if
        //cleanup the _ignoredNamespaces
        _ignoredNamespaces.Clear();
        return reader;
    }

    private bool IsXmlNamespaceSupported(string xmlNamespace, out string newXmlNamespace)
    {
        //store the namespace if needed
        if (!string.IsNullOrEmpty(xmlNamespace))
        {
            if (!Uri.IsWellFormedUriString(xmlNamespace, UriKind.RelativeOrAbsolute))
                throw new ArgumentException(SR.Format(SR.InvalidNamespace, xmlNamespace), nameof(xmlNamespace));
            Uri namespaceUri = new(xmlNamespace, UriKind.RelativeOrAbsolute);
            if (!_ignoredNamespaces.Contains(namespaceUri))
                _ignoredNamespaces.Add(namespaceUri);
        }

        newXmlNamespace = null;
        return false;
    }


    private XPathNavigator GetAnnotationNodeForId(Guid id)
    {
        XPathNavigator navigator = null;

        lock (SyncRoot)
        {
            var tempNavigator = _document.CreateNavigator();

            // This use of an iterator is necessary because SelectSingleNode isn't available in the PD3
            // drop of the CLR.  Eventually we should be able to call SelectSingleNode and not have to
            // use an iterator to get a single node.

            // We use XmlConvert.ToString to turn the Guid into a string because
            // that's what is used by the Annotation's serialization methods.
            var iterator =
                tempNavigator.Select(
                    $@"//{AnnotationXmlConstants.Prefixes.CoreSchemaPrefix}:Annotation[@Id=""{XmlConvert.ToString(id)}""]",
                    _namespaceManager);
            if (iterator.MoveNext()) navigator = iterator.Current;
        }

        return navigator;
    }

    private void CheckStatus()
    {
        lock (SyncRoot)
        {
            if (IsDisposed)
                throw new ObjectDisposedException(null, SR.ObjectDisposed_StoreClosed);

            if (_stream == null)
                throw new InvalidOperationException(SR.StreamNotSet);
        }
    }

    private void SerializeAnnotations()
    {
        var mapAnnotations = _storeAnnotationsMap.FindDirtyAnnotations();
        foreach (var annotation in mapAnnotations)
        {
            var editor = GetAnnotationNodeForId(annotation.Id);
            if (editor == null)
            {
                editor = _rootNavigator.CreateNavigator();
                var writer = editor.AppendChild();
                _serializer.Serialize(writer, annotation);
                writer.Close();
            }
            else
            {
                var writer = editor.InsertBefore();
                _serializer.Serialize(writer, annotation);
                writer.Close();
                editor.DeleteSelf();
            }
        }

        _storeAnnotationsMap.ValidateDirtyAnnotations();
    }

    private void Cleanup()
    {
        lock (SyncRoot)
        {
            _xmlCompatibilityReader = null;
            _ignoredNamespaces = null;
            _stream = null;
            _document = null;
            _rootNavigator = null;
            _storeAnnotationsMap = null;
        }
    }

    private void SetStream(Stream stream, IDictionary<Uri, IList<Uri>> knownNamespaces)
    {
        try
        {
            lock (SyncRoot)
            {
                _storeAnnotationsMap =
                    new StoreAnnotationsMap(HandleAuthorChanged, HandleAnchorChanged, HandleCargoChanged);
                _stream = stream;
                LoadStream(knownNamespaces);
            }
        }
        catch
        {
            Cleanup();
            throw;
        }
    }
}