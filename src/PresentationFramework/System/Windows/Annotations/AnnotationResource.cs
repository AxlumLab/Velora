// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//     Resource represents a portion of content.  It can refer to the content
//     or directly contain the content, or both.  They are used to model anchors
//     and cargos of annotations.
//
//     Spec: Simplifying Store Cache Model.doc
//


using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Xml;
using System.Xml.Schema;
using System.Xml.Serialization;
using MS.Internal;
using MS.Internal.Annotations;

namespace System.Windows.Annotations;

[XmlRoot(Namespace = AnnotationXmlConstants.Namespaces.CoreSchemaNamespace,
    ElementName = AnnotationXmlConstants.Elements.Resource)]
public sealed class AnnotationResource : IXmlSerializable, INotifyPropertyChanged2, IOwnedObject
{
    private static Serializer s_ListSerializer;

    private static Serializer s_LocatorGroupSerializer;

    private XmlElementCollection _contents;


    private AnnotationObservableCollection<ContentLocatorBase> _locators;

    private string _name;

    private PropertyChangedEventHandler _propertyChanged;


    public AnnotationResource()
    {
        Id = Guid.NewGuid();
    }

    public AnnotationResource(string name)
        : this()
    {
        ArgumentNullException.ThrowIfNull(name);

        _name = name;
        Id = Guid.NewGuid();
    }

    public AnnotationResource(Guid id)
    {
        if (Guid.Empty.Equals(id))
            throw new ArgumentException(SR.InvalidGuid, nameof(id));

        // Guid is a struct and cannot be null
        Id = id;
    }


    public Guid Id { get; private set; }

    public string Name
    {
        get => _name;
        set
        {
            var changed = false;
            if (_name == null)
            {
                if (value != null) changed = true;
            }
            else if (!_name.Equals(value))
            {
                changed = true;
            }

            _name = value;
            if (changed) FireResourceChanged("Name");
        }
    }

    public Collection<ContentLocatorBase> ContentLocators => InternalLocators;

    public Collection<XmlElement> Contents => InternalContents;

    internal static Serializer ListSerializer
    {
        get
        {
            s_ListSerializer ??= new Serializer(typeof(ContentLocator));
            return s_ListSerializer;
        }
    }


    private AnnotationObservableCollection<ContentLocatorBase> InternalLocators
    {
        get
        {
            if (_locators == null)
            {
                _locators = new AnnotationObservableCollection<ContentLocatorBase>();
                _locators.CollectionChanged += OnLocatorsChanged;
            }

            return _locators;
        }
    }

    private XmlElementCollection InternalContents
    {
        get
        {
            if (_contents == null)
            {
                _contents = new XmlElementCollection();
                _contents.CollectionChanged += OnContentsChanged;
            }

            return _contents;
        }
    }

    private static Serializer LocatorGroupSerializer
    {
        get
        {
            s_LocatorGroupSerializer ??= new Serializer(typeof(ContentLocatorGroup));
            return s_LocatorGroupSerializer;
        }
    }


    event PropertyChangedEventHandler INotifyPropertyChanged.PropertyChanged
    {
        add => _propertyChanged += value;
        remove => _propertyChanged -= value;
    }


    bool IOwnedObject.Owned { get; set; }


    public XmlSchema GetSchema()
    {
        return null;
    }

    public void WriteXml(XmlWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);

        if (string.IsNullOrEmpty(writer.LookupPrefix(AnnotationXmlConstants.Namespaces.CoreSchemaNamespace)))
            writer.WriteAttributeString(AnnotationXmlConstants.Prefixes.XmlnsPrefix,
                AnnotationXmlConstants.Prefixes.CoreSchemaPrefix, null,
                AnnotationXmlConstants.Namespaces.CoreSchemaNamespace);

        writer.WriteAttributeString(AnnotationXmlConstants.Attributes.Id, XmlConvert.ToString(Id));
        if (_name != null) writer.WriteAttributeString(AnnotationXmlConstants.Attributes.ResourceName, _name);

        // Use the actual field here to avoid creating the collection for no reason
        if (_locators != null)
            foreach (var locator in _locators)
                if (locator != null)
                {
                    if (locator is ContentLocatorGroup)
                        LocatorGroupSerializer.Serialize(writer, locator);
                    else
                        ListSerializer.Serialize(writer, locator);
                }

        // Use the actual field here to avoid creating the collection for no reason
        if (_contents != null)
            foreach (var content in _contents)
                content?.WriteTo(writer);
    }

    public void ReadXml(XmlReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);

        XmlDocument doc = new();

        ReadAttributes(reader);

        if (!reader.IsEmptyElement)
        {
            reader.Read(); // Reads the remainder of "Resource" start tag

            while (!(AnnotationXmlConstants.Elements.Resource == reader.LocalName &&
                     XmlNodeType.EndElement == reader.NodeType))
                if (AnnotationXmlConstants.Elements.ContentLocatorGroup == reader.LocalName)
                {
                    var locator = (ContentLocatorBase)LocatorGroupSerializer.Deserialize(reader);
                    InternalLocators.Add(locator);
                }
                else if (AnnotationXmlConstants.Elements.ContentLocator == reader.LocalName)
                {
                    var locator = (ContentLocatorBase)ListSerializer.Deserialize(reader);
                    InternalLocators.Add(locator);
                }
                else if (XmlNodeType.Element == reader.NodeType)
                {
                    var element = doc.ReadNode(reader) as XmlElement;
                    InternalContents.Add(element);
                }
                else
                {
                    // The resource must contain a non-XmlElement child such as plain
                    // text which is not part of the schema.
                    throw new XmlException(SR.Format(SR.InvalidXmlContent, AnnotationXmlConstants.Elements.Resource));
                }
        }

        reader.Read(); // Reads the end of the "Resource" element (or whole element if empty)
    }


    private void ReadAttributes(XmlReader reader)
    {
        Invariant.Assert(reader != null, "No reader passed in.");

        // Use a temporary variable to determine if a Guid value
        // was actually provided.  The member variable is set in
        // the default ctor and can't be relied on for this.
        var tempId = Guid.Empty;

        // Read all the attributes
        while (reader.MoveToNextAttribute())
        {
            var value = reader.Value;

            // Skip null values - they will be treated the same as if
            // they weren't specified at all
            if (value == null)
                continue;

            switch (reader.LocalName)
            {
                case AnnotationXmlConstants.Attributes.Id:
                    tempId = XmlConvert.ToGuid(value);
                    break;

                case AnnotationXmlConstants.Attributes.ResourceName:
                    _name = value;
                    break;

                default:
                    if (!Annotation.IsNamespaceDeclaration(reader))
                        throw new XmlException(SR.Format(SR.UnexpectedAttribute, reader.LocalName,
                            AnnotationXmlConstants.Elements.Resource));
                    break;
            }
        }

        if (Guid.Empty.Equals(tempId))
            throw new XmlException(SR.Format(SR.RequiredAttributeMissing, AnnotationXmlConstants.Attributes.Id,
                AnnotationXmlConstants.Elements.Resource));

        Id = tempId;

        // Name attribute is optional, so no need to check it

        // Move back to the parent "Resource" element
        reader.MoveToContent();
    }

    private void OnLocatorsChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        FireResourceChanged("Locators");
    }

    private void OnContentsChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        FireResourceChanged("Contents");
    }

    private void FireResourceChanged(string name)
    {
        if (_propertyChanged != null) _propertyChanged(this, new PropertyChangedEventArgs(name));
    }
}