// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Controls;
using System.Windows.Documents;
using MS.Internal.Automation;
using MS.Internal.Documents;

namespace System.Windows.Automation.Peers;

public class RichTextBoxAutomationPeer : TextAutomationPeer
{
    private TextAdaptor _textPattern;

    public RichTextBoxAutomationPeer(RichTextBox owner) : base(owner)
    {
        _textPattern = new TextAdaptor(this, owner.TextContainer);
    }

    protected override string GetClassNameCore()
    {
        return "RichTextBox";
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Document;
    }

    public override object GetPattern(PatternInterface patternInterface)
    {
        object returnValue = null;
        var owner = (RichTextBox)Owner;

        if (patternInterface == PatternInterface.Text)
        {
            _textPattern ??= new TextAdaptor(this, owner.TextContainer);

            return _textPattern;
        }

        if (patternInterface == PatternInterface.Scroll)
        {
            if (owner.ScrollViewer != null)
            {
                returnValue = owner.ScrollViewer.CreateAutomationPeer();
                ((AutomationPeer)returnValue).EventsSource = this;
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
        var owner = (RichTextBox)Owner;
        return TextContainerHelper.GetAutomationPeersFromRange(owner.TextContainer.Start, owner.TextContainer.End,
            null);
    }

    internal override List<AutomationPeer> GetAutomationPeersFromRange(ITextPointer start, ITextPointer end)
    {
        // Force children connection to automation tree.
        GetChildren();

        var owner = (RichTextBox)Owner;
        return TextContainerHelper.GetAutomationPeersFromRange(start, end, owner.TextContainer.Start);
    }
}