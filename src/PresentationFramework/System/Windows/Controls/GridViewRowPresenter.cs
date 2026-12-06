// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections.Specialized;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using MS.Internal;
// NotifyCollectionChangedAction
// GridViewRowPresenterBase
// BindingBase

// DoubleUtil


namespace System.Windows.Controls;

public class GridViewRowPresenter : GridViewRowPresenterBase
{
    // Any change in Content properties affectes layout measurement since
    // a new template may be used. On measurement,
    // ApplyTemplate will be invoked leading to possible application
    // of a new template.
    public static readonly DependencyProperty ContentProperty =
        ContentControl.ContentProperty.AddOwner(
            typeof(GridViewRowPresenter),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.AffectsMeasure,
                OnContentChanged));

    private static readonly Thickness _defalutCellMargin = new(6, 0, 6, 0);
    private bool _isOnCurrentPage;
    private bool _isOnCurrentPageValid;
    private Type _oldContentType;
    private FrameworkElement _viewItem;

    private FrameworkElement _viewPort;
    private bool _viewPortValid;

    public object Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    // Used in UIAutomation
    // Return the actual cells array (If user reorder column, the cell in InternalChildren isn't in the correct order)
    internal List<UIElement> ActualCells
    {
        get
        {
            List<UIElement> list = new();
            var columns = Columns;
            if (columns != null)
            {
                var children = InternalChildren;
                var indexList = columns.IndexList;

                if (children.Count == columns.Count)
                    for (int i = 0, count = columns.Count; i < count; ++i)
                    {
                        var cell = children[indexList[i]];
                        if (cell != null) list.Add(cell);
                    }
            }

            return list;
        }
    }


    // if RowPresenter is not 'real' visible, it should not participating in measuring column width
    // NOTE: IsVisible is force-inheriting parent's value, that's why we pick IsVisible instead of Visibility
    //       e.g. if RowPresenter's parent is hidden/collapsed (e.g. in ListTreeView),
    //            then RowPresenter.Visiblity = Visible, but RowPresenter.IsVisible = false
    private bool IsOnCurrentPage
    {
        get
        {
            if (!_isOnCurrentPageValid)
            {
                _isOnCurrentPage = IsVisible && CheckVisibleOnCurrentPage();
                _isOnCurrentPageValid = true;
            }

            return _isOnCurrentPage;
        }
    }


    public override string ToString()
    {
        return SR.Format(SR.ToStringFormatString_GridViewRowPresenter,
            GetType(),
            Content != null ? Content.ToString() : string.Empty,
            Columns != null ? Columns.Count : 0);
    }

    private static void OnContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var gvrp = (GridViewRowPresenter)d;

        //
        // If the old and new value have the same type then we can save a lot of perf by
        // keeping the existing ContentPresenters
        //

        var oldType = e.OldValue?.GetType();
        var newType = e.NewValue?.GetType();

        // DisconnectedItem doesn't count as a real type change
        if (e.NewValue == BindingExpressionBase.DisconnectedItem)
        {
            gvrp._oldContentType = oldType;
            newType = oldType;
        }
        else if (e.OldValue == BindingExpressionBase.DisconnectedItem)
        {
            oldType = gvrp._oldContentType;
        }

        if (oldType != newType)
            gvrp.NeedUpdateVisualTree = true;
        else
            gvrp.UpdateCells();
    }


    protected override Size MeasureOverride(Size constraint)
    {
        var columns = Columns;
        if (columns == null) return new Size();

        var children = InternalChildren;
        var maxHeight = 0.0; // Max height of children.
        var accumulatedWidth = 0.0; // Total width consumed by children.
        var constraintHeight = constraint.Height;
        var desiredWidthListEnsured = false;

        foreach (var column in columns)
        {
            var child = children[column.ActualIndex];
            if (child == null) continue;

            var childConstraintWidth = Math.Max(0.0, constraint.Width - accumulatedWidth);

            if (column.State is ColumnMeasureState.Init
                or ColumnMeasureState.Headered)
            {
                if (!desiredWidthListEnsured)
                {
                    EnsureDesiredWidthList();
                    LayoutUpdated += OnLayoutUpdated;
                    desiredWidthListEnsured = true;
                }

                // Measure child.
                child.Measure(new Size(childConstraintWidth, constraintHeight));

                // As long as this is the first round of measure that has data participate
                // the width should be ensured
                // only element on current page paticipates in calculating the shared width
                if (IsOnCurrentPage) column.EnsureWidth(child.DesiredSize.Width);

                DesiredWidthList[column.ActualIndex] = column.DesiredWidth;

                accumulatedWidth += column.DesiredWidth;
            }
            else if (column.State == ColumnMeasureState.Data)
            {
                childConstraintWidth = Math.Min(childConstraintWidth, column.DesiredWidth);

                child.Measure(new Size(childConstraintWidth, constraintHeight));

                accumulatedWidth += column.DesiredWidth;
            }
            else // ColumnMeasureState.SpecificWidth
            {
                childConstraintWidth = Math.Min(childConstraintWidth, column.Width);

                child.Measure(new Size(childConstraintWidth, constraintHeight));

                accumulatedWidth += column.Width;
            }

            maxHeight = Math.Max(maxHeight, child.DesiredSize.Height);
        }

        // Reset this flag so that we will re-caculate it on every measure.
        _isOnCurrentPageValid = false;

        // reserve space for dummy header next to the last column
        accumulatedWidth += c_PaddingHeaderMinWidth;

        return new Size(accumulatedWidth, maxHeight);
    }

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        var columns = Columns;
        if (columns == null) return arrangeSize;

        var children = InternalChildren;

        var accumulatedWidth = 0.0;
        var remainingWidth = arrangeSize.Width;

        foreach (var column in columns)
        {
            var child = children[column.ActualIndex];
            if (child == null) continue;

            // has a given value or 'auto'
            var childArrangeWidth = Math.Min(remainingWidth,
                column.State == ColumnMeasureState.SpecificWidth ? column.Width : column.DesiredWidth);

            child.Arrange(new Rect(accumulatedWidth, 0, childArrangeWidth, arrangeSize.Height));

            remainingWidth -= childArrangeWidth;
            accumulatedWidth += childArrangeWidth;
        }

        return arrangeSize;
    }


    internal override void OnPreApplyTemplate()
    {
        // +-- GridViewRowPresenter ------------------------------------+
        // |                                                            |
        // |  +- CtPstr1 ---+   +- CtPstr2 ---+   +- CtPstr3 ---+       |
        // |  |             |   |             |   |             |  ...  |
        // |  +-------------+   +-------------+   +-------------+       |
        // +------------------------------------------------------------+

        base.OnPreApplyTemplate();

        if (NeedUpdateVisualTree)
        {
            InternalChildren.Clear();

            // build the whole collection from draft.
            var columns = Columns;
            if (columns != null)
                foreach (var column in columns.ColumnCollection)
                    InternalChildren.AddInternal(CreateCell(column));

            NeedUpdateVisualTree = false;
        }

        // invalidate viewPort cache
        _viewPortValid = false;
    }

    internal override void OnColumnPropertyChanged(GridViewColumn column, string propertyName)
    {
        Debug.Assert(column != null);
        int index;

        // ActualWidth change is a noise to RowPresenter, so filter it out.
        // Note-on-perf: ActualWidth property change of will fire N x M times
        // on every start up. (N: number of column with Width set to 'auto',
        // M: number of visible items)
        if (GridViewColumn.c_ActualWidthName.Equals(propertyName)) return;

        // Width is the #1 property that will be changed frequently. The others
        // (DisplayMemberBinding/CellTemplate/Selector) are not.

        if ((index = column.ActualIndex) >= 0 && index < InternalChildren.Count)
        {
            if (GridViewColumn.WidthProperty.Name.Equals(propertyName))
            {
                InvalidateMeasure();
            }

            // Priority: DisplayMemberBinding > CellTemplate > CellTemplateSelector
            else if (GridViewColumn.c_DisplayMemberBindingName.Equals(propertyName))
            {
                if (InternalChildren[index] is FrameworkElement cell)
                {
                    var binding = column.DisplayMemberBinding;
                    if (binding != null && cell is TextBlock)
                        cell.SetBinding(TextBlock.TextProperty, binding);
                    else
                        RenewCell(index, column);
                }
            }
            else
            {
                if (InternalChildren[index] is ContentPresenter cp)
                {
                    if (GridViewColumn.CellTemplateProperty.Name.Equals(propertyName))
                    {
                        DataTemplate dt;
                        if ((dt = column.CellTemplate) == null)
                            cp.ClearValue(ContentControl.ContentTemplateProperty);
                        else
                            cp.ContentTemplate = dt;
                    }

                    else if (GridViewColumn.CellTemplateSelectorProperty.Name.Equals(propertyName))
                    {
                        DataTemplateSelector dts;
                        if ((dts = column.CellTemplateSelector) == null)
                            cp.ClearValue(ContentControl.ContentTemplateSelectorProperty);
                        else
                            cp.ContentTemplateSelector = dts;
                    }
                }
            }
        }
    }

    internal override void OnColumnCollectionChanged(GridViewColumnCollectionChangedEventArgs e)
    {
        base.OnColumnCollectionChanged(e);

        if (e.Action == NotifyCollectionChangedAction.Move)
        {
            InvalidateArrange();
        }
        else
        {
            switch (e.Action)
            {
                case NotifyCollectionChangedAction.Add:
                    // New child will always be appended to the very last, no matter it
                    // is actually add via 'Insert' or just 'Add'.
                    InternalChildren.AddInternal(CreateCell((GridViewColumn)e.NewItems[0]));
                    break;

                case NotifyCollectionChangedAction.Remove:
                    InternalChildren.RemoveAt(e.ActualIndex);
                    break;

                case NotifyCollectionChangedAction.Replace:
                    InternalChildren.RemoveAt(e.ActualIndex);
                    InternalChildren.AddInternal(CreateCell((GridViewColumn)e.NewItems[0]));
                    break;

                case NotifyCollectionChangedAction.Reset:
                    InternalChildren.Clear();
                    break;
            }

            InvalidateMeasure();
        }
    }


    private void FindViewPort()
    {
        // assume GridViewRowPresenter is in Item's template
        _viewItem = TemplatedParent as FrameworkElement;

        if (_viewItem != null)
            if (ItemsControl.ItemsControlFromItemContainer(_viewItem) is ItemsControl itemsControl)
                if (itemsControl.ScrollHost is ScrollViewer scrollViewer)
                    // check if Virtualizing Panel do works
                    if (itemsControl.ItemsHost is VirtualizingPanel &&
                        scrollViewer.CanContentScroll)
                    {
                        // find the 'PART_ScrollContentPresenter' in GridViewScrollViewer
                        _viewPort =
                            scrollViewer.GetTemplateChild(ScrollViewer.ScrollContentPresenterTemplateName) as
                                FrameworkElement;

                        // in case GridViewScrollViewer is re-styled, say, cannot find PART_ScrollContentPresenter
                        _viewPort ??= scrollViewer;
                    }
    }

    private bool CheckVisibleOnCurrentPage()
    {
        if (!_viewPortValid) FindViewPort();

        var result = true;

        if (_viewItem != null && _viewPort != null)
        {
            Rect viewPortBounds = new(new Point(), _viewPort.RenderSize);
            Rect itemBounds = new(new Point(), _viewItem.RenderSize);
            itemBounds = _viewItem.TransformToAncestor(_viewPort).TransformBounds(itemBounds);

            // check if item bounds falls in view port bounds (in height)
            result = CheckContains(viewPortBounds, itemBounds);
        }

        return result;
    }

    private bool CheckContains(Rect container, Rect element)
    {
        // Check if ANY part of the element reside in container
        // return true if and only if (either case)
        //
        // +-------------------------------------------+
        // +  #================================#       +
        // +--#--------------------------------#-------+
        //    #                                #
        //    #                                #
        // +--#--------------------------------#-------+
        // +  #                                #       +
        // +--#--------------------------------#-------+
        //    #                                #
        //    #                                #
        // +--#--------------------------------#-------+
        // +  #================================#       +
        // +-------------------------------------------+

        // The tolerance here is to make sure at least 2 pixels are inside container
        const double tolerance = 2.0;

        return (CheckIsPointBetween(container, element.Top) && CheckIsPointBetween(container, element.Bottom)) ||
               CheckIsPointBetween(element, container.Top + tolerance) ||
               CheckIsPointBetween(element, container.Bottom - tolerance);
    }

    private bool CheckIsPointBetween(Rect rect, double pointY)
    {
        // return rect.Top <= pointY <= rect.Bottom
        return DoubleUtil.LessThanOrClose(rect.Top, pointY) &&
               DoubleUtil.LessThanOrClose(pointY, rect.Bottom);
    }

    private void OnLayoutUpdated(object sender, EventArgs e)
    {
        var desiredWidthChanged = false; // whether the shared minimum width has been changed since last layout

        var columns = Columns;
        if (columns != null)
            foreach (var column in columns)
                if (column.State != ColumnMeasureState.SpecificWidth)
                {
                    column.State = ColumnMeasureState.Data;

                    if (DesiredWidthList == null || column.ActualIndex >= DesiredWidthList.Count)
                    {
                        // How can this happen?
                        // Between the last measure was called and this update is called, there can be a
                        // change done to the ColumnCollection and result in DesiredWidthList out of sync
                        // with the columnn collection. What can we do is end this call asap and the next
                        // measure will fix it.
                        desiredWidthChanged = true;
                        break;
                    }

                    if (!DoubleUtil.AreClose(column.DesiredWidth, DesiredWidthList[column.ActualIndex]))
                    {
                        // Update the record because collection operation latter on might
                        // need to verified this list again, e.g. insert an 'auto'
                        // column, so that we won't trigger unnecessary update due to
                        // inconsistency of this column.
                        DesiredWidthList[column.ActualIndex] = column.DesiredWidth;

                        desiredWidthChanged = true;
                    }
                }

        if (desiredWidthChanged) InvalidateMeasure();

        LayoutUpdated -= OnLayoutUpdated;
    }

    private FrameworkElement CreateCell(GridViewColumn column)
    {
        Debug.Assert(column != null, "column shouldn't be null");

        FrameworkElement cell;
        BindingBase binding;

        // Priority: DisplayMemberBinding > CellTemplate > CellTemplateSelector

        if ((binding = column.DisplayMemberBinding) != null)
        {
            cell = new TextBlock
            {
                // Needed this. Otherwise can't size to content at startup time.
                // The reason is cell.Text is empty after the first round of measure.
                DataContext = Content
            };

            cell.SetBinding(TextBlock.TextProperty, binding);
        }
        else
        {
            ContentPresenter cp = new()
            {
                Content = Content
            };

            DataTemplate dt;
            DataTemplateSelector dts;
            if ((dt = column.CellTemplate) != null) cp.ContentTemplate = dt;
            if ((dts = column.CellTemplateSelector) != null) cp.ContentTemplateSelector = dts;

            cell = cp;
        }

        // copy alignment properties from ListViewItem
        // for perf reason, not use binding here
        if (TemplatedParent is ContentControl parent)
        {
            cell.VerticalAlignment = parent.VerticalContentAlignment;
            cell.HorizontalAlignment = parent.HorizontalContentAlignment;
        }

        cell.Margin = _defalutCellMargin;

        return cell;
    }

    private void RenewCell(int index, GridViewColumn column)
    {
        InternalChildren.RemoveAt(index);
        InternalChildren.Insert(index, CreateCell(column));
    }


    private void UpdateCells()
    {
        ContentPresenter cellAsCP;
        FrameworkElement cell;
        var children = InternalChildren;

        for (var i = 0; i < children.Count; i++)
        {
            cell = (FrameworkElement)children[i];

            if ((cellAsCP = cell as ContentPresenter) != null)
            {
                cellAsCP.Content = Content;
            }
            else
            {
                Debug.Assert(cell is TextBlock, "cells are either TextBlocks or ContentPresenters");
                cell.DataContext = Content;
            }

            if (TemplatedParent is ContentControl parent)
            {
                cell.VerticalAlignment = parent.VerticalContentAlignment;
                cell.HorizontalAlignment = parent.HorizontalContentAlignment;
            }
        }
    }
}