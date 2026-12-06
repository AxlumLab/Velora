// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.CompilerServices;
using System.Windows.Automation.Provider;
using System.Windows.Controls;

namespace System.Windows.Automation.Peers;

public class ExpanderAutomationPeer : FrameworkElementAutomationPeer, IExpandCollapseProvider
{
    public ExpanderAutomationPeer(Expander owner) : base(owner)
    {
    }


    void IExpandCollapseProvider.Expand()
    {
        if (!IsEnabled())
            throw new ElementNotEnabledException();

        var owner = (Expander)this.Owner;
        owner.IsExpanded = true;
    }

    void IExpandCollapseProvider.Collapse()
    {
        if (!IsEnabled())
            throw new ElementNotEnabledException();

        var owner = (Expander)this.Owner;
        owner.IsExpanded = false;
    }

    ExpandCollapseState IExpandCollapseProvider.ExpandCollapseState
    {
        get
        {
            var owner = (Expander)this.Owner;
            return owner.IsExpanded ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;
        }
    }

    protected override string GetClassNameCore()
    {
        return "Expander";
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Group;
    }

    protected override List<AutomationPeer> GetChildrenCore()
    {
        var children = base.GetChildrenCore();
        var expanderToggleButton = ((Expander)Owner).ExpanderToggleButton;

        if (!AccessibilitySwitches.UseNetFx47CompatibleAccessibilityFeatures && children != null)
            foreach (UIElementAutomationPeer peer in children)
                if (peer.Owner == expanderToggleButton)
                {
                    peer.EventsSource =
                        !AccessibilitySwitches.UseNetFx472CompatibleAccessibilityFeatures && EventsSource != null
                            ? EventsSource
                            : this;
                    break;
                }

        return children;
    }

    protected override bool HasKeyboardFocusCore()
    {
        return (!AccessibilitySwitches.UseNetFx47CompatibleAccessibilityFeatures &&
                ((Expander)Owner).IsExpanderToggleButtonFocused)
               || base.HasKeyboardFocusCore();
    }

    public override object GetPattern(PatternInterface pattern)
    {
        object iface = null;

        if (pattern == PatternInterface.ExpandCollapse)
            iface = this;
        else
            iface = base.GetPattern(pattern);

        return iface;
    }

    // BUG 1555137: Never inline, as we don't want to unnecessarily link the automation DLL
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal void RaiseExpandCollapseAutomationEvent(bool oldValue, bool newValue)
    {
        RaisePropertyChangedEvent(
            ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty,
            oldValue ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed,
            newValue ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed);
    }
}