// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description:
//  Static helper class that serves up Xml strings used to generate and parse
//  XmlDigitalSignatures.

namespace MS.Internal.IO.Packaging;

internal static class XTable
{
    private static readonly TableEntry[] _table =
    [
        new(ID.OpcSignatureNamespace, "http://schemas.openxmlformats.org/package/2006/digital-signature"),
        new(ID.OpcSignatureNamespacePrefix, "opc"),
        new(ID.OpcSignatureNamespaceAttribute, "xmlns:opc"),
        new(ID.W3CSignatureNamespaceRoot, "http://www.w3.org/2000/09/xmldsig#"),
        new(ID.RelationshipsTransformName, "http://schemas.openxmlformats.org/package/2006/RelationshipTransform"),
//            new TableEntry( ID.SignatureNamespacePrefix,            "ds" ),
        new(ID.SignatureTagName, "Signature"),
        new(ID.OpcSignatureAttrValue, "SignatureIdValue"),
        new(ID.SignedInfoTagName, "SignedInfo"),
        new(ID.ReferenceTagName, "Reference"),
//            new TableEntry( ID.CanonicalizationMethodTagName,     "CanonicalizationMethod" ),
        new(ID.SignatureMethodTagName, "SignatureMethod"),
        new(ID.ObjectTagName, "Object"),
        new(ID.KeyInfoTagName, "KeyInfo"),
        new(ID.ManifestTagName, "Manifest"),
        new(ID.TransformTagName, "Transform"),
        new(ID.TransformsTagName, "Transforms"),
        new(ID.AlgorithmAttrName, "Algorithm"),
        new(ID.SourceIdAttrName, "SourceId"),
        new(ID.OpcAttrValue, "idPackageObject"),
        new(ID.OpcLinkAttrValue, "#idPackageObject"),
        new(ID.TargetAttrName, "Target"),
        new(ID.SignatureValueTagName, "SignatureValue"),
        new(ID.UriAttrName, "URI"),
        new(ID.DigestMethodTagName, "DigestMethod"),
        new(ID.DigestValueTagName, "DigestValue"),
        new(ID.SignaturePropertiesTagName, "SignatureProperties"),
        new(ID.SignaturePropertyTagName, "SignatureProperty"),
        new(ID.SignatureTimeTagName, "SignatureTime"),
        new(ID.SignatureTimeFormatTagName, "Format"),
        new(ID.SignatureTimeValueTagName, "Value"),
        new(ID.RelationshipsTagName, "Relationships"),
        new(ID.RelationshipReferenceTagName, "RelationshipReference"),
        new(ID.RelationshipsGroupReferenceTagName, "RelationshipsGroupReference"),
        new(ID.SourceTypeAttrName, "SourceType"),
        new(ID.SignaturePropertyIdAttrName, "Id"),
        new(ID.SignaturePropertyIdAttrValue, "idSignatureTime"),

        new(ID._IllegalValue, "")
    ];

    internal static string Get(ID i)
    {
        // catch mismatch in table editing
        Debug.Assert((int)ID._IllegalValue == _table.Length - 1,
            "ID enumeration should match TableEntry array - verify edits are matching");
        Debug.Assert(i is >= ID.OpcSignatureNamespace and < ID._IllegalValue, "string index out of bounds");
        Debug.Assert(i == _table[(int)i].id, "table enum out of order - verify order");
        return _table[(int)i].s;
    }

    internal enum ID
    {
        OpcSignatureNamespace,
        OpcSignatureNamespacePrefix,
        OpcSignatureNamespaceAttribute,
        W3CSignatureNamespaceRoot,
        RelationshipsTransformName,

        //SignatureNamespacePrefix,
        SignatureTagName,
        OpcSignatureAttrValue,
        SignedInfoTagName,
        ReferenceTagName,

        //            CanonicalizationMethodTagName,
        SignatureMethodTagName,
        ObjectTagName,
        KeyInfoTagName,
        ManifestTagName,
        TransformTagName,
        TransformsTagName,
        AlgorithmAttrName,
        SourceIdAttrName,
        OpcAttrValue,
        OpcLinkAttrValue,
        TargetAttrName,
        SignatureValueTagName,
        UriAttrName,
        DigestMethodTagName,
        DigestValueTagName,
        SignaturePropertiesTagName,
        SignaturePropertyTagName,
        SignatureTimeTagName,
        SignatureTimeFormatTagName,
        SignatureTimeValueTagName,
        RelationshipsTagName,
        RelationshipReferenceTagName,
        RelationshipsGroupReferenceTagName,
        SourceTypeAttrName,
        SignaturePropertyIdAttrName,
        SignaturePropertyIdAttrValue,

        //            PackageRelationshipPartName,
        _IllegalValue // sentinel - not a legal value - equivalent to "not set" or "null"
    }

    internal struct TableEntry
    {
        internal ID id;
        internal string s;

        internal TableEntry(ID index, string str)
        {
            id = index;
            s = str;
        }
    }
}