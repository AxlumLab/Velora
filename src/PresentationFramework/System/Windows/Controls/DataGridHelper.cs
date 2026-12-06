// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using MS.Internal;

namespace System.Windows.Controls;

internal static class DataGridHelper
{
    private const char _escapeChar = '\u001b';

    private static readonly ConditionalWeakTable<DependencyObject, Dictionary<DependencyProperty, bool>>
        _propertyTransferEnabledMap = new();

    private static readonly DependencyProperty FlowDirectionCacheProperty =
        DependencyProperty.Register("FlowDirectionCache", typeof(FlowDirection), typeof(DataGridHelper));

    // Common code for drawing GridLines.  Shared by DataGridDetailsPresenter, DataGridCellsPresenter, and Cell

    public static Size SubtractFromSize(Size size, double thickness, bool height)
    {
        if (height) return new Size(size.Width, Math.Max(0.0, size.Height - thickness));

        return new Size(Math.Max(0.0, size.Width - thickness), size.Height);
    }

    public static bool IsGridLineVisible(DataGrid dataGrid, bool isHorizontal)
    {
        if (dataGrid != null)
        {
            var visibility = dataGrid.GridLinesVisibility;

            switch (visibility)
            {
                case DataGridGridLinesVisibility.All:
                    return true;
                case DataGridGridLinesVisibility.Horizontal:
                    return isHorizontal;
                case DataGridGridLinesVisibility.None:
                    return false;
                case DataGridGridLinesVisibility.Vertical:
                    return !isHorizontal;
            }
        }

        return false;
    }


    public static bool ShouldNotifyCells(DataGridNotificationTarget target)
    {
        return TestTarget(target, DataGridNotificationTarget.Cells);
    }

    public static bool ShouldNotifyCellsPresenter(DataGridNotificationTarget target)
    {
        return TestTarget(target, DataGridNotificationTarget.CellsPresenter);
    }

    public static bool ShouldNotifyColumns(DataGridNotificationTarget target)
    {
        return TestTarget(target, DataGridNotificationTarget.Columns);
    }

    public static bool ShouldNotifyColumnHeaders(DataGridNotificationTarget target)
    {
        return TestTarget(target, DataGridNotificationTarget.ColumnHeaders);
    }

    public static bool ShouldNotifyColumnHeadersPresenter(DataGridNotificationTarget target)
    {
        return TestTarget(target, DataGridNotificationTarget.ColumnHeadersPresenter);
    }

    public static bool ShouldNotifyColumnCollection(DataGridNotificationTarget target)
    {
        return TestTarget(target, DataGridNotificationTarget.ColumnCollection);
    }

    public static bool ShouldNotifyDataGrid(DataGridNotificationTarget target)
    {
        return TestTarget(target, DataGridNotificationTarget.DataGrid);
    }

    public static bool ShouldNotifyDetailsPresenter(DataGridNotificationTarget target)
    {
        return TestTarget(target, DataGridNotificationTarget.DetailsPresenter);
    }

    public static bool ShouldRefreshCellContent(DataGridNotificationTarget target)
    {
        return TestTarget(target, DataGridNotificationTarget.RefreshCellContent);
    }

    public static bool ShouldNotifyRowHeaders(DataGridNotificationTarget target)
    {
        return TestTarget(target, DataGridNotificationTarget.RowHeaders);
    }

    public static bool ShouldNotifyRows(DataGridNotificationTarget target)
    {
        return TestTarget(target, DataGridNotificationTarget.Rows);
    }

    public static bool ShouldNotifyRowSubtree(DataGridNotificationTarget target)
    {
        var value =
            DataGridNotificationTarget.Rows |
            DataGridNotificationTarget.RowHeaders |
            DataGridNotificationTarget.CellsPresenter |
            DataGridNotificationTarget.Cells |
            DataGridNotificationTarget.RefreshCellContent |
            DataGridNotificationTarget.DetailsPresenter;

        return TestTarget(target, value);
    }

    private static bool TestTarget(DataGridNotificationTarget target, DataGridNotificationTarget value)
    {
        return (target & value) != 0;
    }


    public static T FindParent<T>(FrameworkElement element) where T : FrameworkElement
    {
        var parent = element.TemplatedParent as FrameworkElement;

        while (parent != null)
        {
            if (parent is T correctlyTyped) return correctlyTyped;

            parent = parent.TemplatedParent as FrameworkElement;
        }

        return null;
    }

