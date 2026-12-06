// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using MS.Internal;

namespace System.Windows.Controls;

public class DataGridCellsPanel : VirtualizingPanel
{
    private readonly RectangleGeometry _childClipForFrozenBehavior = new();

    private UIElement _clippedChildForFrozenBehaviour;


    private DataGrid _parentDataGrid;
    private List<UIElement> _realizedChildren;

    static DataGridCellsPanel()
    {
        KeyboardNavigation.TabNavigationProperty.OverrideMetadata(typeof(DataGridCellsPanel),
            new FrameworkPropertyMetadata(KeyboardNavigationMode.Local));
    }

    public DataGridCellsPanel()
    {
        IsVirtualizing = false;
        InRecyclingMode = false;
    }


    // returns true if children are a superset of the realized columns
    internal bool HasCorrectRealizedColumns
    {
        get
        {
            var columns = (DataGridColumnCollection)ParentDataGrid.Columns;
            EnsureRealizedChildren(); // necessary because this can be called before Measure (DevDiv2 1123429)
            var children = RealizedChildren;

            // common case:  all columns are present
            if (children.Count == columns.Count)
                return true;

            // see if each column in the realized block list appears as a child.
            // The block list and the children are both sorted, so we can do a linear merge.
            var displayIndexMap = columns.DisplayIndexMap;
            var blockList = RealizedColumnsBlockList;
            int k = 0, n = children.Count;
            for (var j = 0; j < blockList.Count; ++j)
            {
                var block = blockList[j];
                for (var index = block.StartIndex; index <= block.EndIndex; ++index)
                {
                    for (; k < n; ++k)
                        if (children[k] is IProvideDataGridColumn cell)
                        {
                            var displayIndex = cell.Column.DisplayIndex;
                            var childColumnIndex = displayIndex < 0 ? -1 : displayIndexMap[displayIndex];
                            if (index < childColumnIndex)
                                return false; // child list skipped over index
                            if (index == childColumnIndex)
                                break; // child list contains index
                        }

                    if (k == n)
                        return false; // index didn't appear in child list
                    ++k; // index did appear at position k
                }
            }

            return true;
        }
    }

    private bool RebuildRealizedColumnsBlockList
    {
        get
        {
            var dataGrid = ParentDataGrid;
            if (dataGrid != null)
            {
                var columns = dataGrid.InternalColumns;
                return IsVirtualizing
                    ? columns.RebuildRealizedColumnsBlockListForVirtualizedRows
                    : columns.RebuildRealizedColumnsBlockListForNonVirtualizedRows;
            }

            return true;
        }

        set
        {
            var dataGrid = ParentDataGrid;
            if (dataGrid != null)
            {
                if (IsVirtualizing)
                    dataGrid.InternalColumns.RebuildRealizedColumnsBlockListForVirtualizedRows = value;
                else
                    dataGrid.InternalColumns.RebuildRealizedColumnsBlockListForNonVirtualizedRows = value;
            }
        }
    }

    private List<RealizedColumnsBlock> RealizedColumnsBlockList
    {
        get
        {
            var dataGrid = ParentDataGrid;
            if (dataGrid != null)
            {
                var columns = dataGrid.InternalColumns;
                return IsVirtualizing
                    ? columns.RealizedColumnsBlockListForVirtualizedRows
                    : columns.RealizedColumnsBlockListForNonVirtualizedRows;
            }

            return null;
        }

        set
        {
            var dataGrid = ParentDataGrid;
            if (dataGrid != null)
            {
                if (IsVirtualizing)
                    dataGrid.InternalColumns.RealizedColumnsBlockListForVirtualizedRows = value;
                else
                    dataGrid.InternalColumns.RealizedColumnsBlockListForNonVirtualizedRows = value;
            }
        }
    }

    private List<RealizedColumnsBlock> RealizedColumnsDisplayIndexBlockList
    {
        get
        {
            var dataGrid = ParentDataGrid;
            if (dataGrid != null)
            {
                var columns = dataGrid.InternalColumns;
                return IsVirtualizing
                    ? columns.RealizedColumnsDisplayIndexBlockListForVirtualizedRows
                    : columns.RealizedColumnsDisplayIndexBlockListForNonVirtualizedRows;
            }

            return null;
        }

        set
        {
            var dataGrid = ParentDataGrid;
            if (dataGrid != null)
            {
                if (IsVirtualizing)
                    dataGrid.InternalColumns.RealizedColumnsDisplayIndexBlockListForVirtualizedRows = value;
                else
                    dataGrid.InternalColumns.RealizedColumnsDisplayIndexBlockListForNonVirtualizedRows = value;
            }
        }
    }

    private DataGridRowsPresenter ParentRowsPresenter
    {
        get
        {
            var parentDataGrid = ParentDataGrid;
            if (parentDataGrid == null) return null;

            if (!parentDataGrid.IsGrouping) return parentDataGrid.InternalItemsHost as DataGridRowsPresenter;

            // when grouping, we can't just look down from DataGrid - there
            // are different presenters for each group.  Instead, look up.
            if (ParentPresenter is DataGridCellsPresenter presenter)
            {
                var row = presenter.DataGridRowOwner;
                if (row != null) return VisualTreeHelper.GetParent(row) as DataGridRowsPresenter;
            }

            return null;
        }
    }

    private bool IsVirtualizing { get; set; }

    private bool InRecyclingMode { get; set; }

    private IList RealizedChildren
    {
        get
        {
            if (IsVirtualizing && InRecyclingMode) return _realizedChildren;

            return InternalChildren;
        }
    }


    private ObservableCollection<DataGridColumn> Columns
    {
        get
        {
            var parentDataGrid = ParentDataGrid;
            if (parentDataGrid != null) return parentDataGrid.Columns;

            return null;
        }
    }

    private DataGrid ParentDataGrid
    {
        get
        {
            if (_parentDataGrid == null)
            {
                if (ParentPresenter is DataGridCellsPresenter presenter)
                {
                    var row = presenter.DataGridRowOwner;

                    if (row != null) _parentDataGrid = row.DataGridOwner;
                }
                else
                {
                    if (ParentPresenter is DataGridColumnHeadersPresenter headersPresenter)
                        _parentDataGrid = headersPresenter.ParentDataGrid;
                }
            }

            return _parentDataGrid;
        }
    }

    private ItemsControl ParentPresenter
    {
        get
        {
            if (TemplatedParent is FrameworkElement itemsPresenter)
                return itemsPresenter.TemplatedParent as ItemsControl;

            return null;
        }
    }


    protected override Size MeasureOverride(Size constraint)
    {
        Size measureSize = new();

        DetermineVirtualizationState();

        // Acessing this property will initilize things appropriately,
        // both for virtualization and non-virtualization cases
        EnsureRealizedChildren();
        var children = RealizedChildren;

        if (RebuildRealizedColumnsBlockList)
            measureSize = DetermineRealizedColumnsBlockList(constraint);
        else
            // This is the case of remaining cells panels which directly use the list
            // in parent rows presenter for virtualization, rather than doing the
            // computation themselves.
            measureSize = GenerateAndMeasureChildrenForRealizedColumns(constraint);

        // Disconnect any left over recycled children
        if (IsVirtualizing && InRecyclingMode) DisconnectRecycledContainers();

        if (!DoubleUtil.AreClose(DesiredSize, measureSize) && MeasureDuringArrange)
        {
            // This makes sure that the ItemsPresenter and the DatagridCellsPresenter is invalidated even if this is an arrange pass.
            ParentPresenter.InvalidateMeasure();
            var parent = VisualTreeHelper.GetParent(this) as UIElement;
            parent?.InvalidateMeasure();
        }

        return measureSize;
    }

