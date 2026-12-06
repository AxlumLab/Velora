// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.ObjectModel;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using MS.Internal;
using MS.Internal.Controls;
using MS.Internal.Data;

namespace System.Windows.Automation.Peers;

public abstract class ItemAutomationPeer : AutomationPeer, IVirtualizedItemProvider
{
    private object _item; // for value-types: item;  for reference-types: IWR(item)
    private ItemsControlAutomationPeer _itemsControlAutomationPeer;

    protected ItemAutomationPeer(object item, ItemsControlAutomationPeer itemsControlAutomationPeer)
    {
        Item = item;
        _itemsControlAutomationPeer = itemsControlAutomationPeer;
    }

    internal override bool AncestorsInvalid
    {
        get => base.AncestorsInvalid;
        set
        {
            base.AncestorsInvalid = value;
            if (value)
                return;
            var wrapperPeer = GetWrapperPeer();
            wrapperPeer?.AncestorsInvalid = false;
        }
    }

    public object Item
    {
        get => _item is ItemWeakReference iwr ? iwr.Target : _item;
        private set
        {
            if (value != null && !value.GetType().IsValueType &&
                !FrameworkAppContextSwitches.ItemAutomationPeerKeepsItsItemAlive)
                _item = new ItemWeakReference(value);
            else
                _item = value;
        }
    }

    private object RawItem
    {
        get
        {
            if (_item is ItemWeakReference iwr)
            {
                var item = iwr.Target;
                return item ?? DependencyProperty.UnsetValue;
            }

            return _item;
        }
    }

    public ItemsControlAutomationPeer ItemsControlAutomationPeer
    {
        get => GetItemsControlAutomationPeer();
        internal set => _itemsControlAutomationPeer = value;
    }

    void IVirtualizedItemProvider.Realize()
    {
        RealizeCore();
    }

