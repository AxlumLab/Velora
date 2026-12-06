// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;
using System.Collections.Specialized;

namespace System.Windows.Controls;

internal class VirtualizedCellInfoCollection : IList<DataGridCellInfo>
{
    private readonly List<CellRegion> _regions;


    internal VirtualizedCellInfoCollection(DataGrid owner)
    {
        Debug.Assert(owner != null, "owner must not be null.");

        // Only the SelectedCells collection is notified of changes. This could be
        // changed so that the collections in event arguments are also updated.
        Owner = owner;
        _regions = new List<CellRegion>();
    }

    private VirtualizedCellInfoCollection(DataGrid owner, List<CellRegion> regions)
    {
        Debug.Assert(owner != null, "owner must not be null.");

        // Only the SelectedCells collection is notified of changes. This could be
        // changed so that the collections in event arguments are also updated.
        Owner = owner;
        _regions = regions != null ? new List<CellRegion>(regions) : new List<CellRegion>();
        IsReadOnly = true;
    }

    protected bool IsEmpty
    {
        get
        {
            var numRegions = _regions.Count;
            for (var i = 0; i < numRegions; i++)
                if (!_regions[i].IsEmpty)
                    return false;

            return true;
        }
    }


    protected DataGrid Owner { get; }


    public void Add(DataGridCellInfo cell)
    {
        Owner.Dispatcher.VerifyAccess();

        ValidateIsReadOnly();

        if (!IsValidPublicCell(cell)) throw new ArgumentException(SR.SelectedCellsCollection_InvalidItem, nameof(cell));

        if (Contains(cell)) throw new ArgumentException(SR.SelectedCellsCollection_DuplicateItem, nameof(cell));

        AddValidatedCell(cell);
    }

    public void Clear()
    {
        Owner.Dispatcher.VerifyAccess();
        ValidateIsReadOnly();

        if (!IsEmpty)
        {
            VirtualizedCellInfoCollection removedItems = new(Owner, _regions);
            _regions.Clear();

            // Notify that the collection changed
            // Note: We're using Remove instead of Reset so that we have access to the old list.
            // This is not consistent with ObservableCollection<T>'s implementation, but since
            // this collection is not really an INotifyCollectionChanged, it doesn't matter.
            OnRemove(removedItems);
        }
    }

    public bool Contains(DataGridCellInfo cell)
    {
        if (!IsValidPublicCell(cell)) throw new ArgumentException(SR.SelectedCellsCollection_InvalidItem, nameof(cell));

        if (IsEmpty) return false;

        // Get the row and column index corresponding to the cell
        ConvertCellInfoToIndexes(cell, out var rowIndex, out var columnIndex);

        return Contains(rowIndex, columnIndex);
    }

    public void CopyTo(DataGridCellInfo[] array, int arrayIndex)
    {
        List<DataGridCellInfo> list = new();
        var numRegions = _regions.Count;
        for (var i = 0; i < numRegions; i++) AddRegionToList(_regions[i], list);

        list.CopyTo(array, arrayIndex);
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return new VirtualizedCellInfoCollectionEnumerator(Owner, _regions, this);
    }

    public IEnumerator<DataGridCellInfo> GetEnumerator()
    {
        return new VirtualizedCellInfoCollectionEnumerator(Owner, _regions, this);
    }

    public int IndexOf(DataGridCellInfo cell)
    {
        ConvertCellInfoToIndexes(cell, out var rowIndex, out var columnIndex);

        var numRegions = _regions.Count;
        var regionCount = 0;
        for (var i = 0; i < numRegions; i++)
        {
            var region = _regions[i];
            if (region.Contains(columnIndex, rowIndex))
                return regionCount + ((rowIndex - region.Top) * region.Width + columnIndex - region.Left);

            regionCount += region.Size;
        }

        return -1;
    }

    public void Insert(int index, DataGridCellInfo cell)
    {
        throw new NotSupportedException(SR.VirtualizedCellInfoCollection_DoesNotSupportIndexChanges);
    }

    public bool Remove(DataGridCellInfo cell)
    {
        Owner.Dispatcher.VerifyAccess();
        ValidateIsReadOnly();

        if (!IsEmpty)
        {
            ConvertCellInfoToIndexes(cell, out var rowIndex, out var columnIndex);

            if (Contains(rowIndex, columnIndex))
            {
                RemoveRegion(rowIndex, columnIndex, 1, 1);

                // The cell was removed
                return true;
            }
        }

        // The cell was not removed
        return false;
    }

    public void RemoveAt(int index)
    {
        throw new NotSupportedException(SR.VirtualizedCellInfoCollection_DoesNotSupportIndexChanges);
    }

    public DataGridCellInfo this[int index]
    {
        get
        {
            ArgumentOutOfRangeException.ThrowIfNegative(index);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Count);

            return GetCellInfoFromIndex(Owner, _regions, index);
        }