    private static void MeasureChild(UIElement child, Size constraint)
    {
        var cell = child as IProvideDataGridColumn;
        var isColumnHeader = child is DataGridColumnHeader;
        Size childMeasureConstraint = new(double.PositiveInfinity, constraint.Height);

        var desiredWidth = 0.0;
        var remeasure = false;

        // Allow the column to affect the constraint.
        if (cell != null)
        {
            // For auto kind columns measure with infinity to find the actual desired width of the cell.
            var column = cell.Column;
            var width = column.Width;
            if (width.IsAuto ||
                (width.IsSizeToHeader && isColumnHeader) ||
                (width.IsSizeToCells && !isColumnHeader))
            {
                child.Measure(childMeasureConstraint);
                desiredWidth = child.DesiredSize.Width;
                remeasure = true;
            }

            childMeasureConstraint.Width = column.GetConstraintWidth(isColumnHeader);
        }

        if (DoubleUtil.AreClose(desiredWidth, 0.0)) child.Measure(childMeasureConstraint);

        var childDesiredSize = child.DesiredSize;

        if (cell != null)
        {
            var column = cell.Column;

            // Allow the column to process the desired size
            column.UpdateDesiredWidthForAutoColumn(
                isColumnHeader,
                DoubleUtil.AreClose(desiredWidth, 0.0) ? childDesiredSize.Width : desiredWidth);

            // For auto kind columns measure again with display value if
            // the desired width is greater than display value.
            var width = column.Width;
            if (remeasure &&
                !double.IsNaN(width.DisplayValue) &&
                DoubleUtil.GreaterThan(desiredWidth, width.DisplayValue))
            {
                childMeasureConstraint.Width = width.DisplayValue;
                child.Measure(childMeasureConstraint);
            }
        }
    }

    private Size GenerateAndMeasureChildrenForRealizedColumns(Size constraint)
    {
        var measureWidth = 0.0;
        var measureHeight = 0.0;
        var parentDataGrid = ParentDataGrid;
        var averageColumnWidth = parentDataGrid.InternalColumns.AverageColumnWidth;
        var generator = ItemContainerGenerator;

        var blockList = RealizedColumnsBlockList;

        Debug.Assert(blockList != null, "RealizedColumnsBlockList shouldn't be null at this point.");

        // Virtualize the children which are not necessary
        VirtualizeChildren(blockList, generator);

        // Realize the required children
        if (blockList.Count > 0)
        {
            for (int i = 0, count = blockList.Count; i < count; i++)
            {
                var rcb = blockList[i];
                var blockMeasureSize = GenerateChildren(
                    generator,
                    rcb.StartIndex,
                    rcb.EndIndex,
                    constraint);

                measureWidth += blockMeasureSize.Width;
                measureHeight = Math.Max(measureHeight, blockMeasureSize.Height);

                if (i != count - 1)
                {
                    var nextRcb = blockList[i + 1];
                    measureWidth += GetColumnEstimatedMeasureWidthSum(rcb.EndIndex + 1, nextRcb.StartIndex - 1,
                        averageColumnWidth);
                }
            }

            measureWidth += GetColumnEstimatedMeasureWidthSum(0, blockList[0].StartIndex - 1, averageColumnWidth);
            measureWidth += GetColumnEstimatedMeasureWidthSum(blockList[^1].EndIndex + 1,
                parentDataGrid.Columns.Count - 1, averageColumnWidth);
        }
        else
        {
            measureWidth = 0.0;
        }

        return new Size(measureWidth, measureHeight);
    }

    private Size DetermineRealizedColumnsBlockList(Size constraint)
    {
        List<int> realizedColumnIndices = new();
        List<int> realizedColumnDisplayIndices = new();
        Size measureSize = new();

        var parentDataGrid = ParentDataGrid;
        if (parentDataGrid == null) return measureSize;

        var horizontalOffset = parentDataGrid.HorizontalScrollOffset;
        var cellsPanelOffset = parentDataGrid.CellsPanelHorizontalOffset; // indicates cellspanel's offset in a row
        var nextFrozenCellStart = horizontalOffset; // indicates the start position for next frozen cell
        var nextNonFrozenCellStart = -cellsPanelOffset; // indicates the start position for next non-frozen cell
        var viewportStartX =
            horizontalOffset -
            cellsPanelOffset; // indicates the start of viewport with respect to coordinate system of cell panel
        var firstVisibleNonFrozenDisplayIndex = -1;
        var lastVisibleNonFrozenDisplayIndex = -1;

        var totalAvailableSpace = GetViewportWidth() - cellsPanelOffset;
        var allocatedSpace = 0.0;

        if (IsVirtualizing && DoubleUtil.LessThan(totalAvailableSpace, 0.0)) return measureSize;

        var hasStarColumns = parentDataGrid.InternalColumns.HasVisibleStarColumns;
        var averageColumnWidth = parentDataGrid.InternalColumns.AverageColumnWidth;
        var invalidAverage = DoubleUtil.AreClose(averageColumnWidth, 0.0);
        var notVirtualizing = !IsVirtualizing;
        var generateAll = invalidAverage || hasStarColumns || notVirtualizing;
        var frozenColumnCount = parentDataGrid.FrozenColumnCount;
        var previousColumnIndex = -1;

        var redeterminationNeeded = false;
        Size childSize;

        var generator = ItemContainerGenerator;
        IDisposable generatorState = null;
        var childIndex = 0;

        try
        {
            for (int i = 0, count = parentDataGrid.Columns.Count; i < count; i++)
            {
                var column = parentDataGrid.ColumnFromDisplayIndex(i);

                if (!column.IsVisible) continue;

                // Dispose the generator state if the child generation is not in
                // sequence either because of gaps in childs to be generated or
                // due to mismatch in the order of column index and displayindex
                var columnIndex = parentDataGrid.ColumnIndexFromDisplayIndex(i);
                if (columnIndex != childIndex || previousColumnIndex != columnIndex - 1)
                {
                    childIndex = columnIndex;
                    generatorState?.Dispose();
                    generatorState = null;
                }

                previousColumnIndex = columnIndex;

                // Generate the child if the all the children are to be generated,
                // initialize the child size.
                if (generateAll)
                {
                    if (null == GenerateChild(generator, constraint, column, ref generatorState, ref childIndex,
                            out childSize)) break;
                }
                else
                {
                    childSize = new Size(GetColumnEstimatedMeasureWidth(column, averageColumnWidth), 0.0);
                }

                if (notVirtualizing || hasStarColumns || DoubleUtil.LessThan(allocatedSpace, totalAvailableSpace))
                {
                    // Frozen children are realized provided they are in viewport
                    if (i < frozenColumnCount)
                    {
                        if (!generateAll &&
                            null == GenerateChild(generator, constraint, column, ref generatorState, ref childIndex,
                                out childSize))
                            break;

                        realizedColumnIndices.Add(columnIndex);
                        realizedColumnDisplayIndices.Add(i);
                        allocatedSpace += childSize.Width;
                        nextFrozenCellStart += childSize.Width;
                    }
                    else
                    {
                        if (DoubleUtil.LessThanOrClose(nextNonFrozenCellStart, viewportStartX))
                        {
                            // Non-Frozen children to the left of viewport are not realized,
                            // unless we are dealing with star columns.
                            if (DoubleUtil.LessThanOrClose(nextNonFrozenCellStart + childSize.Width, viewportStartX))
                            {
                                if (generateAll)
                                {
                                    if (notVirtualizing || hasStarColumns)
                                    {
                                        realizedColumnIndices.Add(columnIndex);
                                        realizedColumnDisplayIndices.Add(i);
                                    }
                                    else if (invalidAverage)
                                    {
                                        redeterminationNeeded = true;
                                    }
                                }
                                else
                                {
                                    generatorState?.Dispose();
                                    generatorState = null;
                                }

                                nextNonFrozenCellStart += childSize.Width;
                            }
                            else
                            {
                                // First visible non frozen child is realized
                                if (!generateAll &&
                                    null == GenerateChild(generator, constraint, column, ref generatorState,
                                        ref childIndex, out childSize))
                                    break;

                                var cellChoppedWidth = viewportStartX - nextNonFrozenCellStart;
                                if (DoubleUtil.AreClose(cellChoppedWidth, 0.0))
                                {
                                    nextNonFrozenCellStart = nextFrozenCellStart + childSize.Width;
                                    allocatedSpace += childSize.Width;
                                }
                                else
                                {
                                    var clipWidth = childSize.Width - cellChoppedWidth;
                                    nextNonFrozenCellStart = nextFrozenCellStart + clipWidth;
                                    allocatedSpace += clipWidth;
                                }

                                realizedColumnIndices.Add(columnIndex);
                                realizedColumnDisplayIndices.Add(i);
                                firstVisibleNonFrozenDisplayIndex = i;
                                lastVisibleNonFrozenDisplayIndex = i;
                            }
                        }
                        else
                        {
                            // All the remaining non-frozen children are realized provided they are in viewport
                            if (!generateAll &&
                                null == GenerateChild(generator, constraint, column, ref generatorState, ref childIndex,
                                    out childSize))
                                break;

                            if (firstVisibleNonFrozenDisplayIndex < 0) firstVisibleNonFrozenDisplayIndex = i;

                            lastVisibleNonFrozenDisplayIndex = i;
                            nextNonFrozenCellStart += childSize.Width;
                            allocatedSpace += childSize.Width;
                            realizedColumnIndices.Add(columnIndex);
                            realizedColumnDisplayIndices.Add(i);
                        }
                    }
                }

                measureSize.Width += childSize.Width;
                measureSize.Height = Math.Max(measureSize.Height, childSize.Height);
            }
        }
        finally
        {
            generatorState?.Dispose();
            generatorState = null;
        }

        // If we are virtualizing and datagrid doesnt have any star columns
        // then ensure the focus trail for navigational purposes.
        if (!hasStarColumns && !notVirtualizing)
        {
            var isColumnHeader = ParentPresenter is DataGridColumnHeadersPresenter;
            if (isColumnHeader)
            {
                var headerSize = EnsureAtleastOneHeader(generator, constraint, realizedColumnIndices,
                    realizedColumnDisplayIndices);
                measureSize.Height = Math.Max(measureSize.Height, headerSize.Height);
                redeterminationNeeded = true;
            }
            else
            {
                EnsureFocusTrail(realizedColumnIndices, realizedColumnDisplayIndices, firstVisibleNonFrozenDisplayIndex,
                    lastVisibleNonFrozenDisplayIndex, constraint);
            }
        }

        UpdateRealizedBlockLists(realizedColumnIndices, realizedColumnDisplayIndices, redeterminationNeeded);

        // Virtualize the children which are determined to be unused
        VirtualizeChildren(RealizedColumnsBlockList, generator);

        return measureSize;
    }

