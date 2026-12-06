// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;
using System.IO;
using System.Windows.Markup;
using System.Xml;
using MS.Internal;
using MS.Internal.IO.Packaging;
using MS.Internal.IO.Packaging.Extensions;
using PackUriHelper = System.IO.Packaging.PackUriHelper;

namespace System.Windows.Documents;

internal class XpsValidatingLoader
{
    private static readonly Stack<Hashtable> _validResources = new();

    private
        static readonly string _requiredResourceRel = "http://schemas.microsoft.com/xps/2005/06/required-resource";

    private static XpsS0FixedPageSchema xpsS0FixedPageSchema = new();
    private static XpsS0ResourceDictionarySchema xpsS0ResourceDictionarySchema = new();
    private static XpsDocStructSchema xpsDocStructSchema = new();

    private Hashtable _uniqueUriRef;


    internal static bool DocumentMode { get; private set; }

    internal object Load(Stream stream, Uri parentUri, ParserContext pc, ContentType mimeType)
    {
        return Load(stream, parentUri, pc, mimeType, null);
    }

    internal void Validate(Stream stream, Uri parentUri, ParserContext pc, ContentType mimeType, string rootElement)
    {
        Load(stream, parentUri, pc, mimeType, rootElement);
    }

    private object Load(Stream stream, Uri parentUri, ParserContext pc, ContentType mimeType, string rootElement)
    {
        object obj = null;
        List<Type> safeTypes = new() { typeof(ResourceDictionary) };

        var isXpsContext = DocumentMode;
        if (!isXpsContext
            && !CoreAppContextSwitches.DisableXpsPackageBoundaryRestriction
            && pc?.BaseUri != null)
            isXpsContext = XpsLoadingContext.IsXpsPackageContext(pc.BaseUri);

        if (!isXpsContext)
        {
            // Loose XAML, just check against schema, don't check content type
            if (rootElement == null)
            {
                var reader = XmlReader.Create(stream, null, pc);
                obj = XamlReader.Load(reader, pc, XamlParseMode.Synchronous, true, safeTypes);
                stream.Close();
            }
        }
        else
        {
            // inside an XPS Document. Perform maximum validation
            var schema = XpsSchema.GetSchema(mimeType);
            var uri = pc.BaseUri;

            var packageUri = PackUriHelper.GetPackageUri(uri);
            var partUri = PackUriHelper.GetPartUri(uri);

            var previousPackageUri = XpsLoadingContext.ActivePackageUri;

            // Publish the active XPS package URI so that PresentationCore
            // sinks (BitmapDecoder, ColorContext) can enforce same-package
            // containment without depending on PresentationFramework.
            // Nesting-safe: save and restore any previously-active value.
            XpsLoadingContext.ActivePackageUri = packageUri;

            try
            {
                var package = PreloadedPackages.GetPackage(packageUri);

                Uri parentPackageUri = null;

                if (parentUri != null)
                {
                    parentPackageUri = PackUriHelper.GetPackageUri(parentUri);
                    if (!parentPackageUri.Equals(packageUri))
                        throw new FileFormatException(SR.XpsValidatingLoaderUriNotInSamePackage);
                }

                if (package == null)
                {
                    if (rootElement == null)
                    {
                        var reader = XmlReader.Create(stream, null, pc);
                        obj = XamlReader.Load(reader, pc, XamlParseMode.Synchronous, true, safeTypes);
                        stream.Close();
                    }

                    return obj;
                }

                schema.ValidateRelationships(package, packageUri, partUri, mimeType);

                if (schema.AllowsMultipleReferencesToSameUri(mimeType))
                    _uniqueUriRef = null;
                else
                    _uniqueUriRef = new Hashtable(11);

                var validResources = _validResources.Count > 0 ? _validResources.Peek() : null;
                if (schema.HasRequiredResources(mimeType))
                {
                    validResources = new Hashtable(11);

                    var part = package.GetPart(partUri);
                    var requiredResources = part.GetRelationshipsByType(_requiredResourceRel);

                    foreach (var relationShip in requiredResources)
                    {
                        var targetUri = PackUriHelper.ResolvePartUri(partUri, relationShip.TargetUri);
                        var absTargetUri = PackUriHelper.Create(packageUri, targetUri);

                        var targetPart = package.GetPart(targetUri);

                        if (schema.IsValidRequiredResourceMimeType(targetPart.ValidatedContentType()))
                        {
                            if (!validResources.ContainsKey(absTargetUri)) validResources.Add(absTargetUri, true);
                        }
                        else
                        {
                            if (!validResources.ContainsKey(absTargetUri)) validResources.Add(absTargetUri, false);
                        }
                    }
                }

                XpsSchemaValidator xpsSchemaValidator = new(this, schema, mimeType,
                    stream, packageUri, partUri);
                _validResources.Push(validResources);
                if (rootElement != null)
                {
                    xpsSchemaValidator.XmlReader.MoveToContent();

                    if (!rootElement.Equals(xpsSchemaValidator.XmlReader.Name))
                        throw new FileFormatException(SR.XpsValidatingLoaderUnsupportedMimeType);

                    while (xpsSchemaValidator.XmlReader.Read())
                        ;
                }
                else
                {
                    obj = XamlReader.Load(xpsSchemaValidator.XmlReader,
                        pc,
                        XamlParseMode.Synchronous, true, safeTypes);
                }

                _validResources.Pop();
            }
            finally
            {
                XpsLoadingContext.ActivePackageUri = previousPackageUri;
            }
        }

        return obj;
    }


    internal static void AssertDocumentMode()
    {
        // Once switched to document mode, we stay there
        DocumentMode = true;
    }


    internal void UriHitHandler(int node, Uri uri)
    {
        if (_uniqueUriRef != null)
        {
            if (_uniqueUriRef.Contains(uri))
            {
                if ((int)_uniqueUriRef[uri] != node)
                    throw new FileFormatException(SR.XpsValidatingLoaderDuplicateReference);
            }
            else
            {
                _uniqueUriRef.Add(uri, node);
            }
        }

        var validResources = _validResources.Peek();
        if (validResources != null)
        {
            if (!validResources.ContainsKey(uri))
            {
                // The hashtable is case sensitive, packuris are not, so if we do not find in hashtable,
                // do true comparison and add when found for next time...
                var found = false;
                foreach (Uri resUri in validResources.Keys)
                    if (PackUriHelper.ComparePackUri(resUri, uri) == 0)
                    {
                        validResources.Add(uri, validResources[resUri]);
                        found = true;
                        break;
                    }

                if (!found) throw new FileFormatException(SR.XpsValidatingLoaderUnlistedResource);
            }

            if (!(bool)validResources[uri]) throw new FileFormatException(SR.XpsValidatingLoaderUnsupportedMimeType);
        }
    }
}