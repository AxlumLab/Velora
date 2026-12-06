// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//     This processor looks for FixedPage elements.  When generating
//     locators it produces a locator part identifying the FixedPage's
//     index in the parent FixedDocument.  When resolving, it looks for
//     the FixedPage in the required index.  When processing it
//     processes annotations for any FixedPage it finds.
//
//

using System.Globalization;
using System.Windows;
using System.Windows.Annotations;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Xml;

namespace MS.Internal.Annotations.Anchoring;

internal class FixedPageProcessor : SubTreeProcessor
{
    public static readonly string Id = "FixedPage";


    // Name of the value attribute containing the hash
    private static readonly string ValueAttributeName = "Value";

    // Name of the locator part produced by this processor.
    private static readonly XmlQualifiedName PageNumberElementName =
        new("PageNumber", AnnotationXmlConstants.Namespaces.BaseSchemaNamespace);

    // ContentLocatorPart types understood by this processor
    private static readonly XmlQualifiedName[] LocatorPartTypeNames =
    [
        PageNumberElementName
    ];

    // Specifies whether the processor should use the logical tree to resolve locator parts.
    // If this is false (the default) only visible pages will be found.
    private bool _useLogicalTree;


    public FixedPageProcessor(LocatorManager manager) : base(manager)
    {
    }


    internal bool UseLogicalTree
    {
        set => _useLogicalTree = value;
    }


    public override IList<IAttachedAnnotation> PreProcessNode(DependencyObject node, out bool calledProcessAnnotations)
    {
        ArgumentNullException.ThrowIfNull(node);


        if (node is DocumentPageView dpv && (dpv.DocumentPage is FixedDocumentPage ||
                                             dpv.DocumentPage is FixedDocumentSequenceDocumentPage))
        {
            calledProcessAnnotations = true;
            return Manager.ProcessAnnotations(dpv);
        }

        calledProcessAnnotations = false;
        return null;
    }

    public override ContentLocator GenerateLocator(PathNode node, out bool continueGenerating)
    {
        ArgumentNullException.ThrowIfNull(node);

        // Initial value
        continueGenerating = true;

        ContentLocator locator = null;

        var pageNb = -1;

        if (node.Node is DocumentPageView dpv)
        {
            // Only produce locator parts for FixedDocumentPages
            if (dpv.DocumentPage is FixedDocumentPage or FixedDocumentSequenceDocumentPage) pageNb = dpv.PageNumber;
        }
        else
        {
            if (node.Node is FixedTextSelectionProcessor.FixedPageProxy fPage) pageNb = fPage.Page;
        }

        if (pageNb >= 0)
        {
            locator = new ContentLocator();
            var locatorPart = CreateLocatorPart(pageNb);
            locator.Parts.Add(locatorPart);
        }

        return locator;
    }

    public override DependencyObject ResolveLocatorPart(ContentLocatorPart locatorPart, DependencyObject startNode,
        out bool continueResolving)
    {
        ArgumentNullException.ThrowIfNull(locatorPart);
        ArgumentNullException.ThrowIfNull(startNode);

        if (PageNumberElementName != locatorPart.PartType)
            throw new ArgumentException(
                SR.Format(SR.IncorrectLocatorPartType, $"{locatorPart.PartType.Namespace}:{locatorPart.PartType.Name}"),
                nameof(locatorPart));

        // Initial value
        continueResolving = true;

        var pageNumber = 0;
        var pageNumberString = locatorPart.NameValuePairs[ValueAttributeName];

        if (pageNumberString != null)
            pageNumber = int.Parse(pageNumberString, NumberFormatInfo.InvariantInfo);
        else
            throw new ArgumentException(
                SR.Format(SR.IncorrectLocatorPartType, $"{locatorPart.PartType.Namespace}:{locatorPart.PartType.Name}"),
                nameof(locatorPart));


        // Get the actual FixedPage for the page number specified in the LocatorPart.  We need
        // the actual FixedPage cause its what exists in the visual tree and what we'll use to
        // anchor the annotations to.
        FixedDocumentPage page = null;
        IDocumentPaginatorSource document = null;
        DocumentPageView dpv = null;
        if (_useLogicalTree)
        {
            document = startNode as FixedDocument;
            if (document != null)
            {
                page = document.DocumentPaginator.GetPage(pageNumber) as FixedDocumentPage;
            }
            else
            {
                document = startNode as FixedDocumentSequence;
                if (document != null)
                    if (document.DocumentPaginator.GetPage(pageNumber) is FixedDocumentSequenceDocumentPage
                        sequencePage)
                        page = sequencePage.ChildDocumentPage as FixedDocumentPage;
            }
        }
        else
        {
            dpv = startNode as DocumentPageView;
            if (dpv != null)
            {
                page = dpv.DocumentPage as FixedDocumentPage;
                if (page == null)
                    if (dpv.DocumentPage is FixedDocumentSequenceDocumentPage sequencePage)
                        page = sequencePage.ChildDocumentPage as FixedDocumentPage;

                // If this was the wrong fixed page we want to stop searching this subtree
                if (page != null && dpv.PageNumber != pageNumber)
                {
                    continueResolving = false;
                    page = null;
                }
            }
        }

        if (page != null) return page.FixedPage;

        return null;
    }

    public override XmlQualifiedName[] GetLocatorPartTypes()
    {
        return (XmlQualifiedName[])LocatorPartTypeNames.Clone();
    }


    internal static ContentLocatorPart CreateLocatorPart(int page)
    {
        Debug.Assert(page >= 0, "page can not be negative");

        ContentLocatorPart part = new(PageNumberElementName);

        part.NameValuePairs.Add(ValueAttributeName, page.ToString(NumberFormatInfo.InvariantInfo));
        return part;
    }
}