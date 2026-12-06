// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;
using System.IO;
using System.IO.Packaging;
using System.Reflection;
using System.Resources;
using System.Text;
using System.Windows.Markup;
using System.Xml;
using System.Xml.Schema;
using MS.Internal;

namespace System.Windows.Documents;

internal class XpsSchemaValidator
{
    private static readonly string[] _predefinedNamespaces =
    [
        XamlReaderHelper.DefinitionMetroNamespaceURI
    ];

    public
        XpsSchemaValidator(
            XpsValidatingLoader loader,
            XpsSchema schema,
            ContentType mimeType,
            Stream objectStream,
            Uri packageUri,
            Uri baseUri
        )
    {
        XmlTextReader xmlTextReader = new XmlEncodingEnforcingTextReader(objectStream)
        {
            ProhibitDtd = true,
            Normalization = true
        };

        XmlReader xmlReader = xmlTextReader;

        var predefinedNamespaces = _predefinedNamespaces;
        if (!string.IsNullOrEmpty(schema.RootNamespaceUri))
        {
            predefinedNamespaces = new string[_predefinedNamespaces.Length + 1];
            predefinedNamespaces[0] = schema.RootNamespaceUri;
            _predefinedNamespaces.CopyTo(predefinedNamespaces, 1);
        }

        xmlReader = new XmlCompatibilityReader(xmlReader, predefinedNamespaces);
        xmlReader = XmlReader.Create(xmlReader, schema.GetXmlReaderSettings());

        if (schema.HasUriAttributes(mimeType) && packageUri != null && baseUri != null)
            xmlReader = new RootXMLNSAndUriValidatingXmlReader(loader, schema,
                xmlReader, packageUri, baseUri);
        else
            xmlReader = new RootXMLNSAndUriValidatingXmlReader(loader, schema, xmlReader);

        XmlReader = xmlReader;
    }

    public
        XmlReader
        XmlReader { get; }

    private class XmlEncodingEnforcingTextReader : XmlTextReader
    {
        private bool _encodingChecked;

        public XmlEncodingEnforcingTextReader(Stream objectStream)
            : base(objectStream)
        {
        }

        public override bool Read()
        {
            var result = base.Read();

            if (result && !_encodingChecked)
            {
                if (base.NodeType == XmlNodeType.XmlDeclaration)
                {
                    var encoding = base["encoding"];

                    if (encoding != null)
                        if (!encoding.Equals(Encoding.Unicode.WebName, StringComparison.OrdinalIgnoreCase) &&
                            !encoding.Equals(Encoding.UTF8.WebName, StringComparison.OrdinalIgnoreCase))
                            throw new FileFormatException(SR.XpsValidatingLoaderUnsupportedEncoding);
                }

                if (Encoding is not UTF8Encoding and not UnicodeEncoding)
                    throw new FileFormatException(SR.XpsValidatingLoaderUnsupportedEncoding);

                _encodingChecked = true;
            }

            return result;
        }
    }

    private class RootXMLNSAndUriValidatingXmlReader : XmlWrappingReader
    {
        private readonly Uri _baseUri;

        private readonly XpsValidatingLoader _loader;
        private readonly Uri _packageUri;
        private readonly XpsSchema _schema;
        private string _lastAttr;
        private int _node;
        private bool _rootXMLNSChecked;

        public RootXMLNSAndUriValidatingXmlReader(
            XpsValidatingLoader loader,
            XpsSchema schema,
            XmlReader xmlReader,
            Uri packageUri,
            Uri baseUri)
            : base(xmlReader)
        {
            _loader = loader;
            _schema = schema;
            _packageUri = packageUri;
            _baseUri = baseUri;
        }

        public RootXMLNSAndUriValidatingXmlReader(
            XpsValidatingLoader loader,
            XpsSchema schema,
            XmlReader xmlReader)
            : base(xmlReader)
        {
            _loader = loader;
            _schema = schema;
        }

        public override string Value
        {
            get
            {
                CheckUri(Reader.Value);
                return Reader.Value;
            }
        }

        private void CheckUri(string attr)
        {
            CheckUri(Reader.LocalName, attr);
        }

        private void CheckUri(string localName, string attr)
        {
            if (!ReferenceEquals(attr, _lastAttr)) // Check for same string object, not for equality!
            {
                _lastAttr = attr;
                var uris = _schema.ExtractUriFromAttr(localName, attr);
                if (uris != null)
                    foreach (var uriAttr in uris)
                        if (uriAttr.Length > 0)
                        {
                            var targetUri = PackUriHelper.ResolvePartUri(_baseUri, new Uri(uriAttr, UriKind.Relative));
                            var absTargetUri = PackUriHelper.Create(_packageUri, targetUri);
                            _loader.UriHitHandler(_node, absTargetUri);
                        }
            }
        }

