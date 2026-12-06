// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.IO;
using System.Windows.Markup;
using System.Windows.Navigation;
using MS.Internal;
using MS.Internal.Documents;
using MS.Internal.Utility;

//
// Description:
//      Implements the DocumentReference element
//

namespace System.Windows.Documents;

[UsableDuringInitialization(false)]
public sealed class DocumentReference : FrameworkElement, IUriContext
{
    public static readonly DependencyProperty SourceProperty =
        DependencyProperty.Register(
            "Source",
            typeof(Uri),
            typeof(DocumentReference),
            new FrameworkPropertyMetadata(
                null,
                OnSourceChanged));


    private FixedDocument _doc;

    public DocumentReference()
    {
        _Init();
    }


    public Uri Source
    {
        get => (Uri)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }


    // return most recent result of GetDocument, if it is still alive
    internal FixedDocument CurrentlyLoadedDoc { get; private set; }

    Uri IUriContext.BaseUri
    {
        get => (Uri)GetValue(BaseUriHelper.BaseUriProperty);
        set => SetValue(BaseUriHelper.BaseUriProperty, value);
    }


    public FixedDocument GetDocument(bool forceReload)
    {
        DocumentsTrace.FixedDocumentSequence.IDF.Trace(
            $"DocumentReference.GetDocument ({Source ?? new Uri("", UriKind.RelativeOrAbsolute)}, {forceReload})");
        VerifyAccess();

        FixedDocument idp = null;
        if (_doc != null)
        {
            idp = _doc;
        }
        else
        {
            if (!forceReload) idp = CurrentlyLoadedDoc;

            if (idp == null)
            {
                var idpReloaded = _LoadDocument();
                if (idpReloaded != null)
                {
                    DocumentsTrace.FixedDocumentSequence.IDF.Trace(
                        $"DocumentReference.GetDocument Loaded IDP {idpReloaded.GetHashCode()}");
                    // save the doc's identity
                    CurrentlyLoadedDoc = idpReloaded;
                    idp = idpReloaded;
                }
            }
        }

        if (idp != null) LogicalTreeHelper.AddLogicalChild(Parent, idp);
        return idp;
    }

    public void SetDocument(FixedDocument doc)
    {
        VerifyAccess();
        CurrentlyLoadedDoc = null;
        _doc = doc;
    }

    private static void OnSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        DocumentsTrace.FixedDocumentSequence.IDF.Trace("DocumentReference.Source_Invaidated");
        var docRef = (DocumentReference)d;

        if (!Equals(e.OldValue, e.NewValue))
        {
            var oldSource = (Uri)e.OldValue;
            var newSource = (Uri)e.NewValue;
            DocumentsTrace.FixedDocumentSequence.IDF.Trace(
                $"====Replace old doc {(oldSource == null ? "null" : oldSource.ToString())} with new {(newSource == null ? "null" : newSource.ToString())}");
            // drop loaded document if source changed
            docRef._doc = null;
            //
            // #966803: Source change won't be a support scenario.
            //
        }
    }


#if DEBUG
    internal void Dump()
    {
        DocumentsTrace.FixedDocumentSequence.Content.Trace(
            $"""
                  This {GetHashCode()}
                      Source {(Source == null ? "null" : Source.ToString())}
                      _doc   {_doc?.GetHashCode() ?? 0}
                      _docIdentity {CurrentlyLoadedDoc?.GetHashCode() ?? 0}
             """);
    }
#endif


    private void _Init()
    {
        InheritanceBehavior = InheritanceBehavior.SkipToAppNow;
    }


    private Uri _ResolveUri()
    {
        var uriToNavigate = Source;
        if (uriToNavigate != null)
            uriToNavigate = BindUriHelper.GetUriToNavigate(this, ((IUriContext)this).BaseUri, uriToNavigate);
        return uriToNavigate;
    }


    // sync load a document
    private FixedDocument _LoadDocument()
    {
        FixedDocument idp = null;
        var uriToLoad = _ResolveUri();
        if (uriToLoad != null)
        {
            // Package-boundary guard. Reject any URI that escapes the XPS package.
            XpsLoadingContext.EnforcePackageRelativeUri(((IUriContext)this).BaseUri, uriToLoad);

            Stream docStream = null;

            docStream = WpfWebRequestHelper.CreateRequestAndGetResponseStream(uriToLoad, out var mimeType);
            if (docStream == null) throw new ApplicationException(SR.DocumentReferenceNotFound);

            ParserContext pc = new()
            {
                BaseUri = uriToLoad
            };

            if (BindUriHelper.IsXamlMimeType(mimeType))
            {
                XpsValidatingLoader loader = new();
                idp = loader.Load(docStream, ((IUriContext)this).BaseUri, pc, mimeType) as FixedDocument;
            }
            else if (MimeTypeMapper.BamlMime.AreTypeAndSubTypeEqual(mimeType))
            {
                idp = XamlReader.LoadBaml(docStream, pc, null, true) as FixedDocument;
            }
            else
            {
                throw new ApplicationException(SR.DocumentReferenceUnsupportedMimeType);
            }

            idp.DocumentReference = this;
        }

        return idp;
    }
}