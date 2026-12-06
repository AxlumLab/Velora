// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//      Set of internal string constants used to produce/consume XML that
//      adheres to the annotation schema.
//

namespace MS.Internal.Annotations;

internal struct AnnotationXmlConstants
{
    // AnnotationFramework schema namespaces
    internal struct Namespaces
    {
        public const string CoreSchemaNamespace = "http://schemas.microsoft.com/windows/annotations/2003/11/core";

        public const string BaseSchemaNamespace = "http://schemas.microsoft.com/windows/annotations/2003/11/base";
    }

    //prefixes, used for xml generation
    internal struct Prefixes
    {
        internal const string XmlPrefix = "xml";

        internal const string XmlnsPrefix = "xmlns";

        internal const string CoreSchemaPrefix = "anc";

        internal const string BaseSchemaPrefix = "anb";
    }

    // Names of Xml elements
    internal struct Elements
    {
        internal const string Annotation = "Annotation";
        internal const string Resource = "Resource";
        internal const string ContentLocator = "ContentLocator";
        internal const string ContentLocatorGroup = "ContentLocatorGroup";
        internal const string AuthorCollection = "Authors";
        internal const string AnchorCollection = "Anchors";
        internal const string CargoCollection = "Cargos";
        internal const string Item = "Item"; // Individual name/value pair within a ContentLocatorPart

        internal const string StringAuthor = "StringAuthor";
    }

    // Names of Xml attributes
    internal struct Attributes
    {
        internal const string Id = "Id";
        internal const string CreationTime = "CreationTime";
        internal const string LastModificationTime = "LastModificationTime";
        internal const string TypeName = "Type";
        internal const string ResourceName = "Name";
        internal const string ItemName = "Name";
        internal const string ItemValue = "Value";
    }
}