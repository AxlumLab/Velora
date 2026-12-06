// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//     ContentLocatorGroup represents a set of Locators.  This is used to 
//     model an anchor that is made up of several separately identifiable
//     pieces such as a set of Visio objects.
//
//     Spec: Simplifying Store Cache Model.doc
//

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Xml;
using System.Xml.Schema;
using System.Xml.Serialization;
using MS.Internal;
using MS.Internal.Annotations;

namespace System.Windows.Annotations;

[XmlRoot(Namespace = AnnotationXmlConstants.Namespaces.CoreSchemaNamespace,
    ElementName = AnnotationXmlConstants.Elements.ContentLocatorGroup)]
public sealed class ContentLocatorGroup : ContentLocatorBase, IXmlSerializable
{
    private AnnotationObservableCollection<ContentLocator> _locators;


    public ContentLocatorGroup()
    {
        _locators = new AnnotationObservableCollection<ContentLocator>();
        _locators.CollectionChanged += OnCollectionChanged;
    }


    public Collection<ContentLocator> Locators => _locators;


    public XmlSchema GetSchema()
    {
        return null;
    }

    public void WriteXml(XmlWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);

        var prefix = writer.LookupPrefix(AnnotationXmlConstants.Namespaces.CoreSchemaNamespace);
        if (prefix == null)
            writer.WriteAttributeString(AnnotationXmlConstants.Prefixes.XmlnsPrefix,
                AnnotationXmlConstants.Prefixes.CoreSchemaPrefix, null,
                AnnotationXmlConstants.Namespaces.CoreSchemaNamespace);

        foreach (ContentLocatorBase locator in _locators)
            if (locator != null)
                AnnotationResource.ListSerializer.Serialize(writer, locator);
    }

    public void ReadXml(XmlReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);

        // We expect no attributes on a "ContentLocatorGroup", 
        // so throw using the name of one of the unexpected attributes
        Annotation.CheckForNonNamespaceAttribute(reader, AnnotationXmlConstants.Elements.ContentLocatorGroup);

        if (!reader.IsEmptyElement)
        {
            reader.Read(); // Reads the start of the "ContentLocatorGroup" element

            // Consume everything inside of the ContentLocatorGroup tag.
            while (!(AnnotationXmlConstants.Elements.ContentLocatorGroup == reader.LocalName &&
                     XmlNodeType.EndElement == reader.NodeType))
                // If a child node is a <ContentLocatorBase>, deserialize a ContentLocatorBase
                if (AnnotationXmlConstants.Elements.ContentLocator == reader.LocalName)
                {
                    var locator = (ContentLocator)AnnotationResource.ListSerializer.Deserialize(reader);
                    _locators.Add(locator);
                }
                else
                {
                    // The ContentLocatorGroup contains a child that is not a ContentLocatorBase or 
                    // text.  This isn't valid in the schema so we throw.
                    throw new XmlException(SR.Format(SR.InvalidXmlContent,
                        AnnotationXmlConstants.Elements.ContentLocatorGroup));
                }
        }

        reader.Read(); // Reads the end of the "ContentLocatorGroup" element (or whole element if empty)
    }


    public override object Clone()
    {
        ContentLocatorGroup clone = new();

        foreach (var loc in _locators) clone.Locators.Add((ContentLocator)loc.Clone());

        return clone;
    }


    internal override ContentLocatorBase Merge(ContentLocatorBase other)
    {
        if (other == null)
            return this;

        ContentLocator firstRight = null;
        if (other is ContentLocatorGroup locatorGroup)
        {
            List<ContentLocatorBase> tempList = new(locatorGroup.Locators.Count * (Locators.Count - 1));
            foreach (var left in Locators)
            {
                foreach (var right in locatorGroup.Locators)
                    if (firstRight == null)
                    {
                        firstRight = right;
                    }
                    else
                    {
                        var clone = (ContentLocator)left.Clone();
                        clone.Append(right);
                        tempList.Add(clone);
                    }

                // No need to clone or add here - just use the locator
                // already in the ContentLocatorGroup
                left.Append(firstRight);
                firstRight = null;
            }

            foreach (ContentLocator list in tempList) Locators.Add(list);
        }
        else
        {
            var otherLoc = other as ContentLocator;
            Invariant.Assert(otherLoc != null,
                "other should be of type ContentLocator"); // Only other possible type for the ContentLocatorBase

            foreach (var loc in Locators) loc.Append(otherLoc);
        }

        return this;
    }


    private void OnCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        FireLocatorChanged("Locators");
    }
}