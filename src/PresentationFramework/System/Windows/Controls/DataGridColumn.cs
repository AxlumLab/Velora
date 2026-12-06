// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;
using System.Reflection;
using System.Windows.Data;
using System.Windows.Input;
using MS.Internal;

namespace System.Windows.Controls;

public abstract class DataGridColumn : DependencyObject
{
    private const double _starMaxWidth = 10000d; // Max Width constant for star columns

    public static readonly DependencyProperty HeaderProperty =
        DependencyProperty.Register("Header", typeof(object), typeof(DataGridColumn),
            new FrameworkPropertyMetadata(null, OnNotifyColumnHeaderPropertyChanged));

    public static readonly DependencyProperty HeaderStyleProperty =
        DependencyProperty.Register("HeaderStyle", typeof(Style), typeof(DataGridColumn),
            new FrameworkPropertyMetadata(null, OnNotifyColumnHeaderPropertyChanged, OnCoerceHeaderStyle));

    public static readonly DependencyProperty HeaderStringFormatProperty =
        DependencyProperty.Register("HeaderStringFormat", typeof(string), typeof(DataGridColumn),
            new FrameworkPropertyMetadata(null, OnNotifyColumnHeaderPropertyChanged));

    public static readonly DependencyProperty HeaderTemplateProperty =
        DependencyProperty.Register("HeaderTemplate", typeof(DataTemplate), typeof(DataGridColumn),
            new FrameworkPropertyMetadata(null, OnNotifyColumnHeaderPropertyChanged));

    public static readonly DependencyProperty HeaderTemplateSelectorProperty =
        DependencyProperty.Register("HeaderTemplateSelector", typeof(DataTemplateSelector), typeof(DataGridColumn),
            new FrameworkPropertyMetadata(null, OnNotifyColumnHeaderPropertyChanged));

    public static readonly DependencyProperty CellStyleProperty =
        DependencyProperty.Register("CellStyle", typeof(Style), typeof(DataGridColumn),
            new FrameworkPropertyMetadata(null, OnNotifyCellPropertyChanged, OnCoerceCellStyle));

    public static readonly DependencyProperty IsReadOnlyProperty =
        DependencyProperty.Register("IsReadOnly", typeof(bool), typeof(DataGridColumn),
            new FrameworkPropertyMetadata(false, OnNotifyCellPropertyChanged, OnCoerceIsReadOnly));

    public static readonly DependencyProperty WidthProperty =
        DependencyProperty.Register(
            "Width",
            typeof(DataGridLength),
            typeof(DataGridColumn),
            new FrameworkPropertyMetadata(DataGridLength.Auto, OnWidthPropertyChanged, OnCoerceWidth));

    public static readonly DependencyProperty MinWidthProperty =
        DependencyProperty.Register(
            "MinWidth",
            typeof(double),
            typeof(DataGridColumn),
            new FrameworkPropertyMetadata(20d, OnMinWidthPropertyChanged, OnCoerceMinWidth),
            ValidateMinWidth);

    public static readonly DependencyProperty MaxWidthProperty =
        DependencyProperty.Register(
            "MaxWidth",
            typeof(double),
            typeof(DataGridColumn),
            new FrameworkPropertyMetadata(double.PositiveInfinity, OnMaxWidthPropertyChanged, OnCoerceMaxWidth),
            ValidateMaxWidth);

    private static readonly DependencyPropertyKey ActualWidthPropertyKey =
        DependencyProperty.RegisterReadOnly("ActualWidth", typeof(double), typeof(DataGridColumn),
            new FrameworkPropertyMetadata(0.0, null, OnCoerceActualWidth));

    public static readonly DependencyProperty ActualWidthProperty = ActualWidthPropertyKey.DependencyProperty;

    private static readonly DependencyProperty OriginalValueProperty =
        DependencyProperty.RegisterAttached("OriginalValue", typeof(object), typeof(DataGridColumn),
            new FrameworkPropertyMetadata(null));

    public static readonly DependencyProperty DisplayIndexProperty =
        DependencyProperty.Register(
            "DisplayIndex",
            typeof(int),
            typeof(DataGridColumn),
            new FrameworkPropertyMetadata(-1, DisplayIndexChanged, OnCoerceDisplayIndex));


    public static readonly DependencyProperty SortMemberPathProperty =
        DependencyProperty.Register(
            "SortMemberPath",
            typeof(string),
            typeof(DataGridColumn),
            new FrameworkPropertyMetadata(string.Empty));

    public static readonly DependencyProperty CanUserSortProperty =
        DependencyProperty.Register(
            "CanUserSort",
            typeof(bool),
            typeof(DataGridColumn),
            new FrameworkPropertyMetadata(true, OnCanUserSortPropertyChanged, OnCoerceCanUserSort));