    public static T FindVisualParent<T>(UIElement element) where T : UIElement
    {
        var parent = element;
        while (parent != null)
        {
            if (parent is T correctlyTyped) return correctlyTyped;

            parent = VisualTreeHelper.GetParent(parent) as UIElement;
        }

        return null;
    }

    public static bool TreeHasFocusAndTabStop(DependencyObject element)
    {
        if (element == null) return false;

        if (element is UIElement uielement)
        {
            if (uielement.Focusable && KeyboardNavigation.GetIsTabStop(uielement)) return true;
        }
        else
        {
            if (element is ContentElement contentElement && contentElement.Focusable &&
                KeyboardNavigation.GetIsTabStop(contentElement)) return true;
        }

        var childCount = VisualTreeHelper.GetChildrenCount(element);
        for (var i = 0; i < childCount; i++)
        {
            var child = VisualTreeHelper.GetChild(element, i);
            if (TreeHasFocusAndTabStop(child)) return true;
        }

        return false;
    }


    public static void OnColumnWidthChanged(IProvideDataGridColumn cell, DependencyPropertyChangedEventArgs e)
    {
        Debug.Assert(cell is DataGridCell or DataGridColumnHeader,
            "provideColumn should be one of the cell or header containers.");

        var element = (UIElement)cell;
        var column = cell.Column;
        var isColumnHeader = cell is DataGridColumnHeader;

        if (column != null)
        {
            // determine the desired value of width for auto kind columns
            var width = column.Width;
            if (width.IsAuto ||
                (!isColumnHeader && width.IsSizeToCells) ||
                (isColumnHeader && width.IsSizeToHeader))
            {
                var oldWidth = (DataGridLength)e.OldValue;
                var desiredWidth = 0.0;
                if (oldWidth.UnitType != width.UnitType)
                {
                    var constraintWidth = column.GetConstraintWidth(isColumnHeader);
                    if (!DoubleUtil.AreClose(element.DesiredSize.Width, constraintWidth))
                    {
                        element.InvalidateMeasure();
                        element.Measure(new Size(constraintWidth, double.PositiveInfinity));
                    }

                    desiredWidth = element.DesiredSize.Width;
                }
                else
                {
                    desiredWidth = oldWidth.DesiredValue;
                }

                if (double.IsNaN(width.DesiredValue) ||
                    DoubleUtil.LessThan(width.DesiredValue, desiredWidth))
                    column.SetWidthInternal(new DataGridLength(width.Value, width.UnitType, desiredWidth,
                        width.DisplayValue));
            }
        }
    }

    public static Geometry GetFrozenClipForCell(IProvideDataGridColumn cell)
    {
        var panel = GetParentPanelForCell(cell);
        if (panel != null) return panel.GetFrozenClipForChild((UIElement)cell);

        return null;
    }

    public static DataGridCellsPanel GetParentPanelForCell(IProvideDataGridColumn cell)
    {
        Debug.Assert(cell is DataGridCell or DataGridColumnHeader,
            "provideColumn should be one of the cell or header containers.");

        var element = (UIElement)cell;
        return VisualTreeHelper.GetParent(element) as DataGridCellsPanel;
    }

    public static double GetParentCellsPanelHorizontalOffset(IProvideDataGridColumn cell)
    {
        var panel = GetParentPanelForCell(cell);
        if (panel != null) return panel.ComputeCellsPanelHorizontalOffset();

        return 0.0;
    }


    public static bool IsDefaultValue(DependencyObject d, DependencyProperty dp)
    {
        return DependencyPropertyHelper.GetValueSource(d, dp).BaseValueSource == BaseValueSource.Default;
    }

    public static object GetCoercedTransferPropertyValue(
        DependencyObject baseObject,
        object baseValue,
        DependencyProperty baseProperty,
        DependencyObject parentObject,
        DependencyProperty parentProperty)
    {
        return GetCoercedTransferPropertyValue(
            baseObject,
            baseValue,
            baseProperty,
            parentObject,
            parentProperty,
            null,
            null);
    }