    public override object GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.VirtualizedItem)
        {
            if (VirtualizedItemPatternIdentifiers.Pattern != null)
            {
                if (GetWrapperPeer() == null)
                    return this;
                // ItemsControlAutomationPeer can be null in case of TreeViewItems when parent TreeViewItem is also virtualized
                // If the Item is in Automation Tree we consider it has Realized and need not return VirtualizeItem pattern.
                if (ItemsControlAutomationPeer != null && !IsItemInAutomationTree()) return this;

                if (ItemsControlAutomationPeer == null)
                    return this;
            }

            return null;
        }

        if (patternInterface == PatternInterface.SynchronizedInput)
            if (GetWrapperPeer() is UIElementAutomationPeer peer)
                return peer.GetPattern(patternInterface);

        return null;
    }

    internal UIElement GetWrapper()
    {
        UIElement wrapper = null;
        var itemsControlAutomationPeer = ItemsControlAutomationPeer;
        if (itemsControlAutomationPeer != null)
        {
            var owner = (ItemsControl)itemsControlAutomationPeer.Owner;
            if (owner != null)
            {
                var item = RawItem;
                if (item != DependencyProperty.UnsetValue)
                {
                    if (((IGeneratorHost)owner).IsItemItsOwnContainer(item))
                        wrapper = item as UIElement;
                    else
                        wrapper = owner.ItemContainerGenerator.ContainerFromItem(item) as UIElement;
                }
            }
        }

        return wrapper;
    }

    internal virtual AutomationPeer GetWrapperPeer()
    {
        AutomationPeer wrapperPeer = null;
        var wrapper = GetWrapper();
        if (wrapper != null)
        {
            wrapperPeer = UIElementAutomationPeer.CreatePeerForElement(wrapper);
            if (wrapperPeer == null) //fall back to default peer if there is no specific one
            {
                if (wrapper is FrameworkElement)
                    wrapperPeer = new FrameworkElementAutomationPeer((FrameworkElement)wrapper);
                else
                    wrapperPeer = new UIElementAutomationPeer(wrapper);
            }
        }

        return wrapperPeer;
    }

    internal void ThrowElementNotAvailableException()
    {
        // To avoid the situation on legacy systems which may not have new unmanaged core. this check with old unmanaged core
        // avoids throwing exception and provide older behavior returning default values for items which are virtualized rather than throwing exception.
        if (VirtualizedItemPatternIdentifiers.Pattern != null && this is not GridViewItemAutomationPeer &&
            !IsItemInAutomationTree())
            throw new ElementNotAvailableException(SR.VirtualizedElement);
    }

    private bool IsItemInAutomationTree()
    {
        var parent = GetParent();
        if (Index != -1 && parent != null && parent.Children != null && Index < parent.Children.Count &&
            parent.Children[Index] == this)
            return true;
        return false;
    }


    internal override bool IgnoreUpdatePeer()
    {
        // Ignore UpdatePeer if the we're no longer in the automation tree.
        // There's no need to update such a peer, as it no longer
        // participates in automation.  And UpdatePeer actually throws exceptions
        // in some cases.

        if (!IsItemInAutomationTree()) return true;

        return base.IgnoreUpdatePeer();
    }

    internal override bool IsDataItemAutomationPeer()
    {
        return true;
    }

    internal override void AddToParentProxyWeakRefCache()
    {
        var itemsControlAutomationPeer = ItemsControlAutomationPeer;
        itemsControlAutomationPeer?.AddProxyToWeakRefStorage(ElementProxyWeakReference, this);
    }

    internal override Rect GetVisibleBoundingRectCore()
    {
        var wrapperPeer = GetWrapperPeer();
        if (wrapperPeer != null) return wrapperPeer.GetVisibleBoundingRectCore();
        return GetBoundingRectangle();
    }

    protected override string GetItemTypeCore()
    {
        return string.Empty;
    }

    protected override List<AutomationPeer> GetChildrenCore()
    {
        var wrapperPeer = GetWrapperPeer();
        if (wrapperPeer != null)
        {
            // The children needs to be updated before GetChildren call as ChildrenValid flag would already be true and GetChildren call won't update the children list.
            wrapperPeer.ForceEnsureChildren();
            var children = wrapperPeer.GetChildren();
            return children;
        }

        return null;
    }

    protected override Rect GetBoundingRectangleCore()
    {
        var wrapperPeer = GetWrapperPeer();
        if (wrapperPeer != null) return wrapperPeer.GetBoundingRectangle();

        ThrowElementNotAvailableException();

        return new Rect();
    }

    protected override bool IsOffscreenCore()
    {
        var wrapperPeer = GetWrapperPeer();
        if (wrapperPeer != null)
            return wrapperPeer.IsOffscreen();
        ThrowElementNotAvailableException();

        return true;
    }

    protected override AutomationOrientation GetOrientationCore()
    {
        var wrapperPeer = GetWrapperPeer();
        if (wrapperPeer != null)
            return wrapperPeer.GetOrientation();
        ThrowElementNotAvailableException();

        return AutomationOrientation.None;
    }

    protected override AutomationHeadingLevel GetHeadingLevelCore()
    {
        var wrapperPeer = GetWrapperPeer();
        var headingLevel = AutomationHeadingLevel.None;

        if (wrapperPeer != null)
            headingLevel = wrapperPeer.GetHeadingLevel();
        else
            ThrowElementNotAvailableException();

        return headingLevel;
    }

    protected override int GetPositionInSetCore()
    {
        var wrapperPeer = GetWrapperPeer();
        if (wrapperPeer != null)
        {
            var position = wrapperPeer.GetPositionInSet();

            if (position == AutomationProperties.AutomationPositionInSetDefault)
            {
                var parentItemsControl = (ItemsControl)ItemsControlAutomationPeer.Owner;
                position = GetPositionInSetFromItemsControl(parentItemsControl, Item);
            }

            return position;
        }

        ThrowElementNotAvailableException();

        return AutomationProperties.AutomationPositionInSetDefault;
    }

    protected override int GetSizeOfSetCore()
    {
        var wrapperPeer = GetWrapperPeer();
        if (wrapperPeer != null)
        {
            var size = wrapperPeer.GetSizeOfSet();

            if (size == AutomationProperties.AutomationSizeOfSetDefault)
            {
                var parentItemsControl = (ItemsControl)ItemsControlAutomationPeer.Owner;
                size = GetSizeOfSetFromItemsControl(parentItemsControl, Item);
            }

            return size;
        }

        ThrowElementNotAvailableException();

        return AutomationProperties.AutomationSizeOfSetDefault;
    }

    internal static int GetPositionInSetFromItemsControl(ItemsControl itemsControl, object item)
    {
        var position = AutomationProperties.AutomationPositionInSetDefault;
        var itemCollection = itemsControl.Items;
        position = itemCollection.IndexOf(item);

        if (itemsControl.IsGrouping)
            position = FindPositionInGroup(itemCollection.Groups, position, out var sizeOfGroup);

        return position + 1;
    }

    internal static int GetSizeOfSetFromItemsControl(ItemsControl itemsControl, object item)
    {
        var size = AutomationProperties.AutomationSizeOfSetDefault;
        var itemCollection = itemsControl.Items;

        if (itemsControl.IsGrouping)
        {
            var position = itemCollection.IndexOf(item);
            FindPositionInGroup(itemCollection.Groups, position, out size);
        }
        else
        {
            size = itemCollection.Count;
        }

        return size;
    }

    private static int FindPositionInGroup(ReadOnlyObservableCollection<object> collection, int position,
        out int sizeOfGroup)
    {
        CollectionViewGroupInternal currentGroup = null;
        ReadOnlyObservableCollection<object> newCollection = null;
        sizeOfGroup = AutomationProperties.AutomationSizeOfSetDefault;
        do
        {
            newCollection = null;
            foreach (CollectionViewGroupInternal group in collection)
            {
                if (position < group.ItemCount)
                {
                    currentGroup = group;
                    if (currentGroup.IsBottomLevel)
                    {
                        newCollection = null;
                        sizeOfGroup = group.ItemCount;
                    }
                    else
                    {
                        newCollection = currentGroup.Items;
                    }

                    break;
                }

                position -= group.ItemCount;
            }
        } while ((collection = newCollection) != null);

        return position;
    }

    protected override string GetItemStatusCore()
    {
        var wrapperPeer = GetWrapperPeer();
        if (wrapperPeer != null)
            return wrapperPeer.GetItemStatus();
        ThrowElementNotAvailableException();

        return string.Empty;
    }


    protected override bool IsRequiredForFormCore()
    {
        var wrapperPeer = GetWrapperPeer();
        if (wrapperPeer != null)
            return wrapperPeer.IsRequiredForForm();
        ThrowElementNotAvailableException();

        return false;
    }

    protected override bool IsKeyboardFocusableCore()
    {
        var wrapperPeer = GetWrapperPeer();
        if (wrapperPeer != null)
            return wrapperPeer.IsKeyboardFocusable();
        ThrowElementNotAvailableException();

        return false;
    }

    protected override bool HasKeyboardFocusCore()
    {
        var wrapperPeer = GetWrapperPeer();
        if (wrapperPeer != null)
            return wrapperPeer.HasKeyboardFocus();
        ThrowElementNotAvailableException();

        return false;
    }

    protected override bool IsEnabledCore()
    {
        var wrapperPeer = GetWrapperPeer();
        if (wrapperPeer != null)
            return wrapperPeer.IsEnabled();
        ThrowElementNotAvailableException();

        return false;
    }

    protected override bool IsDialogCore()
    {
        var wrapperPeer = GetWrapperPeer();
        if (wrapperPeer != null)
            return wrapperPeer.IsDialog();
        ThrowElementNotAvailableException();

        return false;
    }

    protected override bool IsPasswordCore()
    {
        var wrapperPeer = GetWrapperPeer();
        if (wrapperPeer != null)
            return wrapperPeer.IsPassword();
        ThrowElementNotAvailableException();

        return false;
    }

    protected override string GetAutomationIdCore()
    {
        var wrapperPeer = GetWrapperPeer();
        string id = null;
        object item;

        if (wrapperPeer != null)
        {
            id = wrapperPeer.GetAutomationId();
        }
        else if ((item = Item) != null)
        {
            using var recyclableWrapper = ItemsControlAutomationPeer.GetRecyclableWrapperPeer(item);
            id = recyclableWrapper.Peer.GetAutomationId();
        }

        return id;
    }

    protected override string GetNameCore()
    {
        var wrapperPeer = GetWrapperPeer();
        string name = null;
        var item = Item;

        if (wrapperPeer != null)
        {
            name = wrapperPeer.GetName();
        }
        // see https://github.com/dotnet/wpf/issues/122
        else if (item != null && ItemsControlAutomationPeer is { } itemsControlAutomationPeer)
        {
            using var recyclableWrapper = itemsControlAutomationPeer.GetRecyclableWrapperPeer(item);
            name = recyclableWrapper.Peer.GetName();
        }

        if (string.IsNullOrEmpty(name) && item != null)
        {
            // For FE we can't use ToString as that provides extraneous information than just the plain text
            if (item is FrameworkElement fe)
                name = fe.GetPlainText();

            if (string.IsNullOrEmpty(name))
                name = item.ToString();
        }

        return name;
    }

    protected override bool IsContentElementCore()
    {
        var wrapperPeer = GetWrapperPeer();
        if (wrapperPeer != null)
            return wrapperPeer.IsContentElement();

        return true;
    }

    protected override bool IsControlElementCore()
    {
        var wrapperPeer = GetWrapperPeer();
        if (wrapperPeer != null)
            return wrapperPeer.IsControlElement();

        return true;
    }

    protected override AutomationPeer GetLabeledByCore()
    {
        var wrapperPeer = GetWrapperPeer();
        if (wrapperPeer != null)
            return wrapperPeer.GetLabeledBy();
        ThrowElementNotAvailableException();

        return null;
    }

    protected override AutomationLiveSetting GetLiveSettingCore()
    {
        var wrapperPeer = GetWrapperPeer();
        if (wrapperPeer != null)
            return wrapperPeer.GetLiveSetting();
        ThrowElementNotAvailableException();

        return AutomationLiveSetting.Off;
    }

    protected override string GetHelpTextCore()
    {
        var wrapperPeer = GetWrapperPeer();
        if (wrapperPeer != null)
            return wrapperPeer.GetHelpText();
        ThrowElementNotAvailableException();

        return string.Empty;
    }

    protected override string GetAcceleratorKeyCore()
    {
        var wrapperPeer = GetWrapperPeer();
        if (wrapperPeer != null)
            return wrapperPeer.GetAcceleratorKey();
        ThrowElementNotAvailableException();

        return string.Empty;
    }

    protected override string GetAccessKeyCore()
    {
        var wrapperPeer = GetWrapperPeer();
        if (wrapperPeer != null)
            return wrapperPeer.GetAccessKey();
        ThrowElementNotAvailableException();

        return string.Empty;
    }

    protected override Point GetClickablePointCore()
    {
        var wrapperPeer = GetWrapperPeer();
        if (wrapperPeer != null)
            return wrapperPeer.GetClickablePoint();
        ThrowElementNotAvailableException();

        return new Point(double.NaN, double.NaN);
    }

    protected override void SetFocusCore()
    {
        var wrapperPeer = GetWrapperPeer();
        if (wrapperPeer != null)
            wrapperPeer.SetFocus();
        else
            ThrowElementNotAvailableException();
    }

    internal virtual ItemsControlAutomationPeer GetItemsControlAutomationPeer()
    {
        return _itemsControlAutomationPeer;
    }

    // Rebuilding the "item" children of an ItemsControlAP or GroupItemAP re-uses
    // ItemAutomationPeers for items that already had peers.  Usually this happens
    // when the items are the same (the same object), but it can also happen
    // when the items are different objects but are equal in the Object.Equals sense.
    // In the latter case, we need to update the weak reference to point to
    // the new item, as the old item has a different lifetime. 
    internal void ReuseForItem(object item)
    {
        Debug.Assert(Equals(item, Item), "ItemPeer reuse for an unequal item is not supported");
        if (_item is ItemWeakReference iwr)
        {
            if (!ReferenceEquals(item, iwr.Target)) iwr.Target = item;
        }
        else
        {
            _item = item;
        }
    }

    internal virtual void RealizeCore()
    {
        var itemsControlAutomationPeer = ItemsControlAutomationPeer;
        if (itemsControlAutomationPeer != null)
            if (itemsControlAutomationPeer.Owner is ItemsControl parent)
            {
                if (parent.ItemContainerGenerator.Status == GeneratorStatus.ContainersGenerated)
                {
                    if (AccessibilitySwitches.UseNetFx472CompatibleAccessibilityFeatures)
                        // Please note that this action must happen before the OnBringItemIntoView call because
                        // that is a call that synchronously flushes out layout and we want these realized peers
                        // cached before the UpdateSubtree kicks in OnLayoutUpdated.
                        if (VirtualizingPanel.GetIsVirtualizingWhenGrouping(parent))
                            itemsControlAutomationPeer.RecentlyRealizedPeers.Add(this);

                    parent.OnBringItemIntoView(Item);
                }
                else
                {
                    // The items aren't generated, try at a later time
                    Dispatcher.BeginInvoke(DispatcherPriority.Loaded,
                        (DispatcherOperationCallback)delegate(object arg)
                        {
                            if (AccessibilitySwitches.UseNetFx472CompatibleAccessibilityFeatures)
                                // Please note that this action must happen before the OnBringItemIntoView call because
                                // that is a call that synchronously flushes out layout and we want these realized peers
                                // cached before the UpdateSubtree kicks in OnLayoutUpdated.
                                if (VirtualizingPanel.GetIsVirtualizingWhenGrouping(parent))
                                    itemsControlAutomationPeer.RecentlyRealizedPeers.Add(this);

                            parent.OnBringItemIntoView(arg);

                            return null;
                        }, Item);
                }
            }
    }

    // a weak reference that is distinguishable from System.WeakReference
    private class ItemWeakReference : WeakReference
    {
        public ItemWeakReference(object o)
            : base(o)
        {
        }
    }
}