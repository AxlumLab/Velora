// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Controls;

public struct DataGridCellInfo
{
    public DataGridCellInfo(object item, DataGridColumn column)
    {
        ArgumentNullException.ThrowIfNull(column);

        ItemInfo = new ItemsControl.ItemInfo(item);
        Column = column;
        _owner = null;
    }

    public DataGridCellInfo(DataGridCell cell)
    {
        ArgumentNullException.ThrowIfNull(cell);

        var owner = cell.DataGridOwner;
        ItemInfo = owner.NewItemInfo(cell.RowDataItem, cell.RowOwner);
        Column = cell.Column;
        _owner = new WeakReference(owner);
    }

    internal DataGridCellInfo(object item, DataGridColumn column, DataGrid owner)
    {
        Debug.Assert(item != null, "item should not be null.");
        Debug.Assert(column != null, "column should not be null.");
        Debug.Assert(owner != null, "owner should not be null.");

        ItemInfo = owner.NewItemInfo(item);
        Column = column;
        _owner = new WeakReference(owner);
    }

    internal DataGridCellInfo(ItemsControl.ItemInfo info, DataGridColumn column, DataGrid owner)
    {
        Debug.Assert(info != null, "item should not be null.");
        Debug.Assert(column != null, "column should not be null.");
        Debug.Assert(owner != null, "owner should not be null.");

        ItemInfo = info;
        Column = column;
        _owner = new WeakReference(owner);
    }

    internal DataGridCellInfo(object item)
    {
        Debug.Assert(item == DependencyProperty.UnsetValue, "This should only be used to make an Unset CellInfo.");
        ItemInfo = new ItemsControl.ItemInfo(item);
        Column = null;
        _owner = null;
    }

    internal DataGridCellInfo(DataGridCellInfo info)
    {
        ItemInfo = info.ItemInfo.Clone();
        Column = info.Column;
        _owner = info._owner;
    }

    private DataGridCellInfo(DataGrid owner, DataGridColumn column, object item)
    {
        Debug.Assert(owner != null, "owner should not be null.");

        ItemInfo = owner.NewItemInfo(item);
        Column = column;
        _owner = new WeakReference(owner);
    }

    internal static DataGridCellInfo CreatePossiblyPartialCellInfo(object item, DataGridColumn column, DataGrid owner)
    {
        Debug.Assert(owner != null, "owner should not be null.");

        if (item == null && column == null) return Unset;

        return new DataGridCellInfo(owner, column, item ?? DependencyProperty.UnsetValue);
    }

    public object Item => ItemInfo?.Item;

    public DataGridColumn Column { get; }

    public override bool Equals(object obj)
    {
        if (obj is DataGridCellInfo) return EqualsImpl((DataGridCellInfo)obj);

        return false;
    }

    public static bool operator ==(DataGridCellInfo cell1, DataGridCellInfo cell2)
    {
        return cell1.EqualsImpl(cell2);
    }

    public static bool operator !=(DataGridCellInfo cell1, DataGridCellInfo cell2)
    {
        return !cell1.EqualsImpl(cell2);
    }

    internal bool EqualsImpl(DataGridCellInfo cell)
    {
        return cell.Column == Column && cell.Owner == Owner && cell.ItemInfo == ItemInfo;
    }

    public override int GetHashCode()
    {
        return (ItemInfo == null ? 0 : ItemInfo.GetHashCode()) ^
               (Column == null ? 0 : Column.GetHashCode());
    }

    public bool IsValid
    {
        get
        {
            return ArePropertyValuesValid
#if STRICT_VALIDATION
                && ColumnInDataGrid && ItemInDataGrid
#endif
                ;
        }
    }

    internal bool IsSet => Column != null || ItemInfo.Item != DependencyProperty.UnsetValue;

    internal ItemsControl.ItemInfo ItemInfo { get; }

    internal bool IsValidForDataGrid(DataGrid dataGrid)
    {
        var owner = Owner;
        return (ArePropertyValuesValid && owner == dataGrid) || owner == null;
    }

    private bool ArePropertyValuesValid => Item != DependencyProperty.UnsetValue && Column != null;

#if STRICT_VALIDATION
    private bool ColumnInDataGrid
    {
        get
        {
            DataGrid owner = Owner;
            if (owner != null)
            {
                return owner.Columns.Contains(_column);
            }

            return true;
        }
    }

    private bool ItemInDataGrid
    {
        get
        {
            DataGrid owner = Owner;
            if (owner != null)
            {
                owner.Items.Contains(Item);
            }

            return true;
        }
    }
#endif

    internal static DataGridCellInfo Unset => new(DependencyProperty.UnsetValue);

    private DataGrid Owner
    {
        get
        {
            if (_owner != null) return (DataGrid)_owner.Target;

            return null;
        }
    }

    private readonly WeakReference _owner;
}