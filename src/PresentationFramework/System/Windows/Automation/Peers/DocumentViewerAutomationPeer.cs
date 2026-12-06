// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Automation.Provider;
using System.Windows.Controls;

namespace System.Windows.Automation.Peers;

public class DocumentViewerAutomationPeer : DocumentViewerBaseAutomationPeer
{
    public DocumentViewerAutomationPeer(DocumentViewer owner)
        : base(owner)
    {
    }

    protected override string GetClassNameCore()
    {
        return "DocumentViewer";
    }

    public override object GetPattern(PatternInterface patternInterface)
    {
        object returnValue = null;

        // Check if provided patternInterface is for Scroll, which is all
        // that is currently exposed.
        if (patternInterface == PatternInterface.Scroll)
        {
            // Get a reference to DocumentViewer's ScrollViewer
            var owner = (DocumentViewer)Owner;
            if (owner.ScrollViewer != null)
            {
                // Get a reference to ScrollViewer's AutomationPeer.
                var scrollPeer = CreatePeerForElement(owner.ScrollViewer);
                if (scrollPeer is not null and IScrollProvider)
                {
                    scrollPeer.EventsSource = this;
                    returnValue = scrollPeer;
                }
            }
        }
        else
        {
            returnValue = base.GetPattern(patternInterface);
        }

        return returnValue;
    }
}