        set => throw new NotSupportedException(SR.VirtualizedCellInfoCollection_DoesNotSupportIndexChanges);
    }

    public int Count
    {
        get
        {
            var count = 0;
            var numRegions = _regions.Count;
            for (var i = 0; i < numRegions; i++) count += _regions[i].Size;

            return count;
        }
    }

    public bool IsReadOnly { get; private set; }

    internal static VirtualizedCellInfoCollection MakeEmptyCollection(DataGrid owner)
    {
        return new VirtualizedCellInfoCollection(owner, null);
    }

    internal void AddValidatedCell(DataGridCellInfo cell)
    {
        Debug.Assert(IsValidCell(cell), "The cell should be valid.");
        Debug.Assert(!Contains(cell), "VirtualizedCellInfoCollection does not support duplicate items.");

        ConvertCellInfoToIndexes(cell, out var rowIndex, out var columnIndex);
        AddRegion(rowIndex, columnIndex, 1, 1);
    }

    internal bool Contains(DataGridCell cell)
    {
        // This is a linear search and would be much better if it weren't.
        // However, this will yield better results when there is a small selection and
        // be equally bad when there is a large selection.
        // This method is used by DataGridCell.PrepareCell, which can't afford the
        // Items.IndexOf call while scrolling.
        if (!IsEmpty)
        {
            var row = cell.RowDataItem;
            var columnIndex = cell.Column.DisplayIndex;

            var items = Owner.Items;
            var numItems = items.Count;
            var numRegions = _regions.Count;
            for (var i = 0; i < numRegions; i++)
            {
                var region = _regions[i];
                if (region.Left <= columnIndex && columnIndex <= region.Right)
                {
                    var bottom = region.Bottom;
                    for (var r = region.Top; r <= bottom; r++)
                        if (r < numItems)
                            if (items[r] == row)
                                return true;
                }
            }
        }

        return false;
    }

    internal bool Contains(int rowIndex, int columnIndex)
    {
        // Go through all the regions to see if the point is contained with one
        var numRegions = _regions.Count;
        for (var i = 0; i < numRegions; i++)
            if (_regions[i].Contains(columnIndex, rowIndex))
                return true;

        return false;
    }


    private void OnAdd(VirtualizedCellInfoCollection newItems)
    {
        OnCollectionChanged(NotifyCollectionChangedAction.Add, null, newItems);
    }

    private void OnRemove(VirtualizedCellInfoCollection oldItems)
    {
        OnCollectionChanged(NotifyCollectionChangedAction.Remove, oldItems, null);
    }

    protected virtual void OnCollectionChanged(NotifyCollectionChangedAction action,
        VirtualizedCellInfoCollection oldItems, VirtualizedCellInfoCollection newItems)
    {
        // Do nothing in the base implementation. SelectedCellsCollection will notify the owner.
    }


    private bool IsValidCell(DataGridCellInfo cell)
    {
        return cell.IsValidForDataGrid(Owner);
    }

    private bool IsValidPublicCell(DataGridCellInfo cell)
    {
        return cell.IsValidForDataGrid(Owner) && cell.IsValid;
    }

    protected void GetBoundingRegion(out int left, out int top, out int right, out int bottom)
    {
        Debug.Assert(!IsEmpty, "Don't call GetBoundingRegion when IsEmpty is true.");

        left = int.MaxValue;
        top = int.MaxValue;
        right = 0;
        bottom = 0;

        var numRegions = _regions.Count;
        for (var i = 0; i < numRegions; i++)
        {
            var region = _regions[i];
            if (region.Left < left) left = region.Left;

            if (region.Top < top) top = region.Top;

            if (region.Right > right) right = region.Right;

            if (region.Bottom > bottom) bottom = region.Bottom;
        }

        Debug.Assert(left <= right, "left should be less than or equal to right.");
        Debug.Assert(top <= bottom, "top should be less than or equal to bottom.");
    }

    internal void AddRegion(int rowIndex, int columnIndex, int rowCount, int columnCount)
    {
        AddRegion(rowIndex, columnIndex, rowCount, columnCount, /* notify = */ true);
    }

    private void AddRegion(int rowIndex, int columnIndex, int rowCount, int columnCount, bool notify)
    {
        Debug.Assert(rowCount > 0, "rowCount should be greater than 0.");
        Debug.Assert(columnCount > 0, "columnCount should be greater than 0.");

        List<CellRegion> addList = new();
        addList.Add(new CellRegion(columnIndex, rowIndex, columnCount, rowCount));

        // Cut down the region into only what is new.
        var numRegions = _regions.Count;
        for (var i = 0; i < numRegions; i++)
        {
            var region = _regions[i];
            for (var c = 0; c < addList.Count; c++)
            {
                var subRegion = addList[c];
                if (subRegion.Remainder(region, out var remainder))
                {
                    addList.RemoveAt(c);
                    c--;
                    if (remainder != null) addList.AddRange(remainder);
                }
            }
        }

        if (addList.Count > 0)
        {
            // Prepare the change notification collection (this makes a copy of addList)
            VirtualizedCellInfoCollection delta = new(Owner, addList);

            // Try to union the new regions to existing regions
            for (var i = 0; i < numRegions; i++)
            for (var c = 0; c < addList.Count; c++)
            {
                var region = _regions[i];
                if (region.Union(addList[c]))
                {
                    _regions[i] = region;
                    addList.RemoveAt(c);
                    c--;
                }
            }

            // Add any regions that couldn't be unioned
            var numToAdd = addList.Count;
            for (var c = 0; c < numToAdd; c++) _regions.Add(addList[c]);

            // Notification of a change in the collection
            if (notify) OnAdd(delta);
        }
    }

    internal void RemoveRegion(int rowIndex, int columnIndex, int rowCount, int columnCount)
    {
        List<CellRegion> removeList = null;
        RemoveRegion(rowIndex, columnIndex, rowCount, columnCount, ref removeList);

        if (removeList != null && removeList.Count > 0) OnRemove(new VirtualizedCellInfoCollection(Owner, removeList));
    }

    private void RemoveRegion(int rowIndex, int columnIndex, int rowCount, int columnCount,
        ref List<CellRegion> removeList)
    {
        if (!IsEmpty)
        {
            // Go through the regions, and try to remove from them
            CellRegion removeRegion = new(columnIndex, rowIndex, columnCount, rowCount);
            for (var i = 0; i < _regions.Count; i++)
            {
                var region = _regions[i];
                var intersection = region.Intersection(removeRegion);
                if (!intersection.IsEmpty)
                {
                    // The two regions intersect
                    removeList ??= new List<CellRegion>();

                    // We will remove the intersection
                    removeList.Add(intersection);

                    // The current region will be cut up with the intersection removed
                    _regions.RemoveAt(i);

                    region.Remainder(intersection, out var remainder);
                    if (remainder != null)
                    {
                        _regions.InsertRange(i, remainder);
                        i += remainder.Count; // Skip the remainder
                    }

                    i--; // One was removed
                }
            }
        }
    }

    internal void OnItemsCollectionChanged(NotifyCollectionChangedEventArgs e, List<Tuple<int, int>> ranges)
    {
        if (!IsEmpty)
            switch (e.Action)
            {
                case NotifyCollectionChangedAction.Add:
                    OnAddRow(e.NewStartingIndex);
                    break;

                case NotifyCollectionChangedAction.Remove:
                    OnRemoveRow(e.OldStartingIndex, e.OldItems[0]);
                    break;

                case NotifyCollectionChangedAction.Replace:
                    OnReplaceRow(e.OldStartingIndex, e.OldItems[0]);
                    break;

                case NotifyCollectionChangedAction.Move:
                    OnMoveRow(e.OldStartingIndex, e.NewStartingIndex);
                    break;

                case NotifyCollectionChangedAction.Reset:
                    RestoreOnlyFullRows(ranges);
                    break;
            }
    }

    private void OnAddRow(int rowIndex)
    {
        Debug.Assert(rowIndex >= 0);

        List<CellRegion> keepRegions = null;

        var numItems = Owner.Items.Count;
        var numColumns = Owner.Columns.Count;

        // Remove the region that is sliding over
        if (numColumns > 0)
        {
            RemoveRegion(rowIndex, 0, numItems - 1 - rowIndex, numColumns, ref keepRegions);

            if (keepRegions != null)
            {
                // Add the kept region back, shifted by 1. There is no need to notify since
                // these are not considered changes.
                var numKeptRegions = keepRegions.Count;
                for (var i = 0; i < numKeptRegions; i++)
                {
                    var keptRegion = keepRegions[i];
                    AddRegion(keptRegion.Top + 1, keptRegion.Left, keptRegion.Height, keptRegion.Width, /* notify = */
                        false);
                }
            }
        }
    }

    private void OnRemoveRow(int rowIndex, object item)
    {
        Debug.Assert(rowIndex >= 0);

        List<CellRegion> keepRegions = null;
        List<CellRegion> removedRegions = null;

        var numItems = Owner.Items.Count;
        var numColumns = Owner.Columns.Count;

        if (numColumns > 0)
        {
            // Remove the region that is sliding over
            RemoveRegion(rowIndex + 1, 0, numItems - rowIndex, numColumns, ref keepRegions);

            // Remove the region that was removed
            RemoveRegion(rowIndex, 0, 1, numColumns, ref removedRegions);

            if (keepRegions != null)
            {
                // Add the kept region back, shifted by 1. There is no need to notify since
                // these are not considered changes.
                var numKeptRegions = keepRegions.Count;
                for (var i = 0; i < numKeptRegions; i++)
                {
                    var keptRegion = keepRegions[i];
                    AddRegion(keptRegion.Top - 1, keptRegion.Left, keptRegion.Height, keptRegion.Width, /* notify = */
                        false);
                }
            }

            if (removedRegions != null)
            {
                // Create a special collection for the notification and notify of the change
                RemovedCellInfoCollection removed = new(Owner, removedRegions, item);
                OnRemove(removed);
            }
        }
    }

    private void OnReplaceRow(int rowIndex, object item)
    {
        Debug.Assert(rowIndex >= 0);

        // Remove the region that is being replaced
        List<CellRegion> removedRegions = null;
        RemoveRegion(rowIndex, 0, 1, Owner.Columns.Count, ref removedRegions);

        if (removedRegions != null)
        {
            // Create a special collection for the notification and notify of the change
            RemovedCellInfoCollection removed = new(Owner, removedRegions, item);
            OnRemove(removed);
        }
    }

    private void OnMoveRow(int oldIndex, int newIndex)
    {
        Debug.Assert(oldIndex >= 0);
        Debug.Assert(newIndex >= 0);

        List<CellRegion> slideRegions = null;
        List<CellRegion> movedRegions = null;

        var numItems = Owner.Items.Count;
        var numColumns = Owner.Columns.Count;

        if (numColumns > 0)
        {
            // Remove the region that is sliding over
            RemoveRegion(oldIndex + 1, 0, numItems - oldIndex - 1, numColumns, ref slideRegions);

            // Remove the region that was moved
            RemoveRegion(oldIndex, 0, 1, numColumns, ref movedRegions);

            if (slideRegions != null)
            {
                // Add the slide region back, shifted by 1. There is no need to notify since
                // these are not considered changes.
                var numKeptRegions = slideRegions.Count;
                for (var i = 0; i < numKeptRegions; i++)
                {
                    var keptRegion = slideRegions[i];
                    AddRegion(keptRegion.Top - 1, keptRegion.Left, keptRegion.Height, keptRegion.Width, /* notify = */
                        false);
                }
            }

            slideRegions = null;

            // Remove the region that is sliding over
            RemoveRegion(newIndex, 0, numItems - newIndex, numColumns, ref slideRegions);

            // Add the moved region
            if (movedRegions != null)
            {
                var numMovedRegions = movedRegions.Count;
                for (var i = 0; i < numMovedRegions; i++)
                {
                    var movedRegion = movedRegions[i];
                    AddRegion(newIndex, movedRegion.Left, movedRegion.Height, movedRegion.Width, /* notify = */ false);
                }
            }

            if (slideRegions != null)
            {
                // Add the slide region back, shifted by 1. There is no need to notify since
                // these are not considered changes.
                var numKeptRegions = slideRegions.Count;
                for (var i = 0; i < numKeptRegions; i++)
                {
                    var keptRegion = slideRegions[i];
                    AddRegion(keptRegion.Top + 1, keptRegion.Left, keptRegion.Height, keptRegion.Width, /* notify = */
                        false);
                }
            }
        }
    }

    internal void OnColumnsChanged(NotifyCollectionChangedAction action, int oldDisplayIndex, DataGridColumn oldColumn,
        int newDisplayIndex, IList selectedRows)
    {
        if (!IsEmpty)
            switch (action)
            {
                case NotifyCollectionChangedAction.Add:
                    OnAddColumn(newDisplayIndex, selectedRows);
                    break;

                case NotifyCollectionChangedAction.Remove:
                    OnRemoveColumn(oldDisplayIndex, oldColumn);
                    break;

                case NotifyCollectionChangedAction.Replace:
                    OnReplaceColumn(oldDisplayIndex, oldColumn, selectedRows);
                    break;

                case NotifyCollectionChangedAction.Move:
                    OnMoveColumn(oldDisplayIndex, newDisplayIndex);
                    break;

                case NotifyCollectionChangedAction.Reset:
                    _regions.Clear();
                    break;
            }
    }

    private void OnAddColumn(int columnIndex, IList selectedRows)
    {
        Debug.Assert(columnIndex >= 0);

        List<CellRegion> keepRegions = null;

        var numItems = Owner.Items.Count;
        var numColumns = Owner.Columns.Count;

        if (numItems > 0)
        {
            // Remove the region that is sliding over
            RemoveRegion(0, columnIndex, numItems, numColumns - 1 - columnIndex, ref keepRegions);

            if (keepRegions != null)
            {
                // Add the kept region back, shifted by 1. There is no need to notify since
                // these are not considered changes.
                var numKeptRegions = keepRegions.Count;
                for (var i = 0; i < numKeptRegions; i++)
                {
                    var keptRegion = keepRegions[i];
                    AddRegion(keptRegion.Top, keptRegion.Left + 1, keptRegion.Height, keptRegion.Width, /* notify = */
                        false);
                }
            }

            FillInFullRowRegions(selectedRows, columnIndex, /* notify = */ true);
        }
    }

    private void FillInFullRowRegions(IList rows, int columnIndex, bool notify)
    {
        var numRows = rows.Count;
        for (var i = 0; i < numRows; i++)
        {
            var rowIndex = Owner.Items.IndexOf(rows[i]);
            if (rowIndex >= 0) AddRegion(rowIndex, columnIndex, 1, 1, notify);
        }
    }

    private void OnRemoveColumn(int columnIndex, DataGridColumn oldColumn)
    {
        Debug.Assert(columnIndex >= 0);

        List<CellRegion> keepRegions = null;
        List<CellRegion> removedRegions = null;

        var numItems = Owner.Items.Count;
        var numColumns = Owner.Columns.Count;

        if (numItems > 0)
        {
            // Remove the region that is sliding over
            RemoveRegion(0, columnIndex + 1, numItems, numColumns - columnIndex, ref keepRegions);

            // Remove the region that was removed
            RemoveRegion(0, columnIndex, numItems, 1, ref removedRegions);

            if (keepRegions != null)
            {
                // Add the kept region back, shifted by 1. There is no need to notify since
                // these are not considered changes.
                var numKeptRegions = keepRegions.Count;
                for (var i = 0; i < numKeptRegions; i++)
                {
                    var keptRegion = keepRegions[i];
                    AddRegion(keptRegion.Top, keptRegion.Left - 1, keptRegion.Height, keptRegion.Width, /* notify = */
                        false);
                }
            }

            if (removedRegions != null)
            {
                // Create a special collection for the notification and notify of the change
                RemovedCellInfoCollection removed = new(Owner, removedRegions, oldColumn);
                OnRemove(removed);
            }
        }
    }

    private void OnReplaceColumn(int columnIndex, DataGridColumn oldColumn, IList selectedRows)
    {
        Debug.Assert(columnIndex >= 0);

        // Remove the region belonging to the column
        List<CellRegion> removedRegions = null;
        RemoveRegion(0, columnIndex, Owner.Items.Count, 1, ref removedRegions);

        if (removedRegions != null)
        {
            // Create a special collection for the notification and notify of the change
            RemovedCellInfoCollection removed = new(Owner, removedRegions, oldColumn);
            OnRemove(removed);
        }

        // Restore cells in full rows belonging to the new column
        FillInFullRowRegions(selectedRows, columnIndex, /* notify = */ true);
    }

    private void OnMoveColumn(int oldIndex, int newIndex)
    {
        Debug.Assert(oldIndex >= 0);
        Debug.Assert(newIndex >= 0);

        List<CellRegion> slideRegions = null;
        List<CellRegion> movedRegions = null;

        var numItems = Owner.Items.Count;
        var numColumns = Owner.Columns.Count;

        if (numItems > 0)
        {
            // Remove the region that is sliding over
            RemoveRegion(0, oldIndex + 1, numItems, numColumns - oldIndex - 1, ref slideRegions);

            // Remove the region that was removed
            RemoveRegion(0, oldIndex, numItems, 1, ref movedRegions);

            if (slideRegions != null)
            {
                // Add the slide region back, shifted by 1. There is no need to notify since
                // these are not considered changes.
                var numKeptRegions = slideRegions.Count;
                for (var i = 0; i < numKeptRegions; i++)
                {
                    var keptRegion = slideRegions[i];
                    AddRegion(keptRegion.Top, keptRegion.Left - 1, keptRegion.Height, keptRegion.Width, /* notify = */
                        false);
                }
            }

            slideRegions = null;

            // Remove the region that is sliding over
            RemoveRegion(0, newIndex, numItems, numColumns - newIndex, ref slideRegions);

            if (movedRegions != null)
            {
                var numMovedRegions = movedRegions.Count;
                for (var i = 0; i < numMovedRegions; i++)
                {
                    var movedRegion = movedRegions[i];
                    AddRegion(movedRegion.Top, newIndex, movedRegion.Height, movedRegion.Width, /* notify = */ false);
                }
            }

            if (slideRegions != null)
            {
                // Add the slide region back, shifted by 1. There is no need to notify since
                // these are not considered changes.
                var numKeptRegions = slideRegions.Count;
                for (var i = 0; i < numKeptRegions; i++)
                {
                    var keptRegion = slideRegions[i];
                    AddRegion(keptRegion.Top, keptRegion.Left + 1, keptRegion.Height, keptRegion.Width, /* notify = */
                        false);
                }
            }
        }
    }


    internal void Union(VirtualizedCellInfoCollection collection)
    {
        var numRegions = collection._regions.Count;
        for (var i = 0; i < numRegions; i++)
        {
            var region = collection._regions[i];
            AddRegion(region.Top, region.Left, region.Height, region.Width);
        }
    }

    internal static void Xor(VirtualizedCellInfoCollection c1, VirtualizedCellInfoCollection c2)
    {
        VirtualizedCellInfoCollection orig2 = new(c2.Owner, c2._regions);

        // Remove c1 regions from c2
        var numRegions = c1._regions.Count;
        for (var i = 0; i < numRegions; i++)
        {
            var region = c1._regions[i];
            c2.RemoveRegion(region.Top, region.Left, region.Height, region.Width);
        }

        // Remove c2 regions from c1
        numRegions = orig2._regions.Count;
        for (var i = 0; i < numRegions; i++)
        {
            var region = orig2._regions[i];
            c1.RemoveRegion(region.Top, region.Left, region.Height, region.Width);
        }
    }

    internal void ClearFullRows(IList rows)
    {
        if (!IsEmpty)
        {
            var numColumns = Owner.Columns.Count;

            // Try to detect the common case that there is one block
            // of rows that is being cleared. In this case, just clearing
            // the cells is easier and faster.
            if (_regions.Count == 1)
            {
                var region = _regions[0];
                if (region.Width == numColumns && region.Height == rows.Count)
                {
                    Clear();
                    return;
                }
            }

            // Go through the list and remove each row as a region
            List<CellRegion> removeList = new();
            var numRows = rows.Count;
            for (var i = 0; i < numRows; i++)
            {
                var rowIndex = Owner.Items.IndexOf(rows[i]);
                if (rowIndex >= 0) RemoveRegion(rowIndex, 0, 1, numColumns, ref removeList);
            }

            if (removeList.Count > 0) OnRemove(new VirtualizedCellInfoCollection(Owner, removeList));
        }
    }

    internal void RestoreOnlyFullRows(List<Tuple<int, int>> ranges)
    {
        Clear();

        var numColumns = Owner.Columns.Count;
        if (numColumns > 0)
            foreach (var range in ranges)
                AddRegion(range.Item1, 0, range.Item2, numColumns);
    }

    internal void RemoveAllButOne(DataGridCellInfo cellInfo)
    {
        if (!IsEmpty)
        {
            ConvertCellInfoToIndexes(cellInfo, out var rowIndex, out var columnIndex);
            RemoveAllButRegion(rowIndex, columnIndex, 1, 1);
        }
    }

    internal void RemoveAllButOne()
    {
        if (!IsEmpty)
        {
            // Keep the first cell of the first region
            var firstRegion = _regions[0];
            RemoveAllButRegion(firstRegion.Top, firstRegion.Left, 1, 1);
        }
    }

    internal void RemoveAllButOneRow(int rowIndex)
    {
        if (!IsEmpty && rowIndex >= 0) RemoveAllButRegion(rowIndex, 0, 1, Owner.Columns.Count);
    }

    private void RemoveAllButRegion(int rowIndex, int columnIndex, int rowCount, int columnCount)
    {
        // Remove the region
        List<CellRegion> removeList = null;
        RemoveRegion(rowIndex, columnIndex, rowCount, columnCount, ref removeList);

        // Create the list of removed cells
        VirtualizedCellInfoCollection delta = new(Owner, _regions);

        // Update the regions list and add the kept region back
        _regions.Clear();
        _regions.Add(new CellRegion(columnIndex, rowIndex, columnCount, rowCount));

        // Notify of the change
        OnRemove(delta);
    }

    internal bool Intersects(int rowIndex)
    {
        CellRegion rowRegion = new(0, rowIndex, Owner.Columns.Count, 1);

        var numRegions = _regions.Count;
        for (var i = 0; i < numRegions; i++)
            if (_regions[i].Intersects(rowRegion))
                return true;

        return false;
    }

    internal bool Intersects(int rowIndex, out List<int> columnIndexRanges)
    {
        CellRegion rowRegion = new(0, rowIndex, Owner.Columns.Count, 1);
        columnIndexRanges = null;

        var numRegions = _regions.Count;
        for (var i = 0; i < numRegions; i++)
        {
            var region = _regions[i];
            if (region.Intersects(rowRegion))
            {
                columnIndexRanges ??= new List<int>();

                columnIndexRanges.Add(region.Left);
                columnIndexRanges.Add(region.Width);
            }
        }

        return columnIndexRanges != null;
    }

    private void ConvertCellInfoToIndexes(DataGridCellInfo cell, out int rowIndex, out int columnIndex)
    {
        columnIndex = cell.Column.DisplayIndex;
        rowIndex = cell.ItemInfo.Index;

        if (rowIndex < 0) rowIndex = Owner.Items.IndexOf(cell.Item);
    }

    private static void ConvertIndexToIndexes(List<CellRegion> regions, int index, out int rowIndex,
        out int columnIndex)
    {
        columnIndex = -1;
        rowIndex = -1;

        var numRegions = regions.Count;
        for (var i = 0; i < numRegions; i++)
        {
            var region = regions[i];
            var regionSize = region.Size;

            if (index < regionSize)
            {
                columnIndex = region.Left + index % region.Width;
                rowIndex = region.Top + index / region.Width;
                break;
            }

            index -= regionSize;
        }
    }

    private DataGridCellInfo GetCellInfoFromIndex(DataGrid owner, List<CellRegion> regions, int index)
    {
        ConvertIndexToIndexes(regions, index, out var rowIndex, out var columnIndex);

        if (rowIndex >= 0 && columnIndex >= 0 &&
            rowIndex < owner.Items.Count && columnIndex < owner.Columns.Count)
        {
            var column = owner.ColumnFromDisplayIndex(columnIndex);
            var rowInfo = owner.ItemInfoFromIndex(rowIndex);

            return CreateCellInfo(rowInfo, column, owner);
        }

        return DataGridCellInfo.Unset;
    }

    private void ValidateIsReadOnly()
    {
        if (IsReadOnly) throw new NotSupportedException(SR.VirtualizedCellInfoCollection_IsReadOnly);
    }

    private void AddRegionToList(CellRegion region, List<DataGridCellInfo> list)
    {
        Debug.Assert(list != null, "list should not be null.");

        for (var rowIndex = region.Top; rowIndex <= region.Bottom; rowIndex++)
        {
            var rowInfo = Owner.ItemInfoFromIndex(rowIndex);
            for (var columnIndex = region.Left; columnIndex <= region.Right; columnIndex++)
            {
                var column = Owner.ColumnFromDisplayIndex(columnIndex);
                var cellInfo = CreateCellInfo(rowInfo, column, Owner);
                list.Add(cellInfo);
            }
        }
    }

    protected virtual DataGridCellInfo CreateCellInfo(ItemsControl.ItemInfo rowInfo, DataGridColumn column,
        DataGrid owner)
    {
        return new DataGridCellInfo(rowInfo, column, owner);
    }

    private class VirtualizedCellInfoCollectionEnumerator : IEnumerator<DataGridCellInfo>, IEnumerator
    {
        private readonly VirtualizedCellInfoCollection _collection;
        private readonly int _count;

        private readonly DataGrid _owner;
        private readonly List<CellRegion> _regions;
        private int _current;

        public VirtualizedCellInfoCollectionEnumerator(DataGrid owner, List<CellRegion> regions,
            VirtualizedCellInfoCollection collection)
        {
            _owner = owner;
            _regions = new List<CellRegion>(regions);
            _current = -1;
            _collection = collection;

            if (_regions != null)
            {
                var numRegions = _regions.Count;
                for (var i = 0; i < numRegions; i++) _count += _regions[i].Size;
            }
        }

        private bool CurrentWithinBounds => _current >= 0 && _current < _count;

        public void Dispose()
        {
            GC.SuppressFinalize(this);
        }

        public bool MoveNext()
        {
            if (_current < _count) _current++;

            return CurrentWithinBounds;
        }

        public void Reset()
        {
            _current = -1;
        }

        public DataGridCellInfo Current
        {
            get
            {
                if (CurrentWithinBounds) return _collection.GetCellInfoFromIndex(_owner, _regions, _current);

                return DataGridCellInfo.Unset;
            }
        }

        object IEnumerator.Current => this.Current;
    }


    private struct CellRegion
    {
        public CellRegion(int left, int top, int width, int height)
        {
            Debug.Assert(left >= 0, "left must be positive.");
            Debug.Assert(top >= 0, "top must be positive.");
            Debug.Assert(width >= 0, "width must be positive.");
            Debug.Assert(height >= 0, "height must be positive.");

            _left = left;
            _top = top;
            _width = width;
            _height = height;
        }

        public int Left
        {
            get => _left;

            set
            {
                Debug.Assert(value >= 0, "Value must be positive.");
                _left = value;
            }
        }

        public int Top
        {
            get => _top;

            set
            {
                Debug.Assert(value >= 0, "Value must be positive.");
                _top = value;
            }
        }

        public int Right
        {
            get => _left + _width - 1;

            set
            {
                Debug.Assert(value >= _left, "Right must be greater than or equal to Left.");
                _width = value - _left + 1;
            }
        }

        public int Bottom
        {
            get => _top + _height - 1;

            set
            {
                Debug.Assert(value >= _top, "Bottom must be greater than or equal to Top.");
                _height = value - _top + 1;
            }
        }

        public int Width
        {
            get => _width;

            set
            {
                Debug.Assert(value >= 0, "Value must be positive.");
                _width = value;
            }
        }

        public int Height
        {
            get => _height;

            set
            {
                Debug.Assert(value >= 0, "Value must be positive.");
                _height = value;
            }
        }

        public bool IsEmpty => _width == 0 || _height == 0;

        public int Size => _width * _height;

        public bool Contains(int x, int y)
        {
            if (IsEmpty) return false;

            return x >= Left && y >= Top && x <= Right && y <= Bottom;
        }

        public bool Contains(CellRegion region)
        {
            return Left <= region.Left && Top <= region.Top &&
                   Right >= region.Right && Bottom >= region.Bottom;
        }

        public bool Intersects(CellRegion region)
        {
            return Intersects(Left, Right, region.Left, region.Right) &&
                   Intersects(Top, Bottom, region.Top, region.Bottom);
        }

        private static bool Intersects(int start1, int end1, int start2, int end2)
        {
            return start1 <= end2 && end1 >= start2;
        }

        public CellRegion Intersection(CellRegion region)
        {
            if (Intersects(region))
            {
                var left = Math.Max(Left, region.Left);
                var top = Math.Max(Top, region.Top);
                var right = Math.Min(Right, region.Right);
                var bottom = Math.Min(Bottom, region.Bottom);
                return new CellRegion(left, top, right - left + 1, bottom - top + 1);
            }

            return Empty;
        }

        public bool Union(CellRegion region)
        {
            if (Contains(region))
                // This region contains the other region,
                // nothing needs to change.
                return true;

            if (region.Contains(this))
            {
                // When the passed in region contains this region, use
                // its dimensions.
                Left = region.Left;
                Top = region.Top;
                Width = region.Width;
                Height = region.Height;
                return true;
            }

            // When there is no containment, we only support adding in regions
            // that share a common dimension with the current region. Additionally,
            // the new region must be adjacent or intersect the current region.
            var xMatch = region.Left == Left && region.Width == Width;
            var yMatch = region.Top == Top && region.Height == Height;

            if (xMatch || yMatch)
            {
                // Compare the opposite dimension of what matches
                var start = xMatch ? Top : Left;
                var end = xMatch ? Bottom : Right;
                var compareStart = xMatch ? region.Top : region.Left;
                var compareEnd = xMatch ? region.Bottom : region.Right;

                var unionAllowed = false;
                if (compareEnd <= end)
                    // Since we eliminated containment and one dimension matches,
                    // compareStart can only be less than start at this point.
                    // That only leaves the check that compareEnd is no greater than 1
                    // less than start (and it's fine to be greater than start).
                    unionAllowed = start - compareEnd <= 1;
                else if (start <= compareStart)
                    // Since we eliminated containment and one dimension matches,
                    // compareEnd can only be greater than end at this point.
                    // That only leaves the check that compareStart is no greater than 1
                    // greater than end (and it's fine to be less than end).
                    unionAllowed = compareStart - end <= 1;

                if (unionAllowed)
                {
                    var prevRight = Right;
                    var prevBottom = Bottom;
                    Left = Math.Min(Left, region.Left);
                    Top = Math.Min(Top, region.Top);
                    Right = Math.Max(prevRight, region.Right);
                    Bottom = Math.Max(prevBottom, region.Bottom);
                    return true;
                }
            }

            return false; // Could not union
        }

        public bool Remainder(CellRegion region, out List<CellRegion> remainder)
        {
            if (Intersects(region))
            {
                if (region.Contains(this))
                {
                    // The region to remove is equal or greater than this one,
                    // so there is no remainder.
                    remainder = null;
                }
                else
                {
                    // There will be some sort of remainder
                    remainder = new List<CellRegion>();

                    if (Top < region.Top)
                        // Add the portion that is above
                        remainder.Add(new CellRegion(Left, Top, Width, region.Top - Top));

                    if (Left < region.Left)
                    {
                        // Add the portion that is to the left
                        var top = Math.Max(Top, region.Top);
                        var bottom = Math.Min(Bottom, region.Bottom);
                        remainder.Add(new CellRegion(Left, top, region.Left - Left, bottom - top + 1));
                    }

                    if (Right > region.Right)
                    {
                        // Add the portion that is to the right
                        var top = Math.Max(Top, region.Top);
                        var bottom = Math.Min(Bottom, region.Bottom);
                        remainder.Add(new CellRegion(region.Right + 1, top, Right - region.Right, bottom - top + 1));
                    }

                    if (Bottom > region.Bottom)
                        // Add the portion that is below
                        remainder.Add(new CellRegion(Left, region.Bottom + 1, Width, Bottom - region.Bottom));
                }

                return true; // Intersecting
            }

            // The region doesn't intersect, this region is the remainder,
            // but in the interests of not allocating a lot of lists,
            // return null and false.
            remainder = null;
            return false; // Not intersecting
        }

        public static CellRegion Empty => new(0, 0, 0, 0);

        private int _left;
        private int _top;
        private int _width;
        private int _height;
    }

    private class RemovedCellInfoCollection : VirtualizedCellInfoCollection
    {
        private readonly DataGridColumn _removedColumn;
        private readonly object _removedItem;

        internal RemovedCellInfoCollection(DataGrid owner, List<CellRegion> regions, DataGridColumn column)
            : base(owner, regions)
        {
            _removedColumn = column;
        }

        internal RemovedCellInfoCollection(DataGrid owner, List<CellRegion> regions, object item)
            : base(owner, regions)
        {
            _removedItem = item;
        }

        protected override DataGridCellInfo CreateCellInfo(ItemsControl.ItemInfo rowInfo, DataGridColumn column,
            DataGrid owner)
        {
            if (_removedColumn != null) return new DataGridCellInfo(rowInfo, _removedColumn, owner);

            return new DataGridCellInfo(_removedItem, column, owner);
        }
    }
}