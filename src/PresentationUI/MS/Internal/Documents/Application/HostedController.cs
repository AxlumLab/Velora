// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description:
// Responsible for the lifecycle of the Document when hosted in a browser.

namespace MS.Internal.Documents.Application
{

    internal class HostedController : IDocumentController
{
    #region IDocumentController Members
    //--------------------------------------------------------------------------
    // IDocumentController Members
    //--------------------------------------------------------------------------

    bool IDocumentController.EnableEdit(Document document)
    {
        return false;
    }

    bool IDocumentController.Open(Document document)
    {
        return false;
    }

    bool IDocumentController.Rebind(Document document)
    {
        bool handled = false;

        if (document.IsReloadNeeded)
        {
            Trace.SafeWrite(
                Trace.File,
                "Navigation requested for Rebind.");

            NavigationHelper.NavigateToDocument(document);

            document.IsReloadNeeded = false;
            handled = true;
        }

        return handled;
    }

    bool IDocumentController.SaveAsPreperation(Document document)
    {
        return false;
    }

    bool IDocumentController.SaveCommit(Document document)
    {
        return false;
    }

    bool IDocumentController.SavePreperation(Document document)
    {
        return false;
    }

    #endregion IDocumentController Members

    #region IChainOfResponsibiltyNode<Document> Members
    //--------------------------------------------------------------------------
    // IChainOfResponsibiltyNode<Document> Members
    //--------------------------------------------------------------------------

    bool IChainOfResponsibiltyNode<Document>.IsResponsible(Document subject)
    {
        return NavigationHelper.Navigate != null;
    }

    #endregion IChainOfResponsibiltyNode<Document> Members
}
}