        public override string GetAttribute(string name)
        {
            var attr = Reader.GetAttribute(name);
            CheckUri(name, attr);
            return attr;
        }

        public override string GetAttribute(string name, string namespaceURI)
        {
            var attr = Reader.GetAttribute(name, namespaceURI);
            CheckUri(attr);
            return attr;
        }

        public override string GetAttribute(int i)
        {
            var attr = Reader.GetAttribute(i);
            CheckUri(attr);
            return attr;
        }

        public override bool Read()
        {
            bool result;
            _node++;
            result = Reader.Read();

            if (Reader.NodeType == XmlNodeType.Element && !_rootXMLNSChecked)
            {
                if (!_schema.IsValidRootNamespaceUri(Reader.NamespaceURI))
                    throw new FileFormatException(SR.XpsValidatingLoaderUnsupportedRootNamespaceUri);
                _rootXMLNSChecked = true;
            }

            return result;
        }
    }
}

internal class XpsSchema
{
    private static readonly Dictionary<ContentType, XpsSchema> _schemas = new(new ContentType.StrongComparer());
    private readonly Hashtable _requiredResourceMimeTypes = new(11);

    protected XpsSchema()
    {
    }

    public virtual string RootNamespaceUri => "";

    protected static void RegisterSchema(XpsSchema schema, ContentType[] handledMimeTypes)
    {
        foreach (var mime in handledMimeTypes) _schemas.Add(mime, schema);
    }

    protected void RegisterRequiredResourceMimeTypes(ContentType[] requiredResourceMimeTypes)
    {
        if (requiredResourceMimeTypes != null)
            foreach (var type in requiredResourceMimeTypes)
                _requiredResourceMimeTypes.Add(type, true);
    }

    public virtual XmlReaderSettings GetXmlReaderSettings()
    {
        XmlReaderSettings xmlReaderSettings = new()
        {
            ValidationFlags = XmlSchemaValidationFlags.ProcessIdentityConstraints |
                              XmlSchemaValidationFlags.ReportValidationWarnings
        };

        return xmlReaderSettings;
    }


    public virtual void ValidateRelationships(Package package, Uri packageUri, Uri partUri, ContentType mimeType)
    {
    }

    public virtual bool HasRequiredResources(ContentType mimeType)
    {
        return false;
    }

    public virtual bool HasUriAttributes(ContentType mimeType)
    {
        return false;
    }

    public virtual bool AllowsMultipleReferencesToSameUri(ContentType mimeType)
    {
        return true;
    }

    public virtual bool IsValidRootNamespaceUri(string namespaceUri)
    {
        return false;
    }

    public bool IsValidRequiredResourceMimeType(ContentType mimeType)
    {
        foreach (ContentType ct in _requiredResourceMimeTypes.Keys)
            if (ct.AreTypeAndSubTypeEqual(mimeType))
                return true;

        return false;
    }

    public virtual string[] ExtractUriFromAttr(string attrName, string attrValue)
    {
        return null;
    }

    public static XpsSchema GetSchema(ContentType mimeType)
    {
        if (!_schemas.TryGetValue(mimeType, out var schema))
            throw new FileFormatException(SR.XpsValidatingLoaderUnsupportedMimeType);

        return schema;
    }
}

internal class XpsS0Schema : XpsSchema
{
    private const string _xpsS0SchemaNamespace = "http://schemas.microsoft.com/xps/2005/06";

    private const string _contextColor = "ContextColor ";

    private const string _colorConvertedBitmap = "{ColorConvertedBitmap ";

    protected static ContentType _fontContentType = new("application/vnd.ms-opentype");

    protected static ContentType _colorContextContentType = new("application/vnd.ms-color.iccprofile");

    protected static ContentType _obfuscatedContentType = new("application/vnd.ms-package.obfuscated-opentype");

    protected static ContentType _jpgContentType = new("image/jpeg");

    protected static ContentType _pngContentType = new("image/png");

    protected static ContentType _tifContentType = new("image/tiff");

    protected static ContentType _wmpContentType = new("image/vnd.ms-photo");

    protected static ContentType _fixedDocumentSequenceContentType =
        new("application/vnd.ms-package.xps-fixeddocumentsequence+xml");

