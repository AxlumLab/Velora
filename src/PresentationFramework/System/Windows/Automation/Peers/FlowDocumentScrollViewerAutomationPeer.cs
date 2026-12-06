// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: AutomationPeer associated with FlowDocumentScrollViewer.
//

using System.Windows.Automation.Provider;
using System.Windows.Controls;
using MS.Internal.Documents;
// IScrollProvider
// FlowDocumentScrollViewer
// FlowDocument

// IFlowDocumentViewer


namespace System.Windows.Automation.Peers;

public class FlowDocumentScrollViewerAutomationPeer : FrameworkElementAutomationPeer
{
    private DocumentAutomationPeer _documentPeer;

    public FlowDocumentScrollViewerAutomationPeer(FlowDocumentScrollViewer owner)
        : base(owner)
    {
    }

    public override object GetPattern(PatternInterface patternInterface)
    {
        object returnValue = null;

        if (patternInterface == PatternInterface.Scroll)
        {
            var owner = (FlowDocumentScrollViewer)Owner;
            if (owner.ScrollViewer != null)
            {
                var scrollPeer = CreatePeerForElement(owner.ScrollViewer);
                if (scrollPeer is not null and IScrollProvider)
                {
                    scrollPeer.EventsSource = this;
                    returnValue = scrollPeer;
                }
            }
        }
        else if (patternInterface == PatternInterface.Text)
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
        else if (patternInterface == PatternInterface.SynchronizedInput)
        {
            returnValue = base.GetPattern(patternInterface);
        }

        return returnValue;
    }

    protected override List<AutomationPeer> GetChildrenCore()
    {
        // Get children for all elements in the style.
        var children = base.GetChildrenCore();

        // If the owner is IFlowDocumentViewer, it means that it is embedded inside
        // FlowDocumentReaer. In this case DocumentAutumationPeer is already exposed.
        // Hence there is no need to add it to children collection.
        if (Owner is not IFlowDocumentViewer)
        {
            // Add AutomationPeer associated with the document.
            // Make it the first child of the collection.
            var document = ((FlowDocumentScrollViewer)Owner).Document;
            if (document != null)
            {
                var documentPeer = ContentElementAutomationPeer.CreatePeerForElement(document);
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
            }
        }

        return children;
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Document;
    }

    protected override string GetClassNameCore()
    {
        return "FlowDocumentScrollViewer";
    }
}