    private void UpdateRealizedBlockLists(
        List<int> realizedColumnIndices,
        List<int> realizedColumnDisplayIndices,
        bool redeterminationNeeded)
    {
        realizedColumnIndices.Sort();

        // PERF: An option here is to apply some heuristics and add some indices
        // to optimize the generation by avoiding multiple generation sequences
        // with in a single generation sequence

        // Combine the realized indices into blocks, so that it is easy to use for later purposes
        RealizedColumnsBlockList = BuildRealizedColumnsBlockList(realizedColumnIndices);

        // PERF: Uncomment the statement below if needed once the heuristics
        // mentioned above are implemented
        // realizedColumnDisplayIndices.Sort();

        // Combine the realized disply indices into blocks, so that it is easy to use for later purposes
        RealizedColumnsDisplayIndexBlockList = BuildRealizedColumnsBlockList(realizedColumnDisplayIndices);

        if (!redeterminationNeeded) RebuildRealizedColumnsBlockList = false;
    }

    private static List<RealizedColumnsBlock> BuildRealizedColumnsBlockList(List<int> indexList)
    {
        List<RealizedColumnsBlock> resultList = new();
        if (indexList.Count == 1)
        {
            resultList.Add(new RealizedColumnsBlock(indexList[0], indexList[0], 0));
        }
        else if (indexList.Count > 0)
        {
            var startIndex = indexList[0];
            for (int i = 1, count = indexList.Count; i < count; i++)
            {
                if (indexList[i] != indexList[i - 1] + 1)
                {
                    if (resultList.Count == 0)
                    {
                        resultList.Add(new RealizedColumnsBlock(startIndex, indexList[i - 1], 0));
                    }
                    else
                    {
                        var lastRealizedColumnsBlock = resultList[^1];
                        var startIndexOffset = lastRealizedColumnsBlock.StartIndexOffset +
                            lastRealizedColumnsBlock.EndIndex - lastRealizedColumnsBlock.StartIndex + 1;
                        resultList.Add(new RealizedColumnsBlock(startIndex, indexList[i - 1], startIndexOffset));
                    }

                    startIndex = indexList[i];
                }

                if (i == count - 1)
                {
                    if (resultList.Count == 0)
                    {
                        resultList.Add(new RealizedColumnsBlock(startIndex, indexList[i], 0));
                    }
                    else
                    {
                        var lastRealizedColumnsBlock = resultList[^1];
                        var startIndexOffset = lastRealizedColumnsBlock.StartIndexOffset +
                            lastRealizedColumnsBlock.EndIndex - lastRealizedColumnsBlock.StartIndex + 1;
                        resultList.Add(new RealizedColumnsBlock(startIndex, indexList[i], startIndexOffset));
                    }
                }
            }
        }

        return resultList;
    }

    private static GeneratorPosition IndexToGeneratorPositionForStart(IItemContainerGenerator generator, int index,
        out int childIndex)
    {
        var position = generator != null
            ? generator.GeneratorPositionFromIndex(index)
            : new GeneratorPosition(-1, index + 1);

        // Determine the position in the children collection for the first
        // generated container.  This assumes that generator.StartAt will be called
        // with direction=Forward and allowStartAtRealizedItem=true.
        childIndex = position.Offset == 0 ? position.Index : position.Index + 1;

        return position;
    }

    private UIElement GenerateChild(
        IItemContainerGenerator generator,
        Size constraint,
        DataGridColumn column,
        ref IDisposable generatorState,
        ref int childIndex,
        out Size childSize)
    {
        generatorState ??= generator.StartAt(IndexToGeneratorPositionForStart(generator, childIndex, out childIndex),
            GeneratorDirection.Forward, true);

        return GenerateChild(generator, constraint, column, ref childIndex, out childSize);
    }

    private UIElement GenerateChild(
        IItemContainerGenerator generator,
        Size constraint,
        DataGridColumn column,
        ref int childIndex,
        out Size childSize)
    {
        if (generator.GenerateNext(out var newlyRealized) is not UIElement child)
        {
            childSize = new Size();
            return null;
        }

        AddContainerFromGenerator(childIndex, child, newlyRealized);
        childIndex++;

        MeasureChild(child, constraint);

        var width = column.Width;
        childSize = child.DesiredSize;
        if (!double.IsNaN(width.DisplayValue)) childSize = new Size(width.DisplayValue, childSize.Height);

        return child;
    }

    private Size GenerateChildren(
        IItemContainerGenerator generator,
        int startIndex,
        int endIndex,
        Size constraint)
    {
        var measureWidth = 0.0;
        var measureHeight = 0.0;
        var startPos = IndexToGeneratorPositionForStart(generator, startIndex, out var childIndex);
        var parentDataGrid = ParentDataGrid;
        using (generator.StartAt(startPos, GeneratorDirection.Forward, true))
        {
            for (var i = startIndex; i <= endIndex; i++)
            {
                if (!parentDataGrid.Columns[i].IsVisible) continue;

                if (null == GenerateChild(generator, constraint, parentDataGrid.Columns[i], ref childIndex,
                        out var childSize)) return new Size(measureWidth, measureHeight);

                measureWidth += childSize.Width;
                measureHeight = Math.Max(measureHeight, childSize.Height);
            }
        }

        return new Size(measureWidth, measureHeight);
    }

    private void AddContainerFromGenerator(int childIndex, UIElement child, bool newlyRealized)
    {
        if (!newlyRealized)
        {
            // Container is either realized or recycled.  If it's realized do nothing; it already exists in the visual
            // tree in the proper place.
            if (InRecyclingMode)
            {
                var children = RealizedChildren;

                if (childIndex >= children.Count || !(children[childIndex] == child))
                {
                    Debug.Assert(!children.Contains(child), "we incorrectly identified a recycled container");

                    // We have a recycled container (if it was a realized container it would have been returned in the
                    // proper location).  Note also that recycled containers are NOT in the _realizedChildren list.
                    InsertRecycledContainer(childIndex, child);
                    child.Measure(new Size());
                }
                // previously realized child, so do nothing.
            }
            else
            {
                // Not recycling; realized container
                Debug.Assert(child == InternalChildren[childIndex], "Wrong child was generated");
            }
        }
        else
        {
            InsertNewContainer(childIndex, child);
        }
    }

    private void InsertRecycledContainer(int childIndex, UIElement container)
    {
        InsertContainer(childIndex, container, true);
    }

