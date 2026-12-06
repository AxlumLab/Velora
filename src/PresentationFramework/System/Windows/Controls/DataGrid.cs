// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using MS.Internal;
using MS.Internal.Data;
using MS.Internal.Telemetry.PresentationFramework;

namespace System.Windows.Controls;

public class DataGrid : MultiSelector
{
    static DataGrid()
    {
        var ownerType = typeof(DataGrid);

        DefaultStyleKeyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(typeof(DataGrid)));
        FrameworkElementFactory dataGridRowPresenterFactory = new(typeof(DataGridRowsPresenter));
        dataGridRowPresenterFactory.SetValue(NameProperty, ItemsPanelPartName);
        ItemsPanelProperty.OverrideMetadata(ownerType,
            new FrameworkPropertyMetadata(new ItemsPanelTemplate(dataGridRowPresenterFactory)));
        VirtualizingPanel.IsVirtualizingProperty.OverrideMetadata(ownerType,
            new FrameworkPropertyMetadata(true, null, OnCoerceIsVirtualizingProperty));
        VirtualizingPanel.VirtualizationModeProperty.OverrideMetadata(ownerType,
            new FrameworkPropertyMetadata(VirtualizationMode.Recycling));
        ItemContainerStyleProperty.OverrideMetadata(ownerType,
            new FrameworkPropertyMetadata(null, OnCoerceItemContainerStyle));
        ItemContainerStyleSelectorProperty.OverrideMetadata(ownerType,
            new FrameworkPropertyMetadata(null, OnCoerceItemContainerStyleSelector));
        ItemsSourceProperty.OverrideMetadata(ownerType,
            new FrameworkPropertyMetadata(null, OnCoerceItemsSourceProperty));
        AlternationCountProperty.OverrideMetadata(ownerType,
            new FrameworkPropertyMetadata(0, null, OnCoerceAlternationCount));
        IsEnabledProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(OnIsEnabledChanged));
        IsKeyboardFocusWithinPropertyKey.OverrideMetadata(ownerType,
            new FrameworkPropertyMetadata(OnIsKeyboardFocusWithinChanged));
        IsSynchronizedWithCurrentItemProperty.OverrideMetadata(ownerType,
            new FrameworkPropertyMetadata(null, OnCoerceIsSynchronizedWithCurrentItem));
        IsTabStopProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(false));
        KeyboardNavigation.DirectionalNavigationProperty.OverrideMetadata(ownerType,
            new FrameworkPropertyMetadata(KeyboardNavigationMode.Contained));
        KeyboardNavigation.ControlTabNavigationProperty.OverrideMetadata(ownerType,
            new FrameworkPropertyMetadata(KeyboardNavigationMode.Once));

        CommandManager.RegisterClassInputBinding(ownerType, new InputBinding(BeginEditCommand, new KeyGesture(Key.F2)));
        CommandManager.RegisterClassCommandBinding(ownerType,
            new CommandBinding(BeginEditCommand, OnExecutedBeginEdit, OnCanExecuteBeginEdit));

        CommandManager.RegisterClassCommandBinding(ownerType,
            new CommandBinding(CommitEditCommand, OnExecutedCommitEdit, OnCanExecuteCommitEdit));

        CommandManager.RegisterClassInputBinding(ownerType,
            new InputBinding(CancelEditCommand, new KeyGesture(Key.Escape)));
        CommandManager.RegisterClassCommandBinding(ownerType,
            new CommandBinding(CancelEditCommand, OnExecutedCancelEdit, OnCanExecuteCancelEdit));

        CommandManager.RegisterClassCommandBinding(ownerType,
            new CommandBinding(SelectAllCommand, OnExecutedSelectAll, OnCanExecuteSelectAll));

        CommandManager.RegisterClassCommandBinding(ownerType,
            new CommandBinding(DeleteCommand, OnExecutedDelete, OnCanExecuteDelete));

        // Default Clipboard handling
        CommandManager.RegisterClassCommandBinding(typeof(DataGrid),
            new CommandBinding(ApplicationCommands.Copy, OnExecutedCopy, OnCanExecuteCopy));

        EventManager.RegisterClassHandler(typeof(DataGrid), MouseUpEvent,
            new MouseButtonEventHandler(OnAnyMouseUpThunk), true);

        ControlsTraceLogger.AddControl(TelemetryControls.DataGrid);
    }

    public DataGrid()
    {
        InternalColumns = new DataGridColumnCollection(this);
        InternalColumns.CollectionChanged += OnColumnsChanged;

        RowValidationRules = new ObservableCollection<ValidationRule>();
        RowValidationRules.CollectionChanged += OnRowValidationRulesChanged;

        SelectedCellsInternal = new SelectedCellsCollection(this);

        ((INotifyCollectionChanged)Items).CollectionChanged += OnItemsCollectionChanged;

        ((INotifyCollectionChanged)Items.SortDescriptions).CollectionChanged += OnItemsSortDescriptionsChanged;
        Items.GroupDescriptions.CollectionChanged += OnItemsGroupDescriptionsChanged;

        // Compute column widths but wait until first load
        InternalColumns.InvalidateColumnWidthsComputation();

        CellsPanelHorizontalOffsetComputationPending = false;
    }


    public ObservableCollection<DataGridColumn> Columns => InternalColumns;

    internal DataGridColumnCollection InternalColumns { get; }

    public bool CanUserResizeColumns
    {
        get => (bool)GetValue(CanUserResizeColumnsProperty);
        set => SetValue(CanUserResizeColumnsProperty, value);
    }

    public static readonly DependencyProperty CanUserResizeColumnsProperty =
        DependencyProperty.Register("CanUserResizeColumns", typeof(bool), typeof(DataGrid),
            new FrameworkPropertyMetadata(true, OnNotifyColumnAndColumnHeaderPropertyChanged));

    public DataGridLength ColumnWidth
    {
        get => (DataGridLength)GetValue(ColumnWidthProperty);
        set => SetValue(ColumnWidthProperty, value);
    }

    public static readonly DependencyProperty ColumnWidthProperty =
        DependencyProperty.Register("ColumnWidth", typeof(DataGridLength), typeof(DataGrid),
            new FrameworkPropertyMetadata(DataGridLength.SizeToHeader));

    public double MinColumnWidth
    {
        get => (double)GetValue(MinColumnWidthProperty);
        set => SetValue(MinColumnWidthProperty, value);
    }

    public static readonly DependencyProperty MinColumnWidthProperty =
        DependencyProperty.Register(
            "MinColumnWidth",
            typeof(double),
            typeof(DataGrid),
            new FrameworkPropertyMetadata(20d, OnColumnSizeConstraintChanged),
            ValidateMinColumnWidth);

    public double MaxColumnWidth
    {
        get => (double)GetValue(MaxColumnWidthProperty);
        set => SetValue(MaxColumnWidthProperty, value);
    }

    public static readonly DependencyProperty MaxColumnWidthProperty =
        DependencyProperty.Register(
            "MaxColumnWidth",
            typeof(double),
            typeof(DataGrid),
            new FrameworkPropertyMetadata(double.PositiveInfinity, OnColumnSizeConstraintChanged),
            ValidateMaxColumnWidth);

    private static void OnColumnSizeConstraintChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((DataGrid)d).NotifyPropertyChanged(d, e, DataGridNotificationTarget.Columns);
    }

    private static bool ValidateMinColumnWidth(object v)
    {
        var value = (double)v;
        return !(value < 0d || double.IsNaN(value) || double.IsPositiveInfinity(value));
    }

    private static bool ValidateMaxColumnWidth(object v)
    {
        var value = (double)v;
        return !(value < 0d || double.IsNaN(value));
    }

    private void OnColumnsChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        // Update the reference to this DataGrid on the affected column(s)
        // and update the SelectedCells collection.
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add:
                UpdateDataGridReference(e.NewItems, /* clear = */ false);
                UpdateColumnSizeConstraints(e.NewItems);
                break;

            case NotifyCollectionChangedAction.Remove:
                UpdateDataGridReference(e.OldItems, /* clear = */ true);
                break;

            case NotifyCollectionChangedAction.Replace:
                UpdateDataGridReference(e.OldItems, /* clear = */ true);
                UpdateDataGridReference(e.NewItems, /* clear = */ false);
                UpdateColumnSizeConstraints(e.NewItems);
                break;

            case NotifyCollectionChangedAction.Reset:
                // We can't clear column references on Reset: _columns has 0 items and e.OldItems is empty.
                SelectedCellsInternal.Clear();
                break;
        }

        // FrozenColumns rely on column DisplayIndex
        // Delay the coercion if necessary
        if (InternalColumns.DisplayIndexMapInitialized) CoerceValue(FrozenColumnCountProperty);

        var visibleColumnsChanged = HasVisibleColumns(e.OldItems);
        visibleColumnsChanged |= HasVisibleColumns(e.NewItems);
        visibleColumnsChanged |= e.Action == NotifyCollectionChangedAction.Reset;

        if (visibleColumnsChanged) InternalColumns.InvalidateColumnRealization(true);

        UpdateColumnsOnRows(e);

        // Recompute the column width if required, but wait until the first load
        if (visibleColumnsChanged && e.Action != NotifyCollectionChangedAction.Move)
            InternalColumns.InvalidateColumnWidthsComputation();
    }

    internal void UpdateDataGridReference(IList list, bool clear)
    {
        var numItems = list.Count;
        for (var i = 0; i < numItems; i++)
        {
            var column = (DataGridColumn)list[i];
            if (clear)
            {
                // Set the owner to null only if the current owner is this grid
                if (column.DataGridOwner == this) column.DataGridOwner = null;
            }
            else
            {
                // Remove the column from any old owner
                if (column.DataGridOwner != null && column.DataGridOwner != this)
                    column.DataGridOwner.Columns.Remove(column);

                column.DataGridOwner = this;
            }
        }
    }

    private static void UpdateColumnSizeConstraints(IList list)
    {
        var count = list.Count;
        for (var i = 0; i < count; i++)
        {
            var column = (DataGridColumn)list[i];
            column.SyncProperties();
        }
    }

    private static bool HasVisibleColumns(IList columns)
    {
        if (columns != null && columns.Count > 0)
            foreach (DataGridColumn column in columns)
                if (column.IsVisible)
                    return true;

        return false;
    }

    private static readonly UncommonField<int> BringColumnIntoViewRetryCountField
        = new(0);

    private const int MaxBringColumnIntoViewRetries = 4;

    internal bool RetryBringColumnIntoView(bool retryRequested)
    {
        if (retryRequested)
        {
            // if the number of retries hasn't exceeded the limit,
            // update the count and allow the retry
            var retries = BringColumnIntoViewRetryCountField.GetValue(this);
            if (retries < MaxBringColumnIntoViewRetries)
            {
                BringColumnIntoViewRetryCountField.SetValue(this, retries + 1);
                return true;
            }
        }

        // we're not going to retry
        BringColumnIntoViewRetryCountField.ClearValue(this);
        return false;
    }


    public DataGridColumn ColumnFromDisplayIndex(int displayIndex)
    {
        if (displayIndex < 0 || displayIndex >= Columns.Count)
            throw new ArgumentOutOfRangeException(nameof(displayIndex), displayIndex,
                SR.DataGrid_DisplayIndexOutOfRange);

        return InternalColumns.ColumnFromDisplayIndex(displayIndex);
    }

    public event EventHandler<DataGridColumnEventArgs> ColumnDisplayIndexChanged;

    protected internal virtual void OnColumnDisplayIndexChanged(DataGridColumnEventArgs e)
    {
        if (ColumnDisplayIndexChanged != null) ColumnDisplayIndexChanged(this, e);
    }

    internal List<int> DisplayIndexMap => InternalColumns.DisplayIndexMap;

    internal void ValidateDisplayIndex(DataGridColumn column, int displayIndex)
    {
        InternalColumns.ValidateDisplayIndex(column, displayIndex);
    }

    internal int ColumnIndexFromDisplayIndex(int displayIndex)
    {
        if (displayIndex >= 0 && displayIndex < DisplayIndexMap.Count) return DisplayIndexMap[displayIndex];

        return -1;
    }

    internal DataGridColumnHeader ColumnHeaderFromDisplayIndex(int displayIndex)
    {
        var columnIndex = ColumnIndexFromDisplayIndex(displayIndex);

        if (columnIndex != -1)
            if (ColumnHeadersPresenter != null && ColumnHeadersPresenter.ItemContainerGenerator != null)
                return (DataGridColumnHeader)ColumnHeadersPresenter.ItemContainerGenerator.ContainerFromIndex(
                    columnIndex);

        return null;
    }


    private static void OnNotifyCellsPresenterPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((DataGrid)d).NotifyPropertyChanged(d, e, DataGridNotificationTarget.CellsPresenter);
    }

    private static void OnNotifyColumnAndCellPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((DataGrid)d).NotifyPropertyChanged(d, e,
            DataGridNotificationTarget.Columns | DataGridNotificationTarget.Cells);
    }

    private static void OnNotifyColumnPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((DataGrid)d).NotifyPropertyChanged(d, e, DataGridNotificationTarget.Columns);
    }

    private static void OnNotifyColumnAndColumnHeaderPropertyChanged(DependencyObject d,
        DependencyPropertyChangedEventArgs e)
    {
        ((DataGrid)d).NotifyPropertyChanged(d, e,
            DataGridNotificationTarget.Columns | DataGridNotificationTarget.ColumnHeaders);
    }

    private static void OnNotifyColumnHeaderPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((DataGrid)d).NotifyPropertyChanged(d, e, DataGridNotificationTarget.ColumnHeaders);
    }

    private static void OnNotifyHeaderPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((DataGrid)d).NotifyPropertyChanged(d, e,
            DataGridNotificationTarget.ColumnHeaders | DataGridNotificationTarget.RowHeaders);
    }

    private static void OnNotifyDataGridAndRowPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((DataGrid)d).NotifyPropertyChanged(d, e,
            DataGridNotificationTarget.Rows | DataGridNotificationTarget.DataGrid);
    }

    private static void OnNotifyGridLinePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // Clear out and regenerate all containers.  We do this so that we don't have to propagate this notification
        // to containers that are currently on the recycle queue -- doing so costs us perf on every scroll.  We don't
        // care about the time spent on a GridLine change since it'll be a very rare occurance.
        //
        // ItemsControl.OnItemTemplateChanged calls the internal ItemContainerGenerator.Refresh() method, which
        // clears out all containers and notifies the panel.  The fact we're passing in two null templates is ignored.
        if (e.OldValue != e.NewValue) ((DataGrid)d).OnItemTemplateChanged(null, null);
    }

    private static void OnNotifyRowPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((DataGrid)d).NotifyPropertyChanged(d, e, DataGridNotificationTarget.Rows);
    }

    private static void OnNotifyRowHeaderPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((DataGrid)d).NotifyPropertyChanged(d, e, DataGridNotificationTarget.RowHeaders);
    }

    private static void OnNotifyRowAndRowHeaderPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((DataGrid)d).NotifyPropertyChanged(d, e,
            DataGridNotificationTarget.Rows | DataGridNotificationTarget.RowHeaders);
    }

    private static void OnNotifyRowAndDetailsPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((DataGrid)d).NotifyPropertyChanged(d, e,
            DataGridNotificationTarget.Rows | DataGridNotificationTarget.DetailsPresenter);
    }

    private static void OnNotifyHorizontalOffsetPropertyChanged(DependencyObject d,
        DependencyPropertyChangedEventArgs e)
    {
        ((DataGrid)d).NotifyPropertyChanged(d, e,
            DataGridNotificationTarget.ColumnCollection | DataGridNotificationTarget.CellsPresenter |
            DataGridNotificationTarget.ColumnHeadersPresenter);
    }

    internal void NotifyPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e,
        DataGridNotificationTarget target)
    {
        NotifyPropertyChanged(d, string.Empty, e, target);
    }

    internal void NotifyPropertyChanged(DependencyObject d, string propertyName, DependencyPropertyChangedEventArgs e,
        DataGridNotificationTarget target)
    {
        if (DataGridHelper.ShouldNotifyDataGrid(target))
        {
            if (e.Property == AlternatingRowBackgroundProperty)
                // If the alternate row background is set, the count may be coerced to 2
                CoerceValue(AlternationCountProperty);
            else if (e.Property == DataGridColumn.VisibilityProperty || e.Property == DataGridColumn.WidthProperty ||
                     e.Property == DataGridColumn.DisplayIndexProperty)
                // DataGridCellsPanel needs to be re-measured when column visibility changes
                // Recyclable containers may not be fully remeasured when they are brought in
                foreach (DependencyObject container in ItemContainerGenerator.RecyclableContainers)
                    if (container is DataGridRow row)
                    {
                        var cellsPresenter = row.CellsPresenter;
                        cellsPresenter?.InvalidateDataGridCellsPanelMeasureAndArrange();
                    }
        }

        // Rows, Cells, CellsPresenter, DetailsPresenter or RowHeaders
        if (DataGridHelper.ShouldNotifyRowSubtree(target))
        {
            // Notify the Rows about the property change
            var tracker = _rowTrackingRoot;
            while (tracker != null)
            {
                tracker.Container.NotifyPropertyChanged(d, propertyName, e, target);
                tracker = tracker.Next;
            }
        }

        if (DataGridHelper.ShouldNotifyColumnCollection(target) || DataGridHelper.ShouldNotifyColumns(target))
            InternalColumns.NotifyPropertyChanged(d, propertyName, e, target);

        if ((DataGridHelper.ShouldNotifyColumnHeadersPresenter(target) ||
             DataGridHelper.ShouldNotifyColumnHeaders(target)) &&
            ColumnHeadersPresenter != null) ColumnHeadersPresenter.NotifyPropertyChanged(d, propertyName, e, target);
    }

    internal void UpdateColumnsOnVirtualizedCellInfoCollections(NotifyCollectionChangedAction action,
        int oldDisplayIndex, DataGridColumn oldColumn, int newDisplayIndex)
    {
        using (UpdateSelectedCells())
        {
            SelectedCellsInternal.OnColumnsChanged(action, oldDisplayIndex, oldColumn, newDisplayIndex, SelectedItems);
        }
    }

    internal DataGridColumnHeadersPresenter ColumnHeadersPresenter { get; set; }

    protected override void OnTemplateChanged(ControlTemplate oldTemplate, ControlTemplate newTemplate)
    {
        base.OnTemplateChanged(oldTemplate, newTemplate);

        // Our column headers presenter comes from the template.  Clear out the reference to it if the template has changed
        ColumnHeadersPresenter = null;
    }


    public static readonly DependencyProperty GridLinesVisibilityProperty =
        DependencyProperty.Register(
            "GridLinesVisibility",
            typeof(DataGridGridLinesVisibility),
            typeof(DataGrid),
            new FrameworkPropertyMetadata(DataGridGridLinesVisibility.All, OnNotifyGridLinePropertyChanged));

    public DataGridGridLinesVisibility GridLinesVisibility
    {
        get => (DataGridGridLinesVisibility)GetValue(GridLinesVisibilityProperty);
        set => SetValue(GridLinesVisibilityProperty, value);
    }

    public static readonly DependencyProperty HorizontalGridLinesBrushProperty =
        DependencyProperty.Register(
            "HorizontalGridLinesBrush",
            typeof(Brush),
            typeof(DataGrid),
            new FrameworkPropertyMetadata(Brushes.Black, OnNotifyGridLinePropertyChanged));

    public Brush HorizontalGridLinesBrush
    {
        get => (Brush)GetValue(HorizontalGridLinesBrushProperty);
        set => SetValue(HorizontalGridLinesBrushProperty, value);
    }

    public static readonly DependencyProperty VerticalGridLinesBrushProperty =
        DependencyProperty.Register(
            "VerticalGridLinesBrush",
            typeof(Brush),
            typeof(DataGrid),
            new FrameworkPropertyMetadata(Brushes.Black, OnNotifyGridLinePropertyChanged));

    public Brush VerticalGridLinesBrush
    {
        get => (Brush)GetValue(VerticalGridLinesBrushProperty);
        set => SetValue(VerticalGridLinesBrushProperty, value);
    }

#if GridLineThickness
    public static readonly DependencyProperty HorizontalGridLineThicknessProperty =
            DependencyProperty.Register("HorizontalGridLineThickness", typeof(double), typeof(DataGrid),
                                        new FrameworkPropertyMetadata(1d, new PropertyChangedCallback(OnNotifyGridLinePropertyChanged)));

    public double HorizontalGridLineThickness
    {
        get { return (double)GetValue(HorizontalGridLineThicknessProperty); }
        set { SetValue(HorizontalGridLineThicknessProperty, value); }
    }

    public static readonly DependencyProperty VerticalGridLineThicknessProperty =
                DependencyProperty.Register("VerticalGridLineThickness", typeof(double), typeof(DataGrid),
                                            new FrameworkPropertyMetadata(1d, new PropertyChangedCallback(OnNotifyGridLinePropertyChanged)));


    public double VerticalGridLineThickness
    {
        get { return (double)GetValue(VerticalGridLineThicknessProperty); }
        set { SetValue(VerticalGridLineThicknessProperty, value); }
    }

#else
    internal double HorizontalGridLineThickness => 1.0;

    internal double VerticalGridLineThickness => 1.0;
