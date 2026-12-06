// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//              Types of keys and data in the element table that is used
//              by XamlFilter and initialized by the generated function
//              InitElementDictionary.
//

namespace MS.Internal.IO.Packaging;

internal class ElementTableKey
{
    public static readonly string XamlNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
    public static readonly string FixedMarkupNamespace = "http://schemas.microsoft.com/xps/2005/06";

    internal ElementTableKey(string xmlNamespace, string baseName)
    {
        ArgumentNullException.ThrowIfNull(xmlNamespace);
        ArgumentNullException.ThrowIfNull(baseName);
        XmlNamespace = xmlNamespace;
        BaseName = baseName;
    }

    internal string XmlNamespace { get; }

    internal string BaseName { get; }

    public override bool Equals(object other)
    {
        if (other == null)
            return false; // Standard behavior.

        if (other.GetType() != GetType())
            return false;

        // Note that because of the GetType() checking above, the casting must be valid.
        var otherElement = (ElementTableKey)other;

        return string.Equals(BaseName, otherElement.BaseName, StringComparison.Ordinal)
               && string.Equals(XmlNamespace, otherElement.XmlNamespace, StringComparison.Ordinal);
    }

    public override int GetHashCode()
    {
        return XmlNamespace.GetHashCode() ^ BaseName.GetHashCode();
    }
}

internal class ContentDescriptor
{
    internal const string ResourceKeyName = "Dictionary";

    internal const string ResourceName = "ElementTable";

    internal ContentDescriptor(
        bool hasIndexableContent,
        bool isInline,
        string contentProp,
        string titleProp)
    {
        HasIndexableContent = hasIndexableContent;
        IsInline = isInline;
        ContentProp = contentProp;
        TitleProp = titleProp;
    }

    internal ContentDescriptor(
        bool hasIndexableContent)
    {
        HasIndexableContent = hasIndexableContent;
        IsInline = false;
        ContentProp = null;
        TitleProp = null;
    }

    internal bool HasIndexableContent { get; set; }

    internal bool IsInline { get; set; }

    internal string ContentProp { get; set; }

    internal string TitleProp { get; set; }
}
// namespace MS.Internal.IO.Packaging