    public static object GetCoercedTransferPropertyValue(
        DependencyObject baseObject,
        object baseValue,
        DependencyProperty baseProperty,
        DependencyObject parentObject,
        DependencyProperty parentProperty,
        DependencyObject grandParentObject,
        DependencyProperty grandParentProperty)
    {
        // Transfer Property Coercion rules:
        //
        // Determine if this is a 'Transfer Property Coercion'.  If so:
        //   We can safely get the BaseValueSource because the property change originated from another
        //   property, and thus this BaseValueSource wont be stale.
        //   Pick a value to use based on who has the greatest BaseValueSource
        // If not a 'Transfer Property Coercion', simply return baseValue.  This will cause a property change if the value changes, which
        // will trigger a 'Transfer Property Coercion', and we will no longer have a stale BaseValueSource
        var coercedValue = baseValue;

        if (IsPropertyTransferEnabled(baseObject, baseProperty))
        {
            var propertySource = DependencyPropertyHelper.GetValueSource(baseObject, baseProperty);
            var maxBaseValueSource = propertySource.BaseValueSource;

            if (parentObject != null)
            {
                var parentPropertySource = DependencyPropertyHelper.GetValueSource(parentObject, parentProperty);

                if (parentPropertySource.BaseValueSource > maxBaseValueSource)
                {
                    coercedValue = parentObject.GetValue(parentProperty);
                    maxBaseValueSource = parentPropertySource.BaseValueSource;
                }
            }

            if (grandParentObject != null)
            {
                var grandParentPropertySource =
                    DependencyPropertyHelper.GetValueSource(grandParentObject, grandParentProperty);

                if (grandParentPropertySource.BaseValueSource > maxBaseValueSource)
                {
                    coercedValue = grandParentObject.GetValue(grandParentProperty);
                    maxBaseValueSource = grandParentPropertySource.BaseValueSource;
                }
            }
        }

        return coercedValue;
    }

    public static void TransferProperty(DependencyObject d, DependencyProperty p)
    {
        var transferEnabledMap = GetPropertyTransferEnabledMapForObject(d);
        transferEnabledMap[p] = true;
        d.CoerceValue(p);
        transferEnabledMap[p] = false;
    }

    private static Dictionary<DependencyProperty, bool> GetPropertyTransferEnabledMapForObject(DependencyObject d)
    {
        if (!_propertyTransferEnabledMap.TryGetValue(d, out var propertyTransferEnabledForObject))
        {
            propertyTransferEnabledForObject = new Dictionary<DependencyProperty, bool>();
            _propertyTransferEnabledMap.Add(d, propertyTransferEnabledForObject);
        }

        return propertyTransferEnabledForObject;
    }

    internal static bool IsPropertyTransferEnabled(DependencyObject d, DependencyProperty p)
    {
        if (_propertyTransferEnabledMap.TryGetValue(d, out var propertyTransferEnabledForObject))
            if (propertyTransferEnabledForObject.TryGetValue(p, out var isPropertyTransferEnabled))
                return isPropertyTransferEnabled;

        return false;
    }


    internal static bool IsOneWay(BindingBase bindingBase)
    {
        if (bindingBase == null) return false;

        // If it is a standard Binding, then check if it's Mode is OneWay
        if (bindingBase is Binding binding) return binding.Mode == BindingMode.OneWay;

        // A multi-binding can be OneWay as well
        if (bindingBase is MultiBinding multiBinding) return multiBinding.Mode == BindingMode.OneWay;

        // A priority binding is a list of bindings, if any are OneWay, we'll call it OneWay
        if (bindingBase is PriorityBinding priBinding)
        {
            var subBindings = priBinding.Bindings;
            var count = subBindings.Count;
            for (var i = 0; i < count; i++)
                if (IsOneWay(subBindings[i]))
                    return true;
        }

        return false;
    }

    internal static BindingExpression GetBindingExpression(FrameworkElement element, DependencyProperty dp)
    {
        if (element != null) return element.GetBindingExpression(dp);

        return null;
    }

    internal static bool ValidateWithoutUpdate(FrameworkElement element)
    {
        var result = true;
        var bindingGroup = element.BindingGroup;
        var cell = element != null ? element.Parent as DataGridCell : null;

        if (bindingGroup != null && cell != null)
        {
            var expressions = bindingGroup.BindingExpressions;
            var bindingExpressionsCopy = new BindingExpressionBase[expressions.Count];
            expressions.CopyTo(bindingExpressionsCopy, 0);

            for (var i = 0; i < bindingExpressionsCopy.Length; i++)
            {
                // Check the binding's target element - it might have been GC'd
                // (this can happen when column-virtualization is enabled, for e.g.
                // ArgumentNullException when calling VisualTreeHelper.IsAncestor
                // during DataGrid edit)
                // If so, fetching TargetElement will detach the binding and remove it
                // from the binding group's collection.  This side-effect is why we
                // loop through a copy of the original collection, and don't rely
                // on i to be a valid index into the original collection.
                var beb = bindingExpressionsCopy[i];
                if (BindingExpressionBelongsToElement(beb, cell)) result = beb.ValidateWithoutUpdate() && result;
            }
        }

        return result;
    }

