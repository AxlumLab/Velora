// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Base class for AutomationPeers associated with TextPattern.
//

using System.Runtime.CompilerServices;
using System.Windows.Automation.Provider;
using System.Windows.Documents;
using MS.Internal.Automation;
// IRawElementProviderSimple
// ITextPointer

// EventMap, TextAdaptor

namespace System.Windows.Automation.Peers;

public abstract class TextAutomationPeer : FrameworkElementAutomationPeer
{
    protected TextAutomationPeer(FrameworkElement owner)
        : base(owner)
    {
    }

    // Never inline, as we don't want to unnecessarily link the automation DLL.
    [MethodImpl(MethodImplOptions.NoInlining)]
    public virtual void RaiseActiveTextPositionChangedEvent(TextPointer rangeStart, TextPointer rangeEnd)
    {
        if (EventMap.HasRegisteredEvent(AutomationEvents.ActiveTextPositionChanged))
        {
            var provider = ProviderFromPeer(this);
            if (provider != null)
            {
                ActiveTextPositionChangedEventArgs args = new(TextRangeFromTextPointers(rangeStart, rangeEnd));
                AutomationInteropProvider.RaiseAutomationEvent(
                    AutomationElementIdentifiers.ActiveTextPositionChangedEvent,
                    provider,
                    args);
            }
        }
    }

    private ITextRangeProvider TextRangeFromTextPointers(TextPointer rangeStart, TextPointer rangeEnd)
    {
        var textAdaptor = GetPattern(PatternInterface.Text) as TextAdaptor;
        return textAdaptor?.TextRangeFromTextPointers(rangeStart, rangeEnd);
    }

    protected override string GetNameCore()
    {
        var result = AutomationProperties.GetName(Owner);

        if (string.IsNullOrEmpty(result))
        {
            var labelAutomationPeer = GetLabeledByCore();
            if (labelAutomationPeer != null) result = labelAutomationPeer.GetName();
        }

        return result ?? string.Empty;
    }

    internal new IRawElementProviderSimple ProviderFromPeer(AutomationPeer peer)
    {
        return base.ProviderFromPeer(peer);
    }

    internal DependencyObject ElementFromProvider(IRawElementProviderSimple provider)
    {
        DependencyObject element = null;
        var peer = PeerFromProvider(provider);
        if (peer is UIElementAutomationPeer)
            element = ((UIElementAutomationPeer)peer).Owner;
        else if (peer is ContentElementAutomationPeer) element = ((ContentElementAutomationPeer)peer).Owner;
        return element;
    }

    internal abstract List<AutomationPeer> GetAutomationPeersFromRange(ITextPointer start, ITextPointer end);
}