// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows.Media;
using MS.Internal;

namespace System.Windows.Controls.Primitives;

public class DataGridCellsPresenter : ItemsControl
{
    private ContainerTracking<DataGridCell> _cellTrackingRoot; // Root of a linked list of active cell containers


    private object _item;

    static DataGridCellsPresenter()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(DataGridCellsPresenter),
            new FrameworkPropertyMetadata(typeof(DataGridCellsPresenter)));
        ItemsPanelProperty.OverrideMetadata(typeof(DataGridCellsPresenter),
            new FrameworkPropertyMetadata(
                new ItemsPanelTemplate(new FrameworkElementFactory(typeof(DataGridCellsPanel)))));
        FocusableProperty.OverrideMetadata(typeof(DataGridCellsPresenter), new FrameworkPropertyMetadata(false));

        HeightProperty.OverrideMetadata(typeof(DataGridCellsPresenter),
            new FrameworkPropertyMetadata(OnNotifyHeightPropertyChanged, OnCoerceHeight));
        MinHeightProperty.OverrideMetadata(typeof(DataGridCellsPresenter),
            new FrameworkPropertyMetadata(OnNotifyHeightPropertyChanged, OnCoerceMinHeight));

        VirtualizingPanel.IsVirtualizingProperty.OverrideMetadata(
            typeof(DataGridCellsPresenter),
            new FrameworkPropertyMetadata(false, OnIsVirtualizingPropertyChanged, OnCoerceIsVirtualizingProperty));
        VirtualizingPanel.VirtualizationModeProperty.OverrideMetadata(typeof(DataGridCellsPresenter),
            new FrameworkPropertyMetadata(VirtualizationMode.Recycling));
    }


    public object Item
    {
        get => _item;

        internal set
        {
            if (_item != value)
            {
                var oldItem = _item;
                _item = value;
                OnItemChanged(oldItem, _item);
            }
        }
    }

    internal Panel InternalItemsHost { get; set; }


    internal DataGrid DataGridOwner
    {
        get
        {
            var parent = DataGridRowOwner;
            if (parent != null) return parent.DataGridOwner;

            return null;
        }
    }

    internal DataGridRow DataGridRowOwner => DataGridHelper.FindParent<DataGridRow>(this);

    private ObservableCollection<DataGridColumn> Columns
    {
        get
        {
            var owningRow = DataGridRowOwner;
            var owningDataGrid = owningRow?.DataGridOwner;
            return owningDataGrid?.Columns;
        }
    }

    internal ContainerTracking<DataGridCell> CellTrackingRoot => _cellTrackingRoot;


    public override void OnApplyTemplate()
    {
        // If a new template has just been generated then 
        // be sure to clear any stale ItemsHost references
        if (InternalItemsHost != null && !IsAncestorOf(InternalItemsHost)) InternalItemsHost = null;

#if BindingGroups
        if (ItemBindingGroup == null)
        {
            ItemBindingGroup = new BindingGroup();
        }
#endif

        base.OnApplyTemplate();

        var owningRow = DataGridRowOwner;
        if (owningRow != null)
        {
            owningRow.CellsPresenter = this;
            Item = owningRow.Item;
        }

        // At the time that a Row is prepared we can't Sync because the CellsPresenter isn't created yet.
        // Doing it here ensures that the CellsPresenter is in the visual tree.
        SyncProperties(false);
    }

    internal void SyncProperties(bool forcePrepareCells)
    {
        var dataGridOwner = DataGridOwner;
        if (dataGridOwner == null) return;

        DataGridHelper.TransferProperty(this, HeightProperty);
        DataGridHelper.TransferProperty(this, MinHeightProperty);
        DataGridHelper.TransferProperty(this, VirtualizingPanel.IsVirtualizingProperty);

        // This is a convenient way to walk through all cells and force them to call CoerceValue(StyleProperty)
        NotifyPropertyChanged(this, new DependencyPropertyChangedEventArgs(DataGrid.CellStyleProperty, null, null),
            DataGridNotificationTarget.Cells);

        // We may have missed an Add / Remove of a column from the grid (DataGridRow.OnColumnsChanged)
        // Sync the MultipleCopiesCollection count and update the Column on changed cells
        if (ItemsSource is MultipleCopiesCollection cellItems)
        {
            DataGridCell cell;
            var columns = dataGridOwner.Columns;
            var newColumnCount = columns.Count;
            var oldColumnCount = cellItems.Count;
            var dirtyCount = 0;
            var measureAndArrangeInvalidated = false;

            if (newColumnCount != oldColumnCount)
            {
                cellItems.SyncToCount(newColumnCount);

                // Newly added or removed containers will be updated by the generator via PrepareContainer.
                // All others may have a different column
                dirtyCount = Math.Min(newColumnCount, oldColumnCount);
            }
            else if (forcePrepareCells)
            {
                dirtyCount = newColumnCount;
            }

            // if the DataGridCellsPanel missed out on some column virtualization
            // activity while the row was virtualized, it needs to be measured
            if (InternalItemsHost is DataGridCellsPanel cellsPanel)
            {
                if (cellsPanel.HasCorrectRealizedColumns)
                {
                    // This operation is performed when a DataGridRow is being prepared. So if we are working 
                    // with a recycled DataGridRow we need to make sure to re-arrange it so that it picks up the 
                    // correct CellsPanelHorizontalOffset.
                    cellsPanel.InvalidateArrange();
                }
                else
                {
                    InvalidateDataGridCellsPanelMeasureAndArrange();
                    measureAndArrangeInvalidated = true;
                }
            }

            var row = DataGridRowOwner;

            // Prepare the cells until dirtyCount is reached. Also invalidate the cells panel's measure
            // and arrange if there is a mismatch between cell.ActualWidth and Column.Width.DisplayValue
            for (var i = 0; i < dirtyCount; i++)
            {
                cell = (DataGridCell)ItemContainerGenerator.ContainerFromIndex(i);
                if (cell != null)
                {
                    cell.PrepareCell(row.Item, this, row);
                    if (!measureAndArrangeInvalidated &&
                        !DoubleUtil.AreClose(cell.ActualWidth, columns[i].Width.DisplayValue))
                    {
                        InvalidateDataGridCellsPanelMeasureAndArrange();
                        measureAndArrangeInvalidated = true;
                    }
                }
            }

            // Keep searching for the mismatch between cell.ActualWidth
            // and Column.Width.DisplayValue
            if (!measureAndArrangeInvalidated)
                for (var i = dirtyCount; i < newColumnCount; i++)
                {
                    cell = (DataGridCell)ItemContainerGenerator.ContainerFromIndex(i);
                    if (cell != null)
                        if (!DoubleUtil.AreClose(cell.ActualWidth, columns[i].Width.DisplayValue))
                        {
                            InvalidateDataGridCellsPanelMeasureAndArrange();
                            break;
                        }
                }
        }
    }

    private static object OnCoerceHeight(DependencyObject d, object baseValue)
    {
        var cellsPresenter = d as DataGridCellsPresenter;
        return DataGridHelper.GetCoercedTransferPropertyValue(
            cellsPresenter,
            baseValue,
            HeightProperty,
            cellsPresenter.DataGridOwner,
            DataGrid.RowHeightProperty);
    }

    private static object OnCoerceMinHeight(DependencyObject d, object baseValue)
    {
        var cellsPresenter = d as DataGridCellsPresenter;
        return DataGridHelper.GetCoercedTransferPropertyValue(
            cellsPresenter,
            baseValue,
            MinHeightProperty,
            cellsPresenter.DataGridOwner,
            DataGrid.MinRowHeightProperty);
    }

    protected virtual void OnItemChanged(object oldItem, object newItem)
    {
        var columns = Columns;

        if (columns != null)
        {
            // Either update or create a collection that will return the row's data item
            // n number of times, where n is the number of columns.
            if (ItemsSource is not MultipleCopiesCollection cellItems)
            {
                cellItems = new MultipleCopiesCollection(newItem, columns.Count);
                ItemsSource = cellItems;
            }
            else
            {
                cellItems.CopiedItem = newItem;
            }
        }
    }


    protected override bool IsItemItsOwnContainerOverride(object item)
    {
        return item is DataGridCell;
    }

    internal bool IsItemItsOwnContainerInternal(object item)
    {
        return IsItemItsOwnContainerOverride(item);
    }

    protected override DependencyObject GetContainerForItemOverride()
    {
        return new DataGridCell();
    }

    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        var cell = (DataGridCell)element;
        var rowOwner = DataGridRowOwner;

        if (cell.RowOwner != rowOwner) cell.Tracker.StartTracking(ref _cellTrackingRoot);

        cell.PrepareCell(item, this, rowOwner);
    }

    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        var cell = (DataGridCell)element;
        var rowOwner = DataGridRowOwner;

        if (cell.RowOwner == rowOwner) cell.Tracker.StopTracking(ref _cellTrackingRoot);

        cell.ClearCell(rowOwner);
    }

    protected internal virtual void OnColumnsChanged(ObservableCollection<DataGridColumn> columns,
        NotifyCollectionChangedEventArgs e)
    {
        // Update the ItemsSource for the cells
        var cellItems = ItemsSource as MultipleCopiesCollection;
        cellItems?.MirrorCollectionChange(e);

        // For a reset event the only thing the MultipleCopiesCollection can do is set its count to 0.
        Debug.Assert(
            e.Action != NotifyCollectionChangedAction.Reset || columns.Count == 0,
            "A Reset event should only be fired for a Clear event from the columns collection");
    }


    private static void OnNotifyHeightPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((DataGridCellsPresenter)d).NotifyPropertyChanged(d, e, DataGridNotificationTarget.CellsPresenter);
    }

    internal void NotifyPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e,
        DataGridNotificationTarget target)
    {
        NotifyPropertyChanged(d, string.Empty, e, target);
    }

    internal void NotifyPropertyChanged(DependencyObject d, string propertyName, DependencyPropertyChangedEventArgs e,
        DataGridNotificationTarget target)
    {
        if (DataGridHelper.ShouldNotifyCellsPresenter(target))
        {
            if (e.Property == DataGridColumn.WidthProperty ||
                e.Property == DataGridColumn.DisplayIndexProperty)
            {
                if (((DataGridColumn)d).IsVisible)
                    InvalidateDataGridCellsPanelMeasureAndArrangeImpl(
                        e.Property == DataGridColumn.WidthProperty /*invalidateMeasureUptoRowsPresenter*/);
            }
            else if (e.Property == DataGrid.FrozenColumnCountProperty ||
                     e.Property == DataGridColumn.VisibilityProperty ||
                     e.Property == DataGrid.CellsPanelHorizontalOffsetProperty ||
                     e.Property == DataGrid.HorizontalScrollOffsetProperty ||
                     string.Equals(propertyName, "ViewportWidth", StringComparison.Ordinal) ||
                     string.Equals(propertyName, "DelayedColumnWidthComputation", StringComparison.Ordinal))
            {
                InvalidateDataGridCellsPanelMeasureAndArrange();
            }
            else if (string.Equals(propertyName, "RealizedColumnsBlockListForNonVirtualizedRows",
                         StringComparison.Ordinal))
            {
                InvalidateDataGridCellsPanelMeasureAndArrange( /* withColumnVirtualization */ false);
            }
            else if (string.Equals(propertyName, "RealizedColumnsBlockListForVirtualizedRows",
                         StringComparison.Ordinal))
            {
                InvalidateDataGridCellsPanelMeasureAndArrange( /* withColumnVirtualization */ true);
            }
            else if (e.Property == DataGrid.RowHeightProperty || e.Property == HeightProperty)
            {
                DataGridHelper.TransferProperty(this, HeightProperty);
            }
            else if (e.Property == DataGrid.MinRowHeightProperty || e.Property == MinHeightProperty)
            {
                DataGridHelper.TransferProperty(this, MinHeightProperty);
            }
            else if (e.Property == DataGrid.EnableColumnVirtualizationProperty)
            {
                DataGridHelper.TransferProperty(this, VirtualizingPanel.IsVirtualizingProperty);
            }
        }

        if (DataGridHelper.ShouldNotifyCells(target) ||
            DataGridHelper.ShouldRefreshCellContent(target))
        {
            var tracker = _cellTrackingRoot;
            while (tracker != null)
            {
                tracker.Container.NotifyPropertyChanged(d, propertyName, e, target);
                tracker = tracker.Next;
            }
        }
    }


    // Different parts of the DataGrid draw different pieces of the GridLines.
    // Rows draw a single horizontal line on the bottom.  The DataGridDetailsPresenter is the element that handles it.

    protected override Size MeasureOverride(Size availableSize)
    {
        return base.MeasureOverride(availableSize);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        return base.ArrangeOverride(finalSize);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);

        var row = DataGridRowOwner;
        if (row == null) return;

        var dataGrid = row.DataGridOwner;
        if (dataGrid == null) return;

        if (DataGridHelper.IsGridLineVisible(dataGrid, /*isHorizontal = */ true))
        {
            var thickness = dataGrid.HorizontalGridLineThickness;
            Rect rect = new(new Size(RenderSize.Width, thickness))
            {
                Y = RenderSize.Height - thickness
            };

            drawingContext.DrawRectangle(dataGrid.HorizontalGridLinesBrush, null, rect);
        }
    }


    private static void OnIsVirtualizingPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var cellsPresenter = (DataGridCellsPresenter)d;
        DataGridHelper.TransferProperty(cellsPresenter, VirtualizingPanel.IsVirtualizingProperty);
        if (e.OldValue != cellsPresenter.GetValue(VirtualizingPanel.IsVirtualizingProperty))
            cellsPresenter.InvalidateDataGridCellsPanelMeasureAndArrange();
    }

    private static object OnCoerceIsVirtualizingProperty(DependencyObject d, object baseValue)
    {
        var cellsPresenter = d as DataGridCellsPresenter;
        return DataGridHelper.GetCoercedTransferPropertyValue(
            cellsPresenter,
            baseValue,
            VirtualizingPanel.IsVirtualizingProperty,
            cellsPresenter.DataGridOwner,
            DataGrid.EnableColumnVirtualizationProperty);
    }

    internal void InvalidateDataGridCellsPanelMeasureAndArrange()
    {
        InvalidateDataGridCellsPanelMeasureAndArrangeImpl(false);
    }

    private void InvalidateDataGridCellsPanelMeasureAndArrangeImpl(bool invalidateMeasureUptoRowsPresenter)
    {
        if (InternalItemsHost != null)
        {
            InternalItemsHost.InvalidateMeasure();
            InternalItemsHost.InvalidateArrange();

            if (invalidateMeasureUptoRowsPresenter)
            {
                var dataGrid = DataGridOwner;
                if (dataGrid != null && dataGrid.InternalItemsHost != null)
                    Helper.InvalidateMeasureOnPath(InternalItemsHost, dataGrid.InternalItemsHost,
                        false /*duringMeasure*/, true /*includePathEnd*/);
            }
        }
    }

    private void InvalidateDataGridCellsPanelMeasureAndArrange(bool withColumnVirtualization)
    {
        // Invalidates measure and arrange if the flag and the virtualization
        // are either both true or both false.
        if (withColumnVirtualization == VirtualizingPanel.GetIsVirtualizing(this))
            InvalidateDataGridCellsPanelMeasureAndArrange();
    }

    internal void ScrollCellIntoView(int index)
    {
        if (InternalItemsHost is DataGridCellsPanel itemsHost) itemsHost.InternalBringIndexIntoView(index);
    }
}