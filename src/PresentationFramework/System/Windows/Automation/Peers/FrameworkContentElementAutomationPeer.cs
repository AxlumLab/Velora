// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: AutomationPeer associated with FrameworkContnetElement.
//

using System.Windows.Controls;

// Label

namespace System.Windows.Automation.Peers;

public class FrameworkContentElementAutomationPeer : ContentElementAutomationPeer
{
    public FrameworkContentElementAutomationPeer(FrameworkContentElement owner)
        : base(owner)
    {
    }

    protected override string GetAutomationIdCore()
    {
        //  1. fetch AutomationProperties.AutomationIdProperty
        var result = base.GetAutomationIdCore();

        if (string.IsNullOrEmpty(result))
            //  2. fetch x:Uid
            // Uid's do not appear on content elements.
            // result = DefinitionProperties.GetUid(Owner);
            if (string.IsNullOrEmpty(result))
                //  3. fetch FrameworkElement.NameProperty
                result = ((FrameworkContentElement)Owner).Name;

        return result ?? string.Empty;
    }

    protected override string GetHelpTextCore()
    {
        var result = base.GetHelpTextCore();
        if (string.IsNullOrEmpty(result))
        {
            var toolTip = ((FrameworkContentElement)Owner).ToolTip;
            if (toolTip != null)
            {
                result = toolTip as string;
                if (string.IsNullOrEmpty(result))
                    if (toolTip is FrameworkElement toolTipElement)
                        result = toolTipElement.GetPlainText();
            }
        }

        return result ?? string.Empty;
    }

    protected override AutomationPeer GetLabeledByCore()
    {
        var labelPeer = base.GetLabeledByCore();
        if (labelPeer == null)
        {
            var label = Label.GetLabeledBy(Owner);
            if (label != null)
                return label.GetAutomationPeer();
        }

        return labelPeer;
    }
}