    private void InsertNewContainer(int childIndex, UIElement container)
    {
        InsertContainer(childIndex, container, false);
    }

    private void InsertContainer(int childIndex, UIElement container, bool isRecycled)
    {
        Debug.Assert(container != null, "Null container was generated");

        var children = InternalChildren;

        // Find the index in the Children collection where we hope to insert the container.
        // This is done by looking up the index of the container BEFORE the one we hope to insert.
        //
        // We have to do it this way because there could be recycled containers between the container we're looking for and the one before it.
        // By finding the index before the place we want to insert and adding one, we ensure that we'll insert the new container in the
        // proper location.
        //
        // In recycling mode childIndex is the index in the _realizedChildren list, not the index in the
        // Children collection.  We have to convert the index; we'll call the index in the Children collection
        // the visualTreeIndex.
        var visualTreeIndex = 0;

        if (childIndex > 0)
        {
            visualTreeIndex = ChildIndexFromRealizedIndex(childIndex - 1);
            visualTreeIndex++;
        }

        if (isRecycled && visualTreeIndex < children.Count && children[visualTreeIndex] == container)
        {
            // Don't insert if a recycled container is in the proper place already
        }
        else
        {
            if (visualTreeIndex < children.Count)
            {
                var insertIndex = visualTreeIndex;
                if (isRecycled && VisualTreeHelper.GetParent(container) != null)
                {
                    // If the container is recycled we have to remove it from its place in the visual tree and
                    // insert it in the proper location.   We cant use an internal Move api, so we are removing
                    // and inserting the container
                    Debug.Assert(children[visualTreeIndex] != null,
                        "MoveVisualChild interprets a null destination as 'move to end'");
                    var containerIndex = children.IndexOf(container);
                    RemoveInternalChildRange(containerIndex, 1);
                    if (containerIndex < insertIndex) insertIndex--;

                    InsertInternalChild(insertIndex, container);
                }
                else
                {
                    InsertInternalChild(insertIndex, container);
                }
            }
            else
            {
                if (isRecycled && VisualTreeHelper.GetParent(container) != null)
                {
                    // Recycled container is still in the tree; move it to the end
                    var originalIndex = children.IndexOf(container);
                    RemoveInternalChildRange(originalIndex, 1);
                    AddInternalChild(container);
                }
                else
                {
                    AddInternalChild(container);
                }
            }
        }

        // Keep realizedChildren in sync w/ the visual tree.
        if (IsVirtualizing && InRecyclingMode) _realizedChildren.Insert(childIndex, container);

        ItemContainerGenerator.PrepareItemContainer(container);
    }

    private int ChildIndexFromRealizedIndex(int realizedChildIndex)
    {
        // If we're not recycling containers then we're not using a realizedChild index and no translation is necessary
        if (IsVirtualizing && InRecyclingMode)
            if (realizedChildIndex < _realizedChildren.Count)
            {
                var child = _realizedChildren[realizedChildIndex];
                var children = InternalChildren;

                for (var i = realizedChildIndex; i < children.Count; i++)
                    if (children[i] == child)
                        return i;

                Debug.Fail("We should have found a child");
            }

        return realizedChildIndex;
    }

    private static bool InBlockOrNextBlock(List<RealizedColumnsBlock> blockList, int index, ref int blockIndex,
        ref RealizedColumnsBlock block, out bool pastLastBlock)
    {
        pastLastBlock = false;
        var exists = true;
        if (index < block.StartIndex)
        {
            exists = false;
        }
        else if (index > block.EndIndex)
        {
            if (blockIndex == blockList.Count - 1)
            {
                blockIndex++;
                pastLastBlock = true;
                exists = false;
            }
            else
            {
                block = blockList[++blockIndex];
                if (index < block.StartIndex ||
                    index > block.EndIndex)
                    exists = false;
            }
        }

        return exists;
    }

    private Size EnsureAtleastOneHeader(IItemContainerGenerator generator,
        Size constraint,
        List<int> realizedColumnIndices,
        List<int> realizedColumnDisplayIndices)
    {
        var parentDataGrid = ParentDataGrid;
        var columnCount = parentDataGrid.Columns.Count;
        Size childSize = new();
        if (RealizedChildren.Count == 0 && columnCount > 0)
            for (var i = 0; i < columnCount; i++)
            {
                var column = parentDataGrid.Columns[i];
                if (column.IsVisible)
                {
                    var childIndex = i;
                    using (generator.StartAt(IndexToGeneratorPositionForStart(generator, childIndex, out childIndex),
                               GeneratorDirection.Forward, true))
                    {
                        var child = GenerateChild(generator, constraint, column, ref childIndex, out childSize);
                        if (child != null)
                        {
                            var displayIndexListIterator = 0;
                            AddToIndicesListIfNeeded(
                                realizedColumnIndices,
                                realizedColumnDisplayIndices,
                                i,
                                column.DisplayIndex,
                                ref displayIndexListIterator);
                            return childSize;
                        }
                    }
                }
            }

        return childSize;
    }

    private void EnsureFocusTrail(
        List<int> realizedColumnIndices,
        List<int> realizedColumnDisplayIndices,
        int firstVisibleNonFrozenDisplayIndex,
        int lastVisibleNonFrozenDisplayIndex,
        Size constraint)
    {
        if (firstVisibleNonFrozenDisplayIndex < 0)
            // Non frozen columns can never be brought into viewport.
            // Hence tabbing is supported only among visible frozen cells
            // which should already be realized.
            return;

        var frozenColumnCount = ParentDataGrid.FrozenColumnCount;
        var columnCount = Columns.Count;
        var parentPresenter = ParentPresenter;
        if (parentPresenter == null) return;

        var generator = parentPresenter.ItemContainerGenerator;
        var displayIndexListIterator = 0;
        var previousFocusTrailIndex = -1;

        // Realizing the child for first visible column
        for (var i = 0; i < firstVisibleNonFrozenDisplayIndex; i++)
            if (GenerateChildForFocusTrail(generator, realizedColumnIndices, realizedColumnDisplayIndices, constraint,
                    i, ref displayIndexListIterator))
            {
                previousFocusTrailIndex = i;
                break;
            }

        // Realizing the child for first non-frozen column
        if (previousFocusTrailIndex < frozenColumnCount)
            for (var i = frozenColumnCount; i < columnCount; i++)
                if (GenerateChildForFocusTrail(generator, realizedColumnIndices, realizedColumnDisplayIndices,
                        constraint, i, ref displayIndexListIterator))
                {
                    previousFocusTrailIndex = i;
                    break;
                }

        // Realizing the preceding child of first visible non-frozen column
        for (var i = firstVisibleNonFrozenDisplayIndex - 1; i > previousFocusTrailIndex; i--)
            if (GenerateChildForFocusTrail(generator, realizedColumnIndices, realizedColumnDisplayIndices, constraint,
                    i, ref displayIndexListIterator))
            {
                previousFocusTrailIndex = i;
                break;
            }

        // Realizing the suceeding child of last visible non-frozen column
        for (var i = lastVisibleNonFrozenDisplayIndex + 1; i < columnCount; i++)
            if (GenerateChildForFocusTrail(generator, realizedColumnIndices, realizedColumnDisplayIndices, constraint,
                    i, ref displayIndexListIterator))
            {
                previousFocusTrailIndex = i;
                break;
            }

        // Realizing the child for last column
        for (var i = columnCount - 1; i > previousFocusTrailIndex; i--)
            if (GenerateChildForFocusTrail(generator, realizedColumnIndices, realizedColumnDisplayIndices, constraint,
                    i, ref displayIndexListIterator))
                break;
    }

    private bool GenerateChildForFocusTrail(
        ItemContainerGenerator generator,
        List<int> realizedColumnIndices,
        List<int> realizedColumnDisplayIndices,
        Size constraint,
        int displayIndex,
        ref int displayIndexListIterator)
    {
        var dataGrid = ParentDataGrid;
        var column = dataGrid.ColumnFromDisplayIndex(displayIndex);
        if (column.IsVisible)
        {
            var columnIndex = dataGrid.ColumnIndexFromDisplayIndex(displayIndex);

            if (generator.ContainerFromIndex(columnIndex) is not UIElement child)
            {
                var childIndex = columnIndex;
                using (((IItemContainerGenerator)generator).StartAt(
                           IndexToGeneratorPositionForStart(generator, childIndex, out childIndex),
                           GeneratorDirection.Forward, true))
                {
                    child = GenerateChild(generator, constraint, column, ref childIndex, out var childSize);
                }
            }

            if (child != null && DataGridHelper.TreeHasFocusAndTabStop(child))
            {
                AddToIndicesListIfNeeded(
                    realizedColumnIndices,
                    realizedColumnDisplayIndices,
                    columnIndex,
                    displayIndex,
                    ref displayIndexListIterator);
                return true;
            }
        }

        return false;
    }

