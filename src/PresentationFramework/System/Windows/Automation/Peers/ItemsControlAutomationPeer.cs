// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using MS.Internal;
using MS.Internal.Automation;
using MS.Internal.Controls;
using MS.Internal.Hashing.PresentationFramework;

// HashHelper

namespace System.Windows.Automation.Peers;

public abstract class ItemsControlAutomationPeer : FrameworkElementAutomationPeer, IItemContainerProvider
{
    private List<ItemAutomationPeer>
        _recentlyRealizedPeers; // *** DEAD CODE   Only use is from dead code when UseNetFx472CompatibleAccessibilityFeatures==true ***

    private RecyclableWrapper _recyclableWrapperCache;
    private ItemPeersStorage<ItemAutomationPeer> _reusablePeers;

    protected ItemsControlAutomationPeer(ItemsControl owner) : base(owner)
    {
    }

    protected virtual bool IsVirtualized => ItemContainerPatternIdentifiers.Pattern != null;

    // Derived classes should be able to access peers cache
    internal ItemPeersStorage<ItemAutomationPeer> ItemPeers { get; set; } = new();

    internal ItemPeersStorage<WeakReference> WeakRefElementProxyStorage { get; set; } = new();

    // *** DEAD CODE   Only call is from dead code when UseNetFx472CompatibleAccessibilityFeatures==true ***
    internal List<ItemAutomationPeer> RecentlyRealizedPeers
    {
        get
        {
            _recentlyRealizedPeers ??= new List<ItemAutomationPeer>();

            return _recentlyRealizedPeers;
        }
    }