    protected static ContentType _fixedDocumentContentType = new("application/vnd.ms-package.xps-fixeddocument+xml");

    protected static ContentType _fixedPageContentType = new("application/vnd.ms-package.xps-fixedpage+xml");

    protected static ContentType _resourceDictionaryContentType =
        new("application/vnd.ms-package.xps-resourcedictionary+xml");

    protected static ContentType _printTicketContentType = new("application/vnd.ms-printing.printticket+xml");

    protected static ContentType _discardControlContentType = new("application/vnd.ms-package.xps-discard-control+xml");

    private static XmlReaderSettings _xmlReaderSettings;

    // When creating a new schema, add a static member to XpsSchemaValidator to register it.
    protected
        XpsS0Schema()
    {
    }

    public override string RootNamespaceUri => _xpsS0SchemaNamespace;

    private
        static
        byte[]
        S0SchemaBytes
    {
        get
        {
            ResourceManager resourceManager = new("Schemas_S0", Assembly.GetAssembly(typeof(XpsS0Schema)));
            return (byte[])resourceManager.GetObject("s0schema.xsd");
        }
    }

    private
        static
        byte[]
        DictionarySchemaBytes
    {
        get
        {
            ResourceManager resourceManager = new("Schemas_S0", Assembly.GetAssembly(typeof(XpsS0Schema)));
            return (byte[])resourceManager.GetObject("rdkey.xsd");
        }
    }

    public override XmlReaderSettings GetXmlReaderSettings()
    {
        if (_xmlReaderSettings == null)
        {
            _xmlReaderSettings = new XmlReaderSettings
            {
                ValidationFlags = XmlSchemaValidationFlags.ProcessIdentityConstraints |
                                  XmlSchemaValidationFlags.ReportValidationWarnings
            };

            MemoryStream xpsSchemaStream = new(S0SchemaBytes);
            MemoryStream dictionarySchemaStream = new(DictionarySchemaBytes);

            XmlResolver resolver = new XmlUrlResolver();

            _xmlReaderSettings.ValidationType = ValidationType.Schema;
            _xmlReaderSettings.Schemas.XmlResolver = resolver;

            _xmlReaderSettings.Schemas.Add(_xpsS0SchemaNamespace,
                new XmlTextReader(xpsSchemaStream));
            _xmlReaderSettings.Schemas.Add(null,
                new XmlTextReader(dictionarySchemaStream));
        }

        return _xmlReaderSettings;
    }

    public override bool HasRequiredResources(ContentType mimeType)
    {
        if (_fixedPageContentType.AreTypeAndSubTypeEqual(mimeType)) return true;

        return false;
    }

    public override bool HasUriAttributes(ContentType mimeType)
    {
        // All of the root elements for content types supported by this schema have Uri attributes that need to be checked
        return true;
    }

    public override bool AllowsMultipleReferencesToSameUri(ContentType mimeType)
    {
        if (_fixedDocumentSequenceContentType.AreTypeAndSubTypeEqual(mimeType) ||
            _fixedDocumentContentType.AreTypeAndSubTypeEqual(mimeType))
            // FixedDocumentSequence - FixedDocument - FixedPage must form a tree. Cannot share elements
            return false;

        return true;
    }

    public override bool IsValidRootNamespaceUri(string namespaceUri)
    {
        return namespaceUri.Equals(_xpsS0SchemaNamespace, StringComparison.Ordinal);
    }

    public override string[] ExtractUriFromAttr(string attrName, string attrValue)
    {
        // Note: Do not check for "FixedPage.NavigateUri", because external references are allowed.
        if (attrName.Equals("Source", StringComparison.Ordinal) ||
            attrName.Equals("FontUri", StringComparison.Ordinal))
            return [attrValue];

        if (attrName.Equals("ImageSource", StringComparison.Ordinal))
        {
            if (attrValue.StartsWith(_colorConvertedBitmap, StringComparison.Ordinal))
            {
                attrValue = attrValue[_colorConvertedBitmap.Length..];
                var pieces = attrValue.Split(' ', '}');

                return pieces;
            }

            return [attrValue];
        }

        if (attrName.Equals("Color", StringComparison.Ordinal) ||
            attrName.Equals("Fill", StringComparison.Ordinal) ||
            attrName.Equals("Stroke", StringComparison.Ordinal))
        {
            var attrValueSpan = attrValue.AsSpan().Trim();
            if (attrValueSpan.StartsWith(_contextColor, StringComparison.Ordinal))
            {
                attrValueSpan = attrValueSpan[_contextColor.Length..].Trim();
                var spacePos = attrValueSpan.IndexOf(' ');
                if (spacePos >= 0) return [attrValueSpan[..spacePos].ToString()];
            }
        }

        return null;
    }
}

