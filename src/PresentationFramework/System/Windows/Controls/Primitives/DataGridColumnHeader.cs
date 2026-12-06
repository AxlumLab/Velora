// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Media;
using MS.Internal;

namespace System.Windows.Controls.Primitives;

[TemplatePart(Name = "PART_LeftHeaderGripper", Type = typeof(Thumb))]
[TemplatePart(Name = "PART_RightHeaderGripper", Type = typeof(Thumb))]
public class DataGridColumnHeader : ButtonBase, IProvideDataGridColumn
{
    private const string LeftHeaderGripperTemplateName = "PART_LeftHeaderGripper";
    private const string RightHeaderGripperTemplateName = "PART_RightHeaderGripper";

    public static readonly DependencyProperty SeparatorBrushProperty =
        DependencyProperty.Register("SeparatorBrush", typeof(Brush), typeof(DataGridColumnHeader),
            new FrameworkPropertyMetadata(null));

    public static readonly DependencyProperty SeparatorVisibilityProperty =
        DependencyProperty.Register("SeparatorVisibility", typeof(Visibility), typeof(DataGridColumnHeader),
            new FrameworkPropertyMetadata(Visibility.Visible));


    private static readonly DependencyPropertyKey DisplayIndexPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "DisplayIndex",
            typeof(int),
            typeof(DataGridColumnHeader),
            new FrameworkPropertyMetadata(-1, OnDisplayIndexChanged, OnCoerceDisplayIndex));

    public static readonly DependencyProperty DisplayIndexProperty = DisplayIndexPropertyKey.DependencyProperty;


    private static readonly DependencyPropertyKey CanUserSortPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "CanUserSort",
            typeof(bool),
            typeof(DataGridColumnHeader),
            new FrameworkPropertyMetadata(true, null, OnCoerceCanUserSort));

    public static readonly DependencyProperty CanUserSortProperty = CanUserSortPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey SortDirectionPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "SortDirection",
            typeof(ListSortDirection?),
            typeof(DataGridColumnHeader),
            new FrameworkPropertyMetadata(null, OnVisualStatePropertyChanged, OnCoerceSortDirection));

    public static readonly DependencyProperty SortDirectionProperty = SortDirectionPropertyKey.DependencyProperty;


    private static readonly DependencyPropertyKey IsFrozenPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "IsFrozen",
            typeof(bool),
            typeof(DataGridColumnHeader),
            new FrameworkPropertyMetadata(false, null, OnCoerceIsFrozen));

    public static readonly DependencyProperty IsFrozenProperty = IsFrozenPropertyKey.DependencyProperty;


    private Thumb _leftGripper, _rightGripper;
    private DataGridColumnHeadersPresenter _parentPresenter;

    static DataGridColumnHeader()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(DataGridColumnHeader),
            new FrameworkPropertyMetadata(typeof(DataGridColumnHeader)));

        ContentProperty.OverrideMetadata(typeof(DataGridColumnHeader),
            new FrameworkPropertyMetadata(OnNotifyPropertyChanged, OnCoerceContent));
        ContentTemplateProperty.OverrideMetadata(typeof(DataGridColumnHeader),
            new FrameworkPropertyMetadata(null, OnNotifyPropertyChanged, OnCoerceContentTemplate));
        ContentTemplateSelectorProperty.OverrideMetadata(typeof(DataGridColumnHeader),
            new FrameworkPropertyMetadata(null, OnNotifyPropertyChanged, OnCoerceContentTemplateSelector));
        ContentStringFormatProperty.OverrideMetadata(typeof(DataGridColumnHeader),
            new FrameworkPropertyMetadata(null, OnNotifyPropertyChanged, OnCoerceStringFormat));
        StyleProperty.OverrideMetadata(typeof(DataGridColumnHeader),
            new FrameworkPropertyMetadata(null, OnNotifyPropertyChanged, OnCoerceStyle));
        HeightProperty.OverrideMetadata(typeof(DataGridColumnHeader),
            new FrameworkPropertyMetadata(OnNotifyPropertyChanged, OnCoerceHeight));

        FocusableProperty.OverrideMetadata(typeof(DataGridColumnHeader), new FrameworkPropertyMetadata(false));
        ClipProperty.OverrideMetadata(typeof(DataGridColumnHeader), new FrameworkPropertyMetadata(null, OnCoerceClip));
        AutomationProperties.IsOffscreenBehaviorProperty.OverrideMetadata(typeof(DataGridColumnHeader),
            new FrameworkPropertyMetadata(IsOffscreenBehavior.FromClip));
    }

    public DataGridColumnHeader()
    {
        Tracker = new ContainerTracking<DataGridColumnHeader>(this);
    }


    public DataGridColumn Column { get; private set; }

    public Brush SeparatorBrush
    {
        get => (Brush)GetValue(SeparatorBrushProperty);
        set => SetValue(SeparatorBrushProperty, value);
    }

    public Visibility SeparatorVisibility
    {
        get => (Visibility)GetValue(SeparatorVisibilityProperty);
        set => SetValue(SeparatorVisibilityProperty, value);
    }

    internal ContainerTracking<DataGridColumnHeader> Tracker { get; }

    public int DisplayIndex => (int)GetValue(DisplayIndexProperty);

    private DataGridLength ColumnWidth => Column != null ? Column.Width : DataGridLength.Auto;

    private double ColumnActualWidth => Column != null ? Column.ActualWidth : ActualWidth;

    public bool CanUserSort => (bool)GetValue(CanUserSortProperty);

    public ListSortDirection? SortDirection => (ListSortDirection?)GetValue(SortDirectionProperty);

    public bool IsFrozen => (bool)GetValue(IsFrozenProperty);


    internal DataGridColumnHeadersPresenter ParentPresenter
    {
        get
        {
            _parentPresenter ??= ItemsControl.ItemsControlFromItemContainer(this) as DataGridColumnHeadersPresenter;

            return _parentPresenter;
        }
    }

    internal bool SuppressClickEvent { get; set; }

    public static ComponentResourceKey ColumnHeaderDropSeparatorStyleKey =>
        SystemResourceKey.DataGridColumnHeaderColumnHeaderDropSeparatorStyleKey;

    public static ComponentResourceKey ColumnFloatingHeaderStyleKey =>
        SystemResourceKey.DataGridColumnHeaderColumnFloatingHeaderStyleKey;

    private Panel ParentPanel => VisualParent as Panel;

    private DataGridColumnHeader PreviousVisibleHeader
    {
        get
        {
            // we need to be able to find the corner header too.
            var column = Column;
            if (column != null)
            {
                var dataGridOwner = column.DataGridOwner;
                if (dataGridOwner != null)
                    for (var index = DisplayIndex - 1; index >= 0; index--)
                        if (dataGridOwner.ColumnFromDisplayIndex(index).IsVisible)
                            return dataGridOwner.ColumnHeaderFromDisplayIndex(index);
            }

            return null;
        }
    }


    DataGridColumn IProvideDataGridColumn.Column => Column;


    internal void PrepareColumnHeader(object item, DataGridColumn column)
    {
        Debug.Assert(column != null, "This header must have been generated with for a particular column");
        Debug.Assert(column.Header == item, "The data item for a ColumnHeader is the Header property of a column");
        Column = column;
        TabIndex = column.DisplayIndex;

        DataGridHelper.TransferProperty(this, ContentProperty);
        DataGridHelper.TransferProperty(this, ContentTemplateProperty);
        DataGridHelper.TransferProperty(this, ContentTemplateSelectorProperty);
        DataGridHelper.TransferProperty(this, ContentStringFormatProperty);
        DataGridHelper.TransferProperty(this, StyleProperty);
        DataGridHelper.TransferProperty(this, HeightProperty);

        CoerceValue(CanUserSortProperty);
        CoerceValue(SortDirectionProperty);
        CoerceValue(IsFrozenProperty);
        CoerceValue(ClipProperty);
        CoerceValue(DisplayIndexProperty);
    }

    internal void ClearHeader()
    {
        Column = null;
    }

    private static object OnCoerceDisplayIndex(DependencyObject d, object baseValue)
    {
        var header = (DataGridColumnHeader)d;
        var column = header.Column;

        if (column != null) return column.DisplayIndex;

        return -1;
    }

    private static void OnDisplayIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var header = (DataGridColumnHeader)d;
        var column = header.Column;
        if (column != null)
        {
            var dataGrid = column.DataGridOwner;
            if (dataGrid != null)
            {
                header.SetLeftGripperVisibility();
                var nextColumnHeader = dataGrid.ColumnHeaderFromDisplayIndex(header.DisplayIndex + 1);
                nextColumnHeader?.SetLeftGripperVisibility(column.CanUserResize);
            }
        }
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        HookupGripperEvents();
    }

    private void HookupGripperEvents()
    {
        UnhookGripperEvents();

        _leftGripper = GetTemplateChild(LeftHeaderGripperTemplateName) as Thumb;
        _rightGripper = GetTemplateChild(RightHeaderGripperTemplateName) as Thumb;

        if (_leftGripper != null)
        {
            _leftGripper.DragStarted += OnColumnHeaderGripperDragStarted;
            _leftGripper.DragDelta += OnColumnHeaderResize;
            _leftGripper.DragCompleted += OnColumnHeaderGripperDragCompleted;
            _leftGripper.MouseDoubleClick += OnGripperDoubleClicked;
            SetLeftGripperVisibility();
        }

        if (_rightGripper != null)
        {
            _rightGripper.DragStarted += OnColumnHeaderGripperDragStarted;
            _rightGripper.DragDelta += OnColumnHeaderResize;
            _rightGripper.DragCompleted += OnColumnHeaderGripperDragCompleted;
            _rightGripper.MouseDoubleClick += OnGripperDoubleClicked;
            SetRightGripperVisibility();
        }
    }

    private void UnhookGripperEvents()
    {
        if (_leftGripper != null)
        {
            _leftGripper.DragStarted -= OnColumnHeaderGripperDragStarted;
            _leftGripper.DragDelta -= OnColumnHeaderResize;
            _leftGripper.DragCompleted -= OnColumnHeaderGripperDragCompleted;
            _leftGripper.MouseDoubleClick -= OnGripperDoubleClicked;
            _leftGripper = null;
        }

        if (_rightGripper != null)
        {
            _rightGripper.DragStarted -= OnColumnHeaderGripperDragStarted;
            _rightGripper.DragDelta -= OnColumnHeaderResize;
            _rightGripper.DragCompleted -= OnColumnHeaderGripperDragCompleted;
            _rightGripper.MouseDoubleClick -= OnGripperDoubleClicked;
            _rightGripper = null;
        }
    }

    private DataGridColumnHeader HeaderToResize(object gripper)
    {
        return gripper == _rightGripper ? this : PreviousVisibleHeader;
    }

    // Save the original widths before header resize
    private void OnColumnHeaderGripperDragStarted(object sender, DragStartedEventArgs e)
    {
        var header = HeaderToResize(sender);

        if (header != null)
        {
            if (header.Column != null)
            {
                var dataGrid = header.Column.DataGridOwner;
                dataGrid?.InternalColumns.OnColumnResizeStarted();
            }

            e.Handled = true;
        }
    }

    private void OnColumnHeaderResize(object sender, DragDeltaEventArgs e)
    {
        var header = HeaderToResize(sender);
        if (header != null)
        {
            RecomputeColumnWidthsOnColumnResize(header, e.HorizontalChange);
            e.Handled = true;
        }
    }

    private static void RecomputeColumnWidthsOnColumnResize(DataGridColumnHeader header, double horizontalChange)
    {
        Debug.Assert(header != null, "Header should not be null");

        var resizingColumn = header.Column;
        if (resizingColumn == null) return;

        var dataGrid = resizingColumn.DataGridOwner;
        if (dataGrid == null) return;

        dataGrid.InternalColumns.RecomputeColumnWidthsOnColumnResize(resizingColumn, horizontalChange, false);
    }

    private void OnColumnHeaderGripperDragCompleted(object sender, DragCompletedEventArgs e)
    {
        var header = HeaderToResize(sender);

        if (header != null)
        {
            if (header.Column != null)
            {
                var dataGrid = header.Column.DataGridOwner;
                dataGrid?.InternalColumns.OnColumnResizeCompleted(e.Canceled);
            }

            e.Handled = true;
        }
    }

    private void OnGripperDoubleClicked(object sender, MouseButtonEventArgs e)
    {
        var header = HeaderToResize(sender);

        if (header != null && header.Column != null)
        {
            // DataGridLength is a struct, so setting to Auto resets desired and display widths to 0.0.
            header.Column.Width = DataGridLength.Auto;
            e.Handled = true;
        }
    }


    private static void OnNotifyPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((DataGridColumnHeader)d).NotifyPropertyChanged(d, e);
    }

    internal void NotifyPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var column = d as DataGridColumn;
        if (column != null && column != Column)
            // This notification does not apply to this column header
            return;

        if (e.Property == DataGridColumn.WidthProperty)
        {
            DataGridHelper.OnColumnWidthChanged(this, e);
        }
        else if (e.Property == DataGridColumn.HeaderProperty || e.Property == ContentProperty)
        {
            DataGridHelper.TransferProperty(this, ContentProperty);
        }
        else if (e.Property == DataGridColumn.HeaderTemplateProperty || e.Property == ContentTemplateProperty)
        {
            DataGridHelper.TransferProperty(this, ContentTemplateProperty);
        }
        else if (e.Property == DataGridColumn.HeaderTemplateSelectorProperty ||
                 e.Property == ContentTemplateSelectorProperty)
        {
            DataGridHelper.TransferProperty(this, ContentTemplateSelectorProperty);
        }
        else if (e.Property == DataGridColumn.HeaderStringFormatProperty || e.Property == ContentStringFormatProperty)
        {
            DataGridHelper.TransferProperty(this, ContentStringFormatProperty);
        }
        else if (e.Property == DataGrid.ColumnHeaderStyleProperty || e.Property == DataGridColumn.HeaderStyleProperty ||
                 e.Property == StyleProperty)
        {
            DataGridHelper.TransferProperty(this, StyleProperty);
        }
        else if (e.Property == DataGrid.ColumnHeaderHeightProperty || e.Property == HeightProperty)
        {
            DataGridHelper.TransferProperty(this, HeightProperty);
        }
        else if (e.Property == DataGridColumn.DisplayIndexProperty)
        {
            CoerceValue(DisplayIndexProperty);
            TabIndex = column.DisplayIndex;
        }
        else if (e.Property == DataGrid.CanUserResizeColumnsProperty)
        {
            OnCanUserResizeColumnsChanged();
        }
        else if (e.Property == DataGridColumn.CanUserSortProperty)
        {
            CoerceValue(CanUserSortProperty);
        }
        else if (e.Property == DataGridColumn.SortDirectionProperty)
        {
            CoerceValue(SortDirectionProperty);
        }
        else if (e.Property == DataGridColumn.IsFrozenProperty)
        {
            CoerceValue(IsFrozenProperty);
        }
        else if (e.Property == DataGridColumn.CanUserResizeProperty)
        {
            OnCanUserResizeChanged();
        }
        else if (e.Property == DataGridColumn.VisibilityProperty)
        {
            OnColumnVisibilityChanged(e);
        }
    }

    private void OnCanUserResizeColumnsChanged()
    {
        Debug.Assert(Column != null, "column can't be null if we got a notification for this property change");
        if (Column.DataGridOwner != null)
        {
            SetLeftGripperVisibility();
            SetRightGripperVisibility();
        }
    }

    private void OnCanUserResizeChanged()
    {
        Debug.Assert(Column != null, "column can't be null if we got a notification for this property change");
        var dataGrid = Column.DataGridOwner;
        if (dataGrid != null)
        {
            SetNextHeaderLeftGripperVisibility(Column.CanUserResize);
            SetRightGripperVisibility();
        }
    }

    private void SetLeftGripperVisibility()
    {
        if (_leftGripper == null || Column == null) return;

        var dataGridOwner = Column.DataGridOwner;
        var canPrevColumnResize = false;
        for (var index = DisplayIndex - 1; index >= 0; index--)
        {
            var column = dataGridOwner.ColumnFromDisplayIndex(index);
            if (column.IsVisible)
            {
                canPrevColumnResize = column.CanUserResize;
                break;
            }
        }

        SetLeftGripperVisibility(canPrevColumnResize);
    }

    private void SetLeftGripperVisibility(bool canPreviousColumnResize)
    {
        if (_leftGripper == null || Column == null) return;

        var dataGrid = Column.DataGridOwner;
        if (dataGrid != null && dataGrid.CanUserResizeColumns && canPreviousColumnResize)
            _leftGripper.Visibility = Visibility.Visible;
        else
            _leftGripper.Visibility = Visibility.Collapsed;
    }

    private void SetRightGripperVisibility()
    {
        if (_rightGripper == null || Column == null) return;

        var dataGrid = Column.DataGridOwner;
        if (dataGrid != null && dataGrid.CanUserResizeColumns && Column.CanUserResize)
            _rightGripper.Visibility = Visibility.Visible;
        else
            _rightGripper.Visibility = Visibility.Collapsed;
    }

    private void SetNextHeaderLeftGripperVisibility(bool canUserResize)
    {
        var dataGrid = Column.DataGridOwner;
        var columnCount = dataGrid.Columns.Count;
        for (var index = DisplayIndex + 1; index < columnCount; index++)
            if (dataGrid.ColumnFromDisplayIndex(index).IsVisible)
            {
                var nextHeader = dataGrid.ColumnHeaderFromDisplayIndex(index);
                nextHeader?.SetLeftGripperVisibility(canUserResize);
                break;
            }
    }

    private void OnColumnVisibilityChanged(DependencyPropertyChangedEventArgs e)
    {
        Debug.Assert(Column != null, "column can't be null if we got a notification for this property change");
        var dataGrid = Column.DataGridOwner;
        if (dataGrid != null)
        {
            var oldIsVisible = (Visibility)e.OldValue == Visibility.Visible;
            var newIsVisible = (Visibility)e.NewValue == Visibility.Visible;

            if (oldIsVisible != newIsVisible)
            {
                if (newIsVisible)
                {
                    SetLeftGripperVisibility();
                    SetRightGripperVisibility();
                    SetNextHeaderLeftGripperVisibility(Column.CanUserResize);
                }
                else
                {
                    var canPrevColumnResize = false;
                    for (var index = DisplayIndex - 1; index >= 0; index--)
                    {
                        var column = dataGrid.ColumnFromDisplayIndex(index);
                        if (column.IsVisible)
                        {
                            canPrevColumnResize = column.CanUserResize;
                            break;
                        }
                    }

                    SetNextHeaderLeftGripperVisibility(canPrevColumnResize);
                }
            }
        }
    }


    private static object OnCoerceContent(DependencyObject d, object baseValue)
    {
        var header = d as DataGridColumnHeader;

        var content = DataGridHelper.GetCoercedTransferPropertyValue(
            header,
            baseValue,
            ContentProperty,
            header.Column,
            DataGridColumn.HeaderProperty);

        // if content is a WPF element with a logical parent, disconnect it now
        // so that it can be connected to the DGColumnHeader.   This happens during
        // a theme change
        FrameworkObject fo = new(content as DependencyObject);
        if (fo.Parent != null && fo.Parent != header) fo.ChangeLogicalParent(null);

        return content;
    }

    private static object OnCoerceContentTemplate(DependencyObject d, object baseValue)
    {
        var columnHeader = d as DataGridColumnHeader;
        return DataGridHelper.GetCoercedTransferPropertyValue(
            columnHeader,
            baseValue,
            ContentTemplateProperty,
            columnHeader.Column,
            DataGridColumn.HeaderTemplateProperty);
    }

    private static object OnCoerceContentTemplateSelector(DependencyObject d, object baseValue)
    {
        var columnHeader = d as DataGridColumnHeader;
        return DataGridHelper.GetCoercedTransferPropertyValue(
            columnHeader,
            baseValue,
            ContentTemplateSelectorProperty,
            columnHeader.Column,
            DataGridColumn.HeaderTemplateSelectorProperty);
    }

    private static object OnCoerceStringFormat(DependencyObject d, object baseValue)
    {
        var columnHeader = d as DataGridColumnHeader;
        return DataGridHelper.GetCoercedTransferPropertyValue(
            columnHeader,
            baseValue,
            ContentStringFormatProperty,
            columnHeader.Column,
            DataGridColumn.HeaderStringFormatProperty);
    }

    private static object OnCoerceStyle(DependencyObject d, object baseValue)
    {
        var columnHeader = (DataGridColumnHeader)d;
        var column = columnHeader.Column;
        DataGrid dataGrid = null;

        // Propagate style changes to any filler column headers.
        if (column == null)
        {
            if (columnHeader.TemplatedParent is DataGridColumnHeadersPresenter presenter)
                dataGrid = presenter.ParentDataGrid;
        }
        else
        {
            dataGrid = column.DataGridOwner;
        }

        return DataGridHelper.GetCoercedTransferPropertyValue(
            columnHeader,
            baseValue,
            StyleProperty,
            column,
            DataGridColumn.HeaderStyleProperty,
            dataGrid,
            DataGrid.ColumnHeaderStyleProperty);
    }

    protected override void OnClick()
    {
        if (!SuppressClickEvent)
        {
            if (AutomationPeer.ListenerExists(AutomationEvents.InvokePatternOnInvoked))
            {
                var peer = UIElementAutomationPeer.CreatePeerForElement(this);
                peer?.RaiseAutomationEvent(AutomationEvents.InvokePatternOnInvoked);
            }

            base.OnClick();

            if (Column != null &&
                Column.DataGridOwner != null)
                Column.DataGridOwner.PerformSort(Column);
        }
    }

    private static object OnCoerceHeight(DependencyObject d, object baseValue)
    {
        var columnHeader = (DataGridColumnHeader)d;
        var column = columnHeader.Column;
        DataGrid dataGrid = null;

        // Propagate style changes to any filler column headers.
        if (column == null)
        {
            if (columnHeader.TemplatedParent is DataGridColumnHeadersPresenter presenter)
                dataGrid = presenter.ParentDataGrid;
        }
        else
        {
            dataGrid = column.DataGridOwner;
        }

        return DataGridHelper.GetCoercedTransferPropertyValue(
            columnHeader,
            baseValue,
            HeightProperty,
            dataGrid,
            DataGrid.ColumnHeaderHeightProperty);
    }

    private static object OnCoerceCanUserSort(DependencyObject d, object baseValue)
    {
        var header = (DataGridColumnHeader)d;
        var column = header.Column;

        if (column != null) return column.CanUserSort;

        return baseValue;
    }

    private static object OnCoerceSortDirection(DependencyObject d, object baseValue)
    {
        var header = (DataGridColumnHeader)d;
        var column = header.Column;

        if (column != null) return column.SortDirection;

        return baseValue;
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new DataGridColumnHeaderAutomationPeer(this);
    }

    // Called from DataGridColumnHeaderAutomationPeer
    internal void Invoke()
    {
        OnClick();
    }

    private static object OnCoerceIsFrozen(DependencyObject d, object baseValue)
    {
        var header = (DataGridColumnHeader)d;
        var column = header.Column;

        if (column != null) return column.IsFrozen;

        return baseValue;
    }

    private static object OnCoerceClip(DependencyObject d, object baseValue)
    {
        var header = (DataGridColumnHeader)d;
        var geometry = baseValue as Geometry;
        var frozenGeometry = DataGridHelper.GetFrozenClipForCell(header);
        if (frozenGeometry != null)
        {
            if (geometry == null) return frozenGeometry;

            geometry = new CombinedGeometry(GeometryCombineMode.Intersect, geometry, frozenGeometry);
        }

        return geometry;
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);

        var parentPresenter = ParentPresenter;
        if (parentPresenter != null)
        {
            // If clickmode is hover then during the mouse move the hover events will be sent
            // all the headers in the path. To avoid that we are using a capture
            if (ClickMode == ClickMode.Hover && e.ButtonState == MouseButtonState.Pressed) CaptureMouse();

            parentPresenter.OnHeaderMouseLeftButtonDown(e);
            e.Handled = true;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        var parentPresenter = ParentPresenter;
        if (parentPresenter != null)
        {
            parentPresenter.OnHeaderMouseMove(e);
            e.Handled = true;
        }
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);

        var parentPresenter = ParentPresenter;
        if (parentPresenter != null)
        {
            if (ClickMode == ClickMode.Hover && IsMouseCaptured) ReleaseMouseCapture();

            parentPresenter.OnHeaderMouseLeftButtonUp(e);
            e.Handled = true;
        }
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);

        var parentPresenter = ParentPresenter;
        if (parentPresenter != null)
        {
            parentPresenter.OnHeaderLostMouseCapture(e);
            e.Handled = true;
        }
    }


    internal override void ChangeVisualState(bool useTransitions)
    {
        // Common States
        if (IsPressed)
            VisualStates.GoToState(this, useTransitions, VisualStates.StatePressed, VisualStates.StateMouseOver,
                VisualStates.StateNormal);
        else if (IsMouseOver)
            VisualStates.GoToState(this, useTransitions, VisualStates.StateMouseOver, VisualStates.StateNormal);
        else
            VisualStateManager.GoToState(this, VisualStates.StateNormal, useTransitions);

        // Sort States
        var sortDirection = SortDirection;
        if (sortDirection != null)
        {
            if (sortDirection == ListSortDirection.Ascending)
                VisualStates.GoToState(this, useTransitions, VisualStates.StateSortAscending,
                    VisualStates.StateUnsorted);
            if (sortDirection == ListSortDirection.Descending)
                VisualStates.GoToState(this, useTransitions, VisualStates.StateSortDescending,
                    VisualStates.StateUnsorted);
        }
        else
        {
            VisualStateManager.GoToState(this, VisualStates.StateUnsorted, useTransitions);
        }

        // Don't call base.ChangeVisualState because we dont want to pick up the button's state changes.
        // This is because SL didn't declare several of the states that Button defines, and we need to be
        // compatible with them.
        ChangeValidationVisualState(useTransitions);
    }
}