    IRawElementProviderSimple IItemContainerProvider.FindItemByProperty(IRawElementProviderSimple startAfter,
        int propertyId, object value)
    {
        ResetChildrenCache();
        // Checks if propertyId is valid else throws ArgumentException to notify it as invalid argument is being passed
        if (propertyId != 0)
            if (!IsPropertySupportedByControlForFindItem(propertyId))
                throw new ArgumentException(SR.PropertyNotSupported);

        var owner = (ItemsControl)Owner;

        ItemCollection items = null;
        if (owner != null)
            items = owner.Items;

        if (items != null && items.Count > 0)
        {
            ItemAutomationPeer startAfterItem = null;
            if (startAfter != null)
            {
                // get the peer corresponding to this provider
                startAfterItem = PeerFromProvider(startAfter) as ItemAutomationPeer;
                if (startAfterItem == null)
                    return null;
            }

            // startIndex refers to the index of the item just after startAfterItem
            var startIndex = 0;
            if (startAfterItem != null)
            {
                if (startAfterItem.Item == null) throw new InvalidOperationException(SR.InavalidStartItem);

                // To find the index of the item in items collection which occurs
                // immidiately after startAfterItem.Item
                startIndex = items.IndexOf(startAfterItem.Item) + 1;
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

    public override object GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.Scroll)
        {
            var owner = (ItemsControl)Owner;
            if (owner.ScrollHost != null)
            {
                var scrollPeer = CreatePeerForElement(owner.ScrollHost);
                if (scrollPeer is not null and IScrollProvider)
                {
                    scrollPeer.EventsSource = this;
                    return (IScrollProvider)scrollPeer;
                }
            }
        }
        else if (patternInterface == PatternInterface.ItemContainer)
        {
            if (Owner as ItemsControl != null)
                return this;
            return null;
        }

        return base.GetPattern(patternInterface);
    }


    protected override List<AutomationPeer> GetChildrenCore()
    {
        List<AutomationPeer> children = null;
        var oldChildren = ItemPeers; //cache the old ones for possible reuse
        ItemPeers = new ItemPeersStorage<ItemAutomationPeer>();
        var owner = (ItemsControl)Owner;
        var items = owner.Items;
        var itemHost = owner.ItemsHost;
        IList childItems = null;
        var useNetFx472CompatibleAccessibilityFeatures =
            AccessibilitySwitches.UseNetFx472CompatibleAccessibilityFeatures;

        if (owner.IsGrouping)
        {
            if (itemHost == null)
                return null;

            if (!useNetFx472CompatibleAccessibilityFeatures) _reusablePeers = oldChildren;

            childItems = itemHost.Children;
            children = new List<AutomationPeer>(childItems.Count);

            foreach (UIElement child in childItems)
                if (child.CreateAutomationPeer() is UIElementAutomationPeer peer)
                {
                    children.Add(peer);

                    if (useNetFx472CompatibleAccessibilityFeatures)
                    {
                        //
                        // The AncestorsInvalid check is meant so that we do this call to invalidate the
                        // GroupItemPeers containing the realized item peers only when we arrive here from an
                        // UpdateSubtree call because that call does not otherwise descend into parts of the tree
                        // that have their children invalid as an optimization.
                        //
                        if (_recentlyRealizedPeers != null && _recentlyRealizedPeers.Count > 0 && AncestorsInvalid)
                        {
                            var groupItemPeer = peer as GroupItemAutomationPeer;
                            groupItemPeer?.InvalidateGroupItemPeersContainingRecentlyRealizedPeers(
                                _recentlyRealizedPeers);
                        }
                    }
                    else
                    {
                        //
                        // The AncestorsInvalid check is meant so that we do this call to invalidate the
                        // GroupItemPeers only when we arrive here from an
                        // UpdateSubtree call because that call does not otherwise descend into parts of the tree
                        // that have their children invalid as an optimization.
                        //
                        if (AncestorsInvalid)
                            if (peer is GroupItemAutomationPeer groupItemPeer)
                            {
                                // invalidate all GroupItemAP children, so
                                // that the top-level ItemsControlAP's
                                // ItemPeers collection is repopulated.
                                groupItemPeer.AncestorsInvalid = true;
                                groupItemPeer.ChildrenValid = true;
                            }
                    }
                }

            return children;
        }

        if (items.Count > 0)
        {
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
                childItems = items;
            }

            children = new List<AutomationPeer>(childItems.Count);

            foreach (var item in childItems)
            {
                object dataItem;
                if (IsVirtualized)
                {
                    // 'item' is a container - get the corresponding data item
                    dataItem = item is DependencyObject d ? owner.ItemContainerGenerator.ItemFromContainer(d) : null;

                    // ItemFromContainer can return {UnsetValue} if we're in a re-entrant
                    // call while the generator is in the midst of unhooking the container.
                    // Ignore such children. 
                    if (dataItem == DependencyProperty.UnsetValue) continue;
                }
                else
                {
                    // 'item' is a data item
                    dataItem = item;
                }

                // try to reuse old peer if it exists either in Current AT or in WeakRefStorage of Peers being sent to Client
                var peer = oldChildren[dataItem];
                peer = ReusePeerForItem(peer, dataItem);

                peer ??= CreateItemAutomationPeer(dataItem);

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

    internal ItemAutomationPeer ReusePeerForItem(ItemAutomationPeer peer, object item)
    {
        if (peer == null)
        {
            peer = GetPeerFromWeakRefStorage(item);
            if (peer != null)
            {
                // As cached peer is getting used it must be invalidated.
                peer.AncestorsInvalid = false;
                peer.ChildrenValid = false;
            }
        }

        peer?.ReuseForItem(item);

        return peer;
    }


    internal void AddProxyToWeakRefStorage(WeakReference wr, ItemAutomationPeer itemPeer)
    {
        var owner = Owner as ItemsControl;
        var items = owner.Items;
        if (items != null)
            if (GetPeerFromWeakRefStorage(itemPeer.Item) == null)
                WeakRefElementProxyStorage[itemPeer.Item] = wr;
    }

    internal virtual bool IsPropertySupportedByControlForFindItem(int id)
    {
        return IsPropertySupportedByControlForFindItemInternal(id);
    }

    internal static bool IsPropertySupportedByControlForFindItemInternal(int id)
    {
        if (AutomationElementIdentifiers.NameProperty.Id == id)
            return true;
        if (AutomationElementIdentifiers.AutomationIdProperty.Id == id)
            return true;
        if (AutomationElementIdentifiers.ControlTypeProperty.Id == id)
            return true;
        return false;
    }

    internal virtual object GetSupportedPropertyValue(ItemAutomationPeer itemPeer, int propertyId)
    {
        return GetSupportedPropertyValueInternal(itemPeer, propertyId);
    }

    internal static object GetSupportedPropertyValueInternal(AutomationPeer itemPeer, int propertyId)
    {
        return itemPeer.GetPropertyValue(propertyId);
    }

    protected internal virtual ItemAutomationPeer FindOrCreateItemAutomationPeer(object item)
    {
        var peer = ItemPeers[item];
        peer ??= GetPeerFromWeakRefStorage(item);

        if (peer == null)
        {
            peer = CreateItemAutomationPeer(item);

            peer?.TrySetParentInfo(this);
        }

        if (peer != null)
        {
            //perform hookup so the events sourced from wrapper peer are fired as if from the data item
            var wrapperPeer = peer.GetWrapperPeer();
            wrapperPeer?.EventsSource = peer;
        }

        return peer;
    }

    // Called by GroupItemAutomationPeer
    internal ItemAutomationPeer CreateItemAutomationPeerInternal(object item)
    {
        return CreateItemAutomationPeer(item);
    }

    protected abstract ItemAutomationPeer CreateItemAutomationPeer(object item);

    internal RecyclableWrapper GetRecyclableWrapperPeer(object item)
    {
        var itemsControl = (ItemsControl)Owner;

        if (_recyclableWrapperCache == null)
            _recyclableWrapperCache = new RecyclableWrapper(itemsControl, item);
        else
            _recyclableWrapperCache.LinkItem(item);

        return _recyclableWrapperCache;
    }

    // UpdateChildrenIntenal is called with ItemsInvalidateLimit to ensure we don’t fire unnecessary structure change events when items are just scrolled in/out of view in case of
    // virtualized controls.
    internal override IDisposable UpdateChildren()
    {
        UpdateChildrenInternal(AutomationInteropProvider.ItemsInvalidateLimit);
        WeakRefElementProxyStorage.PurgeWeakRefCollection();
        return AccessibilitySwitches.UseNetFx472CompatibleAccessibilityFeatures
            ? null
            : new UpdateChildrenHelper(this);
    }

    // Provides Peer if exist in Weak Reference Storage
    internal ItemAutomationPeer GetPeerFromWeakRefStorage(object item)
    {
        ItemAutomationPeer returnPeer = null;
        var weakRefEP = WeakRefElementProxyStorage[item];
        if (weakRefEP != null)
        {
            if (weakRefEP.Target is ElementProxy provider)
            {
                returnPeer = PeerFromProvider(provider) as ItemAutomationPeer;
                if (returnPeer == null)
                    WeakRefElementProxyStorage.Remove(item);
            }
            else
            {
                WeakRefElementProxyStorage.Remove(item);
            }
        }

        return returnPeer;
    }

    //
    internal AutomationPeer GetExistingPeerByItem(object item, bool checkInWeakRefStorage)
    {
        AutomationPeer returnPeer = null;
        if (checkInWeakRefStorage) returnPeer = GetPeerFromWeakRefStorage(item);
        returnPeer ??= ItemPeers[item];

        return returnPeer;
    }

    internal ItemAutomationPeer ReusablePeerFor(object item)
    {
        if (_reusablePeers != null) return _reusablePeers[item];

        return ItemPeers[item];
    }

    private void ClearReusablePeers(ItemPeersStorage<ItemAutomationPeer> oldChildren)
    {
        if (_reusablePeers == oldChildren) _reusablePeers = null;
    }

    // In a grouped ItemsControl, the item peers are held by the ItemsControlAP.
    // Yet during UpdateSubtree the peers should be available for re-use by
    // the GroupItemAPs at the leaf level.  Otherwise, the cost of creating new
    // peers and raising events is a huge perf hit 
    // To achieve this, the ItemsControlAP retains its old children during the
    // recursive UpdateSubtree work, in its "ReusablePeers" store.  When UpdateSubtree
    // is done, it calls Dispose on this helper to release the temporary store.
    private class UpdateChildrenHelper : IDisposable
    {
        private readonly ItemPeersStorage<ItemAutomationPeer> _oldChildren;

        private ItemsControlAutomationPeer _peer;

        internal UpdateChildrenHelper(ItemsControlAutomationPeer peer)
        {
            _peer = peer;
            _oldChildren = peer.ItemPeers;
        }

        void IDisposable.Dispose()
        {
            _peer?.ClearReusablePeers(_oldChildren);
            _peer = null;
        }
    }
}

internal class ItemPeersStorage<T> where T : class
{
    private WeakDictionary<object, T> _hashtable;
    private List<KeyValuePair<object, T>> _list;
    private bool _usesHashCode;

    public T this[object item]
    {
        get
        {
            if (Count == 0 || item == null)
                return default;

            if (_usesHashCode)
            {
                if (_hashtable == null || !_hashtable.ContainsKey(item))
                    return default;

                return _hashtable[item];
            }

            if (_list == null)
                return default;

            for (var i = 0; i < _list.Count; i++)
            {
                var pair = _list[i];
                if (Equals(item, pair.Key))
                    return pair.Value;
            }

            return default;
        }
        set
        {
            // Does not cache null items
            if (item == null)
                return;

            // When we add the first item we need to determine whether to use hashtable or list
            if (Count == 0) _usesHashCode = item != null && HashHelper.HasReliableHashCode(item);

            if (_usesHashCode)
            {
                _hashtable ??= new WeakDictionary<object, T>();

                if (!_hashtable.ContainsKey(item) && value is not null)
                    _hashtable[item] = value;
                else
                    Debug.Fail("it must not add already present Item");
            }
            else
            {
                _list ??= new List<KeyValuePair<object, T>>();
                if (value is not null)
                    _list.Add(new KeyValuePair<object, T>(item, value));
            }

            Count++;
        }
    }

    public int Count { get; private set; }

    public void Clear()
    {
        _usesHashCode = false;
        Count = 0;

        _hashtable?.Clear();

        _list?.Clear();
    }

    public void Remove(object item)
    {
        if (_usesHashCode)
        {
            if (item != null && _hashtable.ContainsKey(item))
            {
                _hashtable.Remove(item);
                if (!_hashtable.ContainsKey(item))
                    Count--;
            }
        }
        else
        {
            if (_list != null)
            {
                var i = 0;
                for (i = 0; i < _list.Count; i++)
                {
                    var pair = _list[i];
                    if (Equals(item, pair.Key))
                        break;
                }

                if (i < _list.Count)
                {
                    _list.RemoveAt(i);
                    Count--;
                }
            }
        }
    }

    // To purge the collection corresponding to WeakReference for dead references
    // write a generic Iterator and move the purging code to ItemsControlAutomationPeer using the Iterator of this collection class
    public void PurgeWeakRefCollection()
    {
        if (!typeof(T).IsAssignableFrom(typeof(WeakReference)))
            return;
        List<object> cleanUpItemsCollection = new();

        if (_usesHashCode)
        {
            if (_hashtable == null)
                return;
            foreach (var dictionaryEntry in _hashtable)
            {
                if (dictionaryEntry.Value is not WeakReference weakRef)
                {
                    cleanUpItemsCollection.Add(dictionaryEntry.Key);
                    continue;
                }

                if (weakRef.Target is not ElementProxy proxy)
                {
                    cleanUpItemsCollection.Add(dictionaryEntry.Key);
                    continue;
                }

                if (proxy.Peer is not ItemAutomationPeer peer)
                    cleanUpItemsCollection.Add(dictionaryEntry.Key);
            }
        }

        else
        {
            if (_list == null)
                return;
            foreach (var keyValuePair in _list)
            {
                if (keyValuePair.Value is not WeakReference weakRef)
                {
                    cleanUpItemsCollection.Add(keyValuePair.Key);
                    continue;
                }

                if (weakRef.Target is not ElementProxy proxy)
                {
                    cleanUpItemsCollection.Add(keyValuePair.Key);
                    continue;
                }

                if (proxy.Peer is not ItemAutomationPeer peer)
                    cleanUpItemsCollection.Add(keyValuePair.Key);
            }
        }

        foreach (var item in cleanUpItemsCollection) Remove(item);
    }
}

internal class RecyclableWrapper : IDisposable
{
    private readonly DependencyObject _container;

    private readonly ItemsControl _itemsControl;
    private object _item;

    public RecyclableWrapper(ItemsControl itemsControl, object item)
    {
        _itemsControl = itemsControl;
        _container = ((IGeneratorHost)itemsControl).GetContainerForItem(item);

        LinkItem(item);
    }

    public AutomationPeer Peer => UIElementAutomationPeer.CreatePeerForElement((UIElement)_container);

    void IDisposable.Dispose()
    {
        UnlinkItem();
    }

    public void LinkItem(object item)
    {
        _item = item;

        ItemContainerGenerator.LinkContainerToItem(_container, _item);
        ((IItemContainerGenerator)_itemsControl.ItemContainerGenerator).PrepareItemContainer(_container);
    }

    private void UnlinkItem()
    {
        if (_item != null)
        {
            ItemContainerGenerator.UnlinkContainerFromItem(_container, _item, _itemsControl);
            _item = null;
        }
    }
}