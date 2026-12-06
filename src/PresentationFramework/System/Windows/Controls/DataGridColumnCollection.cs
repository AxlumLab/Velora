// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows.Threading;
using MS.Internal;

namespace System.Windows.Controls;

internal class DataGridColumnCollection : ObservableCollection<DataGridColumn>
{
    private double? _averageColumnWidth; // average width of all visible columns
    private List<int> _displayIndexMap; // maps a DisplayIndex to an index in the _columns collection.
    private bool _hasVisibleStarColumns;

    private bool
        _isClearingDisplayIndex; // Flag indicating that we're currently clearing the display index.  We should not coerce default display index's during this time.

    private Dictionary<DataGridColumn, DataGridLength>
        _originalWidthsForResize; // Dictionary to hold the original widths of columns for resize operation

    private List<RealizedColumnsBlock>
        _realizedColumnsBlockListForNonVirtualizedRows; // Realized columns for non-virtualized rows

    private List<RealizedColumnsBlock>
        _realizedColumnsBlockListForVirtualizedRows; // Realized columns for virtualized rows

    internal DataGridColumnCollection(DataGrid dataGridOwner)
    {
        Debug.Assert(dataGridOwner != null, "We should have a valid DataGrid");

        DisplayIndexMap = new List<int>(5);
        DataGridOwner = dataGridOwner;

        RealizedColumnsBlockListForNonVirtualizedRows = null;
        RealizedColumnsDisplayIndexBlockListForNonVirtualizedRows = null;
        RebuildRealizedColumnsBlockListForNonVirtualizedRows = true;

        RealizedColumnsBlockListForVirtualizedRows = null;
        RealizedColumnsDisplayIndexBlockListForVirtualizedRows = null;
        RebuildRealizedColumnsBlockListForVirtualizedRows = true;
    }

    internal List<int> DisplayIndexMap
    {
        get
        {
            if (!DisplayIndexMapInitialized) InitializeDisplayIndexMap();

            return _displayIndexMap;
        }

        private set => _displayIndexMap = value;
    }

    private bool IsUpdatingDisplayIndex { get; set; }


    private DataGrid DataGridOwner { get; }

    // Used by DataGridColumnCollection to delay the validation of DisplayIndex
    // Validation should be delayed because we in the process of adding columns we may have DisplayIndex less that current columns number
    // After all columns are generated or added in xaml we can do the validation
    internal bool DisplayIndexMapInitialized { get; private set; }

    internal bool HasVisibleStarColumns
    {
        get => _hasVisibleStarColumns;
        private set
        {
            if (_hasVisibleStarColumns != value)
            {
                _hasVisibleStarColumns = value;
                DataGridOwner.OnHasVisibleStarColumnsChanged();
            }
        }
    }

    internal double AverageColumnWidth
    {
        get
        {
            if (!_averageColumnWidth.HasValue) _averageColumnWidth = ComputeAverageColumnWidth();

            return _averageColumnWidth.Value;
        }
    }

    internal bool ColumnWidthsComputationPending { get; private set; }


    internal bool RebuildRealizedColumnsBlockListForNonVirtualizedRows { get; set; }

    internal List<RealizedColumnsBlock> RealizedColumnsBlockListForNonVirtualizedRows
    {
        get => _realizedColumnsBlockListForNonVirtualizedRows;

        set
        {
            _realizedColumnsBlockListForNonVirtualizedRows = value;

            // Notify other rows and column header row to
            // remeasure their child panel's in order to be
            // in sync with latest column realization computations
            var dataGrid = DataGridOwner;
            dataGrid.NotifyPropertyChanged(
                dataGrid,
                nameof(RealizedColumnsBlockListForNonVirtualizedRows),
                new DependencyPropertyChangedEventArgs(),
                DataGridNotificationTarget.CellsPresenter | DataGridNotificationTarget.ColumnHeadersPresenter);
        }
    }

    internal List<RealizedColumnsBlock> RealizedColumnsDisplayIndexBlockListForNonVirtualizedRows { get; set; }

    internal bool RebuildRealizedColumnsBlockListForVirtualizedRows { get; set; }

    internal List<RealizedColumnsBlock> RealizedColumnsBlockListForVirtualizedRows
    {
        get => _realizedColumnsBlockListForVirtualizedRows;

        set
        {
            _realizedColumnsBlockListForVirtualizedRows = value;

            // Notify other rows and column header row to
            // remeasure their child panel's in order to be
            // in sync with latest column realization computations
            var dataGrid = DataGridOwner;
            dataGrid.NotifyPropertyChanged(
                dataGrid,
                nameof(RealizedColumnsBlockListForVirtualizedRows),
                new DependencyPropertyChangedEventArgs(),
                DataGridNotificationTarget.CellsPresenter | DataGridNotificationTarget.ColumnHeadersPresenter);
        }
    }

    internal List<RealizedColumnsBlock> RealizedColumnsDisplayIndexBlockListForVirtualizedRows { get; set; }


    internal int FirstVisibleDisplayIndex
    {
        get
        {
            for (int i = 0, count = Count; i < count; i++)
            {
                var column = ColumnFromDisplayIndex(i);
                if (column.IsVisible) return i;
            }

            return -1;
        }
    }

    internal int LastVisibleDisplayIndex
    {
        get
        {
            for (var i = Count - 1; i >= 0; i--)
            {
                var column = ColumnFromDisplayIndex(i);
                if (column.IsVisible) return i;
            }

            return -1;
        }
    }

    internal bool RefreshAutoWidthColumns { get; set; }


    protected override void InsertItem(int index, DataGridColumn item)
    {
        if (item == null) throw new ArgumentNullException(nameof(item), SR.DataGrid_NullColumn);

        if (item.DataGridOwner != null)
            throw new ArgumentException(SR.Format(SR.DataGrid_InvalidColumnReuse, item.Header), nameof(item));

        if (DisplayIndexMapInitialized) ValidateDisplayIndex(item, item.DisplayIndex, true);

        base.InsertItem(index, item);
        item.CoerceValue(DataGridColumn.IsFrozenProperty);
    }

    protected override void SetItem(int index, DataGridColumn item)
    {
        if (item == null) throw new ArgumentNullException(nameof(item), SR.DataGrid_NullColumn);

        if (index >= Count || index < 0)
            throw new ArgumentOutOfRangeException(nameof(index),
                SR.Format(SR.DataGrid_ColumnIndexOutOfRange, item.Header));

        if (item.DataGridOwner != null && this[index] != item)
            throw new ArgumentException(SR.Format(SR.DataGrid_InvalidColumnReuse, item.Header), nameof(item));

        if (DisplayIndexMapInitialized) ValidateDisplayIndex(item, item.DisplayIndex);

        base.SetItem(index, item);
        item.CoerceValue(DataGridColumn.IsFrozenProperty);
    }

    protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
    {
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add:
                if (DisplayIndexMapInitialized) UpdateDisplayIndexForNewColumns(e.NewItems, e.NewStartingIndex);

                InvalidateHasVisibleStarColumns();
                break;

            case NotifyCollectionChangedAction.Move:
                if (DisplayIndexMapInitialized)
                    UpdateDisplayIndexForMovedColumn(e.OldStartingIndex, e.NewStartingIndex);

                break;

            case NotifyCollectionChangedAction.Remove:
                if (DisplayIndexMapInitialized) UpdateDisplayIndexForRemovedColumns(e.OldItems, e.OldStartingIndex);

                ClearDisplayIndex(e.OldItems, e.NewItems);
                InvalidateHasVisibleStarColumns();
                break;

            case NotifyCollectionChangedAction.Replace:
                if (DisplayIndexMapInitialized) UpdateDisplayIndexForReplacedColumn(e.OldItems, e.NewItems);

                ClearDisplayIndex(e.OldItems, e.NewItems);
                InvalidateHasVisibleStarColumns();
                break;

            case NotifyCollectionChangedAction.Reset:
                // We dont ClearDisplayIndex here because we no longer have access to the old items.
                // Instead this is handled in ClearItems.
                if (DisplayIndexMapInitialized)
                {
                    DisplayIndexMap.Clear();
                    DataGridOwner.UpdateColumnsOnVirtualizedCellInfoCollections(NotifyCollectionChangedAction.Reset, -1,
                        null, -1);
                }

                HasVisibleStarColumns = false;
                break;
        }

        InvalidateAverageColumnWidth();

