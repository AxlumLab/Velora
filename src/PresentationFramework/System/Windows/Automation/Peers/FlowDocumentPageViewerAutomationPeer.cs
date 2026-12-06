// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: AutomationPeer associated with FlowDocumentPageViewer.
//

using System.Windows.Controls;
using MS.Internal.Documents;
// FlowDocumentPageViewer

// IFlowDocumentView

namespace System.Windows.Automation.Peers;

public class FlowDocumentPageViewerAutomationPeer : DocumentViewerBaseAutomationPeer
{
    public FlowDocumentPageViewerAutomationPeer(FlowDocumentPageViewer owner)
        : base(owner)
    {
    }

    protected override List<AutomationPeer> GetChildrenCore()
    {
        // Get children for all elements in the style.
        var children = base.GetChildrenCore();

        // If the owner is IFlowDocumentViewer, it means that it is embedded inside
        // FlowDocumentReaer. In this case DocumentAutumationPeer is already exposed.
        // Hence need to remove it from children collection.
        if (Owner is IFlowDocumentViewer && children != null && children.Count > 0)
            if (children[^1] is DocumentAutomationPeer)
            {
                children.RemoveAt(children.Count - 1);
                if (children.Count == 0) children = null;
            }

        return children;
    }

    protected override string GetClassNameCore()
    {
        return "FlowDocumentPageViewer";
    }
}