    private static void AddToIndicesListIfNeeded(
        List<int> realizedColumnIndices,
        List<int> realizedColumnDisplayIndices,
        int columnIndex,
        int displayIndex,
        ref int displayIndexListIterator)
    {
        for (var count = realizedColumnDisplayIndices.Count;
             displayIndexListIterator < count;
             displayIndexListIterator++)
        {
            if (realizedColumnDisplayIndices[displayIndexListIterator] == displayIndex) return;

            if (realizedColumnDisplayIndices[displayIndexListIterator] > displayIndex)
            {
                realizedColumnDisplayIndices.Insert(displayIndexListIterator, displayIndex);
                realizedColumnIndices.Add(columnIndex);
                return;
            }
        }

        realizedColumnIndices.Add(columnIndex);
        realizedColumnDisplayIndices.Add(displayIndex);
    }

    private void VirtualizeChildren(List<RealizedColumnsBlock> blockList, IItemContainerGenerator generator)
    {
        var parentDataGrid = ParentDataGrid;
        var columns = parentDataGrid.Columns;
        var columnCount = columns.Count;
        var columnIterator = 0;
        var children = RealizedChildren;
        var childrenCount = children.Count;
        if (childrenCount == 0) return;

        var blockIndex = 0;
        var blockCount = blockList.Count;
        var block = blockCount > 0 ? blockList[blockIndex] : new RealizedColumnsBlock(-1, -1, -1);
        var pastLastBlock = blockCount > 0 ? false : true;

        var cleanupRangeStart = -1;
        var cleanupCount = 0;
        var lastVirtualizedColumnIndex = -1;

        var parentPresenter = ParentPresenter;
        var cellsPresenter = parentPresenter as DataGridCellsPresenter;
        var headersPresenter = parentPresenter as DataGridColumnHeadersPresenter;

        for (var i = 0; i < childrenCount; i++)
        {
            var columnIndex = i;
            var child = children[i] as UIElement;
            if (child is IProvideDataGridColumn columnProvider)
            {
                var column = columnProvider.Column;
                for (; columnIterator < columnCount; columnIterator++)
                    if (column == columns[columnIterator])
                        break;

                columnIndex = columnIterator++;
                Debug.Assert(columnIndex < columnCount, "columnIndex should be less than column count");
            }

            var virtualizeChild = pastLastBlock ||
                                  !InBlockOrNextBlock(blockList, columnIndex, ref blockIndex, ref block,
                                      out pastLastBlock);

            var cell = child as DataGridCell;
            if ((cell != null &&
                 (cell.IsEditing || cell.IsKeyboardFocusWithin || cell == parentDataGrid.FocusedCell)) ||
                (cellsPresenter != null &&
                 cellsPresenter.IsItemItsOwnContainerInternal(cellsPresenter.Items[columnIndex])) ||
                (headersPresenter != null &&
                 headersPresenter.IsItemItsOwnContainerInternal(headersPresenter.Items[columnIndex])))
                virtualizeChild = false;

            if (!columns[columnIndex].IsVisible) virtualizeChild = true;

            if (virtualizeChild)
            {
                if (cleanupRangeStart == -1)
                {
                    cleanupRangeStart = i;
                    cleanupCount = 1;
                }
                else if (lastVirtualizedColumnIndex == columnIndex - 1)
                {
                    cleanupCount++;
                }
                else
                {
                    // Meaning that two consecutive children to be virtualized are not corresponding to
                    // two consecutive columns
                    CleanupRange(children, generator, cleanupRangeStart, cleanupCount);
                    childrenCount -= cleanupCount;
                    i -= cleanupCount;
                    cleanupCount = 1;
                    cleanupRangeStart = i;
                }

                lastVirtualizedColumnIndex = columnIndex;
            }
            else
            {
                if (cleanupCount > 0)
                {
                    CleanupRange(children, generator, cleanupRangeStart, cleanupCount);
                    childrenCount -= cleanupCount;
                    i -= cleanupCount;
                    cleanupCount = 0;
                    cleanupRangeStart = -1;
                }
            }
        }

        if (cleanupCount > 0) CleanupRange(children, generator, cleanupRangeStart, cleanupCount);
    }

    private void CleanupRange(IList children, IItemContainerGenerator generator, int startIndex, int count)
    {
        if (count <= 0) return;

        if (IsVirtualizing && InRecyclingMode)
        {
            Debug.Assert(startIndex >= 0);
            Debug.Assert(children == _realizedChildren,
                "the given child list must be the _realizedChildren list when recycling");

            // Recycle and remove the children from realized list
            GeneratorPosition position = new(startIndex, 0);
            ((IRecyclingItemContainerGenerator)generator).Recycle(position, count);
            _realizedChildren.RemoveRange(startIndex, count);
        }
        else
        {
            // Remove the desired range of children
            RemoveInternalChildRange(startIndex, count);
            generator.Remove(new GeneratorPosition(startIndex, 0), count);
        }
    }

    private void DisconnectRecycledContainers()
    {
        var realizedIndex = 0;
        UIElement visualChild;
        var realizedChild = _realizedChildren.Count > 0 ? _realizedChildren[0] : null;
        var children = InternalChildren;

        var removeStartRange = -1;
        var removalCount = 0;
        for (var i = 0; i < children.Count; i++)
        {
            visualChild = children[i];

            if (visualChild == realizedChild)
            {
                if (removalCount > 0)
                {
                    RemoveInternalChildRange(removeStartRange, removalCount);
                    i -= removalCount;
                    removalCount = 0;
                    removeStartRange = -1;
                }

                realizedIndex++;

                if (realizedIndex < _realizedChildren.Count)
                    realizedChild = _realizedChildren[realizedIndex];
                else
                    realizedChild = null;
            }
            else
            {
                if (removeStartRange == -1) removeStartRange = i;

                removalCount++;
            }
        }

        if (removalCount > 0) RemoveInternalChildRange(removeStartRange, removalCount);
    }

    private void InitializeArrangeState(ArrangeState arrangeState)
    {
        var parentDataGrid = ParentDataGrid;
        var horizontalOffset = parentDataGrid.HorizontalScrollOffset;
        var cellsPanelOffset = parentDataGrid.CellsPanelHorizontalOffset;
        arrangeState.NextFrozenCellStart = horizontalOffset;
        arrangeState.NextNonFrozenCellStart -= cellsPanelOffset;
        arrangeState.ViewportStartX = horizontalOffset - cellsPanelOffset;
        arrangeState.FrozenColumnCount = parentDataGrid.FrozenColumnCount;
    }

    private void FinishArrange(ArrangeState arrangeState)
    {
        var parentDataGrid = ParentDataGrid;

        // Update the NonFrozenColumnsViewportHorizontalOffset property of datagrid
        parentDataGrid?.NonFrozenColumnsViewportHorizontalOffset = arrangeState.DataGridHorizontalScrollStartX;

        // Remove the clip on previous clipped child
        arrangeState.OldClippedChild?.CoerceValue(ClipProperty);

        // Add the clip on new child to be clipped for the sake of frozen columns.
        _clippedChildForFrozenBehaviour = arrangeState.NewClippedChild;
        _clippedChildForFrozenBehaviour?.CoerceValue(ClipProperty);
    }

    private void SetDataGridCellPanelWidth(IList children, double newWidth)
    {
        if (children.Count != 0 &&
            children[0] is DataGridColumnHeader &&
            !DoubleUtil.AreClose(ParentDataGrid.CellsPanelActualWidth, newWidth))
            // Set the CellsPanelActualWidth property of the datagrid
            ParentDataGrid.CellsPanelActualWidth = newWidth;
    }

