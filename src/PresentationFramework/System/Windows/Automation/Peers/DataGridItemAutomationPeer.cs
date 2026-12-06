// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.ComponentModel;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Data;
using MS.Internal.Automation;

namespace System.Windows.Automation.Peers;

public sealed class DataGridItemAutomationPeer : ItemAutomationPeer,
    IInvokeProvider, IScrollItemProvider, ISelectionItemProvider, ISelectionProvider, IItemContainerProvider
{
    private readonly AutomationPeer _dataGridAutomationPeer;

    public DataGridItemAutomationPeer(object item, DataGridAutomationPeer dataGridPeer) : base(item, dataGridPeer)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(dataGridPeer);

        _dataGridAutomationPeer = dataGridPeer;
    }


    private bool IsRowSelectionUnit =>
        OwningDataGrid != null &&
        (OwningDataGrid.SelectionUnit == DataGridSelectionUnit.FullRow ||
         OwningDataGrid.SelectionUnit == DataGridSelectionUnit.CellOrRowHeader);

    private bool IsNewItemPlaceholder
    {
        get
        {
            var item = Item;
            return item == CollectionView.NewItemPlaceholder || item == DataGrid.NewItemPlaceholder;
        }
    }

    internal AutomationPeer RowHeaderAutomationPeer
    {
        get
        {
            var owningRowPeer = GetWrapperPeer() as DataGridRowAutomationPeer;
            return owningRowPeer?.RowHeaderAutomationPeer;
        }
    }

    private DataGrid OwningDataGrid
    {
        get
        {
            var gridPeer = _dataGridAutomationPeer as DataGridAutomationPeer;
            return (DataGrid)gridPeer.Owner;
        }
    }

    private ItemPeersStorage<DataGridCellItemAutomationPeer> CellItemPeers { get; set; } = new();

    private ItemPeersStorage<WeakReference> WeakRefElementProxyStorage { get; } = new();


    // Invoking DataGrid item should commit the item if it is in edit mode
    // or BeginEdit if item is not in edit mode
    void IInvokeProvider.Invoke()
    {
        EnsureEnabled();
        var item = Item;

        var wrapperPeer = GetWrapperPeer();
        if (wrapperPeer == null) OwningDataGrid.ScrollIntoView(item);

        var success = false;
        var owningRow = GetWrapper();
        if (owningRow != null)
        {
            var iecv = (IEditableCollectionView)OwningDataGrid.Items;
            if (iecv.CurrentEditItem == item)
            {
                success = OwningDataGrid.CommitEdit();
            }
            else
            {
                if (OwningDataGrid.Columns.Count > 0)
                {
                    var cell = OwningDataGrid.TryFindCell(item, OwningDataGrid.Columns[0]);
                    if (cell != null)
                    {
                        OwningDataGrid.UnselectAll();
                        cell.Focus();
                        success = OwningDataGrid.BeginEdit();
                    }
                }
            }
        }

        // Invoke on a NewItemPlaceholder row creates a new item.
        // BeginEdit on a NewItemPlaceholder row returns false.
        if (!success && !IsNewItemPlaceholder) throw new InvalidOperationException(SR.DataGrid_AutomationInvokeFailed);
    }


    IRawElementProviderSimple IItemContainerProvider.FindItemByProperty(IRawElementProviderSimple startAfter,
        int propertyId, object value)
    {
        ResetChildrenCache();
        // Checks if propertyId is valid else throws ArgumentException to notify it as invalid argument is being passed
        if (propertyId != 0)
            if (!SelectorAutomationPeer.IsPropertySupportedByControlForFindItemInternal(propertyId))
                throw new ArgumentException(SR.PropertyNotSupported);


        IList<DataGridColumn> columns = OwningDataGrid.Columns;

        if (columns != null && columns.Count > 0)
        {
            DataGridCellItemAutomationPeer startAfterItem = null;
            if (startAfter != null)
                // get the peer corresponding to this provider
                startAfterItem = PeerFromProvider(startAfter) as DataGridCellItemAutomationPeer;

            // startIndex refers to the index of the item just after startAfterItem
            var startIndex = 0;
            if (startAfterItem != null)
            {
                if (startAfterItem.Column == null) throw new InvalidOperationException(SR.InavalidStartItem);

                // To find the index of the item in items collection which occurs
                // immidiately after startAfterItem.Item
                startIndex = columns.IndexOf(startAfterItem.Column) + 1;
                if (startIndex == 0 || startIndex == columns.Count)
                    return null;
            }

            if (propertyId == 0 && startIndex < columns.Count)
                return ProviderFromPeer(GetOrCreateCellItemPeer(columns[startIndex]));

            DataGridCellItemAutomationPeer currentItemPeer;
            object currentValue = null;
            for (var i = startIndex; i < columns.Count; i++)
            {
                currentItemPeer = GetOrCreateCellItemPeer(columns[i]);
                if (currentItemPeer == null)
                    continue;
                try
                {
                    currentValue =
                        SelectorAutomationPeer.GetSupportedPropertyValueInternal(currentItemPeer, propertyId);
                }
                catch (Exception ex)
                {
                    if (ex is ElementNotAvailableException)
                        continue;
                }

                if (value == null || currentValue == null)
                {
                    // Accept null as value corresponding to the property if it finds an item with null as the value of corresponding property else ignore.
                    if (currentValue == null && value == null)
                        return ProviderFromPeer(currentItemPeer);
                    continue;
                }

                // Match is found within the specified criterion of search
                if (value.Equals(currentValue))
                    return ProviderFromPeer(currentItemPeer);
            }
        }

        return null;
    }


    void IScrollItemProvider.ScrollIntoView()
    {
        OwningDataGrid.ScrollIntoView(Item);
    }


    bool ISelectionItemProvider.IsSelected => OwningDataGrid.SelectedItems.Contains(Item);

    IRawElementProviderSimple ISelectionItemProvider.SelectionContainer => ProviderFromPeer(_dataGridAutomationPeer);

    void ISelectionItemProvider.AddToSelection()
    {
        if (!IsRowSelectionUnit) throw new InvalidOperationException(SR.DataGridRow_CannotSelectRowWhenCells);

        // If item is already selected - do nothing
        var item = Item;
        if (OwningDataGrid.SelectedItems.Contains(item)) return;

        EnsureEnabled();

        if (OwningDataGrid.SelectionMode == DataGridSelectionMode.Single &&
            OwningDataGrid.SelectedItems.Count > 0)
            throw new InvalidOperationException();

        if (OwningDataGrid.Items.Contains(item)) OwningDataGrid.SelectedItems.Add(item);
    }

    void ISelectionItemProvider.RemoveFromSelection()
    {
        if (!IsRowSelectionUnit) throw new InvalidOperationException(SR.DataGridRow_CannotSelectRowWhenCells);

        EnsureEnabled();

        var item = Item;
        if (OwningDataGrid.SelectedItems.Contains(item)) OwningDataGrid.SelectedItems.Remove(item);
    }

    void ISelectionItemProvider.Select()
    {
        if (!IsRowSelectionUnit) throw new InvalidOperationException(SR.DataGridRow_CannotSelectRowWhenCells);

        EnsureEnabled();

        OwningDataGrid.SelectedItem = Item;
    }


    bool ISelectionProvider.CanSelectMultiple => OwningDataGrid.SelectionMode == DataGridSelectionMode.Extended;

    bool ISelectionProvider.IsSelectionRequired => false;

    IRawElementProviderSimple[] ISelectionProvider.GetSelection()
    {
        var dataGrid = OwningDataGrid;
        if (dataGrid == null) return null;

        var rowIndex = dataGrid.Items.IndexOf(Item);

        // If row has selection
        if (rowIndex > -1 && dataGrid.SelectedCellsInternal.Intersects(rowIndex))
        {
            List<IRawElementProviderSimple> selectedProviders = new();

            for (var i = 0; i < OwningDataGrid.Columns.Count; i++)
                // cell is selected
                if (dataGrid.SelectedCellsInternal.Contains(rowIndex, i))
                {
                    var column = dataGrid.ColumnFromDisplayIndex(i);
                    var peer = GetOrCreateCellItemPeer(column);
                    if (peer != null) selectedProviders.Add(ProviderFromPeer(peer));
                }

            if (selectedProviders.Count > 0) return [.. selectedProviders];
        }

        return null;
    }


    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.DataItem;
    }

    protected override List<AutomationPeer> GetChildrenCore()
    {
        var wrapperPeer = GetWrapperPeer();
        if (wrapperPeer != null)
        {
            // We need to update children manually since wrapperPeer is not in the Automation Tree
            // When containers are recycled the visual (DataGridRow) will point to a new item. ForceEnsureChildren will just refresh children of this peer,
            // unlike UpdateSubtree which would raise property change events and recursively updates entire subtree.
            // WrapperPeer's children are the peers for DataGridRowHeader, DataGridCells and DataGridRowDetails.
            wrapperPeer.ForceEnsureChildren();
            var children = wrapperPeer.GetChildren();
            return children;
        }

        return GetCellItemPeers();
    }

    protected override string GetClassNameCore()
    {
        var wrapperPeer = GetWrapperPeer();
        if (wrapperPeer != null) return wrapperPeer.GetClassName();

        ThrowElementNotAvailableException();
        return string.Empty;
    }

    public override object GetPattern(PatternInterface patternInterface)
    {
        switch (patternInterface)
        {
            case PatternInterface.Invoke:
                if (!OwningDataGrid.IsReadOnly) return this;

                break;
            case PatternInterface.ScrollItem:
            case PatternInterface.Selection:
            case PatternInterface.ItemContainer:
                return this;
            case PatternInterface.SelectionItem:
                if (IsRowSelectionUnit) return this;

                break;
        }

        return base.GetPattern(patternInterface);
    }


    protected override AutomationPeer GetPeerFromPointCore(Point point)
    {
        if (!IsOffscreen())
        {
            var rowHeaderAutomationPeer = RowHeaderAutomationPeer;
            if (rowHeaderAutomationPeer != null)
            {
                // Check DataGridRowHeader first
                var found = rowHeaderAutomationPeer.GetPeerFromPoint(point);
                if (found != null) return found;
            }
        }

        return base.GetPeerFromPointCore(point);
    }


    internal List<AutomationPeer> GetCellItemPeers()
    {
        List<AutomationPeer> children = null;
        ItemPeersStorage<DataGridCellItemAutomationPeer> newChildren = new();

        IList childItems = null;
        var usingItemsHost = false;
        if (GetWrapper() is DataGridRow row)
            if (row.CellsPresenter != null)
            {
                var itemHost = row.CellsPresenter.ItemsHost;
                if (itemHost != null)
                {
                    childItems = itemHost.Children;
                    usingItemsHost = true;
                }
            }

        if (!usingItemsHost) childItems = OwningDataGrid.Columns;

        if (childItems != null)
        {
            children = new List<AutomationPeer>(childItems.Count);
            foreach (var childItem in childItems)
            {
                DataGridColumn column = null;
                if (usingItemsHost)
                    column = (childItem as DataGridCell).Column;
                else
                    column = childItem as DataGridColumn;

                if (column != null)
                {
                    var peer = GetOrCreateCellItemPeer(column, /*addParentInfo*/ false);
                    children.Add(peer);
                    newChildren[column] = peer;
                }
            }
        }

        // Cache children for reuse
        CellItemPeers = newChildren;
        return children;
    }

    internal DataGridCellItemAutomationPeer GetOrCreateCellItemPeer(DataGridColumn column)
    {
        return GetOrCreateCellItemPeer(column, /*addParentInfo*/ true);
    }

    private DataGridCellItemAutomationPeer GetOrCreateCellItemPeer(DataGridColumn column, bool addParentInfo)
    {
        // try to reuse old peer if it exists either in Current AT or in WeakRefStorage of Peers being sent to Client
        var peer = CellItemPeers[column];
        if (peer == null)
        {
            peer = GetPeerFromWeakRefStorage(column);
            if (peer != null && !addParentInfo)
            {
                // As cached peer is getting used it must be invalidated. addParentInfo check ensures that call is coming from GetChildrenCore
                peer.AncestorsInvalid = false;
                peer.ChildrenValid = false;
            }
        }

        if (peer == null)
        {
            peer = new DataGridCellItemAutomationPeer(Item, column);
            if (addParentInfo && peer != null) peer.TrySetParentInfo(this);
        }

        //perform hookup so the events sourced from wrapper peer are fired as if from the data item
        AutomationPeer wrapperPeer = peer.OwningCellPeer;
        wrapperPeer?.EventsSource = peer;

        return peer;
    }

    // Provides Peer if exist in Weak Reference Storage
    private DataGridCellItemAutomationPeer GetPeerFromWeakRefStorage(object column)
    {
        DataGridCellItemAutomationPeer returnPeer = null;
        var weakRefEP = WeakRefElementProxyStorage[column];
        if (weakRefEP != null)
        {
            if (weakRefEP.Target is ElementProxy provider)
            {
                returnPeer = PeerFromProvider(provider) as DataGridCellItemAutomationPeer;
                if (returnPeer == null)
                    WeakRefElementProxyStorage.Remove(column);
            }
            else
            {
                WeakRefElementProxyStorage.Remove(column);
            }
        }

        return returnPeer;
    }

    // Called by DataGridCellItemAutomationPeer
    internal void AddProxyToWeakRefStorage(WeakReference wr, DataGridCellItemAutomationPeer cellItemPeer)
    {
        IList<DataGridColumn> columns = OwningDataGrid.Columns;
        if (columns != null && columns.Contains(cellItemPeer.Column))
            if (GetPeerFromWeakRefStorage(cellItemPeer.Column) == null)
                WeakRefElementProxyStorage[cellItemPeer.Column] = wr;
    }

    private void EnsureEnabled()
    {
        if (!_dataGridAutomationPeer.IsEnabled()) throw new ElementNotEnabledException();
    }
}