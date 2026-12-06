// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//     ContentLocatorPart represents a set of name/value pairs that identify a
//     piece of data within a certain context.  The names and values are
//     strings.
//
//     Spec: Simplifying Store Cache Model.doc
//

using System.ComponentModel;
using System.Globalization;
using System.Xml;
using MS.Internal.Annotations;
using MS.Internal.Annotations.Anchoring;

namespace System.Windows.Annotations;

public sealed class ContentLocatorPart : INotifyPropertyChanged2, IOwnedObject
{
    private readonly ObservableDictionary _nameValues;


    public ContentLocatorPart(XmlQualifiedName partType)
    {
        ArgumentNullException.ThrowIfNull(partType);
        if (string.IsNullOrEmpty(partType.Name))
            throw new ArgumentException(SR.TypeNameMustBeSpecified, "partType.Name");
        if (string.IsNullOrEmpty(partType.Namespace))
            throw new ArgumentException(SR.TypeNameMustBeSpecified, "partType.Namespace");

        PartType = partType;
        _nameValues = new ObservableDictionary();
        _nameValues.PropertyChanged += OnPropertyChanged;
    }


    public IDictionary<string, string> NameValuePairs => _nameValues;

    public XmlQualifiedName PartType { get; }


    event PropertyChangedEventHandler INotifyPropertyChanged.PropertyChanged
    {
        add => _propertyChanged += value;
        remove => _propertyChanged -= value;
    }


    bool IOwnedObject.Owned { get; set; }


    public override bool Equals(object obj)
    {
        var part = obj as ContentLocatorPart;

        // We are equal to ourselves
        if (part == this) return true;

        // Not a locator part
        if (part == null) return false;

        // Have different type names
        if (!PartType.Equals(part.PartType)) return false;

        // Have different number of name/value pairs
        if (part.NameValuePairs.Count != _nameValues.Count) return false;

        foreach (var k_v in _nameValues)
        {
            // A name/value pair isn't present or has a different value
            if (!part._nameValues.TryGetValue(k_v.Key, out var otherValue)) return false;

            if (k_v.Value != otherValue) return false;
        }

        return true;
    }

    public override int GetHashCode()
    {
        return base.GetHashCode();
    }

    public object Clone()
    {
        ContentLocatorPart newPart = new(PartType);

        foreach (var k_v in _nameValues) newPart.NameValuePairs.Add(k_v.Key, k_v.Value);

        return newPart;
    }


    internal bool Matches(ContentLocatorPart part)
    {
        _nameValues.TryGetValue(TextSelectionProcessor.IncludeOverlaps, out var overlapsString);

        // If IncludeOverlaps is true, a match is any locator part
        // whose range overlaps with ours
        if (bool.TryParse(overlapsString, out var overlaps) && overlaps)
        {
            // We match ourselves
            if (part == this) return true;

            // Have different type names
            if (!PartType.Equals(part.PartType)) return false;

            TextSelectionProcessor.GetMaxMinLocatorPartValues(this, out var desiredStartOffset,
                out var desiredEndOffset);

            TextSelectionProcessor.GetMaxMinLocatorPartValues(part, out var startOffset, out var endOffset);

            // Take care of an exact match to us (which may include offset==MinValue
            // which we don't want to handle with the formula below.
            if (desiredStartOffset == startOffset && desiredEndOffset == endOffset) return true;

            // Take care of the special case of no content to match to
            if (desiredStartOffset == int.MinValue) return false;

            if ((startOffset >= desiredStartOffset && startOffset <= desiredEndOffset)
                || (startOffset < desiredStartOffset && endOffset >= desiredStartOffset))
                return true;

            return false;
        }

        return Equals(part);
    }

    internal string GetQueryFragment(XmlNamespaceManager namespaceManager)
    {
        _nameValues.TryGetValue(TextSelectionProcessor.IncludeOverlaps, out var overlapsString);

        if (bool.TryParse(overlapsString, out var overlaps) && overlaps)
            return GetOverlapQueryFragment(namespaceManager);

        return GetExactQueryFragment(namespaceManager);
    }


    private void OnPropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        if (_propertyChanged != null) _propertyChanged(this, new PropertyChangedEventArgs(nameof(NameValuePairs)));
    }

    private string GetOverlapQueryFragment(XmlNamespaceManager namespaceManager)
    {
        var corePrefix = namespaceManager.LookupPrefix(AnnotationXmlConstants.Namespaces.CoreSchemaNamespace);
        var prefix = namespaceManager.LookupPrefix(PartType.Namespace);
        var res = prefix == null ? "" : prefix + ":";
        res +=
            $"{TextSelectionProcessor.CharacterRangeElementName.Name}/{corePrefix}:{AnnotationXmlConstants.Elements.Item}";

        TextSelectionProcessor.GetMaxMinLocatorPartValues(this, out var startOffset, out var endOffset);

        var startStr = startOffset.ToString(NumberFormatInfo.InvariantInfo);
        var endStr = endOffset.ToString(NumberFormatInfo.InvariantInfo);

        // Note: this will never match if offsetStr == 0.  Which makes sense - there
        // is no content to get anchors for.
        res +=
            $"[starts-with(@{AnnotationXmlConstants.Attributes.ItemName}, \"{TextSelectionProcessor.SegmentAttribute}\") and  ((substring-before(@{AnnotationXmlConstants.Attributes.ItemValue},\",\") >= {startStr} and substring-before(@{AnnotationXmlConstants.Attributes.ItemValue},\",\") <= {endStr}) or   (substring-before(@{AnnotationXmlConstants.Attributes.ItemValue},\",\") < {startStr} and substring-after(@{AnnotationXmlConstants.Attributes.ItemValue},\",\") >= {startStr}))]";

        return res;
    }


    private string GetExactQueryFragment(XmlNamespaceManager namespaceManager)
    {
        var corePrefix = namespaceManager.LookupPrefix(AnnotationXmlConstants.Namespaces.CoreSchemaNamespace);
        var prefix = namespaceManager.LookupPrefix(PartType.Namespace);
        var res = prefix == null ? "" : prefix + ":";
        res += PartType.Name;

        var and = false;

        foreach (var k_v in NameValuePairs)
        {
            if (and)
            {
                res += $"/parent::*/{corePrefix}:{AnnotationXmlConstants.Elements.Item}[";
            }
            else
            {
                and = true;
                res += $"/{corePrefix}:{AnnotationXmlConstants.Elements.Item}[";
            }

            res +=
                $"@{AnnotationXmlConstants.Attributes.ItemName}=\"{k_v.Key}\" and @{AnnotationXmlConstants.Attributes.ItemValue}=\"{k_v.Value}\"]";
        }

        if (and) res += "/parent::*";

        return res;
    }

    private event PropertyChangedEventHandler _propertyChanged;
}