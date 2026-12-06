// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: AutomationPeer associated with DocumentViewerBase.
//

using System.Windows.Controls.Primitives;
// DocumentViewerBase

// IDocumentPaginatorSource

namespace System.Windows.Automation.Peers;

public class DocumentViewerBaseAutomationPeer : FrameworkElementAutomationPeer
{
    private DocumentAutomationPeer _documentPeer;

    public DocumentViewerBaseAutomationPeer(DocumentViewerBase owner)
        : base(owner)
    {
    }

    public override object GetPattern(PatternInterface patternInterface)
    {
        object returnValue = null;

        if (patternInterface == PatternInterface.Text)
        {
            // Make sure that Automation children are created.
            GetChildren();

            // Re-expose TextPattern from hosted document.
            if (_documentPeer != null)
            {
                _documentPeer.EventsSource = this;
                returnValue = _documentPeer.GetPattern(patternInterface);
            }
        }
        else
        {
            returnValue = base.GetPattern(patternInterface);
        }

        return returnValue;
    }

    protected override List<AutomationPeer> GetChildrenCore()
    {
        // Get children for all elements in the style.
        var children = base.GetChildrenCore();

        // Add AutomationPeer associated with the document.
        // Make it the first child of the collection.
        var documentPeer = GetDocumentAutomationPeer();
        if (_documentPeer != documentPeer)
        {
            _documentPeer?.OnDisconnected();
            _documentPeer = documentPeer as DocumentAutomationPeer;
        }

        if (documentPeer != null)
        {
            children ??= new List<AutomationPeer>();
            children.Add(documentPeer);
        }

        return children;
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Document;
    }

    protected override string GetClassNameCore()
    {
        return "DocumentViewer";
    }

    private AutomationPeer GetDocumentAutomationPeer()
    {
        AutomationPeer documentPeer = null;
        var document = ((DocumentViewerBase)Owner).Document;
        if (document != null)
        {
            if (document is UIElement)
                documentPeer = CreatePeerForElement((UIElement)document);
            else if (document is ContentElement)
                documentPeer = ContentElementAutomationPeer.CreatePeerForElement((ContentElement)document);
        }

        return documentPeer;
    }
}