#endif


    protected override bool IsItemItsOwnContainerOverride(object item)
    {
        return item is DataGridRow;
    }

    protected override DependencyObject GetContainerForItemOverride()
    {
        return new DataGridRow();
    }

    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);

        var row = (DataGridRow)element;
        if (row.DataGridOwner != this)
        {
            row.Tracker.StartTracking(ref _rowTrackingRoot);
            if (item == CollectionView.NewItemPlaceholder ||
                (IsAddingNewItem && item == EditableItems.CurrentAddItem))
                row.IsNewItem = true;
            else
                row.ClearValue(DataGridRow.IsNewItemPropertyKey);
            EnsureInternalScrollControls();
            EnqueueNewItemMarginComputation();
        }

        row.PrepareRow(item, this);
        OnLoadingRow(new DataGridRowEventArgs(row));
    }

    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        base.ClearContainerForItemOverride(element, item);

        var row = (DataGridRow)element;
        if (row.DataGridOwner == this)
        {
            row.Tracker.StopTracking(ref _rowTrackingRoot);
            row.ClearValue(DataGridRow.IsNewItemPropertyKey);
            EnqueueNewItemMarginComputation();
        }

        OnUnloadingRow(new DataGridRowEventArgs(row));
        row.ClearRow(this);
    }

    private void UpdateColumnsOnRows(NotifyCollectionChangedEventArgs e)
    {
        var tracker = _rowTrackingRoot;
        while (tracker != null)
        {
            tracker.Container.OnColumnsChanged(InternalColumns, e);
            tracker = tracker.Next;
        }
    }

    public Style RowStyle
    {
        get => (Style)GetValue(RowStyleProperty);
        set => SetValue(RowStyleProperty, value);
    }

    public static readonly DependencyProperty RowStyleProperty =
        DependencyProperty.Register("RowStyle", typeof(Style), typeof(DataGrid),
            new FrameworkPropertyMetadata(null, OnRowStyleChanged));

    private static void OnRowStyleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        d.CoerceValue(ItemContainerStyleProperty);
    }

    private static object OnCoerceItemContainerStyle(DependencyObject d, object baseValue)
    {
        if (!DataGridHelper.IsDefaultValue(d, RowStyleProperty)) return d.GetValue(RowStyleProperty);

        return baseValue;
    }

    public ControlTemplate RowValidationErrorTemplate
    {
        get => (ControlTemplate)GetValue(RowValidationErrorTemplateProperty);
        set => SetValue(RowValidationErrorTemplateProperty, value);
    }

    public static readonly DependencyProperty RowValidationErrorTemplateProperty =
        DependencyProperty.Register("RowValidationErrorTemplate", typeof(ControlTemplate), typeof(DataGrid),
            new FrameworkPropertyMetadata(null, OnNotifyRowPropertyChanged));

    public ObservableCollection<ValidationRule> RowValidationRules { get; }

    private void OnRowValidationRulesChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        EnsureItemBindingGroup();

        // only update the ItemBindingGroup if it's not user created.
        if (_defaultBindingGroup != null)
        {
            if (ReferenceEquals(ItemBindingGroup, _defaultBindingGroup))
                switch (e.Action)
                {
                    case NotifyCollectionChangedAction.Add:
                        foreach (ValidationRule rule in e.NewItems) _defaultBindingGroup.ValidationRules.Add(rule);

                        break;

                    case NotifyCollectionChangedAction.Remove:
                        foreach (ValidationRule rule in e.OldItems) _defaultBindingGroup.ValidationRules.Remove(rule);

                        break;

                    case NotifyCollectionChangedAction.Replace:
                        foreach (ValidationRule rule in e.OldItems) _defaultBindingGroup.ValidationRules.Remove(rule);

                        foreach (ValidationRule rule in e.NewItems) _defaultBindingGroup.ValidationRules.Add(rule);

                        break;

                    case NotifyCollectionChangedAction.Reset:
                        _defaultBindingGroup.ValidationRules.Clear();
                        break;
                }
            else
                _defaultBindingGroup = null;
        }
    }

    public StyleSelector RowStyleSelector
    {
        get => (StyleSelector)GetValue(RowStyleSelectorProperty);
        set => SetValue(RowStyleSelectorProperty, value);
    }

    public static readonly DependencyProperty RowStyleSelectorProperty =
        DependencyProperty.Register("RowStyleSelector", typeof(StyleSelector), typeof(DataGrid),
            new FrameworkPropertyMetadata(null, OnRowStyleSelectorChanged));

    private static void OnRowStyleSelectorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        d.CoerceValue(ItemContainerStyleSelectorProperty);
    }

    private static object OnCoerceItemContainerStyleSelector(DependencyObject d, object baseValue)
    {
        if (!DataGridHelper.IsDefaultValue(d, RowStyleSelectorProperty)) return d.GetValue(RowStyleSelectorProperty);

        return baseValue;
    }

    private static object OnCoerceIsSynchronizedWithCurrentItem(DependencyObject d, object baseValue)
    {
        var dataGrid = (DataGrid)d;
        if (dataGrid.SelectionUnit == DataGridSelectionUnit.Cell)
            // IsSynchronizedWithCurrentItem makes IsSelected=true on the current row.
            // When SelectionUnit is Cell, we should not allow row selection.
            return false;

        return baseValue;
    }

    public Brush RowBackground
    {
        get => (Brush)GetValue(RowBackgroundProperty);
        set => SetValue(RowBackgroundProperty, value);
    }

    public static readonly DependencyProperty RowBackgroundProperty =
        DependencyProperty.Register("RowBackground", typeof(Brush), typeof(DataGrid),
            new FrameworkPropertyMetadata(null, OnNotifyRowPropertyChanged));

    public Brush AlternatingRowBackground
    {
        get => (Brush)GetValue(AlternatingRowBackgroundProperty);
        set => SetValue(AlternatingRowBackgroundProperty, value);
    }

    public static readonly DependencyProperty AlternatingRowBackgroundProperty =
        DependencyProperty.Register("AlternatingRowBackground", typeof(Brush), typeof(DataGrid),
            new FrameworkPropertyMetadata(null, OnNotifyDataGridAndRowPropertyChanged));

    private static object OnCoerceAlternationCount(DependencyObject d, object baseValue)
    {
        // Only check AlternatingRowBackground if the value isn't already set
        // to something that can use it.
        if ((int)baseValue < 2)
        {
            var dataGrid = (DataGrid)d;
            if (dataGrid.AlternatingRowBackground != null)
                // There is an alternate background, coerce to 2.
                return 2;
        }

        return baseValue;
    }

    public double RowHeight
    {
        get => (double)GetValue(RowHeightProperty);
        set => SetValue(RowHeightProperty, value);
    }

    public static readonly DependencyProperty RowHeightProperty =
        DependencyProperty.Register("RowHeight", typeof(double), typeof(DataGrid),
            new FrameworkPropertyMetadata(double.NaN, OnNotifyCellsPresenterPropertyChanged));

    public double MinRowHeight
    {
        get => (double)GetValue(MinRowHeightProperty);
        set => SetValue(MinRowHeightProperty, value);
    }

    public static readonly DependencyProperty MinRowHeightProperty =
        DependencyProperty.Register("MinRowHeight", typeof(double), typeof(DataGrid),
            new FrameworkPropertyMetadata(0.0, OnNotifyCellsPresenterPropertyChanged));

    internal Visibility PlaceholderVisibility { get; private set; } = Visibility.Collapsed;

    public event EventHandler<DataGridRowEventArgs> LoadingRow;

    public event EventHandler<DataGridRowEventArgs> UnloadingRow;

    protected virtual void OnLoadingRow(DataGridRowEventArgs e)
    {
        if (LoadingRow != null) LoadingRow(this, e);

        var row = e.Row;
        if (row.DetailsVisibility == Visibility.Visible && row.DetailsPresenter != null)
            // Invoke LoadingRowDetails, but only after the details template is expanded (so DetailsElement will be available).
            Dispatcher.CurrentDispatcher.BeginInvoke(new DispatcherOperationCallback(DelayedOnLoadingRowDetails),
                DispatcherPriority.Loaded, row);
    }

    internal static object DelayedOnLoadingRowDetails(object arg)
    {
        var row = (DataGridRow)arg;
        var dataGrid = row.DataGridOwner;

        dataGrid?.OnLoadingRowDetailsWrapper(row);

        return null;
    }

    protected virtual void OnUnloadingRow(DataGridRowEventArgs e)
    {
        if (UnloadingRow != null) UnloadingRow(this, e);

        var row = e.Row;
        OnUnloadingRowDetailsWrapper(row);
    }


    public double RowHeaderWidth
    {
        get => (double)GetValue(RowHeaderWidthProperty);
        set => SetValue(RowHeaderWidthProperty, value);
    }

    public static readonly DependencyProperty RowHeaderWidthProperty =
        DependencyProperty.Register("RowHeaderWidth", typeof(double), typeof(DataGrid),
            new FrameworkPropertyMetadata(double.NaN, OnNotifyRowHeaderWidthPropertyChanged));

    public double RowHeaderActualWidth
    {
        get => (double)GetValue(RowHeaderActualWidthProperty);
        internal set => SetValue(RowHeaderActualWidthPropertyKey, value);
    }

    private static readonly DependencyPropertyKey RowHeaderActualWidthPropertyKey =
        DependencyProperty.RegisterReadOnly("RowHeaderActualWidth", typeof(double), typeof(DataGrid),
            new FrameworkPropertyMetadata(0.0, OnNotifyRowHeaderPropertyChanged));

    public static readonly DependencyProperty RowHeaderActualWidthProperty =
        RowHeaderActualWidthPropertyKey.DependencyProperty;

    public double ColumnHeaderHeight
    {
        get => (double)GetValue(ColumnHeaderHeightProperty);
        set => SetValue(ColumnHeaderHeightProperty, value);
    }

    public static readonly DependencyProperty ColumnHeaderHeightProperty =
        DependencyProperty.Register("ColumnHeaderHeight", typeof(double), typeof(DataGrid),
            new FrameworkPropertyMetadata(double.NaN, OnNotifyColumnHeaderPropertyChanged));

    public DataGridHeadersVisibility HeadersVisibility
    {
        get => (DataGridHeadersVisibility)GetValue(HeadersVisibilityProperty);
        set => SetValue(HeadersVisibilityProperty, value);
    }

    public static readonly DependencyProperty HeadersVisibilityProperty =
        DependencyProperty.Register("HeadersVisibility", typeof(DataGridHeadersVisibility), typeof(DataGrid),
            new FrameworkPropertyMetadata(DataGridHeadersVisibility.All));

    private static void OnNotifyRowHeaderWidthPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dataGrid = (DataGrid)d;
        var newValue = (double)e.NewValue;

        if (!double.IsNaN(newValue))
            dataGrid.RowHeaderActualWidth = newValue;
        else
            // If we're entering Auto mode we need to reset the RowHeaderActualWidth
            // because the previous explicit value may have been bigger than the Auto width.
            dataGrid.RowHeaderActualWidth = 0.0;

        OnNotifyRowHeaderPropertyChanged(d, e);
    }

    private void ResetRowHeaderActualWidth()
    {
        if (double.IsNaN(RowHeaderWidth)) RowHeaderActualWidth = 0.0;
    }


    public void SetDetailsVisibilityForItem(object item, Visibility detailsVisibility)
    {
        ItemAttachedStorage.SetValue(item, DataGridRow.DetailsVisibilityProperty, detailsVisibility);

        var row = (DataGridRow)ItemContainerGenerator.ContainerFromItem(item);
        row?.DetailsVisibility = detailsVisibility;
    }

    public Visibility GetDetailsVisibilityForItem(object item)
    {
        if (ItemAttachedStorage.TryGetValue(item, DataGridRow.DetailsVisibilityProperty, out var detailsVisibility))
            return (Visibility)detailsVisibility;

        var row = (DataGridRow)ItemContainerGenerator.ContainerFromItem(item);
        if (row != null) return row.DetailsVisibility;

        // If we dont have a row, we can infer it's Visibility from the current RowDetailsVisibilityMode
        return RowDetailsVisibilityMode switch
        {
            DataGridRowDetailsVisibilityMode.VisibleWhenSelected => SelectedItems.Contains(item)
                ? Visibility.Visible
                : Visibility.Collapsed,
            DataGridRowDetailsVisibilityMode.Visible => Visibility.Visible,
            _ => Visibility.Collapsed
        };
    }

    public void ClearDetailsVisibilityForItem(object item)
    {
        ItemAttachedStorage.ClearValue(item, DataGridRow.DetailsVisibilityProperty);

        var row = (DataGridRow)ItemContainerGenerator.ContainerFromItem(item);
        row?.ClearValue(DataGridRow.DetailsVisibilityProperty);
    }

    internal DataGridItemAttachedStorage ItemAttachedStorage { get; } = new();

    private bool ShouldSelectRowHeader =>
        _selectionAnchor != null && SelectedItems.Contains(_selectionAnchor.Value.Item) &&
        SelectionUnit == DataGridSelectionUnit.CellOrRowHeader &&
        (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift;


    public Style CellStyle
    {
        get => (Style)GetValue(CellStyleProperty);
        set => SetValue(CellStyleProperty, value);
    }

    public static readonly DependencyProperty CellStyleProperty =
        DependencyProperty.Register("CellStyle", typeof(Style), typeof(DataGrid),
            new FrameworkPropertyMetadata(null, OnNotifyColumnAndCellPropertyChanged));

    public Style ColumnHeaderStyle
    {
        get => (Style)GetValue(ColumnHeaderStyleProperty);
        set => SetValue(ColumnHeaderStyleProperty, value);
    }

    public static readonly DependencyProperty ColumnHeaderStyleProperty =
        DependencyProperty.Register("ColumnHeaderStyle", typeof(Style), typeof(DataGrid),
            new FrameworkPropertyMetadata(null, OnNotifyColumnAndColumnHeaderPropertyChanged));

    public Style RowHeaderStyle
    {
        get => (Style)GetValue(RowHeaderStyleProperty);
        set => SetValue(RowHeaderStyleProperty, value);
    }

    public static readonly DependencyProperty RowHeaderStyleProperty =
        DependencyProperty.Register("RowHeaderStyle", typeof(Style), typeof(DataGrid),
            new FrameworkPropertyMetadata(null, OnNotifyRowAndRowHeaderPropertyChanged));

    public DataTemplate RowHeaderTemplate
    {
        get => (DataTemplate)GetValue(RowHeaderTemplateProperty);
        set => SetValue(RowHeaderTemplateProperty, value);
    }

    public static readonly DependencyProperty RowHeaderTemplateProperty =
        DependencyProperty.Register("RowHeaderTemplate", typeof(DataTemplate), typeof(DataGrid),
            new FrameworkPropertyMetadata(null, OnNotifyRowAndRowHeaderPropertyChanged));

    public DataTemplateSelector RowHeaderTemplateSelector
    {
        get => (DataTemplateSelector)GetValue(RowHeaderTemplateSelectorProperty);
        set => SetValue(RowHeaderTemplateSelectorProperty, value);
    }

    public static readonly DependencyProperty RowHeaderTemplateSelectorProperty =
        DependencyProperty.Register("RowHeaderTemplateSelector", typeof(DataTemplateSelector), typeof(DataGrid),
            new FrameworkPropertyMetadata(null, OnNotifyRowAndRowHeaderPropertyChanged));

    public static ComponentResourceKey FocusBorderBrushKey => SystemResourceKey.DataGridFocusBorderBrushKey;

    public static IValueConverter HeadersVisibilityConverter
    {
        get
        {
            // This is delay created in case the template doesn't use it.
            _headersVisibilityConverter ??= new DataGridHeadersVisibilityToVisibilityConverter();

            return _headersVisibilityConverter;
        }
    }

    public static IValueConverter RowDetailsScrollingConverter
    {
        get
        {
            // This is delay created in case the template doesn't use it.
            _rowDetailsScrollingConverter ??= new BooleanToSelectiveScrollingOrientationConverter();

            return _rowDetailsScrollingConverter;
        }
    }


    public ScrollBarVisibility HorizontalScrollBarVisibility
    {
        get => (ScrollBarVisibility)GetValue(HorizontalScrollBarVisibilityProperty);
        set => SetValue(HorizontalScrollBarVisibilityProperty, value);
    }

    public static readonly DependencyProperty HorizontalScrollBarVisibilityProperty =
        ScrollViewer.HorizontalScrollBarVisibilityProperty.AddOwner(typeof(DataGrid),
            new FrameworkPropertyMetadata(ScrollBarVisibility.Auto));

    public ScrollBarVisibility VerticalScrollBarVisibility
    {
        get => (ScrollBarVisibility)GetValue(VerticalScrollBarVisibilityProperty);
        set => SetValue(VerticalScrollBarVisibilityProperty, value);
    }

    public static readonly DependencyProperty VerticalScrollBarVisibilityProperty =
        ScrollViewer.VerticalScrollBarVisibilityProperty.AddOwner(typeof(DataGrid),
            new FrameworkPropertyMetadata(ScrollBarVisibility.Auto));

    public void ScrollIntoView(object item)
    {
        ArgumentNullException.ThrowIfNull(item);

        ScrollIntoView(NewItemInfo(item));
    }

    internal void ScrollIntoView(ItemInfo info)
    {
        if (ItemContainerGenerator.Status == GeneratorStatus.ContainersGenerated)
            OnBringItemIntoView(info);
        else
            // The items aren't generated, try at a later time
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new DispatcherOperationCallback(OnBringItemIntoView),
                info);
    }

    public void ScrollIntoView(object item, DataGridColumn column)
    {
        var info = item == null ? null : NewItemInfo(item);
        ScrollIntoView(info, column);
    }

    private void ScrollIntoView(ItemInfo info, DataGridColumn column)
    {
        if (column == null)
        {
            ScrollIntoView(info);
            return;
        }

        if (!column.IsVisible) return;

        if (ItemContainerGenerator.Status == GeneratorStatus.ContainersGenerated)
        {
            // Scroll by column only
            if (info == null)
                ScrollColumnIntoView(column);
            else
                ScrollCellIntoView(info, column);
        }
        else
        {
            // The items aren't generated, try at a later time
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new DispatcherOperationCallback(OnScrollIntoView),
                new object[] { info, column });
        }
    }

    private object OnScrollIntoView(object arg)
    {
        if (arg is object[] arguments)
        {
            if (arguments[0] != null)
                ScrollCellIntoView((ItemInfo)arguments[0], (DataGridColumn)arguments[1]);
            else
                ScrollColumnIntoView((DataGridColumn)arguments[1]);
        }
        else
        {
            OnBringItemIntoView((ItemInfo)arg);
        }

        return null;
    }

    private void ScrollColumnIntoView(DataGridColumn column)
    {
        if (_rowTrackingRoot != null)
        {
            var row = _rowTrackingRoot.Container;
            if (row != null)
            {
                var columnIndex = InternalColumns.IndexOf(column);
                row.ScrollCellIntoView(columnIndex);
            }
        }
    }

    // TODO: Consider making a protected virtual so that sub-classes can customize the behavior
    private void ScrollCellIntoView(ItemInfo info, DataGridColumn column)
    {
        Debug.Assert(info != null, "info is null.");
        Debug.Assert(column != null, "column is null.");

        if (!column.IsVisible) return;

        // Devirtualize the concerned row if it is not already
        if (ContainerFromItemInfo(info) is not DataGridRow row)
        {
            OnBringItemIntoView(info);
            UpdateLayout();
            row = ContainerFromItemInfo(info) as DataGridRow;
        }
        else
        {
            // Ensures that row is brought into viewport
            row.BringIntoView();

            // There happens to be a subtle implication of calling BringIntoView
            // on the row but then not flushing the ScrollViewer's command queue,
            // which is that any subsequent MakeVisible call gets coalesced over
            // this one. Eg. In cases like Ctrl+Home/Key.Up/Key.Down there is
            // a synchronous call to give keyboard focus to the cell which causes
            // a MakeVisible to be enqueued for the cell. This essentially eats up
            // the previous MakeVisible on the row and thus the row never entirely
            // comes into view. Some margin between the cell and the row bounds
            // is clipped off screen. This issue was discovered building the
            // DrtContainerVirtualization suite for DRTControls where we accurately
            // verify Arrange positions.
            UpdateLayout();
        }

        // Use the row to scroll cell into view.
        if (row != null)
        {
            var columnIndex = InternalColumns.IndexOf(column);
            row.ScrollCellIntoView(columnIndex);
        }
    }

    protected override void OnIsMouseCapturedChanged(DependencyPropertyChangedEventArgs e)
    {
        if (!IsMouseCaptured)
            // When capture is lost, stop auto-scrolling
            StopAutoScroll();

        base.OnIsMouseCapturedChanged(e);
    }

    private void StartAutoScroll()
    {
        if (_autoScrollTimer == null)
        {
            _hasAutoScrolled = false;

            // Same priority as ListBox. Currently choosing SystemIdle over ApplicationIdle since the layout
            // manger will do some work (sometimes) at ApplicationIdle.
            _autoScrollTimer = new DispatcherTimer(DispatcherPriority.SystemIdle)
            {
                Interval = AutoScrollTimeout
            };
            _autoScrollTimer.Tick += OnAutoScrollTimeout;
            _autoScrollTimer.Start();
        }
    }

    private void StopAutoScroll()
    {
        if (_autoScrollTimer != null)
        {
            _autoScrollTimer.Stop();
            _autoScrollTimer = null;
            _hasAutoScrolled = false;
        }
    }

    private void OnAutoScrollTimeout(object sender, EventArgs e)
    {
        if (Mouse.LeftButton == MouseButtonState.Pressed)
            DoAutoScroll();
        else
            StopAutoScroll();
    }

    private new bool DoAutoScroll()
    {
        Debug.Assert(_isDraggingSelection, "DoAutoScroll should only be called when dragging selection.");

        var position = RelativeMousePosition;
        if (position != RelativeMousePositions.Over)
        {
            // Get the cell that is nearest the mouse position and is
            // not being clipped by the ScrollViewer.
            var cell = GetCellNearMouse();
            if (cell != null)
            {
                var column = cell.Column;
                var info = ItemInfoFromContainer(cell.RowOwner);

                // Based on the position of the mouse relative to the field
                // of cells, choose the cell that is towards the mouse.
                // Note: This assumes a grid layout.
                if (IsMouseToLeft(position))
                {
                    var columnIndex = column.DisplayIndex;
                    if (columnIndex > 0) column = ColumnFromDisplayIndex(columnIndex - 1);
                }
                else if (IsMouseToRight(position))
                {
                    var columnIndex = column.DisplayIndex;
                    if (columnIndex < InternalColumns.Count - 1) column = ColumnFromDisplayIndex(columnIndex + 1);
                }

                if (IsMouseAbove(position))
                {
                    var rowIndex = info.Index;
                    if (rowIndex > 0) info = ItemInfoFromIndex(rowIndex - 1);
                }
                else if (IsMouseBelow(position))
                {
                    var rowIndex = info.Index;
                    if (rowIndex < Items.Count - 1) info = ItemInfoFromIndex(rowIndex + 1);
                }

                if (_isRowDragging)
                {
                    // Perform a row header drag-select
                    OnBringItemIntoView(info);
                    var row = (DataGridRow)ItemContainerGenerator.ContainerFromIndex(info.Index);
                    if (row != null)
                    {
                        _hasAutoScrolled = true;
                        HandleSelectionForRowHeaderAndDetailsInput(row, /* startDragging = */ false);
                        SetCurrentItem(info.Item);
                        return true;
                    }
                }
                else
                {
                    // Perform a cell drag-select
                    ScrollCellIntoView(info, column);
                    cell = TryFindCell(info, column);
                    if (cell != null)
                    {
                        _hasAutoScrolled = true;
                        HandleSelectionForCellInput(cell, /* startDragging = */ false, /* allowsExtendSelect = */
                            true, /* allowsMinimalSelect = */ true);
                        cell.Focus();
                        return true;
                    }
                }
            }
        }

        return false;
    }

    protected internal override bool HandlesScrolling => true;

    internal Panel InternalItemsHost
    {
        get => _internalItemsHost;
        set
        {
            if (_internalItemsHost != value)
            {
                _internalItemsHost = value;
                if (_internalItemsHost != null)
                {
                    DetermineItemsHostStarBehavior();
                    EnsureInternalScrollControls();
                }
            }
        }
    }

    internal ScrollViewer InternalScrollHost
    {
        get
        {
            EnsureInternalScrollControls();
            return _internalScrollHost;
        }
    }

    internal ScrollContentPresenter InternalScrollContentPresenter
    {
        get
        {
            EnsureInternalScrollControls();
            return _internalScrollContentPresenter;
        }
    }

    private void DetermineItemsHostStarBehavior()
    {
        var panel = _internalItemsHost as VirtualizingStackPanel;
        panel?.IgnoreMaxDesiredSize = InternalColumns.HasVisibleStarColumns;
    }

    private void EnsureInternalScrollControls()
    {
        if (_internalScrollContentPresenter == null)
        {
            if (_internalItemsHost != null)
            {
                _internalScrollContentPresenter =
                    DataGridHelper.FindVisualParent<ScrollContentPresenter>(_internalItemsHost);
            }
            else if (_rowTrackingRoot != null)
            {
                var row = _rowTrackingRoot.Container;
                _internalScrollContentPresenter = DataGridHelper.FindVisualParent<ScrollContentPresenter>(row);
            }

            _internalScrollContentPresenter?.SizeChanged += OnInternalScrollContentPresenterSizeChanged;
        }

        if (_internalScrollHost == null)
        {
            if (_internalItemsHost != null)
            {
                _internalScrollHost = DataGridHelper.FindVisualParent<ScrollViewer>(_internalItemsHost);
            }
            else if (_rowTrackingRoot != null)
            {
                var row = _rowTrackingRoot.Container;
                _internalScrollHost = DataGridHelper.FindVisualParent<ScrollViewer>(row);
            }

            if (_internalScrollHost != null)
            {
                Binding horizontalOffsetBinding = new("ContentHorizontalOffset")
                {
                    Source = _internalScrollHost
                };
                SetBinding(HorizontalScrollOffsetProperty, horizontalOffsetBinding);
            }
        }
    }

    private void CleanUpInternalScrollControls()
    {
        BindingOperations.ClearBinding(this, HorizontalScrollOffsetProperty);
        _internalScrollHost = null;
        _internalScrollContentPresenter?.SizeChanged -= OnInternalScrollContentPresenterSizeChanged;
        _internalScrollContentPresenter = null;
    }

    private void OnInternalScrollContentPresenterSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (_internalScrollContentPresenter != null &&
            !_internalScrollContentPresenter.CanContentScroll)
            OnViewportSizeChanged(e.PreviousSize, e.NewSize);
    }

    internal void OnViewportSizeChanged(Size oldSize, Size newSize)
    {
        if (!InternalColumns.ColumnWidthsComputationPending)
        {
            var widthChange = newSize.Width - oldSize.Width;
            if (!DoubleUtil.AreClose(widthChange, 0.0))
            {
                _finalViewportWidth = newSize.Width;
                if (!_viewportWidthChangeNotificationPending)
                {
                    _originalViewportWidth = oldSize.Width;
                    Dispatcher.BeginInvoke(new DispatcherOperationCallback(OnDelayedViewportWidthChanged),
                        DispatcherPriority.Loaded, this);
                    _viewportWidthChangeNotificationPending = true;
                }
            }
        }
    }

    private object OnDelayedViewportWidthChanged(object args)
    {
        if (!_viewportWidthChangeNotificationPending) return null;

        var widthChange = _finalViewportWidth - _originalViewportWidth;
        if (!DoubleUtil.AreClose(widthChange, 0.0))
        {
            NotifyPropertyChanged(this,
                "ViewportWidth",
                new DependencyPropertyChangedEventArgs(),
                DataGridNotificationTarget.CellsPresenter | DataGridNotificationTarget.ColumnHeadersPresenter |
                DataGridNotificationTarget.ColumnCollection);

            var totalAvailableWidth = _finalViewportWidth;
            totalAvailableWidth -= CellsPanelHorizontalOffset;
            InternalColumns.RedistributeColumnWidthsOnAvailableSpaceChange(widthChange, totalAvailableWidth);
        }

        _viewportWidthChangeNotificationPending = false;
        return null;
    }

    internal void OnHasVisibleStarColumnsChanged()
    {
        DetermineItemsHostStarBehavior();
    }

    internal static readonly DependencyProperty HorizontalScrollOffsetProperty =
        DependencyProperty.Register(
            "HorizontalScrollOffset",
            typeof(double),
            typeof(DataGrid),
            new FrameworkPropertyMetadata(0d, OnNotifyHorizontalOffsetPropertyChanged));

    internal double HorizontalScrollOffset => (double)GetValue(HorizontalScrollOffsetProperty);


    public static readonly RoutedCommand BeginEditCommand = new("BeginEdit", typeof(DataGrid));

    public static readonly RoutedCommand CommitEditCommand = new("CommitEdit", typeof(DataGrid));

    public static readonly RoutedCommand CancelEditCommand = new("CancelEdit", typeof(DataGrid));

    public static RoutedUICommand DeleteCommand => ApplicationCommands.Delete;

    private static void OnCanExecuteBeginEdit(object sender, CanExecuteRoutedEventArgs e)
    {
        ((DataGrid)sender).OnCanExecuteBeginEdit(e);
    }

    private static void OnExecutedBeginEdit(object sender, ExecutedRoutedEventArgs e)
    {
        ((DataGrid)sender).OnExecutedBeginEdit(e);
    }

    protected virtual void OnCanExecuteBeginEdit(CanExecuteRoutedEventArgs e)
    {
        var canExecute = !IsReadOnly && CurrentCellContainer != null && !IsEditingCurrentCell &&
                         !IsCurrentCellReadOnly && !HasCellValidationError;

        if (canExecute && HasRowValidationError)
        {
            var cellContainer = GetEventCellOrCurrentCell(e);
            if (cellContainer != null)
            {
                var rowItem = cellContainer.RowDataItem;

                // When there is a validation error, only allow editing on that row
                canExecute = IsAddingOrEditingRowItem(rowItem);
            }
            else
            {
                // Don't allow entering edit mode when there is a pending validation error
                canExecute = false;
            }
        }

        if (canExecute)
        {
            e.CanExecute = true;
            e.Handled = true;
        }
        else
        {
            e.ContinueRouting = true;
        }
    }

    protected virtual void OnExecutedBeginEdit(ExecutedRoutedEventArgs e)
    {
        var cell = CurrentCellContainer;
        if (cell != null && !cell.IsReadOnly && !cell.IsEditing)
        {
            var addedPlaceholder = false;
            var deselectedPlaceholder = false;
            var reselectPlaceholderCells = false;
            List<int> columnIndexRanges = null;
            var newItemIndex = -1;
            object newItem = null;
            var placeholderAtBeginning =
                EditableItems.NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning;

            if (IsNewItemPlaceholder(cell.RowDataItem))
            {
                // If editing the new item placeholder, then create a new item and edit that instead.
                if (SelectedItems.Contains(CollectionView.NewItemPlaceholder))
                {
                    // Unselect the NewItemPlaceholder and select the new row
                    UnselectItem(NewItemInfo(CollectionView.NewItemPlaceholder));
                    deselectedPlaceholder = true;
                }
                else
                {
                    // Cells will automatically unselect when the new item placeholder is removed, but we
                    // should reselect them on the new item.
                    newItemIndex = ItemContainerGenerator.IndexFromContainer(cell.RowOwner);
                    reselectPlaceholderCells = newItemIndex >= 0 &&
                                               SelectedCellsInternal.Intersects(newItemIndex, out columnIndexRanges);
                }

                newItem = AddNewItem();
                SetCurrentCellToNewItem(newItem); // Puts focus on the added row
                cell = CurrentCellContainer;
                if (CurrentCellContainer == null)
                {
                    // CurrentCellContainer becomes null if focus moves out of the datagrid
                    // Calling UpdateLayout instantiates the CurrentCellContainer
                    UpdateLayout();
                    cell = CurrentCellContainer;
                    if (cell != null && !cell.IsKeyboardFocusWithin) cell.Focus();
                }

                if (deselectedPlaceholder)
                    // Re-select the new item if the placeholder was selected before
                    SelectItem(NewItemInfo(newItem));
                else if (reselectPlaceholderCells)
                    // Re-select placeholder cells if they were selected before
                    using (UpdateSelectedCells())
                    {
                        var rowIndex = newItemIndex;

                        // When the placeholder is at the beginning, we don't hide it, so those cells need to be unselected.
                        // The cells to select are also now one row below.
                        if (placeholderAtBeginning)
                        {
                            SelectedCellsInternal.RemoveRegion(newItemIndex, 0, 1, Columns.Count);
                            rowIndex++;
                        }

                        for (int i = 0, count = columnIndexRanges.Count; i < count; i += 2)
                            SelectedCellsInternal.AddRegion(rowIndex, columnIndexRanges[i], 1,
                                columnIndexRanges[i + 1]);
                    }

                addedPlaceholder = true;
            }

            var editingEventArgs = e.Parameter as RoutedEventArgs;
            DataGridBeginningEditEventArgs beginningEditEventArgs = null;

            if (cell != null)
            {
                // Give the callback an opportunity to cancel edit mode
                beginningEditEventArgs =
                    new DataGridBeginningEditEventArgs(cell.Column, cell.RowOwner, editingEventArgs);
                OnBeginningEdit(beginningEditEventArgs);
            }

            if (cell == null || beginningEditEventArgs.Cancel)
            {
                // If CurrentCellContainer is null then cancel editing
                if (deselectedPlaceholder)
                    // If the new item placeholder was deselected and the new item was selected,
                    // de-select the new item. Selecting the new item placeholder comes at the end.
                    // This is to accomodate the scenario where the new item placeholder only appears
                    // when not editing a new item.
                    UnselectItem(NewItemInfo(newItem));
                else if (reselectPlaceholderCells && placeholderAtBeginning)
                    // When the placeholder is at the beginning, we need to unselect the added item cells.
                    SelectedCellsInternal.RemoveRegion(newItemIndex + 1, 0, 1, Columns.Count);

                if (addedPlaceholder)
                {
                    // The edit was canceled, cancel the new item
                    CancelRowItem();

                    // Display the new item placeholder again
                    UpdateNewItemPlaceholder( /* isAddingNewItem = */ false);

                    // Put focus back on the placeholder
                    SetCurrentItemToPlaceholder();
                }

                if (deselectedPlaceholder)
                    // If the new item placeholder was deselected, then select it again.
                    SelectItem(NewItemInfo(CollectionView.NewItemPlaceholder));
                else if (reselectPlaceholderCells)
                    for (int i = 0, count = columnIndexRanges.Count; i < count; i += 2)
                        SelectedCellsInternal.AddRegion(newItemIndex, columnIndexRanges[i], 1,
                            columnIndexRanges[i + 1]);
            }
            else
            {
                if (!addedPlaceholder && !IsEditingRowItem)
                {
                    EditRowItem(cell.RowDataItem);

                    var bindingGroup = cell.RowOwner.BindingGroup;
                    bindingGroup?.BeginEdit();

                    _editingRowInfo = ItemInfoFromContainer(cell.RowOwner);
                }

                cell.BeginEdit(editingEventArgs);
                cell.RowOwner.IsEditing = true;

                // Create a CellAutomationValueHolder object that has a binding to the content of the CurrentCell being  edited.
                // This is required to raise PropertyChanged AutomationEvent when cell is being edited manually.
                EnsureCellAutomationValueHolder(cell);
            }
        }

        // CancelEdit and CommitEdit rely on IsAddingNewItem and IsEditingRowItem
        CommandManager.InvalidateRequerySuggested();

        e.Handled = true;
    }

    private static void OnCanExecuteCommitEdit(object sender, CanExecuteRoutedEventArgs e)
    {
        ((DataGrid)sender).OnCanExecuteCommitEdit(e);
    }

    private static void OnExecutedCommitEdit(object sender, ExecutedRoutedEventArgs e)
    {
        ((DataGrid)sender).OnExecutedCommitEdit(e);
    }

    private DataGridCell GetEventCellOrCurrentCell(RoutedEventArgs e)
    {
        // If the command routed through a cell, then use that cell. Otherwise, use the current cell.
        var source = e.OriginalSource as UIElement;
        return source == this || source == null
            ? CurrentCellContainer
            : DataGridHelper.FindVisualParent<DataGridCell>(source);
    }

    private bool CanEndEdit(CanExecuteRoutedEventArgs e, bool commit)
    {
        var cellContainer = GetEventCellOrCurrentCell(e);
        if (cellContainer == null)
            // If there is no cell, then nothing can be determined. So, no edit could end.
            return false;

        var editingUnit = GetEditingUnit(e.Parameter);
        var editableItems = EditableItems;
        var rowItem = cellContainer.RowDataItem;

        // Check that there is an appropriate pending add or edit.
        // - If any cell is in edit mode
        // - OR If the editing unit is row AND one of:
        //   - There is a pending add OR
        //   - There is a pending edit
        return cellContainer.IsEditing ||
               (!HasCellValidationError &&
                IsAddingOrEditingRowItem(editingUnit, rowItem));
    }

    protected virtual void OnCanExecuteCommitEdit(CanExecuteRoutedEventArgs e)
    {
        if (CanEndEdit(e, /* commit = */ true))
        {
            e.CanExecute = true;
            e.Handled = true;
        }
        else
        {
            e.ContinueRouting = true;
        }
    }

    protected virtual void OnExecutedCommitEdit(ExecutedRoutedEventArgs e)
    {
        var cell = CurrentCellContainer;
        var validationPassed = true;
        if (cell != null)
        {
            var editingUnit = GetEditingUnit(e.Parameter);

            var eventCanceled = false;
            if (cell.IsEditing)
            {
                DataGridCellEditEndingEventArgs cellEditEndingEventArgs = new(cell.Column, cell.RowOwner,
                    cell.EditingElement, DataGridEditAction.Commit);
                OnCellEditEnding(cellEditEndingEventArgs);

                eventCanceled = cellEditEndingEventArgs.Cancel;
                if (!eventCanceled)
                {
                    validationPassed = cell.CommitEdit();
                    HasCellValidationError = !validationPassed;
                    UpdateCellAutomationValueHolder(cell);
                }
            }

            // Consider commiting the row if:
            // 1. Validation passed on the cell or no cell was in edit mode.
            // 2. A cell in edit mode didn't have it's ending edit event canceled.
            // 3. The row is being edited or added and being targeted directly.
            if (validationPassed &&
                !eventCanceled &&
                IsAddingOrEditingRowItem(editingUnit, cell.RowDataItem))
            {
                DataGridRowEditEndingEventArgs rowEditEndingEventArgs = new(cell.RowOwner, DataGridEditAction.Commit);
                OnRowEditEnding(rowEditEndingEventArgs);

                if (!rowEditEndingEventArgs.Cancel)
                {
                    var bindingGroup = cell.RowOwner.BindingGroup;
                    if (bindingGroup != null)
                    {
                        // CommitEdit will invoke the bindingGroup's ValidationRule's, so we need to make sure that all of the BindingExpressions
                        // have already registered with the BindingGroup.  Synchronously flushing the Dispatcher to DataBind priority lets us ensure this.
                        // Had we used BeginInvoke instead, IsEditing would not reflect the correct value.
                        Dispatcher.Invoke(new DispatcherOperationCallback(DoNothing), DispatcherPriority.DataBind,
                            bindingGroup);
                        validationPassed = bindingGroup.CommitEdit();
                    }

                    HasRowValidationError = !validationPassed;
                    if (validationPassed) CommitRowItem();
                }
            }

            if (validationPassed)
            {
                // Update the state of row editing
                UpdateRowEditing(cell);

                if (!cell.RowOwner.IsEditing) ReleaseCellAutomationValueHolders();
            }

            // CancelEdit and CommitEdit rely on IsAddingNewItem and IsEditingRowItem
            CommandManager.InvalidateRequerySuggested();
        }

        e.Handled = true;
    }

    private static object DoNothing(object arg)
    {
        return null;
    }

    private DataGridEditingUnit GetEditingUnit(object parameter)
    {
        // If the parameter contains a DataGridEditingUnit, then use it.
        // Otherwise, choose Cell if a cell is currently being edited, or Row if not.
        return parameter is not null and DataGridEditingUnit ? (DataGridEditingUnit)parameter :
            IsEditingCurrentCell ? DataGridEditingUnit.Cell : DataGridEditingUnit.Row;
    }

    public event EventHandler<DataGridRowEditEndingEventArgs> RowEditEnding;

    protected virtual void OnRowEditEnding(DataGridRowEditEndingEventArgs e)
    {
        if (RowEditEnding != null) RowEditEnding(this, e);

        if (AutomationPeer.ListenerExists(AutomationEvents.InvokePatternOnInvoked))
        {
            var peer = DataGridAutomationPeer.FromElement(this) as DataGridAutomationPeer;
            peer?.RaiseAutomationRowInvokeEvents(e.Row);
        }
    }

    public event EventHandler<DataGridCellEditEndingEventArgs> CellEditEnding;

    protected virtual void OnCellEditEnding(DataGridCellEditEndingEventArgs e)
    {
        if (CellEditEnding != null) CellEditEnding(this, e);

        if (AutomationPeer.ListenerExists(AutomationEvents.InvokePatternOnInvoked))
        {
            var peer = DataGridAutomationPeer.FromElement(this) as DataGridAutomationPeer;
            peer?.RaiseAutomationCellInvokeEvents(e.Column, e.Row);
        }
    }

    private static void OnCanExecuteCancelEdit(object sender, CanExecuteRoutedEventArgs e)
    {
        ((DataGrid)sender).OnCanExecuteCancelEdit(e);
    }

    private static void OnExecutedCancelEdit(object sender, ExecutedRoutedEventArgs e)
    {
        ((DataGrid)sender).OnExecutedCancelEdit(e);
    }

    protected virtual void OnCanExecuteCancelEdit(CanExecuteRoutedEventArgs e)
    {
        if (CanEndEdit(e, /* commit = */ false))
        {
            e.CanExecute = true;
            e.Handled = true;
        }
        else
        {
            e.ContinueRouting = true;
        }
    }

    protected virtual void OnExecutedCancelEdit(ExecutedRoutedEventArgs e)
    {
        var cell = CurrentCellContainer;
        if (cell != null)
        {
            var editingUnit = GetEditingUnit(e.Parameter);

            var eventCanceled = false;
            if (cell.IsEditing)
            {
                DataGridCellEditEndingEventArgs cellEditEndingEventArgs = new(cell.Column, cell.RowOwner,
                    cell.EditingElement, DataGridEditAction.Cancel);
                OnCellEditEnding(cellEditEndingEventArgs);

                eventCanceled = cellEditEndingEventArgs.Cancel;
                if (!eventCanceled)
                {
                    cell.CancelEdit();
                    HasCellValidationError = false;
                    UpdateCellAutomationValueHolder(cell);
                }
            }

            if (!eventCanceled &&
                IsAddingOrEditingRowItem(editingUnit, cell.RowDataItem))
            {
                var cancelAllowed = true;

                DataGridRowEditEndingEventArgs rowEditEndingEventArgs = new(cell.RowOwner, DataGridEditAction.Cancel);
                OnRowEditEnding(rowEditEndingEventArgs);
                cancelAllowed = !rowEditEndingEventArgs.Cancel;

                if (cancelAllowed)
                {
                    var bindingGroup = cell.RowOwner.BindingGroup;
                    bindingGroup?.CancelEdit();

                    CancelRowItem();
                }
            }

            // Update the state of row editing
            UpdateRowEditing(cell);

            if (!cell.RowOwner.IsEditing)
            {
                // Allow the user to cancel the row and avoid being locked to that row.
                // If the row is still not valid, it means that the source data is already
                // invalid, and that is OK.
                HasRowValidationError = false;

                ReleaseCellAutomationValueHolders();
            }

            // CancelEdit and CommitEdit rely on IsAddingNewItem and IsEditingRowItem
            CommandManager.InvalidateRequerySuggested();
        }

        e.Handled = true;
    }

    private static void OnCanExecuteDelete(object sender, CanExecuteRoutedEventArgs e)
    {
        ((DataGrid)sender).OnCanExecuteDelete(e);
    }

    private static void OnExecutedDelete(object sender, ExecutedRoutedEventArgs e)
    {
        ((DataGrid)sender).OnExecutedDelete(e);
    }

    protected virtual void OnCanExecuteDelete(CanExecuteRoutedEventArgs e)
    {
        e.CanExecute = CanUserDeleteRows && // User is allowed to delete
                       DataItemsSelected > 0 && // There is a selection
                       (_currentCellContainer == null || !_currentCellContainer.IsEditing); // Not editing a cell
        e.Handled = true;
    }

    protected virtual void OnExecutedDelete(ExecutedRoutedEventArgs e)
    {
        if (DataItemsSelected > 0)
        {
            var shouldDelete = false;
            var isEditingRowItem = IsEditingRowItem;
            if (isEditingRowItem || IsAddingNewItem)
            {
                // If editing or adding a row, cancel that edit.
                if (CancelEdit(DataGridEditingUnit.Row) && isEditingRowItem)
                    // If adding, we're done. If editing, then an actual delete
                    // needs to happen.
                    shouldDelete = true;
            }
            else
            {
                // There is no pending edit, just delete.
                shouldDelete = true;
            }

            if (shouldDelete)
            {
                // Normally, the current item will be within the selection,
                // determine a new item to select once the items are removed.
                var numSelected = SelectedItems.Count;
                var indexToSelect = -1;
                var currentInfo = CurrentInfo;

                // The current item is in the selection
                if (SelectedItems.Contains(currentInfo.Item))
                {
                    // Choose the smaller index between the anchor and the current item
                    // as the index to select after the items are removed.
                    indexToSelect = currentInfo.Index;
                    if (_selectionAnchor != null)
                    {
                        var anchorIndex = _selectionAnchor.Value.ItemInfo.Index;
                        if (anchorIndex >= 0 && anchorIndex < indexToSelect) indexToSelect = anchorIndex;
                    }

                    indexToSelect = Math.Min(Items.Count - numSelected - 1, indexToSelect);
                }

                // Save off the selected items. The selected items are going to be cleared
                // first as a performance optimization. When items are removed, they are checked
                // against the selected items to be removed from that collection. This can be slow
                // since each item could cause a linear search of the selected items collection.
                // Since it is known that all of the selected items are going to be deleted, they
                // can safely be unselected.
                ArrayList itemsToRemove = new(SelectedItems);

                using (UpdateSelectedCells())
                {
                    var alreadyUpdating = IsUpdatingSelectedItems;
                    if (!alreadyUpdating) BeginUpdateSelectedItems();

                    try
                    {
                        // Pre-emptively clear the selection lists
                        SelectedCellsInternal.ClearFullRows(SelectedItems);
                        SelectedItems.Clear();
                    }
                    finally
                    {
                        if (!alreadyUpdating) EndUpdateSelectedItems();
                    }
                }

                // We are not going to defer the rest of the selection change due to existing
                // Selector behavior. When an item is removed from the ItemsSource, the Selector
                // will immediately remove it from SelectedItems. In this process, it starts a
                // defer, which asserts because this code would have already started a defer.

                // Remove the items that are selected
                for (var i = 0; i < numSelected; i++)
                {
                    var itemToRemove = itemsToRemove[i];
                    if (itemToRemove != CollectionView.NewItemPlaceholder) EditableItems.Remove(itemToRemove);
                }

                // Select a new item
                if (indexToSelect >= 0)
                {
                    var itemToSelect = Items[indexToSelect];

                    // This should focus the row and bring it into view.
                    SetCurrentItem(itemToSelect);

                    // Since the current cell should be in view, there should be a container
                    var cell = CurrentCellContainer;
                    if (cell != null)
                    {
                        _selectionAnchor = null;
                        HandleSelectionForCellInput(cell, /* startDragging = */ false, /* allowsExtendSelect = */
                            false, /* allowsMinimalSelect = */ false);
                    }
                }
            }
        }

        e.Handled = true;
    }

    // set the CurrentCell to the newly-added item, using an accurate ItemInfo
    private void SetCurrentCellToNewItem(object newItem)
    {
        ItemInfo info = null;
        int index;

        // usually we know where to find the new item
        switch (EditableItems.NewItemPlaceholderPosition)
        {
            case NewItemPlaceholderPosition.AtEnd:
                index = Items.Count - 2;
                if (index >= 0 && EqualsEx(newItem, Items[index])) info = ItemInfoFromIndex(index);
                break;

            case NewItemPlaceholderPosition.AtBeginning:
                index = 1;
                if (index < Items.Count && EqualsEx(newItem, Items[index])) info = ItemInfoFromIndex(index);
                break;
        }

        // but if it's not where we expect, find it the hard way
        if (info == null) info = ItemInfoFromIndex(Items.IndexOf(newItem));

        // set CurrentCell to the corresponding cell info
        var currentCell = CurrentCell;
        currentCell = info != null
            ? new DataGridCellInfo(info, currentCell.Column, this)
            : DataGridCellInfo.CreatePossiblyPartialCellInfo(newItem, currentCell.Column, this);
        SetCurrentValueInternal(CurrentCellProperty, currentCell);
    }


    public bool IsReadOnly
    {
        get => (bool)GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
    }

    public static readonly DependencyProperty IsReadOnlyProperty =
        DependencyProperty.Register("IsReadOnly", typeof(bool), typeof(DataGrid),
            new FrameworkPropertyMetadata(false, OnIsReadOnlyChanged));

    private static void OnIsReadOnlyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if ((bool)e.NewValue)
            // When going from R/W to R/O, cancel any current edits
            ((DataGrid)d).CancelAnyEdit();

        // re-evalutate the BeginEdit command's CanExecute.
        CommandManager.InvalidateRequerySuggested();

        d.CoerceValue(CanUserAddRowsProperty);
        d.CoerceValue(CanUserDeleteRowsProperty);

        // Affects the IsReadOnly property on cells
        OnNotifyColumnAndCellPropertyChanged(d, e);
    }

    public object CurrentItem
    {
        get => GetValue(CurrentItemProperty);
        set => SetValue(CurrentItemProperty, value);
    }

    public static readonly DependencyProperty CurrentItemProperty =
        DependencyProperty.Register("CurrentItem", typeof(object), typeof(DataGrid),
            new FrameworkPropertyMetadata(null, OnCurrentItemChanged));

    private static void OnCurrentItemChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dataGrid = (DataGrid)d;
        var currentCell = dataGrid.CurrentCell;
        var newItem = e.NewValue;

        if (currentCell.Item != newItem)
            // Update the CurrentCell structure with the new item
            dataGrid.SetCurrentValueInternal(CurrentCellProperty,
                DataGridCellInfo.CreatePossiblyPartialCellInfo(newItem, currentCell.Column, dataGrid));

        // the RowHeaders need to know when the current item changes so they can update their Visual State.
        OnNotifyRowHeaderPropertyChanged(d, e);
    }

    private void SetCurrentItem(object item)
    {
        // don't set UnsetValue - it's equivalent to ClearValue, which removes data-binding
        if (item == DependencyProperty.UnsetValue)
            item = null;

        SetCurrentValueInternal(CurrentItemProperty, item);
    }

    public DataGridColumn CurrentColumn
    {
        get => (DataGridColumn)GetValue(CurrentColumnProperty);
        set => SetValue(CurrentColumnProperty, value);
    }

    public static readonly DependencyProperty CurrentColumnProperty =
        DependencyProperty.Register("CurrentColumn", typeof(DataGridColumn), typeof(DataGrid),
            new FrameworkPropertyMetadata(null, OnCurrentColumnChanged));

    private static void OnCurrentColumnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dataGrid = (DataGrid)d;
        var currentCell = dataGrid.CurrentCell;
        var newColumn = (DataGridColumn)e.NewValue;

        if (currentCell.Column != newColumn)
            // Update the CurrentCell structure with the new column
            dataGrid.SetCurrentValueInternal(CurrentCellProperty,
                DataGridCellInfo.CreatePossiblyPartialCellInfo(currentCell.Item, newColumn, dataGrid));
    }

    public DataGridCellInfo CurrentCell
    {
        get => (DataGridCellInfo)GetValue(CurrentCellProperty);
        set => SetValue(CurrentCellProperty, value);
    }

    public static readonly DependencyProperty CurrentCellProperty =
        DependencyProperty.Register("CurrentCell", typeof(DataGridCellInfo), typeof(DataGrid),
            new FrameworkPropertyMetadata(DataGridCellInfo.Unset, OnCurrentCellChanged));

    private static void OnCurrentCellChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dataGrid = (DataGrid)d;
        var oldCell = (DataGridCellInfo)e.OldValue;
        var currentCell = (DataGridCellInfo)e.NewValue;

        if (dataGrid.CurrentItem != currentCell.Item) dataGrid.SetCurrentItem(currentCell.Item);

        if (dataGrid.CurrentColumn != currentCell.Column)
            dataGrid.SetCurrentValueInternal(CurrentColumnProperty, currentCell.Column);

        if (dataGrid._currentCellContainer != null)
        {
            // _currentCellContainer should still be the old container and not the new one.
            // If _currentCellContainer were null, then it should mean that no BeginEdit was called
            // so, we shouldn't be missing any EndEdits.
            if ((dataGrid.IsAddingNewItem || dataGrid.IsEditingRowItem) && oldCell.Item != currentCell.Item)
                // There is a row edit pending and the current cell changed to another row.
                // Commit the row, which also commits the cell.
                dataGrid.EndEdit(CommitEditCommand, dataGrid._currentCellContainer,
                    DataGridEditingUnit.Row, /* exitEditingMode = */ true);
            else if (dataGrid._currentCellContainer.IsEditing)
                // Only the cell needs to commit.
                dataGrid.EndEdit(CommitEditCommand, dataGrid._currentCellContainer,
                    DataGridEditingUnit.Cell, /* exitEditingMode = */ true);
        }

        var oldCellContainer = dataGrid._currentCellContainer;
        dataGrid._currentCellContainer = null;

        if (currentCell.IsValid && dataGrid.IsKeyboardFocusWithin)
        {
            // If CurrentCell was set by the user and not through a focus change,
            // then focus must be updated, but only when the DataGrid already
            // has focus.
            var cell = dataGrid._pendingCurrentCellContainer;
            if (cell == null)
            {
                cell = dataGrid.CurrentCellContainer;
                if (cell == null)
                {
                    // The cell might be virtualized. Try to devirtualize by scrolling.
                    dataGrid.ScrollCellIntoView(currentCell.ItemInfo, currentCell.Column);
                    cell = dataGrid.CurrentCellContainer;
                }
            }

            if (cell != null)
            {
                if (!cell.IsKeyboardFocusWithin) cell.Focus();

                if (oldCellContainer != cell)
                {
                    oldCellContainer?.NotifyCurrentCellContainerChanged();

                    cell.NotifyCurrentCellContainerChanged();
                }
            }
            else
            {
                oldCellContainer?.NotifyCurrentCellContainerChanged();
            }
        }

        dataGrid.OnCurrentCellChanged(EventArgs.Empty);
    }

    public event EventHandler<EventArgs> CurrentCellChanged;

    protected virtual void OnCurrentCellChanged(EventArgs e)
    {
        if (CurrentCellChanged != null) CurrentCellChanged(this, e);
    }

    private void UpdateCurrentCell(DataGridCell cell, bool isFocusWithinCell)
    {
        if (isFocusWithinCell)
            // Focus is within the cell, make it the current cell.
            CurrentCellContainer = cell;
        else if (!IsKeyboardFocusWithin)
            // Focus moved outside the DataGrid, so clear out the current cell.
            CurrentCellContainer = null;

        // Focus is within the DataGrid but not within this particular cell.
        // Assume that focus is moving to another cell, and that cell will update
        // the current cell.
    }

    internal DataGridCell CurrentCellContainer
    {
        get
        {
            if (_currentCellContainer == null)
            {
                var currentCell = CurrentCell;
                if (currentCell.IsValid) _currentCellContainer = TryFindCell(currentCell);
            }

            return _currentCellContainer;
        }

        set
        {
            if (_currentCellContainer != value &&
                (value == null || value != _pendingCurrentCellContainer))
            {
                // Setting CurrentCell might cause some re-entrancy due to focus changes.
                // We need to detect this without actually changing the value until after
                // setting CurrentCell.
                _pendingCurrentCellContainer = value;

                // _currentCellContainer must remain intact while changing CurrentCell
                // so that the previous edit can be committed.
                if (value == null)
                    SetCurrentValueInternal(CurrentCellProperty, DataGridCellInfo.Unset); // ClearValue
                else
                    SetCurrentValueInternal(CurrentCellProperty, new DataGridCellInfo(value));

                _pendingCurrentCellContainer = null;
                _currentCellContainer = value;
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    private bool IsEditingCurrentCell
    {
        get
        {
            var cell = CurrentCellContainer;
            if (cell != null) return cell.IsEditing;

            return false;
        }
    }

    private bool IsCurrentCellReadOnly
    {
        get
        {
            var cell = CurrentCellContainer;
            if (cell != null) return cell.IsReadOnly;

            return false;
        }
    }

    internal ItemInfo CurrentInfo => LeaseItemInfo(CurrentCell.ItemInfo);

    internal bool IsCurrent(DataGridRow row, DataGridColumn column = null)
    {
        var currentCell = CurrentCell;
        if (currentCell.ItemInfo == null)
            // It's possible for the user to create a DGCellInfo with ItemInfo==null,
            // by calling the implicit default ctor.  It's too late
            // to define an explicit default ctor, so just test for it here and
            // treat it as Unset;
            currentCell = DataGridCellInfo.Unset;
        var currentContainer = currentCell.ItemInfo.Container;
        var currentIndex = currentCell.ItemInfo.Index;
        return (column == null || column == currentCell.Column) && // columns match
               ((currentContainer != null && currentContainer == row) || // rows match (the easy way)
                (EqualsEx(CurrentItem, row.Item) && // rows match (the hard way)
                 (currentIndex < 0 || currentIndex == ItemContainerGenerator.IndexFromContainer(row))
                )
               );
    }

    public event EventHandler<DataGridBeginningEditEventArgs> BeginningEdit;

    protected virtual void OnBeginningEdit(DataGridBeginningEditEventArgs e)
    {
        if (BeginningEdit != null) BeginningEdit(this, e);

        if (AutomationPeer.ListenerExists(AutomationEvents.InvokePatternOnInvoked))
        {
            var peer = DataGridAutomationPeer.FromElement(this) as DataGridAutomationPeer;
            peer?.RaiseAutomationCellInvokeEvents(e.Column, e.Row);
        }
    }

    public event EventHandler<DataGridPreparingCellForEditEventArgs> PreparingCellForEdit;

    protected internal virtual void OnPreparingCellForEdit(DataGridPreparingCellForEditEventArgs e)
    {
        if (PreparingCellForEdit != null) PreparingCellForEdit(this, e);
    }

    public bool BeginEdit()
    {
        return BeginEdit( /* editingEventArgs = */ null);
    }

    public bool BeginEdit(RoutedEventArgs editingEventArgs)
    {
        if (!IsReadOnly)
        {
            var cellContainer = CurrentCellContainer;
            if (cellContainer != null)
            {
                if (!cellContainer.IsEditing &&
                    BeginEditCommand.CanExecute(editingEventArgs, cellContainer))
                {
                    BeginEditCommand.Execute(editingEventArgs, cellContainer);

                    // When editing the NewItemPlaceHolder row the place holder row gets
                    // replaced with a real row and thus causes a new cellContainer to be
                    // generated. So we should be checking the new cellContainer to decide
                    // if this operation succeeded. 

                    cellContainer = CurrentCellContainer;

                    // the BeginEditCommand may move focus off this DataGrid,
                    // which sets CurrentCellContainer to null.  In that case,
                    // return false. 
                    if (cellContainer == null) return false;
                }

                return cellContainer.IsEditing;
            }
        }

        return false;
    }

    public bool CancelEdit()
    {
        if (IsEditingCurrentCell) return CancelEdit(DataGridEditingUnit.Cell);

        if (IsEditingRowItem || IsAddingNewItem) return CancelEdit(DataGridEditingUnit.Row);

        return true; // No one is in edit mode
    }

    internal bool CancelEdit(DataGridCell cell)
    {
        var currentCell = CurrentCellContainer;
        if (currentCell != null && currentCell == cell && currentCell.IsEditing)
            return CancelEdit(DataGridEditingUnit.Cell);

        return true;
    }

    public bool CancelEdit(DataGridEditingUnit editingUnit)
    {
        return EndEdit(CancelEditCommand, CurrentCellContainer, editingUnit, true);
    }

    private void CancelAnyEdit()
    {
        if (IsAddingNewItem || IsEditingRowItem)
            // There is a row edit in progress, cancel it, which will also cancel the cell edit.
            CancelEdit(DataGridEditingUnit.Row);
        else if (IsEditingCurrentCell)
            // Cancel the current cell edit.
            CancelEdit(DataGridEditingUnit.Cell);
    }

    public bool CommitEdit()
    {
        if (IsEditingCurrentCell) return CommitEdit(DataGridEditingUnit.Cell, true);

        if (IsEditingRowItem || IsAddingNewItem) return CommitEdit(DataGridEditingUnit.Row, true);

        return true; // No one is in edit mode
    }

    public bool CommitEdit(DataGridEditingUnit editingUnit, bool exitEditingMode)
    {
        return EndEdit(CommitEditCommand, CurrentCellContainer, editingUnit, exitEditingMode);
    }

    private bool CommitAnyEdit()
    {
        if (IsAddingNewItem || IsEditingRowItem)
            // There is a row edit in progress, commit it, which will also commit the cell edit.
            return CommitEdit(DataGridEditingUnit.Row, /* exitEditingMode = */ true);

        if (IsEditingCurrentCell)
            // Commit the current cell edit.
            return CommitEdit(DataGridEditingUnit.Cell, /* exitEditingMode = */ true);

        return true;
    }

    private bool EndEdit(RoutedCommand command, DataGridCell cellContainer, DataGridEditingUnit editingUnit,
        bool exitEditMode)
    {
        var cellLeftEditingMode = true;
        var rowLeftEditingMode = true;

        if (cellContainer != null)
        {
            if (command.CanExecute(editingUnit, cellContainer)) command.Execute(editingUnit, cellContainer);

            cellLeftEditingMode = !cellContainer.IsEditing;
            rowLeftEditingMode = !IsEditingRowItem && !IsAddingNewItem;
        }

        if (!exitEditMode)
        {
            if (editingUnit == DataGridEditingUnit.Cell)
            {
                if (cellContainer != null)
                {
                    if (cellLeftEditingMode) return BeginEdit(null);
                }
                else
                {
                    // A cell was not placed in edit mode
                    return false;
                }
            }
            else
            {
                if (rowLeftEditingMode)
                {
                    var rowItem = cellContainer.RowDataItem;
                    if (rowItem != null)
                    {
                        EditRowItem(rowItem);
                        return IsEditingRowItem;
                    }
                }

                // A row item was not placed in edit mode
                return false;
            }
        }

        return cellLeftEditingMode && (editingUnit == DataGridEditingUnit.Cell || rowLeftEditingMode);
    }

    private bool HasCellValidationError
    {
        get => _hasCellValidationError;

        set
        {
            if (_hasCellValidationError != value)
            {
                _hasCellValidationError = value;

                // BeginEdit's CanExecute status relies on this flag
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    private bool HasRowValidationError
    {
        get => _hasRowValidationError;

        set
        {
            if (_hasRowValidationError != value)
            {
                _hasRowValidationError = value;

                // BeginEdit's CanExecute status relies on this flag
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    internal DataGridCell FocusedCell
    {
        get => _focusedCell;
        set
        {
            if (_focusedCell != value)
            {
                if (_focusedCell != null) UpdateCurrentCell(_focusedCell, false);
                _focusedCell = value;
                if (_focusedCell != null) UpdateCurrentCell(_focusedCell, true);
            }
        }
    }


    public bool CanUserAddRows
    {
        get => (bool)GetValue(CanUserAddRowsProperty);
        set => SetValue(CanUserAddRowsProperty, value);
    }

    public static readonly DependencyProperty CanUserAddRowsProperty =
        DependencyProperty.Register("CanUserAddRows", typeof(bool), typeof(DataGrid),
            new FrameworkPropertyMetadata(true, OnCanUserAddRowsChanged, OnCoerceCanUserAddRows));

    private static void OnCanUserAddRowsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((DataGrid)d).UpdateNewItemPlaceholder( /* isAddingNewItem = */ false);
    }

    private static object OnCoerceCanUserAddRows(DependencyObject d, object baseValue)
    {
        return OnCoerceCanUserAddOrDeleteRows((DataGrid)d, (bool)baseValue, /* canUserAddRowsProperty = */ true);
    }

    private static bool OnCoerceCanUserAddOrDeleteRows(DataGrid dataGrid, bool baseValue, bool canUserAddRowsProperty)
    {
        // Only when the base value is true do we need to validate that the user
        // can actually add or delete rows.
        if (baseValue)
        {
            if (dataGrid.IsReadOnly || !dataGrid.IsEnabled)
                // Read-only/disabled DataGrids cannot be modified.
                return false;

            if ((canUserAddRowsProperty && !dataGrid.EditableItems.CanAddNew) ||
                (!canUserAddRowsProperty && !dataGrid.EditableItems.CanRemove))
                // The collection view does not allow the add or delete action
                return false;
        }

        return baseValue;
    }

    public bool CanUserDeleteRows
    {
        get => (bool)GetValue(CanUserDeleteRowsProperty);
        set => SetValue(CanUserDeleteRowsProperty, value);
    }

    public static readonly DependencyProperty CanUserDeleteRowsProperty =
        DependencyProperty.Register("CanUserDeleteRows", typeof(bool), typeof(DataGrid),
            new FrameworkPropertyMetadata(true, OnCanUserDeleteRowsChanged, OnCoerceCanUserDeleteRows));

    private static void OnCanUserDeleteRowsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // The Delete command needs to have CanExecute run
        CommandManager.InvalidateRequerySuggested();
    }

    private static object OnCoerceCanUserDeleteRows(DependencyObject d, object baseValue)
    {
        return OnCoerceCanUserAddOrDeleteRows((DataGrid)d, (bool)baseValue, /* canUserAddRowsProperty = */ false);
    }

    public event EventHandler<AddingNewItemEventArgs> AddingNewItem;

    protected virtual void OnAddingNewItem(AddingNewItemEventArgs e)
    {
        if (AddingNewItem != null) AddingNewItem(this, e);
    }

    public event InitializingNewItemEventHandler InitializingNewItem;

    protected virtual void OnInitializingNewItem(InitializingNewItemEventArgs e)
    {
        if (InitializingNewItem != null) InitializingNewItem(this, e);
    }

    private object AddNewItem()
    {
        Debug.Assert(CanUserAddRows, "AddNewItem called when the end-user cannot add new rows.");
        Debug.Assert(!IsAddingNewItem, "AddNewItem called when a pending add is taking place.");

        // Hide the placeholder
        UpdateNewItemPlaceholder( /* isAddingNewItem = */ true);

        // Create the new item (with app's help, or not)
        object newItem = null;
        var ani = (IEditableCollectionViewAddNewItem)Items;

        if (ani.CanAddNewItem)
        {
            AddingNewItemEventArgs e = new();
            OnAddingNewItem(e);
            newItem = e.NewItem;
        }

        newItem = newItem != null ? ani.AddNewItem(newItem) : EditableItems.AddNew();

        // initialize the new item
        if (newItem != null) OnInitializingNewItem(new InitializingNewItemEventArgs(newItem));

        // CancelEdit and CommitEdit rely on IsAddingNewItem
        CommandManager.InvalidateRequerySuggested();

        return newItem;
    }

    private void EditRowItem(object rowItem)
    {
        EditableItems.EditItem(rowItem);

        // CancelEdit and CommitEdit rely on IsEditingRowItem
        CommandManager.InvalidateRequerySuggested();
    }

    private void CommitRowItem()
    {
        // This case illustrates a minor side-effect of communicating with IEditableObject through two different means
        // - BindingGroup
        // - IEditableCollectionView
        // The sequence of operations is as below.
        // IEditableCollectionView.BeginEdit
        // BindingGroup.BeginEdit
        // BindingGroup.CommitEdit
        // IEditableCollectionView.CommitEdit
        // After having commited the NewItem row the first time it is possible that the IsAddingNewItem is false
        // during the second call to CommitEdit. Hence we cannot quite make this assertion here.

        // Debug.Assert(IsEditingRowItem || IsAddingNewItem, "CommitRowItem was called when a row was not being edited or added.");
        if (IsEditingRowItem)
        {
            EditableItems.CommitEdit();
        }
        else
        {
            EditableItems.CommitNew();

            // Show the placeholder again
            UpdateNewItemPlaceholder( /* isAddingNewItem = */ false);
        }
    }

    private void CancelRowItem()
    {
        // This case illustrates a minor side-effect of communicating with IEditableObject through two different means
        // - BindingGroup
        // - IEditableCollectionView
        // The sequence of operations is as below.
        // IEditableCollectionView.BeginEdit
        // BindingGroup.BeginEdit
        // IEditableCollectionView.CancelEdit
        // BindingGroup.CancelEdit
        // After having cancelled the NewItem row the first time it is possible that the IsAddingNewItem is false
        // during the second call to CancelEdit. Hence we cannot quite make this assertion here.

        // Debug.Assert(IsEditingRowItem || IsAddingNewItem, "CancelRowItem was called when a row was not being edited or added.");
        if (IsEditingRowItem)
        {
            if (EditableItems.CanCancelEdit)
                EditableItems.CancelEdit();
            else
                // we haven't changed the data item, so this merely exits edit-mode
                EditableItems.CommitEdit();
        }
        else
        {
            var currentAddItem = EditableItems.CurrentAddItem;
            var wasCurrent = currentAddItem == CurrentItem;
            var wasSelected = SelectedItems.Contains(currentAddItem);
            var reselectPlaceholderCells = false;
            List<int> columnIndexRanges = null;
            var newItemIndex = -1;

            if (wasSelected)
            {
                // Unselect the item that was being added
                UnselectItem(NewItemInfo(currentAddItem));
            }
            else
            {
                // Cells will automatically unselect when the new item is removed, but we
                // should reselect them on the placeholder.
                newItemIndex = Items.IndexOf(currentAddItem);
                reselectPlaceholderCells = newItemIndex >= 0 &&
                                           SelectedCellsInternal.Intersects(newItemIndex, out columnIndexRanges);
            }

            // Cancel the add and remove it from the collection
            EditableItems.CancelNew();

            // Show the placeholder again
            UpdateNewItemPlaceholder( /* isAddingNewItem = */ false);

            if (wasCurrent)
                // Focus the placeholder if the new item had focus
                SetCurrentItem(CollectionView.NewItemPlaceholder);

            if (wasSelected)
                // Re-select the placeholder if it was selected before
                SelectItem(NewItemInfo(CollectionView.NewItemPlaceholder));
            else if (reselectPlaceholderCells)
                // Re-select placeholder cells if they were selected before
                using (UpdateSelectedCells())
                {
                    var rowIndex = newItemIndex;
                    var placeholderAtBeginning = EditableItems.NewItemPlaceholderPosition ==
                                                 NewItemPlaceholderPosition.AtBeginning;

                    // When the placeholder is at the beginning, we need to unselect the cells
                    // in the added row and move those back to the previous row.
                    if (placeholderAtBeginning)
                    {
                        SelectedCellsInternal.RemoveRegion(newItemIndex, 0, 1, Columns.Count);
                        rowIndex--;
                    }

                    for (int i = 0, count = columnIndexRanges.Count; i < count; i += 2)
                        SelectedCellsInternal.AddRegion(rowIndex, columnIndexRanges[i], 1, columnIndexRanges[i + 1]);
                }
        }
    }

    private void UpdateRowEditing(DataGridCell cell)
    {
        var rowDataItem = cell.RowDataItem;

        // If the row is not in edit/add mode, then clear its IsEditing flag.
        if (!IsAddingOrEditingRowItem(rowDataItem))
        {
            cell.RowOwner.IsEditing = false;
            _editingRowInfo = null;
        }
    }

    private IEditableCollectionView EditableItems => Items;

    private bool IsAddingNewItem => EditableItems.IsAddingNew;

    private bool IsEditingRowItem => EditableItems.IsEditingItem;

    private bool IsAddingOrEditingRowItem(object item)
    {
        return IsEditingItem(item) ||
               (IsAddingNewItem && EditableItems.CurrentAddItem == item);
    }

    private bool IsAddingOrEditingRowItem(DataGridEditingUnit editingUnit, object item)
    {
        return editingUnit == DataGridEditingUnit.Row &&
               IsAddingOrEditingRowItem(item);
    }

    private bool IsEditingItem(object item)
    {
        return IsEditingRowItem && EditableItems.CurrentEditItem == item;
    }

    private void UpdateNewItemPlaceholder(bool isAddingNewItem)
    {
        var editableItems = EditableItems;
        var canUserAddRows = CanUserAddRows;

        if (DataGridHelper.IsDefaultValue(this, CanUserAddRowsProperty))
            canUserAddRows = OnCoerceCanUserAddOrDeleteRows(this, canUserAddRows, true);

        if (!isAddingNewItem)
        {
            if (canUserAddRows)
            {
                // NewItemPlaceholderPosition isn't a DP but we want to default to AtEnd instead of None (can only be done
                // when canUserAddRows becomes true).  This may override the users intent to make it None, however
                // they can work around this by resetting it to None after making a change which results in canUserAddRows
                // becoming true.
                if (editableItems.NewItemPlaceholderPosition == NewItemPlaceholderPosition.None)
                    editableItems.NewItemPlaceholderPosition = NewItemPlaceholderPosition.AtEnd;

                PlaceholderVisibility = Visibility.Visible;
            }
            else
            {
                if (editableItems.NewItemPlaceholderPosition != NewItemPlaceholderPosition.None)
                    editableItems.NewItemPlaceholderPosition = NewItemPlaceholderPosition.None;

                PlaceholderVisibility = Visibility.Collapsed;
            }
        }
        else
        {
            // During a row add, hide the placeholder
            PlaceholderVisibility = Visibility.Collapsed;
        }

        // Make sure the newItemPlaceholderRow reflects the correct visiblity
        var newItemPlaceholderRow =
            (DataGridRow)ItemContainerGenerator.ContainerFromItem(CollectionView.NewItemPlaceholder);
        newItemPlaceholderRow?.CoerceValue(VisibilityProperty);
    }

    private void SetCurrentItemToPlaceholder()
    {
        var position = EditableItems.NewItemPlaceholderPosition;
        if (position == NewItemPlaceholderPosition.AtEnd)
        {
            var itemCount = Items.Count;
            if (itemCount > 0) SetCurrentItem(Items[itemCount - 1]);
        }
        else if (position == NewItemPlaceholderPosition.AtBeginning)
        {
            if (Items.Count > 0) SetCurrentItem(Items[0]);
        }
    }

    private int DataItemsCount
    {
        get
        {
            var itemsCount = Items.Count;

            // Subtract one if there is a new item placeholder
            if (HasNewItemPlaceholder) itemsCount--;

            return itemsCount;
        }
    }

    private int DataItemsSelected
    {
        get
        {
            var itemsSelected = SelectedItems.Count;

            if (HasNewItemPlaceholder && SelectedItems.Contains(CollectionView.NewItemPlaceholder)) itemsSelected--;

            return itemsSelected;
        }
    }

    private bool HasNewItemPlaceholder
    {
        get
        {
            var editableItems = EditableItems;
            return editableItems.NewItemPlaceholderPosition != NewItemPlaceholderPosition.None;
        }
    }

    private bool IsNewItemPlaceholder(object item)
    {
        return item == CollectionView.NewItemPlaceholder || item == NewItemPlaceholder;
    }


    public DataGridRowDetailsVisibilityMode RowDetailsVisibilityMode
    {
        get => (DataGridRowDetailsVisibilityMode)GetValue(RowDetailsVisibilityModeProperty);
        set => SetValue(RowDetailsVisibilityModeProperty, value);
    }

    public static readonly DependencyProperty RowDetailsVisibilityModeProperty =
        DependencyProperty.Register("RowDetailsVisibilityMode", typeof(DataGridRowDetailsVisibilityMode),
            typeof(DataGrid),
            new FrameworkPropertyMetadata(DataGridRowDetailsVisibilityMode.VisibleWhenSelected,
                OnNotifyRowAndDetailsPropertyChanged));

    public bool AreRowDetailsFrozen
    {
        get => (bool)GetValue(AreRowDetailsFrozenProperty);
        set => SetValue(AreRowDetailsFrozenProperty, value);
    }

    public static readonly DependencyProperty AreRowDetailsFrozenProperty =
        DependencyProperty.Register("AreRowDetailsFrozen", typeof(bool), typeof(DataGrid),
            new FrameworkPropertyMetadata(false));

    public DataTemplate RowDetailsTemplate
    {
        get => (DataTemplate)GetValue(RowDetailsTemplateProperty);
        set => SetValue(RowDetailsTemplateProperty, value);
    }

    public static readonly DependencyProperty RowDetailsTemplateProperty =
        DependencyProperty.Register("RowDetailsTemplate", typeof(DataTemplate), typeof(DataGrid),
            new FrameworkPropertyMetadata(null, OnNotifyRowAndDetailsPropertyChanged));

    public DataTemplateSelector RowDetailsTemplateSelector
    {
        get => (DataTemplateSelector)GetValue(RowDetailsTemplateSelectorProperty);
        set => SetValue(RowDetailsTemplateSelectorProperty, value);
    }

    public static readonly DependencyProperty RowDetailsTemplateSelectorProperty =
        DependencyProperty.Register("RowDetailsTemplateSelector", typeof(DataTemplateSelector), typeof(DataGrid),
            new FrameworkPropertyMetadata(null, OnNotifyRowAndDetailsPropertyChanged));

    public event EventHandler<DataGridRowDetailsEventArgs> LoadingRowDetails;

    public event EventHandler<DataGridRowDetailsEventArgs> UnloadingRowDetails;

    public event EventHandler<DataGridRowDetailsEventArgs> RowDetailsVisibilityChanged;


    internal void OnLoadingRowDetailsWrapper(DataGridRow row)
    {
        if (row != null &&
            !row.DetailsLoaded &&
            row.DetailsVisibility == Visibility.Visible &&
            row.DetailsPresenter != null)
        {
            DataGridRowDetailsEventArgs e = new(row, row.DetailsPresenter.DetailsElement);
            OnLoadingRowDetails(e);
            row.DetailsLoaded = true;
        }
    }

    internal void OnUnloadingRowDetailsWrapper(DataGridRow row)
    {
        if (row != null &&
            row.DetailsLoaded &&
            row.DetailsPresenter != null)
        {
            DataGridRowDetailsEventArgs e = new(row, row.DetailsPresenter.DetailsElement);
            OnUnloadingRowDetails(e);
            row.DetailsLoaded = false;
        }
    }

    protected virtual void OnLoadingRowDetails(DataGridRowDetailsEventArgs e)
    {
        if (LoadingRowDetails != null) LoadingRowDetails(this, e);
    }

    protected virtual void OnUnloadingRowDetails(DataGridRowDetailsEventArgs e)
    {
        if (UnloadingRowDetails != null) UnloadingRowDetails(this, e);
    }

    protected internal virtual void OnRowDetailsVisibilityChanged(DataGridRowDetailsEventArgs e)
    {
        if (RowDetailsVisibilityChanged != null) RowDetailsVisibilityChanged(this, e);

        var row = e.Row;

        // LoadingRowDetails only needs to be called when row.DetailsVisibility == Visibility.Visible.
        // OnLoadingRowDetailsWrapper already makes this check, so we omit it here.
        //
        // No need to used DelayedOnLoadingRowDetails because OnRowDetailsVisibilityChanged isn't called until after the
        // template is expanded.
        OnLoadingRowDetailsWrapper(row);
    }


    public bool CanUserResizeRows
    {
        get => (bool)GetValue(CanUserResizeRowsProperty);
        set => SetValue(CanUserResizeRowsProperty, value);
    }

    public static readonly DependencyProperty CanUserResizeRowsProperty =
        DependencyProperty.Register("CanUserResizeRows", typeof(bool), typeof(DataGrid),
            new FrameworkPropertyMetadata(true, OnNotifyRowHeaderPropertyChanged));


    public Thickness NewItemMargin
    {
        get => (Thickness)GetValue(NewItemMarginProperty);
        private set => SetValue(NewItemMarginPropertyKey, value);
    }

    private static readonly DependencyPropertyKey NewItemMarginPropertyKey =
        DependencyProperty.RegisterReadOnly("NewItemMargin",
            typeof(Thickness),
            typeof(DataGrid),
            new FrameworkPropertyMetadata(new Thickness(0)));

    public static readonly DependencyProperty NewItemMarginProperty =
        NewItemMarginPropertyKey.DependencyProperty;

    private void EnqueueNewItemMarginComputation()
    {
        if (!_newItemMarginComputationPending)
        {
            _newItemMarginComputationPending = true;
            Dispatcher.BeginInvoke((Action)delegate
                {
                    double marginLeft = 0;
                    if (IsGrouping && InternalScrollHost != null)
                    {
                        var tracker = _rowTrackingRoot;
                        while (tracker != null)
                        {
                            var row = tracker.Container;
                            if (!row.IsNewItem)
                            {
                                // If grouping is enabled and the current row is grouped,
                                // then use this to row to determine its left coordinate.
                                var transform = row.TransformToAncestor(InternalScrollHost);
                                if (transform != null) marginLeft = transform.Transform(new Point()).X;
                                break;
                            }

                            tracker = tracker.Next;
                        }
                    }

                    NewItemMargin = new Thickness(marginLeft, 0, 0, 0);
                    _newItemMarginComputationPending = false;
                },
                DispatcherPriority.Input);
        }
    }

    internal override void OnIsGroupingChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnIsGroupingChanged(e);
        EnqueueNewItemMarginComputation();
    }


    internal SelectedItemCollection SelectedItemCollection => (SelectedItemCollection)SelectedItems;

    public IList<DataGridCellInfo> SelectedCells => SelectedCellsInternal;

    internal SelectedCellsCollection SelectedCellsInternal { get; }

    public event SelectedCellsChangedEventHandler SelectedCellsChanged;

    internal void OnSelectedCellsChanged(NotifyCollectionChangedAction action, VirtualizedCellInfoCollection oldItems,
        VirtualizedCellInfoCollection newItems)
    {
        var selectionMode = SelectionMode;
        var selectionUnit = SelectionUnit;
        if (!IsUpdatingSelectedCells && selectionUnit == DataGridSelectionUnit.FullRow)
            throw new InvalidOperationException(SR.DataGrid_CannotSelectCell);

        // Update the pending list of changes
        if (oldItems != null)
        {
            // When IsUpdatingSelectedCells is true, there may have been cells
            // added to _pendingSelectedCells that are now being removed.
            // These cells should be removed from _pendingSelectedCells and
            // not added to _pendingUnselectedCells.
            if (_pendingSelectedCells != null) VirtualizedCellInfoCollection.Xor(_pendingSelectedCells, oldItems);

            if (_pendingUnselectedCells == null)
                _pendingUnselectedCells = oldItems;
            else
                _pendingUnselectedCells.Union(oldItems);
        }

        if (newItems != null)
        {
            // When IsUpdatingSelectedCells is true, there may have been cells
            // added to _pendingUnselectedCells that are now being removed.
            // These cells should be removed from _pendingUnselectedCells and
            // not added to _pendingSelectedCells.
            if (_pendingUnselectedCells != null) VirtualizedCellInfoCollection.Xor(_pendingUnselectedCells, newItems);

            if (_pendingSelectedCells == null)
                _pendingSelectedCells = newItems;
            else
                _pendingSelectedCells.Union(newItems);
        }

        // Not deferring change notifications
        if (!IsUpdatingSelectedCells)
            // This is most likely the case when SelectedCells was updated by
            // the application. In this case, some fix-up is required, and
            // the public event needs to fire.
            // This will fire the event on dispose
            using (UpdateSelectedCells())
            {
                if (selectionMode == DataGridSelectionMode.Single && // Single select mode
                    action == NotifyCollectionChangedAction.Add && // An item was added
                    SelectedCellsInternal.Count > 1) // There is more than one selected cell
                {
                    // When in single selection mode and there is more than one selected
                    // cell, remove all cells but the new cell.
                    SelectedCellsInternal.RemoveAllButOne(newItems[0]);
                }
                else if (action == NotifyCollectionChangedAction.Remove &&
                         oldItems != null &&
                         selectionUnit == DataGridSelectionUnit.CellOrRowHeader)
                {
                    // If removed cells belong to rows that are selected, then the row
                    // needs to be unselected (other selected cells may remain selected).
                    var alreadyUpdating = IsUpdatingSelectedItems;
                    if (!alreadyUpdating) BeginUpdateSelectedItems();

                    try
                    {
                        object lastRowItem = null;
                        foreach (var cellInfo in oldItems)
                        {
                            // First ensure that we haven't already checked the item
                            var rowItem = cellInfo.Item;
                            if (rowItem != lastRowItem)
                            {
                                lastRowItem = rowItem;

                                if (SelectedItems.Contains(rowItem))
                                    // Remove the item
                                    SelectedItems.Remove(rowItem);
                            }
                        }
                    }
                    finally
                    {
                        if (!alreadyUpdating) EndUpdateSelectedItems();
                    }
                }
            }
    }

    private void NotifySelectedCellsChanged()
    {
        if ((_pendingSelectedCells != null && _pendingSelectedCells.Count > 0) ||
            (_pendingUnselectedCells != null && _pendingUnselectedCells.Count > 0))
        {
            // Create the new event args
            SelectedCellsChangedEventArgs e = new(this, _pendingSelectedCells, _pendingUnselectedCells);

            // Calculate the previous and current selection counts to determine if commands need invalidating
            var currentSelectionCount = SelectedCellsInternal.Count;
            var unselectedCellCount = _pendingUnselectedCells != null ? _pendingUnselectedCells.Count : 0;
            var selectedCellCount = _pendingSelectedCells != null ? _pendingSelectedCells.Count : 0;
            var previousSelectionCount = currentSelectionCount - selectedCellCount + unselectedCellCount;

            // Clear the pending lists
            _pendingSelectedCells = null;
            _pendingUnselectedCells = null;

            // Fire the public event
            OnSelectedCellsChanged(e);

            // If old or new selection is empty - invalidate Copy command
            if (previousSelectionCount == 0 || currentSelectionCount == 0)
                // The Copy command needs to have CanExecute run
                CommandManager.InvalidateRequerySuggested();
        }
    }

    protected virtual void OnSelectedCellsChanged(SelectedCellsChangedEventArgs e)
    {
        if (SelectedCellsChanged != null) SelectedCellsChanged(this, e);

        // Raise automation events
        if (AutomationPeer.ListenerExists(AutomationEvents.SelectionItemPatternOnElementSelected) ||
            AutomationPeer.ListenerExists(AutomationEvents.SelectionItemPatternOnElementAddedToSelection) ||
            AutomationPeer.ListenerExists(AutomationEvents.SelectionItemPatternOnElementRemovedFromSelection))
        {
            var peer = DataGridAutomationPeer.FromElement(this) as DataGridAutomationPeer;
            peer?.RaiseAutomationCellSelectedEvent(e);
        }
    }

    public static RoutedUICommand SelectAllCommand => ApplicationCommands.SelectAll;

    private static void OnCanExecuteSelectAll(object sender, CanExecuteRoutedEventArgs e)
    {
        var dataGrid = (DataGrid)sender;
        e.CanExecute = dataGrid.SelectionMode == DataGridSelectionMode.Extended && dataGrid.IsEnabled;
        e.Handled = true;
    }

    private static void OnExecutedSelectAll(object sender, ExecutedRoutedEventArgs e)
    {
        var dataGrid = (DataGrid)sender;
        if (dataGrid.SelectionUnit == DataGridSelectionUnit.Cell)
            dataGrid.SelectAllCells();
        else
            dataGrid.SelectAll();

        e.Handled = true;
    }

    internal override void SelectAllImpl()
    {
        var numItems = Items.Count;
        var numColumns = InternalColumns.Count;
        if (numColumns > 0 && numItems > 0)
            using (UpdateSelectedCells())
            {
                // Selecting the cells first is an optimization.
                SelectedCellsInternal.AddRegion(0, 0, numItems, numColumns);
                base.SelectAllImpl();
            }
    }

    internal void SelectOnlyThisCell(DataGridCellInfo currentCellInfo)
    {
        using (UpdateSelectedCells())
        {
            SelectedCellsInternal.Clear();
            SelectedCellsInternal.Add(currentCellInfo);
        }
    }

    public void SelectAllCells()
    {
        if (SelectionUnit == DataGridSelectionUnit.FullRow)
        {
            SelectAll();
        }
        else
        {
            var numItems = Items.Count;
            var numColumns = InternalColumns.Count;

            if (numItems > 0 && numColumns > 0)
                using (UpdateSelectedCells())
                {
                    if (SelectedCellsInternal.Count > 0) SelectedCellsInternal.Clear();

                    SelectedCellsInternal.AddRegion(0, 0, numItems, numColumns);
                }
        }
    }

    public void UnselectAllCells()
    {
        using (UpdateSelectedCells())
        {
            // Unselect all of the cells
            SelectedCellsInternal.Clear();

            if (SelectionUnit != DataGridSelectionUnit.Cell)
                // Unselect all the items
                UnselectAll();
        }
    }

    public DataGridSelectionMode SelectionMode
    {
        get => (DataGridSelectionMode)GetValue(SelectionModeProperty);
        set => SetValue(SelectionModeProperty, value);
    }

    public static readonly DependencyProperty SelectionModeProperty =
        DependencyProperty.Register("SelectionMode", typeof(DataGridSelectionMode), typeof(DataGrid),
            new FrameworkPropertyMetadata(DataGridSelectionMode.Extended, OnSelectionModeChanged));

    private static void OnSelectionModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dataGrid = (DataGrid)d;
        var newSelectionMode = (DataGridSelectionMode)e.NewValue;
        var changingToSingleMode = newSelectionMode == DataGridSelectionMode.Single;
        var selectionUnit = dataGrid.SelectionUnit;

        if (changingToSingleMode && selectionUnit == DataGridSelectionUnit.Cell)
            // Setting CanSelectMultipleItems affects SelectedItems, but DataGrid
            // needs to modify SelectedCells manually.
            using (dataGrid.UpdateSelectedCells())
            {
                dataGrid.SelectedCellsInternal.RemoveAllButOne();
            }

        // Update whether multiple items can be selected. Setting this property
        // will remove items when going from multiple to single mode.
        dataGrid.CanSelectMultipleItems = newSelectionMode != DataGridSelectionMode.Single;

        if (changingToSingleMode && selectionUnit == DataGridSelectionUnit.CellOrRowHeader)
        {
            // In CellOrRowHeader, wait until after CanSelectMultipleItems is done removing items.
            if (dataGrid.SelectedItems.Count > 0)
                // If there is a selected item, then de-select all cells except for that one row.
                using (dataGrid.UpdateSelectedCells())
                {
                    dataGrid.SelectedCellsInternal.RemoveAllButOneRow(dataGrid.InternalSelectedInfo.Index);
                }
            else
                // If there is no selected item, then de-select all cells except for one.
                using (dataGrid.UpdateSelectedCells())
                {
                    dataGrid.SelectedCellsInternal.RemoveAllButOne();
                }
        }
    }

    public DataGridSelectionUnit SelectionUnit
    {
        get => (DataGridSelectionUnit)GetValue(SelectionUnitProperty);
        set => SetValue(SelectionUnitProperty, value);
    }

    public static readonly DependencyProperty SelectionUnitProperty =
        DependencyProperty.Register("SelectionUnit", typeof(DataGridSelectionUnit), typeof(DataGrid),
            new FrameworkPropertyMetadata(DataGridSelectionUnit.FullRow, OnSelectionUnitChanged));

    private static void OnSelectionUnitChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dataGrid = (DataGrid)d;
        var oldUnit = (DataGridSelectionUnit)e.OldValue;

        // Full wipe on unit change
        if (oldUnit != DataGridSelectionUnit.Cell) dataGrid.UnselectAll();

        if (oldUnit != DataGridSelectionUnit.FullRow)
            using (dataGrid.UpdateSelectedCells())
            {
                dataGrid.SelectedCellsInternal.Clear();
            }

        dataGrid.CoerceValue(IsSynchronizedWithCurrentItemProperty);
    }

    protected override void OnSelectionChanged(SelectionChangedEventArgs e)
    {
        if (!IsUpdatingSelectedCells)
            using (UpdateSelectedCells())
            {
                // Remove cells of rows that were deselected
                var count = e.RemovedInfos.Count;
                for (var i = 0; i < count; i++)
                {
                    var rowInfo = e.RemovedInfos[i];
                    UpdateSelectionOfCellsInRow(rowInfo, /* isSelected = */ false);
                }

                // Add cells of rows that were selected
                count = e.AddedInfos.Count;
                for (var i = 0; i < count; i++)
                {
                    var rowInfo = e.AddedInfos[i];
                    UpdateSelectionOfCellsInRow(rowInfo, /* isSelected = */ true);
                }
            }

        // Delete depends on the selection state
        CommandManager.InvalidateRequerySuggested();

        // Raise automation events
        if (AutomationPeer.ListenerExists(AutomationEvents.SelectionItemPatternOnElementSelected) ||
            AutomationPeer.ListenerExists(AutomationEvents.SelectionItemPatternOnElementAddedToSelection) ||
            AutomationPeer.ListenerExists(AutomationEvents.SelectionItemPatternOnElementRemovedFromSelection))
        {
            var peer = DataGridAutomationPeer.FromElement(this) as DataGridAutomationPeer;
            peer?.RaiseAutomationSelectionEvents(e);
        }

        base.OnSelectionChanged(e);
    }

    private void UpdateIsSelected()
    {
        UpdateIsSelected(_pendingUnselectedCells, /* isSelected = */ false);
        UpdateIsSelected(_pendingSelectedCells, /* isSelected = */ true);
    }

    private void UpdateIsSelected(VirtualizedCellInfoCollection cells, bool isSelected)
    {
        if (cells != null)
        {
            var numCells = cells.Count;
            if (numCells > 0)
            {
                // Determine if it would be better to iterate through all the visible cells
                // instead of through the update list.
                var useTracker = false;

                // For "small" updates it's simpler to just go through the cells, get the container,
                // and update IsSelected. For "large" updates, it's faster to go through the visible
                // cells, see if they're in the collection, and then update IsSelected.
                // Determining small vs. large is going to be done using a magic number.
                // 750 is close to the number of visible cells Excel shows by default on a 1280x1024 monitor.
                if (numCells > 750)
                {
                    var numTracker = 0;
                    var numColumns = InternalColumns.Count;

                    var rowTracker = _rowTrackingRoot;
                    while (rowTracker != null)
                    {
                        numTracker += numColumns;
                        if (numTracker >= numCells)
                            // There are more cells visible than being updated
                            break;

                        rowTracker = rowTracker.Next;
                    }

                    useTracker = numCells > numTracker;
                }

                if (useTracker)
                {
                    var rowTracker = _rowTrackingRoot;
                    while (rowTracker != null)
                    {
                        var row = rowTracker.Container;
                        var cellsPresenter = row.CellsPresenter;
                        if (cellsPresenter != null)
                        {
                            var cellTracker = cellsPresenter.CellTrackingRoot;
                            while (cellTracker != null)
                            {
                                var cell = cellTracker.Container;
                                DataGridCellInfo cellInfo = new(cell);
                                if (cells.Contains(cellInfo)) cell.SyncIsSelected(isSelected);

                                cellTracker = cellTracker.Next;
                            }
                        }

                        rowTracker = rowTracker.Next;
                    }
                }
                else
                {
                    foreach (var cellInfo in cells)
                    {
                        var cell = TryFindCell(cellInfo);
                        cell?.SyncIsSelected(isSelected);
                    }
                }
            }
        }
    }

    private void UpdateSelectionOfCellsInRow(ItemInfo rowInfo, bool isSelected)
    {
        var columnCount = InternalColumns.Count;
        if (columnCount > 0)
        {
            if (!isSelected && _pendingInfos != null)
                // deselecting an item - remove it from the pending list
                // regardless of whether its index is known
                _pendingInfos.Remove(rowInfo);

            var rowIndex = rowInfo.Index;
            if (rowIndex >= 0)
            {
                if (isSelected)
                    SelectedCellsInternal.AddRegion(rowIndex, 0, 1, columnCount);
                else
                    SelectedCellsInternal.RemoveRegion(rowIndex, 0, 1, columnCount);
            }
            else
            {
                // the index isn't known yet.  Mark the ItemInfo as pending
                if (isSelected)
                {
                    EnsurePendingInfos();
                    _pendingInfos.Add(rowInfo);
                }
            }
        }
    }

    private void EnsurePendingInfos()
    {
        _pendingInfos ??= new List<ItemInfo>();
    }

    internal void CellIsSelectedChanged(DataGridCell cell, bool isSelected)
    {
        if (!IsUpdatingSelectedCells)
        {
            DataGridCellInfo cellInfo = new(cell);
            if (isSelected)
                SelectedCellsInternal.AddValidatedCell(cellInfo);
            else if (SelectedCellsInternal.Contains(cellInfo)) SelectedCellsInternal.Remove(cellInfo);
        }
    }

    internal void HandleSelectionForCellInput(DataGridCell cell, bool startDragging, bool allowsExtendSelect,
        bool allowsMinimalSelect)
    {
        var selectionUnit = SelectionUnit;

        // If the mode is None, then no selection will occur
        if (selectionUnit == DataGridSelectionUnit.FullRow)
            // In FullRow mode, items are selected
            MakeFullRowSelection(ItemInfoFromContainer(cell.RowOwner), allowsExtendSelect, allowsMinimalSelect);
        else
            // In the other modes, cells can be individually selected
            MakeCellSelection(new DataGridCellInfo(cell), allowsExtendSelect, allowsMinimalSelect);

        if (startDragging) BeginDragging();
    }

    internal void HandleSelectionForRowHeaderAndDetailsInput(DataGridRow row, bool startDragging)
    {
        var rowInfo = ItemInfoFromContainer(row);

        // When not dragging, move focus to the first cell
        if (!_isDraggingSelection && InternalColumns.Count > 0)
        {
            if (!IsKeyboardFocusWithin)
                // In order for CurrentCell to move focus, the
                // DataGrid needs to be focused.
                Focus();

            var currentCell = CurrentCell;
            if (currentCell.ItemInfo != rowInfo)
            {
                // Change the CurrentCell if the row is different
                SetCurrentValueInternal(CurrentCellProperty,
                    new DataGridCellInfo(rowInfo, ColumnFromDisplayIndex(0), this));
            }
            else
            {
                if (_currentCellContainer != null && _currentCellContainer.IsEditing)
                    // End the pending edit even for the same row
                    EndEdit(CommitEditCommand, _currentCellContainer, DataGridEditingUnit.Cell, /* exitEditingMode = */
                        true);
            }
        }

        // Select a row when the mode is not None and the unit allows selecting rows
        if (CanSelectRows)
        {
            MakeFullRowSelection(rowInfo, /* allowsExtendSelect = */ true, /* allowsMinimalSelect = */ true);

            if (startDragging) BeginRowDragging();
        }
    }

    private void BeginRowDragging()
    {
        BeginDragging();
        _isRowDragging = true;
    }

    private void BeginDragging()
    {
        if (Mouse.Capture(this, CaptureMode.SubTree))
        {
            _isDraggingSelection = true;
            _dragPoint = Mouse.GetPosition(this);
        }
    }

    private void EndDragging()
    {
        StopAutoScroll();
        if (Mouse.Captured == this) ReleaseMouseCapture();

        _isDraggingSelection = false;
        _isRowDragging = false;
    }

    private void MakeFullRowSelection(ItemInfo info, bool allowsExtendSelect, bool allowsMinimalSelect)
    {
        var extendSelection = allowsExtendSelect && ShouldExtendSelection;

        // minimalModify means that previous selections should not be cleared
        // or that the particular item should be toggled.
        var minimalModify = allowsMinimalSelect && ShouldMinimallyModifySelection;

        using (UpdateSelectedCells())
        {
            var alreadyUpdating = IsUpdatingSelectedItems;
            if (!alreadyUpdating) BeginUpdateSelectedItems();

            try
            {
                if (extendSelection)
                {
                    // Extend selection from the anchor to the item
                    var numColumns = InternalColumns.Count;
                    if (numColumns > 0)
                    {
                        var startIndex = _selectionAnchor.Value.ItemInfo.Index;
                        var endIndex = info.Index;
                        if (startIndex > endIndex)
                        {
                            // Ensure that startIndex is before endIndex
                            var temp = startIndex;
                            startIndex = endIndex;
                            endIndex = temp;
                        }

                        if (startIndex >= 0 && endIndex >= 0)
                        {
                            var numItemsSelected = _selectedItems.Count;

                            if (!minimalModify)
                            {
                                var clearedCells = false;

                                // Unselect items not within the selection range
                                for (var index = 0; index < numItemsSelected; index++)
                                {
                                    var itemInfo = _selectedItems[index];
                                    var itemIndex = itemInfo.Index;

                                    if (itemIndex < startIndex || endIndex < itemIndex)
                                    {
                                        // Selector has been signaled to delay updating the
                                        // collection until we have finished the entire update.
                                        // The item will actually remain in the collection
                                        // until EndUpdateSelectedItems.
                                        SelectionChange.Unselect(itemInfo);

                                        if (!clearedCells)
                                        {
                                            // We only want to clear if something is actually being removed.
                                            SelectedCellsInternal.Clear();
                                            clearedCells = true;
                                        }
                                    }
                                }
                            }
                            else
                            {
                                // If we hold Control key - unselect only the previous drag selection (between CurrentCell and endIndex)
                                var currentCellIndex = CurrentCell.ItemInfo.Index;
                                var removeRangeStartIndex = -1;
                                var removeRangeEndIndex = -1;
                                if (currentCellIndex < startIndex)
                                {
                                    removeRangeStartIndex = currentCellIndex;
                                    removeRangeEndIndex = startIndex - 1;
                                }
                                else if (currentCellIndex > endIndex)
                                {
                                    removeRangeStartIndex = endIndex + 1;
                                    removeRangeEndIndex = currentCellIndex;
                                }

                                if (removeRangeStartIndex >= 0 && removeRangeEndIndex >= 0)
                                {
                                    for (var index = 0; index < numItemsSelected; index++)
                                    {
                                        var itemInfo = _selectedItems[index];
                                        var itemIndex = itemInfo.Index;

                                        if (removeRangeStartIndex <= itemIndex && itemIndex <= removeRangeEndIndex)
                                            // Selector has been signaled to delay updating the
                                            // collection until we have finished the entire update.
                                            // The item will actually remain in the collection
                                            // until EndUpdateSelectedItems.
                                            SelectionChange.Unselect(itemInfo);
                                    }

                                    SelectedCellsInternal.RemoveRegion(removeRangeStartIndex, 0,
                                        removeRangeEndIndex - removeRangeStartIndex + 1, Columns.Count);
                                }
                            }

                            // Select the children in the selection range
                            var enumerator = ((IEnumerable)Items).GetEnumerator();
                            for (var index = 0; index <= endIndex; index++)
                            {
                                if (!enumerator.MoveNext())
                                    // In case the enumerator ends unexpectedly
                                    break;

                                if (index >= startIndex) SelectionChange.Select(ItemInfoFromIndex(index), true);
                            }

                            var d = enumerator as IDisposable;
                            d?.Dispose();

                            SelectedCellsInternal.AddRegion(startIndex, 0, endIndex - startIndex + 1,
                                InternalColumns.Count);
                        }
                    }
                }
                else
                {
                    if (minimalModify && _selectedItems.Contains(info))
                    {
                        // Unselect the one item
                        UnselectItem(info);
                    }
                    else
                    {
                        if (!minimalModify || !CanSelectMultipleItems)
                        {
                            // Unselect the other items
                            if (SelectedCellsInternal.Count > 0)
                                // Pre-emptively clear the SelectedCells collection, which is O(1),
                                // instead of waiting for the selection change notification to clear
                                // SelectedCells row by row, which is O(n).
                                SelectedCellsInternal.Clear();

                            if (SelectedItems.Count > 0) SelectedItems.Clear();
                        }

                        if (_editingRowInfo == info)
                        {
                            // ADO.Net bug workaround, see remarks.
                            var numColumns = InternalColumns.Count;
                            if (numColumns > 0)
                                SelectedCellsInternal.AddRegion(_editingRowInfo.Index, 0, 1, numColumns);

                            SelectItem(info, false);
                        }
                        else
                        {
                            // Select the item
                            SelectItem(info);
                        }
                    }

                    _selectionAnchor = new DataGridCellInfo(info.Clone(), ColumnFromDisplayIndex(0), this);
                }
            }
            finally
            {
                if (!alreadyUpdating) EndUpdateSelectedItems();
            }
        }
    }

    private void MakeCellSelection(DataGridCellInfo cellInfo, bool allowsExtendSelect, bool allowsMinimalSelect)
    {
        var extendSelection = allowsExtendSelect && ShouldExtendSelection;

        // minimalModify means that previous selections should not be cleared
        // or that the particular item should be toggled.
        var minimalModify = allowsMinimalSelect && ShouldMinimallyModifySelection;

        using (UpdateSelectedCells())
        {
            var cellInfoColumnIndex = cellInfo.Column.DisplayIndex;
            if (extendSelection)
            {
                // Extend selection from the anchor to the cell
                var items = Items;

                var startIndex = _selectionAnchor.Value.ItemInfo.Index;
                var endIndex = cellInfo.ItemInfo.Index;

                var anchorColumn = _selectionAnchor.Value.Column;
                var startColumnIndex = anchorColumn.DisplayIndex;
                var endColumnIndex = cellInfoColumnIndex;

                if (startIndex >= 0 && endIndex >= 0 &&
                    startColumnIndex >= 0 && endColumnIndex >= 0)
                {
                    var newRowCount = Math.Abs(endIndex - startIndex) + 1;
                    var newColumnCount = Math.Abs(endColumnIndex - startColumnIndex) + 1;

                    if (!minimalModify)
                    {
                        // When extending cell selection, clear out any selected items
                        if (SelectedItems.Count > 0) UnselectAll();

                        SelectedCellsInternal.Clear();
                    }
                    else
                    {
                        // Remove the previously selected region
                        var currentCellIndex = CurrentCell.ItemInfo.Index;
                        var currentCellColumnIndex = CurrentCell.Column.DisplayIndex;

                        var previousStartIndex = Math.Min(startIndex, currentCellIndex);
                        var previousRowCount = Math.Abs(currentCellIndex - startIndex) + 1;
                        var previousStartColumnIndex = Math.Min(startColumnIndex, currentCellColumnIndex);
                        var previousColumnCount = Math.Abs(currentCellColumnIndex - startColumnIndex) + 1;

                        SelectedCellsInternal.RemoveRegion(previousStartIndex, previousStartColumnIndex,
                            previousRowCount, previousColumnCount);

                        if (SelectionUnit == DataGridSelectionUnit.CellOrRowHeader)
                        {
                            var removeRowStartIndex = previousStartIndex;
                            var removeRowEndIndex = previousStartIndex + previousRowCount - 1;

                            if (previousColumnCount <= newColumnCount)
                            {
                                // When no columns were removed, we can check fewer rows
                                if (previousRowCount > newRowCount)
                                {
                                    // One or more rows were removed, so only check those rows
                                    var removeCount = previousRowCount - newRowCount;
                                    removeRowStartIndex = previousStartIndex == currentCellIndex
                                        ? currentCellIndex
                                        : currentCellIndex - removeCount + 1;
                                    removeRowEndIndex = removeRowStartIndex + removeCount - 1;
                                }
                                else
                                {
                                    // No rows were removed, so don't check anything
                                    removeRowEndIndex = removeRowStartIndex - 1;
                                }
                            }

                            // For cells that were removed, check if their row is selected
                            for (var i = removeRowStartIndex; i <= removeRowEndIndex; i++)
                            {
                                var item = Items[i];
                                if (SelectedItems.Contains(item))
                                    // When a cell in a row is unselected, unselect the row too
                                    SelectedItems.Remove(item);
                            }
                        }
                    }

                    // Select the cells in rows within the selection range
                    SelectedCellsInternal.AddRegion(Math.Min(startIndex, endIndex),
                        Math.Min(startColumnIndex, endColumnIndex), newRowCount, newColumnCount);
                }
            }
            else
            {
                var selectedCellsContainsCellInfo = SelectedCellsInternal.Contains(cellInfo);
                var singleRowOperation = _editingRowInfo != null && _editingRowInfo.Index == cellInfo.ItemInfo.Index;
                if (!selectedCellsContainsCellInfo &&
                    singleRowOperation)
                    // ADO.Net bug workaround, see remarks.
                    selectedCellsContainsCellInfo =
                        SelectedCellsInternal.Contains(_editingRowInfo.Index, cellInfoColumnIndex);

                if (minimalModify && selectedCellsContainsCellInfo)
                {
                    // Unselect the one cell
                    if (singleRowOperation)
                        // ADO.Net bug workaround, see remarks.
                        SelectedCellsInternal.RemoveRegion(_editingRowInfo.Index, cellInfoColumnIndex, 1, 1);
                    else
                        SelectedCellsInternal.Remove(cellInfo);

                    if (SelectionUnit == DataGridSelectionUnit.CellOrRowHeader &&
                        SelectedItems.Contains(cellInfo.Item))
                        // When a cell in a row is unselected, unselect the row too
                        SelectedItems.Remove(cellInfo.Item);
                }
                else
                {
                    if (!minimalModify || !CanSelectMultipleItems)
                    {
                        // Unselect any items
                        if (SelectedItems.Count > 0) UnselectAll();

                        // Unselect all the other cells
                        SelectedCellsInternal.Clear();
                    }

                    if (singleRowOperation)
                        // ADO.Net bug workaround, see remarks.
                        SelectedCellsInternal.AddRegion(_editingRowInfo.Index, cellInfoColumnIndex, 1, 1);
                    else
                        // Select the cell
                        SelectedCellsInternal.AddValidatedCell(cellInfo);
                }

                _selectionAnchor = new DataGridCellInfo(cellInfo);
            }
        }
    }

    private void SelectItem(ItemInfo info)
    {
        SelectItem(info, true);
    }

    private void SelectItem(ItemInfo info, bool selectCells)
    {
        if (selectCells)
            using (UpdateSelectedCells())
            {
                var itemIndex = info.Index;
                var numColumns = InternalColumns.Count;
                if (itemIndex >= 0 && numColumns > 0) SelectedCellsInternal.AddRegion(itemIndex, 0, 1, numColumns);
            }

        UpdateSelectedItems(info, /* Add = */ true);
    }

    private void UnselectItem(ItemInfo info)
    {
        using (UpdateSelectedCells())
        {
            var itemIndex = info.Index;
            var numColumns = InternalColumns.Count;
            if (itemIndex >= 0 && numColumns > 0) SelectedCellsInternal.RemoveRegion(itemIndex, 0, 1, numColumns);
        }

        UpdateSelectedItems(info, /*Add = */ false);
    }

    private void UpdateSelectedItems(ItemInfo info, bool add)
    {
        var updatingSelectedItems = IsUpdatingSelectedItems;
        if (!updatingSelectedItems) BeginUpdateSelectedItems();

        try
        {
            if (add)
                SelectedItemCollection.Add(info.Clone());
            else
                SelectedItemCollection.Remove(info);
        }
        finally
        {
            if (!updatingSelectedItems) EndUpdateSelectedItems();
        }
    }

    private IDisposable UpdateSelectedCells()
    {
        return new ChangingSelectedCellsHelper(this);
    }

    private void BeginUpdateSelectedCells()
    {
        Debug.Assert(!IsUpdatingSelectedCells);
        IsUpdatingSelectedCells = true;
    }

    private void EndUpdateSelectedCells()
    {
        Debug.Assert(IsUpdatingSelectedCells);

        UpdateIsSelected();
        IsUpdatingSelectedCells = false;

        NotifySelectedCellsChanged();
    }

    private bool IsUpdatingSelectedCells { get; set; }

    private class ChangingSelectedCellsHelper : IDisposable
    {
        private readonly DataGrid _dataGrid;
        private readonly bool _wasUpdatingSelectedCells;

        internal ChangingSelectedCellsHelper(DataGrid dataGrid)
        {
            _dataGrid = dataGrid;
            _wasUpdatingSelectedCells = _dataGrid.IsUpdatingSelectedCells;
            if (!_wasUpdatingSelectedCells) _dataGrid.BeginUpdateSelectedCells();
        }

        public void Dispose()
        {
            GC.SuppressFinalize(this);
            if (!_wasUpdatingSelectedCells) _dataGrid.EndUpdateSelectedCells();
        }
    }

    private bool ShouldExtendSelection =>
        CanSelectMultipleItems && _selectionAnchor != null &&
        (_isDraggingSelection || (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift);

    private static bool ShouldMinimallyModifySelection =>
        (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control;

    private bool CanSelectRows
    {
        get
        {
            switch (SelectionUnit)
            {
                case DataGridSelectionUnit.FullRow:
                case DataGridSelectionUnit.CellOrRowHeader:
                    return true;

                case DataGridSelectionUnit.Cell:
                    return false;
            }

            Debug.Fail("Unknown SelectionUnit encountered.");
            return false;
        }
    }

    private void OnItemsCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        _currentCellContainer = null;
        List<Tuple<int, int>> ranges = null;

        using (UpdateSelectedCells())
        {
            if (e.Action == NotifyCollectionChangedAction.Reset)
            {
                ranges = new List<Tuple<int, int>>();
                LocateSelectedItems(ranges);
            }

            // Send the change notification to the selected cells collection
            SelectedCellsInternal.OnItemsCollectionChanged(e, ranges);
        }

        if (e.Action is NotifyCollectionChangedAction.Remove or NotifyCollectionChangedAction.Replace)
            foreach (var item in e.OldItems)
                ItemAttachedStorage.ClearItem(item);
        else if (e.Action == NotifyCollectionChangedAction.Reset) ItemAttachedStorage.Clear();
    }


    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        d.CoerceValue(CanUserAddRowsProperty);
        d.CoerceValue(CanUserDeleteRowsProperty);

        // Many commands use IsEnabled to determine if they are enabled or not
        CommandManager.InvalidateRequerySuggested();

        ((DataGrid)d).UpdateVisualState();
    }

    private static void OnIsKeyboardFocusWithinChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((DataGrid)d).NotifyPropertyChanged(d, e,
            DataGridNotificationTarget.Rows | DataGridNotificationTarget.RowHeaders | DataGridNotificationTarget.Cells);
    }

    protected override void OnTextInput(TextCompositionEventArgs e)
    {
        base.OnTextInput(e);

        // Only handle text from ourselves or an item container
        if (!e.Handled && !string.IsNullOrEmpty(e.Text) && IsTextSearchEnabled)
        {
            var shouldProcess = e.OriginalSource == this;
            if (!shouldProcess)
            {
                var itemsControl = ItemsControlFromItemContainer(e.OriginalSource as DependencyObject);
                shouldProcess = itemsControl == this;
                if (!shouldProcess)
                    if (itemsControl is DataGridCellsPresenter cellsPresenter)
                        shouldProcess = cellsPresenter.DataGridOwner == this;
            }

            if (shouldProcess)
            {
                var instance = TextSearch.EnsureInstance(this);

                if (instance != null)
                {
                    instance.DoSearch(e.Text);
                    // Note: we always want to handle the event to denote that we
                    // actually did something.  We wouldn't want an AccessKey
                    // to get invoked just because there wasn't a match here.
                    e.Handled = true;
                }
            }
        }
    }

    internal override bool FocusItem(ItemInfo info, ItemNavigateArgs itemNavigateArgs)
    {
        var item = info.Item;
        var returnValue = false;
        if (item != null)
        {
            var column = CurrentColumn;
            if (column == null)
            {
                SetCurrentItem(item);
            }
            else
            {
                var cell = TryFindCell(info, column);
                if (cell != null)
                {
                    cell.Focus();
                    if (ShouldSelectRowHeader)
                        HandleSelectionForRowHeaderAndDetailsInput(cell.RowOwner, /* startDragging = */ false);
                    else
                        HandleSelectionForCellInput(cell, /* startDragging = */ false, /* allowsExtendSelect = */
                            false, /* allowsMinimalSelect = */ false);
                }
            }
        }

        if (itemNavigateArgs.DeviceUsed is KeyboardDevice) KeyboardNavigation.ShowFocusVisual();
        return returnValue;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Tab:
                OnTabKeyDown(e);
                break;

            case Key.Enter:
                OnEnterKeyDown(e);
                break;

            case Key.Left:
            case Key.Right:
            case Key.Up:
            case Key.Down:
                OnArrowKeyDown(e);
                break;

            case Key.Home:
            case Key.End:
                OnHomeOrEndKeyDown(e);
                break;

            case Key.PageUp:
            case Key.PageDown:
                OnPageUpOrDownKeyDown(e);
                break;
        }

        if (!e.Handled) base.OnKeyDown(e);
    }

    private static FocusNavigationDirection KeyToTraversalDirection(Key key)
    {
        return key switch
        {
            Key.Left => FocusNavigationDirection.Left,
            Key.Right => FocusNavigationDirection.Right,
            Key.Up => FocusNavigationDirection.Up,
            _ => FocusNavigationDirection.Down
        };
    }

    private void OnArrowKeyDown(KeyEventArgs e)
    {
        var currentCellContainer = CurrentCellContainer;
        if (currentCellContainer != null)
        {
            e.Handled = true;
            var wasEditing = currentCellContainer.IsEditing;
            var keyboardNavigation = KeyboardNavigation.Current;

            var startElement = Keyboard.FocusedElement as UIElement;
            var startContentElement = startElement == null ? Keyboard.FocusedElement as ContentElement : null;
            if (startElement != null || startContentElement != null)
            {
                var navigateFromCellContainer = e.OriginalSource == currentCellContainer;
                if (navigateFromCellContainer)
                {
                    var keyboardNavigationMode = KeyboardNavigation.GetDirectionalNavigation(this);
                    if (keyboardNavigationMode == KeyboardNavigationMode.Once)
                    {
                        // KeyboardNavigation will move the focus out of the DataGrid
                        var nextFocusTarget = PredictFocus(KeyToTraversalDirection(e.Key));
                        if (nextFocusTarget != null && !keyboardNavigation.IsAncestorOfEx(this, nextFocusTarget))
                            Keyboard.Focus(nextFocusTarget as IInputElement);

                        return;
                    }

                    var currentDisplayIndex = CurrentColumn.DisplayIndex;
                    var currentInfo = CurrentInfo;
                    var currentRowIndex = currentInfo.Index;

                    var nextDisplayIndex = currentDisplayIndex;
                    var nextRowIndex = currentRowIndex;
                    var controlModifier = (e.KeyboardDevice.Modifiers & ModifierKeys.Control) == ModifierKeys.Control;

                    // if we're at a boundary, try using default navigation - it can
                    // go to an element in a header/footer, rather than in another row.
                    if (!controlModifier && (e.Key == Key.Up || e.Key == Key.Down))
                    {
                        var tryDefaultNavigation = false;

                        if (currentInfo.Item == CollectionView.NewItemPlaceholder)
                        {
                            tryDefaultNavigation = true;
                        }
                        else if (IsGrouping)
                        {
                            var currentGroupItem = DataGridHelper.FindVisualParent<GroupItem>(currentCellContainer);
                            if (currentGroupItem != null)
                                if (ItemContainerGenerator.ItemFromContainer(currentGroupItem) is
                                        CollectionViewGroupInternal cvg && cvg.Items.Count > 0)
                                    // Try default navigation if current item is first or last item of a group.
                                    if ((e.Key == Key.Up && EqualsEx(cvg.Items[0], currentInfo.Item)) ||
                                        (e.Key == Key.Down && EqualsEx(cvg.Items[^1], currentInfo.Item)))
                                    {
                                        // there might be duplicate items, so double-check the index
                                        // (this is mildly expensive, which is why we put it off until necessary)
                                        var indexOfGroupBoundary = cvg.LeafIndexFromItem(null, 0);
                                        if (e.Key == Key.Down) indexOfGroupBoundary += cvg.ItemCount - 1;
                                        if (currentRowIndex == indexOfGroupBoundary) tryDefaultNavigation = true;
                                    }
                        }
                        else
                        {
                            if ((e.Key == Key.Up && currentRowIndex == 0) ||
                                (e.Key == Key.Down && currentRowIndex == Items.Count - 1))
                                tryDefaultNavigation = true;
                        }

                        if (tryDefaultNavigation)
                            if (TryDefaultNavigation(e, currentInfo))
                                return;
                    }

                    // Reverse the navigation in RTL flow direction
                    var rtlKey = e.Key;
                    if (FlowDirection == FlowDirection.RightToLeft)
                    {
                        if (rtlKey == Key.Left)
                            rtlKey = Key.Right;
                        else if (rtlKey == Key.Right) rtlKey = Key.Left;
                    }

                    switch (rtlKey)
                    {
                        case Key.Left:
                            if (controlModifier)
                            {
                                nextDisplayIndex = InternalColumns.FirstVisibleDisplayIndex;
                            }
                            else
                            {
                                nextDisplayIndex--;
                                while (nextDisplayIndex >= 0)
                                {
                                    var column = ColumnFromDisplayIndex(nextDisplayIndex);
                                    if (column.IsVisible) break;

                                    nextDisplayIndex--;
                                }

                                if (nextDisplayIndex < 0)
                                {
                                    if (keyboardNavigationMode == KeyboardNavigationMode.Cycle)
                                    {
                                        nextDisplayIndex = InternalColumns.LastVisibleDisplayIndex;
                                    }
                                    else if (keyboardNavigationMode == KeyboardNavigationMode.Contained)
                                    {
                                        var nextFocusTarget = keyboardNavigation.PredictFocusedElement(
                                            currentCellContainer, KeyToTraversalDirection(rtlKey),
                                            false, false);
                                        if (nextFocusTarget != null &&
                                            keyboardNavigation.IsAncestorOfEx(this, nextFocusTarget))
                                            Keyboard.Focus(nextFocusTarget as IInputElement);
                                        return;
                                    }
                                    else // Continue, Local, None - move focus out of the datagrid
                                    {
                                        MoveFocus(new TraversalRequest(e.Key == Key.Left
                                            ? FocusNavigationDirection.Left
                                            : FocusNavigationDirection.Right));
                                        return;
                                    }
                                }
                            }

                            break;

                        case Key.Right:
                            if (controlModifier)
                            {
                                nextDisplayIndex = Math.Max(0, InternalColumns.LastVisibleDisplayIndex);
                            }
                            else
                            {
                                nextDisplayIndex++;
                                var columnCount = Columns.Count;
                                while (nextDisplayIndex < columnCount)
                                {
                                    var column = ColumnFromDisplayIndex(nextDisplayIndex);
                                    if (column.IsVisible) break;

                                    nextDisplayIndex++;
                                }

                                if (nextDisplayIndex >= Columns.Count)
                                {
                                    if (keyboardNavigationMode == KeyboardNavigationMode.Cycle)
                                    {
                                        nextDisplayIndex = InternalColumns.FirstVisibleDisplayIndex;
                                    }
                                    else if (keyboardNavigationMode == KeyboardNavigationMode.Contained)
                                    {
                                        var nextFocusTarget = keyboardNavigation.PredictFocusedElement(
                                            currentCellContainer, KeyToTraversalDirection(rtlKey),
                                            false, false);
                                        if (nextFocusTarget != null &&
                                            keyboardNavigation.IsAncestorOfEx(this, nextFocusTarget))
                                            Keyboard.Focus(nextFocusTarget as IInputElement);
                                        return;
                                    }
                                    else // Continue, Local, None - move focus out of the datagrid
                                    {
                                        MoveFocus(new TraversalRequest(e.Key == Key.Left
                                            ? FocusNavigationDirection.Left
                                            : FocusNavigationDirection.Right));
                                        return;
                                    }
                                }
                            }

                            break;

                        case Key.Up:
                            if (controlModifier)
                            {
                                nextRowIndex = 0;
                            }
                            else
                            {
                                nextRowIndex--;
                                if (nextRowIndex < 0)
                                {
                                    if (keyboardNavigationMode == KeyboardNavigationMode.Cycle)
                                    {
                                        nextRowIndex = Items.Count - 1;
                                    }
                                    else if (keyboardNavigationMode == KeyboardNavigationMode.Contained)
                                    {
                                        var nextFocusTarget = keyboardNavigation.PredictFocusedElement(
                                            currentCellContainer, KeyToTraversalDirection(rtlKey),
                                            false, false);
                                        if (nextFocusTarget != null &&
                                            keyboardNavigation.IsAncestorOfEx(this, nextFocusTarget))
                                            Keyboard.Focus(nextFocusTarget as IInputElement);
                                        return;
                                    }
                                    else // Continue, Local, None - move focus out of the datagrid
                                    {
                                        MoveFocus(new TraversalRequest(FocusNavigationDirection.Up));
                                        return;
                                    }
                                }
                            }

                            break;

                        case Key.Down:
                        default:
                            if (controlModifier)
                            {
                                nextRowIndex = Math.Max(0, Items.Count - 1);
                            }
                            else
                            {
                                nextRowIndex++;
                                if (nextRowIndex >= Items.Count)
                                {
                                    if (keyboardNavigationMode == KeyboardNavigationMode.Cycle)
                                    {
                                        nextRowIndex = 0;
                                    }
                                    else if (keyboardNavigationMode == KeyboardNavigationMode.Contained)
                                    {
                                        var nextFocusTarget = keyboardNavigation.PredictFocusedElement(
                                            currentCellContainer, KeyToTraversalDirection(rtlKey),
                                            false, false);
                                        if (nextFocusTarget != null &&
                                            keyboardNavigation.IsAncestorOfEx(this, nextFocusTarget))
                                            Keyboard.Focus(nextFocusTarget as IInputElement);
                                        return;
                                    }
                                    else // Continue, Local, None - move focus out of the datagrid
                                    {
                                        MoveFocus(new TraversalRequest(FocusNavigationDirection.Down));
                                        return;
                                    }
                                }
                            }

                            break;
                    }

                    var nextColumn = ColumnFromDisplayIndex(nextDisplayIndex);
                    var nextInfo = ItemInfoFromIndex(nextRowIndex);
                    ScrollCellIntoView(nextInfo, nextColumn);
                    var nextCellContainer = TryFindCell(nextInfo, nextColumn);

                    if (nextCellContainer == null || nextCellContainer == currentCellContainer ||
                        !nextCellContainer.Focus()) return;
                }

                else
                {
                    if (TryDefaultNavigation(e, null))
                        return;
                }

                // Attempt to move focus
                TraversalRequest request = new(KeyToTraversalDirection(e.Key));
                if (navigateFromCellContainer ||
                    (startElement != null && startElement.MoveFocus(request)) ||
                    (startContentElement != null && startContentElement.MoveFocus(request)))
                    SelectAndEditOnFocusMove(e, currentCellContainer, wasEditing, /* allowsExtendSelect = */
                        true, /* ignoreControlKey = */ true);
            }
        }
    }

    private bool TryDefaultNavigation(KeyEventArgs e, ItemInfo currentInfo)
    {
        if (Keyboard.FocusedElement is FrameworkElement startingElement && ItemsHost.IsAncestorOf(startingElement))
        {
            PrepareNavigateByLine(currentInfo,
                startingElement,
                e.Key == Key.Up ? FocusNavigationDirection.Up : FocusNavigationDirection.Down,
                new ItemNavigateArgs(e.KeyboardDevice, Keyboard.Modifiers),
                out var focusContainer);

            if (focusContainer != null)
            {
                var focusRow = DataGridHelper.FindVisualParent<DataGridRow>(focusContainer);
                if (focusRow == null ||
                    focusRow.DataGridOwner != this)
                {
                    focusContainer.Focus();
                    return true;
                }
            }
        }

        return false;
    }

    private void OnTabKeyDown(KeyEventArgs e)
    {
        // When the end-user uses the keyboard to tab to another cell while the current cell
        // is in edit-mode, then the next cell should enter edit mode in addition to gaining
        // focus. There is no way to detect this from the focus change events, so the cell
        // is going to handle the complete operation manually.
        // The standard focus change method is being called here, so even if focus moves
        // to something other than a cell, focus should land on the element that it would
        // have landed on anyway.
        var currentCellContainer = CurrentCellContainer;
        if (currentCellContainer != null)
        {
            var wasEditing = currentCellContainer.IsEditing;
            var previous = (e.KeyboardDevice.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift;

            // Start navigation from the current focus to allow moveing focus on other focusable elements inside the cell
            var startElement = Keyboard.FocusedElement as UIElement;
            var startContentElement = startElement == null ? Keyboard.FocusedElement as ContentElement : null;
            if (startElement != null || startContentElement != null)
            {
                e.Handled = true;

                var direction = previous ? FocusNavigationDirection.Previous : FocusNavigationDirection.Next;
                TraversalRequest request = new(direction);

                // Move focus to the the next or previous tab stop.
                if ((startElement != null && startElement.MoveFocus(request)) ||
                    (startContentElement != null && startContentElement.MoveFocus(request)))
                {
                    // If focus moved to the cell while in edit mode - keep navigating to the previous cell
                    if (wasEditing && previous && Keyboard.FocusedElement == currentCellContainer)
                        currentCellContainer.MoveFocus(request);

                    // In case of grouping if a row level commit happened due to
                    // the previous focus change, the container of the row gets
                    // removed from the visual tree by the CollectionView,
                    // but we still hang on to a cell of that row, which will be used
                    // by the call to SelectAndEditOnFocusMove. Hence re-establishing the
                    // focus appropriately in such cases.
                    if (IsGrouping && wasEditing)
                    {
                        var newCell = GetCellForSelectAndEditOnFocusMove();

                        if (newCell != null &&
                            newCell.RowDataItem == currentCellContainer.RowDataItem)
                        {
                            var realNewCell = TryFindCell(newCell.RowDataItem, newCell.Column);

                            // Forcing an UpdateLayout since the generation of the new row
                            // container which was removed earlier is done in measure.
                            if (realNewCell == null)
                            {
                                UpdateLayout();
                                realNewCell = TryFindCell(newCell.RowDataItem, newCell.Column);
                            }

                            if (realNewCell != null && realNewCell != newCell) realNewCell.Focus();
                        }
                    }

                    // When doing TAB and SHIFT+TAB focus movement, don't confuse the selection
                    // code, which also relies on SHIFT to know whether to extend selection or not.
                    SelectAndEditOnFocusMove(e, currentCellContainer, wasEditing, /* allowsExtendSelect = */
                        false, /* ignoreControlKey = */ true);
                }
            }
        }
    }

    private void OnEnterKeyDown(KeyEventArgs e)
    {
        var currentCellContainer = CurrentCellContainer;
        if (currentCellContainer != null && InternalColumns.Count > 0)
        {
            e.Handled = true;

            var column = currentCellContainer.Column;

            // Commit any current edit
            if (CommitAnyEdit() && (e.KeyboardDevice.Modifiers & ModifierKeys.Control) == 0)
            {
                var shiftModifier = (e.KeyboardDevice.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift;

                // Go to the next row, keeping the column the same
                var numItems = Items.Count;
                var index = CurrentInfo.Index;
                if (index < 0) index = Items.IndexOf(CurrentItem);
                index = Math.Max(0, Math.Min(numItems - 1, index + (shiftModifier ? -1 : 1)));

                if (index < numItems)
                {
                    var rowInfo = ItemInfoFromIndex(index);
                    ScrollIntoView(rowInfo, column);

                    if (!EqualsEx(CurrentCell.Item, rowInfo.Item))
                    {
                        // Focus the new cell
                        SetCurrentValueInternal(CurrentCellProperty, new DataGridCellInfo(rowInfo, column, this));

                        // Will never edit on ENTER, so just say that the old cell wasn't in edit mode
                        SelectAndEditOnFocusMove(e, currentCellContainer, /* wasEditing = */
                            false, /* allowsExtendSelect = */ false, /* ignoreControlKey = */ true);
                    }
                    else
                    {
                        // When the new item jumped to the bottom, CurrentCell doesn't actually change,
                        // but there is a new container.
                        currentCellContainer = CurrentCellContainer;
                        currentCellContainer?.Focus();
                    }
                }
            }
        }
    }

    private DataGridCell GetCellForSelectAndEditOnFocusMove()
    {
        var newCell = Keyboard.FocusedElement as DataGridCell;

        // If focus has moved within DataGridCell use CurrentCellContainer
        if (newCell == null && CurrentCellContainer != null && CurrentCellContainer.IsKeyboardFocusWithin)
            newCell = CurrentCellContainer;

        return newCell;
    }

    private void SelectAndEditOnFocusMove(KeyEventArgs e, DataGridCell oldCell, bool wasEditing,
        bool allowsExtendSelect, bool ignoreControlKey)
    {
        var newCell = GetCellForSelectAndEditOnFocusMove();

        if (newCell != null && newCell.DataGridOwner == this)
        {
            if (ignoreControlKey || (e.KeyboardDevice.Modifiers & ModifierKeys.Control) == 0)
            {
                if (ShouldSelectRowHeader && allowsExtendSelect)
                    HandleSelectionForRowHeaderAndDetailsInput(newCell.RowOwner, /* startDragging = */ false);
                else
                    HandleSelectionForCellInput(newCell, /* startDragging = */ false,
                        allowsExtendSelect, /* allowsMinimalSelect = */ false);
            }

            // If focus moved to a new cell within the same row that didn't
            // decide on its own to enter edit mode, put it in edit mode.
            if (wasEditing && !newCell.IsEditing && oldCell.RowDataItem == newCell.RowDataItem) BeginEdit(e);
        }
    }

    private void OnHomeOrEndKeyDown(KeyEventArgs e)
    {
        if (InternalColumns.Count > 0 && Items.Count > 0)
        {
            e.Handled = true;

            var homeKey = e.Key == Key.Home;
            var controlModifier = (e.KeyboardDevice.Modifiers & ModifierKeys.Control) == ModifierKeys.Control;

            if (controlModifier)
            {
                var scrollHost = InternalScrollHost;
                if (scrollHost != null)
                {
                    // This operation is particularly relevant when the items in the DataGrid are
                    // grouped. We want the Group Headers to be brought into view when Ctrl+Home
                    // is pressed.

                    if (homeKey)
                        scrollHost.ScrollToHome();
                    else
                        scrollHost.ScrollToEnd();
                }
            }

            // Go to the first or last cell
            var info = controlModifier ? ItemInfoFromIndex(homeKey ? 0 : Items.Count - 1) : CurrentInfo;
            var column = ColumnFromDisplayIndex(homeKey
                ? InternalColumns.FirstVisibleDisplayIndex
                : InternalColumns.LastVisibleDisplayIndex);

            ScrollCellIntoView(info, column);

            var cell = TryFindCell(info, column);
            if (cell != null)
            {
                cell.Focus();
                if (ShouldSelectRowHeader)
                    HandleSelectionForRowHeaderAndDetailsInput(cell.RowOwner, /* startDragging = */ false);
                else
                    HandleSelectionForCellInput(cell, /* startDragging = */ false, /* allowsExtendSelect = */
                        true, /* allowsMinimalSelect = */ false);
            }
        }
    }

    private void OnPageUpOrDownKeyDown(KeyEventArgs e)
    {
        // This code relies on DataGridRowsPresenter since ScrollHost relies
        // on InternalItemsHost, which relies on DataGridRowsPresenter.
        // Additionally, it relies on ViewportHeight being in logical units
        // instead of pixels.
        var scrollHost = InternalScrollHost;
        if (scrollHost != null)
        {
            e.Handled = true;

            var currentInfo = CurrentInfo;

            if (VirtualizingPanel.GetScrollUnit(this) == ScrollUnit.Item && !IsGrouping)
            {
                var rowIndex = currentInfo.Index;
                if (rowIndex >= 0)
                {
                    // Predict the page up/page down item based on the viewport height, which
                    // should be in logical units.
                    // This is not going to work well when the rows have different heights, but
                    // it is the best estimate we have at the moment.
                    var jumpDistance = Math.Max(1, (int)scrollHost.ViewportHeight - 1);
                    var targetIndex = e.Key == Key.PageUp ? rowIndex - jumpDistance : rowIndex + jumpDistance;
                    targetIndex = Math.Max(0, Math.Min(targetIndex, Items.Count - 1));

                    // Scroll the target row into view, keeping the current column
                    var targetInfo = ItemInfoFromIndex(targetIndex);
                    var currentColumn = CurrentColumn;

                    if (currentColumn == null)
                    {
                        OnBringItemIntoView(targetInfo);
                        SetCurrentItem(targetInfo.Item);
                    }
                    else
                    {
                        ScrollCellIntoView(targetInfo, currentColumn);
                        var cell = TryFindCell(targetInfo, currentColumn);
                        if (cell != null)
                        {
                            cell.Focus();
                            if (ShouldSelectRowHeader)
                                HandleSelectionForRowHeaderAndDetailsInput(cell.RowOwner, /* startDragging = */ false);
                            else
                                HandleSelectionForCellInput(cell, /* startDragging = */
                                    false, /* allowsExtendSelect = */ true, /* allowsMinimalSelect = */ false);
                        }
                    }
                }
            }
            else
            {
                var direction = e.Key == Key.PageUp ? FocusNavigationDirection.Up : FocusNavigationDirection.Down;
                var startingInfo = currentInfo;
                FrameworkElement startingElement = null;
                if (IsGrouping)
                {
                    startingElement = Keyboard.FocusedElement as FrameworkElement;
                    if (startingElement != null)
                    {
                        startingInfo = null;
                        var startingRow = startingElement as DataGridRow;
                        startingRow ??= DataGridHelper.FindVisualParent<DataGridRow>(startingElement);

                        if (startingRow != null)
                        {
                            var focusedDataGrid = ItemsControlFromItemContainer(startingRow) as DataGrid;
                            if (focusedDataGrid == this) startingInfo = ItemInfoFromContainer(startingRow);
                        }
                    }
                }

                PrepareToNavigateByPage(startingInfo, startingElement, direction,
                    new ItemNavigateArgs(Keyboard.PrimaryDevice, Keyboard.Modifiers), out var targetElement);

                var targetRowElement = targetElement as DataGridRow;
                targetRowElement ??= DataGridHelper.FindVisualParent<DataGridRow>(targetElement);

                if (targetRowElement != null)
                {
                    // Scroll the target row into view, keeping the current column
                    var targetInfo = ItemInfoFromContainer(targetRowElement);
                    var currentColumn = CurrentColumn;

                    if (currentColumn == null)
                    {
                        SetCurrentItem(targetInfo.Item);
                    }
                    else
                    {
                        var cell = TryFindCell(targetInfo, currentColumn);
                        if (cell != null)
                        {
                            cell.Focus();
                            if (ShouldSelectRowHeader)
                                HandleSelectionForRowHeaderAndDetailsInput(cell.RowOwner, /* startDragging = */ false);
                            else
                                HandleSelectionForCellInput(cell, /* startDragging = */
                                    false, /* allowsExtendSelect = */ true, /* allowsMinimalSelect = */ false);
                        }
                    }
                }
                else
                {
                    targetElement?.Focus();
                }
            }
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (_isDraggingSelection)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                // Check that the mouse has moved relative to the DataGrid.
                // This check prevents the case where a row is partially visible
                // at the bottom. If this row is clicked, then it will be scrolled
                // into view and away from the mouse. The mouse will then appear
                // (according to these messages) as if it moved over a new cell, and
                // could invoke a drag, but the actual mouse position relative to
                // the DataGrid hasn't changed.
                var currentMousePosition = Mouse.GetPosition(this);
                if (!DoubleUtil.AreClose(currentMousePosition, _dragPoint))
                {
                    _dragPoint = currentMousePosition;

                    var position = RelativeMousePosition;
                    if (position == RelativeMousePositions.Over)
                    {
                        // The mouse is within the field of cells and rows, use the actual
                        // elements to determine changes to selection.
                        if (_isRowDragging)
                        {
                            var row = MouseOverRow;
                            if (row != null && row.Item != CurrentItem)
                            {
                                // Continue a row header drag to the given row
                                HandleSelectionForRowHeaderAndDetailsInput(row, /* startDragging = */ false);
                                SetCurrentItem(row.Item);
                                e.Handled = true;
                            }
                        }
                        else
                        {
                            var cell = MouseOverCell;
                            if (cell == null)
                            {
                                var row = MouseOverRow;
                                if (row != null)
                                    // The mouse is over a row but not necessarily a cell,
                                    // such as over a header or details section. Find the
                                    // nearest cell and use that.
                                    cell = GetCellNearMouse();
                            }

                            if (cell != null && cell != CurrentCellContainer)
                            {
                                HandleSelectionForCellInput(cell, /* startDragging = */
                                    false, /* allowsExtendSelect = */ true, /* allowsMinimalSelect = */ true);
                                cell.Focus();
                                e.Handled = true;
                            }
                        }
                    }
                    else
                    {
                        // The mouse is outside of the field of cells and rows.
                        if (_isRowDragging && IsMouseToLeftOrRightOnly(position))
                        {
                            // Figure out which row the mouse is in-line with and select it
                            var row = GetRowNearMouse();
                            if (row != null && row.Item != CurrentItem)
                            {
                                // The mouse is directly to the left or right of the row
                                HandleSelectionForRowHeaderAndDetailsInput(row, /* startDragging = */ false);
                                SetCurrentItem(row.Item);
                                e.Handled = true;
                            }
                        }
                        else if (_hasAutoScrolled)
                        {
                            // The mouse is outside the grid, and we've started auto-scrolling.
                            // The user has moved the mouse and would like a quick update.
                            if (DoAutoScroll()) e.Handled = true;
                        }
                        else
                        {
                            // Ensure that the auto-scroll timer has started
                            StartAutoScroll();
                        }
                    }
                }
            }
            else
            {
                // The mouse button is up, end the drag operation
                EndDragging();
            }
        }
    }

    private static void OnAnyMouseUpThunk(object sender, MouseButtonEventArgs e)
    {
        ((DataGrid)sender).OnAnyMouseUp(e);
    }

    private void OnAnyMouseUp(MouseButtonEventArgs e)
    {
        EndDragging();
    }

    protected override void OnContextMenuOpening(ContextMenuEventArgs e)
    {
        //
        // We do not want to change selection when the DataGrid is disabled.
        //
        if (!IsEnabled) return;

        DataGridCell cell = null;
        DataGridRowHeader rowHeader = null;
        var sourceElement = e.OriginalSource as UIElement;
        while (sourceElement != null)
        {
            cell = sourceElement as DataGridCell;
            if (cell != null) break;

            rowHeader = sourceElement as DataGridRowHeader;
            if (rowHeader != null) break;

            sourceElement = VisualTreeHelper.GetParent(sourceElement) as UIElement;
        }

        if (cell != null && !cell.IsSelected && !cell.IsKeyboardFocusWithin)
        {
            cell.Focus();
            HandleSelectionForCellInput(cell, /* startDragging = */ false, /* allowsExtendSelect = */
                true, /* allowsMinimalSelect = */ true);
        }

        if (rowHeader != null)
        {
            var parentRow = rowHeader.ParentRow;
            if (parentRow != null && !parentRow.IsSelected)
                HandleSelectionForRowHeaderAndDetailsInput(parentRow, /* startDragging = */ false);
        }
    }

    private DataGridRow GetRowNearMouse()
    {
        Debug.Assert(RelativeMousePosition != RelativeMousePositions.Over,
            "The mouse is not supposed to be over the DataGrid.");

        var itemsHost = InternalItemsHost;
        if (itemsHost != null)
        {
            var isGrouping = IsGrouping;

            // Iterate from the end to the beginning since it is more common
            // to drag toward the end.
            for (var i = isGrouping ? Items.Count - 1 : itemsHost.Children.Count - 1; i >= 0; i--)
            {
                DataGridRow row = null;

                if (isGrouping)
                    // If Grouping is enabled, Children of itemsHost are not always DataGridRows
                    row = ItemContainerGenerator.ContainerFromIndex(i) as DataGridRow;
                else
                    row = itemsHost.Children[i] as DataGridRow;

                if (row != null)
                {
                    var pt = Mouse.GetPosition(row);
                    Rect rowBounds = new(new Point(), row.RenderSize);
                    if (pt.Y >= rowBounds.Top && pt.Y <= rowBounds.Bottom)
                        // The mouse cursor's Y position is within the Y bounds of the row
                        return row;
                }
            }
        }

        return null;
    }

    private DataGridCell GetCellNearMouse()
    {
        var itemsHost = InternalItemsHost;
        if (itemsHost != null)
        {
            Rect itemsHostBounds = new(new Point(), itemsHost.RenderSize);
            var closestDistance = double.PositiveInfinity;
            DataGridCell closestCell = null;
            var isMouseInCorner = IsMouseInCorner(RelativeMousePosition);
            var isGrouping = IsGrouping;

            // Iterate from the end to the beginning since it is more common
            // to drag toward the end.
            for (var i = isGrouping ? Items.Count - 1 : itemsHost.Children.Count - 1; i >= 0; i--)
            {
                DataGridRow row = null;

                if (isGrouping)
                    // If Grouping is enabled, Children of itemsHost are not always DataGridRows
                    row = ItemContainerGenerator.ContainerFromIndex(i) as DataGridRow;
                else
                    row = itemsHost.Children[i] as DataGridRow;

                if (row != null)
                {
                    var cellsPresenter = row.CellsPresenter;
                    if (cellsPresenter != null)
                    {
                        // Go through all of the instantiated cells and find the closest cell
                        var cellTracker = cellsPresenter.CellTrackingRoot;
                        while (cellTracker != null)
                        {
                            var cell = cellTracker.Container;

                            if (CalculateCellDistance(cell, row, itemsHost, itemsHostBounds, isMouseInCorner,
                                    out var cellDistance))
                                if (closestCell == null || cellDistance < closestDistance)
                                {
                                    // This cell's distance is less, so make it the closest cell
                                    closestDistance = cellDistance;
                                    closestCell = cell;
                                }

                            cellTracker = cellTracker.Next;
                        }

                        // Check if the header is close
                        var rowHeader = row.RowHeader;
                        if (rowHeader != null)
                            if (CalculateCellDistance(rowHeader, row, itemsHost, itemsHostBounds, isMouseInCorner,
                                    out var cellDistance))
                                if (closestCell == null || cellDistance < closestDistance)
                                {
                                    // If the header is the closest, then use the first cell from the row
                                    var cell = row.TryGetCell(DisplayIndexMap[0]);
                                    if (cell != null)
                                    {
                                        closestDistance = cellDistance;
                                        closestCell = cell;
                                    }
                                }
                    }
                }
            }

            return closestCell;
        }

        return null;
    }

    private static bool CalculateCellDistance(FrameworkElement cell, DataGridRow rowOwner, Panel itemsHost,
        Rect itemsHostBounds, bool isMouseInCorner, out double distance)
    {
        var transform = cell.TransformToAncestor(itemsHost);
        Rect cellBounds = new(new Point(), cell.RenderSize);

        // Limit to only cells that are entirely visible
        if (itemsHostBounds.Contains(transform.TransformBounds(cellBounds)))
        {
            var pt = Mouse.GetPosition(cell);
            if (isMouseInCorner)
            {
                // When the mouse is in the corner, go by distance from center of the cell
                Vector v = new(pt.X - cellBounds.Width * 0.5, pt.Y - cellBounds.Height * 0.5);
                distance = v.Length;
                return true;
            }

            var rowPt = Mouse.GetPosition(rowOwner);
            Rect rowBounds = new(new Point(), rowOwner.RenderSize);

            // The mouse should overlap a row or column
            if (pt.X >= cellBounds.Left && pt.X <= cellBounds.Right)
            {
                // The mouse is within a column
                if (rowPt.Y >= rowBounds.Top && rowPt.Y <= rowBounds.Bottom)
                    // Mouse is within the cell
                    distance = 0.0;
                else
                    // Mouse is outside but is within a columns horizontal bounds
                    distance = Math.Abs(pt.Y - cellBounds.Top);

                return true;
            }

            if (rowPt.Y >= rowBounds.Top && rowPt.Y <= rowBounds.Bottom)
            {
                // Mouse is outside but is within a row's vertical bounds
                distance = Math.Abs(pt.X - cellBounds.Left);
                return true;
            }
        }

        distance = double.PositiveInfinity;
        return false;
    }

    private DataGridRow MouseOverRow
    {
        get
        {
            var element = Mouse.DirectlyOver as UIElement;
            DataGridRow row = null;

            while (element != null)
            {
                row = DataGridHelper.FindVisualParent<DataGridRow>(element);
                if (row == null || row.DataGridOwner == this)
                    break;

                element = VisualTreeHelper.GetParent(row) as UIElement;
            }

            return row;
        }
    }

    // The cell that the mouse is over.
    private DataGridCell MouseOverCell
    {
        get
        {
            var element = Mouse.DirectlyOver as UIElement;
            DataGridCell cell = null;

            while (element != null)
            {
                cell = DataGridHelper.FindVisualParent<DataGridCell>(element);
                if (cell == null || cell.DataGridOwner == this)
                    break;

                element = VisualTreeHelper.GetParent(cell) as UIElement;
            }

            return cell;
        }
    }

    private RelativeMousePositions RelativeMousePosition
    {
        get
        {
            var position = RelativeMousePositions.Over;

            var itemsHost = InternalItemsHost;
            if (itemsHost != null)
            {
                var pt = Mouse.GetPosition(itemsHost);
                Rect bounds = new(new Point(), itemsHost.RenderSize);

                if (pt.X < bounds.Left)
                    position |= RelativeMousePositions.Left;
                else if (pt.X > bounds.Right) position |= RelativeMousePositions.Right;

                if (pt.Y < bounds.Top)
                    position |= RelativeMousePositions.Above;
                else if (pt.Y > bounds.Bottom) position |= RelativeMousePositions.Below;
            }

            return position;
        }
    }

    private static bool IsMouseToLeft(RelativeMousePositions position)
    {
        return (position & RelativeMousePositions.Left) == RelativeMousePositions.Left;
    }

    private static bool IsMouseToRight(RelativeMousePositions position)
    {
        return (position & RelativeMousePositions.Right) == RelativeMousePositions.Right;
    }

    private static bool IsMouseAbove(RelativeMousePositions position)
    {
        return (position & RelativeMousePositions.Above) == RelativeMousePositions.Above;
    }

    private static bool IsMouseBelow(RelativeMousePositions position)
    {
        return (position & RelativeMousePositions.Below) == RelativeMousePositions.Below;
    }

    private static bool IsMouseToLeftOrRightOnly(RelativeMousePositions position)
    {
        return position is RelativeMousePositions.Left or RelativeMousePositions.Right;
    }

    private static bool IsMouseInCorner(RelativeMousePositions position)
    {
        return position is not RelativeMousePositions.Over and
            not RelativeMousePositions.Above and
            not RelativeMousePositions.Below and
            not RelativeMousePositions.Left and
            not RelativeMousePositions.Right;
    }

    [Flags]
    private enum RelativeMousePositions
    {
        Over = 0x00,
        Above = 0x01,
        Below = 0x02,
        Left = 0x04,
        Right = 0x08
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new DataGridAutomationPeer(this);
    }

    private CellAutomationValueHolder GetCellAutomationValueHolder(object item, DataGridColumn column)
    {
        if (_editingRowInfo == null || !EqualsEx(item, _editingRowInfo.Item) ||
            !_editingCellAutomationValueHolders.TryGetValue(column, out var cellAutomationValueHolder))
        {
            var cell = TryFindCell(item, column);
            cellAutomationValueHolder =
                cell != null
                    ? new CellAutomationValueHolder(cell)
                    : new CellAutomationValueHolder(item, column);
        }

        return cellAutomationValueHolder;
    }

    internal string GetCellAutomationValue(object item, DataGridColumn column)
    {
        var cellAutomationValueHolder = GetCellAutomationValueHolder(item, column);
        return cellAutomationValueHolder.Value;
    }

    internal object GetCellClipboardValue(object item, DataGridColumn column)
    {
        var cellAutomationValueHolder = GetCellAutomationValueHolder(item, column);
        return cellAutomationValueHolder.GetClipboardValue();
    }

    internal void SetCellAutomationValue(object item, DataGridColumn column, string value)
    {
        SetCellValue(item, column, value, false /*clipboard*/);
    }

    internal void SetCellClipboardValue(object item, DataGridColumn column, object value)
    {
        SetCellValue(item, column, value, true /*clipboard*/);
    }

    private void SetCellValue(object item, DataGridColumn column, object value, bool clipboard)
    {
        // Put focus on the cell
        CurrentCellContainer = TryFindCell(item, column);
        if (CurrentCellContainer == null)
        {
            // If current cell has been virtualized away - scroll it into view
            ScrollCellIntoView(NewItemInfo(item), column);
            CurrentCellContainer = TryFindCell(item, column);
        }

        if (CurrentCellContainer == null) return;

        // Check if trying to edit cell while previously edited cell has an error.
        // BeginEdit will fail if there is a validation error.
        if (BeginEdit())
        {
            if (_editingCellAutomationValueHolders.TryGetValue(column, out var holder))
                holder.SetValue(this, value, clipboard); // calls CommitEdit
            else
                // if there's no automation value-holder, we can't honor the SetValue request,
                // so just cancel the edit
                CancelEdit();
        }
    }

    // create an automation value-holder for the given cell
    private void EnsureCellAutomationValueHolder(DataGridCell cell)
    {
        if (!_editingCellAutomationValueHolders.ContainsKey(cell.Column))
            _editingCellAutomationValueHolders.Add(cell.Column, new CellAutomationValueHolder(cell));
    }

    // update the automation/clipboard value for the given cell
    private void UpdateCellAutomationValueHolder(DataGridCell cell)
    {
        if (_editingCellAutomationValueHolders.TryGetValue(cell.Column, out var holder)) holder.TrackValue();
    }

    // release the automation value-holders, after notifying them one final time.
    // This is called at CommitEdit and CancelEdit time.
    private void ReleaseCellAutomationValueHolders()
    {
        foreach (var kvp in _editingCellAutomationValueHolders) kvp.Value.TrackValue();

        _editingCellAutomationValueHolders.Clear();
    }


    internal class CellAutomationValueHolder
    {
        private static readonly DependencyProperty CellContentProperty =
            DependencyProperty.RegisterAttached("CellContent", typeof(string), typeof(CellAutomationValueHolder));

        private static readonly DependencyProperty CellClipboardProperty =
            DependencyProperty.RegisterAttached("CellClipboard", typeof(object), typeof(CellAutomationValueHolder));


        private readonly DataGridCell _cell;
        private DataGridColumn _column;
        private bool _inSetValue;
        private object _item;

        // Track the value of an actual cell
        public CellAutomationValueHolder(DataGridCell cell)
        {
            _cell = cell;
            Initialize(cell.RowDataItem, cell.Column);
        }

        // Track the value of an (item,column) that has no corresponding cell.
        // This is used only to get the value from a virtualized item.
        public CellAutomationValueHolder(object item, DataGridColumn column)
        {
            Initialize(item, column);
        }

        public string Value { get; private set; }

        private void Initialize(object item, DataGridColumn column)
        {
            _item = item;
            _column = column;
            Value = GetValue();
        }

        // called by DataGrid when the value has potentially changed
        public void TrackValue()
        {
            var newValue = GetValue();

            if (newValue != Value)
            {
                if (AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged))
                {
                    var column = _cell != null ? _cell.Column : _column;
                    if (column.DataGridOwner != null)
                        if (DataGridAutomationPeer.FromElement(column.DataGridOwner) is DataGridAutomationPeer peer)
                        {
                            var item = _cell != null ? _cell.DataContext : _item;
                            if (peer.FindOrCreateItemAutomationPeer(item) is DataGridItemAutomationPeer
                                dataGridItemAutomationPeer)
                            {
                                var cellPeer = dataGridItemAutomationPeer.GetOrCreateCellItemPeer(column);
                                cellPeer?.RaisePropertyChangedEvent(ValuePatternIdentifiers.ValueProperty, Value,
                                    newValue);
                            }
                        }
                }

                Value = newValue;
            }
        }

        // get the current value
        private string GetValue()
        {
            string value;
            if (_column.ClipboardContentBinding == null)
            {
                value = null;
            }
            else if (_inSetValue)
            {
                // when setting the value from automation, there's a re-entrant call:
                //      SetValue->CommitEdit->TrackValue->GetValue.
                // Inside this re-entrant call, there's already a binding in place,
                // and it has the value we want.
                value = (string)_cell.GetValue(CellContentProperty);
            }
            else
            {
                FrameworkElement target;
                if (_cell != null)
                    // Bind the CellContent property of the cell itself.
                    // The binding will participate in the row's BindingGroup, and
                    // pick up a proposed value (if any).
                    target = _cell;
                else
                    // lacking a cell, bind a dummy element directly to the data item
                    target = new FrameworkElement
                    {
                        DataContext = _item
                    };

                BindingOperations.SetBinding(target, CellContentProperty, _column.ClipboardContentBinding);
                value = (string)target.GetValue(CellContentProperty);
                BindingOperations.ClearBinding(target, CellContentProperty);
            }

            return value;
        }

        // get the current clipboard value.  This is similar to the "content" value,
        // except that it has type Object (rather than String).  We don't track
        // the clipboard value, since no one is interested in changes.  Instead,
        // we recompute it every time it's requested.
        public object GetClipboardValue()
        {
            object value;
            if (_column.ClipboardContentBinding == null)
            {
                value = null;
            }
            else
            {
                FrameworkElement target;
                if (_cell != null)
                    // Bind the CellClipboard property of the cell itself.
                    // The binding will participate in the row's BindingGroup, and
                    // pick up a proposed value (if any).
                    target = _cell;
                else
                    // lacking a cell, bind a dummy element directly to the data item
                    target = new FrameworkElement
                    {
                        DataContext = _item
                    };

                BindingOperations.SetBinding(target, CellClipboardProperty, _column.ClipboardContentBinding);
                value = target.GetValue(CellClipboardProperty);
                BindingOperations.ClearBinding(target, CellClipboardProperty);
            }

            return value;
        }

        // set the value (used when setting value via automation)
        public void SetValue(DataGrid dataGrid, object value, bool clipboard)
        {
            if (_column.ClipboardContentBinding == null)
                return;

            _inSetValue = true;

            // add a two-way binding (it joins the BindingGroup)
            var dp = clipboard ? CellClipboardProperty : CellContentProperty;
            var binding = _column.ClipboardContentBinding.Clone(BindingMode.TwoWay);
            BindingOperations.SetBinding(_cell, dp, binding);

            // set the new value
            _cell.SetValue(dp, value);

            // do a cell-level commit - this will validate the new value
            dataGrid.CommitEdit();

            // whether valid or not, remove the binding.  The binding group will
            // remember the proposed value
            BindingOperations.ClearBinding(_cell, dp);

            _inSetValue = false;
        }
    }


    internal DataGridCell TryFindCell(DataGridCellInfo info)
    {
        // Does not de-virtualize cells
        return TryFindCell(LeaseItemInfo(info.ItemInfo), info.Column);
    }

    internal DataGridCell TryFindCell(ItemInfo info, DataGridColumn column)
    {
        // Does not de-virtualize cells
        var row = (DataGridRow)info.Container;
        var columnIndex = InternalColumns.IndexOf(column);
        if (row != null && columnIndex >= 0) return row.TryGetCell(columnIndex);

        return null;
    }

    internal DataGridCell TryFindCell(object item, DataGridColumn column)
    {
        // Does not de-virtualize cells
        var row = (DataGridRow)ItemContainerGenerator.ContainerFromItem(item);
        var columnIndex = InternalColumns.IndexOf(column);
        if (row != null && columnIndex >= 0) return row.TryGetCell(columnIndex);

        return null;
    }


    public static readonly DependencyProperty CanUserSortColumnsProperty =
        DependencyProperty.Register(
            "CanUserSortColumns",
            typeof(bool),
            typeof(DataGrid),
            new FrameworkPropertyMetadata(true, OnCanUserSortColumnsPropertyChanged, OnCoerceCanUserSortColumns));

    public bool CanUserSortColumns
    {
        get => (bool)GetValue(CanUserSortColumnsProperty);
        set => SetValue(CanUserSortColumnsProperty, value);
    }

    private static object OnCoerceCanUserSortColumns(DependencyObject d, object baseValue)
    {
        var dataGrid = (DataGrid)d;
        if (DataGridHelper.IsPropertyTransferEnabled(dataGrid, CanUserSortColumnsProperty) &&
            DataGridHelper.IsDefaultValue(dataGrid, CanUserSortColumnsProperty) &&
            !dataGrid.Items.CanSort)
            return false;
        return baseValue;
    }

    private static void OnCanUserSortColumnsPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dataGrid = (DataGrid)d;
        DataGridHelper.TransferProperty(dataGrid, CanUserSortColumnsProperty);
        OnNotifyColumnPropertyChanged(d, e);
    }

    public event DataGridSortingEventHandler Sorting;

    protected virtual void OnSorting(DataGridSortingEventArgs eventArgs)
    {
        eventArgs.Handled = false;
        if (Sorting != null) Sorting(this, eventArgs);

        if (!eventArgs.Handled)
            DefaultSort(
                eventArgs.Column,
                /* clearExistinSortDescriptions */
                (Keyboard.Modifiers & ModifierKeys.Shift) != ModifierKeys.Shift);
    }

    internal void PerformSort(DataGridColumn sortColumn)
    {
        Debug.Assert(sortColumn != null, "column should not be null");

        if (!CanUserSortColumns || !sortColumn.CanUserSort) return;

        if (CommitAnyEdit())
        {
            PrepareForSort(sortColumn);

            DataGridSortingEventArgs eventArgs = new(sortColumn);
            OnSorting(eventArgs);

            if (Items.NeedsRefresh)
                try
                {
                    Items.Refresh();
                }
                catch (InvalidOperationException invalidOperationException)
                {
                    Items.SortDescriptions.Clear();
                    throw new InvalidOperationException(SR.DataGrid_ProbableInvalidSortDescription,
                        invalidOperationException);
                }
        }
    }

    private void PrepareForSort(DataGridColumn sortColumn)
    {
        if ((Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift) return;

        if (Columns != null)
            foreach (var column in Columns)
                if (column != sortColumn)
                    column.SortDirection = null;
    }

    private void DefaultSort(DataGridColumn column, bool clearExistingSortDescriptions)
    {
        var sortDirection = ListSortDirection.Ascending;
        var currentSortDirection = column.SortDirection;
        if (currentSortDirection.HasValue &&
            currentSortDirection.Value == ListSortDirection.Ascending)
            sortDirection = ListSortDirection.Descending;

        var sortPropertyName = column.SortMemberPath;
        if (!string.IsNullOrEmpty(sortPropertyName))
            try
            {
                using (Items.DeferRefresh())
                {
                    var descriptorIndex = -1;
                    if (clearExistingSortDescriptions)
                        // clear the sortdesriptions collection
                        Items.SortDescriptions.Clear();
                    else
                        // get the index of existing descriptor to replace it
                        for (var i = 0; i < Items.SortDescriptions.Count; i++)
                            if (string.Equals(Items.SortDescriptions[i].PropertyName, sortPropertyName,
                                    StringComparison.Ordinal) &&
                                (GroupingSortDescriptionIndices == null ||
                                 !GroupingSortDescriptionIndices.Contains(i)))
                            {
                                descriptorIndex = i;
                                break;
                            }

                    SortDescription sortDescription = new(sortPropertyName, sortDirection);
                    if (descriptorIndex >= 0)
                        Items.SortDescriptions[descriptorIndex] = sortDescription;
                    else
                        Items.SortDescriptions.Add(sortDescription);

                    if (clearExistingSortDescriptions || !_sortingStarted)
                    {
                        RegenerateGroupingSortDescriptions();
                        _sortingStarted = true;
                    }
                }

                column.SortDirection = sortDirection;
            }
            catch (InvalidOperationException invalidOperationException)
            {
                TraceData.TraceAndNotify(TraceEventType.Error,
                    TraceData.CannotSort(sortPropertyName),
                    invalidOperationException);
                Items.SortDescriptions.Clear();
            }
    }

    private List<int> GroupingSortDescriptionIndices { get; set; }

    private void OnItemsSortDescriptionsChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        if (_ignoreSortDescriptionsChange || GroupingSortDescriptionIndices == null) return;

        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add:
                Debug.Assert(e.NewItems.Count == 1, "SortDescriptionCollection should handle one element at a time");
                for (int i = 0, count = GroupingSortDescriptionIndices.Count; i < count; i++)
                    if (GroupingSortDescriptionIndices[i] >= e.NewStartingIndex)
                        GroupingSortDescriptionIndices[i]++;

                break;
            case NotifyCollectionChangedAction.Remove:
                Debug.Assert(e.OldItems.Count == 1, "SortDescriptionCollection should handle one element at a time");
                for (int i = 0, count = GroupingSortDescriptionIndices.Count; i < count; i++)
                    if (GroupingSortDescriptionIndices[i] > e.OldStartingIndex)
                    {
                        GroupingSortDescriptionIndices[i]--;
                    }
                    else if (GroupingSortDescriptionIndices[i] == e.OldStartingIndex)
                    {
                        GroupingSortDescriptionIndices.RemoveAt(i);
                        i--;
                        count--;
                    }

                break;
            case NotifyCollectionChangedAction.Move:
                // SortDescriptionCollection doesnt support move, atleast as an atomic operation. Hence Do nothing.
                break;
            case NotifyCollectionChangedAction.Replace:
                Debug.Assert(e.OldItems.Count == 1 && e.NewItems.Count == 1,
                    "SortDescriptionCollection should handle one element at a time");
                GroupingSortDescriptionIndices.Remove(e.OldStartingIndex);
                break;
            case NotifyCollectionChangedAction.Reset:
                GroupingSortDescriptionIndices.Clear();
                break;
        }
    }

    private void RemoveGroupingSortDescriptions()
    {
        if (GroupingSortDescriptionIndices == null) return;

        var originalIgnoreSortDescriptionChanges = _ignoreSortDescriptionsChange;
        _ignoreSortDescriptionsChange = true;
        try
        {
            for (int i = 0, count = GroupingSortDescriptionIndices.Count; i < count; i++)
                Items.SortDescriptions.RemoveAt(GroupingSortDescriptionIndices[i] - i);

            GroupingSortDescriptionIndices.Clear();
        }
        finally
        {
            _ignoreSortDescriptionsChange = originalIgnoreSortDescriptionChanges;
        }
    }

    private static bool CanConvertToSortDescription(PropertyGroupDescription propertyGroupDescription)
    {
        if (propertyGroupDescription != null &&
            propertyGroupDescription.Converter == null &&
            propertyGroupDescription.StringComparison == StringComparison.Ordinal)
            return true;

        return false;
    }

    private void AddGroupingSortDescriptions()
    {
        var originalIgnoreSortDescriptionChanges = _ignoreSortDescriptionsChange;
        _ignoreSortDescriptionsChange = true;
        try
        {
            var insertIndex = 0;
            foreach (var groupDescription in Items.GroupDescriptions)
            {
                var propertyGroupDescription = groupDescription as PropertyGroupDescription;
                if (CanConvertToSortDescription(propertyGroupDescription))
                {
                    SortDescription sortDescription =
                        new(propertyGroupDescription.PropertyName, ListSortDirection.Ascending);
                    Items.SortDescriptions.Insert(insertIndex, sortDescription);
                    GroupingSortDescriptionIndices ??= new List<int>();

                    GroupingSortDescriptionIndices.Add(insertIndex++);
                }
            }
        }
        finally
        {
            _ignoreSortDescriptionsChange = originalIgnoreSortDescriptionChanges;
        }
    }

    private void RegenerateGroupingSortDescriptions()
    {
        RemoveGroupingSortDescriptions();
        AddGroupingSortDescriptions();
    }

    private void OnItemsGroupDescriptionsChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        EnqueueNewItemMarginComputation();
        if (!_sortingStarted) return;

        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add:
                Debug.Assert(e.NewItems.Count == 1, "GroupDescriptionCollection should handle one element at a time");
                if (CanConvertToSortDescription(e.NewItems[0] as PropertyGroupDescription))
                    RegenerateGroupingSortDescriptions();

                break;
            case NotifyCollectionChangedAction.Remove:
                Debug.Assert(e.OldItems.Count == 1, "GroupDescriptionCollection should handle one element at a time");
                if (CanConvertToSortDescription(e.OldItems[0] as PropertyGroupDescription))
                    RegenerateGroupingSortDescriptions();

                break;
            case NotifyCollectionChangedAction.Move:
                // Do Nothing
                break;
            case NotifyCollectionChangedAction.Replace:
                Debug.Assert(e.OldItems.Count == 1 && e.NewItems.Count == 1,
                    "GroupDescriptionCollection should handle one element at a time");
                if (CanConvertToSortDescription(e.OldItems[0] as PropertyGroupDescription) ||
                    CanConvertToSortDescription(e.NewItems[0] as PropertyGroupDescription))
                    RegenerateGroupingSortDescriptions();

                break;
            case NotifyCollectionChangedAction.Reset:
                RemoveGroupingSortDescriptions();
                break;
        }
    }


    public event EventHandler AutoGeneratedColumns;

    public event EventHandler<DataGridAutoGeneratingColumnEventArgs> AutoGeneratingColumn;

    public static readonly DependencyProperty AutoGenerateColumnsProperty =
        DependencyProperty.Register("AutoGenerateColumns", typeof(bool), typeof(DataGrid),
            new FrameworkPropertyMetadata(true, OnAutoGenerateColumnsPropertyChanged));

    public bool AutoGenerateColumns
    {
        get => (bool)GetValue(AutoGenerateColumnsProperty);
        set => SetValue(AutoGenerateColumnsProperty, value);
    }

    protected virtual void OnAutoGeneratedColumns(EventArgs e)
    {
        if (AutoGeneratedColumns != null) AutoGeneratedColumns(this, e);
    }

    protected virtual void OnAutoGeneratingColumn(DataGridAutoGeneratingColumnEventArgs e)
    {
        if (AutoGeneratingColumn != null) AutoGeneratingColumn(this, e);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (_measureNeverInvoked)
        {
            _measureNeverInvoked = false;
            if (AutoGenerateColumns) AddAutoColumns();

            InternalColumns.InitializeDisplayIndexMap();

            // FrozenColumns rely on column DisplayIndex
            CoerceValue(FrozenColumnCountProperty);

            // These properties rely on a variety of properties. This is necessary since
            // our default (true) is actually incorrect initially (when ItemsSource is null).
            // So, we delay to this point, in case ItemsSource is never set, to coerce them
            // to their correct values. If ItemsSource did change, then they will have their
            // correct values already and this is extra work.
            CoerceValue(CanUserAddRowsProperty);
            CoerceValue(CanUserDeleteRowsProperty);

            // We need to call this in case CanUserAddRows has remained true (the default value)
            // since startup and no one has set the placeholder position.
            UpdateNewItemPlaceholder( /* isAddingNewItem = */ false);

            // always use an ItemBindingGroup
            EnsureItemBindingGroup();

            // always turn on SharesProposedValues
            ItemBindingGroup.SharesProposedValues = true;
        }
        else if (DeferAutoGeneration && AutoGenerateColumns)
        {
            // Try to generate auto columns if it was deferred earlier.
            AddAutoColumns();
        }

        return base.MeasureOverride(availableSize);
    }

    // Set the ItemBindingGroup property, if the user hasn't done so already
    private void EnsureItemBindingGroup()
    {
        if (ItemBindingGroup == null)
        {
            _defaultBindingGroup = new BindingGroup();
            SetCurrentValue(ItemBindingGroupProperty, _defaultBindingGroup);
        }
    }

    private void ClearSortDescriptionsOnItemsSourceChange()
    {
        Items.SortDescriptions.Clear();
        _sortingStarted = false;
        var groupingSortDescriptionIndices = GroupingSortDescriptionIndices;
        groupingSortDescriptionIndices?.Clear();
        foreach (var column in Columns) column.SortDirection = null;
    }

    private static object OnCoerceItemsSourceProperty(DependencyObject d, object baseValue)
    {
        var dataGrid = (DataGrid)d;
        if (baseValue != dataGrid._cachedItemsSource && dataGrid._cachedItemsSource != null)
            dataGrid.ClearSortDescriptionsOnItemsSourceChange();

        return baseValue;
    }

    protected override void OnItemsSourceChanged(IEnumerable oldValue, IEnumerable newValue)
    {
        base.OnItemsSourceChanged(oldValue, newValue);

        // ItemsControl calls a ClearValue on ItemsSource property
        // whenever it is set to null. So Coercion is not called
        // in such case. Hence clearing the SortDescriptions and
        // GroupDescriptions here when new value is null.
        if (newValue == null) ClearSortDescriptionsOnItemsSourceChange();

        _cachedItemsSource = newValue;

        using (UpdateSelectedCells())
        {
            // Selector will try to maintain the previous row selection.
            // Keep SelectedCells in sync.
            List<Tuple<int, int>> ranges = new();
            LocateSelectedItems(ranges);
            SelectedCellsInternal.RestoreOnlyFullRows(ranges);
        }

        if (AutoGenerateColumns) RegenerateAutoColumns();

        InternalColumns.RefreshAutoWidthColumns = true;
        InternalColumns.InvalidateColumnWidthsComputation();

        CoerceValue(CanUserAddRowsProperty);
        CoerceValue(CanUserDeleteRowsProperty);
        DataGridHelper.TransferProperty(this, CanUserSortColumnsProperty);

        ResetRowHeaderActualWidth();

        UpdateNewItemPlaceholder( /* isAddingNewItem = */ false);

        HasCellValidationError = false;
        HasRowValidationError = false;
    }

    private bool DeferAutoGeneration { get; set; }

    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);

        if (e.Action == NotifyCollectionChangedAction.Add)
        {
            if (DeferAutoGeneration)
                // Add Auto columns only if it was deferred earlier
                AddAutoColumns();
        }
        else if (e.Action is NotifyCollectionChangedAction.Remove or NotifyCollectionChangedAction.Replace)
        {
            if (HasRowValidationError || HasCellValidationError)
                foreach (var item in e.OldItems)
                    if (IsAddingOrEditingRowItem(item))
                    {
                        HasRowValidationError = false;
                        HasCellValidationError = false;
                        break;
                    }
        }
        else if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            ResetRowHeaderActualWidth();
            HasRowValidationError = false;
            HasCellValidationError = false;
        }
    }

    internal override void AdjustItemInfoOverride(NotifyCollectionChangedEventArgs e)
    {
        List<ItemInfo> list = new();

        if (_selectionAnchor != null)
            list.Add(_selectionAnchor.Value.ItemInfo);

        if (_editingRowInfo != null)
            list.Add(_editingRowInfo);

        if (CellInfoNeedsAdjusting(CurrentCell))
            list.Add(CurrentCell.ItemInfo);

        AdjustItemInfos(e, list);
        base.AdjustItemInfoOverride(e);
    }

    internal override void AdjustItemInfosAfterGeneratorChangeOverride()
    {
        List<ItemInfo> list = new();

        if (_selectionAnchor != null)
            list.Add(_selectionAnchor.Value.ItemInfo);

        if (_editingRowInfo != null)
            list.Add(_editingRowInfo);

        if (CellInfoNeedsAdjusting(CurrentCell))
            list.Add(CurrentCell.ItemInfo);

        AdjustItemInfosAfterGeneratorChange(list, false);
        base.AdjustItemInfosAfterGeneratorChangeOverride();
        AdjustPendingInfos();
    }

    private static bool CellInfoNeedsAdjusting(DataGridCellInfo cellInfo)
    {
        var info = cellInfo.ItemInfo;
        return info != null && info.Index != -1;
    }

    // If pending items now have a known index, adjust selected cells
    private void AdjustPendingInfos()
    {
        int columnCount;
        if (_pendingInfos != null && _pendingInfos.Count > 0 && (columnCount = InternalColumns.Count) > 0)
            using (UpdateSelectedCells())
            {
                for (var i = _pendingInfos.Count - 1; i >= 0; --i)
                {
                    var info = _pendingInfos[i];
                    if (info.Index >= 0)
                    {
                        _pendingInfos.RemoveAt(i);
                        SelectedCellsInternal.AddRegion(info.Index, 0, 1, columnCount);
                    }
                }
            }
    }

    private void AddAutoColumns()
    {
        var itemProperties = ((IItemProperties)Items).ItemProperties;
        if (itemProperties == null && DataItemsCount == 0)
        {
            // do deferred generation
            DeferAutoGeneration = true;
        }
        else if (!_measureNeverInvoked)
        {
            GenerateColumns(
                itemProperties,
                this,
                null);

            DeferAutoGeneration = false;

            OnAutoGeneratedColumns(EventArgs.Empty);
        }
    }

    private void DeleteAutoColumns()
    {
        if (!DeferAutoGeneration && !_measureNeverInvoked)
        {
            for (var columnIndex = Columns.Count - 1; columnIndex >= 0; --columnIndex)
                if (Columns[columnIndex].IsAutoGenerated)
                    Columns.RemoveAt(columnIndex);
        }
        else
        {
            DeferAutoGeneration = false;
        }
    }

    private void RegenerateAutoColumns()
    {
        DeleteAutoColumns();
        AddAutoColumns();
    }

    public static Collection<DataGridColumn> GenerateColumns(IItemProperties itemProperties)
    {
        ArgumentNullException.ThrowIfNull(itemProperties);

        Collection<DataGridColumn> columnCollection = new();
        GenerateColumns(
            itemProperties.ItemProperties,
            null,
            columnCollection);
        return columnCollection;
    }

    private static void GenerateColumns(
        ReadOnlyCollection<ItemPropertyInfo> itemProperties,
        DataGrid dataGrid,
        Collection<DataGridColumn> columnCollection)
    {
        Debug.Assert(dataGrid != null || columnCollection != null,
            "Both dataGrid and columnCollection cannot not be null at the same time");

        if (itemProperties != null &&
            itemProperties.Count > 0)
            foreach (var itemProperty in itemProperties)
            {
                var dataGridColumn = DataGridColumn.CreateDefaultColumn(itemProperty);

                if (dataGrid != null)
                {
                    // AutoGeneratingColumn event is raised before generating and adding column to datagrid
                    // and the column returned by the event handler is used instead of the original column.
                    DataGridAutoGeneratingColumnEventArgs eventArgs = new(dataGridColumn, itemProperty);
                    dataGrid.OnAutoGeneratingColumn(eventArgs);

                    if (!eventArgs.Cancel && eventArgs.Column != null)
                    {
                        eventArgs.Column.IsAutoGenerated = true;
                        dataGrid.Columns.Add(eventArgs.Column);
                    }
                }
                else
                {
                    columnCollection.Add(dataGridColumn);
                }
            }
    }

    private static void OnAutoGenerateColumnsPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var newValue = (bool)e.NewValue;

        var dataGrid = (DataGrid)d;

        if (newValue)
            dataGrid.AddAutoColumns();
        else
            dataGrid.DeleteAutoColumns();
    }


    public static readonly DependencyProperty FrozenColumnCountProperty =
        DependencyProperty.Register(
            "FrozenColumnCount",
            typeof(int),
            typeof(DataGrid),
            new FrameworkPropertyMetadata(0, OnFrozenColumnCountPropertyChanged, OnCoerceFrozenColumnCount),
            ValidateFrozenColumnCount);

    public int FrozenColumnCount
    {
        get => (int)GetValue(FrozenColumnCountProperty);
        set => SetValue(FrozenColumnCountProperty, value);
    }

    private static object OnCoerceFrozenColumnCount(DependencyObject d, object baseValue)
    {
        var dataGrid = (DataGrid)d;
        var frozenColumnCount = (int)baseValue;

        if (frozenColumnCount > dataGrid.Columns.Count) return dataGrid.Columns.Count;

        return baseValue;
    }

    private static void OnFrozenColumnCountPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((DataGrid)d).NotifyPropertyChanged(d, e,
            DataGridNotificationTarget.ColumnCollection | DataGridNotificationTarget.ColumnHeadersPresenter |
            DataGridNotificationTarget.CellsPresenter);
    }

    private static bool ValidateFrozenColumnCount(object value)
    {
        var frozenCount = (int)value;
        return frozenCount >= 0;
    }

    private static readonly DependencyPropertyKey NonFrozenColumnsViewportHorizontalOffsetPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "NonFrozenColumnsViewportHorizontalOffset",
            typeof(double),
            typeof(DataGrid),
            new FrameworkPropertyMetadata(0.0));

    public static readonly DependencyProperty NonFrozenColumnsViewportHorizontalOffsetProperty =
        NonFrozenColumnsViewportHorizontalOffsetPropertyKey.DependencyProperty;

    public double NonFrozenColumnsViewportHorizontalOffset
    {
        get => (double)GetValue(NonFrozenColumnsViewportHorizontalOffsetProperty);

        internal set => SetValue(NonFrozenColumnsViewportHorizontalOffsetPropertyKey, value);
    }

    public override void OnApplyTemplate()
    {
        // If a new template has just been generated then
        // be sure to clear any stale ItemsHost references
        if (InternalItemsHost != null && !IsAncestorOf(InternalItemsHost)) InternalItemsHost = null;

        CleanUpInternalScrollControls();
        base.OnApplyTemplate();
    }


    public bool EnableRowVirtualization
    {
        get => (bool)GetValue(EnableRowVirtualizationProperty);
        set => SetValue(EnableRowVirtualizationProperty, value);
    }

    public static readonly DependencyProperty EnableRowVirtualizationProperty = DependencyProperty.Register(
        "EnableRowVirtualization",
        typeof(bool),
        typeof(DataGrid),
        new FrameworkPropertyMetadata(true, OnEnableRowVirtualizationChanged));

    private static void OnEnableRowVirtualizationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dataGrid = (DataGrid)d;
        dataGrid.CoerceValue(VirtualizingPanel.IsVirtualizingProperty);

        var itemsHost = dataGrid.InternalItemsHost;
        if (itemsHost != null)
        {
            itemsHost.InvalidateMeasure();
            itemsHost.InvalidateArrange();
        }
    }

    private static object OnCoerceIsVirtualizingProperty(DependencyObject d, object baseValue)
    {
        if (!DataGridHelper.IsDefaultValue(d, EnableRowVirtualizationProperty))
            return d.GetValue(EnableRowVirtualizationProperty);

        return baseValue;
    }

    public bool EnableColumnVirtualization
    {
        get => (bool)GetValue(EnableColumnVirtualizationProperty);
        set => SetValue(EnableColumnVirtualizationProperty, value);
    }

    public static readonly DependencyProperty EnableColumnVirtualizationProperty = DependencyProperty.Register(
        "EnableColumnVirtualization",
        typeof(bool),
        typeof(DataGrid),
        new FrameworkPropertyMetadata(false, OnEnableColumnVirtualizationChanged));

    private static void OnEnableColumnVirtualizationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((DataGrid)d).NotifyPropertyChanged(d, e,
            DataGridNotificationTarget.CellsPresenter | DataGridNotificationTarget.ColumnHeadersPresenter |
            DataGridNotificationTarget.ColumnCollection);
    }


    public static readonly DependencyProperty CanUserReorderColumnsProperty =
        DependencyProperty.Register("CanUserReorderColumns", typeof(bool), typeof(DataGrid),
            new FrameworkPropertyMetadata(true, OnNotifyColumnPropertyChanged));

    public bool CanUserReorderColumns
    {
        get => (bool)GetValue(CanUserReorderColumnsProperty);
        set => SetValue(CanUserReorderColumnsProperty, value);
    }

    public static readonly DependencyProperty DragIndicatorStyleProperty =
        DependencyProperty.Register("DragIndicatorStyle", typeof(Style), typeof(DataGrid),
            new FrameworkPropertyMetadata(null, OnNotifyColumnPropertyChanged));

    public Style DragIndicatorStyle
    {
        get => (Style)GetValue(DragIndicatorStyleProperty);
        set => SetValue(DragIndicatorStyleProperty, value);
    }

    public static readonly DependencyProperty DropLocationIndicatorStyleProperty =
        DependencyProperty.Register("DropLocationIndicatorStyle", typeof(Style), typeof(DataGrid),
            new FrameworkPropertyMetadata(null));

    public Style DropLocationIndicatorStyle
    {
        get => (Style)GetValue(DropLocationIndicatorStyleProperty);
        set => SetValue(DropLocationIndicatorStyleProperty, value);
    }

    public event EventHandler<DataGridColumnReorderingEventArgs> ColumnReordering;

    public event EventHandler<DragStartedEventArgs> ColumnHeaderDragStarted;

    public event EventHandler<DragDeltaEventArgs> ColumnHeaderDragDelta;

    public event EventHandler<DragCompletedEventArgs> ColumnHeaderDragCompleted;

    public event EventHandler<DataGridColumnEventArgs> ColumnReordered;

    protected internal virtual void OnColumnHeaderDragStarted(DragStartedEventArgs e)
    {
        if (ColumnHeaderDragStarted != null) ColumnHeaderDragStarted(this, e);
    }

    protected internal virtual void OnColumnReordering(DataGridColumnReorderingEventArgs e)
    {
        if (ColumnReordering != null) ColumnReordering(this, e);
    }

    protected internal virtual void OnColumnHeaderDragDelta(DragDeltaEventArgs e)
    {
        if (ColumnHeaderDragDelta != null) ColumnHeaderDragDelta(this, e);
    }

    protected internal virtual void OnColumnHeaderDragCompleted(DragCompletedEventArgs e)
    {
        if (ColumnHeaderDragCompleted != null) ColumnHeaderDragCompleted(this, e);
    }

    protected internal virtual void OnColumnReordered(DataGridColumnEventArgs e)
    {
        if (ColumnReordered != null) ColumnReordered(this, e);
    }


    public static readonly DependencyProperty ClipboardCopyModeProperty =
        DependencyProperty.Register("ClipboardCopyMode", typeof(DataGridClipboardCopyMode), typeof(DataGrid),
            new FrameworkPropertyMetadata(DataGridClipboardCopyMode.ExcludeHeader, OnClipboardCopyModeChanged));

    private static void OnClipboardCopyModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // The Copy command needs to have CanExecute run
        CommandManager.InvalidateRequerySuggested();
    }

    public DataGridClipboardCopyMode ClipboardCopyMode
    {
        get => (DataGridClipboardCopyMode)GetValue(ClipboardCopyModeProperty);
        set => SetValue(ClipboardCopyModeProperty, value);
    }

    private static void OnCanExecuteCopy(object target, CanExecuteRoutedEventArgs args)
    {
        ((DataGrid)target).OnCanExecuteCopy(args);
    }

    protected virtual void OnCanExecuteCopy(CanExecuteRoutedEventArgs args)
    {
        args.CanExecute = ClipboardCopyMode != DataGridClipboardCopyMode.None && SelectedCellsInternal.Count > 0;
        args.Handled = true;
    }

    private static void OnExecutedCopy(object target, ExecutedRoutedEventArgs args)
    {
        ((DataGrid)target).OnExecutedCopy(args);
    }

    protected virtual void OnExecutedCopy(ExecutedRoutedEventArgs args)
    {
        if (ClipboardCopyMode == DataGridClipboardCopyMode.None)
            throw new NotSupportedException(SR.ClipboardCopyMode_Disabled);

        args.Handled = true;

        // Supported default formats: Html, Text, UnicodeText and CSV
        Collection<string> formats = new(new[]
            { DataFormats.Html, DataFormats.Text, DataFormats.UnicodeText, DataFormats.CommaSeparatedValue });
        Dictionary<string, StringBuilder> dataGridStringBuilders = new(formats.Count);
        foreach (var format in formats) dataGridStringBuilders[format] = new StringBuilder();


        // Get the bounding box of the selected cells
        if (SelectedCellsInternal.GetSelectionRange(out var minColumnDisplayIndex, out var maxColumnDisplayIndex,
                out var minRowIndex, out var maxRowIndex))
        {
            // Add column headers if enabled
            if (ClipboardCopyMode == DataGridClipboardCopyMode.IncludeHeader)
            {
                DataGridRowClipboardEventArgs preparingRowClipboardContentEventArgs = new(null, minColumnDisplayIndex,
                    maxColumnDisplayIndex, true /*IsColumnHeadersRow*/);
                OnCopyingRowClipboardContent(preparingRowClipboardContentEventArgs);

                foreach (var format in formats)
                    dataGridStringBuilders[format]
                        .Append(preparingRowClipboardContentEventArgs.FormatClipboardCellValues(format));
            }

            // Add each selected row
            for (var i = minRowIndex; i <= maxRowIndex; i++)
            {
                var row = Items[i];

                // Row has a selecion
                if (SelectedCellsInternal.Intersects(i))
                {
                    DataGridRowClipboardEventArgs preparingRowClipboardContentEventArgs = new(row,
                        minColumnDisplayIndex, maxColumnDisplayIndex, false /*IsColumnHeadersRow*/, i);
                    OnCopyingRowClipboardContent(preparingRowClipboardContentEventArgs);

                    foreach (var format in formats)
                        dataGridStringBuilders[format]
                            .Append(preparingRowClipboardContentEventArgs.FormatClipboardCellValues(format));
                }
            }
        }

        DataGridClipboardHelper.GetClipboardContentForHtml(dataGridStringBuilders[DataFormats.Html]);

        DataObject dataObject = new();


        foreach (var format in formats)
            dataObject.SetData(format, dataGridStringBuilders[format].ToString(), false /*autoConvert*/);

        try
        {
            Clipboard.SetDataObject(dataObject, true);
        }
        catch (ExternalException)
        {
            // Clipboard failed to set the data object - fail silently.
        }
    }

    protected virtual void OnCopyingRowClipboardContent(DataGridRowClipboardEventArgs args)
    {
        if (args.IsColumnHeadersRow)
        {
            for (var i = args.StartColumnDisplayIndex; i <= args.EndColumnDisplayIndex; i++)
            {
                var column = ColumnFromDisplayIndex(i);
                if (!column.IsVisible) continue;

                args.ClipboardRowContent.Add(new DataGridClipboardCellContent(args.Item, column, column.Header));
            }
        }
        else
        {
            var rowIndex = args.RowIndexHint;
            if (rowIndex < 0) rowIndex = Items.IndexOf(args.Item);

            // If row has selection
            if (SelectedCellsInternal.Intersects(rowIndex))
                for (var i = args.StartColumnDisplayIndex; i <= args.EndColumnDisplayIndex; i++)
                {
                    var column = ColumnFromDisplayIndex(i);
                    if (!column.IsVisible) continue;

                    object cellValue = null;

                    // Get cell value only if the cell is selected - otherwise leave it null
                    if (SelectedCellsInternal.Contains(rowIndex, i))
                        cellValue = column.OnCopyingCellClipboardContent(args.Item);

                    args.ClipboardRowContent.Add(new DataGridClipboardCellContent(args.Item, column, cellValue));
                }
        }

        // Raise the event to give a chance to external listeners to modify row clipboard content (e.ClipboardRow)
        if (CopyingRowClipboardContent != null) CopyingRowClipboardContent(this, args);
    }

    public event EventHandler<DataGridRowClipboardEventArgs> CopyingRowClipboardContent;


    internal static readonly DependencyProperty CellsPanelActualWidthProperty =
        DependencyProperty.Register(
            "CellsPanelActualWidth",
            typeof(double),
            typeof(DataGrid),
            new FrameworkPropertyMetadata(0.0, CellsPanelActualWidthChanged));

    internal double CellsPanelActualWidth
    {
        get => (double)GetValue(CellsPanelActualWidthProperty);

        set => SetValue(CellsPanelActualWidthProperty, value);
    }

    private static void CellsPanelActualWidthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var oldValue = (double)e.OldValue;
        var newValue = (double)e.NewValue;
        if (!DoubleUtil.AreClose(oldValue, newValue))
            ((DataGrid)d).NotifyPropertyChanged(d, e, DataGridNotificationTarget.ColumnHeadersPresenter);
    }


    private static readonly DependencyPropertyKey CellsPanelHorizontalOffsetPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "CellsPanelHorizontalOffset",
            typeof(double),
            typeof(DataGrid),
            new FrameworkPropertyMetadata(0d, OnNotifyHorizontalOffsetPropertyChanged));

    public static readonly DependencyProperty CellsPanelHorizontalOffsetProperty =
        CellsPanelHorizontalOffsetPropertyKey.DependencyProperty;

    public double CellsPanelHorizontalOffset
    {
        get => (double)GetValue(CellsPanelHorizontalOffsetProperty);
        private set => SetValue(CellsPanelHorizontalOffsetPropertyKey, value);
    }

    private bool CellsPanelHorizontalOffsetComputationPending { get; set; }

    internal void QueueInvalidateCellsPanelHorizontalOffset()
    {
        if (!CellsPanelHorizontalOffsetComputationPending)
        {
            Dispatcher.BeginInvoke(new DispatcherOperationCallback(InvalidateCellsPanelHorizontalOffset),
                DispatcherPriority.Loaded, this);
            CellsPanelHorizontalOffsetComputationPending = true;
        }
    }

    private object InvalidateCellsPanelHorizontalOffset(object args)
    {
        if (!CellsPanelHorizontalOffsetComputationPending) return null;

        var cell = GetAnyCellOrColumnHeader();
        if (cell != null)
            CellsPanelHorizontalOffset = DataGridHelper.GetParentCellsPanelHorizontalOffset(cell);
        else if (!double.IsNaN(RowHeaderWidth))
            CellsPanelHorizontalOffset = RowHeaderWidth;
        else
            CellsPanelHorizontalOffset = 0d;

        CellsPanelHorizontalOffsetComputationPending = false;
        return null;
    }


    internal IProvideDataGridColumn GetAnyCellOrColumnHeader()
    {
        // Find the best try at a visible cell from a visible row.
        if (_rowTrackingRoot != null)
        {
            var rowTracker = _rowTrackingRoot;
            while (rowTracker != null)
            {
                if (rowTracker.Container.IsVisible)
                {
                    var cellsPresenter = rowTracker.Container.CellsPresenter;
                    if (cellsPresenter != null)
                    {
                        var cellTracker = cellsPresenter.CellTrackingRoot;
                        while (cellTracker != null)
                        {
                            if (cellTracker.Container.IsVisible) return cellTracker.Container;
                            cellTracker = cellTracker.Next;
                        }
                    }
                }

                rowTracker = rowTracker.Next;
            }
        }

        // If the row that we found earlier is not a good choice try a column header.
        // If no good column header is found the fall back will be the cell.
        if (ColumnHeadersPresenter != null)
        {
            var headerTracker = ColumnHeadersPresenter.HeaderTrackingRoot;
            while (headerTracker != null)
            {
                if (headerTracker.Container.IsVisible) return headerTracker.Container;
                headerTracker = headerTracker.Next;
            }
        }

        return null;
    }

    internal double GetViewportWidthForColumns()
    {
        if (InternalScrollHost == null) return 0.0;

        var totalAvailableWidth = InternalScrollHost.ViewportWidth;
        totalAvailableWidth -= CellsPanelHorizontalOffset;
        return totalAvailableWidth;
    }


    internal override void ChangeVisualState(bool useTransitions)
    {
        if (!IsEnabled)
            VisualStates.GoToState(this, useTransitions, VisualStates.StateDisabled, VisualStates.StateNormal);
        else
            VisualStates.GoToState(this, useTransitions, VisualStates.StateNormal);

        base.ChangeVisualState(useTransitions);
    }


    // Consider making this public.
    // Used as an alternate data item to CollectionView.NewItemPlaceholder so that
    // CellsPresenter's ItemContainerGenerator does not get confused.
    internal static object NewItemPlaceholder { get; } = new NamedObject("DataGrid.NewItemPlaceholder");


    private static IValueConverter
        _headersVisibilityConverter; // Used to convert DataGridHeadersVisibility to Visibility in styles

    private static IValueConverter
        _rowDetailsScrollingConverter; // Used to convert boolean (DataGrid.RowDetailsAreFrozen) into a SelectiveScrollingMode

    private ContainerTracking<DataGridRow> _rowTrackingRoot; // Root of a linked list of active row containers

    private DataGridCell
        _currentCellContainer; // Reference to the cell container corresponding to CurrentCell (use CurrentCellContainer property instead)

    private DataGridCell
        _pendingCurrentCellContainer; // Reference to the cell container that will become the current cell

    private List<ItemInfo> _pendingInfos; // Selected items whose index is not yet known
    private DataGridCellInfo? _selectionAnchor; // For doing extended selection
    private bool _isDraggingSelection; // Whether a drag select is being performed
    private bool _isRowDragging; // Whether a drag select is being done on rows
    private Panel _internalItemsHost; // Workaround for not having access to ItemsHost
    private ScrollViewer _internalScrollHost; // Scroll viewer of the datagrid

    private ScrollContentPresenter
        _internalScrollContentPresenter; // Scroll Content Presenter of DataGrid's ScrollViewer

    private DispatcherTimer _autoScrollTimer; // Timer to tick auto-scroll
    private bool _hasAutoScrolled; // Whether an auto-scroll has occurred since starting the tick

    private VirtualizedCellInfoCollection
        _pendingSelectedCells; // Cells that were selected that haven't gone through SelectedCellsChanged

    private VirtualizedCellInfoCollection
        _pendingUnselectedCells; // Cells that were unselected that haven't gone through SelectedCellsChanged

    private bool
        _measureNeverInvoked =
            true; // Flag used to track if measure was invoked atleast once. Particularly used for AutoGeneration.

    private Point _dragPoint; // Used to detect if a drag actually occurred

    private bool
        _ignoreSortDescriptionsChange; // Flag used to neglect the SortDescriptionCollection changes in the CollectionChanged listener.

    private bool _sortingStarted; // Flag used to track if Sorting ever started or not.

    private BindingGroup
        _defaultBindingGroup; // Cached copy of the BindingGroup created for row validation...so we dont stomp on user set ItemBindingGroup

    private ItemInfo _editingRowInfo; // Current editing row info
    private bool _hasCellValidationError; // An unsuccessful cell commit occurred
    private bool _hasRowValidationError; // An unsuccessful row commit occurred

    private IEnumerable
        _cachedItemsSource; // Reference to the ItemsSource instance, used to clear SortDescriptions on ItemsSource change

    private bool
        _viewportWidthChangeNotificationPending; // Flag to indicate if a viewport width change reuest is already queued.

    private double _originalViewportWidth; // Holds the original viewport width between multiple viewport width changes
    private double _finalViewportWidth; // Holds the final viewport width between multiple viewport width changes

    private readonly Dictionary<DataGridColumn, CellAutomationValueHolder> _editingCellAutomationValueHolders
        = new(); // Holds the content of edited cells. Required for raising Automation events.

    private DataGridCell _focusedCell; // Holds the cell which has logical focus.
    private bool _newItemMarginComputationPending; // Flag to indicate if row margin computation request is pending


    private const string ItemsPanelPartName = "PART_RowsPresenter";
}