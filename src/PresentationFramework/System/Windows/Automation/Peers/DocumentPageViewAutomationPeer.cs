// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: AutomationPeer associated with DocumentPageView.
//

using System.Globalization;
using System.Windows.Controls.Primitives;
// CultureInfo

// DocumentPageView

namespace System.Windows.Automation.Peers;

public class DocumentPageViewAutomationPeer : FrameworkElementAutomationPeer
{
    public DocumentPageViewAutomationPeer(DocumentPageView owner)
        : base(owner)
    {
    }

    protected override List<AutomationPeer> GetChildrenCore()
    {
        return null;
    }

    protected override string GetAutomationIdCore()
    {
        // Initialize the result to Empty, so that if Name is not set on the
        // DocumentPageView, and there is no valid PageNumber set, then the
        // AutomationId will remain blank to avoid duplicate entries.
        var result = string.Empty;
        var owner = (DocumentPageView)Owner;

        // Check if a Name is already set on the DocumentPageView, otherwise attempt
        // to construct one.
        if (!string.IsNullOrEmpty(owner.Name))
            result = owner.Name;
        else if (owner.PageNumber is >= 0 and < int.MaxValue)
            // This will set the AutomationId to a string that represents the current
            // page number, i.e. "DocumentPage1" will represent the first page.  These numbers
            // will be kept in a 1-indexed format.  InvariantCulture is used to ensure
            // that these AutomationIds will not change with the language, so that they
            // can be trusted to always work in automation.
            result = string.Create(CultureInfo.InvariantCulture, $"DocumentPage{owner.PageNumber + 1}");

        return result;
    }
}