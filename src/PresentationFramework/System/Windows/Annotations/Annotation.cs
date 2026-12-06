// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//     Annotation class is the top-level Object Model class for the
//     annotation framework.  It represents a single annotation with
//     all of its anchoring and content data.
//
//     Spec: Simplifying Store Cache Model.doc
//


using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Xml;
using System.Xml.Schema;
using System.Xml.Serialization;
using MS.Internal;
using MS.Internal.Annotations;
using MS.Utility;

namespace System.Windows.Annotations;

public enum AnnotationAction
{
    Added,
    Removed,
    Modified
}

[XmlRoot(Namespace = AnnotationXmlConstants.Namespaces.CoreSchemaNamespace,
    ElementName = AnnotationXmlConstants.Elements.Annotation)]
public sealed class Annotation : IXmlSerializable
{
    private const char Colon = ':';

    private static Serializer _ResourceSerializer;

    private AnnotationResourceCollection _anchors;

    private ObservableCollection<string> _authors;

    private AnnotationResourceCollection _cargos;

    private DateTime _created;


    private Guid _id;

    private DateTime _modified;


    public Annotation()
    {
        // Should only be used from XML serialization.  This instance will
        // not be a valid Annotation if used outside of serialization.

        _id = Guid.Empty;
        _created = DateTime.MinValue;
        _modified = DateTime.MinValue;

        Init();
    }

    public Annotation(XmlQualifiedName annotationType)
    {
        ArgumentNullException.ThrowIfNull(annotationType);
        if (string.IsNullOrEmpty(annotationType.Name))
            throw new ArgumentException(SR.TypeNameMustBeSpecified, "annotationType.Name"); // needs better message
        if (string.IsNullOrEmpty(annotationType.Namespace))
            throw new ArgumentException(SR.TypeNameMustBeSpecified, "annotationType.Namespace"); //needs better message

        _id = Guid.NewGuid();
        AnnotationType = annotationType;

        // For an new instance of Annotation, _created should be == with _modified
        _created = DateTime.Now;
        _modified = _created;

        Init();
    }

    public Annotation(XmlQualifiedName annotationType, Guid id, DateTime creationTime, DateTime lastModificationTime)
    {
        ArgumentNullException.ThrowIfNull(annotationType);
        if (string.IsNullOrEmpty(annotationType.Name))
            throw new ArgumentException(SR.TypeNameMustBeSpecified, "annotationType.Name"); //needs better message
        if (string.IsNullOrEmpty(annotationType.Namespace))
            throw new ArgumentException(SR.TypeNameMustBeSpecified, "annotationType.Namespace"); //needs better message

        if (id.Equals(Guid.Empty)) throw new ArgumentException(SR.InvalidGuid, nameof(id));
        if (lastModificationTime.CompareTo(creationTime) < 0)
            throw new ArgumentException(SR.ModificationEarlierThanCreation, nameof(lastModificationTime));
        _id = id;
        AnnotationType = annotationType;

        _created = creationTime;
        _modified = lastModificationTime;

        Init();
    }


    public Guid Id => _id;

    public XmlQualifiedName AnnotationType { get; private set; }

    public DateTime CreationTime => _created;

    public DateTime LastModificationTime => _modified;

    public Collection<string> Authors => _authors;

    public Collection<AnnotationResource> Anchors => _anchors;

    public Collection<AnnotationResource> Cargos => _cargos;


    private static Serializer ResourceSerializer
    {
        get
        {
            _ResourceSerializer ??= new Serializer(typeof(AnnotationResource));
            return _ResourceSerializer;
        }
    }


    public XmlSchema GetSchema()
    {
        return null;
    }

    public void WriteXml(XmlWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);