        base.OnCollectionChanged(e);
    }

    protected override void ClearItems()
    {
        ClearDisplayIndex(this, null);

        // Clear DataGrid reference is on all columns.
        // Doing it here since CollectionChanged notification wouldn't
        // propagate the cleared columns list.
        DataGridOwner.UpdateDataGridReference(this, true);
        base.ClearItems();
    }


    internal void NotifyPropertyChanged(DependencyObject d, string propertyName, DependencyPropertyChangedEventArgs e,
        DataGridNotificationTarget target)
    {
        if (DataGridHelper.ShouldNotifyColumnCollection(target))
        {
            if (e.Property == DataGridColumn.DisplayIndexProperty)
            {
                OnColumnDisplayIndexChanged((DataGridColumn)d, (int)e.OldValue, (int)e.NewValue);
                if (((DataGridColumn)d).IsVisible) InvalidateColumnRealization(true);
            }
            else if (e.Property == DataGridColumn.WidthProperty)
            {
                if (((DataGridColumn)d).IsVisible) InvalidateColumnRealization(false);
            }
            else if (e.Property == DataGrid.FrozenColumnCountProperty)
            {
                InvalidateColumnRealization(false);
                OnDataGridFrozenColumnCountChanged((int)e.OldValue, (int)e.NewValue);
            }
            else if (e.Property == DataGridColumn.VisibilityProperty)
            {
                InvalidateAverageColumnWidth();
                InvalidateHasVisibleStarColumns();
                InvalidateColumnWidthsComputation();
                InvalidateColumnRealization(true);
            }
            else if (e.Property == DataGrid.EnableColumnVirtualizationProperty)
            {
                InvalidateColumnRealization(true);
            }
            else if (e.Property == DataGrid.CellsPanelHorizontalOffsetProperty)
            {
                OnCellsPanelHorizontalOffsetChanged(e);
            }
            else if (e.Property == DataGrid.HorizontalScrollOffsetProperty ||
                     string.Equals(propertyName, "ViewportWidth", StringComparison.Ordinal))
            {
                InvalidateColumnRealization(false);
            }
        }

        if (DataGridHelper.ShouldNotifyColumns(target))
        {
            var count = Count;
            for (var i = 0; i < count; i++)
                // Passing in NotificationTarget.Columns directly to ensure the notification doesn't
                // bounce back to the collection.
                this[i].NotifyPropertyChanged(d, e, DataGridNotificationTarget.Columns);
        }
    }


    internal DataGridColumn ColumnFromDisplayIndex(int displayIndex)
    {
        Debug.Assert(displayIndex >= 0 && displayIndex < DisplayIndexMap.Count,
            "displayIndex should have already been validated");
        return this[DisplayIndexMap[displayIndex]];
    }

    private int CoerceDefaultDisplayIndex(DataGridColumn column)
    {
        return CoerceDefaultDisplayIndex(column, IndexOf(column));
    }

    private int CoerceDefaultDisplayIndex(DataGridColumn column, int newDisplayIndex)
    {
        if (DataGridHelper.IsDefaultValue(column, DataGridColumn.DisplayIndexProperty))
        {
            var isUpdating = IsUpdatingDisplayIndex;
            try
            {
                IsUpdatingDisplayIndex = true;
                column.DisplayIndex = newDisplayIndex;
            }
            finally
            {
                IsUpdatingDisplayIndex = isUpdating;
            }

            return newDisplayIndex;
        }

        return column.DisplayIndex;
    }

    private void OnColumnDisplayIndexChanged(DataGridColumn column, int oldDisplayIndex, int newDisplayIndex)
    {
        var originalOldDisplayIndex = oldDisplayIndex;
        if (!DisplayIndexMapInitialized) InitializeDisplayIndexMap(column, oldDisplayIndex, out oldDisplayIndex);

        // Handle ClearValue.
        if (_isClearingDisplayIndex)
            // change from -1 to the new value; the OnColumnDisplayIndexChanged further down the stack (from old value to -1) will handle
            // notifying the user and updating columns.
            return;

        // The DisplayIndex may have changed to the default value.
        newDisplayIndex = CoerceDefaultDisplayIndex(column);

        if (newDisplayIndex == oldDisplayIndex) return;

        // Our coerce value callback should have validated the DisplayIndex.  Fire the virtual.
        Debug.Assert(newDisplayIndex >= 0 && newDisplayIndex < Count,
            "The new DisplayIndex should have already been validated");

        // -1 is the default value and really means 'DisplayIndex should be the index of the column in the column collection'.
        // We immediately replace the display index without notifying anyone.
        if (originalOldDisplayIndex != -1)
            DataGridOwner.OnColumnDisplayIndexChanged(new DataGridColumnEventArgs(column));

        // Call our helper to walk through all other columns and adjust their display indices.
        UpdateDisplayIndexForChangedColumn(oldDisplayIndex, newDisplayIndex);
    }

    private void UpdateDisplayIndexForChangedColumn(int oldDisplayIndex, int newDisplayIndex)
    {
        // The code below adjusts the DisplayIndex of other columns and shouldn't happen if this column's display index is changed
        // to account for the change in another.
        if (IsUpdatingDisplayIndex)
            // Avoid re-entrancy; setting DisplayIndex on columns causes their OnDisplayIndexChanged to fire.
            return;

        try
        {
            IsUpdatingDisplayIndex = true;

            Debug.Assert(oldDisplayIndex != newDisplayIndex,
                "A column's display index must have changed for us to call OnColumnDisplayIndexChanged");
            Debug.Assert(oldDisplayIndex >= 0 && oldDisplayIndex < Count, "The old DisplayIndex should be valid");

            // Update the display index mapping for all affected columns.
            var columnIndex = DisplayIndexMap[oldDisplayIndex];
            DisplayIndexMap.RemoveAt(oldDisplayIndex);
            DisplayIndexMap.Insert(newDisplayIndex, columnIndex);

            // Update the display index of other columns.
            if (newDisplayIndex < oldDisplayIndex)
                // DisplayIndex decreased. All columns with DisplayIndex >= newDisplayIndex and < oldDisplayIndex
                // get their DisplayIndex incremented.
                for (var i = newDisplayIndex + 1; i <= oldDisplayIndex; i++)
                    ColumnFromDisplayIndex(i).DisplayIndex++;
            else
                // DisplayIndex increased. All columns with DisplayIndex <= newDisplayIndex and > oldDisplayIndex get their DisplayIndex decremented.
                for (var i = oldDisplayIndex; i < newDisplayIndex; i++)
                    ColumnFromDisplayIndex(i).DisplayIndex--;

            Debug_VerifyDisplayIndexMap();

            DataGridOwner.UpdateColumnsOnVirtualizedCellInfoCollections(NotifyCollectionChangedAction.Move,
                oldDisplayIndex, null, newDisplayIndex);
        }
        finally
        {
            IsUpdatingDisplayIndex = false;
        }
    }

    private void UpdateDisplayIndexForMovedColumn(int oldColumnIndex, int newColumnIndex)
    {
        var displayIndex = RemoveFromDisplayIndexMap(oldColumnIndex);
        InsertInDisplayIndexMap(displayIndex, newColumnIndex);
        DataGridOwner.UpdateColumnsOnVirtualizedCellInfoCollections(NotifyCollectionChangedAction.Move, oldColumnIndex,
            null, newColumnIndex);
    }

    private void UpdateDisplayIndexForNewColumns(IList newColumns, int startingIndex)
    {
        DataGridColumn column;
        int newDisplayIndex, columnIndex;

        Debug.Assert(
            newColumns.Count == 1,
            "This derives from ObservableCollection; it is impossible to add multiple columns at once");
        Debug.Assert(!IsUpdatingDisplayIndex, "We don't add new columns as part of a display index update operation");

        try
        {
            IsUpdatingDisplayIndex = true;

            // Set the display index of the new columns and add them to the DisplayIndexMap
            column = (DataGridColumn)newColumns[0];
            columnIndex = startingIndex;

            newDisplayIndex = CoerceDefaultDisplayIndex(column, columnIndex);

            // Inserting the column in the map means that all columns with display index >= the new column's display index
            // were given a higher display index.  This is perfect, except that the column indices have changed due to the insert
            // in the column collection.  We need to iterate over the column indices and increment them appropriately.  We also
            // need to give each changed column a new display index.
            InsertInDisplayIndexMap(newDisplayIndex, columnIndex);

            for (var i = 0; i < DisplayIndexMap.Count; i++)
                if (i > newDisplayIndex)
                {
                    // All columns with DisplayIndex higher than the newly inserted columns
                    // need to have their DisplayIndex adiusted.
                    column = ColumnFromDisplayIndex(i);
                    column.DisplayIndex++;
                }

            Debug_VerifyDisplayIndexMap();

            DataGridOwner.UpdateColumnsOnVirtualizedCellInfoCollections(NotifyCollectionChangedAction.Add, -1, null,
                newDisplayIndex);
        }
        finally
        {
            IsUpdatingDisplayIndex = false;
        }
    }

    // This method is called in first DataGrid measure call
    // It needs to populate DisplayIndexMap and validate the DisplayIndex of all columns
    internal void InitializeDisplayIndexMap()
    {
        var resultIndex = -1;
        InitializeDisplayIndexMap(null, -1, out resultIndex);
    }

    private void InitializeDisplayIndexMap(DataGridColumn changingColumn, int oldDisplayIndex,
        out int resultDisplayIndex)
    {
        resultDisplayIndex = oldDisplayIndex;
        if (DisplayIndexMapInitialized) return;

        DisplayIndexMapInitialized = true;

        Debug.Assert(DisplayIndexMap.Count == 0, "DisplayIndexMap should be empty until first measure call.");
        var columnCount = Count;
        Dictionary<int, int> assignedDisplayIndexMap = new(); // <DisplayIndex, ColumnIndex>

        if (changingColumn != null && oldDisplayIndex >= columnCount)
            throw new ArgumentOutOfRangeException("displayIndex", oldDisplayIndex,
                SR.Format(SR.DataGrid_ColumnDisplayIndexOutOfRange, changingColumn.Header));

        // First loop:
        // 1. Validate all columns DisplayIndex
        // 2. Add columns with DisplayIndex!=default to the assignedDisplayIndexMap
        for (var columnIndex = 0; columnIndex < columnCount; columnIndex++)
        {
            var currentColumn = this[columnIndex];
            var currentColumnDisplayIndex = currentColumn.DisplayIndex;

            ValidateDisplayIndex(currentColumn, currentColumnDisplayIndex);

            if (currentColumn == changingColumn) currentColumnDisplayIndex = oldDisplayIndex;

            if (currentColumnDisplayIndex >= 0)
            {
                if (assignedDisplayIndexMap.ContainsKey(currentColumnDisplayIndex))
                    throw new ArgumentException(SR.DataGrid_DuplicateDisplayIndex);

                assignedDisplayIndexMap.Add(currentColumnDisplayIndex, columnIndex);
            }
        }

        // Second loop:
        // Assign DisplayIndex to the columns with default values
        var nextAvailableColumnIndex = 0;
        for (var columnIndex = 0; columnIndex < columnCount; columnIndex++)
        {
            var currentColumn = this[columnIndex];
            var currentColumnDisplayIndex = currentColumn.DisplayIndex;
            var hasDefaultDisplayIndex =
                DataGridHelper.IsDefaultValue(currentColumn, DataGridColumn.DisplayIndexProperty);
            if (currentColumn == changingColumn)
            {
                if (oldDisplayIndex == -1) hasDefaultDisplayIndex = true;
                currentColumnDisplayIndex = oldDisplayIndex;
            }

            if (hasDefaultDisplayIndex)
            {
                while (assignedDisplayIndexMap.ContainsKey(nextAvailableColumnIndex)) nextAvailableColumnIndex++;

                CoerceDefaultDisplayIndex(currentColumn, nextAvailableColumnIndex);
                assignedDisplayIndexMap.Add(nextAvailableColumnIndex, columnIndex);
                if (currentColumn == changingColumn) resultDisplayIndex = nextAvailableColumnIndex;
                nextAvailableColumnIndex++;
            }
        }

        // Third loop:
        // Copy generated assignedDisplayIndexMap into DisplayIndexMap
        for (var displayIndex = 0; displayIndex < columnCount; displayIndex++)
        {
            Debug.Assert(assignedDisplayIndexMap.ContainsKey(displayIndex));
            DisplayIndexMap.Add(assignedDisplayIndexMap[displayIndex]);
        }
    }

    private void UpdateDisplayIndexForRemovedColumns(IList oldColumns, int startingIndex)
    {
        DataGridColumn column;
        Debug.Assert(
            oldColumns.Count == 1,
            "This derives from ObservableCollection; it is impossible to remove multiple columns at once");
        Debug.Assert(!IsUpdatingDisplayIndex, "We don't remove columns as part of a display index update operation");

        try
        {
            IsUpdatingDisplayIndex = true;
            Debug.Assert(DisplayIndexMap.Count > Count,
                "Columns were just removed: the display index map shouldn't have yet been updated");

            var removedDisplayIndex = RemoveFromDisplayIndexMap(startingIndex);

            // Removing the column in the map means that all columns with display index >= the new column's display index
            // were given a lower display index.  This is perfect, except that the column indices have changed due to the insert
            // in the column collection.  We need to iterate over the column indices and decrement them appropriately.  We also
            // need to give each changed column a new display index.
            for (var i = 0; i < DisplayIndexMap.Count; i++)
                if (i >= removedDisplayIndex)
                {
                    // All columns with DisplayIndex higher than the newly deleted columns need to have their DisplayIndex adiusted
                    // (we use >= because a column will have been decremented to have the same display index as the deleted column).
                    column = ColumnFromDisplayIndex(i);
                    column.DisplayIndex--;
                }

            Debug_VerifyDisplayIndexMap();

            DataGridOwner.UpdateColumnsOnVirtualizedCellInfoCollections(NotifyCollectionChangedAction.Remove,
                removedDisplayIndex, (DataGridColumn)oldColumns[0], -1);
        }
        finally
        {
            IsUpdatingDisplayIndex = false;
        }
    }

    private void UpdateDisplayIndexForReplacedColumn(IList oldColumns, IList newColumns)
    {
        if (oldColumns != null && oldColumns.Count > 0 && newColumns != null && newColumns.Count > 0)
        {
            Debug.Assert(oldColumns.Count == 1 && newColumns.Count == 1,
                "Multi replace isn't possible with ObservableCollection");
            var oldColumn = (DataGridColumn)oldColumns[0];
            var newColumn = (DataGridColumn)newColumns[0];

            if (oldColumn != null && newColumn != null)
            {
                var newDisplayIndex = CoerceDefaultDisplayIndex(newColumn);

                if (oldColumn.DisplayIndex != newDisplayIndex)
                    // Update the display index of other columns to adjust for that of the new one.
                    UpdateDisplayIndexForChangedColumn(oldColumn.DisplayIndex, newDisplayIndex);

                DataGridOwner.UpdateColumnsOnVirtualizedCellInfoCollections(NotifyCollectionChangedAction.Replace,
                    newDisplayIndex, oldColumn, newDisplayIndex);
            }
        }
    }

    private void ClearDisplayIndex(IList oldColumns, IList newColumns)
    {
        if (oldColumns != null)
            try
            {
                _isClearingDisplayIndex = true;
                var count = oldColumns.Count;
                for (var i = 0; i < count; i++)
                {
                    var column = (DataGridColumn)oldColumns[i];

                    // Only clear the old column's index if its not in newColumns
                    if (newColumns != null && newColumns.Contains(column)) continue;

                    column.ClearValue(DataGridColumn.DisplayIndexProperty);
                }
            }
            finally
            {
                _isClearingDisplayIndex = false;
            }
    }

    private bool IsDisplayIndexValid(DataGridColumn column, int displayIndex, bool isAdding)
    {
        // -1 is legal only as a default value
        if (displayIndex == -1 && DataGridHelper.IsDefaultValue(column, DataGridColumn.DisplayIndexProperty))
            return true;

        // If we're adding a column the count will soon be increased by one -- so a DisplayIndex == Count is ok.
        return displayIndex >= 0 && (isAdding ? displayIndex <= Count : displayIndex < Count);
    }

    private void InsertInDisplayIndexMap(int newDisplayIndex, int columnIndex)
    {
        DisplayIndexMap.Insert(newDisplayIndex, columnIndex);

        for (var i = 0; i < DisplayIndexMap.Count; i++)
            if (DisplayIndexMap[i] >= columnIndex && i != newDisplayIndex)
                // These are columns that are after the inserted item in the column collection; we have to adiust
                // to account for the shifted column index.
                DisplayIndexMap[i]++;
    }

    private int RemoveFromDisplayIndexMap(int columnIndex)
    {
        var removedDisplayIndex = DisplayIndexMap.IndexOf(columnIndex);
        Debug.Assert(removedDisplayIndex >= 0);

        DisplayIndexMap.RemoveAt(removedDisplayIndex);

        for (var i = 0; i < DisplayIndexMap.Count; i++)
            if (DisplayIndexMap[i] >= columnIndex)
                // These are columns that are after the removed item in the column collection; we have to adiust
                // to account for the shifted column index.
                DisplayIndexMap[i]--;

        return removedDisplayIndex;
    }

    internal void ValidateDisplayIndex(DataGridColumn column, int displayIndex)
    {
        ValidateDisplayIndex(column, displayIndex, false);
    }

    internal void ValidateDisplayIndex(DataGridColumn column, int displayIndex, bool isAdding)
    {
        if (!IsDisplayIndexValid(column, displayIndex, isAdding))
            throw new ArgumentOutOfRangeException(nameof(displayIndex), displayIndex,
                SR.Format(SR.DataGrid_ColumnDisplayIndexOutOfRange, column.Header));
    }

    [Conditional("DEBUG")]
    private void Debug_VerifyDisplayIndexMap()
    {
        Debug.Assert(Count == DisplayIndexMap.Count, "Display Index map is of the wrong size");
        for (var i = 0; i < DisplayIndexMap.Count; i++)
        {
            Debug.Assert(DisplayIndexMap[i] >= 0 && DisplayIndexMap[i] < Count,
                "DisplayIndex map entry doesn't point to a valid column");
            Debug.Assert(ColumnFromDisplayIndex(i).DisplayIndex == i, "DisplayIndex map doesn't match column indices");
        }
    }


    private void OnDataGridFrozenColumnCountChanged(int oldFrozenCount, int newFrozenCount)
    {
        if (newFrozenCount > oldFrozenCount)
        {
            var columnCount = Math.Min(newFrozenCount, Count);
            for (var i = oldFrozenCount; i < columnCount; i++) ColumnFromDisplayIndex(i).IsFrozen = true;
        }
        else
        {
            var columnCount = Math.Min(oldFrozenCount, Count);
            for (var i = newFrozenCount; i < columnCount; i++) ColumnFromDisplayIndex(i).IsFrozen = false;
        }
    }


    private bool HasVisibleStarColumnsInternal(DataGridColumn ignoredColumn, out double perStarWidth)
    {
        var hasStarColumns = false;
        perStarWidth = 0.0;
        foreach (var column in this)
        {
            if (column == ignoredColumn ||
                !column.IsVisible)
                continue;

            var width = column.Width;
            if (width.IsStar)
            {
                hasStarColumns = true;
                if (!DoubleUtil.AreClose(width.Value, 0.0) &&
                    !DoubleUtil.AreClose(width.DesiredValue, 0.0))
                {
                    perStarWidth = width.DesiredValue / width.Value;
                    break;
                }
            }
        }

        return hasStarColumns;
    }

    private bool HasVisibleStarColumnsInternal(out double perStarWidth)
    {
        return HasVisibleStarColumnsInternal(null, out perStarWidth);
    }

    private bool HasVisibleStarColumnsInternal(DataGridColumn ignoredColumn)
    {
        return HasVisibleStarColumnsInternal(ignoredColumn, out var perStarWidth);
    }

    internal void InvalidateHasVisibleStarColumns()
    {
        HasVisibleStarColumns = HasVisibleStarColumnsInternal(null);
    }

    private void RecomputeStarColumnWidths()
    {
        var totalDisplaySpace = DataGridOwner.GetViewportWidthForColumns();
        var nonStarSpace = 0.0;
        foreach (var column in this)
        {
            var width = column.Width;
            if (column.IsVisible && !width.IsStar) nonStarSpace += width.DisplayValue;
        }

        if (double.IsNaN(nonStarSpace)) return;

        ComputeStarColumnWidths(totalDisplaySpace - nonStarSpace);
    }

    private double ComputeStarColumnWidths(double availableStarSpace)
    {
        Debug.Assert(
            !double.IsNaN(availableStarSpace) && !double.IsNegativeInfinity(availableStarSpace),
            "availableStarSpace is not valid");

        List<DataGridColumn> unResolvedColumns = new();
        List<DataGridColumn> partialResolvedColumns = new();
        var totalFactors = 0.0;
        var totalMinWidths = 0.0;
        var totalMaxWidths = 0.0;
        var utilizedStarSpace = 0.0;

        // Accumulate all the star columns into unResolvedColumns in the beginning
        foreach (var column in this)
        {
            var width = column.Width;
            if (column.IsVisible && width.IsStar)
            {
                unResolvedColumns.Add(column);
                totalFactors += width.Value;
                totalMinWidths += column.MinWidth;
                totalMaxWidths += column.MaxWidth;
            }
        }

        if (DoubleUtil.LessThan(availableStarSpace, totalMinWidths)) availableStarSpace = totalMinWidths;

        if (DoubleUtil.GreaterThan(availableStarSpace, totalMaxWidths)) availableStarSpace = totalMaxWidths;

        while (unResolvedColumns.Count > 0)
        {
            var starValue = availableStarSpace / totalFactors;

            // Find all the columns whose star share is less than thier min width and move such columns
            // into partialResolvedColumns giving them atleast the minwidth and there by reducing the availableSpace and totalFactors
            for (int i = 0, count = unResolvedColumns.Count; i < count; i++)
            {
                var column = unResolvedColumns[i];
                var width = column.Width;

                var columnMinWidth = column.MinWidth;
                var starColumnWidth = availableStarSpace * width.Value / totalFactors;

                if (DoubleUtil.GreaterThan(columnMinWidth, starColumnWidth))
                {
                    availableStarSpace = Math.Max(0.0, availableStarSpace - columnMinWidth);
                    totalFactors -= width.Value;
                    unResolvedColumns.RemoveAt(i);
                    i--;
                    count--;
                    partialResolvedColumns.Add(column);
                }
            }

            // With the remaining space determine in any columns star share is more than maxwidth.
            // If such columns are found give them their max width and remove them from unResolvedColumns
            // there by reducing the availablespace and totalfactors. If such column is found, the remaining columns are to be recomputed
            var iterationRequired = false;
            for (int i = 0, count = unResolvedColumns.Count; i < count; i++)
            {
                var column = unResolvedColumns[i];
                var width = column.Width;

                var columnMaxWidth = column.MaxWidth;
                var starColumnWidth = availableStarSpace * width.Value / totalFactors;

                if (DoubleUtil.LessThan(columnMaxWidth, starColumnWidth))
                {
                    iterationRequired = true;
                    unResolvedColumns.RemoveAt(i);
                    availableStarSpace -= columnMaxWidth;
                    utilizedStarSpace += columnMaxWidth;
                    totalFactors -= width.Value;
                    column.UpdateWidthForStarColumn(columnMaxWidth, starValue * width.Value, width.Value);
                    break;
                }
            }

            // If it was determined by the previous step that another iteration is needed
            // then move all the partialResolvedColumns back to unResolvedColumns and there by
            // restoring availablespace and totalfactors.
            // If another iteration is not needed then allocate min widths to all columns in
            // partial resolved columns and star share to all unresolved columns there by
            // ending the loop
            if (iterationRequired)
            {
                for (int i = 0, count = partialResolvedColumns.Count; i < count; i++)
                {
                    var column = partialResolvedColumns[i];

                    unResolvedColumns.Add(column);
                    availableStarSpace += column.MinWidth;
                    totalFactors += column.Width.Value;
                }

                partialResolvedColumns.Clear();
            }
            else
            {
                for (int i = 0, count = partialResolvedColumns.Count; i < count; i++)
                {
                    var column = partialResolvedColumns[i];
                    var width = column.Width;
                    var columnMinWidth = column.MinWidth;
                    column.UpdateWidthForStarColumn(columnMinWidth, width.Value * starValue, width.Value);
                    utilizedStarSpace += columnMinWidth;
                }

                partialResolvedColumns.Clear();
                for (int i = 0, count = unResolvedColumns.Count; i < count; i++)
                {
                    var column = unResolvedColumns[i];
                    var width = column.Width;
                    var starColumnWidth = availableStarSpace * width.Value / totalFactors;
                    column.UpdateWidthForStarColumn(starColumnWidth, width.Value * starValue, width.Value);
                    utilizedStarSpace += starColumnWidth;
                }

                unResolvedColumns.Clear();
            }
        }

        return utilizedStarSpace;
    }


    private void OnCellsPanelHorizontalOffsetChanged(DependencyPropertyChangedEventArgs e)
    {
        InvalidateColumnRealization(false);

        // Change in CellsPanelOffset width has an opposite effect on Column
        // width distribution. Hence widthChange is (oldvalue - newvalue)
        var totalAvailableWidth = DataGridOwner.GetViewportWidthForColumns();
        RedistributeColumnWidthsOnAvailableSpaceChange((double)e.OldValue - (double)e.NewValue, totalAvailableWidth);
    }

    internal void InvalidateAverageColumnWidth()
    {
        _averageColumnWidth = null;

        // changing a column width should also invalidate the maximum desired
        // size of the row presenter
        var vsp = DataGridOwner == null ? null : DataGridOwner.InternalItemsHost as VirtualizingStackPanel;
        vsp?.ResetMaximumDesiredSize();
    }

    private double ComputeAverageColumnWidth()
    {
        var eligibleDisplayValue = 0.0;
        var totalFactors = 0;
        foreach (var column in this)
        {
            var width = column.Width;
            if (column.IsVisible && !double.IsNaN(width.DisplayValue))
            {
                eligibleDisplayValue += width.DisplayValue;
                totalFactors++;
            }
        }

        if (totalFactors != 0) return eligibleDisplayValue / totalFactors;

        return 0.0;
    }

    internal void InvalidateColumnWidthsComputation()
    {
        if (ColumnWidthsComputationPending) return;

        DataGridOwner.Dispatcher.BeginInvoke(new DispatcherOperationCallback(ComputeColumnWidths),
            DispatcherPriority.Render, this);
        ColumnWidthsComputationPending = true;
    }

    private object ComputeColumnWidths(object arg)
    {
        ComputeColumnWidths();
        DataGridOwner.NotifyPropertyChanged(
            DataGridOwner,
            "DelayedColumnWidthComputation",
            new DependencyPropertyChangedEventArgs(),
            DataGridNotificationTarget.CellsPresenter | DataGridNotificationTarget.ColumnHeadersPresenter);
        return null;
    }

    private void ComputeColumnWidths()
    {
        if (HasVisibleStarColumns)
        {
            InitializeColumnDisplayValues();
            DistributeSpaceAmongColumns(DataGridOwner.GetViewportWidthForColumns());
        }
        else
        {
            ExpandAllColumnWidthsToDesiredValue();
        }

        if (RefreshAutoWidthColumns)
        {
            foreach (var column in this)
                if (column.Width.IsAuto)
                    // This operation resets desired and display widths to 0.0.
                    column.Width = DataGridLength.Auto;

            RefreshAutoWidthColumns = false;
        }

        ColumnWidthsComputationPending = false;
    }

    private void InitializeColumnDisplayValues()
    {
        foreach (var column in this)
        {
            if (!column.IsVisible) continue;

            var width = column.Width;
            if (!width.IsStar)
            {
                var minWidth = column.MinWidth;
                var displayValue = DataGridHelper.CoerceToMinMax(
                    double.IsNaN(width.DesiredValue) ? minWidth : width.DesiredValue, minWidth, column.MaxWidth);
                if (!DoubleUtil.AreClose(width.DisplayValue, displayValue))
                    column.SetWidthInternal(new DataGridLength(width.Value, width.UnitType, width.DesiredValue,
                        displayValue));
            }
        }
    }

    internal void RedistributeColumnWidthsOnMinWidthChangeOfColumn(DataGridColumn changedColumn, double oldMinWidth)
    {
        if (ColumnWidthsComputationPending) return;

        var width = changedColumn.Width;
        var minWidth = changedColumn.MinWidth;
        if (DoubleUtil.GreaterThan(minWidth, width.DisplayValue))
        {
            if (HasVisibleStarColumns) TakeAwayWidthFromColumns(changedColumn, minWidth - width.DisplayValue, false);

            changedColumn.SetWidthInternal(
                new DataGridLength(width.Value, width.UnitType, width.DesiredValue, minWidth));
        }
        else if (DoubleUtil.LessThan(minWidth, oldMinWidth))
        {
            if (width.IsStar)
            {
                if (DoubleUtil.AreClose(width.DisplayValue, oldMinWidth))
                    GiveAwayWidthToColumns(changedColumn, oldMinWidth - minWidth, true);
            }
            else if (DoubleUtil.GreaterThan(oldMinWidth, width.DesiredValue))
            {
                var displayValue = Math.Max(width.DesiredValue, minWidth);
                if (HasVisibleStarColumns) GiveAwayWidthToColumns(changedColumn, oldMinWidth - displayValue);

                changedColumn.SetWidthInternal(new DataGridLength(width.Value, width.UnitType, width.DesiredValue,
                    displayValue));
            }
        }
    }

    internal void RedistributeColumnWidthsOnMaxWidthChangeOfColumn(DataGridColumn changedColumn, double oldMaxWidth)
    {
        if (ColumnWidthsComputationPending) return;

        var width = changedColumn.Width;
        var maxWidth = changedColumn.MaxWidth;
        if (DoubleUtil.LessThan(maxWidth, width.DisplayValue))
        {
            if (HasVisibleStarColumns) GiveAwayWidthToColumns(changedColumn, width.DisplayValue - maxWidth);

            changedColumn.SetWidthInternal(
                new DataGridLength(width.Value, width.UnitType, width.DesiredValue, maxWidth));
        }
        else if (DoubleUtil.GreaterThan(maxWidth, oldMaxWidth))
        {
            if (width.IsStar)
            {
                RecomputeStarColumnWidths();
            }
            else if (DoubleUtil.LessThan(oldMaxWidth, width.DesiredValue))
            {
                var displayValue = Math.Min(width.DesiredValue, maxWidth);
                if (HasVisibleStarColumns)
                {
                    var leftOverSpace = TakeAwayWidthFromUnusedSpace(false, displayValue - oldMaxWidth);
                    leftOverSpace = TakeAwayWidthFromStarColumns(changedColumn, leftOverSpace);
                    displayValue -= leftOverSpace;
                }

                changedColumn.SetWidthInternal(new DataGridLength(width.Value, width.UnitType, width.DesiredValue,
                    displayValue));
            }
        }
    }

    internal void RedistributeColumnWidthsOnWidthChangeOfColumn(DataGridColumn changedColumn, DataGridLength oldWidth)
    {
        if (ColumnWidthsComputationPending) return;

        var width = changedColumn.Width;
        var hasStarColumns = HasVisibleStarColumns;
        if (oldWidth.IsStar && !width.IsStar && !hasStarColumns)
        {
            ExpandAllColumnWidthsToDesiredValue();
        }
        else if (width.IsStar && !oldWidth.IsStar)
        {
            if (!HasVisibleStarColumnsInternal(changedColumn))
            {
                ComputeColumnWidths();
            }
            else
            {
                var minWidth = changedColumn.MinWidth;
                var leftOverSpace = GiveAwayWidthToNonStarColumns(null, oldWidth.DisplayValue - minWidth);
                changedColumn.SetWidthInternal(new DataGridLength(width.Value, width.UnitType, width.DesiredValue,
                    minWidth + leftOverSpace));
                RecomputeStarColumnWidths();
            }
        }
        else if (width.IsStar && oldWidth.IsStar)
        {
            RecomputeStarColumnWidths();
        }
        else if (hasStarColumns)
        {
            RedistributeColumnWidthsOnNonStarWidthChange(
                changedColumn,
                oldWidth);
        }
    }

    internal void RedistributeColumnWidthsOnAvailableSpaceChange(double availableSpaceChange,
        double newTotalAvailableSpace)
    {
        if (!ColumnWidthsComputationPending && HasVisibleStarColumns)
        {
            if (DoubleUtil.GreaterThanZero(availableSpaceChange))
                GiveAwayWidthToColumns(null, availableSpaceChange);
            else if (DoubleUtil.LessThan(availableSpaceChange, 0.0))
                TakeAwayWidthFromColumns(null, Math.Abs(availableSpaceChange), false, newTotalAvailableSpace);
        }
    }

    private void ExpandAllColumnWidthsToDesiredValue()
    {
        foreach (var column in this)
        {
            if (!column.IsVisible) continue;

            var width = column.Width;
            var maxWidth = column.MaxWidth;
            if (DoubleUtil.GreaterThan(width.DesiredValue, width.DisplayValue) &&
                !DoubleUtil.AreClose(width.DisplayValue, maxWidth))
                column.SetWidthInternal(new DataGridLength(width.Value, width.UnitType, width.DesiredValue,
                    Math.Min(width.DesiredValue, maxWidth)));
        }
    }

    private void RedistributeColumnWidthsOnNonStarWidthChange(DataGridColumn changedColumn, DataGridLength oldWidth)
    {
        var width = changedColumn.Width;
        if (DoubleUtil.GreaterThan(width.DesiredValue, oldWidth.DisplayValue))
        {
            var nonRetrievableSpace = TakeAwayWidthFromColumns(changedColumn,
                width.DesiredValue - oldWidth.DisplayValue, changedColumn != null);
            if (DoubleUtil.GreaterThanZero(nonRetrievableSpace))
                changedColumn.SetWidthInternal(new DataGridLength(
                    width.Value,
                    width.UnitType,
                    width.DesiredValue,
                    Math.Max(width.DisplayValue - nonRetrievableSpace, changedColumn.MinWidth)));
        }
        else if (DoubleUtil.LessThan(width.DesiredValue, oldWidth.DisplayValue))
        {
            var newDesiredValue =
                DataGridHelper.CoerceToMinMax(width.DesiredValue, changedColumn.MinWidth, changedColumn.MaxWidth);
            GiveAwayWidthToColumns(changedColumn, oldWidth.DisplayValue - newDesiredValue);
        }
    }

    private void DistributeSpaceAmongColumns(double availableSpace)
    {
        var sumOfMinWidths = 0.0;
        var sumOfMaxWidths = 0.0;
        var sumOfStarMinWidths = 0.0;
        foreach (var column in this)
        {
            if (!column.IsVisible) continue;

            sumOfMinWidths += column.MinWidth;
            sumOfMaxWidths += column.MaxWidth;
            if (column.Width.IsStar) sumOfStarMinWidths += column.MinWidth;
        }

        if (DoubleUtil.LessThan(availableSpace, sumOfMinWidths)) availableSpace = sumOfMinWidths;

        if (DoubleUtil.GreaterThan(availableSpace, sumOfMaxWidths)) availableSpace = sumOfMaxWidths;

        var nonStarSpaceLeftOver = DistributeSpaceAmongNonStarColumns(availableSpace - sumOfStarMinWidths);

        ComputeStarColumnWidths(sumOfStarMinWidths + nonStarSpaceLeftOver);
    }

    private double DistributeSpaceAmongNonStarColumns(double availableSpace)
    {
        var requiredSpace = 0.0;
        foreach (var column in this)
        {
            var width = column.Width;
            if (!column.IsVisible ||
                width.IsStar)
                continue;

            requiredSpace += width.DisplayValue;
        }

        if (DoubleUtil.LessThan(availableSpace, requiredSpace))
        {
            var spaceDeficit = requiredSpace - availableSpace;
            TakeAwayWidthFromNonStarColumns(null, spaceDeficit);
        }

        return Math.Max(availableSpace - requiredSpace, 0.0);
    }


    internal void OnColumnResizeStarted()
    {
        _originalWidthsForResize = new Dictionary<DataGridColumn, DataGridLength>();
        foreach (var column in this) _originalWidthsForResize[column] = column.Width;
    }

    internal void OnColumnResizeCompleted(bool cancel)
    {
        if (cancel && _originalWidthsForResize != null)
            foreach (var column in this)
                if (_originalWidthsForResize.ContainsKey(column))
                    column.Width = _originalWidthsForResize[column];

        _originalWidthsForResize = null;
    }

    internal void RecomputeColumnWidthsOnColumnResize(DataGridColumn resizingColumn, double horizontalChange,
        bool retainAuto)
    {
        var resizingColumnWidth = resizingColumn.Width;
        var expectedRezingColumnWidth = resizingColumnWidth.DisplayValue + horizontalChange;

        if (DoubleUtil.LessThan(expectedRezingColumnWidth, resizingColumn.MinWidth))
            horizontalChange = resizingColumn.MinWidth - resizingColumnWidth.DisplayValue;
        else if (DoubleUtil.GreaterThan(expectedRezingColumnWidth, resizingColumn.MaxWidth))
            horizontalChange = resizingColumn.MaxWidth - resizingColumnWidth.DisplayValue;

        var resizingColumnIndex = resizingColumn.DisplayIndex;

        if (DoubleUtil.GreaterThanZero(horizontalChange))
            RecomputeColumnWidthsOnColumnPositiveResize(horizontalChange, resizingColumnIndex, retainAuto);
        else if (DoubleUtil.LessThan(horizontalChange, 0.0))
            RecomputeColumnWidthsOnColumnNegativeResize(-horizontalChange, resizingColumnIndex, retainAuto);
    }

    private void RecomputeColumnWidthsOnColumnPositiveResize(
        double horizontalChange,
        int resizingColumnIndex,
        bool retainAuto)
    {
        if (HasVisibleStarColumnsInternal(out var perStarWidth))
        {
            // reuse unused space
            horizontalChange =
                TakeAwayUnusedSpaceOnColumnPositiveResize(horizontalChange, resizingColumnIndex, retainAuto);

            // reducing columns to the right which are greater than the desired size
            horizontalChange =
                RecomputeNonStarColumnWidthsOnColumnPositiveResize(horizontalChange, resizingColumnIndex, retainAuto,
                    true);

            // reducing star columns to right
            horizontalChange =
                RecomputeStarColumnWidthsOnColumnPositiveResize(horizontalChange, resizingColumnIndex, perStarWidth,
                    retainAuto);

            // reducing columns to the right which are greater than the min size
            horizontalChange =
                RecomputeNonStarColumnWidthsOnColumnPositiveResize(horizontalChange, resizingColumnIndex, retainAuto,
                    false);
        }
        else
        {
            var column = ColumnFromDisplayIndex(resizingColumnIndex);
            SetResizedColumnWidth(column, horizontalChange, retainAuto);
        }
    }

    private double RecomputeStarColumnWidthsOnColumnPositiveResize(
        double horizontalChange,
        int resizingColumnIndex,
        double perStarWidth,
        bool retainAuto)
    {
        while (DoubleUtil.GreaterThanZero(horizontalChange))
        {
            var minPerStarExcessRatio = double.PositiveInfinity;
            var rightStarFactors = GetStarFactorsForPositiveResize(resizingColumnIndex + 1, out minPerStarExcessRatio);

            if (DoubleUtil.GreaterThanZero(rightStarFactors))
            {
                horizontalChange = ReallocateStarValuesForPositiveResize(
                    resizingColumnIndex,
                    horizontalChange,
                    minPerStarExcessRatio,
                    rightStarFactors,
                    perStarWidth,
                    retainAuto);

                if (DoubleUtil.IsZero(horizontalChange)) break;
            }
            else
            {
                break;
            }
        }

        return horizontalChange;
    }

    private static bool CanColumnParticipateInResize(DataGridColumn column)
    {
        return column.IsVisible && column.CanUserResize;
    }

    private double GetStarFactorsForPositiveResize(int startIndex, out double minPerStarExcessRatio)
    {
        minPerStarExcessRatio = double.PositiveInfinity;
        var rightStarFactors = 0.0;
        for (int i = startIndex, count = Count; i < count; i++)
        {
            var column = ColumnFromDisplayIndex(i);
            if (!CanColumnParticipateInResize(column)) continue;

            var width = column.Width;
            if (width.IsStar && !DoubleUtil.AreClose(width.Value, 0.0))
                if (DoubleUtil.GreaterThan(width.DisplayValue, column.MinWidth))
                {
                    rightStarFactors += width.Value;
                    var excessRatio = (width.DisplayValue - column.MinWidth) / width.Value;
                    if (DoubleUtil.LessThan(excessRatio, minPerStarExcessRatio)) minPerStarExcessRatio = excessRatio;
                }
        }

        return rightStarFactors;
    }

    private double ReallocateStarValuesForPositiveResize(
        int startIndex,
        double horizontalChange,
        double perStarExcessRatio,
        double totalStarFactors,
        double perStarWidth,
        bool retainAuto)
    {
        var changePerStar = 0.0;
        var horizontalChangeForIteration = 0.0;
        if (DoubleUtil.LessThan(horizontalChange, perStarExcessRatio * totalStarFactors))
        {
            changePerStar = horizontalChange / totalStarFactors;
            horizontalChangeForIteration = horizontalChange;
            horizontalChange = 0.0;
        }
        else
        {
            changePerStar = perStarExcessRatio;
            horizontalChangeForIteration = changePerStar * totalStarFactors;
            horizontalChange -= horizontalChangeForIteration;
        }

        for (int i = startIndex, count = Count; i < count; i++)
        {
            var column = ColumnFromDisplayIndex(i);
            var width = column.Width;
            if (i == startIndex)
            {
                SetResizedColumnWidth(column, horizontalChangeForIteration, retainAuto);
            }
            else if (column.Width.IsStar && CanColumnParticipateInResize(column) &&
                     DoubleUtil.GreaterThan(width.DisplayValue, column.MinWidth))
            {
                var columnDesiredWidth = width.DisplayValue - width.Value * changePerStar;
                column.UpdateWidthForStarColumn(Math.Max(columnDesiredWidth, column.MinWidth), columnDesiredWidth,
                    columnDesiredWidth / perStarWidth);
            }
        }

        return horizontalChange;
    }

    private double RecomputeNonStarColumnWidthsOnColumnPositiveResize(
        double horizontalChange,
        int resizingColumnIndex,
        bool retainAuto,
        bool onlyShrinkToDesiredWidth)
    {
        if (DoubleUtil.GreaterThanZero(horizontalChange))
        {
            var totalExcessWidth = 0.0;
            var iterationNeeded = true;
            for (var i = Count - 1; iterationNeeded && i > resizingColumnIndex; i--)
            {
                var column = ColumnFromDisplayIndex(i);
                if (!CanColumnParticipateInResize(column)) continue;

                var width = column.Width;
                var columnExcessWidth = onlyShrinkToDesiredWidth
                    ? width.DisplayValue - Math.Max(width.DesiredValue, column.MinWidth)
                    : width.DisplayValue - column.MinWidth;

                if (!width.IsStar &&
                    DoubleUtil.GreaterThanZero(columnExcessWidth))
                {
                    if (DoubleUtil.GreaterThanOrClose(totalExcessWidth + columnExcessWidth, horizontalChange))
                    {
                        columnExcessWidth = horizontalChange - totalExcessWidth;
                        iterationNeeded = false;
                    }

                    column.SetWidthInternal(new DataGridLength(width.Value, width.UnitType, width.DesiredValue,
                        width.DisplayValue - columnExcessWidth));
                    totalExcessWidth += columnExcessWidth;
                }
            }

            if (DoubleUtil.GreaterThanZero(totalExcessWidth))
            {
                var column = ColumnFromDisplayIndex(resizingColumnIndex);
                SetResizedColumnWidth(column, totalExcessWidth, retainAuto);
                horizontalChange -= totalExcessWidth;
            }
        }

        return horizontalChange;
    }

    private void RecomputeColumnWidthsOnColumnNegativeResize(
        double horizontalChange,
        int resizingColumnIndex,
        bool retainAuto)
    {
        if (HasVisibleStarColumnsInternal(out var perStarWidth))
        {
            // increasing columns to the right which are less than the desired size
            horizontalChange =
                RecomputeNonStarColumnWidthsOnColumnNegativeResize(horizontalChange, resizingColumnIndex, retainAuto,
                    false);

            // increasing star columns to the right
            horizontalChange =
                RecomputeStarColumnWidthsOnColumnNegativeResize(horizontalChange, resizingColumnIndex, perStarWidth,
                    retainAuto);

            // increasing columns to the right which are less than the maximum size
            horizontalChange =
                RecomputeNonStarColumnWidthsOnColumnNegativeResize(horizontalChange, resizingColumnIndex, retainAuto,
                    true);

            if (DoubleUtil.GreaterThanZero(horizontalChange))
            {
                var resizingColumn = ColumnFromDisplayIndex(resizingColumnIndex);
                if (!resizingColumn.Width.IsStar) SetResizedColumnWidth(resizingColumn, -horizontalChange, retainAuto);
            }
        }
        else
        {
            var column = ColumnFromDisplayIndex(resizingColumnIndex);
            SetResizedColumnWidth(column, -horizontalChange, retainAuto);
        }
    }

    private double RecomputeNonStarColumnWidthsOnColumnNegativeResize(
        double horizontalChange,
        int resizingColumnIndex,
        bool retainAuto,
        bool expandBeyondDesiredWidth)
    {
        if (DoubleUtil.GreaterThanZero(horizontalChange))
        {
            var totalLagWidth = 0.0;
            var iterationNeeded = true;
            for (int i = resizingColumnIndex + 1, count = Count; iterationNeeded && i < count; i++)
            {
                var column = ColumnFromDisplayIndex(i);
                if (!CanColumnParticipateInResize(column)) continue;

                var width = column.Width;
                var maxColumnResizeWidth = expandBeyondDesiredWidth
                    ? column.MaxWidth
                    : Math.Min(width.DesiredValue, column.MaxWidth);
                if (!width.IsStar &&
                    DoubleUtil.LessThan(width.DisplayValue, maxColumnResizeWidth))
                {
                    var columnLagWidth = maxColumnResizeWidth - width.DisplayValue;
                    if (DoubleUtil.GreaterThanOrClose(totalLagWidth + columnLagWidth, horizontalChange))
                    {
                        columnLagWidth = horizontalChange - totalLagWidth;
                        iterationNeeded = false;
                    }

                    column.SetWidthInternal(new DataGridLength(width.Value, width.UnitType, width.DesiredValue,
                        width.DisplayValue + columnLagWidth));
                    totalLagWidth += columnLagWidth;
                }
            }

            if (DoubleUtil.GreaterThanZero(totalLagWidth))
            {
                var column = ColumnFromDisplayIndex(resizingColumnIndex);
                SetResizedColumnWidth(column, -totalLagWidth, retainAuto);
                horizontalChange -= totalLagWidth;
            }
        }

        return horizontalChange;
    }

    private double RecomputeStarColumnWidthsOnColumnNegativeResize(
        double horizontalChange,
        int resizingColumnIndex,
        double perStarWidth,
        bool retainAuto)
    {
        while (DoubleUtil.GreaterThanZero(horizontalChange))
        {
            var minPerStarLagRatio = double.PositiveInfinity;
            var rightStarFactors = GetStarFactorsForNegativeResize(resizingColumnIndex + 1, out minPerStarLagRatio);

            if (DoubleUtil.GreaterThanZero(rightStarFactors))
            {
                horizontalChange = ReallocateStarValuesForNegativeResize(
                    resizingColumnIndex,
                    horizontalChange,
                    minPerStarLagRatio,
                    rightStarFactors,
                    perStarWidth,
                    retainAuto);

                if (DoubleUtil.AreClose(horizontalChange, 0.0)) break;
            }
            else
            {
                break;
            }
        }

        return horizontalChange;
    }

    private double GetStarFactorsForNegativeResize(int startIndex, out double minPerStarLagRatio)
    {
        minPerStarLagRatio = double.PositiveInfinity;
        var rightStarFactors = 0.0;
        for (int i = startIndex, count = Count; i < count; i++)
        {
            var column = ColumnFromDisplayIndex(i);
            if (!CanColumnParticipateInResize(column)) continue;

            var width = column.Width;
            if (width.IsStar && !DoubleUtil.AreClose(width.Value, 0.0))
                if (DoubleUtil.LessThan(width.DisplayValue, column.MaxWidth))
                {
                    rightStarFactors += width.Value;
                    var lagRatio = (column.MaxWidth - width.DisplayValue) / width.Value;
                    if (DoubleUtil.LessThan(lagRatio, minPerStarLagRatio)) minPerStarLagRatio = lagRatio;
                }
        }

        return rightStarFactors;
    }

    private double ReallocateStarValuesForNegativeResize(
        int startIndex,
        double horizontalChange,
        double perStarLagRatio,
        double totalStarFactors,
        double perStarWidth,
        bool retainAuto)
    {
        var changePerStar = 0.0;
        var horizontalChangeForIteration = 0.0;
        if (DoubleUtil.LessThan(horizontalChange, perStarLagRatio * totalStarFactors))
        {
            changePerStar = horizontalChange / totalStarFactors;
            horizontalChangeForIteration = horizontalChange;
            horizontalChange = 0.0;
        }
        else
        {
            changePerStar = perStarLagRatio;
            horizontalChangeForIteration = changePerStar * totalStarFactors;
            horizontalChange -= horizontalChangeForIteration;
        }

        for (int i = startIndex, count = Count; i < count; i++)
        {
            var column = ColumnFromDisplayIndex(i);
            var width = column.Width;
            if (i == startIndex)
            {
                SetResizedColumnWidth(column, -horizontalChangeForIteration, retainAuto);
            }
            else if (column.Width.IsStar && CanColumnParticipateInResize(column) &&
                     DoubleUtil.LessThan(width.DisplayValue, column.MaxWidth))
            {
                var columnDesiredWidth = width.DisplayValue + width.Value * changePerStar;
                column.UpdateWidthForStarColumn(Math.Min(columnDesiredWidth, column.MaxWidth), columnDesiredWidth,
                    columnDesiredWidth / perStarWidth);
            }
        }

        return horizontalChange;
    }

    private static void SetResizedColumnWidth(DataGridColumn column, double widthDelta, bool retainAuto)
    {
        var width = column.Width;
        var columnDisplayWidth =
            DataGridHelper.CoerceToMinMax(width.DisplayValue + widthDelta, column.MinWidth, column.MaxWidth);

        if (width.IsStar)
        {
            var starValue = width.DesiredValue / width.Value;
            column.UpdateWidthForStarColumn(columnDisplayWidth, columnDisplayWidth, columnDisplayWidth / starValue);
        }
        else if (!width.IsAbsolute && retainAuto)
        {
            column.SetWidthInternal(new DataGridLength(width.Value, width.UnitType, width.DesiredValue,
                columnDisplayWidth));
        }
        else
        {
            column.SetWidthInternal(new DataGridLength(columnDisplayWidth, DataGridLengthUnitType.Pixel,
                columnDisplayWidth, columnDisplayWidth));
        }
    }


    private double GiveAwayWidthToColumns(DataGridColumn ignoredColumn, double giveAwayWidth)
    {
        return GiveAwayWidthToColumns(ignoredColumn, giveAwayWidth, false);
    }

    private double GiveAwayWidthToColumns(DataGridColumn ignoredColumn, double giveAwayWidth, bool recomputeStars)
    {
        var originalGiveAwayWidth = giveAwayWidth;
        giveAwayWidth =
            GiveAwayWidthToScrollViewerExcess(giveAwayWidth, /*includedInColumnsWidth*/ ignoredColumn != null);
        giveAwayWidth = GiveAwayWidthToNonStarColumns(ignoredColumn, giveAwayWidth);

        if (DoubleUtil.GreaterThanZero(giveAwayWidth) || recomputeStars)
        {
            var sumOfStarDisplayWidths = 0.0;
            var sumOfStarMaxWidths = 0.0;
            var giveAwayWidthIncluded = false;
            foreach (var column in this)
            {
                var width = column.Width;
                if (width.IsStar && column.IsVisible)
                {
                    if (column == ignoredColumn) giveAwayWidthIncluded = true;

                    sumOfStarDisplayWidths += width.DisplayValue;
                    sumOfStarMaxWidths += column.MaxWidth;
                }
            }

            var expectedStarSpace = sumOfStarDisplayWidths;
            if (!giveAwayWidthIncluded)
                expectedStarSpace += giveAwayWidth;
            else if (!DoubleUtil.AreClose(originalGiveAwayWidth, giveAwayWidth))
                expectedStarSpace -= originalGiveAwayWidth - giveAwayWidth;

            var usedStarSpace = ComputeStarColumnWidths(Math.Min(expectedStarSpace, sumOfStarMaxWidths));
            giveAwayWidth = Math.Max(usedStarSpace - expectedStarSpace, 0.0);
        }

        return giveAwayWidth;
    }

    private double GiveAwayWidthToNonStarColumns(DataGridColumn ignoredColumn, double giveAwayWidth)
    {
        while (DoubleUtil.GreaterThanZero(giveAwayWidth))
        {
            var minLagWidth = FindMinimumLaggingWidthOfNonStarColumns(
                ignoredColumn,
                out var countOfParticipatingColumns);

            if (countOfParticipatingColumns == 0) break;

            var minTotalLagWidth = minLagWidth * countOfParticipatingColumns;
            if (DoubleUtil.GreaterThanOrClose(minTotalLagWidth, giveAwayWidth))
            {
                minLagWidth = giveAwayWidth / countOfParticipatingColumns;
                giveAwayWidth = 0.0;
            }
            else
            {
                giveAwayWidth -= minTotalLagWidth;
            }

            GiveAwayWidthToEveryNonStarColumn(ignoredColumn, minLagWidth);
        }

        return giveAwayWidth;
    }

    private double FindMinimumLaggingWidthOfNonStarColumns(
        DataGridColumn ignoredColumn,
        out int countOfParticipatingColumns)
    {
        var minLagWidth = double.PositiveInfinity;
        countOfParticipatingColumns = 0;
        foreach (var column in this)
        {
            if (ignoredColumn == column ||
                !column.IsVisible)
                continue;

            var width = column.Width;
            if (width.IsStar) continue;

            var columnMaxWidth = column.MaxWidth;
            if (DoubleUtil.LessThan(width.DisplayValue, width.DesiredValue) &&
                !DoubleUtil.AreClose(width.DisplayValue, columnMaxWidth))
            {
                countOfParticipatingColumns++;
                var lagWidth = Math.Min(width.DesiredValue, columnMaxWidth) - width.DisplayValue;
                if (DoubleUtil.LessThan(lagWidth, minLagWidth)) minLagWidth = lagWidth;
            }
        }

        return minLagWidth;
    }

    private void GiveAwayWidthToEveryNonStarColumn(DataGridColumn ignoredColumn, double perColumnGiveAwayWidth)
    {
        foreach (var column in this)
        {
            if (ignoredColumn == column ||
                !column.IsVisible)
                continue;

            var width = column.Width;
            if (width.IsStar) continue;

            if (DoubleUtil.LessThan(width.DisplayValue, Math.Min(width.DesiredValue, column.MaxWidth)))
                column.SetWidthInternal(new DataGridLength(width.Value, width.UnitType, width.DesiredValue,
                    width.DisplayValue + perColumnGiveAwayWidth));
        }
    }

    private double GiveAwayWidthToScrollViewerExcess(double giveAwayWidth, bool includedInColumnsWidth)
    {
        var totalSpace = DataGridOwner.GetViewportWidthForColumns();
        var usedSpace = 0.0;
        foreach (var column in this)
            if (column.IsVisible)
                usedSpace += column.Width.DisplayValue;

        if (includedInColumnsWidth)
        {
            if (DoubleUtil.GreaterThan(usedSpace, totalSpace))
            {
                var contributingSpace = usedSpace - totalSpace;
                giveAwayWidth -= Math.Min(contributingSpace, giveAwayWidth);
            }
        }
        else
        {
            // If the giveAwayWidth is not included in columns, then the new
            // giveAwayWidth should be derived the total available space and used space
            giveAwayWidth = Math.Min(giveAwayWidth, Math.Max(0d, totalSpace - usedSpace));
        }

        return giveAwayWidth;
    }


    private double TakeAwayUnusedSpaceOnColumnPositiveResize(double horizontalChange, int resizingColumnIndex,
        bool retainAuto)
    {
        var spaceNeeded = TakeAwayWidthFromUnusedSpace(false, horizontalChange);
        if (DoubleUtil.LessThan(spaceNeeded, horizontalChange))
        {
            var resizingColumn = ColumnFromDisplayIndex(resizingColumnIndex);
            SetResizedColumnWidth(resizingColumn, horizontalChange - spaceNeeded, retainAuto);
        }

        return spaceNeeded;
    }

    private double TakeAwayWidthFromUnusedSpace(bool spaceAlreadyUtilized, double takeAwayWidth,
        double totalAvailableWidth)
    {
        var usedSpace = 0.0;
        foreach (var column in this)
            if (column.IsVisible)
                usedSpace += column.Width.DisplayValue;

        if (spaceAlreadyUtilized)
        {
            if (DoubleUtil.GreaterThanOrClose(totalAvailableWidth, usedSpace)) return 0.0;

            return Math.Min(usedSpace - totalAvailableWidth, takeAwayWidth);
        }

        var unusedSpace = totalAvailableWidth - usedSpace;
        if (DoubleUtil.GreaterThanZero(unusedSpace)) takeAwayWidth = Math.Max(0.0, takeAwayWidth - unusedSpace);

        return takeAwayWidth;
    }

    private double TakeAwayWidthFromUnusedSpace(bool spaceAlreadyUtilized, double takeAwayWidth)
    {
        var totalAvailableWidth = DataGridOwner.GetViewportWidthForColumns();
        if (DoubleUtil.GreaterThanZero(totalAvailableWidth))
            return TakeAwayWidthFromUnusedSpace(spaceAlreadyUtilized, takeAwayWidth, totalAvailableWidth);

        return takeAwayWidth;
    }

    private double TakeAwayWidthFromColumns(DataGridColumn ignoredColumn, double takeAwayWidth,
        bool widthAlreadyUtilized)
    {
        var totalAvailableWidth = DataGridOwner.GetViewportWidthForColumns();
        return TakeAwayWidthFromColumns(ignoredColumn, takeAwayWidth, widthAlreadyUtilized, totalAvailableWidth);
    }

    private double TakeAwayWidthFromColumns(DataGridColumn ignoredColumn, double takeAwayWidth,
        bool widthAlreadyUtilized, double totalAvailableWidth)
    {
        takeAwayWidth = TakeAwayWidthFromUnusedSpace(widthAlreadyUtilized, takeAwayWidth, totalAvailableWidth);

        takeAwayWidth = TakeAwayWidthFromStarColumns(ignoredColumn, takeAwayWidth);

        takeAwayWidth = TakeAwayWidthFromNonStarColumns(ignoredColumn, takeAwayWidth);
        return takeAwayWidth;
    }

    private double TakeAwayWidthFromStarColumns(DataGridColumn ignoredColumn, double takeAwayWidth)
    {
        if (DoubleUtil.GreaterThanZero(takeAwayWidth))
        {
            var sumOfStarDisplayWidths = 0.0;
            var sumOfStarMinWidths = 0.0;
            foreach (var column in this)
            {
                var width = column.Width;
                if (width.IsStar && column.IsVisible)
                {
                    if (column == ignoredColumn) sumOfStarDisplayWidths += takeAwayWidth;

                    sumOfStarDisplayWidths += width.DisplayValue;
                    sumOfStarMinWidths += column.MinWidth;
                }
            }

            var expectedStarSpace = sumOfStarDisplayWidths - takeAwayWidth;
            var usedStarSpace = ComputeStarColumnWidths(Math.Max(expectedStarSpace, sumOfStarMinWidths));
            takeAwayWidth = Math.Max(usedStarSpace - expectedStarSpace, 0.0);
        }

        return takeAwayWidth;
    }

    private double TakeAwayWidthFromNonStarColumns(DataGridColumn ignoredColumn, double takeAwayWidth)
    {
        while (DoubleUtil.GreaterThanZero(takeAwayWidth))
        {
            var minExcessWidth = FindMinimumExcessWidthOfNonStarColumns(
                ignoredColumn,
                out var countOfParticipatingColumns);

            if (countOfParticipatingColumns == 0) break;

            var minTotalExcessWidth = minExcessWidth * countOfParticipatingColumns;
            if (DoubleUtil.GreaterThanOrClose(minTotalExcessWidth, takeAwayWidth))
            {
                minExcessWidth = takeAwayWidth / countOfParticipatingColumns;
                takeAwayWidth = 0.0;
            }
            else
            {
                takeAwayWidth -= minTotalExcessWidth;
            }

            TakeAwayWidthFromEveryNonStarColumn(ignoredColumn, minExcessWidth);
        }

        return takeAwayWidth;
    }

    private double FindMinimumExcessWidthOfNonStarColumns(
        DataGridColumn ignoredColumn,
        out int countOfParticipatingColumns)
    {
        var minExcessWidth = double.PositiveInfinity;
        countOfParticipatingColumns = 0;
        foreach (var column in this)
        {
            if (ignoredColumn == column ||
                !column.IsVisible)
                continue;

            var width = column.Width;
            if (width.IsStar) continue;

            var minWidth = column.MinWidth;
            if (DoubleUtil.GreaterThan(width.DisplayValue, minWidth))
            {
                countOfParticipatingColumns++;
                var excessWidth = width.DisplayValue - minWidth;
                if (DoubleUtil.LessThan(excessWidth, minExcessWidth)) minExcessWidth = excessWidth;
            }
        }

        return minExcessWidth;
    }

    private void TakeAwayWidthFromEveryNonStarColumn(
        DataGridColumn ignoredColumn,
        double perColumnTakeAwayWidth)
    {
        foreach (var column in this)
        {
            if (ignoredColumn == column ||
                !column.IsVisible)
                continue;

            var width = column.Width;
            if (width.IsStar) continue;

            if (DoubleUtil.GreaterThan(width.DisplayValue, column.MinWidth))
                column.SetWidthInternal(new DataGridLength(width.Value, width.UnitType, width.DesiredValue,
                    width.DisplayValue - perColumnTakeAwayWidth));
        }
    }

    internal void InvalidateColumnRealization(bool invalidateForNonVirtualizedRows)
    {
        RebuildRealizedColumnsBlockListForVirtualizedRows = true;
        if (invalidateForNonVirtualizedRows) RebuildRealizedColumnsBlockListForNonVirtualizedRows = true;
    }
}