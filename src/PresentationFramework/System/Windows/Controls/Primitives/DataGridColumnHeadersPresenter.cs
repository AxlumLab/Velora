// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Media;
using MS.Internal;

namespace System.Windows.Controls.Primitives;

[TemplatePart(Name = "PART_FillerColumnHeader", Type = typeof(DataGridColumnHeader))]
public class DataGridColumnHeadersPresenter : ItemsControl
{
    private const string ElementFillerColumnHeader = "PART_FillerColumnHeader";
    private Point _columnHeaderDragCurrentPosition;
    private Control _columnHeaderDragIndicator;
    private Point _columnHeaderDragStartPosition;
    private Point _columnHeaderDragStartRelativePosition;
    private Control _columnHeaderDropLocationIndicator;
    private DataGridColumnHeader _draggingSrcColumnHeader;


    private ContainerTracking<DataGridColumnHeader> _headerTrackingRoot;

    private bool _isColumnHeaderDragging;

    private DataGrid _parentDataGrid;

    private bool _prepareColumnHeaderDragging;


    static DataGridColumnHeadersPresenter()
    {
        var ownerType = typeof(DataGridColumnHeadersPresenter);

        DefaultStyleKeyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(ownerType));
        FocusableProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(false));

        FrameworkElementFactory factory = new(typeof(DataGridCellsPanel));
        ItemsPanelProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(new ItemsPanelTemplate(factory)));

        VirtualizingPanel.IsVirtualizingProperty.OverrideMetadata(
            ownerType,
            new FrameworkPropertyMetadata(false, OnIsVirtualizingPropertyChanged, OnCoerceIsVirtualizingProperty));

        VirtualizingPanel.VirtualizationModeProperty.OverrideMetadata(
            ownerType,
            new FrameworkPropertyMetadata(VirtualizationMode.Recycling));
    }

    internal Panel InternalItemsHost { get; set; }


    protected override int VisualChildrenCount
    {
        get
        {
            var visualChildrenCount = base.VisualChildrenCount;
            if (_columnHeaderDragIndicator != null) visualChildrenCount++;

            if (_columnHeaderDropLocationIndicator != null) visualChildrenCount++;

            return visualChildrenCount;
        }
    }


    private DataGridColumnHeaderCollection HeaderCollection => ItemsSource as DataGridColumnHeaderCollection;

    internal DataGrid ParentDataGrid
    {
        get
        {
            _parentDataGrid ??= DataGridHelper.FindParent<DataGrid>(this);

            return _parentDataGrid;
        }
    }

    internal ContainerTracking<DataGridColumnHeader> HeaderTrackingRoot => _headerTrackingRoot;


    public override void OnApplyTemplate()
    {
        // If a new template has just been generated then 
        // be sure to clear any stale ItemsHost references
        if (InternalItemsHost != null && !IsAncestorOf(InternalItemsHost)) InternalItemsHost = null;

        base.OnApplyTemplate();

        // Find the columns collection and set the ItemsSource.
        var grid = ParentDataGrid;

        if (grid != null)
        {
            ItemsSource = new DataGridColumnHeaderCollection(grid.Columns);
            grid.ColumnHeadersPresenter = this;
            DataGridHelper.TransferProperty(this, VirtualizingPanel.IsVirtualizingProperty);

            if (GetTemplateChild(ElementFillerColumnHeader) is DataGridColumnHeader fillerColumnHeader)
            {
                DataGridHelper.TransferProperty(fillerColumnHeader, StyleProperty);
                DataGridHelper.TransferProperty(fillerColumnHeader, HeightProperty);
            }
        }
        else
        {
            ItemsSource = null;
        }
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new DataGridColumnHeadersPresenterAutomationPeer(this);
    }


    protected override Size MeasureOverride(Size availableSize)
    {
        Size desiredSize;
        var childConstraint = availableSize;
        childConstraint.Width = double.PositiveInfinity;

        desiredSize = base.MeasureOverride(childConstraint);

        Size indicatorSize;
        if (_columnHeaderDragIndicator != null && _isColumnHeaderDragging)
        {
            _columnHeaderDragIndicator.Measure(childConstraint);
            indicatorSize = _columnHeaderDragIndicator.DesiredSize;
            desiredSize.Width = Math.Max(desiredSize.Width, indicatorSize.Width);
            desiredSize.Height = Math.Max(desiredSize.Height, indicatorSize.Height);
        }

        if (_columnHeaderDropLocationIndicator != null && _isColumnHeaderDragging)
        {
            _columnHeaderDropLocationIndicator.Measure(availableSize);
            indicatorSize = _columnHeaderDropLocationIndicator.DesiredSize;
            desiredSize.Width = Math.Max(desiredSize.Width, indicatorSize.Width);
            desiredSize.Height = Math.Max(desiredSize.Height, indicatorSize.Height);
        }

        desiredSize.Width = Math.Min(availableSize.Width, desiredSize.Width);

        return desiredSize;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var child = VisualTreeHelper.GetChildrenCount(this) > 0
            ? VisualTreeHelper.GetChild(this, 0) as UIElement
            : null;

        if (child != null)
        {
            Rect childRect = new(finalSize);
            var dataGrid = ParentDataGrid;
            if (dataGrid != null)
            {
                childRect.X = -dataGrid.HorizontalScrollOffset;
                childRect.Width = Math.Max(finalSize.Width, dataGrid.CellsPanelActualWidth);
            }

            child.Arrange(childRect);
        }

        if (_columnHeaderDragIndicator != null && _isColumnHeaderDragging)
            _columnHeaderDragIndicator.Arrange(new Rect(
                new Point(_columnHeaderDragCurrentPosition.X - _columnHeaderDragStartRelativePosition.X, 0),
                new Size(_columnHeaderDragIndicator.Width, _columnHeaderDragIndicator.Height)));

        if (_columnHeaderDropLocationIndicator != null && _isColumnHeaderDragging)
        {
            var point = FindColumnHeaderPositionByCurrentPosition(_columnHeaderDragCurrentPosition, true);
            var dropIndicatorWidth = _columnHeaderDropLocationIndicator.Width;
            point.X -= dropIndicatorWidth * 0.5;
            _columnHeaderDropLocationIndicator.Arrange(new Rect(point,
                new Size(dropIndicatorWidth, _columnHeaderDropLocationIndicator.Height)));
        }

        return finalSize;
    }

    protected override Geometry GetLayoutClip(Size layoutSlotSize)
    {
        RectangleGeometry clip = new(new Rect(RenderSize));
        clip.Freeze();
        return clip;
    }


    protected override DependencyObject GetContainerForItemOverride()
    {
        return new DataGridColumnHeader();
    }

    protected override bool IsItemItsOwnContainerOverride(object item)
    {
        return item is DataGridColumnHeader;
    }

    internal bool IsItemItsOwnContainerInternal(object item)
    {
        return IsItemItsOwnContainerOverride(item);
    }

    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        if (element is DataGridColumnHeader header)
        {
            var column = ColumnFromContainer(header);
            Debug.Assert(column != null, "We shouldn't have generated this column header if we don't have a column.");

            if (header.Column == null)
            {
                // A null column means this is a fresh container.  PrepareContainer will also be called simply if the column's
                // Header property has changed and this container needs to be given a new item.  In that case it'll already be tracked.
                header.Tracker.Debug_AssertNotInList(_headerTrackingRoot);
                header.Tracker.StartTracking(ref _headerTrackingRoot);
            }

            header.Tracker.Debug_AssertIsInList(_headerTrackingRoot);

            header.PrepareColumnHeader(item, column);
        }
    }

    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        base.ClearContainerForItemOverride(element, item);

        if (element is DataGridColumnHeader header)
        {
            header.Tracker.StopTracking(ref _headerTrackingRoot);
            header.ClearHeader();
        }
    }

    private DataGridColumn ColumnFromContainer(DataGridColumnHeader container)
    {
        Debug.Assert(HeaderCollection != null,
            "This is a helper method for preparing and clearing a container; if it's called we must have a valid ItemSource");

        var index = ItemContainerGenerator.IndexFromContainer(container);
        return HeaderCollection.ColumnFromIndex(index);
    }


    internal void NotifyPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e,
        DataGridNotificationTarget target)
    {
        NotifyPropertyChanged(d, string.Empty, e, target);
    }

    internal void NotifyPropertyChanged(DependencyObject d, string propertyName, DependencyPropertyChangedEventArgs e,
        DataGridNotificationTarget target)
    {
        var column = d as DataGridColumn;
        if (DataGridHelper.ShouldNotifyColumnHeadersPresenter(target))
        {
            if (e.Property == DataGridColumn.WidthProperty ||
                e.Property == DataGridColumn.DisplayIndexProperty)
            {
                if (column.IsVisible) InvalidateDataGridCellsPanelMeasureAndArrange();
            }
            else if (e.Property == DataGrid.FrozenColumnCountProperty ||
                     e.Property == DataGridColumn.VisibilityProperty ||
                     e.Property == DataGrid.CellsPanelHorizontalOffsetProperty ||
                     string.Equals(propertyName, "ViewportWidth", StringComparison.Ordinal) ||
                     string.Equals(propertyName, "DelayedColumnWidthComputation", StringComparison.Ordinal))
            {
                InvalidateDataGridCellsPanelMeasureAndArrange();
            }
            else if (e.Property == DataGrid.HorizontalScrollOffsetProperty)
            {
                InvalidateArrange();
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
            else if (e.Property == DataGrid.CellsPanelActualWidthProperty)
            {
                InvalidateArrange();
            }
            else if (e.Property == DataGrid.EnableColumnVirtualizationProperty)
            {
                DataGridHelper.TransferProperty(this, VirtualizingPanel.IsVirtualizingProperty);
            }
        }

        if (DataGridHelper.ShouldNotifyColumnHeaders(target))
        {
            if (e.Property == DataGridColumn.HeaderProperty)
            {
                HeaderCollection?.NotifyHeaderPropertyChanged(column, e);
            }
            else
            {
                // Notify the DataGridColumnHeader objects about property changes
                var tracker = _headerTrackingRoot;

                while (tracker != null)
                {
                    tracker.Container.NotifyPropertyChanged(d, e);
                    tracker = tracker.Next;
                }

                // Handle Style & Height change notification for PART_FillerColumnHeader.
                if (d is DataGrid &&
                    (e.Property == DataGrid.ColumnHeaderStyleProperty ||
                     e.Property == DataGrid.ColumnHeaderHeightProperty))
                {
                    var fillerColumnHeader = GetTemplateChild(ElementFillerColumnHeader) as DataGridColumnHeader;
                    fillerColumnHeader?.NotifyPropertyChanged(d, e);
                }
            }
        }
    }


    private static void OnIsVirtualizingPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var headersPresenter = (DataGridColumnHeadersPresenter)d;
        DataGridHelper.TransferProperty(headersPresenter, VirtualizingPanel.IsVirtualizingProperty);
        if (e.OldValue != headersPresenter.GetValue(VirtualizingPanel.IsVirtualizingProperty))
            headersPresenter.InvalidateDataGridCellsPanelMeasureAndArrange();
    }

    private static object OnCoerceIsVirtualizingProperty(DependencyObject d, object baseValue)
    {
        var headersPresenter = d as DataGridColumnHeadersPresenter;
        return DataGridHelper.GetCoercedTransferPropertyValue(
            headersPresenter,
            baseValue,
            VirtualizingPanel.IsVirtualizingProperty,
            headersPresenter.ParentDataGrid,
            DataGrid.EnableColumnVirtualizationProperty);
    }

    private void InvalidateDataGridCellsPanelMeasureAndArrange()
    {
        if (InternalItemsHost != null)
        {
            InternalItemsHost.InvalidateMeasure();
            InternalItemsHost.InvalidateArrange();
        }
    }

    private void InvalidateDataGridCellsPanelMeasureAndArrange(bool withColumnVirtualization)
    {
        // Invalidates measure and arrange if the flag and the virtualization
        // are either both true or both false.
        if (withColumnVirtualization == VirtualizingPanel.GetIsVirtualizing(this))
            InvalidateDataGridCellsPanelMeasureAndArrange();
    }

    protected override Visual GetVisualChild(int index)
    {
        var visualChildrenCount = base.VisualChildrenCount;
        if (index == visualChildrenCount)
        {
            if (_columnHeaderDragIndicator != null) return _columnHeaderDragIndicator;

            if (_columnHeaderDropLocationIndicator != null) return _columnHeaderDropLocationIndicator;
        }

        if (index == visualChildrenCount + 1)
            if (_columnHeaderDragIndicator != null && _columnHeaderDropLocationIndicator != null)
                return _columnHeaderDropLocationIndicator;

        return base.GetVisualChild(index);
    }

    internal void OnHeaderMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (ParentDataGrid == null) return;

        if (_columnHeaderDragIndicator != null)
        {
            RemoveVisualChild(_columnHeaderDragIndicator);
            _columnHeaderDragIndicator = null;
        }

        if (_columnHeaderDropLocationIndicator != null)
        {
            RemoveVisualChild(_columnHeaderDropLocationIndicator);
            _columnHeaderDropLocationIndicator = null;
        }

        var mousePosition = e.GetPosition(this);
        var header = FindColumnHeaderByPosition(mousePosition);

        if (header != null)
        {
            var column = header.Column;

            if (ParentDataGrid.CanUserReorderColumns && column.CanUserReorder)
                PrepareColumnHeaderDrag(header, e.GetPosition(this), e.GetPosition(header));
        }
        else
        {
            _isColumnHeaderDragging = false;
            _prepareColumnHeaderDragging = false;
            _draggingSrcColumnHeader = null;
            InvalidateArrange();
        }
    }

    internal void OnHeaderMouseMove(MouseEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
            if (_prepareColumnHeaderDragging)
            {
                _columnHeaderDragCurrentPosition = e.GetPosition(this);

                if (!_isColumnHeaderDragging)
                {
                    if (CheckStartColumnHeaderDrag(_columnHeaderDragCurrentPosition, _columnHeaderDragStartPosition))
                        StartColumnHeaderDrag();
                }
                else
                {
                    var shouldDisplayDragIndicator = IsMousePositionValidForColumnDrag(2.0);
                    var dragIndicatorVisibility =
                        shouldDisplayDragIndicator ? Visibility.Visible : Visibility.Collapsed;

                    _columnHeaderDragIndicator?.Visibility = dragIndicatorVisibility;

                    _columnHeaderDropLocationIndicator?.Visibility = dragIndicatorVisibility;

                    InvalidateArrange();

                    DragDeltaEventArgs dragDeltaEventArgs = new(
                        _columnHeaderDragCurrentPosition.X - _columnHeaderDragStartPosition.X,
                        _columnHeaderDragCurrentPosition.Y - _columnHeaderDragStartPosition.Y);

                    _columnHeaderDragStartPosition = _columnHeaderDragCurrentPosition;
                    ParentDataGrid.OnColumnHeaderDragDelta(dragDeltaEventArgs);
                }
            }
    }

    internal void OnHeaderMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if (_isColumnHeaderDragging)
        {
            _columnHeaderDragCurrentPosition = e.GetPosition(this);
            FinishColumnHeaderDrag(false);
        }
        else
        {
            ClearColumnHeaderDragInfo();
        }
    }

    internal void OnHeaderLostMouseCapture(MouseEventArgs e)
    {
        if (_isColumnHeaderDragging &&
            Mouse.LeftButton == MouseButtonState.Pressed)
            FinishColumnHeaderDrag(true);
    }

    private void ClearColumnHeaderDragInfo()
    {
        _isColumnHeaderDragging = false;
        _prepareColumnHeaderDragging = false;
        _draggingSrcColumnHeader = null;
        if (_columnHeaderDragIndicator != null)
        {
            RemoveVisualChild(_columnHeaderDragIndicator);
            _columnHeaderDragIndicator = null;
        }

        if (_columnHeaderDropLocationIndicator != null)
        {
            RemoveVisualChild(_columnHeaderDropLocationIndicator);
            _columnHeaderDropLocationIndicator = null;
        }
    }

    private void PrepareColumnHeaderDrag(DataGridColumnHeader header, Point pos, Point relativePos)
    {
        _prepareColumnHeaderDragging = true;
        _isColumnHeaderDragging = false;
        _draggingSrcColumnHeader = header;
        _columnHeaderDragStartPosition = pos;
        _columnHeaderDragStartRelativePosition = relativePos;
    }

    private static bool CheckStartColumnHeaderDrag(Point currentPos, Point originalPos)
    {
        return DoubleUtil.GreaterThan(Math.Abs(currentPos.X - originalPos.X),
            SystemParameters.MinimumHorizontalDragDistance);
    }

    private bool IsMousePositionValidForColumnDrag(double dragFactor)
    {
        var nearestDisplayIndex = -1;
        return IsMousePositionValidForColumnDrag(dragFactor, out nearestDisplayIndex);
    }

    private bool IsMousePositionValidForColumnDrag(double dragFactor, out int nearestDisplayIndex)
    {
        nearestDisplayIndex = -1;
        var isDraggingColumnFrozen = false;
        if (_draggingSrcColumnHeader.Column != null) isDraggingColumnFrozen = _draggingSrcColumnHeader.Column.IsFrozen;

        var frozenCount = 0;
        if (ParentDataGrid != null) frozenCount = ParentDataGrid.FrozenColumnCount;

        nearestDisplayIndex = FindDisplayIndexByPosition(_columnHeaderDragCurrentPosition, true);
        if (isDraggingColumnFrozen && nearestDisplayIndex >= frozenCount) return false;

        if (!isDraggingColumnFrozen && nearestDisplayIndex < frozenCount) return false;

        var height = 0.0;

        if (_columnHeaderDragIndicator == null)
            height = _draggingSrcColumnHeader.RenderSize.Height;
        else
            height = Math.Max(_draggingSrcColumnHeader.RenderSize.Height, _columnHeaderDragIndicator.Height);

        return DoubleUtil.LessThanOrClose(-height * dragFactor, _columnHeaderDragCurrentPosition.Y) &&
               DoubleUtil.LessThanOrClose(_columnHeaderDragCurrentPosition.Y, height * (dragFactor + 1));
    }

    private void StartColumnHeaderDrag()
    {
        Debug.Assert(ParentDataGrid != null, "ParentDataGrid is null");

        _columnHeaderDragStartPosition = _columnHeaderDragCurrentPosition;
        DragStartedEventArgs dragStartedEventArgs =
            new(_columnHeaderDragStartPosition.X, _columnHeaderDragStartPosition.Y);
        ParentDataGrid.OnColumnHeaderDragStarted(dragStartedEventArgs);

        DataGridColumnReorderingEventArgs reorderingEventArgs = new(_draggingSrcColumnHeader.Column);

        _columnHeaderDragIndicator = CreateColumnHeaderDragIndicator();
        _columnHeaderDropLocationIndicator = CreateColumnHeaderDropIndicator();

        reorderingEventArgs.DragIndicator = _columnHeaderDragIndicator;
        reorderingEventArgs.DropLocationIndicator = _columnHeaderDropLocationIndicator;
        ParentDataGrid.OnColumnReordering(reorderingEventArgs);

        if (!reorderingEventArgs.Cancel)
        {
            _isColumnHeaderDragging = true;
            _columnHeaderDragIndicator = reorderingEventArgs.DragIndicator;
            _columnHeaderDropLocationIndicator = reorderingEventArgs.DropLocationIndicator;

            if (_columnHeaderDragIndicator != null)
            {
                SetDefaultsOnDragIndicator();
                AddVisualChild(_columnHeaderDragIndicator);
            }

            if (_columnHeaderDropLocationIndicator != null)
            {
                SetDefaultsOnDropIndicator();
                AddVisualChild(_columnHeaderDropLocationIndicator);
            }

            _draggingSrcColumnHeader.SuppressClickEvent = true;
            InvalidateMeasure();
        }
        else
        {
            FinishColumnHeaderDrag(true);
        }
    }

    private Control CreateColumnHeaderDragIndicator()
    {
        Debug.Assert(_draggingSrcColumnHeader != null, "Dragging header is null");

        DataGridColumnFloatingHeader floatingHeader = new()
        {
            ReferenceHeader = _draggingSrcColumnHeader
        };
        return floatingHeader;
    }

    private void SetDefaultsOnDragIndicator()
    {
        Debug.Assert(_columnHeaderDragIndicator != null, "Drag indicator is null");
        Debug.Assert(_draggingSrcColumnHeader != null, "Dragging header is null");
        var column = _draggingSrcColumnHeader.Column;
        Style style = null;
        if (column != null) style = column.DragIndicatorStyle;

        _columnHeaderDragIndicator.Style = style;
        _columnHeaderDragIndicator.CoerceValue(WidthProperty);
        _columnHeaderDragIndicator.CoerceValue(HeightProperty);
    }

    private Control CreateColumnHeaderDropIndicator()
    {
        Debug.Assert(_draggingSrcColumnHeader != null, "Dragging header is null");

        DataGridColumnDropSeparator indicator = new()
        {
            ReferenceHeader = _draggingSrcColumnHeader
        };
        return indicator;
    }

    private void SetDefaultsOnDropIndicator()
    {
        Debug.Assert(_columnHeaderDropLocationIndicator != null, "Drag indicator is null");
        Debug.Assert(_draggingSrcColumnHeader != null, "Dragging header is null");
        Style style = null;
        if (ParentDataGrid != null) style = ParentDataGrid.DropLocationIndicatorStyle;

        _columnHeaderDropLocationIndicator.Style = style;
        _columnHeaderDropLocationIndicator.CoerceValue(WidthProperty);
        _columnHeaderDropLocationIndicator.CoerceValue(HeightProperty);
    }

    private void FinishColumnHeaderDrag(bool isCancel)
    {
        Debug.Assert(ParentDataGrid != null, "ParentDataGrid is null");
        _prepareColumnHeaderDragging = false;
        _isColumnHeaderDragging = false;

        _draggingSrcColumnHeader.SuppressClickEvent = false;

        if (_columnHeaderDragIndicator != null)
        {
            _columnHeaderDragIndicator.Visibility = Visibility.Collapsed;
            var floatingHeader = _columnHeaderDragIndicator as DataGridColumnFloatingHeader;
            floatingHeader?.ClearHeader();

            RemoveVisualChild(_columnHeaderDragIndicator);
        }

        if (_columnHeaderDropLocationIndicator != null)
        {
            _columnHeaderDropLocationIndicator.Visibility = Visibility.Collapsed;
            var separator = _columnHeaderDropLocationIndicator as DataGridColumnDropSeparator;
            separator?.ReferenceHeader = null;

            RemoveVisualChild(_columnHeaderDropLocationIndicator);
        }

        DragCompletedEventArgs dragCompletedEventArgs = new(
            _columnHeaderDragCurrentPosition.X - _columnHeaderDragStartPosition.X,
            _columnHeaderDragCurrentPosition.Y - _columnHeaderDragStartPosition.Y,
            isCancel);

        ParentDataGrid.OnColumnHeaderDragCompleted(dragCompletedEventArgs);
        _draggingSrcColumnHeader.InvalidateArrange();

        if (!isCancel)
        {
            var newDisplayIndex = -1;
            var dragEndPositionValid = IsMousePositionValidForColumnDrag(
                2.0,
                out newDisplayIndex);

            var column = _draggingSrcColumnHeader.Column;
            if (column != null && dragEndPositionValid && newDisplayIndex != column.DisplayIndex)
            {
                column.DisplayIndex = newDisplayIndex;

                DataGridColumnEventArgs columnEventArgs = new(_draggingSrcColumnHeader.Column);
                ParentDataGrid.OnColumnReordered(columnEventArgs);
            }
        }

        _draggingSrcColumnHeader = null;
        _columnHeaderDragIndicator = null;
        _columnHeaderDropLocationIndicator = null;
    }

    private int FindDisplayIndexByPosition(Point startPos, bool findNearestColumn)
    {
        FindDisplayIndexAndHeaderPosition(startPos, findNearestColumn, out var displayIndex, out var headerPos,
            out var header);
        return displayIndex;
    }

    private DataGridColumnHeader FindColumnHeaderByPosition(Point startPos)
    {
        FindDisplayIndexAndHeaderPosition(startPos, false, out var displayIndex, out var headerPos, out var header);
        return header;
    }

    private Point FindColumnHeaderPositionByCurrentPosition(Point startPos, bool findNearestColumn)
    {
        FindDisplayIndexAndHeaderPosition(startPos, findNearestColumn, out var displayIndex, out var headerPos,
            out var header);
        return headerPos;
    }

    private static double GetColumnEstimatedWidth(DataGridColumn column, double averageColumnWidth)
    {
        var columnEstimatedWidth = column.Width.DisplayValue;
        if (double.IsNaN(columnEstimatedWidth))
        {
            columnEstimatedWidth = Math.Max(averageColumnWidth, column.MinWidth);
            columnEstimatedWidth = Math.Min(columnEstimatedWidth, column.MaxWidth);
        }

        return columnEstimatedWidth;
    }

    private void FindDisplayIndexAndHeaderPosition(Point startPos, bool findNearestColumn, out int displayIndex,
        out Point headerPos, out DataGridColumnHeader header)
    {
        Debug.Assert(ParentDataGrid != null, "ParentDataGrid is null");

        Point originPoint = new(0, 0);
        headerPos = originPoint;
        displayIndex = -1;
        header = null;

        if (startPos.X < 0.0)
        {
            if (findNearestColumn) displayIndex = 0;

            return;
        }

        var headerStartX = 0.0;
        var headerEndX = 0.0;
        var i = 0;
        var dataGrid = ParentDataGrid;
        var averageColumnWidth = dataGrid.InternalColumns.AverageColumnWidth;
        var firstVisibleNonFrozenColumnHandled = false;
        for (i = 0; i < dataGrid.Columns.Count; i++)
        {
            displayIndex++;
            var currentHeader = dataGrid.ColumnHeaderFromDisplayIndex(i);
            if (currentHeader == null)
            {
                var column = dataGrid.ColumnFromDisplayIndex(i);
                if (!column.IsVisible) continue;

                headerStartX = headerEndX;
                if (i >= dataGrid.FrozenColumnCount &&
                    !firstVisibleNonFrozenColumnHandled)
                {
                    headerStartX -= dataGrid.HorizontalScrollOffset;
                    firstVisibleNonFrozenColumnHandled = true;
                }

                headerEndX = headerStartX + GetColumnEstimatedWidth(column, averageColumnWidth);
            }
            else
            {
                var transform = currentHeader.TransformToAncestor(this);
                headerStartX = transform.Transform(originPoint).X;
                headerEndX = headerStartX + currentHeader.RenderSize.Width;
            }

            if (DoubleUtil.LessThanOrClose(startPos.X, headerStartX)) break;

            if (DoubleUtil.GreaterThanOrClose(startPos.X, headerStartX) &&
                DoubleUtil.LessThanOrClose(startPos.X, headerEndX))
            {
                if (findNearestColumn)
                {
                    var headerMidX = (headerStartX + headerEndX) * 0.5;
                    if (DoubleUtil.GreaterThanOrClose(startPos.X, headerMidX))
                    {
                        headerStartX = headerEndX;
                        displayIndex++;
                    }

                    if (_draggingSrcColumnHeader != null && _draggingSrcColumnHeader.Column != null &&
                        _draggingSrcColumnHeader.Column.DisplayIndex < displayIndex) displayIndex--;
                }
                else
                {
                    header = currentHeader;
                }

                break;
            }
        }

        if (i == dataGrid.Columns.Count)
        {
            displayIndex = dataGrid.Columns.Count - 1;
            headerStartX = headerEndX;
        }

        headerPos.X = headerStartX;
    }
}