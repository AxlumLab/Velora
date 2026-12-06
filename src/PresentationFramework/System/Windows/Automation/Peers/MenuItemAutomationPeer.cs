// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.CompilerServices;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using MS.Internal.KnownBoxes;

namespace System.Windows.Automation.Peers;

public class MenuItemAutomationPeer : FrameworkElementAutomationPeer, IExpandCollapseProvider, IInvokeProvider,
    IToggleProvider
{
    public MenuItemAutomationPeer(MenuItem owner) : base(owner)
    {
    }

    void IExpandCollapseProvider.Expand()
    {
        if (!IsEnabled())
            throw new ElementNotEnabledException();

        var owner = (MenuItem)Owner;
        var role = owner.Role;

        if ((role != MenuItemRole.TopLevelHeader && role != MenuItemRole.SubmenuHeader)
            || !owner.HasItems)
            throw new InvalidOperationException(SR.UIA_OperationCannotBePerformed);

        owner.OpenMenu();
    }

    void IExpandCollapseProvider.Collapse()
    {
        if (!IsEnabled())
            throw new ElementNotEnabledException();

        var owner = (MenuItem)Owner;
        var role = owner.Role;

        if ((role != MenuItemRole.TopLevelHeader && role != MenuItemRole.SubmenuHeader)
            || !owner.HasItems)
            throw new InvalidOperationException(SR.UIA_OperationCannotBePerformed);

        owner.SetCurrentValueInternal(MenuItem.IsSubmenuOpenProperty, BooleanBoxes.FalseBox);
    }

    ExpandCollapseState IExpandCollapseProvider.ExpandCollapseState
    {
        get
        {
            var result = ExpandCollapseState.Collapsed;
            var owner = (MenuItem)Owner;
            var role = owner.Role;

            if (role == MenuItemRole.TopLevelItem || role == MenuItemRole.SubmenuItem || !owner.HasItems)
                result = ExpandCollapseState.LeafNode;
            else if (owner.IsSubmenuOpen) result = ExpandCollapseState.Expanded;

            return result;
        }
    }

    void IInvokeProvider.Invoke()
    {
        if (!IsEnabled())
            throw new ElementNotEnabledException();

        var owner = (MenuItem)Owner;

        var role = owner.Role;

        if (role is MenuItemRole.TopLevelItem or MenuItemRole.SubmenuItem)
            owner.ClickItem();
        else if (role is MenuItemRole.TopLevelHeader or MenuItemRole.SubmenuHeader) owner.ClickHeader();
    }

    void IToggleProvider.Toggle()
    {
        if (!IsEnabled())
            throw new ElementNotEnabledException();

        var owner = (MenuItem)Owner;

        if (!owner.IsCheckable) throw new InvalidOperationException(SR.UIA_OperationCannotBePerformed);

        owner.SetCurrentValueInternal(MenuItem.IsCheckedProperty, BooleanBoxes.Box(!owner.IsChecked));
    }

    ToggleState IToggleProvider.ToggleState
    {
        get
        {
            var owner = (MenuItem)Owner;
            return owner.IsChecked ? ToggleState.On : ToggleState.Off;
        }
    }

    protected override string GetClassNameCore()
    {
        return "MenuItem";
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.MenuItem;
    }

    public override object GetPattern(PatternInterface patternInterface)
    {
        object result = null;
        var owner = (MenuItem)Owner;

        if (patternInterface == PatternInterface.ExpandCollapse)
        {
            var role = owner.Role;
            if ((role == MenuItemRole.TopLevelHeader || role == MenuItemRole.SubmenuHeader)
                && owner.HasItems)
                result = this;
        }
        else if (patternInterface == PatternInterface.Toggle)
        {
            if (owner.IsCheckable) result = this;
        }
        else if (patternInterface == PatternInterface.Invoke)
        {
            var role = owner.Role;
            if ((role == MenuItemRole.TopLevelItem || role == MenuItemRole.SubmenuItem)
                && !owner.HasItems)
                result = this;
        }
        else if (patternInterface == PatternInterface.SynchronizedInput)
        {
            result = base.GetPattern(patternInterface);
        }


        return result;
    }

    protected override int GetSizeOfSetCore()
    {
        var sizeOfSet = base.GetSizeOfSetCore();

        if (sizeOfSet == AutomationProperties.AutomationSizeOfSetDefault)
        {
            var owner = (MenuItem)Owner;
            var parent = ItemsControl.ItemsControlFromItemContainer(owner);

            sizeOfSet = ItemAutomationPeer.GetSizeOfSetFromItemsControl(parent, owner);

            foreach (var item in parent.Items)
                if (item is Separator)
                    sizeOfSet -= 1;
        }

        return sizeOfSet;
    }

    protected override int GetPositionInSetCore()
    {
        var positionInSet = base.GetPositionInSetCore();

        if (positionInSet == AutomationProperties.AutomationPositionInSetDefault)
        {
            var owner = (MenuItem)Owner;
            var parent = ItemsControl.ItemsControlFromItemContainer(owner);

            positionInSet = ItemAutomationPeer.GetPositionInSetFromItemsControl(parent, owner);

            foreach (var item in parent.Items)
            {
                if (item == owner) break;
                if (item is Separator) positionInSet -= 1;
            }
        }

        return positionInSet;
    }

    protected override string GetAccessKeyCore()
    {
        var accessKey = base.GetAccessKeyCore();
        if (!string.IsNullOrEmpty(accessKey))
        {
            var menuItem = (MenuItem)Owner;
            var role = menuItem.Role;
            if (role is MenuItemRole.TopLevelHeader or MenuItemRole.TopLevelItem) accessKey = $"Alt+{accessKey}";
        }

        return accessKey;
    }

    // MenuItem cannot rely on the base which gets the visal children because submenu items are part of
    // other visual tree under a Popup.
    // We return the list of items containers if they are currently visible
    // In case MenuItem is not expanded we return null
    protected override List<AutomationPeer> GetChildrenCore()
    {
        var children = base.GetChildrenCore();

        if (ExpandCollapseState.Expanded == ((IExpandCollapseProvider)this).ExpandCollapseState)
        {
            var owner = (ItemsControl)Owner;
            var items = owner.Items;

            if (items.Count > 0)
            {
                children = new List<AutomationPeer>(items.Count);
                for (var i = 0; i < items.Count; i++)
                    if (owner.ItemContainerGenerator.ContainerFromIndex(i) is UIElement uiElement)
                    {
                        var peer = FromElement(uiElement);
                        peer ??= CreatePeerForElement(uiElement);
                        if (peer != null)
                            children.Add(peer);
                    }
            }
        }

        return children;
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

    [MethodImpl(MethodImplOptions.NoInlining)]
    internal void RaiseToggleStatePropertyChangedEvent(bool oldValue, bool newValue)
    {
        RaisePropertyChangedEvent(TogglePatternIdentifiers.ToggleStateProperty,
            oldValue ? ConvertToToggleState(oldValue) : ConvertToToggleState(newValue),
            newValue ? ConvertToToggleState(oldValue) : ConvertToToggleState(newValue));
    }

    private static ToggleState ConvertToToggleState(bool value)
    {
        return value ? ToggleState.On : ToggleState.Off;
    }

    // Return the base without the AccessKey character
    protected override string GetNameCore()
    {
        var result = base.GetNameCore();
        if (!string.IsNullOrEmpty(result))
        {
            var menuItem = (MenuItem)Owner;
            if (menuItem.Header is string) return AccessText.RemoveAccessKeyMarker(result);
        }

        return result;
    }
}