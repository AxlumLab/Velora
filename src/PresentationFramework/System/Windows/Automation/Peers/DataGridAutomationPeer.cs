// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Automation.Provider;
using System.Windows.Controls;

namespace System.Windows.Automation.Peers;

public sealed class DataGridAutomationPeer : ItemsControlAutomationPeer,
    IGridProvider, ISelectionProvider, ITableProvider
{
    public DataGridAutomationPeer(DataGrid owner)
        : base(owner)
    {
        ArgumentNullException.ThrowIfNull(owner);
    }


    private DataGrid OwningDataGrid => (DataGrid)Owner;


    int IGridProvider.ColumnCount => OwningDataGrid.Columns.Count;

    int IGridProvider.RowCount => OwningDataGrid.Items.Count;

    IRawElementProviderSimple IGridProvider.GetItem(int row, int column)
    {
        if (row >= 0 && row < OwningDataGrid.Items.Count &&
            column >= 0 && column < OwningDataGrid.Columns.Count)
        {
            var item = OwningDataGrid.Items[row];
            var dataGridColumn = OwningDataGrid.Columns[column];
            OwningDataGrid.ScrollIntoView(item, dataGridColumn);
            OwningDataGrid.UpdateLayout();

            if (FindOrCreateItemAutomationPeer(item) is DataGridItemAutomationPeer itemPeer)
            {
                var cellItemPeer = itemPeer.GetOrCreateCellItemPeer(dataGridColumn);
                if (cellItemPeer != null) return ProviderFromPeer(cellItemPeer);
            }
        }

        return null;
    }


    IRawElementProviderSimple[] ISelectionProvider.GetSelection()
    {
        List<IRawElementProviderSimple> selectedProviders = new();

        switch (OwningDataGrid.SelectionUnit)
        {
            case DataGridSelectionUnit.Cell:
            {
                AddSelectedCells(selectedProviders);
                break;
            }

            case DataGridSelectionUnit.FullRow:
            {
                AddSelectedRows(selectedProviders);
                break;
            }

            case DataGridSelectionUnit.CellOrRowHeader:
            {
                AddSelectedRows(selectedProviders);
                AddSelectedCells(selectedProviders);
                break;
            }

            default:
            {
                Debug.Assert(false);
                break;
            }
        }

        return [.. selectedProviders];
    }

    bool ISelectionProvider.CanSelectMultiple => OwningDataGrid.SelectionMode == DataGridSelectionMode.Extended;

    bool ISelectionProvider.IsSelectionRequired => false;


    RowOrColumnMajor ITableProvider.RowOrColumnMajor => RowOrColumnMajor.RowMajor;

    IRawElementProviderSimple[] ITableProvider.GetColumnHeaders()
    {
        if ((OwningDataGrid.HeadersVisibility & DataGridHeadersVisibility.Column) == DataGridHeadersVisibility.Column)
        {
            List<IRawElementProviderSimple> providers = new();
            var dataGridColumnHeadersPresenter = OwningDataGrid.ColumnHeadersPresenter;
            if (dataGridColumnHeadersPresenter != null)
                if (dataGridColumnHeadersPresenter.GetAutomationPeer() is DataGridColumnHeadersPresenterAutomationPeer
                    dataGridColumnHeadersPresenterPeer)
                {
                    for (var i = 0; i < OwningDataGrid.Columns.Count; i++)
                    {
                        AutomationPeer peer =
                            dataGridColumnHeadersPresenterPeer
                                .FindOrCreateItemAutomationPeer(OwningDataGrid.Columns[i]);
                        if (peer != null) providers.Add(ProviderFromPeer(peer));
                    }

                    if (providers.Count > 0) return [.. providers];
                }
        }

        return null;
    }

    // Row virtualization does not allow us to enumerate all the row headers because
    // Their visual and bindings cannot be predicted before the row is devirtualized
    // This method will return only the list of devirtualized rows headers.
    IRawElementProviderSimple[] ITableProvider.GetRowHeaders()
    {
        if ((OwningDataGrid.HeadersVisibility & DataGridHeadersVisibility.Row) == DataGridHeadersVisibility.Row)
        {
            List<IRawElementProviderSimple> providers = new();

            foreach (var item in OwningDataGrid.Items)
            {
                var dataGridItemAutomationPeer = FindOrCreateItemAutomationPeer(item) as DataGridItemAutomationPeer;
                var rowHeaderAutomationPeer = dataGridItemAutomationPeer.RowHeaderAutomationPeer;
                if (rowHeaderAutomationPeer != null) providers.Add(ProviderFromPeer(rowHeaderAutomationPeer));
            }

            if (providers.Count > 0) return [.. providers];
        }

        return null;
    }


    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.DataGrid;
    }

    protected override List<AutomationPeer> GetChildrenCore()
    {
        var children = base.GetChildrenCore();
        var columnsHeaderPresenter = OwningDataGrid.ColumnHeadersPresenter;

        // Add ColumnsHeaderPresenter if it is visible
        if (columnsHeaderPresenter != null && columnsHeaderPresenter.IsVisible)
        {
            var columnsHeaderPresenterPeer = CreatePeerForElement(columnsHeaderPresenter);
            if (columnsHeaderPresenterPeer != null)
            {
                children ??= new List<AutomationPeer>(1);
                children.Insert(0, columnsHeaderPresenterPeer);
            }
        }

        return children;
    }

    protected override string GetClassNameCore()
    {
        return Owner.GetType().Name;
    }

    public override object GetPattern(PatternInterface patternInterface)
    {
        switch (patternInterface)
        {
            case PatternInterface.Grid:
            case PatternInterface.Selection:
            case PatternInterface.Table:
                return this;
            case PatternInterface.Scroll:
            {
                var scrollViewer = OwningDataGrid.InternalScrollHost;
                if (scrollViewer != null)
                {
                    var scrollPeer = CreatePeerForElement(scrollViewer);
                    if (scrollPeer != null && scrollPeer is IScrollProvider scrollProvider)
                    {
                        scrollPeer.EventsSource = this;
                        return scrollProvider;
                    }
                }

                break;
            }
        }

        return base.GetPattern(patternInterface);
    }

    protected override ItemAutomationPeer CreateItemAutomationPeer(object item)
    {
        return new DataGridItemAutomationPeer(item, this);
    }

    internal override bool IsPropertySupportedByControlForFindItem(int id)
    {
        return SelectorAutomationPeer.IsPropertySupportedByControlForFindItemInternal(id);
    }

    internal override object GetSupportedPropertyValue(ItemAutomationPeer itemPeer, int propertyId)
    {
        return SelectorAutomationPeer.GetSupportedPropertyValueInternal(itemPeer, propertyId);
    }

    // Private helper returning the automation peer coresponding to cellInfo
    // Cell can be virtualized
    private DataGridCellItemAutomationPeer GetCellItemPeer(DataGridCellInfo cellInfo)
    {
        if (cellInfo.IsValid)
            if (FindOrCreateItemAutomationPeer(cellInfo.Item) is DataGridItemAutomationPeer dataGridItemAutomationPeer)
                return dataGridItemAutomationPeer.GetOrCreateCellItemPeer(cellInfo.Column);

        return null;
    }

    // This method is called from DataGrid.OnSelectedCellsChanged
    // Raises the selection events when Cell selection changes
    internal void RaiseAutomationCellSelectedEvent(SelectedCellsChangedEventArgs e)
    {
        // If the result of an AddToSelection or RemoveFromSelection is a single selected cell,
        // then all we raise is the ElementSelectedEvent for single item
        if (ListenerExists(AutomationEvents.SelectionItemPatternOnElementSelected) &&
            OwningDataGrid.SelectedCells.Count == 1 && e.AddedCells.Count == 1)
        {
            var cellPeer = GetCellItemPeer(e.AddedCells[0]);
            cellPeer?.RaiseAutomationEvent(AutomationEvents.SelectionItemPatternOnElementSelected);
        }
        else
        {
            int i;
            if (ListenerExists(AutomationEvents.SelectionItemPatternOnElementAddedToSelection))
                for (i = 0; i < e.AddedCells.Count; i++)
                {
                    var cellPeer = GetCellItemPeer(e.AddedCells[i]);
                    cellPeer?.RaiseAutomationEvent(AutomationEvents.SelectionItemPatternOnElementAddedToSelection);
                }

            if (ListenerExists(AutomationEvents.SelectionItemPatternOnElementRemovedFromSelection))
                for (i = 0; i < e.RemovedCells.Count; i++)
                {
                    var cellPeer = GetCellItemPeer(e.RemovedCells[i]);
                    cellPeer?.RaiseAutomationEvent(AutomationEvents.SelectionItemPatternOnElementRemovedFromSelection);
                }
        }
    }

    // This method is called from DataGrid.OnBeginningEdit/OnCommittingEdit/OnCancelingEdit
    // Raises Invoked event when row begin/cancel/commit edit
    internal void RaiseAutomationRowInvokeEvents(DataGridRow row)
    {
        var dataGridItemAutomationPeer = FindOrCreateItemAutomationPeer(row.Item) as DataGridItemAutomationPeer;
        dataGridItemAutomationPeer?.RaiseAutomationEvent(AutomationEvents.InvokePatternOnInvoked);
    }

    // This method is called from DataGrid.OnBeginningEdit/OnCommittingEdit/OnCancelingEdit
    // Raises Invoked event when cell begin/cancel/commit edit
    internal void RaiseAutomationCellInvokeEvents(DataGridColumn column, DataGridRow row)
    {
        if (FindOrCreateItemAutomationPeer(row.Item) is DataGridItemAutomationPeer dataGridItemAutomationPeer)
        {
            var cellPeer = dataGridItemAutomationPeer.GetOrCreateCellItemPeer(column);
            cellPeer?.RaiseAutomationEvent(AutomationEvents.InvokePatternOnInvoked);
        }
    }

    // This method is called from DataGrid.OnSelectionChanged
    // Raises the selection events when Items selection changes
    internal void RaiseAutomationSelectionEvents(SelectionChangedEventArgs e)
    {
        var numSelected = OwningDataGrid.SelectedItems.Count;
        var numAdded = e.AddedItems.Count;

        // If the result of an AddToSelection or RemoveFromSelection is a single selected item,
        // then all we raise is the ElementSelectedEvent for single item
        if (ListenerExists(AutomationEvents.SelectionItemPatternOnElementSelected) &&
            numSelected == 1 && numAdded == 1)
        {
            var peer = FindOrCreateItemAutomationPeer(OwningDataGrid.SelectedItem);
            peer?.RaiseAutomationEvent(AutomationEvents.SelectionItemPatternOnElementSelected);
        }
        else
        {
            int i;
            if (ListenerExists(AutomationEvents.SelectionItemPatternOnElementAddedToSelection))
                for (i = 0; i < e.AddedItems.Count; i++)
                {
                    var peer = FindOrCreateItemAutomationPeer(e.AddedItems[i]);
                    peer?.RaiseAutomationEvent(AutomationEvents.SelectionItemPatternOnElementAddedToSelection);
                }

            if (ListenerExists(AutomationEvents.SelectionItemPatternOnElementRemovedFromSelection))
                for (i = 0; i < e.RemovedItems.Count; i++)
                {
                    var peer = FindOrCreateItemAutomationPeer(e.RemovedItems[i]);
                    peer?.RaiseAutomationEvent(AutomationEvents.SelectionItemPatternOnElementRemovedFromSelection);
                }
        }
    }

    private void AddSelectedCells(List<IRawElementProviderSimple> cellProviders)
    {
        ArgumentNullException.ThrowIfNull(cellProviders);

        // Add selected cells to selection
        if (OwningDataGrid.SelectedCells != null)
            foreach (var cellInfo in OwningDataGrid.SelectedCells)
                if (FindOrCreateItemAutomationPeer(cellInfo.Item) is DataGridItemAutomationPeer itemPeer)
                {
                    var provider = ProviderFromPeer(itemPeer.GetOrCreateCellItemPeer(cellInfo.Column));
                    if (provider != null) cellProviders.Add(provider);
                }
    }

    private void AddSelectedRows(List<IRawElementProviderSimple> itemProviders)
    {
        ArgumentNullException.ThrowIfNull(itemProviders);

        // Add selected items to selection
        if (OwningDataGrid.SelectedItems != null)
            foreach (var item in OwningDataGrid.SelectedItems)
            {
                var provider = ProviderFromPeer(FindOrCreateItemAutomationPeer(item));
                if (provider != null) itemProviders.Add(provider);
            }
    }
}