    public static readonly DependencyProperty SortDirectionProperty =
        DependencyProperty.Register(
            "SortDirection",
            typeof(ListSortDirection?),
            typeof(DataGridColumn),
            new FrameworkPropertyMetadata(null, OnNotifySortPropertyChanged));


    private static readonly DependencyPropertyKey IsAutoGeneratedPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "IsAutoGenerated",
            typeof(bool),
            typeof(DataGridColumn),
            new FrameworkPropertyMetadata(false));

    public static readonly DependencyProperty IsAutoGeneratedProperty = IsAutoGeneratedPropertyKey.DependencyProperty;


    private static readonly DependencyPropertyKey IsFrozenPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "IsFrozen",
            typeof(bool),
            typeof(DataGridColumn),
            new FrameworkPropertyMetadata(false, OnNotifyFrozenPropertyChanged, OnCoerceIsFrozen));

    public static readonly DependencyProperty IsFrozenProperty = IsFrozenPropertyKey.DependencyProperty;


    public static readonly DependencyProperty CanUserReorderProperty =
        DependencyProperty.Register("CanUserReorder", typeof(bool), typeof(DataGridColumn),
            new FrameworkPropertyMetadata(true, OnNotifyColumnPropertyChanged, OnCoerceCanUserReorder));

    public static readonly DependencyProperty DragIndicatorStyleProperty =
        DependencyProperty.Register("DragIndicatorStyle", typeof(Style), typeof(DataGridColumn),
            new FrameworkPropertyMetadata(null, OnNotifyColumnPropertyChanged, OnCoerceDragIndicatorStyle));


    public static readonly DependencyProperty CanUserResizeProperty =
        DependencyProperty.Register("CanUserResize", typeof(bool), typeof(DataGridColumn),
            new FrameworkPropertyMetadata(true, OnNotifyColumnHeaderPropertyChanged, OnCoerceCanUserResize));


    public static readonly DependencyProperty VisibilityProperty =
        DependencyProperty.Register(
            "Visibility",
            typeof(Visibility),
            typeof(DataGridColumn),
            new FrameworkPropertyMetadata(Visibility.Visible, OnVisibilityPropertyChanged));


    private bool
        _ignoreRedistributionOnWidthChange; // Flag which indicates to ignore recomputation of column widths on width change of column

    private bool
        _processingWidthChange; // Flag which indicates that execution of width change callback to avoid recursions.

    public object Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public Style HeaderStyle
    {
        get => (Style)GetValue(HeaderStyleProperty);
        set => SetValue(HeaderStyleProperty, value);
    }

    public string HeaderStringFormat
    {
        get => (string)GetValue(HeaderStringFormatProperty);
        set => SetValue(HeaderStringFormatProperty, value);
    }

    public DataTemplate HeaderTemplate
    {
        get => (DataTemplate)GetValue(HeaderTemplateProperty);
        set => SetValue(HeaderTemplateProperty, value);
    }

    public DataTemplateSelector HeaderTemplateSelector
    {
        get => (DataTemplateSelector)GetValue(HeaderTemplateSelectorProperty);
        set => SetValue(HeaderTemplateSelectorProperty, value);
    }


    public Style CellStyle
    {
        get => (Style)GetValue(CellStyleProperty);
        set => SetValue(CellStyleProperty, value);
    }

    public bool IsReadOnly
    {
        get => (bool)GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
    }


    public DataGridLength Width
    {
        get => (DataGridLength)GetValue(WidthProperty);
        set => SetValue(WidthProperty, value);
    }

    public double MinWidth
    {
        get => (double)GetValue(MinWidthProperty);
        set => SetValue(MinWidthProperty, value);
    }

    public double MaxWidth
    {
        get => (double)GetValue(MaxWidthProperty);
        set => SetValue(MaxWidthProperty, value);
    }

    public double ActualWidth
    {
        get => (double)GetValue(ActualWidthProperty);
        private set => SetValue(ActualWidthPropertyKey, value);
    }

    protected internal DataGrid DataGridOwner { get; internal set; }


    public int DisplayIndex
    {
        get => (int)GetValue(DisplayIndexProperty);
        set => SetValue(DisplayIndexProperty, value);
    }

    public string SortMemberPath
    {
        get => (string)GetValue(SortMemberPathProperty);
        set => SetValue(SortMemberPathProperty, value);
    }

    public bool CanUserSort
    {
        get => (bool)GetValue(CanUserSortProperty);
        set => SetValue(CanUserSortProperty, value);
    }

    public ListSortDirection? SortDirection
    {
        get => (ListSortDirection?)GetValue(SortDirectionProperty);
        set => SetValue(SortDirectionProperty, value);
    }

    public bool IsAutoGenerated
    {
        get => (bool)GetValue(IsAutoGeneratedProperty);
        internal set => SetValue(IsAutoGeneratedPropertyKey, value);
    }

    public bool IsFrozen
    {
        get => (bool)GetValue(IsFrozenProperty);
        internal set => SetValue(IsFrozenPropertyKey, value);
    }

    public bool CanUserReorder
    {
        get => (bool)GetValue(CanUserReorderProperty);
        set => SetValue(CanUserReorderProperty, value);
    }

    public Style DragIndicatorStyle
    {
        get => (Style)GetValue(DragIndicatorStyleProperty);
        set => SetValue(DragIndicatorStyleProperty, value);
    }


    public virtual BindingBase ClipboardContentBinding { get; set; }

    public bool CanUserResize
    {
        get => (bool)GetValue(CanUserResizeProperty);
        set => SetValue(CanUserResizeProperty, value);
    }

    public Visibility Visibility
    {
        get => (Visibility)GetValue(VisibilityProperty);
        set => SetValue(VisibilityProperty, value);
    }

    internal bool IsVisible => Visibility == Visibility.Visible;

    private static object OnCoerceHeaderStyle(DependencyObject d, object baseValue)
    {
        var column = d as DataGridColumn;
        return DataGridHelper.GetCoercedTransferPropertyValue(
            column,
            baseValue,
            HeaderStyleProperty,
            column.DataGridOwner,
            DataGrid.ColumnHeaderStyleProperty);
    }

    private static object OnCoerceCellStyle(DependencyObject d, object baseValue)
    {
        var column = d as DataGridColumn;
        return DataGridHelper.GetCoercedTransferPropertyValue(
            column,
            baseValue,
            CellStyleProperty,
            column.DataGridOwner,
            DataGrid.CellStyleProperty);
    }

    private static object OnCoerceIsReadOnly(DependencyObject d, object baseValue)
    {
        var column = d as DataGridColumn;
        return column.OnCoerceIsReadOnly((bool)baseValue);
    }

    protected virtual bool OnCoerceIsReadOnly(bool baseValue)
    {
        return (bool)DataGridHelper.GetCoercedTransferPropertyValue(
            this,
            baseValue,
            IsReadOnlyProperty,
            DataGridOwner,
            DataGrid.IsReadOnlyProperty);
    }

    internal void SetWidthInternal(DataGridLength width)
    {
        var originalValue = _ignoreRedistributionOnWidthChange;
        _ignoreRedistributionOnWidthChange = true;
        try
        {
            Width = width;
        }
        finally
        {
            _ignoreRedistributionOnWidthChange = originalValue;
        }
    }

    private static void OnWidthPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var column = (DataGridColumn)d;
        var oldWidth = (DataGridLength)e.OldValue;
        var newWidth = (DataGridLength)e.NewValue;
        var dataGrid = column.DataGridOwner;

        if (dataGrid != null &&
            !DoubleUtil.AreClose(oldWidth.DisplayValue, newWidth.DisplayValue))
            dataGrid.InternalColumns.InvalidateAverageColumnWidth();

        if (column._processingWidthChange)
        {
            column.CoerceValue(ActualWidthProperty);
            return;
        }

        column._processingWidthChange = true;
        if (oldWidth.IsStar != newWidth.IsStar) column.CoerceValue(MaxWidthProperty);

        try
        {
            if (dataGrid != null && newWidth.IsStar ^ oldWidth.IsStar)
                dataGrid.InternalColumns.InvalidateHasVisibleStarColumns();

            column.NotifyPropertyChanged(
                d,
                e,
                DataGridNotificationTarget.ColumnCollection |
                DataGridNotificationTarget.Columns |
                DataGridNotificationTarget.Cells |
                DataGridNotificationTarget.ColumnHeaders |
                DataGridNotificationTarget.CellsPresenter |
                DataGridNotificationTarget.ColumnHeadersPresenter |
                DataGridNotificationTarget.DataGrid);

            if (dataGrid != null)
                if (!column._ignoreRedistributionOnWidthChange && column.IsVisible)
                {
                    if (!newWidth.IsStar && !newWidth.IsAbsolute)
                    {
                        var changedWidth = column.Width;
                        var displayValue = DataGridHelper.CoerceToMinMax(changedWidth.DesiredValue, column.MinWidth,
                            column.MaxWidth);
                        column.SetWidthInternal(new DataGridLength(changedWidth.Value, changedWidth.UnitType,
                            changedWidth.DesiredValue, displayValue));
                    }

                    dataGrid.InternalColumns.RedistributeColumnWidthsOnWidthChangeOfColumn(column,
                        (DataGridLength)e.OldValue);
                }
        }
        finally
        {
            column._processingWidthChange = false;
        }
    }

    private static void OnMinWidthPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var column = (DataGridColumn)d;
        var dataGrid = column.DataGridOwner;

        column.NotifyPropertyChanged(d, e, DataGridNotificationTarget.Columns);

        if (dataGrid != null && column.IsVisible)
            dataGrid.InternalColumns.RedistributeColumnWidthsOnMinWidthChangeOfColumn(column, (double)e.OldValue);
    }

    private static void OnMaxWidthPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var column = (DataGridColumn)d;
        var dataGrid = column.DataGridOwner;

        column.NotifyPropertyChanged(d, e, DataGridNotificationTarget.Columns);

        if (dataGrid != null && column.IsVisible)
            dataGrid.InternalColumns.RedistributeColumnWidthsOnMaxWidthChangeOfColumn(column, (double)e.OldValue);
    }

    private static double CoerceDesiredOrDisplayWidthValue(double widthValue, double memberValue,
        DataGridLengthUnitType type)
    {
        if (double.IsNaN(memberValue))
        {
            if (type == DataGridLengthUnitType.Pixel)
                memberValue = widthValue;
            else if (type is DataGridLengthUnitType.Auto or
                     DataGridLengthUnitType.SizeToCells or
                     DataGridLengthUnitType.SizeToHeader)
                memberValue = 0d;
        }

        return memberValue;
    }

    private static object OnCoerceWidth(DependencyObject d, object baseValue)
    {
        var column = d as DataGridColumn;
        var width = (DataGridLength)DataGridHelper.GetCoercedTransferPropertyValue(
            column,
            baseValue,
            WidthProperty,
            column.DataGridOwner,
            DataGrid.ColumnWidthProperty);

        var newDesiredValue = CoerceDesiredOrDisplayWidthValue(width.Value, width.DesiredValue, width.UnitType);
        var newDisplayValue = CoerceDesiredOrDisplayWidthValue(width.Value, width.DisplayValue, width.UnitType);
        newDisplayValue = double.IsNaN(newDisplayValue)
            ? newDisplayValue
            : DataGridHelper.CoerceToMinMax(newDisplayValue, column.MinWidth, column.MaxWidth);
        if (double.IsNaN(newDisplayValue) || DoubleUtil.AreClose(newDisplayValue, width.DisplayValue)) return width;

        return new DataGridLength(
            width.Value,
            width.UnitType,
            newDesiredValue,
            newDisplayValue);
    }

    private static object OnCoerceMinWidth(DependencyObject d, object baseValue)
    {
        var column = d as DataGridColumn;
        return DataGridHelper.GetCoercedTransferPropertyValue(
            column,
            baseValue,
            MinWidthProperty,
            column.DataGridOwner,
            DataGrid.MinColumnWidthProperty);
    }

    private static object OnCoerceMaxWidth(DependencyObject d, object baseValue)
    {
        var column = d as DataGridColumn;
        var transferValue = (double)DataGridHelper.GetCoercedTransferPropertyValue(
            column,
            baseValue,
            MaxWidthProperty,
            column.DataGridOwner,
            DataGrid.MaxColumnWidthProperty);

        // Coerce the Max Width to 10k pixels if infinity on a star column
        if (double.IsPositiveInfinity(transferValue) &&
            column.Width.IsStar)
            return _starMaxWidth;

        return transferValue;
    }

    private static bool ValidateMinWidth(object v)
    {
        var value = (double)v;
        return !(value < 0d || double.IsNaN(value) || double.IsPositiveInfinity(value));
    }

    private static bool ValidateMaxWidth(object v)
    {
        var value = (double)v;
        return !(value < 0d || double.IsNaN(value));
    }

    private static object OnCoerceActualWidth(DependencyObject d, object baseValue)
    {
        var column = (DataGridColumn)d;
        var actualWidth = (double)baseValue;
        var minWidth = column.MinWidth;
        var maxWidth = column.MaxWidth;

        // If the width is an absolute pixel value, then ActualWidth should be that value
        var width = column.Width;
        if (width.IsAbsolute) actualWidth = width.DisplayValue;

        if (actualWidth < minWidth)
            actualWidth = minWidth;
        else if (actualWidth > maxWidth) actualWidth = maxWidth;

        return actualWidth;
    }

    internal double GetConstraintWidth(bool isHeader)
    {
        var width = Width;
        if (!double.IsNaN(width.DisplayValue)) return width.DisplayValue;

        if (width.IsAbsolute ||
            width.IsStar ||
            (width.IsSizeToCells && isHeader) ||
            (width.IsSizeToHeader && !isHeader))
            // In these cases, the cell's desired size does not matter.
            // Use the column's current width as the constraint.
            return ActualWidth;

        // The element gets to size to content.
        return double.PositiveInfinity;
    }

    internal void UpdateDesiredWidthForAutoColumn(bool isHeader, double pixelWidth)
    {
        var width = Width;
        var minWidth = MinWidth;
        var maxWidth = MaxWidth;
        var displayWidth = DataGridHelper.CoerceToMinMax(pixelWidth, minWidth, maxWidth);

        if (width.IsAuto ||
            (width.IsSizeToCells && !isHeader) ||
            (width.IsSizeToHeader && isHeader))
        {
            if (double.IsNaN(width.DesiredValue) ||
                DoubleUtil.LessThan(width.DesiredValue, pixelWidth))
            {
                if (double.IsNaN(width.DisplayValue))
                {
                    SetWidthInternal(new DataGridLength(width.Value, width.UnitType, pixelWidth, displayWidth));
                }
                else
                {
                    var originalDesiredValue = DataGridHelper.CoerceToMinMax(width.DesiredValue, minWidth, maxWidth);
                    SetWidthInternal(new DataGridLength(width.Value, width.UnitType, pixelWidth, width.DisplayValue));
                    if (DoubleUtil.AreClose(originalDesiredValue, width.DisplayValue))
                        DataGridOwner.InternalColumns.RecomputeColumnWidthsOnColumnResize(this,
                            pixelWidth - width.DisplayValue, true);
                }

                width = Width;
            }

            if (double.IsNaN(width.DisplayValue))
            {
                if (ActualWidth < displayWidth) ActualWidth = displayWidth;
            }
            else if (!DoubleUtil.AreClose(ActualWidth, width.DisplayValue))
            {
                ActualWidth = width.DisplayValue;
            }
        }
    }

    internal void UpdateWidthForStarColumn(double displayWidth, double desiredWidth, double starValue)
    {
        Debug.Assert(Width.IsStar);
        var width = Width;

        if (!DoubleUtil.AreClose(displayWidth, width.DisplayValue) ||
            !DoubleUtil.AreClose(desiredWidth, width.DesiredValue) ||
            !DoubleUtil.AreClose(width.Value, starValue))
        {
            SetWidthInternal(new DataGridLength(starValue, width.UnitType, desiredWidth, displayWidth));
            ActualWidth = displayWidth;
        }
    }


    public FrameworkElement GetCellContent(object dataItem)
    {
        ArgumentNullException.ThrowIfNull(dataItem);

        if (DataGridOwner != null)
            if (DataGridOwner.ItemContainerGenerator.ContainerFromItem(dataItem) is DataGridRow row)
                return GetCellContent(row);

        return null;
    }

    public FrameworkElement GetCellContent(DataGridRow dataGridRow)
    {
        ArgumentNullException.ThrowIfNull(dataGridRow);

        if (DataGridOwner != null)
        {
            var columnIndex = DataGridOwner.Columns.IndexOf(this);
            if (columnIndex >= 0)
            {
                var cell = dataGridRow.TryGetCell(columnIndex);
                if (cell != null) return cell.Content as FrameworkElement;
            }
        }

        return null;
    }

    internal FrameworkElement BuildVisualTree(bool isEditing, object dataItem, DataGridCell cell)
    {
        if (isEditing) return GenerateEditingElement(cell, dataItem);

        return GenerateElement(cell, dataItem);
    }

    protected abstract FrameworkElement GenerateElement(DataGridCell cell, object dataItem);

    protected abstract FrameworkElement GenerateEditingElement(DataGridCell cell, object dataItem);


    protected virtual object PrepareCellForEdit(FrameworkElement editingElement, RoutedEventArgs editingEventArgs)
    {
        return null;
    }

    protected virtual void CancelCellEdit(FrameworkElement editingElement, object uneditedValue)
    {
        DataGridHelper.UpdateTarget(editingElement);
    }

    protected virtual bool CommitCellEdit(FrameworkElement editingElement)
    {
        return DataGridHelper.ValidateWithoutUpdate(editingElement);
    }

    internal void BeginEdit(FrameworkElement editingElement, RoutedEventArgs e)
    {
        // This call is to ensure that the tree and its bindings have resolved
        // before we proceed to code that relies on the tree being ready.
        if (editingElement != null)
        {
            editingElement.UpdateLayout();

            var originalValue = PrepareCellForEdit(editingElement, e);
            SetOriginalValue(editingElement, originalValue);
        }
    }

    internal void CancelEdit(FrameworkElement editingElement)
    {
        if (editingElement != null)
        {
            CancelCellEdit(editingElement, GetOriginalValue(editingElement));
            ClearOriginalValue(editingElement);
        }
    }

    internal bool CommitEdit(FrameworkElement editingElement)
    {
        if (editingElement != null)
        {
            if (CommitCellEdit(editingElement))
            {
                // Validation passed
                ClearOriginalValue(editingElement);
                return true;
            }

            // Validation failed. This cell will remain in edit mode.
            return false;
        }

        return true;
    }

    private static object GetOriginalValue(DependencyObject obj)
    {
        return obj.GetValue(OriginalValueProperty);
    }

    private static void SetOriginalValue(DependencyObject obj, object value)
    {
        obj.SetValue(OriginalValueProperty, value);
    }

    private static void ClearOriginalValue(DependencyObject obj)
    {
        obj.ClearValue(OriginalValueProperty);
    }


    internal static void OnNotifyCellPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((DataGridColumn)d).NotifyPropertyChanged(d, e,
            DataGridNotificationTarget.Columns | DataGridNotificationTarget.Cells);
    }

    private static void OnNotifyColumnHeaderPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((DataGridColumn)d).NotifyPropertyChanged(d, e,
            DataGridNotificationTarget.Columns | DataGridNotificationTarget.ColumnHeaders);
    }

    private static void OnNotifyColumnPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((DataGridColumn)d).NotifyPropertyChanged(d, e, DataGridNotificationTarget.Columns);
    }

    internal void NotifyPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e,
        DataGridNotificationTarget target)
    {
        if (DataGridHelper.ShouldNotifyColumns(target))
        {
            // Remove columns target since we're handling it.  If we're targeting multiple targets it may also need to get
            // sent to the DataGrid.
            target &= ~DataGridNotificationTarget.Columns;

            if (e.Property == DataGrid.MaxColumnWidthProperty || e.Property == MaxWidthProperty)
                DataGridHelper.TransferProperty(this, MaxWidthProperty);
            else if (e.Property == DataGrid.MinColumnWidthProperty || e.Property == MinWidthProperty)
                DataGridHelper.TransferProperty(this, MinWidthProperty);
            else if (e.Property == DataGrid.ColumnWidthProperty || e.Property == WidthProperty)
                DataGridHelper.TransferProperty(this, WidthProperty);
            else if (e.Property == DataGrid.ColumnHeaderStyleProperty || e.Property == HeaderStyleProperty)
                DataGridHelper.TransferProperty(this, HeaderStyleProperty);
            else if (e.Property == DataGrid.CellStyleProperty || e.Property == CellStyleProperty)
                DataGridHelper.TransferProperty(this, CellStyleProperty);
            else if (e.Property == DataGrid.IsReadOnlyProperty || e.Property == IsReadOnlyProperty)
                DataGridHelper.TransferProperty(this, IsReadOnlyProperty);
            else if (e.Property == DataGrid.DragIndicatorStyleProperty || e.Property == DragIndicatorStyleProperty)
                DataGridHelper.TransferProperty(this, DragIndicatorStyleProperty);
            else if (e.Property == DisplayIndexProperty)
                CoerceValue(IsFrozenProperty);
            else if (e.Property == DataGrid.CanUserSortColumnsProperty)
                DataGridHelper.TransferProperty(this, CanUserSortProperty);
            else if (e.Property == DataGrid.CanUserResizeColumnsProperty || e.Property == CanUserResizeProperty)
                DataGridHelper.TransferProperty(this, CanUserResizeProperty);
            else if (e.Property == DataGrid.CanUserReorderColumnsProperty || e.Property == CanUserReorderProperty)
                DataGridHelper.TransferProperty(this, CanUserReorderProperty);

            if (e.Property == WidthProperty || e.Property == MinWidthProperty || e.Property == MaxWidthProperty)
                CoerceValue(ActualWidthProperty);
        }

        if (target != DataGridNotificationTarget.None)
        {
            // Everything else gets sent to the DataGrid so it can propogate back down
            // to the targets that need notification.
            var column = (DataGridColumn)d;
            var dataGridOwner = column.DataGridOwner;
            dataGridOwner?.NotifyPropertyChanged(d, e, target);
        }
    }

    protected void NotifyPropertyChanged(string propertyName)
    {
        DataGridOwner?.NotifyPropertyChanged(this, propertyName, new DependencyPropertyChangedEventArgs(),
            DataGridNotificationTarget.RefreshCellContent);
    }

    internal static void NotifyPropertyChangeForRefreshContent(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        Debug.Assert(d is DataGridColumn, "d should be a DataGridColumn");

        ((DataGridColumn)d).NotifyPropertyChanged(e.Property.Name);
    }

    protected internal virtual void RefreshCellContent(FrameworkElement element, string propertyName)
    {
    }

    internal void SyncProperties()
    {
        DataGridHelper.TransferProperty(this, MinWidthProperty);
        DataGridHelper.TransferProperty(this, MaxWidthProperty);
        DataGridHelper.TransferProperty(this, WidthProperty);
        DataGridHelper.TransferProperty(this, HeaderStyleProperty);
        DataGridHelper.TransferProperty(this, CellStyleProperty);
        DataGridHelper.TransferProperty(this, IsReadOnlyProperty);
        DataGridHelper.TransferProperty(this, DragIndicatorStyleProperty);
        DataGridHelper.TransferProperty(this, CanUserSortProperty);
        DataGridHelper.TransferProperty(this, CanUserReorderProperty);
        DataGridHelper.TransferProperty(this, CanUserResizeProperty);
    }

    private static object OnCoerceDisplayIndex(DependencyObject d, object baseValue)
    {
        var column = (DataGridColumn)d;

        column.DataGridOwner?.ValidateDisplayIndex(column, (int)baseValue);

        return baseValue;
    }

    private static void DisplayIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // Cells and ColumnHeaders invalidate Arrange; ColumnCollection handles modifying the DisplayIndex of other columns.
        ((DataGridColumn)d).NotifyPropertyChanged(
            d,
            e,
            DataGridNotificationTarget.DataGrid |
            DataGridNotificationTarget.Columns |
            DataGridNotificationTarget.ColumnCollection |
            DataGridNotificationTarget.Cells |
            DataGridNotificationTarget.ColumnHeaders |
            DataGridNotificationTarget.CellsPresenter |
            DataGridNotificationTarget.ColumnHeadersPresenter);
    }

    internal static object OnCoerceCanUserSort(DependencyObject d, object baseValue)
    {
        var column = d as DataGridColumn;

        var baseValueSource =
            column.GetValueSource(CanUserSortProperty, /*metadata*/ null, out var basePropertyHasModifiers);

        if (column.DataGridOwner != null)
        {
            var parentValueSource = column.DataGridOwner.GetValueSource(
                DataGrid.CanUserSortColumnsProperty, /*metadata*/ null, out var parentPropertyHasModifiers);
            if (parentValueSource == baseValueSource && !basePropertyHasModifiers && parentPropertyHasModifiers)
                return column.DataGridOwner.GetValue(DataGrid.CanUserSortColumnsProperty);
        }

        return DataGridHelper.GetCoercedTransferPropertyValue(
            column,
            baseValue,
            CanUserSortProperty,
            column.DataGridOwner,
            DataGrid.CanUserSortColumnsProperty);
    }

    private static void OnCanUserSortPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // To prevent re-entrancy
        if (!DataGridHelper.IsPropertyTransferEnabled(d, CanUserSortProperty))
            // Coerce value from parent DataGrid
            DataGridHelper.TransferProperty(d, CanUserSortProperty);
        ((DataGridColumn)d).NotifyPropertyChanged(d, e, DataGridNotificationTarget.ColumnHeaders);
    }

    private static void OnNotifySortPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((DataGridColumn)d).NotifyPropertyChanged(d, e, DataGridNotificationTarget.ColumnHeaders);
    }

    internal static DataGridColumn CreateDefaultColumn(ItemPropertyInfo itemProperty)
    {
        Debug.Assert(itemProperty != null && itemProperty.PropertyType != null,
            "itemProperty and/or its PropertyType member cannot be null");

        DataGridColumn dataGridColumn = null;
        DataGridComboBoxColumn comboBoxColumn = null;
        var propertyType = itemProperty.PropertyType;

        // determine the type of column to be created and create one
        if (propertyType.IsEnum)
        {
            comboBoxColumn = new DataGridComboBoxColumn
            {
                ItemsSource = Enum.GetValues(propertyType)
            };
            dataGridColumn = comboBoxColumn;
        }
        else if (typeof(string).IsAssignableFrom(propertyType))
        {
            dataGridColumn = new DataGridTextColumn();
        }
        else if (typeof(bool).IsAssignableFrom(propertyType))
        {
            dataGridColumn = new DataGridCheckBoxColumn();
        }
        else if (typeof(Uri).IsAssignableFrom(propertyType))
        {
            dataGridColumn = new DataGridHyperlinkColumn();
        }
        else
        {
            dataGridColumn = new DataGridTextColumn();
        }

        // determine if the datagrid can sort on the column or not
        if (!typeof(IComparable).IsAssignableFrom(propertyType)) dataGridColumn.CanUserSort = false;

        dataGridColumn.Header = itemProperty.Name;

        // Set the data field binding for such created columns and
        // choose the BindingMode based on editability of the property.
        var boundColumn = dataGridColumn as DataGridBoundColumn;
        if (boundColumn != null || comboBoxColumn != null)
        {
            Binding binding = new(itemProperty.Name);
            if (comboBoxColumn != null)
                comboBoxColumn.SelectedItemBinding = binding;
            else
                boundColumn.Binding = binding;

            if (itemProperty.Descriptor is PropertyDescriptor pd)
            {
                if (pd.IsReadOnly)
                {
                    binding.Mode = BindingMode.OneWay;
                    dataGridColumn.IsReadOnly = true;
                }
            }
            else
            {
                var pi = itemProperty.Descriptor as PropertyInfo;
                if (pi != null)
                    if (!pi.CanWrite)
                    {
                        binding.Mode = BindingMode.OneWay;
                        dataGridColumn.IsReadOnly = true;
                    }
            }
        }

        return dataGridColumn;
    }

    private static void OnNotifyFrozenPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((DataGridColumn)d).NotifyPropertyChanged(d, e, DataGridNotificationTarget.ColumnHeaders);
    }

    private static object OnCoerceIsFrozen(DependencyObject d, object baseValue)
    {
        var column = (DataGridColumn)d;
        var dataGrid = column.DataGridOwner;
        if (dataGrid != null)
        {
            if (column.DisplayIndex < dataGrid.FrozenColumnCount) return true;

            return false;
        }

        return baseValue;
    }

    private static object OnCoerceCanUserReorder(DependencyObject d, object baseValue)
    {
        var column = d as DataGridColumn;
        return DataGridHelper.GetCoercedTransferPropertyValue(
            column,
            baseValue,
            CanUserReorderProperty,
            column.DataGridOwner,
            DataGrid.CanUserReorderColumnsProperty);
    }

    private static object OnCoerceDragIndicatorStyle(DependencyObject d, object baseValue)
    {
        var column = d as DataGridColumn;
        return DataGridHelper.GetCoercedTransferPropertyValue(
            column,
            baseValue,
            DragIndicatorStyleProperty,
            column.DataGridOwner,
            DataGrid.DragIndicatorStyleProperty);
    }

    public virtual object OnCopyingCellClipboardContent(object item)
    {
        var cellValue = DataGridOwner.GetCellClipboardValue(item, this);

        // Raise the event to give a chance for external listeners to modify the cell content
        if (CopyingCellClipboardContent != null)
        {
            DataGridCellClipboardEventArgs args = new(item, this, cellValue);
            CopyingCellClipboardContent(this, args);
            cellValue = args.Content;
        }

        return cellValue;
    }

    public virtual void OnPastingCellClipboardContent(object item, object cellContent)
    {
        var binding = ClipboardContentBinding;
        if (binding != null)
        {
            // Raise the event to give a chance for external listeners to modify the cell content
            // before it gets stored into the cell
            if (PastingCellClipboardContent != null)
            {
                DataGridCellClipboardEventArgs args = new(item, this, cellContent);
                PastingCellClipboardContent(this, args);
                cellContent = args.Content;
            }

            // Event handlers can cancel Paste of a cell by setting its content to null
            if (cellContent != null) DataGridOwner.SetCellClipboardValue(item, this, cellContent);
        }
    }

    public event EventHandler<DataGridCellClipboardEventArgs> CopyingCellClipboardContent;

    public event EventHandler<DataGridCellClipboardEventArgs> PastingCellClipboardContent;


    // Consider making a protected virtual.
    // If made public, look for PUBLIC_ONINPUT (in DataGridCell) and enable.
    internal virtual void OnInput(InputEventArgs e)
    {
    }

    internal void BeginEdit(InputEventArgs e, bool handled)
    {
        var owner = DataGridOwner;
        if (owner != null)
            if (owner.BeginEdit(e))
                e.Handled |= handled;
    }

    private static object OnCoerceCanUserResize(DependencyObject d, object baseValue)
    {
        var column = d as DataGridColumn;
        return DataGridHelper.GetCoercedTransferPropertyValue(
            column,
            baseValue,
            CanUserResizeProperty,
            column.DataGridOwner,
            DataGrid.CanUserResizeColumnsProperty);
    }

    internal bool CanColumnResize(DataGridLength width)
    {
        if (!CanUserResize) return false;

        return width.DisplayValue >= MinWidth && width.DisplayValue <= MaxWidth;
    }

    private static void OnVisibilityPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs eventArgs)
    {
        var oldVisibility = (Visibility)eventArgs.OldValue;
        var newVisibility = (Visibility)eventArgs.NewValue;

        if (oldVisibility != Visibility.Visible && newVisibility != Visibility.Visible) return;

        ((DataGridColumn)d).NotifyPropertyChanged(
            d,
            eventArgs,
            DataGridNotificationTarget.CellsPresenter | DataGridNotificationTarget.ColumnHeadersPresenter |
            DataGridNotificationTarget.ColumnCollection | DataGridNotificationTarget.DataGrid |
            DataGridNotificationTarget.ColumnHeaders);
    }
}