    [Conditional("DEBUG")]
    private static void Debug_VerifyRealizedIndexCountVsDisplayIndexCount(List<RealizedColumnsBlock> blockList,
        List<RealizedColumnsBlock> displayIndexBlockList)
    {
        Debug.Assert(
            blockList != null && blockList.Count > 0,
            "RealizedColumnsBlockList should not be null or empty");

        var lastBlock = blockList[^1];
        var lastDisplayIndexBlock = displayIndexBlockList[^1];
        Debug.Assert(
            lastBlock.StartIndexOffset + lastBlock.EndIndex - lastBlock.StartIndex ==
            lastDisplayIndexBlock.StartIndexOffset + lastDisplayIndexBlock.EndIndex - lastDisplayIndexBlock.StartIndex,
            "RealizedBlockList and DisplayIndex list should indicate same number of elements");
    }

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        var children = RealizedChildren;

        ArrangeState arrangeState = new()
        {
            ChildHeight = arrangeSize.Height
        };
        var parentDataGrid = ParentDataGrid;

        /*
         * determine the horizontal offset, cells panel offset and other coordinates used for arrange of children
         */
        if (parentDataGrid != null)
        {
            parentDataGrid.QueueInvalidateCellsPanelHorizontalOffset();
            SetDataGridCellPanelWidth(children, arrangeSize.Width);
            InitializeArrangeState(arrangeState);
        }

        var displayIndexBlockList = RealizedColumnsDisplayIndexBlockList;
        if (displayIndexBlockList != null && displayIndexBlockList.Count > 0)
        {
            var averageColumnWidth = parentDataGrid.InternalColumns.AverageColumnWidth;
            var blockList = RealizedColumnsBlockList;
            Debug_VerifyRealizedIndexCountVsDisplayIndexCount(blockList, displayIndexBlockList);

            // Get realized children not in realized list, so that they dont participate in arrange
            var additionalChildIndices = GetRealizedChildrenNotInBlockList(blockList, children);

            var displayIndexBlockIndex = -1;
            var displayIndexBlock = displayIndexBlockList[++displayIndexBlockIndex];
            var pastLastBlock = false;
            for (int i = 0, count = parentDataGrid.Columns.Count; i < count; i++)
            {
                var realizedChild = InBlockOrNextBlock(displayIndexBlockList, i, ref displayIndexBlockIndex,
                    ref displayIndexBlock, out pastLastBlock);
                if (pastLastBlock) break;

                // Arrange the child if it is realized
                if (realizedChild)
                {
                    var columnIndex = parentDataGrid.ColumnIndexFromDisplayIndex(i);
                    var block = GetRealizedBlockForColumn(blockList, columnIndex);
                    var childIndex = block.StartIndexOffset + columnIndex - block.StartIndex;
                    if (additionalChildIndices != null)
                        for (int j = 0, additionalChildrenCount = additionalChildIndices.Count;
                             j < additionalChildrenCount && additionalChildIndices[j] <= childIndex;
                             j++)
                            childIndex++;

                    ArrangeChild(children[childIndex] as UIElement, i, arrangeState);
                }
                else
                {
                    var column = parentDataGrid.ColumnFromDisplayIndex(i);
                    if (!column.IsVisible) continue;

                    var childSize = GetColumnEstimatedMeasureWidth(column, averageColumnWidth);

                    Debug.Assert(i >= arrangeState.FrozenColumnCount,
                        "Frozen cells should have been realized or not visible");

                    arrangeState.NextNonFrozenCellStart += childSize;
                }
            }

            if (additionalChildIndices != null)
                for (int i = 0, count = additionalChildIndices.Count; i < count; i++)
                {
                    var child = children[additionalChildIndices[i]] as UIElement;
                    child.Arrange(new Rect());
                }
        }

        FinishArrange(arrangeState);

