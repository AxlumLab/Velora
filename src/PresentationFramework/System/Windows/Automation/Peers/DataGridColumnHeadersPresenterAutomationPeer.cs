// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace System.Windows.Automation.Peers;

public sealed class DataGridColumnHeadersPresenterAutomationPeer : ItemsControlAutomationPeer, IItemContainerProvider
{
    public DataGridColumnHeadersPresenterAutomationPeer(DataGridColumnHeadersPresenter owner)
        : base(owner)
    {
    }


    private DataGrid OwningDataGrid => ((DataGridColumnHeadersPresenter)Owner).ParentDataGrid;

    IRawElementProviderSimple IItemContainerProvider.FindItemByProperty(IRawElementProviderSimple startAfter,
        int propertyId, object value)
    {
        ResetChildrenCache();
        // Checks if propertyId is valid else throws ArgumentException to notify it as invalid argument is being passed
        if (propertyId != 0)
            if (!IsPropertySupportedByControlForFindItem(propertyId))
                throw new ArgumentException(SR.PropertyNotSupported);

        var owner = (ItemsControl)Owner;

        IList items = null;
        if (owner != null)
            items = OwningDataGrid.Columns;

        if (items != null && items.Count > 0)
        {
            DataGridColumnHeaderItemAutomationPeer startAfterItem = null;
            if (startAfter != null)
            {
                // get the peer corresponding to this provider
                startAfterItem = PeerFromProvider(startAfter) as DataGridColumnHeaderItemAutomationPeer;
                if (startAfterItem == null)
                    return null;
            }

            // startIndex refers to the index of the item just after startAfterItem
            var startIndex = 0;
            if (startAfterItem != null)
            {
                if (startAfterItem.Item == null) throw new InvalidOperationException(SR.InavalidStartItem);

                // To find the index of the column items collection which occurs
                // immidiately after startAfterItem.Item
                startIndex = items.IndexOf(startAfterItem.Column) + 1;
                if (startIndex == 0 || startIndex == items.Count)
                    return null;
            }

            if (propertyId == 0)
                for (var i = startIndex; i < items.Count; i++)
                {
                    // This is to handle the case of when dataItems are just plain strings and have duplicates,
                    // only the first occurence of duplicate Items will be returned. It has also been used couple more times below.
                    if (items.IndexOf(items[i]) != i)
                        continue;
                    return ProviderFromPeer(FindOrCreateItemAutomationPeer(items[i]));
                }

            ItemAutomationPeer currentItemPeer;
            object currentValue = null;
            for (var i = startIndex; i < items.Count; i++)
            {
                currentItemPeer = FindOrCreateItemAutomationPeer(items[i]);
                if (currentItemPeer == null)
                    continue;
                try
                {
                    currentValue = GetSupportedPropertyValue(currentItemPeer, propertyId);
                }
                catch (Exception ex)
                {
                    if (ex is ElementNotAvailableException)
                        continue;
                }

                if (value == null || currentValue == null)
                {
                    // Accept null as value corresponding to the property if it finds an item with null as the value of corresponding property else ignore.
                    if (currentValue == null && value == null && items.IndexOf(items[i]) == i)
                        return ProviderFromPeer(currentItemPeer);
                    continue;
                }

                // Match is found within the specified criterion of search
                if (value.Equals(currentValue) && items.IndexOf(items[i]) == i)
                    return ProviderFromPeer(currentItemPeer);
            }
        }

        return null;
    }


    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Header;
    }

    protected override string GetClassNameCore()
    {
        return Owner.GetType().Name;
    }

    protected override List<AutomationPeer> GetChildrenCore()
    {
        List<AutomationPeer> children = null;
        var oldChildren = ItemPeers; //cache the old ones for possible reuse
        ItemPeers = new ItemPeersStorage<ItemAutomationPeer>();
        var owner = (ItemsControl)Owner;

        if (OwningDataGrid?.Columns.Count > 0)
        {
            IList childItems = null;
            var itemHost = owner.ItemsHost;

            // To avoid the situation on legacy systems which may not have new unmanaged core. this check with old unmanaged core
            // ensures the older behavior as ItemContainer pattern won't be available.
            if (IsVirtualized)
            {
                if (itemHost == null)
                    return null;

                childItems = itemHost.Children;
            }
            else
            {
                childItems = OwningDataGrid.Columns;
            }

            children = new List<AutomationPeer>(childItems.Count);

            foreach (var item in childItems)
            {
                DataGridColumn dataItem;
                if (item is DataGridColumnHeader)
                    dataItem = ((DataGridColumnHeader)item).Column;
                else
                    dataItem = item as DataGridColumn;

                // try to reuse old peer if it exists either in Current AT or in WeakRefStorage of Peers being sent to Client
                var peer = oldChildren[dataItem];
                if (peer == null)
                {
                    peer = GetPeerFromWeakRefStorage(dataItem);

                    // As cached peer is getting used it must be invalidated.
                    if (peer != null)
                    {
                        peer.AncestorsInvalid = false;
                        peer.ChildrenValid = false;
                    }
                }

                // If the peer is null or dataItem.Header has changed, create a new peer.
                var dataItemHeader = dataItem?.Header;
                if (peer == null ||
                    !ItemsControl.EqualsEx(peer.Item, dataItemHeader))
                    peer = CreateItemAutomationPeer(dataItem);

                // perform hookup so the events sourced from wrapper peer are fired as if from the data item
                if (peer != null)
                {
                    var wrapperPeer = peer.GetWrapperPeer();
                    wrapperPeer?.EventsSource = peer;
                }

                // protection from indistinguishable items - for example, 2 strings with same value
                // this scenario does not work in ItemsControl however is not checked for.
                if (peer != null && ItemPeers[dataItem] == null)
                {
                    children.Add(peer);
                    ItemPeers[dataItem] = peer;
                }
            }

            return children;
        }

        return null;
    }


    // AutomationControlType.Header must return IsContentElement false.
    // See http://msdn.microsoft.com/en-us/library/ms753110.aspx
    protected override bool IsContentElementCore()
    {
        return false;
    }

    protected override ItemAutomationPeer CreateItemAutomationPeer(object column)
    {
        var dataGridColumn = column as DataGridColumn;
        if (column != null)
            // Pass in the column and the Header in so that ItemsContainerGenerator will give a container
            // when ItemAutomationPeer.GetWrapper is called.
            return new DataGridColumnHeaderItemAutomationPeer(dataGridColumn.Header, dataGridColumn, this);
        return null;
    }
}