internal sealed class XpsS0FixedPageSchema : XpsS0Schema
{
    private
        const
        string _printTicketRel = "http://schemas.microsoft.com/xps/2005/06/printticket";

    private
        const
        string _discardControlRel = "http://schemas.microsoft.com/xps/2005/06/discard-control";

    private
        const
        string _restrictedFontRel = "http://schemas.microsoft.com/xps/2005/06/restricted-font";

    private
        const
        string _thumbnailRel = "http://schemas.openxmlformats.org/package/2006/relationships/metadata/thumbnail";

    public
        XpsS0FixedPageSchema()
    {
        RegisterSchema(this,
            [
                _fixedDocumentSequenceContentType,
                _fixedDocumentContentType,
                _fixedPageContentType
            ]
        );
        RegisterRequiredResourceMimeTypes(
            [
                _resourceDictionaryContentType,
                _fontContentType,
                _colorContextContentType,
                _obfuscatedContentType,
                _jpgContentType,
                _pngContentType,
                _tifContentType,
                _wmpContentType
            ]
        );
    }

    public override void ValidateRelationships(Package package, Uri packageUri, Uri partUri, ContentType mimeType)
    {
        var part = package.GetPart(partUri);
        PackageRelationshipCollection checkRels;
        int count;

        // Can only have 0 or 1 PrintTicket per FDS, FD or FP part
        checkRels = part.GetRelationshipsByType(_printTicketRel);
        count = 0;
        foreach (var rel in checkRels)
        {
            count++;
            if (count > 1) throw new FileFormatException(SR.XpsValidatingLoaderMoreThanOnePrintTicketPart);

            // Also check for existence and type
            var targetUri = PackUriHelper.ResolvePartUri(partUri, rel.TargetUri);
            var absTargetUri = PackUriHelper.Create(packageUri, targetUri);

            var targetPart = package.GetPart(targetUri);

            if (!_printTicketContentType.AreTypeAndSubTypeEqual(new ContentType(targetPart.ContentType)))
                throw new FileFormatException(SR.XpsValidatingLoaderPrintTicketHasIncorrectType);
        }

        checkRels = part.GetRelationshipsByType(_thumbnailRel);
        count = 0;
        foreach (var rel in checkRels)
        {
            count++;
            if (count > 1) throw new FileFormatException(SR.XpsValidatingLoaderMoreThanOneThumbnailPart);

            // Also check for existence and type
            var targetUri = PackUriHelper.ResolvePartUri(partUri, rel.TargetUri);
            var absTargetUri = PackUriHelper.Create(packageUri, targetUri);

            var targetPart = package.GetPart(targetUri);

            if (!_jpgContentType.AreTypeAndSubTypeEqual(new ContentType(targetPart.ContentType)) &&
                !_pngContentType.AreTypeAndSubTypeEqual(new ContentType(targetPart.ContentType)))
                throw new FileFormatException(SR.XpsValidatingLoaderThumbnailHasIncorrectType);
        }

        // FixedDocument only has restricted font relationships
        if (_fixedDocumentContentType.AreTypeAndSubTypeEqual(mimeType))
        {
            // Check if target of restricted font relationship is present and is actually a font
            checkRels = part.GetRelationshipsByType(_restrictedFontRel);
            foreach (var rel in checkRels)
            {
                // Check for existence and type
                var targetUri = PackUriHelper.ResolvePartUri(partUri, rel.TargetUri);
                var absTargetUri = PackUriHelper.Create(packageUri, targetUri);

                var targetPart = package.GetPart(targetUri);

                if (!_fontContentType.AreTypeAndSubTypeEqual(new ContentType(targetPart.ContentType)) &&
                    !_obfuscatedContentType.AreTypeAndSubTypeEqual(new ContentType(targetPart.ContentType)))
                    throw new FileFormatException(SR.XpsValidatingLoaderRestrictedFontHasIncorrectType);
            }
        }

        // check constraints for XPS fixed payload start part
        if (_fixedDocumentSequenceContentType.AreTypeAndSubTypeEqual(mimeType))
        {
            // This is the XPS payload root part. We also should check if the Package only has at most one discardcontrol...
            checkRels = package.GetRelationshipsByType(_discardControlRel);
            count = 0;
            foreach (var rel in checkRels)
            {
                count++;
                if (count > 1) throw new FileFormatException(SR.XpsValidatingLoaderMoreThanOneDiscardControlInPackage);

                // Also check for existence and type
                var targetUri = PackUriHelper.ResolvePartUri(partUri, rel.TargetUri);
                var absTargetUri = PackUriHelper.Create(packageUri, targetUri);

                var targetPart = package.GetPart(targetUri);

                if (!_discardControlContentType.AreTypeAndSubTypeEqual(new ContentType(targetPart.ContentType)))
                    throw new FileFormatException(SR.XpsValidatingLoaderDiscardControlHasIncorrectType);
            }

            // This is the XPS payload root part. We also should check if the Package only has at most one thumbnail...
            checkRels = package.GetRelationshipsByType(_thumbnailRel);
            count = 0;
            foreach (var rel in checkRels)
            {
                count++;
                if (count > 1) throw new FileFormatException(SR.XpsValidatingLoaderMoreThanOneThumbnailInPackage);

                // Also check for existence and type
                var targetUri = PackUriHelper.ResolvePartUri(partUri, rel.TargetUri);
                var absTargetUri = PackUriHelper.Create(packageUri, targetUri);

                var targetPart = package.GetPart(targetUri);

                if (!_jpgContentType.AreTypeAndSubTypeEqual(new ContentType(targetPart.ContentType)) &&
                    !_pngContentType.AreTypeAndSubTypeEqual(new ContentType(targetPart.ContentType)))
                    throw new FileFormatException(SR.XpsValidatingLoaderThumbnailHasIncorrectType);
            }
        }
    }
}