        //fire trace event
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.SerializeAnnotationBegin);
        try
        {
            if (string.IsNullOrEmpty(writer.LookupPrefix(AnnotationXmlConstants.Namespaces.CoreSchemaNamespace)))
                writer.WriteAttributeString(AnnotationXmlConstants.Prefixes.XmlnsPrefix,
                    AnnotationXmlConstants.Prefixes.CoreSchemaPrefix, null,
                    AnnotationXmlConstants.Namespaces.CoreSchemaNamespace);
            if (string.IsNullOrEmpty(writer.LookupPrefix(AnnotationXmlConstants.Namespaces.BaseSchemaNamespace)))
                writer.WriteAttributeString(AnnotationXmlConstants.Prefixes.XmlnsPrefix,
                    AnnotationXmlConstants.Prefixes.BaseSchemaPrefix, null,
                    AnnotationXmlConstants.Namespaces.BaseSchemaNamespace);

            if (AnnotationType == null) throw new InvalidOperationException(SR.CannotSerializeInvalidInstance);

            // XmlConvert.ToString is [Obsolete]
#pragma warning disable 0618

            writer.WriteAttributeString(AnnotationXmlConstants.Attributes.Id, XmlConvert.ToString(_id));
            writer.WriteAttributeString(AnnotationXmlConstants.Attributes.CreationTime, XmlConvert.ToString(_created));
            writer.WriteAttributeString(AnnotationXmlConstants.Attributes.LastModificationTime,
                XmlConvert.ToString(_modified));

#pragma warning restore 0618

            writer.WriteStartAttribute(AnnotationXmlConstants.Attributes.TypeName);
            writer.WriteQualifiedName(AnnotationType.Name, AnnotationType.Namespace);
            writer.WriteEndAttribute();

            if (_authors != null && _authors.Count > 0)
            {
                writer.WriteStartElement(AnnotationXmlConstants.Elements.AuthorCollection,
                    AnnotationXmlConstants.Namespaces.CoreSchemaNamespace);
                foreach (var author in _authors)
                    if (author != null)
                        writer.WriteElementString(AnnotationXmlConstants.Prefixes.BaseSchemaPrefix,
                            AnnotationXmlConstants.Elements.StringAuthor,
                            AnnotationXmlConstants.Namespaces.BaseSchemaNamespace, author);

                writer.WriteEndElement();
            }

            if (_anchors != null && _anchors.Count > 0)
            {
                writer.WriteStartElement(AnnotationXmlConstants.Elements.AnchorCollection,
                    AnnotationXmlConstants.Namespaces.CoreSchemaNamespace);
                foreach (var anchor in _anchors)
                    if (anchor != null)
                        ResourceSerializer.Serialize(writer, anchor);

                writer.WriteEndElement();
            }

            if (_cargos != null && _cargos.Count > 0)
            {
                writer.WriteStartElement(AnnotationXmlConstants.Elements.CargoCollection,
                    AnnotationXmlConstants.Namespaces.CoreSchemaNamespace);
                foreach (var cargo in _cargos)
                    if (cargo != null)
                        ResourceSerializer.Serialize(writer, cargo);

                writer.WriteEndElement();
            }
        }
        finally
        {
            //fire trace event
            EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.SerializeAnnotationEnd);
        }
    }

    public void ReadXml(XmlReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);

        //fire trace event
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.DeserializeAnnotationBegin);

        XmlDocument doc = null;

        try
        {
            doc = new XmlDocument();

            ReadAttributes(reader);

            if (!reader.IsEmptyElement)
            {
                reader.Read(); // Read the remainder of the "Annotation" start tag

                while (!(XmlNodeType.EndElement == reader.NodeType &&
                         AnnotationXmlConstants.Elements.Annotation == reader.LocalName))
                    if (AnnotationXmlConstants.Elements.AnchorCollection == reader.LocalName)
                    {
                        CheckForNonNamespaceAttribute(reader, AnnotationXmlConstants.Elements.AnchorCollection);

                        if (!reader.IsEmptyElement)
                        {
                            reader.Read(); // Reads the "Anchors" start tag
                            while (!(AnnotationXmlConstants.Elements.AnchorCollection == reader.LocalName &&
                                     XmlNodeType.EndElement == reader.NodeType))
                            {
                                var anchor = (AnnotationResource)ResourceSerializer.Deserialize(reader);
                                _anchors.Add(anchor);
                            }
                        }

                        reader.Read(); // Reads the "Anchors" end tag (or whole tag if it was empty)
                    }
                    else if (AnnotationXmlConstants.Elements.CargoCollection == reader.LocalName)
                    {
                        CheckForNonNamespaceAttribute(reader, AnnotationXmlConstants.Elements.CargoCollection);

                        if (!reader.IsEmptyElement)
                        {
                            reader.Read(); // Reads the "Cargos" start tag
                            while (!(AnnotationXmlConstants.Elements.CargoCollection == reader.LocalName &&
                                     XmlNodeType.EndElement == reader.NodeType))
                            {
                                var cargo = (AnnotationResource)ResourceSerializer.Deserialize(reader);
                                _cargos.Add(cargo);
                            }
                        }

                        reader.Read(); // Reads the "Cargos" end tag (or whole tag if it was empty)
                    }
                    else if (AnnotationXmlConstants.Elements.AuthorCollection == reader.LocalName)
                    {
                        CheckForNonNamespaceAttribute(reader, AnnotationXmlConstants.Elements.AuthorCollection);

                        if (!reader.IsEmptyElement)
                        {
                            reader.Read(); // Reads the "Authors" start tag
                            while (!(AnnotationXmlConstants.Elements.AuthorCollection == reader.LocalName &&
                                     XmlNodeType.EndElement == reader.NodeType))
                            {
                                if (!(AnnotationXmlConstants.Elements.StringAuthor == reader.LocalName &&
                                      XmlNodeType.Element == reader.NodeType))
                                    throw new XmlException(SR.Format(SR.InvalidXmlContent,
                                        AnnotationXmlConstants.Elements.Annotation));

                                var node = doc.ReadNode(reader); // Reads the entire "StringAuthor" tag
                                if (!reader.IsEmptyElement) _authors.Add(node.InnerText);
                            }
                        }

                        reader.Read(); // Reads the "Authors" end tag (or whole tag if it was empty)
                    }
                    else
                    {
                        // The annotation must contain some invalid content which is not part of the schema.
                        throw new XmlException(SR.Format(SR.InvalidXmlContent,
                            AnnotationXmlConstants.Elements.Annotation));
                    }
            }

            reader.Read(); // Read the end of the "Annotation" tag (or the whole tag if its empty)
        }
        finally
        {
            //fire trace event
            EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.DeserializeAnnotationEnd);
        }
    }


    public event AnnotationAuthorChangedEventHandler AuthorChanged;

    public event AnnotationResourceChangedEventHandler AnchorChanged;

    public event AnnotationResourceChangedEventHandler CargoChanged;


    internal static bool IsNamespaceDeclaration(XmlReader reader)
    {
        Invariant.Assert(reader != null);

        // The reader is on a namespace declaration if:
        //   - the current node is an attribute AND either
        //     - the attribute has no prefix and local name is 'xmlns'
        //     - the attribute's prefix is 'xmlns' or 'xml'
        if (reader.NodeType == XmlNodeType.Attribute)
        {
            if (reader.Prefix.Length == 0)
            {
                if (reader.LocalName == AnnotationXmlConstants.Prefixes.XmlnsPrefix)
                    return true;
            }
            else
            {
                if (reader.Prefix is AnnotationXmlConstants.Prefixes.XmlnsPrefix or
                    AnnotationXmlConstants.Prefixes.XmlPrefix)
                    return true;
            }
        }

        return false;
    }

    internal static void CheckForNonNamespaceAttribute(XmlReader reader, string elementName)
    {
        Invariant.Assert(reader != null, "No reader supplied.");
        Invariant.Assert(elementName != null, "No element name supplied.");

        while (reader.MoveToNextAttribute())
        {
            // If the attribute is a namespace declaration we should ignore it
            if (IsNamespaceDeclaration(reader)) continue;

            throw new XmlException(SR.Format(SR.UnexpectedAttribute, reader.LocalName, elementName));
        }

        // We need to move the reader back to the original element the
        // attributes are on for the next reader operation.  Has no effect
        // if no attributes were looked at
        reader.MoveToContent();
    }


    private void ReadAttributes(XmlReader reader)
    {
        Invariant.Assert(reader != null, "No reader passed in.");

        Span<Range> segments = stackalloc Range[3];

        // Read all the attributes
        while (reader.MoveToNextAttribute())
        {
            var value = reader.Value;

            // Skip null and empty values - they will be treated the
            // same as if they weren't specified at all
            if (string.IsNullOrEmpty(value))
                continue;

            switch (reader.LocalName)
            {
                case AnnotationXmlConstants.Attributes.Id:
                    _id = XmlConvert.ToGuid(value);
                    break;

                // XmlConvert.ToDateTime is [Obsolete]
#pragma warning disable 0618

                case AnnotationXmlConstants.Attributes.CreationTime:
                    _created = XmlConvert.ToDateTime(value);
                    break;

                case AnnotationXmlConstants.Attributes.LastModificationTime:
                    _modified = XmlConvert.ToDateTime(value);
                    break;

#pragma warning restore 0618

                case AnnotationXmlConstants.Attributes.TypeName:
                    var typeName = value.AsSpan();
                    var segmentsLength = typeName.Split(segments, Colon, StringSplitOptions.TrimEntries);

                    if (segmentsLength == 1) // Contains only name
                    {
                        var name = typeName[segments[0]];
                        if (name.IsEmpty)
                            // Just a string of whitespace (empty string doesn't get processed)
                            throw new FormatException(SR.Format(SR.InvalidAttributeValue,
                                AnnotationXmlConstants.Attributes.TypeName));
                        AnnotationType = new XmlQualifiedName(name.ToString());
                    }
                    else if (segmentsLength == 2) //Contains both namespace:name
                    {
                        var @namespace = typeName[segments[0]];
                        var name = typeName[segments[1]];
                        if (@namespace.IsEmpty || name.IsEmpty)
                            // One colon, prefix or suffix is empty string or whitespace
                            throw new FormatException(SR.Format(SR.InvalidAttributeValue,
                                AnnotationXmlConstants.Attributes.TypeName));
                        AnnotationType = new XmlQualifiedName(name.ToString(),
                            reader.LookupNamespace(@namespace.ToString()));
                    }
                    else
                    {
                        // More than one colon
                        throw new FormatException(SR.Format(SR.InvalidAttributeValue,
                            AnnotationXmlConstants.Attributes.TypeName));
                    }

                    break;

                default:
                    if (!IsNamespaceDeclaration(reader))
                        throw new XmlException(SR.Format(SR.UnexpectedAttribute, reader.LocalName,
                            AnnotationXmlConstants.Elements.Annotation));
                    break;
            }
        }

        // Test to see if any required attribute was missing
        if (_id.Equals(Guid.Empty))
            throw new XmlException(SR.Format(SR.RequiredAttributeMissing, AnnotationXmlConstants.Attributes.Id,
                AnnotationXmlConstants.Elements.Annotation));
        if (_created.Equals(DateTime.MinValue))
            throw new XmlException(SR.Format(SR.RequiredAttributeMissing,
                AnnotationXmlConstants.Attributes.CreationTime, AnnotationXmlConstants.Elements.Annotation));
        if (_modified.Equals(DateTime.MinValue))
            throw new XmlException(SR.Format(SR.RequiredAttributeMissing,
                AnnotationXmlConstants.Attributes.LastModificationTime, AnnotationXmlConstants.Elements.Annotation));
        if (AnnotationType == null)
            throw new XmlException(SR.Format(SR.RequiredAttributeMissing, AnnotationXmlConstants.Attributes.TypeName,
                AnnotationXmlConstants.Elements.Annotation));

        // Move back to the parent "Annotation" element
        reader.MoveToContent();
    }

    private void OnCargoChanged(object sender, PropertyChangedEventArgs e)
    {
        FireResourceEvent((AnnotationResource)sender, AnnotationAction.Modified, CargoChanged);
    }

    private void OnCargosChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        var action = AnnotationAction.Added;
        IList changedItems = null;

        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add:
                action = AnnotationAction.Added;
                changedItems = e.NewItems;
                break;

            case NotifyCollectionChangedAction.Remove:
                action = AnnotationAction.Removed;
                changedItems = e.OldItems;
                break;

            case NotifyCollectionChangedAction.Replace:
                // For Replace we need to fire removes and adds.  As in other
                // event firing code - if a listener for one event throws the
                // rest of the events won't be fired.
                foreach (AnnotationResource cargo in e.OldItems)
                    FireResourceEvent(cargo, AnnotationAction.Removed, CargoChanged);
                changedItems = e.NewItems;
                break;

            case NotifyCollectionChangedAction.Move:
                // ignore - this only happens on sort
                break;

            case NotifyCollectionChangedAction.Reset:
                // ignore - this only happens on sort
                break;

            default:
                throw new NotSupportedException(SR.Format(SR.UnexpectedCollectionChangeAction, e.Action));
        }

        if (changedItems != null)
            foreach (AnnotationResource cargo in changedItems)
                FireResourceEvent(cargo, action, CargoChanged);
    }

    private void OnAnchorChanged(object sender, PropertyChangedEventArgs e)
    {
        FireResourceEvent((AnnotationResource)sender, AnnotationAction.Modified, AnchorChanged);
    }

    private void OnAnchorsChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        var action = AnnotationAction.Added;
        IList changedItems = null;

        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add:
                action = AnnotationAction.Added;
                changedItems = e.NewItems;
                break;

            case NotifyCollectionChangedAction.Remove:
                action = AnnotationAction.Removed;
                changedItems = e.OldItems;
                break;

            case NotifyCollectionChangedAction.Replace:
                // For Replace we need to fire removes and adds.  As in other
                // event firing code - if a listener for one event throws the
                // rest of the events won't be fired.
                foreach (AnnotationResource anchor in e.OldItems)
                    FireResourceEvent(anchor, AnnotationAction.Removed, AnchorChanged);
                changedItems = e.NewItems;
                break;

            case NotifyCollectionChangedAction.Move:
                // ignore - this only happens on sort
                break;

            case NotifyCollectionChangedAction.Reset:
                // ignore - this only happens on sort
                break;

            default:
                throw new NotSupportedException(SR.Format(SR.UnexpectedCollectionChangeAction, e.Action));
        }

        if (changedItems != null)
            foreach (AnnotationResource anchor in changedItems)
                FireResourceEvent(anchor, action, AnchorChanged);
    }

    private void OnAuthorsChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        var action = AnnotationAction.Added;
        IList changedItems = null;

        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add:
                action = AnnotationAction.Added;
                changedItems = e.NewItems;
                break;

            case NotifyCollectionChangedAction.Remove:
                action = AnnotationAction.Removed;
                changedItems = e.OldItems;
                break;

            case NotifyCollectionChangedAction.Replace:
                // For Replace we need to fire removes and adds.  As in other
                // event firing code - if a listener for one event throws the
                // rest of the events won't be fired.
                foreach (string author in e.OldItems) FireAuthorEvent(author, AnnotationAction.Removed);
                changedItems = e.NewItems;
                break;

            case NotifyCollectionChangedAction.Move:
                // ignore - this only happens on sort
                break;

            case NotifyCollectionChangedAction.Reset:
                // ignore - this only happens on sort
                break;

            default:
                throw new NotSupportedException(SR.Format(SR.UnexpectedCollectionChangeAction, e.Action));
        }

        if (changedItems != null)
            foreach (var author in changedItems)
                FireAuthorEvent(author, action);
    }

    private void FireAuthorEvent(object author, AnnotationAction action)
    {
        // 'author' can be null because null authors are allowed in the collection
        Invariant.Assert(action is >= AnnotationAction.Added and <= AnnotationAction.Modified,
            "Unknown AnnotationAction");

        // Always update the modification time before firing change events
        _modified = DateTime.Now;

        if (AuthorChanged != null) AuthorChanged(this, new AnnotationAuthorChangedEventArgs(this, action, author));
    }

    private void FireResourceEvent(AnnotationResource resource, AnnotationAction action,
        AnnotationResourceChangedEventHandler handlers)
    {
        // resource can be null - we allow that because it could be added or removed from the annotation.
        Invariant.Assert(action is >= AnnotationAction.Added and <= AnnotationAction.Modified,
            "Unknown AnnotationAction");

        // Always update the modification time before firing change events
        _modified = DateTime.Now;

        if (handlers != null) handlers(this, new AnnotationResourceChangedEventArgs(this, action, resource));
    }


    private void Init()
    {
        _cargos = new AnnotationResourceCollection();
        _cargos.ItemChanged += OnCargoChanged;
        _cargos.CollectionChanged += OnCargosChanged;
        _anchors = new AnnotationResourceCollection();
        _anchors.ItemChanged += OnAnchorChanged;
        _anchors.CollectionChanged += OnAnchorsChanged;
        _authors = new ObservableCollection<string>();
        _authors.CollectionChanged += OnAuthorsChanged;
    }
}