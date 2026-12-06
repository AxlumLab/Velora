// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.CompilerServices;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using MS.Internal.KnownBoxes;

namespace System.Windows.Automation.Peers;

public class ComboBoxAutomationPeer : SelectorAutomationPeer, IValueProvider, IExpandCollapseProvider
{
    public ComboBoxAutomationPeer(ComboBox owner) : base(owner)
    {
    }


    void IExpandCollapseProvider.Expand()
    {
        if (!IsEnabled())
            throw new ElementNotEnabledException();

        var owner = (ComboBox)this.Owner;
        owner.SetCurrentValueInternal(ComboBox.IsDropDownOpenProperty, BooleanBoxes.TrueBox);
    }


    void IExpandCollapseProvider.Collapse()
    {
        if (!IsEnabled())
            throw new ElementNotEnabledException();

        var owner = (ComboBox)this.Owner;
        owner.SetCurrentValueInternal(ComboBox.IsDropDownOpenProperty, BooleanBoxes.FalseBox);
    }


    ExpandCollapseState IExpandCollapseProvider.ExpandCollapseState
    {
        get
        {
            var owner = (ComboBox)this.Owner;
            return owner.IsDropDownOpen ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;
        }
    }


    //[CodeAnalysis("AptcaMethodsShouldOnlyCallAptcaMethods")] //Tracking Bug: 29647
    void IValueProvider.SetValue(string val)
    {
        ArgumentNullException.ThrowIfNull(val);

        var owner = (ComboBox)Owner;

        if (!owner.IsEnabled)
            throw new ElementNotEnabledException();

        owner.SetCurrentValueInternal(ComboBox.TextProperty, val);
    }

    string IValueProvider.Value => ((ComboBox)this.Owner).Text;


    bool IValueProvider.IsReadOnly
    {
        get
        {
            var owner = (ComboBox)Owner;
            return !owner.IsEnabled || owner.IsReadOnly;
        }
    }

    protected override ItemAutomationPeer CreateItemAutomationPeer(object item)
    {
        // Use the same peer as ListBox
        return new ListBoxItemAutomationPeer(item, this);
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.ComboBox;
    }

    protected override string GetClassNameCore()
    {
        return "ComboBox";
    }

    public override object GetPattern(PatternInterface pattern)
    {
        object iface = null;
        var owner = (ComboBox)Owner;

        if (pattern == PatternInterface.Value)
        {
            if (owner.IsEditable) iface = this;
        }
        else if (pattern == PatternInterface.ExpandCollapse)
        {
            iface = this;
        }
        else if (pattern == PatternInterface.Scroll && !owner.IsDropDownOpen)
        {
            iface = this;
        }
        else
        {
            iface = base.GetPattern(pattern);
        }

        return iface;
    }

    protected override List<AutomationPeer> GetChildrenCore()
    {
        var children = base.GetChildrenCore();

        //  include text box part into children collection
        var owner = (ComboBox)Owner;
        var textBox = owner.EditableTextBoxSite;
        if (textBox != null)
        {
            var peer = CreatePeerForElement(textBox);
            if (peer != null)
            {
                children ??= new List<AutomationPeer>();

                children.Insert(0, peer);
            }
        }

        return children;
    }

    protected override void SetFocusCore()
    {
        var owner = (ComboBox)Owner;
        if (owner.Focusable)
        {
            if (!owner.Focus())
            {
                //The fox might have went to the TextBox inside Combobox if it is editable.
                if (owner.IsEditable)
                {
                    var tb = owner.EditableTextBoxSite;
                    if (tb == null || !tb.IsKeyboardFocused)
                        throw new InvalidOperationException(SR.SetFocusFailed);
                }
                else
                {
                    throw new InvalidOperationException(SR.SetFocusFailed);
                }
            }
        }
        else
        {
            throw new InvalidOperationException(SR.SetFocusFailed);
        }
    }

    internal void ScrollItemIntoView(object item)
    {
        // Item can be scrolled into view only when the Combo is expanded.
        // If combo is not expanded the possible solution is expanding scrolling and 
        // bringing back to original state but that is a breaking change and if there is a strong case can be supported later. 
        if (((IExpandCollapseProvider)this).ExpandCollapseState == ExpandCollapseState.Expanded)
        {
            var owner = (ComboBox)Owner;
            if (owner.ItemContainerGenerator.Status == GeneratorStatus.ContainersGenerated)
                owner.OnBringItemIntoView(item);
            else
                // The items aren't generated, try at a later time
                Dispatcher.BeginInvoke(DispatcherPriority.Loaded,
                    new DispatcherOperationCallback(owner.OnBringItemIntoView), item);
        }
    }

    // BUG 1555137: Never inline, as we don't want to unnecessarily link the automation DLL
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal void RaiseValuePropertyChangedEvent(string oldValue, string newValue)
    {
        if (oldValue != newValue) RaisePropertyChangedEvent(ValuePatternIdentifiers.ValueProperty, oldValue, newValue);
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