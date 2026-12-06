// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Xml;
using System.Xml.Schema;
using System.Xml.Serialization;
using MS.Internal;
using MS.Internal.Annotations;

namespace System.Windows.Annotations;

[XmlRoot(Namespace = AnnotationXmlConstants.Namespaces.CoreSchemaNamespace,
    ElementName = AnnotationXmlConstants.Elements.ContentLocator)]
public sealed class ContentLocator : ContentLocatorBase, IXmlSerializable
{
    private AnnotationObservableCollection<ContentLocatorPart> _parts;


    public ContentLocator()
    {
        _parts = new AnnotationObservableCollection<ContentLocatorPart>();
        _parts.CollectionChanged += OnCollectionChanged;
    }


    public Collection<ContentLocatorPart> Parts => _parts;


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
        prefix = writer.LookupPrefix(AnnotationXmlConstants.Namespaces.BaseSchemaNamespace);
        if (prefix == null)
            writer.WriteAttributeString(AnnotationXmlConstants.Prefixes.XmlnsPrefix,
                AnnotationXmlConstants.Prefixes.BaseSchemaPrefix, null,
                AnnotationXmlConstants.Namespaces.BaseSchemaNamespace);

        // Write each ContentLocatorPart as its own element
        foreach (var part in _parts)
        {
            prefix = writer.LookupPrefix(part.PartType.Namespace);
            if (string.IsNullOrEmpty(prefix)) prefix = "tmp";

            // ContentLocatorParts cannot write themselves out becuase the element
            // name is based on the part's type.  The ContentLocatorPart instance
            // has no way (through normal serialization) to change the element
            // name it writes out at runtime.
            writer.WriteStartElement(prefix, part.PartType.Name, part.PartType.Namespace);

            // Each name/value pair for the ContentLocatorPart becomes an attribute
            foreach (var pair in part.NameValuePairs)
            {
                writer.WriteStartElement(AnnotationXmlConstants.Elements.Item,
                    AnnotationXmlConstants.Namespaces.CoreSchemaNamespace);
                writer.WriteAttributeString(AnnotationXmlConstants.Attributes.ItemName, pair.Key);
                writer.WriteAttributeString(AnnotationXmlConstants.Attributes.ItemValue, pair.Value);
                writer.WriteEndElement();
            }

            writer.WriteEndElement();
        }
    }

    public void ReadXml(XmlReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);

        // We expect no attributes on a "ContentLocator", 
        // so throw using the name of one of the unexpected attributes
        Annotation.CheckForNonNamespaceAttribute(reader, AnnotationXmlConstants.Elements.ContentLocator);

        if (!reader.IsEmptyElement)
        {
            reader.Read(); // Reads the start of the "ContentLocator" element

            // ContentLocatorParts cannot write themselves out (see above).  They could read
            // themselves in but instead of having write code in one place and read 
            // code somewhere else - we keep it together in this class.
            while (!(AnnotationXmlConstants.Elements.ContentLocator == reader.LocalName &&
                     XmlNodeType.EndElement == reader.NodeType))
            {
                if (XmlNodeType.Element != reader.NodeType)
                    throw new XmlException(SR.Format(SR.InvalidXmlContent,
                        AnnotationXmlConstants.Elements.ContentLocator));

                ContentLocatorPart part = new(new XmlQualifiedName(reader.LocalName, reader.NamespaceURI));

                // Read each of the Item elements within the ContentLocatorPart
                if (!reader.IsEmptyElement)
                {
                    // We expect no attributes on a locator part tag, 
                    // so throw using the name of one of the unexpected attributes
                    Annotation.CheckForNonNamespaceAttribute(reader, part.PartType.Name);

                    reader.Read(); // Read the start of the locator part tag

                    while (!(XmlNodeType.EndElement == reader.NodeType && part.PartType.Name == reader.LocalName))
                        if (AnnotationXmlConstants.Elements.Item == reader.LocalName && reader.NamespaceURI ==
                            AnnotationXmlConstants.Namespaces.CoreSchemaNamespace)
                        {
                            string name = null;
                            string value = null;

                            while (reader.MoveToNextAttribute())
                                switch (reader.LocalName)
                                {
                                    case AnnotationXmlConstants.Attributes.ItemName:
                                        name = reader.Value;
                                        break;
                                    case AnnotationXmlConstants.Attributes.ItemValue:
                                        value = reader.Value;
                                        break;
                                    default:
                                        if (!Annotation.IsNamespaceDeclaration(reader))
                                            throw new XmlException(SR.Format(SR.UnexpectedAttribute, reader.LocalName,
                                                AnnotationXmlConstants.Elements.Item));
                                        break;
                                }

                            if (name == null)
                                throw new XmlException(SR.Format(SR.RequiredAttributeMissing,
                                    AnnotationXmlConstants.Attributes.ItemName, AnnotationXmlConstants.Elements.Item));
                            if (value == null)
                                throw new XmlException(SR.Format(SR.RequiredAttributeMissing,
                                    AnnotationXmlConstants.Attributes.ItemValue, AnnotationXmlConstants.Elements.Item));

                            reader.MoveToContent();

                            part.NameValuePairs.Add(name, value);

                            var isEmpty = reader.IsEmptyElement;

                            reader.Read(); // Read the beginning of the complete Item tag

                            if (!isEmpty)
                            {
                                if (!(XmlNodeType.EndElement == reader.NodeType &&
                                      AnnotationXmlConstants.Elements.Item == reader.LocalName))
                                    // Should not contain any content, only attributes
                                    throw new XmlException(SR.Format(SR.InvalidXmlContent,
                                        AnnotationXmlConstants.Elements.Item));

                                reader.Read(); // Read the end of the Item tag
                            }
                        }
                        else
                        {
                            // The locator part contains data other than just "Item" tags
                            throw new XmlException(SR.Format(SR.InvalidXmlContent, part.PartType.Name));
                        }
                }

                _parts.Add(part);

                reader.Read(); // Read the ContentLocatorPart element                
            }
        }

        reader.Read(); // Reads the end of the "ContentLocator" element (or whole element if empty)
    }


    public bool StartsWith(ContentLocator locator)
    {
        ArgumentNullException.ThrowIfNull(locator);

        Invariant.Assert(locator.Parts != null, "Locator has null Parts property.");

        // If this locator is shorter than matchList, then this can't contain matchList.            
        if (Parts.Count < locator.Parts.Count) return false;

        for (var locatorPartIndex = 0; locatorPartIndex < locator.Parts.Count; locatorPartIndex++)
        {
            var left = locator.Parts[locatorPartIndex];
            var right = Parts[locatorPartIndex];

            // ContentLocator parts can be null so check for that case here
            if (left == null && right != null) return false;

            if (!left.Matches(right)) return false;
        }

        return true;
    }

    public override object Clone()
    {
        ContentLocator clone = new();
        ContentLocatorPart newPart = null;
        foreach (var part in Parts)
        {
            if (part != null)
                newPart = (ContentLocatorPart)part.Clone();
            else
                newPart = null;

            clone.Parts.Add(newPart);
        }

        return clone;
    }


    internal IList<ContentLocatorBase> DotProduct(IList<ContentLocatorPart> additionalLocatorParts)
    {
        List<ContentLocatorBase> results = null;

        // If there aren't any additional locator parts - this is basically a no-op
        if (additionalLocatorParts == null || additionalLocatorParts.Count == 0)
        {
            results = new List<ContentLocatorBase>(1);
            results.Add(this);
        }
        else
        {
            results = new List<ContentLocatorBase>(additionalLocatorParts.Count);

            for (var i = 1; i < additionalLocatorParts.Count; i++)
            {
                var loc = (ContentLocator)Clone();
                loc.Parts.Add(additionalLocatorParts[i]);
                results.Add(loc);
            }

            Parts.Add(additionalLocatorParts[0]);
            results.Insert(0, this);
        }

        return results;
    }

    internal override ContentLocatorBase Merge(ContentLocatorBase other)
    {
        if (other == null)
            return this;

        if (other is ContentLocatorGroup locatorGroup)
        {
            ContentLocatorGroup newGroup = new();

            ContentLocator temp = null;
            // Create n-1 clones of this LPS and append all but one
            // LPSs in the set to the clones, adding the clones to a
            // new ContentLocatorGroup
            foreach (var loc in locatorGroup.Locators)
                if (temp == null)
                {
                    temp = loc;
                }
                else
                {
                    var clone = (ContentLocator)Clone();
                    clone.Append(loc);
                    newGroup.Locators.Add(clone);
                }

            // Finally, add the remaining LPS in the set to this LPS
            // and add this to the new ContentLocatorGroup
            if (temp != null)
            {
                Append(temp);
                newGroup.Locators.Add(this);
            }

            if (newGroup.Locators.Count == 0)
                return this;
            return newGroup;
        }

        // Safe cast - ContentLocator only has two subclasses
        Append((ContentLocator)other);
        return this;
    }

    internal void Append(ContentLocator other)
    {
        Invariant.Assert(other != null, "Parameter 'other' is null.");

        foreach (var part in other.Parts) Parts.Add((ContentLocatorPart)part.Clone());
    }


    private void OnCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        FireLocatorChanged("Parts");
    }
}