        return arrangeSize;
    }

    private void ArrangeChild(
        UIElement child,
        int displayIndex,
        ArrangeState arrangeState)
    {
        Debug.Assert(child != null, "child cannot be null.");
        var childWidth = 0.0;

        // Determine if this child was clipped in last arrange for the sake of frozen columns
        if (child == _clippedChildForFrozenBehaviour)
        {
            arrangeState.OldClippedChild = child;
            _clippedChildForFrozenBehaviour = null;
        }

        // Width determinition of the child to be arranged. It is
        // display value if available else the ActualWidth
        if (child is IProvideDataGridColumn cell)
        {
            Debug.Assert(cell.Column != null, "column cannot be null.");
            childWidth = cell.Column.Width.DisplayValue;
            if (double.IsNaN(childWidth)) childWidth = cell.Column.ActualWidth;
        }
        else
        {
            childWidth = child.DesiredSize.Width;
        }

        Rect rcChild = new(new Size(childWidth, arrangeState.ChildHeight));

        // Determinition of start point for children to arrange. Lets say the there are 5 columns of which 2 are frozen.
        // If the datagrid is scrolled horizontally. Following is the snapshot of arrange
        /*
         *                                                                                                    *
         *| <Cell3> | <Unarranged space> | <RowHeader> | <Cell1> | <Cell2> | <Right Clip of Cell4> | <Cell5> |*
         *                               |                        <Visible region>                           |*
         */
        if (displayIndex < arrangeState.FrozenColumnCount)
        {
            // For all the frozen children start from the horizontal offset
            // and arrange increamentally
            rcChild.X = arrangeState.NextFrozenCellStart;
            arrangeState.NextFrozenCellStart += childWidth;
            arrangeState.DataGridHorizontalScrollStartX += childWidth;
        }
        else
        {
            // For arranging non frozen children arrange which ever can be arranged
            // from the start to horizontal offset. This would fill out the space left by
            // frozen children. The next one child will be arranged and clipped accordingly past frozen
            // children. The remaining children will arranged in the remaining space.
            if (DoubleUtil.LessThanOrClose(arrangeState.NextNonFrozenCellStart, arrangeState.ViewportStartX))
            {
                if (DoubleUtil.LessThanOrClose(arrangeState.NextNonFrozenCellStart + childWidth,
                        arrangeState.ViewportStartX))
                {
                    rcChild.X = arrangeState.NextNonFrozenCellStart;
                    arrangeState.NextNonFrozenCellStart += childWidth;
                }
                else
                {
                    var cellChoppedWidth = arrangeState.ViewportStartX - arrangeState.NextNonFrozenCellStart;
                    if (DoubleUtil.AreClose(cellChoppedWidth, 0.0))
                    {
                        rcChild.X = arrangeState.NextFrozenCellStart;
                        arrangeState.NextNonFrozenCellStart = arrangeState.NextFrozenCellStart + childWidth;
                    }
                    else
                    {
                        rcChild.X = arrangeState.NextFrozenCellStart - cellChoppedWidth;
                        var clipWidth = childWidth - cellChoppedWidth;
                        arrangeState.NewClippedChild = child;
                        _childClipForFrozenBehavior.Rect = new Rect(cellChoppedWidth, 0, clipWidth, rcChild.Height);
                        arrangeState.NextNonFrozenCellStart = arrangeState.NextFrozenCellStart + clipWidth;
                    }
                }
            }
            else
            {
                rcChild.X = arrangeState.NextNonFrozenCellStart;
                arrangeState.NextNonFrozenCellStart += childWidth;
            }
        }

        child.Arrange(rcChild);
    }

    private static RealizedColumnsBlock GetRealizedBlockForColumn(List<RealizedColumnsBlock> blockList, int columnIndex)
    {
        for (int i = 0, count = blockList.Count; i < count; i++)
        {
            var block = blockList[i];
            if (columnIndex >= block.StartIndex &&
                columnIndex <= block.EndIndex)
                return block;
        }

        return new RealizedColumnsBlock(-1, -1, -1);
    }

    private List<int> GetRealizedChildrenNotInBlockList(List<RealizedColumnsBlock> blockList, IList children)
    {
        var parentDataGrid = ParentDataGrid;
        var lastBlock = blockList[^1];
        var blockElementCount = lastBlock.StartIndexOffset + lastBlock.EndIndex - lastBlock.StartIndex + 1;
        if (children.Count == blockElementCount) return null;

        Debug.Assert(children.Count > blockElementCount,
            "Element count from blocks can't be less than total children count");

        List<int> additionalChildIndices = new();
        if (blockList.Count == 0)
        {
            for (int i = 0, count = children.Count; i < count; i++) additionalChildIndices.Add(i);
        }
        else
        {
            var blockIndex = 0;
            var block = blockList[blockIndex++];

            for (int i = 0, count = children.Count; i < count; i++)
            {
                var columnIndex = i;
                if (children[i] is IProvideDataGridColumn cell)
                    columnIndex = parentDataGrid.Columns.IndexOf(cell.Column);

                if (columnIndex < block.StartIndex)
                {
                    additionalChildIndices.Add(i);
                }
                else if (columnIndex > block.EndIndex)
                {
                    if (blockIndex >= blockList.Count)
                    {
                        for (var j = i; j < count; j++) additionalChildIndices.Add(j);

                        break;
                    }

                    block = blockList[blockIndex++];
                    Debug.Assert(columnIndex <= block.EndIndex, "Missing children for index in block list");

                    if (columnIndex < block.StartIndex) additionalChildIndices.Add(i);
                }
            }
        }

        return additionalChildIndices;
    }

    protected override void OnIsItemsHostChanged(bool oldIsItemsHost, bool newIsItemsHost)
    {
        base.OnIsItemsHostChanged(oldIsItemsHost, newIsItemsHost);

        if (newIsItemsHost)
        {
            var parentPresenter = ParentPresenter;
            if (parentPresenter != null)
                if (parentPresenter.ItemContainerGenerator is IItemContainerGenerator generator &&
                    generator == generator.GetItemContainerGeneratorForPanel(this))
                {
                    if (parentPresenter is DataGridCellsPresenter cellsPresenter)
                    {
                        cellsPresenter.InternalItemsHost = this;
                    }
                    else
                    {
                        var headersPresenter = parentPresenter as DataGridColumnHeadersPresenter;
                        headersPresenter?.InternalItemsHost = this;
                    }
                }
        }
        else
        {
            var parentPresenter = ParentPresenter;
            if (parentPresenter != null)
            {
                if (parentPresenter is DataGridCellsPresenter cellsPresenter)
                {
                    if (cellsPresenter.InternalItemsHost == this) cellsPresenter.InternalItemsHost = null;
                }
                else
                {
                    if (parentPresenter is DataGridColumnHeadersPresenter headersPresenter &&
                        headersPresenter.InternalItemsHost == this) headersPresenter.InternalItemsHost = null;
                }
            }
        }
    }

    private void DetermineVirtualizationState()
    {
        var parentPresenter = ParentPresenter;
        if (parentPresenter != null)
        {
            IsVirtualizing = GetIsVirtualizing(parentPresenter);
            InRecyclingMode = GetVirtualizationMode(parentPresenter) == VirtualizationMode.Recycling;
        }
    }

    private static double GetColumnEstimatedMeasureWidth(DataGridColumn column, double averageColumnWidth)
    {
        if (!column.IsVisible) return 0.0;

        var childMeasureWidth = column.Width.DisplayValue;
        if (double.IsNaN(childMeasureWidth))
        {
            childMeasureWidth = Math.Max(averageColumnWidth, column.MinWidth);
            childMeasureWidth = Math.Min(childMeasureWidth, column.MaxWidth);
        }

        return childMeasureWidth;
    }

    private double GetColumnEstimatedMeasureWidthSum(int startIndex, int endIndex, double averageColumnWidth)
    {
        var measureWidth = 0.0;
        var parentDataGrid = ParentDataGrid;
        for (var i = startIndex; i <= endIndex; i++)
            measureWidth += GetColumnEstimatedMeasureWidth(parentDataGrid.Columns[i], averageColumnWidth);

        return measureWidth;
    }

    private void EnsureRealizedChildren()
    {
        if (IsVirtualizing && InRecyclingMode)
        {
            if (_realizedChildren == null)
            {
                var children = InternalChildren;

                _realizedChildren = new List<UIElement>(children.Count);

                for (var i = 0; i < children.Count; i++) _realizedChildren.Add(children[i]);
            }
        }
        else
        {
            _realizedChildren = null;
        }
    }

    internal double ComputeCellsPanelHorizontalOffset()
    {
        Debug.Assert(ParentDataGrid != null, "ParentDataGrid should not be null");

        var cellsPanelOffset = 0.0;
        var dataGrid = ParentDataGrid;
        var horizontalOffset = dataGrid.HorizontalScrollOffset;
        var scrollViewer = dataGrid.InternalScrollHost;
        if (scrollViewer != null)
            cellsPanelOffset = horizontalOffset + TransformToAncestor(scrollViewer).Transform(new Point()).X;

        return cellsPanelOffset;
    }

    private double GetViewportWidth()
    {
        var availableViewportWidth = 0.0;
        var parentDataGrid = ParentDataGrid;
        if (parentDataGrid != null)
        {
            var scrollContentPresenter = parentDataGrid.InternalScrollContentPresenter;
            if (scrollContentPresenter != null &&
                !scrollContentPresenter.CanContentScroll)
            {
                availableViewportWidth = scrollContentPresenter.ViewportWidth;
            }
            else
            {
                if (parentDataGrid.InternalItemsHost is IScrollInfo scrollInfo)
                    availableViewportWidth = scrollInfo.ViewportWidth;
            }
        }

        var parentRowsPresenter = ParentRowsPresenter;

        if (DoubleUtil.AreClose(availableViewportWidth, 0.0) && parentRowsPresenter != null)
        {
            var rowPresenterAvailableSize = parentRowsPresenter.AvailableSize;
            if (!double.IsNaN(rowPresenterAvailableSize.Width) && !double.IsInfinity(rowPresenterAvailableSize.Width))
                availableViewportWidth = rowPresenterAvailableSize.Width;
            else if (parentDataGrid.IsGrouping) // parentRowsPresenter!=null implies parentDataGrid!=null
                if (DataGridHelper.FindParent<GroupItem>(parentRowsPresenter) is
                    IHierarchicalVirtualizationAndScrollInfo hvsInfo)
                    availableViewportWidth = hvsInfo.Constraints.Viewport.Width;
        }

        return availableViewportWidth;
    }

    protected override void OnItemsChanged(object sender, ItemsChangedEventArgs args)
    {
        base.OnItemsChanged(sender, args);

        switch (args.Action)
        {
            case NotifyCollectionChangedAction.Remove:
                OnItemsRemove(args);
                break;

            case NotifyCollectionChangedAction.Replace:
                OnItemsReplace(args);
                break;

            case NotifyCollectionChangedAction.Move:
                OnItemsMove(args);
                break;

            case NotifyCollectionChangedAction.Reset:
                break;
        }
    }

    private void OnItemsRemove(ItemsChangedEventArgs args)
    {
        RemoveChildRange(args.Position, args.ItemCount, args.ItemUICount);
    }

    private void OnItemsReplace(ItemsChangedEventArgs args)
    {
        RemoveChildRange(args.Position, args.ItemCount, args.ItemUICount);
    }

    private void OnItemsMove(ItemsChangedEventArgs args)
    {
        RemoveChildRange(args.OldPosition, args.ItemCount, args.ItemUICount);
    }

    private void RemoveChildRange(GeneratorPosition position, int itemCount, int itemUICount)
    {
        if (IsItemsHost)
        {
            var children = InternalChildren;
            var pos = position.Index;
            if (position.Offset > 0)
                // An item is being removed after the one at the index
                pos++;

            if (pos < children.Count)
            {
                Debug.Assert(itemCount == itemUICount || itemUICount == 0,
                    "Both ItemUICount and ItemCount should be equal or ItemUICount should be 0.");
                if (itemUICount > 0)
                {
                    RemoveInternalChildRange(pos, itemUICount);

                    if (IsVirtualizing && InRecyclingMode)
                        // No need to call EnsureRealizedChildren because at this point it is expected that
                        // the _realizedChildren collection is already initialized (because of previous measures).
                        _realizedChildren.RemoveRange(pos, itemUICount);
                }
            }
        }
    }

    protected override void OnClearChildren()
    {
        base.OnClearChildren();
        _realizedChildren = null;
    }

    internal void InternalBringIndexIntoView(int index)
    {
        BringIndexIntoView(index);
    }

    protected internal override void BringIndexIntoView(int index)
    {
        var parentDataGrid = ParentDataGrid;

        if (parentDataGrid == null)
        {
            base.BringIndexIntoView(index);
            return;
        }

        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, parentDataGrid.Columns.Count);

        // if the column widths aren't known, try again when they are
        if (parentDataGrid.InternalColumns.ColumnWidthsComputationPending)
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Render, (Action<int>)RetryBringIndexIntoView, index);
            return;
        }

        var scrollContentPresenter = parentDataGrid.InternalScrollContentPresenter;
        IScrollInfo scrollInfo = null;
        if (scrollContentPresenter != null &&
            !scrollContentPresenter.CanContentScroll)
        {
            scrollInfo = scrollContentPresenter;
        }
        else
        {
            var scrollViewer = parentDataGrid.InternalScrollHost;
            if (scrollViewer != null) scrollInfo = scrollViewer.ScrollInfo;
        }

        if (scrollInfo == null)
        {
            base.BringIndexIntoView(index);
            return;
        }

        var wasMeasureDirty = MeasureDirty; //see comment below
        var needRetry = wasMeasureDirty;
        var newHorizontalOffset = 0.0;
        var oldHorizontalOffset = parentDataGrid.HorizontalScrollOffset;
        while (!IsChildInView(index, out newHorizontalOffset) &&
               !DoubleUtil.AreClose(oldHorizontalOffset, newHorizontalOffset))
        {
            needRetry = true;
            scrollInfo.SetHorizontalOffset(newHorizontalOffset);
            UpdateLayout();
            oldHorizontalOffset = newHorizontalOffset;
        }

        // although the loop brings the desired column into view, the column
        // widths might change due to deferred data binding, which can push
        // the desired column out of view again.  To mitigate this, try
        // again after deferred bindings run (at Loaded priority)
        if (parentDataGrid.RetryBringColumnIntoView(needRetry))
        {
            var priority = wasMeasureDirty ? DispatcherPriority.Background : DispatcherPriority.Loaded;
            Dispatcher.BeginInvoke(priority, (Action<int>)RetryBringIndexIntoView, index);

            // The idea is to run deferred bindings, already posted at
            // Loaded priority.  This may add content to a cell, causing a
            // layout request (at Render).  During UpdateLayout, the columns may
            // get new widths.  By the time we retry this method (at Loaded),
            // we'll see the new widths.
            //   But there's a subtle flaw.  MediaContext owns the task responsible
            // for calling UpdateLayout.  It demotes this task from Render to
            // Input priority when it hasn't seen Input in a while - see
            // MediaContext.ScheduleNextRenderOp.  If this happens,
            // the retry (at Loaded) will happen before the UpdateLayout (now at Input)
            // and we won't see the new widths.  [This flaw was very difficult to
            // diagnose, as it tended to go away when you set breakpoints or
            // tracepoints.  It's quite sensitive to timing.]
            //   To mitigate this, mark this panel as MeasureDirty.  Then during the
            // retry, check if MeasureDirty is still true;  if so, UpdateLayout
            // was demoted and we should reschedule the retry.  But this time
            // use Background priority, to let the UpdateLayout happen.
            //   This results in some flicker - the DataGrid redraws once with
            // the old column widths, and again with the new.  But that's the
            // best we can do given the arcane behavior of the layout system.
            InvalidateMeasure();
        }
    }

    private void RetryBringIndexIntoView(int index)
    {
        // if the app has changed the column collection since the retry was posted,
        // don't throw - just ignore it
        var parentDataGrid = ParentDataGrid;
        if (parentDataGrid != null && 0 <= index && index < parentDataGrid.Columns.Count) BringIndexIntoView(index);
    }

    private bool IsChildInView(int index, out double newHorizontalOffset)
    {
        var parentDataGrid = ParentDataGrid;
        var horizontalOffset = parentDataGrid.HorizontalScrollOffset;
        newHorizontalOffset = horizontalOffset;

        var averageColumnWidth = parentDataGrid.InternalColumns.AverageColumnWidth;
        var frozenColumnCount = parentDataGrid.FrozenColumnCount;

        var cellsPanelOffset = parentDataGrid.CellsPanelHorizontalOffset;
        var availableViewportWidth = GetViewportWidth();
        var nextFrozenCellStart = horizontalOffset; // indicates the start position for next frozen cell
        var nextNonFrozenCellStart = -cellsPanelOffset; // indicates the start position for next non-frozen cell
        var viewportStartX =
            horizontalOffset -
            cellsPanelOffset; // indicates the start of viewport with respect to coordinate system of cell panel

        var displayIndex = Columns[index].DisplayIndex;
        var columnStart = 0.0;
        var columnEnd = 0.0;

        // Determine the start and end position of the concerned column in horizontal direction
        for (var i = 0; i <= displayIndex; i++)
        {
            var column = parentDataGrid.ColumnFromDisplayIndex(i);
            if (!column.IsVisible) continue;

            var columnWidth = GetColumnEstimatedMeasureWidth(column, averageColumnWidth);

            if (i < frozenColumnCount)
            {
                columnStart = nextFrozenCellStart;
                columnEnd = columnStart + columnWidth;
                nextFrozenCellStart += columnWidth;
            }
            else
            {
                if (DoubleUtil.LessThanOrClose(nextNonFrozenCellStart, viewportStartX))
                {
                    if (DoubleUtil.LessThanOrClose(nextNonFrozenCellStart + columnWidth, viewportStartX))
                    {
                        columnStart = nextNonFrozenCellStart;
                        columnEnd = columnStart + columnWidth;
                        nextNonFrozenCellStart += columnWidth;
                    }
                    else
                    {
                        columnStart = nextFrozenCellStart;
                        var cellChoppedWidth = viewportStartX - nextNonFrozenCellStart;
                        if (DoubleUtil.AreClose(cellChoppedWidth, 0.0))
                        {
                            columnEnd = columnStart + columnWidth;
                            nextNonFrozenCellStart = nextFrozenCellStart + columnWidth;
                        }
                        else
                        {
                            // If the concerned child is clipped for the sake of frozen columns
                            // then bring the start of child into view
                            var clipWidth = columnWidth - cellChoppedWidth;
                            columnEnd = columnStart + clipWidth;
                            nextNonFrozenCellStart = nextFrozenCellStart + clipWidth;
                            if (i == displayIndex)
                            {
                                newHorizontalOffset = horizontalOffset - cellChoppedWidth;
                                return false;
                            }
                        }
                    }
                }
                else
                {
                    columnStart = nextNonFrozenCellStart;
                    columnEnd = columnStart + columnWidth;
                    nextNonFrozenCellStart += columnWidth;
                }
            }
        }

        var viewportEndX = viewportStartX + availableViewportWidth;
        if (DoubleUtil.LessThan(columnStart, viewportStartX))
        {
            newHorizontalOffset = columnStart + cellsPanelOffset;
        }
        else if (DoubleUtil.GreaterThan(columnEnd, viewportEndX))
        {
            var offsetChange = columnEnd - viewportEndX;

            if (displayIndex < frozenColumnCount) nextFrozenCellStart -= columnEnd - columnStart;

            if (DoubleUtil.LessThan(columnStart - offsetChange, nextFrozenCellStart))
                offsetChange = columnStart - nextFrozenCellStart;

            if (DoubleUtil.AreClose(offsetChange, 0.0)) return true;

            newHorizontalOffset = horizontalOffset + offsetChange;
        }
        else
        {
            return true;
        }

        return false;
    }


    internal Geometry GetFrozenClipForChild(UIElement child)
    {
        if (child == _clippedChildForFrozenBehaviour) return _childClipForFrozenBehavior;

        return null;
    }


    private class ArrangeState
    {
        public ArrangeState()
        {
            FrozenColumnCount = 0;
            ChildHeight = 0.0;
            NextFrozenCellStart = 0.0;
            NextNonFrozenCellStart = 0.0;
            ViewportStartX = 0.0;
            DataGridHorizontalScrollStartX = 0.0;
            OldClippedChild = null;
            NewClippedChild = null;
        }

        public int FrozenColumnCount { get; set; }

        public double ChildHeight { get; set; }

        public double NextFrozenCellStart { get; set; }

        public double NextNonFrozenCellStart { get; set; }

        public double ViewportStartX { get; set; }

        public double DataGridHorizontalScrollStartX { get; set; }

        public UIElement OldClippedChild { get; set; }

        public UIElement NewClippedChild { get; set; }
    }
}