    internal static bool BindingExpressionBelongsToElement<T>(BindingExpressionBase beb, T element)
        where T : FrameworkElement
    {
        var targetElement = beb.TargetElement;
        if (targetElement != null)
        {
            var contextElement = FindContextElement(beb);
            contextElement ??= targetElement;

            if (contextElement is Visual or Visual3D)
                return VisualTreeHelper.IsAncestorOf(element, contextElement, typeof(T));
        }

        return false;
    }

    private static DependencyObject FindContextElement(BindingExpressionBase beb)
    {
        if (beb is BindingExpression be)
            // leaf binding - return its context element
            return be.ContextElement;

        // otherwise, depth-first search through tree of bindings
        ReadOnlyCollection<BindingExpressionBase> childBindings = null;
        if (beb is MultiBindingExpression mbe)
            childBindings = mbe.BindingExpressions;
        else if (beb is PriorityBindingExpression pbe) childBindings = pbe.BindingExpressions;

        if (childBindings != null)
            foreach (var childBEB in childBindings)
            {
                var result = FindContextElement(childBEB);
                if (result != null) return result;
            }

        return null;
    }

    internal static void CacheFlowDirection(FrameworkElement element, DataGridCell cell)
    {
        if (element != null && cell != null)
        {
            var flowDirectionObj = element.ReadLocalValue(FrameworkElement.FlowDirectionProperty);
            if (flowDirectionObj != DependencyProperty.UnsetValue)
                cell.SetValue(FlowDirectionCacheProperty, flowDirectionObj);
        }
    }

    internal static void RestoreFlowDirection(FrameworkElement element, DataGridCell cell)
    {
        if (element != null && cell != null)
        {
            var flowDirectionObj = cell.ReadLocalValue(FlowDirectionCacheProperty);
            if (flowDirectionObj != DependencyProperty.UnsetValue)
                element.SetValue(FrameworkElement.FlowDirectionProperty, flowDirectionObj);
        }
    }

    internal static void UpdateTarget(FrameworkElement element)
    {
        var bindingGroup = element.BindingGroup;
        var cell = element != null ? element.Parent as DataGridCell : null;

        if (bindingGroup != null && cell != null)
        {
            var expressions = bindingGroup.BindingExpressions;
            var bindingExpressionsCopy = new BindingExpressionBase[expressions.Count];
            expressions.CopyTo(bindingExpressionsCopy, 0);

            for (var i = 0; i < bindingExpressionsCopy.Length; i++)
            {
                // Check the binding's target element - it might have been GC'd
                // (this can happen when column-virtualization is enabled).
                // If so, fetching TargetElement will detach the binding and remove it
                // from the binding group's collection.  This side-effect is why we
                // loop through a copy of the original collection, and don't rely
                // on i to be a valid index into the original collection.
                var beb = bindingExpressionsCopy[i];
                var targetElement = beb.TargetElement;
                if (targetElement != null &&
                    VisualTreeHelper.IsAncestorOf(cell, targetElement, typeof(DataGridCell)))
                    beb.UpdateTarget();
            }
        }
    }

    internal static void SyncColumnProperty(DependencyObject column, DependencyObject content,
        DependencyProperty contentProperty, DependencyProperty columnProperty)
    {
        if (IsDefaultValue(column, columnProperty))
            content.ClearValue(contentProperty);
        else
            content.SetValue(contentProperty, column.GetValue(columnProperty));
    }

    internal static string GetPathFromBinding(Binding binding)
    {
        if (binding != null)
        {
            if (!string.IsNullOrEmpty(binding.XPath)) return binding.XPath;

            if (binding.Path != null) return binding.Path.Path;
        }

        return null;
    }


    public static bool AreRowHeadersVisible(DataGridHeadersVisibility headersVisibility)
    {
        return (headersVisibility & DataGridHeadersVisibility.Row) == DataGridHeadersVisibility.Row;
    }

    public static double CoerceToMinMax(double value, double minValue, double maxValue)
    {
        value = Math.Max(value, minValue);
        value = Math.Min(value, maxValue);
        return value;
    }

    public static bool HasNonEscapeCharacters(TextCompositionEventArgs textArgs)
    {
        if (textArgs != null)
        {
            var text = textArgs.Text;
            for (int i = 0, count = text.Length; i < count; i++)
                if (text[i] != _escapeChar)
                    return true;
        }

        return false;
    }

    public static bool IsImeProcessed(KeyEventArgs keyArgs)
    {
        if (keyArgs != null) return keyArgs.Key == Key.ImeProcessed;

        return false;
    }
}