internal sealed class XpsS0ResourceDictionarySchema : XpsS0Schema
{
    // When creating a new schema, add a static member to XpsSchemaValidator to register it.
    public
        XpsS0ResourceDictionarySchema()
    {
        RegisterSchema(this,
            [
                _resourceDictionaryContentType
            ]
        );
    }

    public override string[] ExtractUriFromAttr(string attrName, string attrValue)
    {
        if (attrName.Equals("Source", StringComparison.Ordinal)) // Cannot chain remote ResourceDictionary parts.
            throw new FileFormatException(SR.XpsValidatingLoaderUnsupportedMimeType);

        return base.ExtractUriFromAttr(attrName, attrValue);
    }
}

internal sealed class XpsDocStructSchema : XpsSchema
{
    private
        const
        string _xpsDocStructureSchemaNamespace = "http://schemas.microsoft.com/xps/2005/06/documentstructure";

    private
        static readonly ContentType _documentStructureContentType =
            new("application/vnd.ms-package.xps-documentstructure+xml");

    private
        static readonly ContentType _storyFragmentsContentType =
            new("application/vnd.ms-package.xps-storyfragments+xml");

    private
        static
        XmlReaderSettings _xmlReaderSettings;

    // When creating a new schema, add a static member to XpsSchemaValidator to register it.
    public
        XpsDocStructSchema()
    {
        RegisterSchema(this, [
            _documentStructureContentType,
            _storyFragmentsContentType
        ]);
    }

    public override string RootNamespaceUri => _xpsDocStructureSchemaNamespace;

    private
        static
        byte[]
        SchemaBytes
    {
        get
        {
            ResourceManager resourceManager =
                new("Schemas_DocStructure", Assembly.GetAssembly(typeof(XpsDocStructSchema)));
            return (byte[])resourceManager.GetObject("DocStructure.xsd");
        }
    }

    public override XmlReaderSettings GetXmlReaderSettings()
    {
        if (_xmlReaderSettings == null)
        {
            _xmlReaderSettings = new XmlReaderSettings
            {
                ValidationFlags = XmlSchemaValidationFlags.ProcessIdentityConstraints |
                                  XmlSchemaValidationFlags.ReportValidationWarnings
            };

            MemoryStream xpsSchemaStream = new(SchemaBytes);

            XmlResolver resolver = new XmlUrlResolver();

            _xmlReaderSettings.ValidationType = ValidationType.Schema;
            _xmlReaderSettings.Schemas.XmlResolver = resolver;

            _xmlReaderSettings.Schemas.Add(_xpsDocStructureSchemaNamespace,
                new XmlTextReader(xpsSchemaStream));
        }

        return _xmlReaderSettings;
    }

    public override bool IsValidRootNamespaceUri(string namespaceUri)
    {
        return namespaceUri.Equals(_xpsDocStructureSchemaNamespace, StringComparison.Ordinal);
    }
}